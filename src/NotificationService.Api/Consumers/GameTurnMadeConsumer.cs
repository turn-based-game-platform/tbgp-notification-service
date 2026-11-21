using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameTurnMadeConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<GameTurnMadeEvent>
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
            await hub.Clients.Group(NotificationGroups.User(v.PlayerId)).OnGameStateChanged(new GameStateChangedPush
            {
                EventId = msg.EventId,
                Trigger = GameStateTrigger.TurnMade,
                GameSessionId = msg.GameSessionId,
                GameType = msg.GameType,
                StepNumber = msg.StepNumber,
                ActedByParticipantId = msg.ActedByParticipantId,
                CurrentTurnParticipantId = msg.NextTurnParticipantId,
                View = v.View
            }, context.CancellationToken);
        }

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new GameTurnMadeFeedEntry
        {
            EventType = AdminFeedEventType.GameTurnMade,
            EventId = msg.EventId,
            GameSessionId = msg.GameSessionId,
            StepNumber = msg.StepNumber,
            ActedByParticipantId = msg.ActedByParticipantId,
            Action = msg.Action
        }, context.CancellationToken);
    }
}
