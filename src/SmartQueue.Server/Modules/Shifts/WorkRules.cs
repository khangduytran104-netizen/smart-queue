using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Infrastructure.Database.Entities;
using SmartQueue.Server.Modules.Auth;

namespace SmartQueue.Server.Modules.Shifts;

public sealed class WorkRules(AppDbContext db, TimeProvider clock)
{
    public DateTime LocalNow => clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime;
    public IQueryable<Shift> Current()
    {
        var now = LocalNow;
        var day = DateOnly.FromDateTime(now);
        var time = TimeOnly.FromDateTime(now);
        return db.Shifts.Where(s => s.WorkDate == day && s.Starts <= time && time < s.Ends && s.ShiftStatus != "CLOSED");
    }

    public static bool Fits(Shift shift, TimeOnly start, int minutes)
    {
        var end = start.ToTimeSpan() + TimeSpan.FromMinutes(minutes);
        return minutes > 0 && start >= shift.Starts && end <= shift.Ends.ToTimeSpan() &&
            (shift.BreakStart == null || end <= shift.BreakStart.Value.ToTimeSpan() || start >= shift.BreakEnd);
    }

    public async Task<bool> CanManage(ClaimsPrincipal user, string deskId)
    {
        if (user.IsInRole("ADMIN")) return true;
        if (!user.IsInRole("STAFF")) return false;
        var staff = SessionAuth.Id(user);
        return await Current().AnyAsync(s => s.StaffId == staff && s.DeskId == deskId);
    }

    public async Task<bool> CanCall(string deskId)
    {
        var time = TimeOnly.FromDateTime(LocalNow);
        return await Current().AnyAsync(s => s.DeskId == deskId && s.ShiftStatus == "OPEN" &&
            (s.BreakStart == null || time < s.BreakStart || time >= s.BreakEnd)) &&
            !await db.Tickets.AnyAsync(t => t.DeskId == deskId && (t.Status == "CALLED" || t.Status == "SERVING"));
    }

    public IQueryable<StaffService> Available() =>
        db.StaffServices.Where(a => a.Active &&
            db.Users.Any(u => u.Id == a.StaffId && u.Enabled && u.Accepting && u.RoleName == "STAFF") &&
            db.Services.Any(s => s.Id == a.ServiceId && s.Accepting));

    public async Task<bool> CanIssue(string staffId, string serviceId)
    {
        var time = TimeOnly.FromDateTime(LocalNow);
        return await Available().AnyAsync(a => a.StaffId == staffId && a.ServiceId == serviceId) &&
            await Current().AnyAsync(s => s.StaffId == staffId && s.ShiftStatus == "OPEN" &&
                (s.BreakStart == null || time < s.BreakStart || time >= s.BreakEnd));
    }

    public IQueryable<Appointment> ActiveBookings => db.Appointments.Where(a =>
        a.Status == "CONFIRMED" || a.Status == "CHECKED_IN" || a.Status == "SERVING");
    public IQueryable<Ticket> ActiveTickets => db.Tickets.Where(t =>
        t.Status == "WAITING" || t.Status == "CALLED" || t.Status == "SERVING");
}
