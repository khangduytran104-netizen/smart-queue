namespace SmartQueue.Contracts.Events;

public sealed record ConnectionReady(string Type, DateTimeOffset ServerTime);
