using MonitorWellness.Core;

namespace MonitorWellness.Tests;

public class DayPlanTests
{
    private static readonly DateTime Date = new(2026, 3, 20);

    private static AppSettings Fixed() => new()
    {
        ScheduleMode = ScheduleModes.FixedTimes,
        FixedSunriseLocal = "07:00",
        FixedSunsetLocal = "19:00",
    };

    [Fact]
    public void SampleCoversTheDayIn144Steps()
    {
        var samples = DayPlan.Sample(Fixed(), Date);

        Assert.Equal(144, samples.Count);
        Assert.Equal(TimeSpan.Zero, samples[0].Time);
        Assert.Equal(new TimeSpan(23, 50, 0), samples[^1].Time);
    }

    [Fact]
    public void SampleMatchesTheLiveCalculatorAtEachStep()
    {
        var settings = new AppSettings { BedtimeLocal = "22:30", WakeTimeLocal = "06:30" };

        foreach (DaySample sample in DayPlan.Sample(settings, Date))
        {
            DateTime local = DateTime.SpecifyKind(Date + sample.Time, DateTimeKind.Local);
            double elevation = ScheduleSource.GetElevationDegrees(settings, local.ToUniversalTime(), local);
            ScheduleTarget live = ScheduleTargetCalculator.Compute(ScheduleTargetInputs.From(settings, elevation, local));
            Assert.Equal(live.Kelvin, sample.Kelvin);
            Assert.Equal(live.GlobalBrightness, sample.Brightness);
        }
    }

    [Fact]
    public void BedtimeAcrossMidnightStaysDimUntilWake()
    {
        var settings = Fixed();
        settings.BedtimeLocal = "23:30";
        settings.WakeTimeLocal = "07:00";

        var samples = DayPlan.Sample(settings, Date);

        foreach (int hour in new[] { 0, 3, 5 })
            Assert.Equal(settings.DeepNightBrightness, samples.Single(s => s.Time == TimeSpan.FromHours(hour)).Brightness, 3);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData(null, "07:00")]
    [InlineData("23:00", null)]
    [InlineData("07:00", "07:00")]
    [InlineData("junk", "junk")]
    public void BlankOrEqualBedAndWakeDoNotThrow(string? bed, string? wake)
    {
        var settings = Fixed();
        settings.BedtimeLocal = bed;
        settings.WakeTimeLocal = wake;
        settings.DeepNightOverlayColorHex = "#1";

        Assert.Equal(144, DayPlan.Sample(settings, Date).Count);
        Assert.NotNull(DayPlan.Handles(settings, Date));
    }

    [Theory]
    [InlineData(89.9)]
    [InlineData(-89.9)]
    public void PolarLatitudesDoNotThrow(double latitude)
    {
        var settings = new AppSettings { Latitude = latitude };

        foreach (var date in new[] { new DateTime(2026, 6, 21), new DateTime(2026, 12, 21) })
        {
            Assert.Equal(144, DayPlan.Sample(settings, date).Count);
            Assert.NotNull(DayPlan.Handles(settings, date));
        }
    }

    [Fact]
    public void SunModeHandlesAreNotDraggable()
    {
        var handles = DayPlan.Handles(new AppSettings(), Date);

        Assert.Equal(2, handles.Count);
        Assert.All(handles, handle => Assert.False(handle.Draggable));
    }

    [Fact]
    public void FixedModeHandlesAreDraggable()
    {
        var settings = Fixed();
        settings.BedtimeLocal = "22:30";

        var handles = DayPlan.Handles(settings, Date);

        Assert.Equal(
            [nameof(AppSettings.FixedSunriseLocal), nameof(AppSettings.FixedSunsetLocal), nameof(AppSettings.BedtimeLocal)],
            handles.Select(h => h.Setting));
        Assert.All(handles, handle => Assert.True(handle.Draggable));
    }
}
