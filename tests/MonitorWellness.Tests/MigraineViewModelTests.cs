using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")]
public sealed class MigraineViewModelTests : IDisposable
{
    private sealed class Gamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers => [];
        public int Restores { get; private set; }
        public void RestoreAllToBaseline() => Restores++;
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public IReadOnlyCollection<string> DeviceNames => ["D1"];
        public List<(Color Color, double Opacity)> Applied { get; } = [];
        public void Apply(IReadOnlyDictionary<string, (Color Color, double Opacity)> targets)
            => Applied.AddRange(targets.Values);
        public void ApplyDim(IReadOnlyDictionary<string, double> brightness, Color color) { }
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private readonly FakeAppControl _control = new();
    private readonly Overlay _overlay = new();
    private readonly SettingsSession _session;
    private readonly MigraineViewModel _model;

    public MigraineViewModelTests()
    {
        _session = new SettingsSession(new AppSettings(), new Gamma(), _overlay, () => { });
        _model = new MigraineViewModel(_session, _control);
    }

    public void Dispose()
    {
        _model.Dispose();
        _session.Dispose();
    }

    [Fact]
    public void ActivateFullAndMildCallControl()
    {
        _model.ActivateFullCommand.Execute(null);
        _model.ActivateMildCommand.Execute(null);

        Assert.Equal(["ActivateMigraine:full", "ActivateMigraine:mild"], _control.Calls);
    }

    [Fact]
    public void DeactivateEnabledOnlyWhenActive()
    {
        Assert.False(_model.DeactivateCommand.CanExecute(null));

        _control.State = _control.State with { MigraineActive = true };
        _control.RaiseChanged();

        Assert.True(_model.DeactivateCommand.CanExecute(null));
        _model.DeactivateCommand.Execute(null);
        Assert.Contains("DeactivateMigraine", _control.Calls);
    }

    [Fact]
    public void GentlePresetSets050And008()
    {
        _model.GentleCommand.Execute(null);

        Assert.Equal(0.5, _session.Draft.MigraineOverlayOpacity);
        Assert.Equal(0.08, _session.Draft.MigraineContrastReduction);
    }

    [Fact]
    public void StrongPresetSets085And022()
    {
        _model.StrongCommand.Execute(null);

        // The brief says 0.85; the overlay cap is what the old window really applied.
        Assert.Equal(BrightnessSafety.MaximumOverlayOpacity, _session.Draft.MigraineOverlayOpacity);
        Assert.Equal(0.22, _session.Draft.MigraineContrastReduction);
        Assert.Equal(BrightnessSafety.MaximumOverlayOpacity, _overlay.Applied[^1].Opacity);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(1, 0.3)]
    public void ContrastClampedTo0To03(double typed, double kept)
    {
        _model.Contrast = typed;

        Assert.Equal(kept, _session.Draft.MigraineContrastReduction);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(999, 240)]
    public void AutoRevertRange0To240(int typed, int kept)
    {
        _model.AutoRevertMinutes = typed;

        Assert.Equal(kept, _session.Draft.MigraineAutoRevertMinutes);
    }

    [Fact]
    public void AnInvalidColourWarnsAndPreviewsNothing()
    {
        _model.OverlayColorHex = "not-a-colour";

        Assert.NotEqual("", _model.ColorWarning);
        Assert.Empty(_overlay.Applied);
    }

    [Fact]
    public void HotkeyNeedsAModifier()
    {
        uint before = _session.Draft.MigraineHotkeyKey;

        _model.SetHotkey(0, 0x4E);

        Assert.NotEqual("", _model.HotkeyWarning);
        Assert.Equal(before, _session.Draft.MigraineHotkeyKey);

        _model.SetHotkey(GlobalHotkey.MOD_CONTROL, 0x4E);

        Assert.Equal("", _model.HotkeyWarning);
        Assert.Equal("Ctrl+N", _model.HotkeyText);
    }
}
