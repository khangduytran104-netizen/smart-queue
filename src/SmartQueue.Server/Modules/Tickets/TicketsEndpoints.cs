namespace SmartQueue.Server.Modules.Tickets;

public static class TicketsEndpoints
{
    public static void MapTickets(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/tickets").WithTags("Tickets");
    }
}
