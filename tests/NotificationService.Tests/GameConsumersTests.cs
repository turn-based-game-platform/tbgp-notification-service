using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.GameService;
using Platform.Shared.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

[TestFixture]
public class GameConsumersTests
{
    [Test]
    public async Task Should_consume_GameSessionStartedEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<GameSessionStartedConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new GameSessionStartedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            GameSessionId = Guid.CreateVersion7(),
            OriginType = "Invite",
            OriginId = Guid.CreateVersion7(),
            ParticipantIds = new[] { Guid.CreateVersion7(), Guid.CreateVersion7() },
            FirstTurnParticipantId = Guid.CreateVersion7()
        });

        Assert.That(await harness.Consumed.Any<GameSessionStartedEvent>(), Is.True);
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_GameTurnMadeEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<GameTurnMadeConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new GameTurnMadeEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            GameSessionId = Guid.CreateVersion7(),
            StepNumber = 1,
            ActedByParticipantId = Guid.CreateVersion7(),
            Action = "EndTurn",
            NextTurnParticipantId = Guid.CreateVersion7()
        });

        Assert.That(await harness.Consumed.Any<GameTurnMadeEvent>(), Is.True);
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_GameSessionFinishedEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<GameSessionFinishedConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new GameSessionFinishedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            GameSessionId = Guid.CreateVersion7(),
            FinalStatus = "Finished",
            ParticipantIds = new[] { Guid.CreateVersion7(), Guid.CreateVersion7() }
        });

        Assert.That(await harness.Consumed.Any<GameSessionFinishedEvent>(), Is.True);
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_UserBannedEvent()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<UserBannedConsumer>())
            .AddSingleton<IHubContext<NotificationsHub>>(Substitute.For<IHubContext<NotificationsHub>>())
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(new UserBannedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            PlayerId = Guid.CreateVersion7(),
            Reason = "Griefing",
            BannedByAdminId = Guid.CreateVersion7()
        });

        Assert.That(await harness.Consumed.Any<UserBannedEvent>(), Is.True);
        await harness.Stop();
    }
}
