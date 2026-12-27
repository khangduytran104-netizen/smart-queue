namespace SmartQueue.Server.Modules.Queue;

public static class QueueEndpoints
{
    public static void MapQueue(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/queues").WithTags("Queue");
    }
}
