using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")] // finishing writes the (redirected) settings file
public class OnboardingViewModelTests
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
    private readonly List<bool> _previewStates = [];
    private readonly List<(bool Reminders, string? Plan)> _applied = [];
    private int _saves;

    private OnboardingViewModel Open()
        => new(new SettingsSession(_target, new Gamma(), new Overlay(), () => _saves++) { PreviewActiveChanged = _previewStates.Add },
            (reminders, plan) => _applied.Add((reminders, plan)));

    [Fact]
    public void HasThreeStepsLocationComfortHotkey()
    {
        using var model = Open();

        Assert.True(model.IsLocationStep);
        Assert.Equal("Step 1 of 3", model.ProgressText);
        Assert.False(model.CanGoBack);

        model.NextCommand.Execute(null);
        Assert.True(model.IsComfortStep);
        Assert.Equal("Step 2 of 3", model.ProgressText);

        model.NextCommand.Execute(null);
        Assert.True(model.IsHotkeyStep);
        Assert.Equal("Step 3 of 3", model.ProgressText);
        Assert.True(model.CanGoBack);
        Assert.False(model.CanGoNext);
    }

    [Fact]
    public void ComfortStepCarriesSafetyNoteRemindersAndDefaultPlan()
    {
        using var model = Open();
        model.NextCommand.Execute(null);

        Assert.Contains("not a medical device", Strings.OnboardingSafetyNote);
        Assert.False(model.WantsReminders); // opt-in
        Assert.Equal("", model.SelectedPlan);
        Assert.Equal(["", SensoryComfortPlans.Reading, SensoryComfortPlans.Balanced, SensoryComfortPlans.EarlySensitivity, SensoryComfortPlans.Recovery],
            model.Plans.Select(plan => plan.Value));

        model.SelectedPlan = SensoryComfortPlans.Recovery;
        Assert.True(_previewStates.Last()); // shown on screen at once

        model.SelectedPlan = "";
        Assert.False(_previewStates.Last());
    }

    [Fact]
    public void SkippingKeepsLondonDefaultAndSaysSo()
    {
        var model = Open();

        Assert.Contains("London", Strings.OnboardingLocationIntro);
        Assert.Contains("London", model.NextText);

        model.NextCommand.Execute(null);
        model.Finish();

        Assert.Equal(new AppSettings().Latitude, _target.Latitude);
        Assert.False(_target.LocationConfirmed);
        Assert.Equal(0, _saves);
        Assert.Equal((false, ""), Assert.Single(_applied));
    }

    [Fact]
    public void ClosingMidPreviewEndsPreview()
    {
        var model = Open();
        model.NextCommand.Execute(null);
        model.SelectedPlan = SensoryComfortPlans.Reading;
        Assert.True(_previewStates.Last());

        model.Dispose();

        Assert.False(_previewStates.Last());
    }

    [Fact]
    public void LeavingTheComfortStepEndsPreview()
    {
        using var model = Open();
        model.NextCommand.Execute(null);
        model.SelectedPlan = SensoryComfortPlans.Reading;
        Assert.True(_previewStates.Last());

        model.BackCommand.Execute(null);

        Assert.False(_previewStates.Last());
    }

    [Fact]
    public void FinishAppliesChoicesOnce()
    {
        var model = Open();
        model.Location.SetLocation(53.48, -2.24);
        Assert.Equal("Next", model.NextText);
        model.WantsReminders = true;
        model.NextCommand.Execute(null);
        model.SelectedPlan = SensoryComfortPlans.Reading;

        model.Finish();
        model.Finish();
        model.Dispose();

        Assert.Equal(53.48, _target.Latitude);
        Assert.True(_target.LocationConfirmed);
        Assert.Equal(1, _saves);
        Assert.Equal((true, SensoryComfortPlans.Reading), Assert.Single(_applied));
        Assert.False(_previewStates.Last());
    }

    [Fact]
    public void HotkeyStepNamesCtrlAltShiftR()
    {
        using var model = Open();

        Assert.Contains("Ctrl+Alt+Shift+R", Strings.OnboardingRestoreHotkey);
        Assert.Contains("Ctrl+Alt+Shift+M", model.MigraineHotkeyText);
    }
}
