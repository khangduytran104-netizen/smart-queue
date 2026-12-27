namespace SmartQueue.Server.Modules.Shifts;

public static class ShiftsEndpoints
{
    public static void MapShifts(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/shifts").WithTags("Shifts");
    }
}
