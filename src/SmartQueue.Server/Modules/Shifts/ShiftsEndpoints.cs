using Microsoft.EntityFrameworkCore;
using SmartQueue.Contracts.Requests;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Infrastructure.Database.Entities;
using SmartQueue.Server.Modules.Auth;

namespace SmartQueue.Server.Modules.Shifts;

public static class ShiftsEndpoints
{
    public static void MapShifts(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").RequireAuthorization(p => p.RequireRole("ADMIN"));
        admin.MapGet("/shifts", (AppDbContext db) => db.Shifts.OrderByDescending(s => s.WorkDate).ThenBy(s => s.Starts).ToListAsync());
        admin.MapPost("/shifts", (ShiftInput input, AppDbContext db, WorkRules rules) => Save(null, input, db, rules));
        admin.MapPut("/shifts/{id}", Save);
        admin.MapDelete("/shifts/{id}", async (string id, AppDbContext db, WorkRules rules) =>
        {
            var shift = await db.Shifts.FindAsync(id);
            if (shift == null) return Results.NotFound();
            if (await db.Appointments.AnyAsync(a => a.ShiftId == id) || await HasTickets(shift, rules))
                return Results.Conflict("SHIFT_IN_USE");
            db.Shifts.Remove(shift);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
        admin.MapGet("/days-off", (AppDbContext db) => db.DaysOff.ToListAsync());
        admin.MapPut("/days-off/{staffId}/{day}", async (string staffId, DateOnly day, AppDbContext db) =>
        {
            if (!await db.Users.AnyAsync(u => u.Id == staffId && u.RoleName == "STAFF") || day == default)
                return Results.BadRequest();
            if (await db.Shifts.AnyAsync(s => s.StaffId == staffId && s.WorkDate == day))
                return Results.Conflict("REMOVE_SHIFTS_FIRST");
            if (await db.DaysOff.FindAsync(staffId, day) == null)
                db.DaysOff.Add(new DayOff { StaffId = staffId, WorkDate = day });
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
        admin.MapDelete("/days-off/{staffId}/{day}", async (string staffId, DateOnly day, AppDbContext db) =>
        {
            if (await db.DaysOff.FindAsync(staffId, day) is { } off) db.DaysOff.Remove(off);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
        api.MapGet("/desks", (HttpContext ctx, WorkRules rules) =>
        {
            var staff = SessionAuth.Id(ctx.User);
            var admin = ctx.User.IsInRole("ADMIN");
            return rules.Current().Where(s => admin || s.StaffId == staff).ToListAsync();
        }).RequireAuthorization(p => p.RequireRole("ADMIN", "STAFF"));
        api.MapPatch("/desks/{id}/status", ChangeStatus).RequireAuthorization(p => p.RequireRole("STAFF", "ADMIN"));
    }

    private static async Task<IResult> ChangeStatus(string id, DeskState input, HttpContext ctx, AppDbContext db, WorkRules rules)
    {
        if (input.Status is not ("OPEN" or "PAUSED")) return Results.BadRequest("INVALID_STATUS");
        var shift = await rules.Current().SingleOrDefaultAsync(s => s.DeskId == id);
        if (shift == null) return Results.Conflict("NO_CURRENT_SHIFT");
        if (!ctx.User.IsInRole("ADMIN") && SessionAuth.Id(ctx.User) != shift.StaffId) return Results.Forbid();
        // Pause belongs to this shift only. The next shift starts open.
        shift.ShiftStatus = input.Status;
        await db.SaveChangesAsync();
        return Results.Ok(shift);
    }

    private static Task<bool> HasTickets(Shift shift, WorkRules rules) =>
        rules.ActiveTickets.AnyAsync(t => t.WorkDate == shift.WorkDate && t.StaffId == shift.StaffId && t.DeskId == shift.DeskId);

    private static async Task<IResult> Save(string? id, ShiftInput input, AppDbContext db, WorkRules rules)
    {
        if (input.WorkDate == default || input.Starts >= input.Ends ||
            new[] { input.Starts, input.Ends, input.BreakStart, input.BreakEnd }
                .Any(t => t.HasValue && t.Value.Ticks % TimeSpan.TicksPerSecond != 0) ||
            input.BreakStart.HasValue != input.BreakEnd.HasValue ||
            input.BreakStart < input.Starts || input.BreakEnd > input.Ends || input.BreakStart >= input.BreakEnd ||
            !await db.Users.AnyAsync(u => u.Id == input.StaffId && u.RoleName == "STAFF") ||
            !await db.Desks.AnyAsync(d => d.Id == input.DeskId)) return Results.BadRequest("INVALID_SHIFT");
        if (await db.DaysOff.AnyAsync(d => d.StaffId == input.StaffId && d.WorkDate == input.WorkDate))
            return Results.Conflict("DAY_OFF");
        if (await db.Shifts.AnyAsync(s => s.Id != id && s.WorkDate == input.WorkDate &&
            (s.StaffId == input.StaffId || s.DeskId == input.DeskId) && s.Starts < input.Ends && input.Starts < s.Ends))
            return Results.Conflict("SHIFT_OVERLAP");
        var shift = id == null ? new Shift
        {
            Id = Guid.NewGuid().ToString(),
            StaffId = input.StaffId,
            DeskId = input.DeskId,
            ShiftStatus = "OPEN"
        } : await db.Shifts.FindAsync(id);
        if (shift == null) return Results.NotFound();
        if (id != null)
        {
            var reassigned = shift.StaffId != input.StaffId || shift.DeskId != input.DeskId || shift.WorkDate != input.WorkDate;
            var reduced = input.Starts > shift.Starts || input.Ends < shift.Ends ||
                input.BreakStart != null && (shift.BreakStart == null || input.BreakStart < shift.BreakStart || input.BreakEnd > shift.BreakEnd);
            if (reassigned && await db.Appointments.AnyAsync(a => a.ShiftId == id) ||
                (reassigned || reduced) && (await HasTickets(shift, rules) || await rules.ActiveBookings.AnyAsync(a => a.ShiftId == id)))
                return Results.Conflict("SHIFT_IN_USE");
            if (reassigned) shift.ShiftStatus = "OPEN";
        }
        else db.Shifts.Add(shift);
        shift.StaffId = input.StaffId;
        shift.DeskId = input.DeskId;
        shift.WorkDate = input.WorkDate;
        shift.Starts = input.Starts;
        shift.Ends = input.Ends;
        shift.BreakStart = input.BreakStart;
        shift.BreakEnd = input.BreakEnd;
        await db.SaveChangesAsync();
        return Results.Ok(shift);
    }
}
