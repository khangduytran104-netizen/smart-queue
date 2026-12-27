namespace SmartQueue.Server.Modules.Display;

public static class DisplayEndpoints
{
    public static void MapDisplay(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/display").WithTags("Display");
    }
}
