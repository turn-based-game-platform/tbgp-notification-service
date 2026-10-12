using Microsoft.AspNetCore.SignalR;
using TurnBasedGame.NotificationService.Api.Hubs;

namespace TurnBasedGame.NotificationService.Tests;

[TestFixture]
public class NotificationsHubTests
{
    [Test]
    public async Task JoinUserGroup_ShouldAddToUserGroup()
    {
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conn-1");

        var hub = new NotificationsHub { Groups = groups, Context = context };
        var userId = Guid.CreateVersion7();

        await hub.JoinUserGroup(userId);

        await groups.Received(1).AddToGroupAsync("conn-1", $"user:{userId}", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task JoinAdminGroup_ShouldAddToAdminGroup()
    {
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conn-1");

        var hub = new NotificationsHub { Groups = groups, Context = context };

        await hub.JoinAdminGroup();

        await groups.Received(1).AddToGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task LeaveUserGroup_ShouldRemoveFromUserGroup()
    {
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conn-1");

        var hub = new NotificationsHub { Groups = groups, Context = context };
        var userId = Guid.CreateVersion7();

        await hub.LeaveUserGroup(userId);

        await groups.Received(1).RemoveFromGroupAsync("conn-1", $"user:{userId}", Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task LeaveAdminGroup_ShouldRemoveFromAdminGroup()
    {
        var groups = Substitute.For<IGroupManager>();
        var context = Substitute.For<HubCallerContext>();
        context.ConnectionId.Returns("conn-1");

        var hub = new NotificationsHub { Groups = groups, Context = context };

        await hub.LeaveAdminGroup();

        await groups.Received(1).RemoveFromGroupAsync("conn-1", "admin:monitoring", Arg.Any<CancellationToken>());
    }
}