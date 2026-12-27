using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

/// <summary>Smaller items left over from the review of 0.3.0.</summary>
[Collection("AppDataStores")] // saves write the (redirected) settings file
public class ReviewLeftovers030Tests
{
    private sealed class Gamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers { get; } = [];
        public void RestoreAllToBaseline() { }
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public int Shown;
        public IReadOnlyCollection<string> DeviceNames { get; } = ["D1"];
        public void Apply(IReadOnlyDictionary<string, (Color, double)> opacityByDevice) => Shown++;
        public void ApplyDim(IReadOnlyDictionary<string, double> brightnessByDevice, Color dimColor) => Shown++;
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private readonly AppSettings _live = new();
    private readonly Overlay _overlay = new();
    private readonly List<bool> _held = [];

    private SettingsSession Open(bool migraine = false)
        => new(_live, new Gamma(), _overlay, () => { })
        {
            PreviewActiveChanged = _held.Add,
            MigraineActive = () => migraine,
        };

    [Fact]
    public void PreviewingOtherSettingsLeavesMigraineModeOnScreen()
    {
        using var session = Open(migraine: true);

        session.Preview(6500, 1.0);

        Assert.Equal(0, _overlay.Shown);
        Assert.DoesNotContain(true, _held);
    }

    [Fact]
    public void PreviewingOtherSettingsEndsAMigraineLookPreview()
    {
        using var session = Open(migraine: true);
        session.PreviewMigraine();

        session.Preview(6500, 1.0);

        Assert.False(_held[^1]); // the running Migraine Mode gets the screen back
    }

    [Theory]
    [InlineData(false, 5000)]
    [InlineData(true, 6500)]
    public void ResetToDefaultsAsksFirst(bool agreed, int dayKelvin)
    {
        _live.DayKelvin = 5000;
        var session = Open();
        using var model = new MainViewModel(session, new TodayViewModel(new FakeAppControl()), confirmReset: () => agreed);

        model.ResetCommand.Execute(null);

        Assert.Equal(dayKelvin, session.Draft.DayKelvin);
    }

    [Fact]
    public void AnAppRuleCanBeAddedWithoutHavingSwitchedFromThatApp()
    {
        using var session = Open();
        var model = new AppsViewModel(session, () => null);

        model.AddBlankRuleCommand.Execute(null);

        Assert.Equal("", Assert.Single(model.Rules).ProcessName);
        Assert.Equal("", Assert.Single(session.Draft.ApplicationComfortRules).ProcessName);
        Assert.False(session.TrySave(out _)); // refused until it names an app
    }

    [Fact]
    public void TheScheduleStaysHeldUntilTheHoldAndThePreviewHaveBothEnded()
    {
        using var session = Open();
        IDisposable hold = session.HoldSchedule();
        session.Preview(5000, 0.8);

        session.EndPreview();
        Assert.Equal([true], _held);

        hold.Dispose();
        hold.Dispose(); // harmless
        Assert.Equal([true, false], _held);
    }

    [Fact]
    public void ReleasingAHoldDuringAPreviewKeepsTheScheduleOffTheScreen()
    {
        using var session = Open();
        session.Preview(5000, 0.8);

        session.HoldSchedule().Dispose();

        Assert.Equal([true], _held);
    }

    [Fact]
    public void ClosingTheWelcomeWindowShowsWhyTheLocationWasNotSavedOnce()
    {
        using var model = new OnboardingViewModel(Open(), (_, _) => { });
        model.Location.Latitude = "200";
        model.Location.Longitude = "10";

        Assert.False(model.CanClose());
        Assert.NotEqual("", model.Error);
        Assert.True(model.CanClose()); // never traps the person
    }
}
