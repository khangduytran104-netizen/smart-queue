using SmartQueue.Contracts.Responses;

namespace SmartQueue.Server.Modules.Queue.Services;

public sealed class Br07CapacityService
{
    public CapacityCheckResult CheckDailyCapacity(int currentIssued, int maxDailyQuota, DateTimeOffset? nextSlot = null)
    {
        if (maxDailyQuota <= 0)
        {
            return new CapacityCheckResult(
                Allowed: false,
                ErrorCode: QueueConstants.ErrorCapacityExceeded,
                Reason: "Daily quota is not configured or zero.",
                SuggestedSlot: nextSlot
            );
        }

        if (currentIssued >= maxDailyQuota)
        {
            return new CapacityCheckResult(
                Allowed: false,
                ErrorCode: QueueConstants.ErrorCapacityExceeded,
                Reason: $"Daily quota reached ({currentIssued}/{maxDailyQuota}).",
                SuggestedSlot: nextSlot
            );
        }

        return new CapacityCheckResult(
            Allowed: true,
            ErrorCode: null,
            Reason: null,
            SuggestedSlot: null
        );
    }
}