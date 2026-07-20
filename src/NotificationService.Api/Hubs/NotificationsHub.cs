using Microsoft.AspNetCore.SignalR;

namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>
/// Single SignalR hub for all real-time notifications.
/// Clients join groups: user:{userId} (personal) or admin:monitoring (admin feed).
/// </summary>
public sealed class NotificationsHub : Hub
{
    public const string Route = "/hubs/notifications";

    public async Task JoinUserGroup(Guid userId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");
    }

    public async Task JoinAdminGroup()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "admin:monitoring");
    }

    public async Task LeaveUserGroup(Guid userId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user:{userId}");
    }

    public async Task LeaveAdminGroup()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "admin:monitoring");
    }
}