using Platform.Shared.Testing;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// The committed settings hold only the service's behaviour: the database, the broker, the identity provider, Seq and what
/// the process shows a developer (<c>Diagnostics</c>: the API document, an error's stack) are the deployment's environment,
/// which comes from its environment file.
/// </summary>
[TestFixture]
public sealed class SettingsTests
{
    [Test]
    public void TheCommittedSettings_ShouldHoldOnlyTheServicesBehaviour()
    {
        var settings = Path.Combine(TestContext.CurrentContext.TestDirectory, "appsettings.json");

        SettingsChecks.EnvironmentKeysIn(settings, "Logging", "AllowedHosts", "Messaging", "Auth:Audience", "Serilog:WriteTo:Console")
            .ShouldBeNone();
    }
}
