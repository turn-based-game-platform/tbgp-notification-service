using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Platform.Shared.Messaging;
using TurnBasedGame.NotificationService.Api;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// The bus takes its consumer retry ladder from this service's own settings. The retry policy itself is
/// proven once, on a real broker, in the platform libraries.
/// </summary>
[TestFixture]
public sealed class MessagingConfigurationTests
{
    [Test]
    public void ConsumerRetry_ShouldBeReadFromTheServiceSettings()
    {
        var configuration = new ConfigurationBuilder().AddJsonFile("appsettings.json").Build();
        using var provider = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddNotificationMessaging(configuration)
            .BuildServiceProvider();

        // The configured ladder, not the platform fallback (which would leave Intervals unset).
        provider.GetRequiredService<IOptions<ConsumerRetryOptions>>().Value.Intervals
            .Should().Equal(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15));
    }
}
