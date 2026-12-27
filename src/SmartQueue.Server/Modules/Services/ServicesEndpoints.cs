using Microsoft.EntityFrameworkCore;
using SmartQueue.Contracts.Responses;
using SmartQueue.Server.Infrastructure.Database;

namespace SmartQueue.Server.Modules.Services;

public static class ServicesEndpoints
{
    public static void MapServices(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/services").WithTags("Services");
        group.MapGet("", async (AppDbContext db, CancellationToken token) =>
            await db.Services.Where(s => s.Accepting).OrderBy(s => s.Id)
                .Select(s => new ServiceSummary(s.Id, s.ServiceName, s.Price, s.DurationMinutes, s.VersionStamp))
                .ToListAsync(token));
    }
}
