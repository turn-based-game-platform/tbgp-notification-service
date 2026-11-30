using MassTransit;
using Microsoft.AspNetCore.SignalR;
using Platform.Shared.Kernel.Primitives;
using Platform.Shared.Security;
using TurnBasedGame.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Api.Consumers;

/// <summary>
/// Closes the hub connections an account has open on this instance once the Identity Service takes its access away: a
/// ban (the player is told why first, on each of its connections), a closed account, what it signs in with changed (a
/// password, an e-mail address), or — for its admin connections only — the admin's rights taken. A connection lives on
/// past its token, so nothing else would close it; the account's BFF sessions end on the same events, so it cannot
/// connect again without signing in. Closing a connection already gone changes nothing.
/// </summary>
public sealed class AccountAccessEndedConsumer(
    AccountConnections connections,
    IHubContext<NotificationsHub, INotificationsClient> hub)
    : IConsumer<UserBannedEvent>, IConsumer<AccountDeactivatedEvent>, IConsumer<AdminRightsRevokedEvent>,
        IConsumer<AccountCredentialsChangedEvent>
{
    public Task Consume(ConsumeContext<AccountCredentialsChangedEvent> context)
    {
        foreach (var connection in connections.Of(context.Message.AccountId.ToString()))
        {
            connection.Abort();
        }

        return Task.CompletedTask;
    }

    public async Task Consume(ConsumeContext<UserBannedEvent> context)
    {
        var ban = context.Message;
        var push = new UserBannedPush { EventId = ban.EventId, PlayerId = ban.PlayerId, Reason = ban.Reason };
        foreach (var connection in connections.Of(ban.PlayerId.ToString()))
        {
            await hub.Clients.Client(connection.ConnectionId).OnUserBanned(push, context.CancellationToken);
            connection.Abort();
        }
    }

    public Task Consume(ConsumeContext<AccountDeactivatedEvent> context)
    {
        foreach (var connection in connections.Of(context.Message.AccountId.ToString()))
        {
            connection.Abort();
        }

        return Task.CompletedTask;
    }

    public Task Consume(ConsumeContext<AdminRightsRevokedEvent> context)
    {
        // The account stays a player: only the connections its admin session opened carry the admin's scope.
        foreach (var connection in connections.Of(context.Message.AccountId.ToString())
                     .Where(connection => connection.User?.HasScope(PlatformAdminRequirement.RequiredScope) == true))
        {
            connection.Abort();
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// The connections live in an instance's memory, so every instance takes every such event — on a queue of its own,
/// named for the process — instead of one instance taking each in turn. The broker deletes the queue once the process
/// is gone (auto-delete), so none outlives its instance. Not MassTransit's temporary endpoint: with it the service did
/// not start against a real broker.
/// </summary>
public sealed class AccountAccessEndedConsumerDefinition : ConsumerDefinition<AccountAccessEndedConsumer>
{
    private static readonly string ProcessId = GuidV7.NewGuid().ToString("N");

    public AccountAccessEndedConsumerDefinition() => Endpoint(endpoint => endpoint.InstanceId = ProcessId);

    protected override void ConfigureConsumer(
        IReceiveEndpointConfigurator endpointConfigurator,
        IConsumerConfigurator<AccountAccessEndedConsumer> consumerConfigurator,
        IRegistrationContext context)
    {
        if (endpointConfigurator is IRabbitMqReceiveEndpointConfigurator rabbitMq)
        {
            rabbitMq.AutoDelete = true;
        }
    }
}
