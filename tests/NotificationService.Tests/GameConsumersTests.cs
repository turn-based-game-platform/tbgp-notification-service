using System.Text.Json;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Testing;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

[TestFixture]
public class GameConsumersTests
{
    [Test]
    public async Task GameSessionStarted_ShouldPush_EachParticipantTheirOwnStartingView()
    {
        TestLog.Arrange("two players and a hub that records each personal group");
        var (p1, p2) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var routing = new HubRouting(p1, p2);
        await using var provider = Build<GameSessionStartedConsumer>(routing.Hub);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        TestLog.Act("a game-started event is published, carrying a per-player view");
        await harness.Bus.Publish(new GameSessionStartedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            GameSessionId = Guid.CreateVersion7(),
            GameType = "reversi",
            OriginType = "Invite",
            OriginId = Guid.CreateVersion7(),
            ParticipantIds = new[] { p1, p2 },
            FirstTurnParticipantId = p1,
            Views = Views(p1, p2)
        });

        TestLog.Assert("each personal group received only its own view; the admin feed too");
        Assert.That(await harness.Consumed.Any<GameSessionStartedEvent>(), Is.True);
        await routing.AssertEachGotOnlyTheirOwnView("OnSessionStarted");
        await routing.Admin.Received().SendCoreAsync("OnAdminFeedUpdated", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
        await harness.Stop();
    }

    [Test]
    public async Task GameTurnMade_ShouldPush_EachParticipantTheirOwnView()
    {
        TestLog.Arrange("two players and a hub that records each personal group");
        var (p1, p2) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var routing = new HubRouting(p1, p2);
        await using var provider = Build<GameTurnMadeConsumer>(routing.Hub);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        TestLog.Act("a turn-made event is published, carrying a per-player view");
        await harness.Bus.Publish(new GameTurnMadeEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            GameSessionId = Guid.CreateVersion7(),
            GameType = "battleship",
            StepNumber = 4,
            ActedByParticipantId = p1,
            Action = "Move",
            NextTurnParticipantId = p1,
            Views = Views(p1, p2)
        });

        TestLog.Assert("each personal group received only its own view; the admin feed too");
        Assert.That(await harness.Consumed.Any<GameTurnMadeEvent>(), Is.True);
        // The anti-cheat routing: each personal group receives exactly its own view, never the other's.
        await routing.AssertEachGotOnlyTheirOwnView("OnGameStateChanged", expectedTrigger: "TurnMade");
        await routing.Admin.Received().SendCoreAsync("OnAdminFeedUpdated", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
        await harness.Stop();
    }

    [Test]
    public async Task GameSessionRolledBack_ShouldPush_EachParticipantTheirOwnRestoredView()
    {
        TestLog.Arrange("two players and a hub that records each personal group");
        var (p1, p2) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        var routing = new HubRouting(p1, p2);
        await using var provider = Build<GameSessionRolledBackConsumer>(routing.Hub);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        TestLog.Act("a rolled-back event is published, carrying each player's restored view");
        await harness.Bus.Publish(new GameSessionRolledBackEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            GameSessionId = Guid.CreateVersion7(),
            GameType = "tictactoe",
            StepNumber = 1,
            CurrentTurnParticipantId = p2,
            Views = Views(p1, p2)
        });

        TestLog.Assert("each personal group received only its own restored view; the admin feed too");
        Assert.That(await harness.Consumed.Any<GameSessionRolledBackEvent>(), Is.True);
        // Same client method as a turn — a client handles both by replacing its view.
        await routing.AssertEachGotOnlyTheirOwnView("OnGameStateChanged", expectedTrigger: "RolledBack");
        await routing.Admin.Received().SendCoreAsync("OnAdminFeedUpdated", Arg.Any<object?[]>(), Arg.Any<CancellationToken>());
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_GameSessionFinishedEvent()
    {
        await using var provider = Build<GameSessionFinishedConsumer>(Substitute.For<IHubContext<NotificationsHub>>());
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var winner = Guid.CreateVersion7();
        var loser = Guid.CreateVersion7();
        await harness.Bus.Publish(new GameSessionFinishedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = Guid.CreateVersion7(),
            GameSessionId = Guid.CreateVersion7(),
            FinalStatus = "Decided",
            Reason = "AllShipsSunk",
            ParticipantIds = new[] { winner, loser },
            Results = new[]
            {
                new GameParticipantResult(winner, "Won", 1, null),
                new GameParticipantResult(loser, "Lost", 2, null)
            }
        });

        Assert.That(await harness.Consumed.Any<GameSessionFinishedEvent>(), Is.True);
        await harness.Stop();
    }

    [Test]
    public async Task Should_consume_UserBannedEvent()
    {
        await using var provider = Build<UserBannedConsumer>(Substitute.For<IHubContext<NotificationsHub>>());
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

    private static ServiceProvider Build<TConsumer>(IHubContext<NotificationsHub> hub) where TConsumer : class, IConsumer
        => new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<TConsumer>())
            .AddSingleton(hub)
            .AddSingleton<IEventDeduplicator>(Substitute.For<IEventDeduplicator>())
            .BuildServiceProvider(true);

    // A distinct structured view per player, tagged with its owner, as game-service publishes them.
    private static GameParticipantView[] Views(Guid p1, Guid p2) =>
    [
        new GameParticipantView(p1, JsonSerializer.SerializeToElement(new { owner = p1 })),
        new GameParticipantView(p2, JsonSerializer.SerializeToElement(new { owner = p2 }))
    ];

    /// <summary>A hub whose personal groups (and the admin feed) are separate recording proxies.</summary>
    private sealed class HubRouting
    {
        private readonly Guid _p1;
        private readonly Guid _p2;
        private readonly IClientProxy _p1Proxy = Substitute.For<IClientProxy>();
        private readonly IClientProxy _p2Proxy = Substitute.For<IClientProxy>();

        public HubRouting(Guid p1, Guid p2)
        {
            (_p1, _p2) = (p1, p2);
            Hub.Clients.Group($"user:{p1}").Returns(_p1Proxy);
            Hub.Clients.Group($"user:{p2}").Returns(_p2Proxy);
            Hub.Clients.Group("admin:monitoring").Returns(Admin);
        }

        public IHubContext<NotificationsHub> Hub { get; } = Substitute.For<IHubContext<NotificationsHub>>();
        public IClientProxy Admin { get; } = Substitute.For<IClientProxy>();

        public async Task AssertEachGotOnlyTheirOwnView(string method, string? expectedTrigger = null)
        {
            await _p1Proxy.Received(1).SendCoreAsync(method,
                Arg.Is<object?[]>(args => Owner(args) == _p1 && Trigger(args) == expectedTrigger), Arg.Any<CancellationToken>());
            await _p2Proxy.Received(1).SendCoreAsync(method,
                Arg.Is<object?[]>(args => Owner(args) == _p2 && Trigger(args) == expectedTrigger), Arg.Any<CancellationToken>());
        }

        private static Guid Owner(object?[] args)
            => JsonSerializer.SerializeToElement(args[0]).GetProperty("View").GetProperty("owner").GetGuid();

        private static string? Trigger(object?[] args)
            => JsonSerializer.SerializeToElement(args[0]).TryGetProperty("Trigger", out var trigger) ? trigger.GetString() : null;
    }
}
