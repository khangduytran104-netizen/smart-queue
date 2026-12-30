using SmartQueue.Contracts.Enums;

namespace SmartQueue.Contracts.Responses;

public sealed record TicketDto(
    Guid TicketId,
    string TicketCode,
    Guid StaffId,
    Guid? DeskId,
    DateOnly WorkDate,
    int SeqNumber,
    TicketStatus Status,
    long Version,
    DateTimeOffset? CalledAt,
    DateTimeOffset? ExpiresAt
);