using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// Verifies the full consumer path (in-memory bus, no RabbitMQ): publish → dedup guard →
/// SignalR push to the correct group and client method.
/// </summary>
[TestFixture]
public class MessageSentConsumerPushTests
{
    [Test]
    public async Task MessageSent_ShouldPushToRecipientGroup_AndAdminFeed()
    {
        var hubContext = Substitute.For<IHubContext<NotificationsHub>>();
        var clients = Substitute.For<IHubClients>();
        var proxy = Substitute.For<IClientProxy>();
        hubContext.Clients.Returns(clients);
        clients.Group(Arg.Any<string>()).Returns(proxy);

        var dedup = Substitute.For<IEventDeduplicator>();
        dedup.IsProcessedAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(false);

        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<MessageSentConsumer>())
            .AddSingleton(hubContext)
            .AddSingleton(dedup)
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var recipientId = Guid.CreateVersion7();
        await harness.Bus.Publish(new MessageSentEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            MessageId = Guid.CreateVersion7(),
            SenderId = Guid.CreateVersion7(),
            RecipientId = recipientId,
            BodyPreview = "Hello!",
            SentAtUtc = DateTime.UtcNow
        });

        Assert.That(await harness.Consumed.Any<MessageSentEvent>(), Is.True);

        // Push to the recipient's personal group.
        clients.Received(1).Group($"user:{recipientId}");
        await proxy.Received(1).SendCoreAsync("OnMessageReceived", Arg.Any<object[]>(), Arg.Any<CancellationToken>());

        // Admin monitoring feed.
        clients.Received(1).Group("admin:monitoring");
        await proxy.Received(1).SendCoreAsync("OnAdminFeedUpdated", Arg.Any<object[]>(), Arg.Any<CancellationToken>());

        await harness.Stop();
    }

    [Test]
    public async Task DuplicateEvent_ShouldSkipPush()
    {
        var hubContext = Substitute.For<IHubContext<NotificationsHub>>();
        var clients = Substitute.For<IHubClients>();
        var proxy = Substitute.For<IClientProxy>();
        hubContext.Clients.Returns(clients);
        clients.Group(Arg.Any<string>()).Returns(proxy);

        // Simulate an already-processed event.
        var dedup = Substitute.For<IEventDeduplicator>();
        dedup.IsProcessedAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);

        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<MessageSentConsumer>())
            .AddSingleton(hubContext)
            .AddSingleton(dedup)
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new MessageSentEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            MessageId = Guid.CreateVersion7(),
            SenderId = Guid.CreateVersion7(),
            RecipientId = Guid.CreateVersion7(),
            BodyPreview = "Hello!",
            SentAtUtc = DateTime.UtcNow
        });

        Assert.That(await harness.Consumed.Any<MessageSentEvent>(), Is.True);

        // No SignalR push should happen for a duplicate.
        clients.DidNotReceive().Group(Arg.Any<string>());
        await proxy.DidNotReceive().SendCoreAsync(Arg.Any<string>(), Arg.Any<object[]>(), Arg.Any<CancellationToken>());

        await harness.Stop();
    }
}
