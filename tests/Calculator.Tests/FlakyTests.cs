using Xunit;

namespace Calculator.Tests;

// Opt-in flaky test for the stretch lab.
//
// By default this test is SKIPPED — Skip.IfNot below is false unless the
// RUN_FLAKY_LAB env var is set, so everyday `dotnet test` runs stay green and
// deterministic (the test reports as skipped, not passed).
//
// When RUN_FLAKY_LAB=true it fails ~30% of the time on purpose, so running the
// build several times produces mixed pass/fail history and Test Engine flags it
// as flaky.
public class FlakyTests
{
    private static bool FlakyEnabled =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RUN_FLAKY_LAB"));

    [SkippableFact]
    public void SometimesPassesSometimesFails()
    {
        Skip.IfNot(FlakyEnabled,
            "Flaky lab disabled. Set RUN_FLAKY_LAB=true to enable this test.");

        // ~30% failure rate.
        var roll = Random.Shared.Next(0, 10);
        Assert.True(roll >= 3,
            $"Simulated flaky failure (rolled {roll}; fails when < 3).");
    }
}
