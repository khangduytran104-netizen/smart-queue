using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using SmartQueue.Contracts.Requests;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Infrastructure.Database.Entities;

namespace SmartQueue.Server.Modules.Auth;

public static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/auth").WithTags("Auth");
        group.MapGet("/csrf", (IAntiforgery csrf, HttpContext ctx) =>
            new { token = csrf.GetAndStoreTokens(ctx).RequestToken });
        group.MapPost("/register", Register);
        group.MapPost("/login", Login);
        group.MapPost("/activity", () => Results.NoContent()).RequireAuthorization();
        group.MapPost("/logout", async (AppDbContext db, HttpContext ctx, TimeProvider clock) =>
        {
            var session = await db.Sessions.FindAsync(SessionAuth.Key(ctx.User));
            session!.RevokedUtc = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync();
            ctx.Response.Cookies.Delete(SessionAuth.Cookie, new CookieOptions { Secure = true, Path = "/" });
            return Results.NoContent();
        }).RequireAuthorization();
        api.MapGet("/me", (ClaimsPrincipal user) => new
        {
            id = SessionAuth.Id(user),
            fullName = user.Identity!.Name,
            role = user.FindFirstValue(ClaimTypes.Role)
        }).RequireAuthorization();
    }

    private static async Task<IResult> Register(RegisterRequest input, AppDbContext db)
    {
        var email = Accounts.Email(input.Email);
        if (!Accounts.Valid(input.FullName, email, input.Password)) return Results.BadRequest("INVALID_ACCOUNT");
        if (await db.Users.AnyAsync(u => u.Email == email)) return Results.Conflict("EMAIL_USED");
        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            FullName = input.FullName.Trim(),
            Email = email,
            PasswordHash = await Accounts.Hash(input.Password),
            RoleName = "CUSTOMER",
            Enabled = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return Results.Created("/api/v1/me", new { user.Id, user.RoleName });
    }

    private static async Task<IResult> Login(LoginRequest input, AppDbContext db, HttpContext ctx, TimeProvider clock)
    {
        var email = Accounts.Email(input.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email && u.Enabled);
        if (user == null || input.Password?.Length is not (> 0 and <= 256) ||
            !await Accounts.Verify(input.Password, user.PasswordHash)) return Results.Unauthorized();

        var token = RandomNumberGenerator.GetBytes(32);
        var now = clock.GetUtcNow().UtcDateTime;
        if (ctx.User.Identity!.IsAuthenticated)
        {
            var old = await db.Sessions.FindAsync(SessionAuth.Key(ctx.User));
            old!.RevokedUtc = now;
        }
        db.Sessions.Add(new Session { TokenHash = SHA256.HashData(token), UserId = user.Id, ExpiresUtc = now.AddMinutes(30) });
        await db.SaveChangesAsync();
        ctx.Response.Cookies.Append(SessionAuth.Cookie, Convert.ToHexString(token),
            new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" });
        var page = user.RoleName switch { "ADMIN" => "/Admin", "STAFF" => "/Staff", _ => "/Customer" };
        return Results.Ok(new { role = user.RoleName, page });
    }
}
