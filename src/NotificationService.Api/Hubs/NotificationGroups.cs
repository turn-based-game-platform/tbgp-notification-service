namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>The hub's SignalR groups, named in one place.</summary>
public static class NotificationGroups
{
    /// <summary>The connections watching the admin feed.</summary>
    public const string AdminMonitoring = "admin:monitoring";

    /// <summary>All the connections of one player, on every device.</summary>
    public static string User(Guid playerId) => User(playerId.ToString());

    /// <inheritdoc cref="User(Guid)"/>
    public static string User(string playerId) => $"user:{playerId}";
}
