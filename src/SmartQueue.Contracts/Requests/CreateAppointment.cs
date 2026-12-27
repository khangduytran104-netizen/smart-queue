namespace SmartQueue.Contracts.Requests;

public sealed record CreateAppointment(string StaffId, string ServiceId, DateTimeOffset StartAt, string? Notes);
