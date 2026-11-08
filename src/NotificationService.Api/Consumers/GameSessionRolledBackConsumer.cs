using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameSessionRolledBackConsumer(IHubContext<NotificationsHub> hub) : IConsumer<GameSessionRolledBackEvent>
{
    public async Task Consume(ConsumeContext<GameSessionRolledBackEvent> context)
    {
        var msg = context.Message;

        // A rollback is a state change like a turn: each participant gets THEIR OWN view of the restored
        // state through the same client method, so a client handles both by simply replacing its view.
        foreach (var v in msg.Views)
        {
            await hub.Clients.Group(NotificationGroups.User(v.PlayerId)).SendAsync("OnGameStateChanged", new
            {
                Trigger = "RolledBack",
                msg.EventId,
                msg.GameSessionId,
                msg.GameType,
                msg.StepNumber,
                msg.CurrentTurnParticipantId,
                v.View
            }, context.CancellationToken);
        }

        await hub.Clients.Group(NotificationGroups.AdminMonitoring).SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "GameSessionRolledBack",
            msg.EventId,
            msg.GameSessionId,
            msg.StepNumber
        }, context.CancellationToken);
    }
}
