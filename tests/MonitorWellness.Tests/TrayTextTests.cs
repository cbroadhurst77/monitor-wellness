using MonitorWellness.Core;

namespace MonitorWellness.Tests;

public class TrayTextTests
{
    private static readonly DateTime HalfPastTwo = new(2026, 12, 24, 14, 30, 0);

    [Fact]
    public void MigraineActiveMildWithAutoOff() =>
        Assert.Equal("Monitor Wellness — Migraine Mode ON (Mild) (auto-off 14:30)",
            TrayText.Migraine(true, true, HalfPastTwo, false));

    [Fact]
    public void MigraineActiveStrongWithoutAutoOff() =>
        Assert.Equal("Monitor Wellness — Migraine Mode ON", TrayText.Migraine(true, false, null, false));

    [Fact]
    public void MigraineFadingOut() =>
        Assert.Equal("Monitor Wellness — fading back to normal", TrayText.Migraine(false, false, null, true));

    [Fact]
    public void MigraineIdle() =>
        Assert.Equal("Monitor Wellness", TrayText.Migraine(false, false, null, false));

    [Fact]
    public void Paused() =>
        Assert.Equal("Monitor Wellness — paused until 14:30", TrayText.Paused(HalfPastTwo));

    [Fact]
    public void ScheduleWithFixedTimes() =>
        Assert.Equal("Monitor Wellness — 6500K, fixed times", TrayText.Schedule(6500, true, 12.34, false));

    [Fact]
    public void ScheduleWithSunAngleAndUnconfirmedLocation() =>
        Assert.Equal($"Monitor Wellness — 3400K, sun {-4.26:F1}° · set location",
            TrayText.Schedule(3400, false, -4.26, true));

    [Fact]
    public void NativeDisplayFullscreen() =>
        Assert.Equal("Monitor Wellness — native display for fullscreen app", TrayText.NativeDisplayFullscreen());

    [Fact]
    public void NativeDisplayRule() =>
        Assert.Equal("Monitor Wellness — native display for game.exe", TrayText.NativeDisplayRule("game.exe"));

    [Fact]
    public void LongProcessNameIsShortenedToWhatTheTrayAccepts()
    {
        string text = TrayText.NativeDisplayRule(new string('x', 200));

        Assert.Equal(127, text.Length);
        Assert.StartsWith("Monitor Wellness — native display for xxx", text);
    }

    [Fact]
    public void LimitLeavesShortTextAlone()
    {
        Assert.Equal(new string('x', 127), TrayText.Limit(new string('x', 127)));
        Assert.Equal(127, TrayText.Limit(new string('x', 128)).Length);
    }
}
