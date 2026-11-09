using System.Buffers;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Protocol;
using Platform.Shared.Web;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// The pushes are the frontend's contract: the names of the client methods, and each payload as it goes over the
/// wire through the hub protocol the service configures.
/// </summary>
[TestFixture]
public sealed class PushContractTests
{
    [Test]
    public void TheClientMethods_ShouldKeepTheNamesTheFrontendSubscribesTo()
    {
        typeof(INotificationsClient).GetMethods().Select(method => method.Name).Should().BeEquivalentTo(
            "OnMessageReceived",
            "OnInviteReceived",
            "OnInviteStatusChanged",
            "OnGameStateChanged",
            "OnSessionStarted",
            "OnSessionFinished",
            "OnSystemBroadcast",
            "OnUserBanned",
            "OnAdminFeedUpdated");
    }

    [Test]
    public void EveryClientMethod_ShouldTakeTheTokenOfItsWrite_Last()
    {
        typeof(INotificationsClient).GetMethods().Should().OnlyContain(
            method => method.GetParameters().Last().ParameterType == typeof(CancellationToken));
    }

    [Test]
    public async Task TheToken_ShouldReachTheWrite_AndNotTheClient()
    {
        var lifetimeManager = Substitute.For<HubLifetimeManager<NotificationsHub>>();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSignalR();
        services.AddSingleton(lifetimeManager);
        using var provider = services.BuildServiceProvider();
        var hub = provider.GetRequiredService<IHubContext<NotificationsHub, INotificationsClient>>();
        using var cancellation = new CancellationTokenSource();

        await hub.Clients.Group("a-group").OnUserBanned(
            new UserBannedPush { EventId = Guid.CreateVersion7(), PlayerId = Guid.CreateVersion7(), Reason = "Griefing" },
            cancellation.Token);

        await lifetimeManager.Received(1).SendGroupAsync(
            "a-group",
            nameof(INotificationsClient.OnUserBanned),
            Arg.Is<object?[]>(arguments => arguments.Length == 1),
            cancellation.Token);
    }

    [Test]
    public void AnAdminFeedEntry_ShouldGoOverTheWire_WithTheFieldsOfItsOwnType()
    {
        var eventId = Guid.CreateVersion7();
        var inviteId = Guid.CreateVersion7();

        var frame = OverTheWire(nameof(INotificationsClient.OnAdminFeedUpdated), new InviteFeedEntry
        {
            EventType = AdminFeedEventType.InviteAccepted,
            EventId = eventId,
            InviteId = inviteId,
            ConversationId = Guid.CreateVersion7(),
            InviterId = Guid.CreateVersion7(),
            InviteeId = Guid.CreateVersion7()
        });

        frame.GetProperty("target").GetString().Should().Be("OnAdminFeedUpdated");
        var entry = frame.GetProperty("arguments")[0];
        entry.GetProperty("eventType").GetString().Should().Be("InviteAccepted", "an enum goes by its name");
        entry.GetProperty("eventId").GetGuid().Should().Be(eventId);
        entry.GetProperty("inviteId").GetGuid().Should().Be(inviteId, "the argument is declared as the base record");
    }

    [Test]
    public void ARollback_ShouldGoOverTheWire_WithAnExplicitNullForWhoActed()
    {
        var push = new GameStateChangedPush
        {
            EventId = Guid.CreateVersion7(),
            Trigger = GameStateTrigger.RolledBack,
            GameSessionId = Guid.CreateVersion7(),
            GameType = "reversi",
            StepNumber = 3,
            CurrentTurnParticipantId = Guid.CreateVersion7(),
            View = JsonSerializer.SerializeToElement(new { cells = 8 })
        };

        var payload = OverTheWire(nameof(INotificationsClient.OnGameStateChanged), push).GetProperty("arguments")[0];

        payload.GetProperty("trigger").GetString().Should().Be("RolledBack");
        payload.GetProperty("actedByParticipantId").ValueKind.Should().Be(JsonValueKind.Null);
        payload.GetProperty("view").GetProperty("cells").GetInt32().Should().Be(8);
    }

    private static JsonElement OverTheWire(string target, object payload)
    {
        var services = new ServiceCollection();
        services.AddPlatformJson();
        services.AddSignalR().AddPlatformJsonProtocol();
        using var provider = services.BuildServiceProvider();
        var protocol = provider.GetServices<IHubProtocol>().Single(candidate => candidate.Name == "json");

        var frame = new ArrayBufferWriter<byte>();
        protocol.WriteMessage(new InvocationMessage(target, [payload]), frame);

        // A frame ends with the protocol's record separator.
        return JsonDocument.Parse(frame.WrittenMemory[..^1]).RootElement.Clone();
    }
}
