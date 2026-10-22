using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

[TestFixture]
public class InviteConsumersTests
{
    [Test]
    public async Task Should_consume_InviteCreatedEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<InviteCreatedConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new InviteCreatedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            InviteId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            InviterId = Guid.CreateVersion7(),
            InviteeId = Guid.CreateVersion7(),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
        });

        Assert.That(await harness.Consumed.Any<InviteCreatedEvent>(), Is.True);
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_InviteAcceptedEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<InviteAcceptedConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new InviteAcceptedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            InviteId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            InviterId = Guid.CreateVersion7(),
            InviteeId = Guid.CreateVersion7()
        });

        Assert.That(await harness.Consumed.Any<InviteAcceptedEvent>(), Is.True);
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_InviteDeclinedEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<InviteDeclinedConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new InviteDeclinedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            InviteId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            InviterId = Guid.CreateVersion7(),
            InviteeId = Guid.CreateVersion7()
        });

        Assert.That(await harness.Consumed.Any<InviteDeclinedEvent>(), Is.True);
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_InviteCancelledEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<InviteCancelledConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new InviteCancelledEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            InviteId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            InviterId = Guid.CreateVersion7(),
            InviteeId = Guid.CreateVersion7()
        });

        Assert.That(await harness.Consumed.Any<InviteCancelledEvent>(), Is.True);
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_InviteExpiredEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<InviteExpiredConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new InviteExpiredEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            InviteId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            InviterId = Guid.CreateVersion7(),
            InviteeId = Guid.CreateVersion7()
        });

        Assert.That(await harness.Consumed.Any<InviteExpiredEvent>(), Is.True);
        await harness.Stop();
    }
}
