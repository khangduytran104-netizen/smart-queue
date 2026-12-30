using SmartQueue.Contracts.Enums;
using SmartQueue.Server.Modules.Queue;
using SmartQueue.Server.Modules.Queue.Services;

namespace SmartQueue.UnitTests;

public sealed class Br07AndDispatcherTests
{
    [Fact]
    public void CheckDailyCapacity_ReturnsDenied_WhenQuotaReached()
    {
        var service = new Br07CapacityService();

        var result = service.CheckDailyCapacity(currentIssued: 50, maxDailyQuota: 50);

        Assert.False(result.Allowed);
        Assert.Equal(QueueConstants.ErrorCapacityExceeded, result.ErrorCode);
    }

    [Fact]
    public void CheckDailyCapacity_ReturnsAllowed_WhenBelowQuota()
    {
        var service = new Br07CapacityService();

        var result = service.CheckDailyCapacity(currentIssued: 10, maxDailyQuota: 50);

        Assert.True(result.Allowed);
        Assert.Null(result.ErrorCode);
    }

    [Fact]
    public void CanTransition_AllowsValidFlow_AndBlocksInvalidFlow()
    {
        var policy = new QueueDispatcherPolicy();

        Assert.True(policy.CanTransition(TicketStatus.WAITING, TicketStatus.CALLED));
        Assert.True(policy.CanTransition(TicketStatus.CALLED, TicketStatus.SERVING));
        Assert.True(policy.CanTransition(TicketStatus.SERVING, TicketStatus.COMPLETED));
        Assert.False(policy.CanTransition(TicketStatus.COMPLETED, TicketStatus.WAITING));
        Assert.False(policy.CanTransition(TicketStatus.CANCELLED, TicketStatus.CALLED));
    }
}