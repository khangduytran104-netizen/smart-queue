using Microsoft.EntityFrameworkCore;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Modules.Auth;

namespace SmartQueue.Server.Modules.Users;

public static class UsersEndpoints
{
    public static void MapUsers(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/me").WithTags("Users").RequireAuthorization();

        group.MapGet("", async (HttpContext ctx, AppDbContext db, CancellationToken token) =>
        {
            var id = SessionAuth.Id(ctx.User);
            var user = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == id)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    Role = u.RoleName,
                    u.Accepting,
                    u.Enabled
                })
                .SingleOrDefaultAsync(token);

            return user is null ? Results.Unauthorized() : Results.Ok(user);
        });
    }
}