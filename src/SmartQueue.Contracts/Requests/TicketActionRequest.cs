namespace SmartQueue.Contracts.Requests;

public sealed record TicketActionRequest(
    Guid TicketId,
    long ExpectedVersion,
    string? Reason = null
);