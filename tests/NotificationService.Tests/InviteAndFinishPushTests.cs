using System.Collections.Concurrent;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// The invite's pushes and a finished game's, on the consumer path (in-memory bus, no RabbitMQ): each client method by its
/// name reaches the players its event names — and no one else but the admin feed.
/// </summary>
[TestFixture]
public class InviteAndFinishPushTests
{
    private static readonly Guid Inviter = Guid.CreateVersion7();
    private static readonly Guid Invitee = Guid.CreateVersion7();

    [Test]
    public async Task AnInviteCreated_ShouldReachTheInviteeAlone()
    {
        var hub = new RecordingHub();

        await ConsumeAsync(typeof(InviteCreatedConsumer), hub, new InviteCreatedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            InviteId = Guid.CreateVersion7(),
            ConversationId = Guid.CreateVersion7(),
            InviterId = Inviter,
            InviteeId = Invitee,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10)
        });

        await hub.Of(NotificationGroups.User(Invitee)).Received(1)
            .OnInviteReceived(Arg.Is<InviteReceivedPush>(push => push.InviterId == Inviter), Arg.Any<CancellationToken>());
        Assert.That(hub.Groups, Is.EquivalentTo(new[] { NotificationGroups.User(Invitee), NotificationGroups.AdminMonitoring }));
    }

    private static IEnumerable<TestCaseData> InviteOutcomes()
    {
        yield return Outcome(typeof(InviteAcceptedConsumer), InviteStatus.Accepted,
            (id, conversation) => new InviteAcceptedEvent { InviteId = id, ConversationId = conversation, InviterId = Inviter, InviteeId = Invitee });
        yield return Outcome(typeof(InviteDeclinedConsumer), InviteStatus.Declined,
            (id, conversation) => new InviteDeclinedEvent { InviteId = id, ConversationId = conversation, InviterId = Inviter, InviteeId = Invitee });
        yield return Outcome(typeof(InviteCancelledConsumer), InviteStatus.Cancelled,
            (id, conversation) => new InviteCancelledEvent { InviteId = id, ConversationId = conversation, InviterId = Inviter, InviteeId = Invitee });
        yield return Outcome(typeof(InviteExpiredConsumer), InviteStatus.Expired,
            (id, conversation) => new InviteExpiredEvent { InviteId = id, ConversationId = conversation, InviterId = Inviter, InviteeId = Invitee });

        static TestCaseData Outcome(Type consumer, InviteStatus status, Func<Guid, Guid, IntegrationEvent> make) =>
            new TestCaseData(consumer, status, make).SetArgDisplayNames(status.ToString());
    }

    [TestCaseSource(nameof(InviteOutcomes))]
    public async Task AnInvitesOutcome_ShouldReachBothItsPlayers_WithItsStatus(
        Type consumer, InviteStatus status, Func<Guid, Guid, IntegrationEvent> make)
    {
        var hub = new RecordingHub();
        var inviteId = Guid.CreateVersion7();

        await ConsumeAsync(consumer, hub, make(inviteId, Guid.CreateVersion7()) with
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow
        });

        foreach (var player in new[] { Inviter, Invitee })
        {
            await hub.Of(NotificationGroups.User(player)).Received(1).OnInviteStatusChanged(
                Arg.Is<InviteStatusChangedPush>(push => push.InviteId == inviteId && push.Status == status),
                Arg.Any<CancellationToken>());
        }

        Assert.That(hub.Groups, Is.EquivalentTo(new[]
        {
            NotificationGroups.User(Inviter), NotificationGroups.User(Invitee), NotificationGroups.AdminMonitoring
        }));
    }

    [Test]
    public async Task AGameFinished_ShouldReachEachParticipantAlone()
    {
        var hub = new RecordingHub();
        var sessionId = Guid.CreateVersion7();
        var participants = new[] { Guid.CreateVersion7(), Guid.CreateVersion7() };

        await ConsumeAsync(typeof(GameSessionFinishedConsumer), hub, new GameSessionFinishedEvent
        {
            EventId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            GameSessionId = sessionId,
            FinalStatus = "Finished",
            ParticipantIds = participants
        });

        foreach (var participant in participants)
        {
            await hub.Of(NotificationGroups.User(participant)).Received(1).OnSessionFinished(
                Arg.Is<SessionFinishedPush>(push => push.GameSessionId == sessionId), Arg.Any<CancellationToken>());
        }

        Assert.That(hub.Groups, Is.EquivalentTo(participants.Select(NotificationGroups.User).Append(NotificationGroups.AdminMonitoring)));
    }

    private static async Task ConsumeAsync(Type consumer, RecordingHub hub, IntegrationEvent message)
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer(consumer))
            .AddSingleton(hub.Context)
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        await harness.Bus.Publish((object)message);
        Assert.That(await harness.Consumed.Any(context => context.MessageObject.GetType() == message.GetType() && context.Exception is null), Is.True);
        await harness.Stop();
    }

    /// <summary>A hub whose every group is a substitute of its own, kept by name: the groups a consumer pushed to.</summary>
    private sealed class RecordingHub
    {
        private readonly ConcurrentDictionary<string, INotificationsClient> _groups = new();

        public RecordingHub() =>
            Context.Clients.Group(Arg.Any<string>())
                .Returns(call => _groups.GetOrAdd(call.Arg<string>(), _ => Substitute.For<INotificationsClient>()));

        public IHubContext<NotificationsHub, INotificationsClient> Context { get; } =
            Substitute.For<IHubContext<NotificationsHub, INotificationsClient>>();

        public IReadOnlyCollection<string> Groups => [.. _groups.Keys];

        public INotificationsClient Of(string group) => _groups[group];
    }
}
