using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Kernel.Serialization;
using Platform.Shared.Messaging;
using Platform.Shared.Testing;
using Platform.Shared.Web;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// Readiness checks the service's own dependencies — the database and the bus — and is anonymous. The host runs
/// against a real PostgreSQL and no broker, so the bus is reported degraded and the service is still ready: the
/// broker is a soft dependency (the service's own bus check used to make it unready). The service publishes
/// nothing, so no outbox waits to be delivered and none is checked. Readiness under real outages is proven once, in
/// the platform libraries.
/// </summary>
[TestFixture]
public sealed class ReadinessTests
{
    private WebApplicationFactory<Program> _factory = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UsePlatformTestHost(SharedTestInfrastructure.ConnectionString));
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
    public async Task Ready_ShouldCheckItsOwnDependencies_AndStayReadyWithoutTheBroker()
    {
        var response = await _factory.CreateClient().GetAsync("/ready");

        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var report = await response.Content.ReadFromJsonAsync<ReadinessReport>(PlatformJson.CreateDefault());
        report!.Checks.Should().HaveCount(2);
        report.Checks.Should().ContainSingle(c => c.Name == DatabaseReadinessCheckExtensions.Name)
            .Which.Status.Should().Be(HealthStatus.Healthy);
        report.Checks.Should().ContainSingle(c => c.Name.StartsWith("masstransit", StringComparison.Ordinal),
            "the bus is checked too — degraded here, with no broker running");
        report.Checks.Should().NotContain(c => c.Name == OutboxReadinessOptions.CheckName,
            "the service publishes nothing, so no outbox of its own waits to be delivered");
    }
}
