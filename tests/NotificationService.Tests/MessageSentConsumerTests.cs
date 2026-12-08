using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

[TestFixture]
public class MessageSentConsumerTests
{
    [Test]
    public async Task Should_consume_MessageSentEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<MessageSentConsumer>())
            .AddSingleton<IHubContext<NotificationsHub, INotificationsClient>>(Substitute.For<IHubContext<NotificationsHub, INotificationsClient>>())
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

        Assert.That(await harness.Consumed.Any<MessageSentEvent>(message => message.Exception is null), Is.True);
        await harness.Stop();
    }
}
