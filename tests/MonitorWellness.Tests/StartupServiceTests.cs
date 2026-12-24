using MonitorWellness.Core;
using MonitorWellness.Services;

namespace MonitorWellness.Tests;

public class StartupServiceTests
{
    private readonly AppSettings _settings = new();
    private int _saves;

    private StartupService Create(Func<bool> register, Func<bool>? unregister = null, string? note = null) =>
        new(_settings, register, unregister ?? (() => true), () => note, () => _saves++);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Success_updates_the_setting_and_saves_once(bool enabled)
    {
        _settings.AutoStartEnabled = !enabled;

        StartupChangeResult result = Create(() => true).SetEnabled(enabled);

        Assert.Equal(new StartupChangeResult(enabled, null, null), result);
        Assert.Equal(enabled, _settings.AutoStartEnabled);
        Assert.Equal(1, _saves);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public void Failure_changes_nothing_and_warns(bool enabled, bool throws)
    {
        _settings.AutoStartEnabled = !enabled;
        bool Fail() => throws ? throw new InvalidOperationException("UAC declined") : false;

        StartupChangeResult result = Create(Fail, Fail).SetEnabled(enabled);

        // A refused UAC prompt is a false return; a throw is something else and mustn't blame UAC.
        string warning = (enabled, throws) switch
        {
            (_, true) => "Couldn't change the auto-start entry — see the debug log.",
            (true, false) => "Couldn't set up auto-start — this needs administrator approval (UAC prompt), which may have been cancelled or blocked by IT policy.",
            _ => "Couldn't remove the auto-start entry — the UAC prompt may have been cancelled.",
        };
        Assert.Equal(new StartupChangeResult(!enabled, null, warning), result);
        Assert.Equal(!enabled, _settings.AutoStartEnabled);
        Assert.Equal(0, _saves);
    }

    [Fact]
    public void Registration_note_is_passed_through()
    {
        StartupChangeResult result = Create(() => true, note: "used the Run key").SetEnabled(true);

        Assert.Equal("used the Run key", result.Note);
    }
}
