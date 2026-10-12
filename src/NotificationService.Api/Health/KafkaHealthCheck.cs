using MassTransit;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TurnBasedGame.NotificationService.Api.Health;

/// <summary>
/// Readiness probe for the Kafka rider. Reports healthy only when the bus and all
/// its receive endpoints (topic endpoints) are healthy.
/// </summary>
public sealed class KafkaHealthCheck(IBusControl bus) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        var result = bus.CheckHealth();

        return Task.FromResult(result.Status == BusHealthStatus.Healthy
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy($"Kafka bus status: {result.Status}"));
    }
}