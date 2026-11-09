using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Security;

namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>
/// Single SignalR hub for all real-time notifications.
/// Group membership is derived from the authenticated token, never from client input:
/// every authenticated user joins <c>user:{userId}</c>; users with the
/// <c>platform.admin</c> scope additionally join <c>admin:monitoring</c>.
/// </summary>
[Authorize]
public sealed class NotificationsHub : Hub<INotificationsClient>
{
    public const string Route = "/hubs/notifications";

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.User(userId));
        }

        if (HasAdminScope())
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.AdminMonitoring);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, NotificationGroups.User(userId));
        }

        if (HasAdminScope())
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, NotificationGroups.AdminMonitoring);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private bool HasAdminScope() => Context.User?.HasScope(PlatformAdminRequirement.RequiredScope) == true;
}
