using Microsoft.EntityFrameworkCore;

namespace TurnBasedGame.NotificationService.Api.Data;

/// <summary>
/// Utility database for delivery deduplication only (spec §2.4). No business domain —
/// the notification service owns no business data, just the processed-event journal.
/// </summary>
public sealed class NotificationDbContext : DbContext
{
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    public NotificationDbContext(DbContextOptions<NotificationDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(NotificationDbContext).Assembly);
    }
}
