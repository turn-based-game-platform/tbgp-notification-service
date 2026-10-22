namespace TurnBasedGame.NotificationService.Api.Data;

/// <summary>
/// Append-only record of already-processed integration events, keyed by EventId.
/// Enables idempotent consumption: RabbitMQ delivers at-least-once, this table turns
/// it into effectively-once SignalR pushes.
/// </summary>
public sealed class ProcessedEvent
{
    public Guid EventId { get; set; }
    public DateTime ProcessedAtUtc { get; set; }
}
