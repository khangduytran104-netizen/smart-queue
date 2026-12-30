using SmartQueue.Contracts.Events;

namespace SmartQueue.Server.Modules.Queue.Messaging;

public interface IQueueEventPublisher
{
    Task PublishAsync(QueueEventEnvelope envelope, CancellationToken cancellationToken = default);
}

public sealed class PostCommitQueueNotifier(IQueueEventPublisher publisher)
{
    public Task NotifyAfterCommitAsync(QueueEventEnvelope envelope, CancellationToken cancellationToken = default)
        => publisher.PublishAsync(envelope, cancellationToken);
}