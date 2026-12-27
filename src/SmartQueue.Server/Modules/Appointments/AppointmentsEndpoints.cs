namespace SmartQueue.Server.Modules.Appointments;

public static class AppointmentsEndpoints
{
    public static void MapAppointments(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/appointments").WithTags("Appointments");
    }
}
