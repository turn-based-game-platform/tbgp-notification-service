using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Platform.Shared.Testing;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// Who may call each route, read from the routes themselves: anyone only the process's probes, the hub only a signed-in
/// caller — so a new route cannot open, or the hub lose its sign-in, without this test failing.
/// </summary>
[TestFixture]
public sealed class RouteAccessTests
{
    private WebApplicationFactory<Program> _factory = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UsePlatformTestHost(SharedTestInfrastructure.ConnectionString));
        _ = _factory.Server;
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }

    [Test]
    public void TheRoutesAnyoneMayCall_ShouldBeTheProbesAlone()
    {
        var open = RouteAccess.Of(_factory.Services).Where(route => route.Anonymous).Select(route => route.Route);

        open.Should().BeEquivalentTo("GET /health", "GET /ready", "GET /version");
    }

    [Test]
    public void TheHub_ShouldTakeOnlyASignedInCaller()
    {
        var hub = RouteAccess.Of(_factory.Services).Where(route => route.Route.Contains(" /hubs/", StringComparison.Ordinal)).ToList();

        hub.Should().NotBeEmpty();
        hub.Where(route => route.Anonymous).Select(route => route.Route).ShouldBeNone();
    }
}
