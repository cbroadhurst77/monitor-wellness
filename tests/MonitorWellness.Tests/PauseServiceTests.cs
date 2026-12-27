using MonitorWellness.Core;
using MonitorWellness.Services;

namespace MonitorWellness.Tests;

public class PauseServiceTests
{
    private DateTime _now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
    private readonly ScheduleOverrideState _overrides = new();
    private int _changes;

    private PauseService CreateService()
    {
        var service = new PauseService(_overrides, () => _now);
        service.Changed += () => _changes++;
        return service;
    }

    [Fact]
    public void Pause_SetsEndTimeAndRaisesChangedOnce()
    {
        PauseService service = CreateService();

        service.Pause(TimeSpan.FromHours(1));

        Assert.True(service.IsPaused);
        Assert.Equal(_now.AddHours(1), _overrides.PauseUntilUtc);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public void ExpireIfDue_AfterSleepingPastTheEnd_Resumes()
    {
        PauseService service = CreateService();
        service.Pause(TimeSpan.FromHours(1));
        _now = _now.AddHours(9);

        Assert.True(service.ExpireIfDue());
        Assert.False(service.IsPaused);
        Assert.Equal(2, _changes);
    }

    [Fact]
    public void ExpireIfDue_BeforeTheEnd_StaysPaused()
    {
        PauseService service = CreateService();
        service.Pause(TimeSpan.FromHours(1));
        _now = _now.AddMinutes(59);

        Assert.False(service.ExpireIfDue());
        Assert.True(service.IsPaused);
    }

    [Fact]
    public void Pause_WhilePaused_ReplacesTheEndTime()
    {
        PauseService service = CreateService();
        service.Pause(TimeSpan.FromHours(2));

        service.Pause(TimeSpan.FromMinutes(30));

        Assert.Equal(_now.AddMinutes(30), _overrides.PauseUntilUtc);
    }

    [Fact]
    public void Resume_WhenNotPaused_DoesNotThrow()
    {
        PauseService service = CreateService();

        service.Resume();

        Assert.False(service.IsPaused);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void UntilTomorrow_NearMidnight_EndsInTheFuture(int minutesFromMidnight)
    {
        DateTime now = new DateTime(2026, 6, 2, 0, 0, 0).AddMinutes(minutesFromMidnight);

        DateTime end = SchedulePause.ComputeUntilTomorrowLocal(now);

        Assert.True(end - now > TimeSpan.Zero);
        Assert.Equal(now.Date.AddDays(1).AddHours(8), end);
    }
}
