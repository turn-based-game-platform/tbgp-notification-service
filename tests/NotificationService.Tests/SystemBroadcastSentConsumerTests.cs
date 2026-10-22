using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

[TestFixture]
public class SystemBroadcastSentConsumerTests
{
    [Test]
    public async Task Should_consume_SystemBroadcastSentEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<SystemBroadcastSentConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new SystemBroadcastSentEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            MessageId = Guid.CreateVersion7(),
            BodyPreview = "Maintenance at 22:00 UTC",
            IssuedByAdminId = Guid.CreateVersion7()
        });

        Assert.That(await harness.Consumed.Any<SystemBroadcastSentEvent>(), Is.True);
        await harness.Stop();
    }
}
