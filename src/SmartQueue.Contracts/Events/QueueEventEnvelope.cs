namespace SmartQueue.Contracts.Events;

public sealed record QueueEventEnvelope(
    string EventName,
    string Channel,
    Guid StaffId,
    Guid? DeskId,
    Guid TicketId,
    long Version,
    DateTimeOffset CommittedAt
);