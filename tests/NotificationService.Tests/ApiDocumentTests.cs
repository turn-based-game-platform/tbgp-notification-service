using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Platform.Shared.Testing;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// The API document says what each route answers — a success of a named type, every error the platform's problem — so a
/// client's types come from it whole. The service's routes are the process's own: the probes and the version (the hub is
/// SignalR's, outside the document).
/// </summary>
[TestFixture]
public sealed class ApiDocumentTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private JsonElement _document;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UsePlatformTestHost(SharedTestInfrastructure.ConnectionString));
        using var client = _factory.CreateClient();
        _document = await ApiDocumentChecks.ReadAsync(client);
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
    public void TheApiDocument_ShouldHoldTheProbesAndTheVersion()
    {
        var routes = _document.GetProperty("paths").EnumerateObject().Select(path => path.Name);

        routes.Should().BeEquivalentTo("/health", "/ready", "/version");
    }

    [Test]
    public void TheApiDocument_ShouldNameEveryAnswer()
    {
        ApiDocumentChecks.ProblemsOf(_document).ShouldBeNone();
    }
}
