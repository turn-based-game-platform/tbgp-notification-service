using MassTransit;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TurnBasedGame.NotificationService.Api.Health;

/// <summary>
/// Readiness probe for the MassTransit bus (RabbitMQ). Reports healthy only when the
/// bus and all its receive endpoints are healthy.
/// </summary>
public sealed class BusHealthCheck(IBusControl bus) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        var result = bus.CheckHealth();

        return Task.FromResult(result.Status == BusHealthStatus.Healthy
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"Bus status: {result.Status}"));
    }
}
