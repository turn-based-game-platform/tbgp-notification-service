using Microsoft.EntityFrameworkCore;
using TurnBasedGame.NotificationService.Api.Data;

namespace TurnBasedGame.NotificationService.Api.Deduplication;

public sealed class EventDeduplicator(NotificationDbContext db) : IEventDeduplicator
{
    public async Task<bool> IsProcessedAsync(Guid eventId, CancellationToken ct = default)
        => await db.ProcessedEvents.AnyAsync(e => e.EventId == eventId, ct);

    public async Task MarkProcessedAsync(Guid eventId, CancellationToken ct = default)
    {
        // INSERT ... ON CONFLICT DO NOTHING — safe under concurrent duplicate delivery.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO processed_events (event_id, processed_at_utc) VALUES ({eventId}, {DateTime.UtcNow}) ON CONFLICT (event_id) DO NOTHING",
            ct);
    }
}
