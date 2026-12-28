using SmartQueue.Server.Infrastructure.Database;
namespace SmartQueue.Server.Modules.Tickets;

public static class TicketsEndpoints
{
    public static void MapTickets(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/tickets").WithTags("Tickets");
        group.MapGet("/{id}", async (string id, AppDbContext db) => Results.Ok(await db.Tickets.FindAsync(id)));
    }
}
