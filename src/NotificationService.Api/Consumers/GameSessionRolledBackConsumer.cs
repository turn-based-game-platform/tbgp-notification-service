using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameSessionRolledBackConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<GameSessionRolledBackEvent>
{
    public async Task Consume(ConsumeContext<GameSessionRolledBackEvent> context)
    {
        var msg = context.Message;

        // A rollback is a state change like a turn: each participant gets THEIR OWN view of the restored
        // state through the same client method, so a client handles both by simply replacing its view.
        foreach (var v in msg.Views)
        {
            await hub.Clients.Group(NotificationGroups.User(v.PlayerId)).OnGameStateChanged(new GameStateChangedPush
            {
                EventId = msg.EventId,
                Trigger = GameStateTrigger.RolledBack,
                GameSessionId = msg.GameSessionId,
                GameType = msg.GameType,
                StepNumber = msg.StepNumber,
                CurrentTurnParticipantId = msg.CurrentTurnParticipantId,
                View = v.View
            }, context.CancellationToken);
        }

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new GameSessionRolledBackFeedEntry
        {
            EventType = AdminFeedEventType.GameSessionRolledBack,
            EventId = msg.EventId,
            GameSessionId = msg.GameSessionId,
            StepNumber = msg.StepNumber
        }, context.CancellationToken);
    }
}
