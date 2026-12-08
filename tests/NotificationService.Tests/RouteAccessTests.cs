using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Platform.Shared.Testing;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// Who may call each route, read from the routes themselves: anyone only the process's probes and, where the deployment
/// publishes it, the API document and its page (Scalar's, with its own files); the hub only a signed-in caller — so a new route cannot open, or the hub lose its
/// sign-in, without this test failing.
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
    public void TheRoutesAnyoneMayCall_ShouldBeTheProbesAndTheApiDocument()
    {
        var open = RouteAccess.Of(_factory.Services).Where(route => route.Anonymous).Select(route => route.Route);

        // The test host publishes the API document, as a deployment that turns it on does.
        open.Should().BeEquivalentTo(
            "GET /health", "GET /ready", "GET /version", "GET /openapi/{documentName}.json",
            "GET /scalar/{documentName?}", "GET /scalar/scalar.js", "GET /scalar/scalar.aspnetcore.js", "GET /scalar/favicon.svg");
    }

    [Test]
    public void TheHub_ShouldTakeOnlyASignedInCaller()
    {
        var hub = RouteAccess.Of(_factory.Services).Where(route => route.Route.Contains(" /hubs/", StringComparison.Ordinal)).ToList();

        hub.Should().NotBeEmpty();
        hub.Where(route => route.Anonymous).Select(route => route.Route).ShouldBeNone();
    }
}
