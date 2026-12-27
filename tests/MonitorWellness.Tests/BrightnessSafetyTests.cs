using MonitorWellness.Core;

namespace MonitorWellness.Tests;

public class BrightnessSafetyTests
{
    [Fact]
    public void HighMultiplier_CannotBypassSafetyFloor()
    {
        double brightness = BrightnessSafety.CalculateEffectiveBrightness(0.05, 5.0);

        Assert.Equal(BrightnessSafety.MinimumVisibleBrightness, brightness);
    }

    [Fact]
    public void NeutralMultiplier_PreservesGlobalBrightness()
    {
        double brightness = BrightnessSafety.CalculateEffectiveBrightness(0.70, 1.0);

        Assert.Equal(0.70, brightness);
    }

    [Fact]
    public void EveryMonitor_StaysAtLeastTwentyPercentVisible()
    {
        Assert.Equal(0.20, BrightnessSafety.MinimumVisibleBrightness);
        Assert.Equal(0.20, BrightnessSafety.CalculateEffectiveBrightness(0.0, 1.0));
    }

    [Theory]
    [InlineData(1.0, 0.8)]
    [InlineData(0.85, 0.8)]
    [InlineData(0.5, 0.5)]
    [InlineData(-1.0, 0.0)]
    public void OverlayOpacity_NeverHidesMoreThanEightyPercent(double requested, double expected)
        => Assert.Equal(expected, BrightnessSafety.ClampOverlayOpacity(requested), 3);
}
