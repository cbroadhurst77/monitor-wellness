using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")]
public sealed class AppsViewModelTests : IDisposable
{
    private sealed class Gamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers => [];
        public void RestoreAllToBaseline() { }
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public IReadOnlyCollection<string> DeviceNames => [];
        public void Apply(IReadOnlyDictionary<string, (Color Color, double Opacity)> targets) { }
        public void ApplyDim(IReadOnlyDictionary<string, double> brightness, Color color) { }
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private readonly SettingsSession _session = new(new AppSettings(), new Gamma(), new Overlay(), () => { });
    private string? _foreground;

    public void Dispose() => _session.Dispose();

    private ForegroundAppTracker Tracker() => new(() => _foreground, "MonitorWellness");

    [Fact]
    public void CaptureIgnoresOwnProcess()
    {
        ForegroundAppTracker tracker = Tracker();
        _foreground = "vlc";
        tracker.Capture();

        _foreground = "monitorwellness";
        tracker.Capture();

        Assert.Equal("vlc", tracker.LastOtherApp);
    }

    [Fact]
    public void CaptureKeepsPreviousWhenForegroundUnreadable()
    {
        ForegroundAppTracker tracker = Tracker();
        _foreground = "vlc";
        tracker.Capture();

        _foreground = null;
        tracker.Capture();

        Assert.Equal("vlc", tracker.LastOtherApp);
    }

    [Fact]
    public void AddRuleUsesLastOtherApp()
    {
        ForegroundAppTracker tracker = Tracker();
        _foreground = "photoshop.exe";
        tracker.Capture();
        var model = new AppsViewModel(_session, () => tracker.LastOtherApp);

        model.AddRuleCommand.Execute(null);
        model.AddRuleCommand.Execute(null);

        ApplicationComfortRule rule = Assert.Single(_session.Draft.ApplicationComfortRules);
        Assert.Equal("photoshop", rule.ProcessName);
        Assert.Null(rule.WindowTitleContains);
        Assert.Single(model.Rules);
        Assert.Equal("", model.Error);
        Assert.True(_session.IsDirty);
    }

    [Fact]
    public void AddRuleWithNoCapturedAppShowsInPlaceError()
    {
        var model = new AppsViewModel(_session, () => null);

        model.AddRuleCommand.Execute(null);

        Assert.NotEqual("", model.Error);
        Assert.Empty(_session.Draft.ApplicationComfortRules);
    }
}
