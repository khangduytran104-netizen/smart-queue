using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SmartQueue.Contracts;

namespace SmartQueue.Server.Modules.Queue;

public sealed class QueueDeskAdminService(SmartQueueDbContext db)
{
    // FR-26 (TC-16)
    public async Task UpsertStaffAsync(string actor, Guid staffId, string role, bool active, IEnumerable<Guid> deskIds, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var s = await db.Staffs.FirstOrDefaultAsync(x => x.Id == staffId, ct) ?? db.Staffs.Add(new StaffEntity { Id = staffId }).Entity;
        (s.Role, s.IsActive) = (role, active);
        db.StaffDeskScopes.RemoveRange(await db.StaffDeskScopes.Where(x => x.StaffId == staffId).ToListAsync(ct));
        db.StaffDeskScopes.AddRange(deskIds.Distinct().Select(d => new StaffDeskScopeEntity { StaffId = staffId, DeskId = d }));
        db.AuditLogs.Add(new AuditLogEntity { Id = Guid.NewGuid(), AtUtc = DateTime.UtcNow, ActorId = actor, Action = active ? "UPSERT_STAFF" : "LOCK_STAFF", Target = $"{staffId}" });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public Task<bool> AuthorizeAsync(Guid staffId, Guid deskId, CancellationToken ct = default)
        => db.Staffs.AsNoTracking().AnyAsync(s => s.Id == staffId && s.IsActive && db.StaffDeskScopes.Any(sc => sc.StaffId == staffId && sc.DeskId == deskId), ct);

    // FR-27 (chặn trực tiếp FR-15)
    public async Task<bool> SetDeskStateAsync(Guid staffId, Guid deskId, DeskState state, int cap, CancellationToken ct = default)
    {
        if (cap < 0 || !await AuthorizeAsync(staffId, deskId, ct)) return false;
        var desk = await db.Desks.FirstOrDefaultAsync(d => d.Id == deskId, ct);
        if (desk is null) return false;
        (desk.State, desk.DailyCapacityBr07) = (state, cap);
        db.AuditLogs.Add(new AuditLogEntity { Id = Guid.NewGuid(), AtUtc = DateTime.UtcNow, ActorId = $"{staffId}", Action = $"DESK_{state}", Target = desk.Code });
        await db.SaveChangesAsync(ct);
        return true;
    }

    // Màn hình TV công cộng (TC-14): không lộ PII
    public Task<List<TvDisplayItemDto>> GetTvDisplayAsync(Guid deskId, DateOnly date, CancellationToken ct = default)
        => db.Tickets.AsNoTracking().Where(t => t.DeskId == deskId && t.WorkDate == date && t.Status is TicketStatus.Called or TicketStatus.Waiting)
            .OrderByDescending(t => t.Status == TicketStatus.Called).ThenBy(t => t.SequenceNumber)
            .Select(t => new TvDisplayItemDto(t.Code, t.Desk.Code, t.Status)).ToListAsync(ct);

    // FR-28, FR-29 (TC-15)
    public async Task<string?> ExportCsvAsync(string admin, Guid deskId, DateOnly date, CancellationToken ct = default)
    {
        var code = await db.Desks.AsNoTracking().Where(d => d.Id == deskId).Select(d => d.Code).FirstOrDefaultAsync(ct);
        if (code is null) return null;

        var rows = await db.Tickets.AsNoTracking().Where(t => t.DeskId == deskId && t.WorkDate == date).Select(t => new { t.Status, t.CreatedAtUtc, t.CalledAtUtc }).ToListAsync(ct);
        var now = DateTime.UtcNow;
        var left = rows.Count(r => r.Status is TicketStatus.Left or TicketStatus.LeftApptCancelled);
        var wait = rows.Count > 0 ? rows.Average(r => Math.Max(0, ((r.CalledAtUtc ?? now) - r.CreatedAtUtc).TotalMinutes)) : 0;

        db.AuditLogs.Add(new AuditLogEntity { Id = Guid.NewGuid(), AtUtc = now, ActorId = admin, Action = "EXPORT_CSV", Target = $"{code}|{date:yyyy-MM-dd}" });
        await db.SaveChangesAsync(ct);
        return string.Create(CultureInfo.InvariantCulture, $"Desk,Date,Total,Left,AvgWait\n{code},{date:yyyy-MM-dd},{rows.Count},{left},{wait:F1}");
    }
}