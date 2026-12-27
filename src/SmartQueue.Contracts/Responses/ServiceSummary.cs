namespace SmartQueue.Contracts.Responses;

public sealed record ServiceSummary(string Id, string ServiceName, decimal Price, int DurationMinutes, byte[] VersionStamp);
