using MassTransit;
using Platform.Shared.Contracts;

namespace TurnBasedGame.NotificationService.Api.Deduplication;

/// <summary>
/// Consume filter that skips already-processed events (idempotency by EventId).
/// Applied to every Kafka topic endpoint. If the consumer throws, the event is not
/// marked processed, so MassTransit retries re-run the full pipe.
/// </summary>
public sealed class EventDeduplicationFilter<T>(IEventDeduplicator deduplicator) : IFilter<ConsumeContext<T>>
    where T : class
{
    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        if (context.Message is IntegrationEvent evt)
        {
            if (await deduplicator.IsProcessedAsync(evt.EventId, context.CancellationToken))
            {
                return;
            }

            await next.Send(context);

            await deduplicator.MarkProcessedAsync(evt.EventId, context.CancellationToken);
        }
        else
        {
            await next.Send(context);
        }
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("event-deduplication");
}