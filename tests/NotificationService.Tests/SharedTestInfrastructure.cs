using Platform.Shared.Testing;
using Testcontainers.PostgreSql;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// One PostgreSQL for every fixture in this namespace, started once per test run instead of once per fixture.
/// </summary>
[SetUpFixture]
public sealed class SharedTestInfrastructure
{
    private static PostgreSqlContainer _postgres = null!;

    /// <summary>PostgreSQL connection string shared by all fixtures.</summary>
    public static string ConnectionString { get; private set; } = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // The platform's own image and UTF-8 database (Platform.Shared.Testing), the version the local stack runs.
        _postgres = TestPostgres.Builder()
            .WithDatabase("notification_service")
            .WithUsername("notification_service_user")
            .WithPassword("test")
            .Build();

        await _postgres.StartAsync();
        ConnectionString = _postgres.GetConnectionString();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }
}
