namespace TurnBasedGame.NotificationService.Api.Deduplication;

/// <summary>
/// Tracks which integration events have already been processed, keyed by EventId.
/// </summary>
public interface IEventDeduplicator
{
    Task<bool> IsProcessedAsync(Guid eventId, CancellationToken ct = default);
    Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default);
}
