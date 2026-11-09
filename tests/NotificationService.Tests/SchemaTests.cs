using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TurnBasedGame.NotificationService.Api;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// The service owns no data: its database holds only the bus's own tables, the inbox that recognises a redelivered
/// event and the outbox it comes with. Read from the model the migrations are generated from; no database needed.
/// </summary>
[TestFixture]
public sealed class SchemaTests
{
    [Test]
    public void TheDatabase_ShouldHoldOnlyTheBusTables()
    {
        using var context = new NotificationDbContextFactory().CreateDbContext([]);

        context.Model.GetEntityTypes().Select(entity => entity.GetTableName())
            .Should().BeEquivalentTo("inbox_state", "outbox_message", "outbox_state");
    }
}
