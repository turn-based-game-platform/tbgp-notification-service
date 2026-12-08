using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteAcceptedConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<InviteAcceptedEvent>
{
    public Task Consume(ConsumeContext<InviteAcceptedEvent> context)
    {
        var msg = context.Message;
        return InvitePushes.StatusChangedAsync(hub,
            new InviteIds(msg.EventId, msg.InviteId, msg.ConversationId, msg.InviterId, msg.InviteeId),
            InviteStatus.Accepted, AdminFeedEventType.InviteAccepted, context.CancellationToken);
    }
}
