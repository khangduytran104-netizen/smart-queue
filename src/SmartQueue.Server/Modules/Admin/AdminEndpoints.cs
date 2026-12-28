using Microsoft.EntityFrameworkCore;
using SmartQueue.Contracts.Requests;
using SmartQueue.Server.Infrastructure.Database;
using SmartQueue.Server.Infrastructure.Database.Entities;
using SmartQueue.Server.Modules.Auth;
using SmartQueue.Server.Modules.Shifts;

namespace SmartQueue.Server.Modules.Admin;

public static class AdminEndpoints
{
    public static void MapAdmin(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/admin").WithTags("Admin").RequireAuthorization(p => p.RequireRole("ADMIN"));
        group.MapGet("/services", (AppDbContext db) => db.Services.OrderBy(s => s.ServiceName).ToListAsync());
        group.MapPost("/services", (ServiceInput input, AppDbContext db) => SaveService(null, input, db));
        group.MapPut("/services/{id}", SaveService);
        group.MapGet("/desks", (AppDbContext db) => db.Desks.OrderBy(d => d.DeskName).ToListAsync());
        group.MapPost("/desks", (DeskInput input, AppDbContext db) => SaveDesk(null, input, db));
        group.MapPut("/desks/{id}", SaveDesk);
        group.MapGet("/staff", (AppDbContext db) => db.Users.Where(u => u.RoleName == "STAFF")
            .Select(u => new
            {
                u.Id,
                u.FullName,
                u.Email,
                u.Accepting,
                u.Enabled,
                serviceIds = db.StaffServices.Where(a => a.StaffId == u.Id && a.Active).Select(a => a.ServiceId).ToArray()
            })
            .ToListAsync());
        group.MapPost("/staff", (StaffInput input, AppDbContext db, WorkRules rules) => SaveStaff(null, input, db, rules));
        group.MapPut("/staff/{id}", SaveStaff);
        api.MapGet("/staff", (string? serviceId, AppDbContext db, WorkRules rules) =>
        {
            var available = rules.Available();
            return db.Users.Where(u => available.Any(a => a.StaffId == u.Id &&
                (serviceId == null || serviceId == a.ServiceId))).Select(u => new { u.Id, u.FullName }).ToListAsync();
        });
    }

    private static async Task<IResult> SaveService(string? id, ServiceInput input, AppDbContext db)
    {
        if (input.Name?.Trim().Length is not (> 0 and <= 120) || input.DurationMinutes is not (>= 1 and <= 1440) ||
            input.Price is not (>= 0 and < 10000000000000000m) || input.Price % 1 != 0)
            return Results.BadRequest("INVALID_SERVICE");
        var service = id == null ? new Service { Id = Guid.NewGuid().ToString(), ServiceName = input.Name.Trim() }
            : await db.Services.FindAsync(id);
        if (service == null) return Results.NotFound();
        if (id == null) db.Services.Add(service);
        service.ServiceName = input.Name.Trim();
        service.DurationMinutes = input.DurationMinutes.Value;
        service.Price = input.Price.Value;
        service.Accepting = input.Accepting;
        await db.SaveChangesAsync();
        return Results.Ok(service);
    }

    private static async Task<IResult> SaveDesk(string? id, DeskInput input, AppDbContext db)
    {
        if (input.Name?.Trim().Length is not (> 0 and <= 80)) return Results.BadRequest("INVALID_DESK");
        var desk = id == null ? new Desk { Id = Guid.NewGuid().ToString(), DeskName = input.Name.Trim(), DeskStatus = "OPEN" }
            : await db.Desks.FindAsync(id);
        if (desk == null) return Results.NotFound();
        if (id == null) db.Desks.Add(desk);
        desk.DeskName = input.Name.Trim();
        await db.SaveChangesAsync();
        return Results.Ok(desk);
    }

    private static async Task<IResult> SaveStaff(string? id, StaffInput input, AppDbContext db, WorkRules rules)
    {
        var email = Accounts.Email(input.Email);
        var staff = id == null ? new User { Id = Guid.NewGuid().ToString(), FullName = "", Email = email, RoleName = "STAFF" }
            : await db.Users.SingleOrDefaultAsync(u => u.RoleName == "STAFF" && u.Id == id);
        if (staff == null) return Results.NotFound();
        if (!Accounts.Valid(input.FullName, email, input.Password ?? staff.PasswordHash) || input.ServiceIds == null)
            return Results.BadRequest("INVALID_ACCOUNT");
        if (await db.Users.AnyAsync(u => u.Email == email && u.Id != staff.Id)) return Results.Conflict("EMAIL_USED");

        var ids = input.ServiceIds.Distinct().ToArray();
        if (ids.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 36)) return Results.BadRequest("INVALID_SERVICE");
        if (ids.Length > 0 && await db.Services.CountAsync(s => ids.Contains(s.Id)) != ids.Length)
            return Results.BadRequest("INVALID_SERVICE");
        var assignments = await db.StaffServices.Where(a => a.StaffId == staff.Id).ToListAsync();
        foreach (var a in assignments.Where(a => a.Active && !ids.Contains(a.ServiceId)))
        {
            if (await rules.ActiveBookings.AnyAsync(x => x.StaffId == staff.Id && x.ServiceId == a.ServiceId) ||
                await rules.ActiveTickets.AnyAsync(x => x.StaffId == staff.Id && x.ServiceId == a.ServiceId))
                return Results.Conflict("ACTIVE_VISIT");
        }
        if (id == null) db.Users.Add(staff);
        staff.FullName = input.FullName.Trim();
        staff.Email = email;
        staff.Accepting = input.Accepting;
        if (input.Password != null)
        {
            staff.PasswordHash = await Accounts.Hash(input.Password);
            staff.Enabled = true;
            var sessions = await db.Sessions.Where(s => s.UserId == staff.Id && s.RevokedUtc == null).ToListAsync();
            foreach (var session in sessions) session.RevokedUtc = DateTime.UtcNow;
        }
        // Persist the principal first because the scaffold maps scalar FK fields only.
        await db.SaveChangesAsync();
        foreach (var a in assignments) a.Active = ids.Contains(a.ServiceId);
        foreach (var service in ids.Except(assignments.Select(a => a.ServiceId)))
            db.StaffServices.Add(new StaffService { StaffId = staff.Id, ServiceId = service });
        await db.SaveChangesAsync();
        return Results.Ok(new { staff.Id, staff.FullName, staff.Accepting });
    }
}
