using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Kernel.Serialization;
using Platform.Shared.Messaging;
using Platform.Shared.Testing;
using Platform.Shared.Web;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// Readiness checks the service's own dependencies — the database, the bus and the outbox — and is
/// anonymous. The host runs against a real PostgreSQL and no broker, so the bus is reported degraded and the
/// service is still ready: the broker is a soft dependency (the service's own bus check used to make it
/// unready). Readiness under real outages is proven once, in the platform libraries.
/// </summary>
[TestFixture]
public sealed class ReadinessTests
{
    private WebApplicationFactory<Program> _factory = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", SharedTestInfrastructure.ConnectionString);
            builder.UseSetting("RabbitMQ:Host", TestBroker.UnreachableHost);

            // No broker runs here, so the bus's connection retries are expected noise.
            builder.ConfigureLogging(logging => logging.AddPlatformTestLogging("MassTransit"));
        });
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
        report!.Checks.Should().HaveCount(3);
        report.Checks.Should().ContainSingle(c => c.Name == DatabaseReadinessCheckExtensions.Name)
            .Which.Status.Should().Be(HealthStatus.Healthy);
        report.Checks.Should().ContainSingle(c => c.Name.StartsWith("masstransit", StringComparison.Ordinal),
            "the bus is checked too — degraded here, with no broker running");
        report.Checks.Should().ContainSingle(c => c.Name == OutboxReadinessOptions.CheckName);
    }
}
