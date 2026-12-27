using MonitorWellness.Core;
using MonitorWellness.Services;

namespace MonitorWellness.Tests;

public class MigraineAnnouncerTests
{
    private const string FullBalloon =
        "Migraine relief turned ON — the normal day/night schedule is paused until you turn it off.";

    private const string MildBalloon =
        "Migraine relief turned ON (mild) — the normal day/night schedule is paused until you turn it off.";

    private static MigraineAnnouncement Change(MigraineAnnouncer announcer, bool active, bool mild = false) =>
        announcer.OnStateChanged(active, mild, autoOffLocal: null, fadingOut: false);

    [Fact]
    public void Turning_on_at_full_strength_announces_it()
    {
        Assert.Equal(FullBalloon, Change(new MigraineAnnouncer(), active: true).Balloon);
    }

    [Fact]
    public void Turning_on_mild_says_mild()
    {
        Assert.Equal(MildBalloon, Change(new MigraineAnnouncer(), active: true, mild: true).Balloon);
    }

    [Fact]
    public void Staying_on_does_not_announce_again()
    {
        var announcer = new MigraineAnnouncer();
        Change(announcer, active: true);

        Assert.Null(Change(announcer, active: true).Balloon);
    }

    [Fact]
    public void Turning_on_again_after_off_announces_again()
    {
        var announcer = new MigraineAnnouncer();
        Change(announcer, active: true);

        Assert.Null(Change(announcer, active: false).Balloon);
        Assert.Equal(FullBalloon, Change(announcer, active: true).Balloon);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Active_icon_follows_the_state(bool active)
    {
        Assert.Equal(active, Change(new MigraineAnnouncer(), active).ShowActiveIcon);
    }

    [Fact]
    public void Tray_text_carries_the_state_details()
    {
        var autoOff = new DateTime(2026, 12, 24, 21, 30, 0);

        var on = new MigraineAnnouncer().OnStateChanged(true, true, autoOff, false);
        var fading = new MigraineAnnouncer().OnStateChanged(false, false, null, true);

        Assert.Equal("Monitor Wellness — Migraine Mode ON (Mild) (auto-off 21:30)", on.TrayText);
        Assert.Equal("Monitor Wellness — fading back to normal", fading.TrayText);
    }

    [Fact]
    public void Ending_migraine_mode_while_paused_keeps_the_pause_in_the_tray_text()
    {
        var until = new DateTime(2026, 12, 24, 15, 0, 0);

        var result = new MigraineAnnouncer().OnStateChanged(false, false, null, false, until);

        Assert.Equal("Monitor Wellness — paused until 15:00", result.TrayText);
    }

    [Fact]
    public void Active_migraine_mode_takes_the_tray_text_over_a_pause()
    {
        var until = new DateTime(2026, 12, 24, 15, 0, 0);

        var result = new MigraineAnnouncer().OnStateChanged(true, false, null, false, until);

        Assert.Equal(TrayText.Migraine(true, false, null, false), result.TrayText);
    }

    [Fact]
    public void Pausing_outside_migraine_mode_shows_the_pause_in_the_tray_text()
    {
        var until = new DateTime(2026, 12, 24, 15, 0, 0);

        Assert.Equal("Monitor Wellness — paused until 15:00", MigraineAnnouncer.TrayTextForPause(false, until));
    }

    [Fact]
    public void Pausing_in_migraine_mode_leaves_the_migraine_tray_text_alone()
    {
        var until = new DateTime(2026, 12, 24, 15, 0, 0);

        Assert.Null(MigraineAnnouncer.TrayTextForPause(true, until));
    }
}
