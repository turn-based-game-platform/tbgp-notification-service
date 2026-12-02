using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// Verifies the consumer path (in-memory bus, no RabbitMQ): publish → SignalR push to the correct group and
/// client method.
/// </summary>
[TestFixture]
public class MessageSentConsumerPushTests
{
    [Test]
    public async Task MessageSent_ShouldPushToRecipientGroup_AndAdminFeed()
    {
        var recipientId = Guid.CreateVersion7();
        var hubContext = Substitute.For<IHubContext<NotificationsHub, INotificationsClient>>();
        var recipient = Substitute.For<INotificationsClient>();
        var adminFeed = Substitute.For<INotificationsClient>();
        hubContext.Clients.Group($"user:{recipientId}").Returns(recipient);
        hubContext.Clients.Group("admin:monitoring").Returns(adminFeed);

        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<MessageSentConsumer>())
            .AddSingleton(hubContext)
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
            RecipientId = recipientId,
            BodyPreview = "Hello!",
            SentAtUtc = DateTime.UtcNow
        });

        Assert.That(await harness.Consumed.Any<MessageSentEvent>(message => message.Exception is null), Is.True);

        // Push to the recipient's personal group.
        await recipient.Received(1).OnMessageReceived(Arg.Is<MessageReceivedPush>(push => push.BodyPreview == "Hello!"), Arg.Any<CancellationToken>());

        // Admin monitoring feed.
        await adminFeed.Received(1).OnAdminFeedUpdated(
            Arg.Is<AdminFeedEntry>(entry => entry.EventType == AdminFeedEventType.MessageSent),
            Arg.Any<CancellationToken>());

        await harness.Stop();
    }
}
