using Microsoft.AspNetCore.SignalR;

namespace TurnBasedGame.NotificationService.Api.Hubs;

/// <summary>
/// The hub connections this instance holds, by account — so that when the Identity Service takes an account's access
/// away, the connections it has open here close at once (a connection lives on past its token: nothing else would end
/// it). Each instance keeps its own and takes every such event on a queue of its own.
/// </summary>
public sealed class AccountConnections
{
    private readonly Dictionary<string, Dictionary<string, HubCallerContext>> _byAccount = [];
    private readonly Lock _lock = new();

    public void Add(string accountId, HubCallerContext connection)
    {
        lock (_lock)
        {
            if (!_byAccount.TryGetValue(accountId, out var connections))
            {
                connections = [];
                _byAccount[accountId] = connections;
            }

            connections[connection.ConnectionId] = connection;
        }
    }

    public void Remove(string accountId, string connectionId)
    {
        lock (_lock)
        {
            if (_byAccount.TryGetValue(accountId, out var connections) && connections.Remove(connectionId) && connections.Count == 0)
            {
                _byAccount.Remove(accountId);
            }
        }
    }

    /// <summary>The account's connections open on this instance; none when it has none here.</summary>
    public IReadOnlyList<HubCallerContext> Of(string accountId)
    {
        lock (_lock)
        {
            return _byAccount.TryGetValue(accountId, out var connections) ? [.. connections.Values] : [];
        }
    }
}
