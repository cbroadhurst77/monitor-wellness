using MonitorWellness.Core;
using MonitorWellness.Services;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")] // saves write the (redirected) settings file
public class SettingsSessionTests
{
    private sealed class Gamma : IGammaSource
    {
        public int Restores;
        public IReadOnlyCollection<IGammaController> Controllers { get; } = [];
        public void RestoreAllToBaseline() => Restores++;
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public int Clears;
        public bool Throws;
        public Dictionary<string, (Color, double)> Applied = new();
        public IReadOnlyCollection<string> DeviceNames { get; } = ["D1"];
        public void Apply(IReadOnlyDictionary<string, (Color, double)> opacityByDevice) => Applied = opacityByDevice.ToDictionary();
        public void ApplyDim(IReadOnlyDictionary<string, double> brightnessByDevice, Color dimColor) { }
        public void Clear()
        {
            if (Throws) throw new InvalidOperationException("overlay gone");
            Clears++;
        }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private readonly AppSettings _target = new();
    private readonly Gamma _gamma = new();
    private readonly Overlay _overlay = new();
    private int _saved;

    private SettingsSession Open() => new(_target, _gamma, _overlay, () => _saved++);

    [Fact]
    public void SaveKeepsAppOwnedStateChangedSinceOpen()
    {
        using var session = Open();
        session.Draft.DayKelvin = 5000;
        _target.HasCompletedOnboarding = true;

        Assert.True(session.TrySave(out string error), error);
        Assert.True(_target.HasCompletedOnboarding);
        Assert.Equal(5000, _target.DayKelvin);
        Assert.Equal(1, _saved);
        Assert.False(session.IsDirty);
    }

    [Fact]
    public void SaveRejectsKelvinOutsideGammaSafeRange() => AssertRejected(draft => draft.NightKelvin = 1900);

    [Fact]
    public void SaveRejectsBrightnessBelowMinimum() => AssertRejected(draft => draft.NightBrightness = 0.05);

    [Fact]
    public void SaveRejectsBadBreakHours() => AssertRejected(draft =>
    {
        draft.BreakReminderLimitToHours = true;
        draft.BreakReminderFromLocal = "later";
    });

    private void AssertRejected(Action<AppSettings> breakIt)
    {
        using var session = Open();
        string before = System.Text.Json.JsonSerializer.Serialize(_target);
        breakIt(session.Draft);

        Assert.False(session.TrySave(out string error));
        Assert.NotEmpty(error);
        Assert.Equal(before, System.Text.Json.JsonSerializer.Serialize(_target));
        Assert.Equal(0, _saved);
    }

    [Fact]
    public void RevertRestoresDraft()
    {
        using var session = Open();
        Assert.False(session.IsDirty);
        session.Draft.DayKelvin = 5000;
        Assert.True(session.IsDirty);

        session.Revert();

        Assert.Equal(_target.DayKelvin, session.Draft.DayKelvin);
        Assert.False(session.IsDirty);
    }

    [Fact]
    public void ResetToDefaultsKeepsLocationAndMonitorSetup()
    {
        _target.Latitude = 10;
        _target.DayKelvin = 5000;
        _target.ExcludedMonitors.Add("D1");
        using var session = Open();

        session.ResetToDefaults();

        Assert.Equal(new AppSettings().DayKelvin, session.Draft.DayKelvin);
        Assert.Equal(10, session.Draft.Latitude);
        Assert.Contains("D1", session.Draft.ExcludedMonitors);
        Assert.Equal(5000, _target.DayKelvin);
    }

    [Fact]
    public void PreviewNeverGoesBelowTheVisibilityFloor()
    {
        using var session = Open();

        session.Preview(5000, 0);

        Assert.Equal(1 - BrightnessSafety.MinimumVisibleBrightness, _overlay.Applied["D1"].Item2, 3);
    }

    [Fact]
    public void DisposeEndsPreview()
    {
        var session = Open();
        session.Preview(5000, 0.5);

        session.Dispose();

        Assert.Equal(1, _overlay.Clears);
        Assert.Equal(1, _gamma.Restores);
    }

    [Fact]
    public void DisposeWithoutPreviewLeavesTheScreenAlone()
    {
        Open().Dispose();

        Assert.Equal(0, _overlay.Clears);
        Assert.Equal(0, _gamma.Restores);
    }

    [Fact]
    public void EndPreviewNeverThrowsWhenOverlayThrows()
    {
        using var session = Open();
        session.Preview(5000, 0.5);
        _overlay.Throws = true;

        session.EndPreview();

        Assert.Equal(1, _gamma.Restores);
    }
}
