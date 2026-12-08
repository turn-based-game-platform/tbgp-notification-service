using System.Security.Claims;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.Contracts.IdentityService;
using TurnBasedGame.NotificationService.Api.Consumers;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// An account's access taken away closes the hub connections it has open on this instance: a ban tells the player why
/// on each of them first, a closed account closes them all, the admin's rights taken close only its admin connections.
/// No other account's connection is touched.
/// </summary>
[TestFixture]
public sealed class AccountAccessEndedConsumerTests
{
    private const string AdminScope = "openid platform.admin";

    [Test]
    public async Task ABan_ShouldTellThePlayerOnEachConnection_ThenCloseThem()
    {
        var account = Guid.CreateVersion7();
        var (registry, hub, clients) = Hub();
        var first = Open(registry, account, "conn-1");
        var second = Open(registry, account, "conn-2");
        var stranger = Open(registry, Guid.CreateVersion7(), "conn-3");
        var banId = Guid.CreateVersion7();

        await ConsumeAsync(registry, hub, new UserBannedEvent { EventId = banId, PlayerId = account, Reason = "Griefing" });

        foreach (var connectionId in new[] { "conn-1", "conn-2" })
        {
            await clients[connectionId].Received(1).OnUserBanned(
                Arg.Is<UserBannedPush>(push => push.EventId == banId && push.PlayerId == account && push.Reason == "Griefing"),
                Arg.Any<CancellationToken>());
        }

        first.Received(1).Abort();
        second.Received(1).Abort();
        stranger.DidNotReceive().Abort();
    }

    [Test]
    public async Task AClosedAccount_ShouldCloseEveryConnectionOfIt()
    {
        var account = Guid.CreateVersion7();
        var (registry, hub, _) = Hub();
        var player = Open(registry, account, "conn-1");
        var admin = Open(registry, account, "conn-2", AdminScope);
        var stranger = Open(registry, Guid.CreateVersion7(), "conn-3");

        await ConsumeAsync(registry, hub, new AccountDeactivatedEvent { AccountId = account });

        player.Received(1).Abort();
        admin.Received(1).Abort();
        stranger.DidNotReceive().Abort();
    }

    [Test]
    public async Task ChangedSignInCredentials_ShouldCloseEveryConnectionOfTheAccount()
    {
        var account = Guid.CreateVersion7();
        var (registry, hub, _) = Hub();
        var player = Open(registry, account, "conn-1");
        var admin = Open(registry, account, "conn-2", AdminScope);
        var stranger = Open(registry, Guid.CreateVersion7(), "conn-3");

        await ConsumeAsync(registry, hub, new AccountCredentialsChangedEvent { AccountId = account });

        player.Received(1).Abort();
        admin.Received(1).Abort();
        stranger.DidNotReceive().Abort();
    }

    [Test]
    public async Task TakenAdminRights_ShouldCloseOnlyTheAdminConnections()
    {
        var account = Guid.CreateVersion7();
        var (registry, hub, _) = Hub();
        var player = Open(registry, account, "conn-1");
        var admin = Open(registry, account, "conn-2", AdminScope);

        await ConsumeAsync(registry, hub, new AdminRightsRevokedEvent { AccountId = account });

        admin.Received(1).Abort();
        player.DidNotReceive().Abort();
    }

    private static (AccountConnections Registry, IHubContext<NotificationsHub, INotificationsClient> Hub, Dictionary<string, INotificationsClient> Clients) Hub()
    {
        var hub = Substitute.For<IHubContext<NotificationsHub, INotificationsClient>>();
        var clients = new Dictionary<string, INotificationsClient>();
        hub.Clients.Client(Arg.Any<string>()).Returns(call =>
        {
            var connectionId = call.Arg<string>();
            if (!clients.TryGetValue(connectionId, out var client))
            {
                client = Substitute.For<INotificationsClient>();
                clients[connectionId] = client;
            }

            return client;
        });
        return (new AccountConnections(), hub, clients);
    }

    private static HubCallerContext Open(AccountConnections registry, Guid account, string connectionId, string? scope = null)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, account.ToString()) };
        if (scope is not null)
        {
            claims.Add(new Claim("scope", scope));
        }

        var connection = Substitute.For<HubCallerContext>();
        connection.ConnectionId.Returns(connectionId);
        connection.User.Returns(new ClaimsPrincipal(new ClaimsIdentity(claims, "test")));
        registry.Add(account.ToString(), connection);
        return connection;
    }

    private static async Task ConsumeAsync<TEvent>(
        AccountConnections registry, IHubContext<NotificationsHub, INotificationsClient> hub, TEvent message)
        where TEvent : class
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg => cfg.AddConsumer<AccountAccessEndedConsumer>())
            .AddSingleton(registry)
            .AddSingleton(hub)
            .BuildServiceProvider(true);
        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(message);

        Assert.That(await harness.GetConsumerHarness<AccountAccessEndedConsumer>().Consumed.Any<TEvent>(message => message.Exception is null), Is.True);
        await harness.Stop();
    }
}
