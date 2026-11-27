using Platform.Shared.Testing;

// The fixtures share one database: they run one at a time, whatever a fixture may declare.
[assembly: LevelOfParallelism(1)]

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>One PostgreSQL for every fixture in this namespace, started once per test run instead of once per fixture.</summary>
[SetUpFixture]
public sealed class SharedTestInfrastructure
{
    private static ServiceTestContainers _containers = null!;

    public static string ConnectionString => _containers.ConnectionString;

    [OneTimeSetUp]
    public async Task OneTimeSetUp() =>
        _containers = await ServiceTestContainers.StartAsync("notification_service", withRedis: false);

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_containers is not null)
        {
            await _containers.DisposeAsync();
        }
    }
}
