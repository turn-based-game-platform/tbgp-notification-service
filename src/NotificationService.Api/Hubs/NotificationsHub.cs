using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Security;

namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>
/// Single SignalR hub for all real-time notifications.
/// Group membership is derived from the authenticated token, never from client input:
/// every authenticated user joins <c>user:{userId}</c>; users with the
/// <c>platform.admin</c> scope additionally join <c>admin:monitoring</c>. Each connection is also kept under its account
/// (<see cref="AccountConnections"/>) while it is open, so the account's access taken away closes it. SignalR takes a
/// closed connection out of its groups by itself.
/// </summary>
[Authorize]
public sealed class NotificationsHub(AccountConnections connections) : Hub<INotificationsClient>
{
    public const string Route = "/hubs/notifications";

    public override async Task OnConnectedAsync()
    {
        if (AccountId is { } accountId)
        {
            connections.Add(accountId, Context);
            await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.User(accountId));
        }

        if (Context.User?.HasScope(PlatformAdminRequirement.RequiredScope) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, NotificationGroups.AdminMonitoring);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (AccountId is { } accountId)
        {
            connections.Remove(accountId, Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    private string? AccountId => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
}
