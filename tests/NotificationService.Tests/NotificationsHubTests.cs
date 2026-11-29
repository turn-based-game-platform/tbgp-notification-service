using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

[TestFixture]
public class NotificationsHubTests
{
    [Test]
    public async Task OnConnected_AuthenticatedUser_ShouldJoinUserGroup()
    {
        var groups = Substitute.For<IGroupManager>();
        var userId = Guid.CreateVersion7();
        var context = Connection("conn-1", new Claim(ClaimTypes.NameIdentifier, userId.ToString()));

        var hub = new NotificationsHub(new AccountConnections()) { Groups = groups, Context = context };

        await hub.OnConnectedAsync();

        await groups.Received(1).AddToGroupAsync("conn-1", $"user:{userId}", Arg.Any<CancellationToken>());
        await groups.DidNotReceive().AddToGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task OnConnected_AdminUser_ShouldJoinUserAndAdminGroups()
    {
        var groups = Substitute.For<IGroupManager>();
        var userId = Guid.CreateVersion7();
        var context = Connection("conn-1",
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim("scope", "openid profile platform.admin"));

        var hub = new NotificationsHub(new AccountConnections()) { Groups = groups, Context = context };

        await hub.OnConnectedAsync();

        await groups.Received(1).AddToGroupAsync("conn-1", $"user:{userId}", Arg.Any<CancellationToken>());
        await groups.Received(1).AddToGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task OnConnected_AdminScopeInAClaimOfItsOwn_ShouldJoinTheAdminGroup()
    {
        var groups = Substitute.For<IGroupManager>();
        var context = Connection("conn-1",
            new Claim(ClaimTypes.NameIdentifier, Guid.CreateVersion7().ToString()),
            new Claim("scope", "openid"),
            new Claim("scope", "platform.admin"));

        var hub = new NotificationsHub(new AccountConnections()) { Groups = groups, Context = context };

        await hub.OnConnectedAsync();

        await groups.Received(1).AddToGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }

    // An open connection is kept under its account, so the account's access taken away can close it; a closed one is
    // let go. SignalR takes a closed connection out of its groups by itself: the hub does not.
    [Test]
    public async Task AConnection_ShouldBeKeptUnderItsAccount_WhileItIsOpen()
    {
        var registry = new AccountConnections();
        var userId = Guid.CreateVersion7().ToString();
        var context = Connection("conn-1", new Claim(ClaimTypes.NameIdentifier, userId));
        var groups = Substitute.For<IGroupManager>();
        var hub = new NotificationsHub(registry) { Groups = groups, Context = context };

        await hub.OnConnectedAsync();
        Assert.That(registry.Of(userId), Is.EqualTo(new[] { context }));

        await hub.OnDisconnectedAsync(null);
        Assert.That(registry.Of(userId), Is.Empty);
        await groups.DidNotReceiveWithAnyArgs().RemoveFromGroupAsync(default!, default!, default);
    }

    private static HubCallerContext Connection(string connectionId, params Claim[] claims)
    {
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns(connectionId);
        context.User.Returns(new ClaimsPrincipal(new ClaimsIdentity(claims, "test")));
        return context;
    }
}
