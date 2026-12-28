namespace SmartQueue.Contracts.Requests;

public record RegisterRequest(string FullName, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record ServiceInput(string Name, int? DurationMinutes, decimal? Price, bool Accepting = true);
public record StaffInput(string FullName, string Email, string? Password, string[] ServiceIds, bool Accepting = true);
public record DeskInput(string Name);
public record DeskState(string Status);
public record ShiftInput(string StaffId, string DeskId, DateOnly WorkDate, TimeOnly Starts, TimeOnly Ends,
    TimeOnly? BreakStart, TimeOnly? BreakEnd);
public record IssueTicket(string StaffId, string ServiceId);
public record CancelAppointment(byte[] ExpectedVersion);
