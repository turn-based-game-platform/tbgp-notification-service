using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Contracts.GameService;
using TurnBasedGame.NotificationService.Api.Deduplication;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class GameTurnMadeConsumer(IHubContext<NotificationsHub> hub, IEventDeduplicator deduplicator)
    : BaseNotificationConsumer<GameTurnMadeEvent>(deduplicator)
{
    protected override async Task HandleAsync(ConsumeContext<GameTurnMadeEvent> context)
    {
        var msg = context.Message;
        await hub.Clients.Group($"user:{msg.NextTurnParticipantId}").SendAsync("OnTurnMade", new
        {
            msg.GameSessionId,
            msg.StepNumber,
            msg.ActedByParticipantId,
            msg.Action,
            msg.NextTurnParticipantId
        }, context.CancellationToken);

        await hub.Clients.Group("admin:monitoring").SendAsync("OnAdminFeedUpdated", new
        {
            EventType = "GameTurnMade",
            msg.GameSessionId,
            msg.StepNumber,
            msg.ActedByParticipantId,
            msg.Action
        }, context.CancellationToken);
    }
}
