namespace SmartQueue.Server.Modules.Booking;

public static class BookingEndpoints
{
    public static void MapBooking(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/availability").WithTags("Booking");
    }
}
