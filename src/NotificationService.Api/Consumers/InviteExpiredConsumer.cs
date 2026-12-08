using MassTransit;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.ChatService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

public sealed class InviteExpiredConsumer(IHubContext<NotificationsHub, INotificationsClient> hub) : IConsumer<InviteExpiredEvent>
{
    public Task Consume(ConsumeContext<InviteExpiredEvent> context)
    {
        var msg = context.Message;
        return InvitePushes.StatusChangedAsync(hub,
            new InviteIds(msg.EventId, msg.InviteId, msg.ConversationId, msg.InviterId, msg.InviteeId),
            InviteStatus.Expired, AdminFeedEventType.InviteExpired, context.CancellationToken);
    }
}
