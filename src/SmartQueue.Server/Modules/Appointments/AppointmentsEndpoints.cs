using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Modules.Shifts;
namespace SmartQueue.Server.Modules.Appointments;

public static class AppointmentsEndpoints
{
    public static void MapAppointments(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/appointments").WithTags("Appointments");
        group.MapGet("/{id}", async (string id, AppDbContext db) => Results.Ok(await db.Appointments.FindAsync(id)));
        group.MapPost("/{id}/cancel", async (string id, SmartQueue.Contracts.Requests.CancelAppointment input, AppDbContext db, WorkRules rules) =>
        {
            var appointment = (await db.Appointments.FindAsync(id))!;
            if (appointment.Status != "CONFIRMED" || appointment.WorkDate.ToDateTime(appointment.Starts) <= rules.LocalNow ||
                input.ExpectedVersion == null || !appointment.VersionStamp.SequenceEqual(input.ExpectedVersion)) return Results.Conflict("CANNOT_CANCEL");
            appointment.Status = "CANCELLED";
            await db.SaveChangesAsync();
            return Results.Ok(appointment);
        }).RequireAuthorization(p => p.RequireRole("CUSTOMER"));
    }
}
