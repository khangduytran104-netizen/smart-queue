namespace SmartQueue.Server.Modules.Admin;

public static class AdminEndpoints
{
    public static void MapAdmin(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/admin").WithTags("Admin");
    }
}
