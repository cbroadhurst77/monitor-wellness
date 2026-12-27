using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")] // saves write the (redirected) settings file
public class ScheduleViewModelTests
{
    private sealed class Gamma : IGammaSource
    {
        public int Restores;
        public IReadOnlyCollection<IGammaController> Controllers { get; } = [];
        public void RestoreAllToBaseline() => Restores++;
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public IReadOnlyCollection<string> DeviceNames { get; } = ["D1"];
        public void Apply(IReadOnlyDictionary<string, (Color, double)> opacityByDevice) { }
        public void ApplyDim(IReadOnlyDictionary<string, double> brightnessByDevice, Color dimColor) { }
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private readonly AppSettings _target = new();
    private readonly Gamma _gamma = new();
    private readonly List<bool> _previewStates = [];

    private SettingsSession Open()
        => new(_target, _gamma, new Overlay(), () => { }) { PreviewActiveChanged = _previewStates.Add };

    [Fact]
    public void DraggingAHandleUpdatesTheTimeFieldAndDraft()
    {
        using var session = Open();
        var model = new ScheduleViewModel(session) { UseFixedTimes = true };

        model.SetHandle(nameof(AppSettings.FixedSunsetLocal), new TimeSpan(20, 13, 0));

        Assert.Equal("20:15", model.FixedSunset);
        Assert.Equal("20:15", session.Draft.FixedSunsetLocal);
        Assert.Equal(new TimeSpan(20, 15, 0), model.Handles.Single(h => h.Setting == nameof(AppSettings.FixedSunsetLocal)).Time);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TryCoolerAndWarmerEndPreviewOnNavigateAway(bool cooler)
    {
        var session = Open();
        using var main = new MainViewModel(session, new TodayViewModel(new FakeAppControl()), _ => { });
        main.Navigate(AppPage.Schedule);

        (cooler ? main.Schedule.TryCoolerCommand : main.Schedule.TryWarmerCommand).Execute(null);
        Assert.Equal(cooler ? 6500 : 4500, session.Draft.DayKelvin);
        Assert.Equal(cooler ? 4200 : 3400, session.Draft.NightKelvin);
        Assert.True(_previewStates[^1]);

        main.Navigate(AppPage.Today);

        Assert.False(_previewStates[^1]);
        Assert.Equal(1, _gamma.Restores);
    }

    [Fact]
    public void EditsMarkTheDraftDirtyAndRevertShowsSavedValuesAgain()
    {
        var session = Open();
        using var main = new MainViewModel(session, new TodayViewModel(new FakeAppControl()), _ => { });

        main.Schedule.DayKelvin = 5000;
        Assert.True(main.IsDirty);

        main.RevertCommand.Execute(null);

        Assert.False(main.IsDirty);
        Assert.Equal(_target.DayKelvin, main.Schedule.DayKelvin);
    }

    [Fact]
    public void SavingEndsThePreviewAndTidiesHiddenFields()
    {
        using var session = Open();
        var model = new ScheduleViewModel(session);
        model.UseFixedTimes = true;
        model.FixedSunrise = "junk";
        model.UseSunTimes = true;
        model.BedtimeEnabled = true;
        model.WakeTime = "06:30";
        model.BedtimeEnabled = false;
        model.DayKelvin = 5000;

        Assert.True(session.TrySave(out string error), error);

        Assert.False(_previewStates[^1]);
        Assert.Equal(FixedTimeSchedule.DefaultSunrise, _target.FixedSunriseLocal);
        Assert.Null(_target.BedtimeLocal);
        Assert.Null(_target.WakeTimeLocal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("25:00")]
    public void EnabledBedtimeMustBeATime(string bedtime)
    {
        using var session = Open();
        var model = new ScheduleViewModel(session) { BedtimeEnabled = true, Bedtime = bedtime };

        Assert.False(session.TrySave(out string error));
        Assert.Equal("Bedtime must be in HH:mm format, e.g. 22:30.", error);
        Assert.Equal(error, model.BedtimeWarning);
    }

    [Fact]
    public void JunkCoordinatesAreNotSaved()
    {
        using var session = Open();
        var model = new ScheduleViewModel(session) { Latitude = "north" };

        Assert.Equal("north", model.Latitude);
        Assert.False(session.TrySave(out _));
    }

    [Fact]
    public async Task FindingATownFillsTheCoordinates()
    {
        using var session = Open();
        var model = new ScheduleViewModel(session, _ => Task.FromResult<GeocodingResult?>(new(53.48, -2.24, "Manchester")))
        {
            LocationQuery = "Manchester",
        };

        await model.FindAsync();

        Assert.Equal("53.4800", model.Latitude);
        Assert.Equal("Found: Manchester", model.LocationMessage);
        Assert.False(model.ShowLocationBanner);
    }

    [Fact]
    public void ConfirmingLondonIsRememberedOnSave()
    {
        using var session = Open();
        var model = new ScheduleViewModel(session);
        Assert.True(model.ShowLocationBanner);

        model.ConfirmLondonCommand.Execute(null);

        Assert.False(model.ShowLocationBanner);
        Assert.True(session.TrySave(out _));
        Assert.True(_target.LocationConfirmed);
    }

    [Fact]
    public void MovingTheMapMarkerStaysOnTheGlobe()
    {
        using var session = Open();
        var model = new ScheduleViewModel(session);

        model.SetLocation(95, -185);

        Assert.Equal("90.0000", model.Latitude);
        Assert.Equal("-180.0000", model.Longitude);
    }
}
