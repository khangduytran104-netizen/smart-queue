namespace SmartQueue.Contracts.Responses;

public sealed record CapacityCheckResult(
    bool Allowed,
    string? ErrorCode,
    string? Reason,
    DateTimeOffset? SuggestedSlot
);