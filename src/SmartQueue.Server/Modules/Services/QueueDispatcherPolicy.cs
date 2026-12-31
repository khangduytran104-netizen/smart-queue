using SmartQueue.Contracts.Enums;

namespace SmartQueue.Server.Modules.Queue.Services;

public sealed class QueueDispatcherPolicy
{
    public bool CanTransition(TicketStatus current, TicketStatus next) => (current, next) switch
    {
        (TicketStatus.WAITING, TicketStatus.CALLED) => true,
        (TicketStatus.WAITING, TicketStatus.CANCELLED) => true,
        (TicketStatus.CALLED, TicketStatus.SERVING) => true,
        (TicketStatus.CALLED, TicketStatus.NO_SHOW) => true,
        (TicketStatus.CALLED, TicketStatus.EXPIRED) => true,
        (TicketStatus.CALLED, TicketStatus.CANCELLED) => true,
        (TicketStatus.SERVING, TicketStatus.COMPLETED) => true,
        _ => false
    };
}