using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace TurnBasedGame.NotificationService.Api.Data;

/// <summary>
/// The service owns no business data: this database holds only the bus's own tables — the consumer inbox, which
/// recognises a redelivered event (spec §2.4), and the outbox it comes with.
/// </summary>
public sealed class NotificationDbContext(DbContextOptions<NotificationDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.AddTransactionalOutboxEntities();
    }
}
