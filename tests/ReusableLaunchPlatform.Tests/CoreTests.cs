using ReusableLaunchPlatform.Core;
using Xunit;

public class CoreTests
{
    private static readonly Envelope Box = new Envelope(10, 2.5, 4);

    [Theory]
    [InlineData(9.9, true)]
    [InlineData(10.0, true)]
    [InlineData(10.01, false)]
    public void MassLimit(double mass, bool fits) => Assert.Equal(fits, Box.FitsMass(mass));

    [Theory]
    [InlineData(2.5, 4, 2.5, true)]
    [InlineData(4, 2.5, 2.5, true)]   // built lying down
    [InlineData(2.5, 2.5, 4, true)]
    [InlineData(3, 4, 2, false)]      // too wide
    [InlineData(2.5, 4.2, 2.5, false)]
    public void SizeLimit(double x, double y, double z, bool fits) => Assert.Equal(fits, Box.FitsSize(x, y, z));

    [Fact]
    public void RecoveryLowersPrice() => Assert.Equal(6000, Pricing.LaunchPrice(10000, 4000, 1));

    [Fact]
    public void CreditNeverExceedsLaunchCost() => Assert.Equal(0, Pricing.LaunchPrice(10000, 50000, 1));

    [Fact]
    public void CreditFactorScalesRecovery() => Assert.Equal(8000, Pricing.LaunchPrice(10000, 4000, 0.5));

    [Fact]
    public void ShareIsProportional() => Assert.Equal(250, Pricing.Share(500, 100, 200));

    [Fact]
    public void ShareOfNothingIsZero() => Assert.Equal(0, Pricing.Share(500, 0, 0));

    [Theory]
    [InlineData(80000, 700000, 0.01, true)]
    [InlineData(70500, 700000, 0.01, false)]   // inside the margin
    [InlineData(80000, 9e7, 0.5, false)]       // leaves the sphere of influence
    [InlineData(80000, 700000, 1.2, false)]    // escaping
    public void StableOrbit(double pe, double apRadius, double ecc, bool stable) =>
        Assert.Equal(stable, OrbitRules.IsStable(pe, apRadius, ecc, 70000, 1000, 84159286));

    [Theory]
    [InlineData(100000, 90000, 0.5, true)]
    [InlineData(121000, 100000, 0, false)]    // apoapsis too high
    [InlineData(100000, 79000, 0, false)]     // periapsis too low
    [InlineData(100000, 100000, 2.5, false)]  // plane too far off
    public void RendezvousMargin(double ap, double pe, double inc, bool within) =>
        Assert.Equal(within, OrbitRules.WithinMargin(100000, 100000, 0, ap, pe, inc, 20000, 2));

    [Theory]
    [InlineData(0, 0.1, 0.1)]
    [InlineData(1, 0.1, 0.09)]
    [InlineData(100, 0.1, 0.025)]   // floor at a quarter
    [InlineData(5, 0, 0.1)]         // improvement off
    public void FailureOdds(int successes, double gain, double expected) =>
        Assert.Equal(expected, Reliability.Odds(0.1, successes, gain), 6);

    [Theory]
    [InlineData(0.0, LaunchOutcome.Catastrophe)]
    [InlineData(0.049, LaunchOutcome.Catastrophe)]
    [InlineData(0.05, LaunchOutcome.Abort)]
    [InlineData(0.149, LaunchOutcome.Abort)]
    [InlineData(0.151, LaunchOutcome.Success)]
    public void Outcomes(double roll, LaunchOutcome expected) =>
        Assert.Equal(expected, Reliability.Outcome(roll, 0.05, 0.1));

    [Fact]
    public void NoRiskAlwaysSucceeds() =>
        Assert.Equal(LaunchOutcome.Success, Reliability.Outcome(0, 0, 0));
}
