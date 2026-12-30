namespace SmartQueue.Contracts.Requests;

public sealed record TakeTicketRequest(
    Guid StaffId,
    Guid ServiceId,
    DateOnly WorkDate,
    Guid? AppointmentId,
    string? CustomerPhoneMasked
);