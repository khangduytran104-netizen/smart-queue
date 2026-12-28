namespace SmartQueue.Server.Modules.Users;

public static class UsersEndpoints
{
    public static void MapUsers(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/me").WithTags("Users");
    }
}
```[cite: 13]
