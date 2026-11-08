using System.Text.Json;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// A push is not part of the transaction, so it may rarely arrive twice, and a client drops a repeat by the id of its
/// event: every push of every event carries it, to the player and to the admin feed alike.
/// </summary>
[TestFixture]
public sealed class PushEventIdTests
{
    [TestCaseSource(nameof(EveryEvent))]
    public async Task EveryPush_ShouldCarryTheIdOfItsEvent(IntegrationEvent integrationEvent)
    {
        var hub = Substitute.For<IHubContext<NotificationsHub>>();
        var group = Substitute.For<IClientProxy>();
        hub.Clients.Group(Arg.Any<string>()).Returns(group);
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumers(typeof(MessageSentConsumer).Assembly))
            .AddSingleton(hub)
            .BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        // As an object, so it goes out as its own type and not as the base record.
        await harness.Bus.Publish((object)integrationEvent);

        Assert.That(await harness.Consumed.Any(), Is.True);
        var pushes = group.ReceivedCalls()
            .Select(call => JsonSerializer.SerializeToElement(((object?[])call.GetArguments()[1]!)[0]))
            .ToList();
        pushes.Should().HaveCountGreaterThan(1, "the player's push and the admin feed");
        pushes.Should().OnlyContain(push => push.GetProperty("EventId").GetGuid() == integrationEvent.EventId);
        await harness.Stop();
    }

    private static IEnumerable<TestCaseData> EveryEvent()
    {
        var player = Id();
        GameParticipantView[] views = [new(player, JsonSerializer.SerializeToElement(new { owner = player }))];

        yield return Case(new MessageSentEvent
        {
            EventId = Id(),
            ConversationId = Id(),
            MessageId = Id(),
            SenderId = Id(),
            RecipientId = player,
            BodyPreview = "Hello!",
            SentAtUtc = DateTime.UtcNow
        });
        yield return Case(new InviteCreatedEvent
        {
            EventId = Id(),
            InviteId = Id(),
            ConversationId = Id(),
            InviterId = Id(),
            InviteeId = player,
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5)
        });
        yield return Case(new InviteAcceptedEvent { EventId = Id(), InviteId = Id(), ConversationId = Id(), InviterId = Id(), InviteeId = player });
        yield return Case(new InviteDeclinedEvent { EventId = Id(), InviteId = Id(), ConversationId = Id(), InviterId = Id(), InviteeId = player });
        yield return Case(new InviteCancelledEvent { EventId = Id(), InviteId = Id(), ConversationId = Id(), InviterId = Id(), InviteeId = player });
        yield return Case(new InviteExpiredEvent { EventId = Id(), InviteId = Id(), ConversationId = Id(), InviterId = Id(), InviteeId = player });
        yield return Case(new SystemBroadcastSentEvent
        {
            EventId = Id(),
            ConversationId = Id(),
            MessageId = Id(),
            BodyPreview = "Maintenance",
            IssuedByAdminId = Id()
        });
        yield return Case(new GameSessionStartedEvent
        {
            EventId = Id(),
            GameSessionId = Id(),
            GameType = "reversi",
            OriginType = "Invite",
            OriginId = Id(),
            ParticipantIds = [player],
            FirstTurnParticipantId = player,
            Views = views
        });
        yield return Case(new GameTurnMadeEvent
        {
            EventId = Id(),
            GameSessionId = Id(),
            GameType = "reversi",
            StepNumber = 1,
            ActedByParticipantId = player,
            Action = "Move",
            NextTurnParticipantId = player,
            Views = views
        });
        yield return Case(new GameSessionRolledBackEvent
        {
            EventId = Id(),
            GameSessionId = Id(),
            GameType = "reversi",
            StepNumber = 1,
            CurrentTurnParticipantId = player,
            Views = views
        });
        yield return Case(new GameSessionFinishedEvent
        {
            EventId = Id(),
            GameSessionId = Id(),
            FinalStatus = "Decided",
            Reason = "MoreDiscs",
            ParticipantIds = [player],
            Results = [new GameParticipantResult(player, "Won", 1, null)]
        });
        yield return Case(new UserBannedEvent { EventId = Id(), PlayerId = player, Reason = "Griefing", BannedByAdminId = Id() });
    }

    private static TestCaseData Case(IntegrationEvent integrationEvent)
        => new TestCaseData(integrationEvent).SetArgDisplayNames(integrationEvent.GetType().Name);

    private static Guid Id() => Guid.CreateVersion7();
}
