using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartQueue.Server.Infrastructure.Database;

namespace SmartQueue.Server.Modules.Auth;

public sealed class SessionAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder, AppDbContext db, TimeProvider clock) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Cookie = "__Host-sq";
    public static string Id(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public static byte[] Key(ClaimsPrincipal user) => Convert.FromHexString(user.FindFirstValue("session")!);

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue(Cookie, out var raw) || raw.Length != 64 || !raw.All(Uri.IsHexDigit))
            return AuthenticateResult.NoResult();
        var hash = SHA256.HashData(Convert.FromHexString(raw));
        var now = clock.GetUtcNow().UtcDateTime;
        var user = await (from s in db.Sessions
                          join u in db.Users on s.UserId equals u.Id
                          where s.TokenHash == hash && s.RevokedUtc == null && s.ExpiresUtc > now && u.Enabled
                          select u).AsNoTracking().SingleOrDefaultAsync();
        if (user == null) return AuthenticateResult.Fail("Invalid session");
        var identity = new ClaimsIdentity(new Claim[] {
            new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.RoleName), new("session", Convert.ToHexString(hash))
        }, Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        if (Request.Path.StartsWithSegments("/api")) Response.StatusCode = 401;
        else Response.Redirect("/Auth");
        return Task.CompletedTask;
    }
}
