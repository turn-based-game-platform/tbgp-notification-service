using MassTransit;
using Platform.Shared.Contracts;
using TurnBasedGame.NotificationService.Api.Deduplication;

namespace TurnBasedGame.NotificationService.Api.Consumers;

/// <summary>
/// Base for all notification consumers. Enforces idempotency by EventId: skips
/// already-processed events and marks new ones processed after a successful push.
/// </summary>
public abstract class BaseNotificationConsumer<T>(IEventDeduplicator deduplicator) : IConsumer<T>
    where T : class
{
    public async Task Consume(ConsumeContext<T> context)
    {
        if (context.Message is IntegrationEvent evt
            && await deduplicator.IsProcessedAsync(evt.EventId, context.CancellationToken))
        {
            return;
        }

        await HandleAsync(context);

        if (context.Message is IntegrationEvent processed)
        {
            await deduplicator.MarkProcessedAsync(processed.EventId, context.CancellationToken);
        }
    }

    protected abstract Task HandleAsync(ConsumeContext<T> context);
}
