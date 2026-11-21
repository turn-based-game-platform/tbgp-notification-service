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
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conn-1");

        var userId = Guid.CreateVersion7();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        ], "test"));

        context.User.Returns(principal);

        var hub = new NotificationsHub { Groups = groups, Context = context };

        await hub.OnConnectedAsync();

        await groups.Received(1).AddToGroupAsync("conn-1", $"user:{userId}", Arg.Any<CancellationToken>());
        await groups.DidNotReceive().AddToGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task OnConnected_AdminUser_ShouldJoinUserAndAdminGroups()
    {
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conn-1");

        var userId = Guid.CreateVersion7();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim("scope", "openid profile platform.admin")
        ], "test"));

        context.User.Returns(principal);

        var hub = new NotificationsHub { Groups = groups, Context = context };

        await hub.OnConnectedAsync();

        await groups.Received(1).AddToGroupAsync("conn-1", $"user:{userId}", Arg.Any<CancellationToken>());
        await groups.Received(1).AddToGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task OnConnected_AdminScopeInAClaimOfItsOwn_ShouldJoinTheAdminGroup()
    {
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conn-1");
        context.User.Returns(new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, Guid.CreateVersion7().ToString()),
            new Claim("scope", "openid"),
            new Claim("scope", "platform.admin")
        ], "test")));

        var hub = new NotificationsHub { Groups = groups, Context = context };

        await hub.OnConnectedAsync();

        await groups.Received(1).AddToGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task OnDisconnected_ShouldRemoveFromGroups()
    {
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conn-1");

        var userId = Guid.CreateVersion7();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim("scope", "openid profile platform.admin")
        ], "test"));

        context.User.Returns(principal);

        var hub = new NotificationsHub { Groups = groups, Context = context };

        await hub.OnDisconnectedAsync(null);

        await groups.Received(1).RemoveFromGroupAsync("conn-1", $"user:{userId}", Arg.Any<CancellationToken>());
        await groups.Received(1).RemoveFromGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }
}
