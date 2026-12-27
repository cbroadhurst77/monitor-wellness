using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")]
public sealed class ScreensViewModelTests : IDisposable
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

    private static readonly MonitorInfo Screen = new(@"\\.\DISPLAY1", "Test panel", true, "HW-1");

    private readonly AppSettings _live = new() { MonitorDimMultiplier = new() { ["unplugged"] = 2.0 } };
    private readonly SettingsSession _session;

    public ScreensViewModelTests()
        => _session = new SettingsSession(_live, new Gamma(), new Overlay(), () => { });

    public void Dispose() => _session.Dispose();

    private ScreensViewModel Model(
        IReadOnlyList<MonitorInfo> monitors,
        Func<IReadOnlyList<DdcCiBrightnessCapability>>? probe = null)
        => new(_session, () => [.. monitors.Select(m => m.DeviceName)], () => monitors, probe ?? (() => []), () => { });

    [Fact]
    public void ScreensListsExcludeColourAccurateDimKelvinHardware()
    {
        ScreenRow row = Assert.Single(Model([Screen]).Screens);
        string key = MonitorKeys.For(Screen);

        Assert.False(row.HardwareOn);
        Assert.False(row.CanSwitchHardware);
        row.IsExcluded = true;
        row.IsColourAccurate = true;
        row.DimText = "0.8";
        row.KelvinText = "-300";

        Assert.Equal([key], _session.Draft.ExcludedMonitors);
        Assert.Equal([key], _session.Draft.ColorExcludedMonitors);
        Assert.Equal(0.8, _session.Draft.MonitorDimMultiplier[key]);
        Assert.Equal(-300, _session.Draft.MonitorKelvinOffset[key]);
        Assert.Equal(2.0, _session.Draft.MonitorDimMultiplier["unplugged"]);

        row.RecordVerified();

        Assert.True(row.HardwareOn);
        Assert.True(_session.Draft.HardwareBrightnessSafetyByMonitor.Values.Single().IsApproved);
        row.HardwareOn = false;
        Assert.False(_session.Draft.HardwareBrightnessSafetyByMonitor.Values.Single().IsApproved);
    }

    [Theory]
    [InlineData("-0.1")]
    [InlineData("5.1")]
    [InlineData("bright")]
    public void MultiplierOutside0To5Rejected(string typed)
    {
        ScreenRow row = Assert.Single(Model([Screen]).Screens);

        row.DimText = typed;

        Assert.NotEqual("", row.Error);
        Assert.False(_session.Draft.MonitorDimMultiplier.ContainsKey(MonitorKeys.For(Screen)));

        row.DimText = "5";

        Assert.Equal("", row.Error);
        Assert.Equal(5.0, _session.Draft.MonitorDimMultiplier[MonitorKeys.For(Screen)]);
    }

    [Fact]
    public void NoMonitorsShowsEmptyState()
    {
        ScreensViewModel model = Model([]);

        Assert.Empty(model.Screens);
        Assert.True(model.HasNoScreens);
    }

    [Fact]
    public async Task SlowCapabilityProbeDoesNotBlockConstruction()
    {
        using var release = new ManualResetEventSlim();
        ScreensViewModel model = Model([Screen], () =>
        {
            release.Wait(TimeSpan.FromSeconds(30));
            return [new DdcCiBrightnessCapability(Screen.DeviceName, true, true, "")];
        });

        Assert.False(model.ProbeTask.IsCompleted);
        string checking = model.Readiness;

        release.Set();
        await model.ProbeTask;

        Assert.NotEqual(checking, model.Readiness);
    }
}
