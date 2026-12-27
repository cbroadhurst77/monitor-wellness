using MonitorWellness.Core;

namespace MonitorWellness.Tests;

public class StatusTextTests
{
    private static readonly StatusInputs Day = new(
        MigraineActive: false, MigraineMild: false, AutoRevertAtLocal: null, FadingOut: false,
        OverrideDescription: null, SunElevationDegrees: 30, LocationSuffix: "");

    [Fact]
    public void Mild_NoAutoOff_StaysOnUntilTurnedOff() =>
        Assert.Equal(
            "Currently: Migraine relief ON (mild) — stays on until you turn it off.",
            StatusText.Describe(Day with { MigraineActive = true, MigraineMild = true }));

    [Fact]
    public void Full_WithAutoOff_NamesTheTime()
    {
        var at = new DateTime(2026, 12, 24, 15, 5, 0);
        Assert.Equal(
            $"Currently: Migraine relief ON — turns off automatically at {at:h:mm tt}.",
            StatusText.Describe(Day with { MigraineActive = true, AutoRevertAtLocal = at }));
    }

    [Fact]
    public void FadingOut() =>
        Assert.Equal(
            "Currently: Migraine relief easing off — back to normal shortly.",
            StatusText.Describe(Day with { FadingOut = true }));

    [Fact]
    public void Override_ReturnedUnchanged() =>
        Assert.Equal(
            "Paused for now.",
            StatusText.Describe(Day with { OverrideDescription = "Paused for now." }));

    [Theory]
    [InlineData(30, "Currently: Day mode.")]
    [InlineData(ScheduleCurve.DayThresholdDeg, "Currently: Day mode.")]
    [InlineData(ScheduleCurve.NightThresholdDeg, "Currently: Night mode.")]
    [InlineData(ScheduleCurve.DeepNightThresholdDeg, "Currently: Deep Night mode.")]
    [InlineData(0, "Currently: transitioning between day and night.")]
    public void Phase_FollowsSunElevation(double elevation, string expected) =>
        Assert.Equal(expected, StatusText.Describe(Day with { SunElevationDegrees = elevation }));

    [Fact]
    public void Phase_AppendsLocationSuffix() =>
        Assert.Equal(
            "Currently: Day mode. (check location)",
            StatusText.Describe(Day with { LocationSuffix = " (check location)" }));
}
