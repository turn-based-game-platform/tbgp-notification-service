using Microsoft.Extensions.Diagnostics.HealthChecks;
using TurnBasedGame.NotificationService.Api.Data;

namespace TurnBasedGame.NotificationService.Api.Health;

/// <summary>
/// Readiness probe for the deduplication database.
/// </summary>
public sealed class DatabaseHealthCheck(NotificationDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            return await db.Database.CanConnectAsync(ct)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Deduplication database is unreachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Deduplication database is unreachable.", ex);
        }
    }
}
