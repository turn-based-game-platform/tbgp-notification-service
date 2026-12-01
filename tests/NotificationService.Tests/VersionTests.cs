using FluentAssertions;
using Platform.Shared.Web;

namespace TurnBasedGame.NotificationService.Tests;

/// <summary>
/// The build stamps the commit it was built from into the service's informational version, which <c>/version</c> reports —
/// read from the service's own assembly: the entry assembly of a test host is the test runner.
/// </summary>
[TestFixture]
public sealed class VersionTests
{
    [Test]
    public void TheServicesVersion_ShouldNameTheCommitItWasBuiltFrom()
    {
        var version = PlatformVersionInfo.FromAssembly(typeof(Program).Assembly, serviceName: null, environment: "Testing");

        version.Commit.Should().MatchRegex("^[0-9a-f]{40}$");
    }
}
