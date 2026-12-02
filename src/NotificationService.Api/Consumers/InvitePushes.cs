using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

/// <summary>The ids every event of an invite carries; the contracts give each event a type of its own and share none.</summary>
public sealed record InviteIds(Guid EventId, Guid InviteId, Guid ConversationId, Guid InviterId, Guid InviteeId);

/// <summary>
/// The pushes of an invite's events, the same for each: a new status goes to both players, and every event — its
/// creation too — is an entry of the admin feed.
/// </summary>
public static class InvitePushes
{
    public static async Task StatusChangedAsync(
        IHubContext<NotificationsHub, INotificationsClient> hub,
        InviteIds invite,
        InviteStatus status,
        AdminFeedEventType feedType,
        CancellationToken ct)
    {
        var push = new InviteStatusChangedPush
        {
            EventId = invite.EventId,
            InviteId = invite.InviteId,
            ConversationId = invite.ConversationId,
            Status = status
        };

        await hub.Clients.Group(NotificationGroups.User(invite.InviterId)).OnInviteStatusChanged(push, ct);
        await hub.Clients.Group(NotificationGroups.User(invite.InviteeId)).OnInviteStatusChanged(push, ct);
        await FeedAsync(hub, invite, feedType, ct);
    }

    public static Task FeedAsync(
        IHubContext<NotificationsHub, INotificationsClient> hub,
        InviteIds invite,
        AdminFeedEventType feedType,
        CancellationToken ct)
        => hub.Clients.Group(NotificationGroups.AdminMonitoring).OnAdminFeedUpdated(new InviteFeedEntry
        {
            EventType = feedType,
            EventId = invite.EventId,
            InviteId = invite.InviteId,
            ConversationId = invite.ConversationId,
            InviterId = invite.InviterId,
            InviteeId = invite.InviteeId
        }, ct);
}
