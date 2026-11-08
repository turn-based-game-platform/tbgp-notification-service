using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameTurnMadeConsumer(IHubContext<NotificationsHub> hub) : IConsumer<GameTurnMadeEvent>
{
    public async Task Consume(ConsumeContext<GameTurnMadeEvent> context)
    {
        var msg = context.Message;

        // Realtime per-player push: each participant gets THEIR OWN server-filtered view (hidden info
        // already stripped by the game processor) to their personal group. The View is structured JSON in
        // the game's own view contract; the client picks its renderer by GameType and reads it as that
        // game's view type. Multi-device: user:{id} spans all of a player's connections.
        foreach (var v in msg.Views)
        {
            await hub.Clients.Group(NotificationGroups.User(v.PlayerId)).SendAsync("OnGameStateChanged", new
            {
                Trigger = "TurnMade",
                msg.EventId,
                msg.GameSessionId,
                msg.GameType,
                msg.StepNumber,
                msg.ActedByParticipantId,
                CurrentTurnParticipantId = msg.NextTurnParticipantId,
                v.View
            }, context.CancellationToken);
        }

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "GameTurnMade",
            msg.EventId,
            msg.GameSessionId,
            msg.StepNumber,
            msg.ActedByParticipantId,
            msg.Action
        }, context.CancellationToken);
    }
}
