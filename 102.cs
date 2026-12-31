using Microsoft.EntityFrameworkCore;
using SmartQueue.Contracts;

namespace SmartQueue.Server.Modules.Queue;

public sealed class QueueTicketService(SmartQueueDbContext db)
{
    // FR-15 (cần unique index (DeskId, WorkDate, SequenceNumber) để chặn vượt BR-07 khi chạy đồng thời)
    public async Task<TakeNumberResult> TakeNumberAsync(Guid custId, Guid deskId, DateOnly date, Guid? apptId = null, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await db.Tickets.AnyAsync(t => t.CustomerId == custId && t.WorkDate == date && t.Status is TicketStatus.Waiting or TicketStatus.Called or TicketStatus.Serving, ct))
            return TakeNumberResult.Fail(QueueErrorCode.ActiveVisit);

        var desk = await db.Desks.FirstOrDefaultAsync(d => d.Id == deskId, ct);
        if (desk is null || desk.State == DeskState.Closed) return TakeNumberResult.Fail(QueueErrorCode.DeskClosed);
        if (desk.State == DeskState.Paused || desk.IsDayClosed) return TakeNumberResult.Fail(QueueErrorCode.OnBreak);

        var q = db.Tickets.Where(t => t.DeskId == deskId && t.WorkDate == date);
        if (await q.CountAsync(ct) >= desk.DailyCapacityBr07) return TakeNumberResult.Fail(QueueErrorCode.NoCapacity);

        var seq = (await q.MaxAsync(t => (int?)t.SequenceNumber, ct) ?? 0) + 1;
        var tkt = new TicketEntity { Id = Guid.NewGuid(), Code = $"{desk.Code}-{seq:D3}", DeskId = deskId, CustomerId = custId, AppointmentId = apptId, WorkDate = date, SequenceNumber = seq, Status = TicketStatus.Waiting, CreatedAtUtc = DateTime.UtcNow };
        db.Tickets.Add(tkt);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return TakeNumberResult.Ok(tkt.ToContract());
    }

    // FR-16 (không lộ PII)
    public async Task<TrackTicketDto?> TrackAsync(Guid custId, DateOnly date, CancellationToken ct = default)
    {
        var me = await db.Tickets.AsNoTracking().Where(t => t.CustomerId == custId && t.WorkDate == date && t.Status is TicketStatus.Waiting or TicketStatus.Called or TicketStatus.Serving)
            .Select(t => new { t.Code, t.DeskId, t.Status, t.SequenceNumber }).FirstOrDefaultAsync(ct);
        if (me is null) return null;

        var deskTickets = db.Tickets.AsNoTracking().Where(t => t.DeskId == me.DeskId && t.WorkDate == date);
        var serving = await deskTickets.Where(t => t.Status is TicketStatus.Serving or TicketStatus.Called)
            .OrderByDescending(t => t.Status == TicketStatus.Serving).ThenBy(t => t.CalledAtUtc).Select(t => t.Code).FirstOrDefaultAsync(ct);
        var ahead = me.Status == TicketStatus.Waiting ? await deskTickets.CountAsync(t => t.Status == TicketStatus.Waiting && t.SequenceNumber < me.SequenceNumber, ct) : 0;
        return new TrackTicketDto(me.Code, me.Status, serving ?? "NONE", ahead);
    }

    // FR-17
    public async Task<LeaveQueueResult> LeaveQueueAsync(Guid custId, Guid ticketId, bool confirmAppt, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var t = await db.Tickets.FirstOrDefaultAsync(x => x.Id == ticketId && x.CustomerId == custId, ct);
        if (t is null) return LeaveQueueResult.Fail(QueueErrorCode.NotFound);
        if (t.Status != TicketStatus.Waiting) return LeaveQueueResult.Fail(QueueErrorCode.NotWaiting);

        if (t.AppointmentId is Guid apptId)
        {
            if (!confirmAppt) return LeaveQueueResult.NeedConfirm("Xác nhận hủy lịch hẹn để rời hàng đợi.");
            if (await db.Appointments.FirstOrDefaultAsync(a => a.Id == apptId, ct) is { } appt) appt.Status = AppointmentStatus.Cancelled;
            t.Status = TicketStatus.LeftApptCancelled;
        }
        else t.Status = TicketStatus.Left;

        t.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return LeaveQueueResult.Ok();
    }

    // FR-22: ngừng cấp số, WAITING -> EXPIRED, giữ CALLED/SERVING
    public async Task<int> CloseDayAsync(Guid deskId, DateOnly date, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (await db.Desks.FirstOrDefaultAsync(d => d.Id == deskId, ct) is { } desk) desk.IsDayClosed = true;
        var waiting = await db.Tickets.Where(t => t.DeskId == deskId && t.WorkDate == date && t.Status == TicketStatus.Waiting).ToListAsync(ct);
        var now = DateTime.UtcNow;
        foreach (var t in waiting) { t.Status = TicketStatus.Expired; t.UpdatedAtUtc = now; }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return waiting.Count;
    }
}