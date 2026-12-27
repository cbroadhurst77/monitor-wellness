using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

public sealed record OnboardingPlan(string Value, string Label);

/// <summary>The first-run welcome: location, comfort, shortcuts. Nothing is kept until it is left.</summary>
internal sealed class OnboardingViewModel : ObservableObject, IDisposable
{
    private const int Comfort = 1;
    private const int LastStep = 2;

    private readonly SettingsSession _session;
    private readonly Action<bool, string?> _applyChoices;
    private int _step;
    private string _selectedPlan = "";
    private string _error = "";
    private bool _wantsReminders;
    private bool _finished;
    private bool _closeWarned;

    public OnboardingViewModel(SettingsSession session, Action<bool, string?> applyChoices)
    {
        _session = session;
        _applyChoices = applyChoices;
        Location = new ScheduleViewModel(session);
        Location.Edited += () => OnPropertyChanged(nameof(NextText));
        NextCommand = new RelayCommand(() => Go(_step + 1), () => CanGoNext);
        BackCommand = new RelayCommand(() => Go(_step - 1), () => CanGoBack);
    }

    public ScheduleViewModel Location { get; }
    public RelayCommand NextCommand { get; }
    public RelayCommand BackCommand { get; }

    public IReadOnlyList<OnboardingPlan> Plans { get; } =
    [
        new("", Strings.OnboardingPlanNone),
        new(SensoryComfortPlans.Reading, Strings.OnboardingPlanReading),
        new(SensoryComfortPlans.Balanced, Strings.OnboardingPlanBalanced),
        new(SensoryComfortPlans.EarlySensitivity, Strings.OnboardingPlanEarly),
        new(SensoryComfortPlans.Recovery, Strings.OnboardingPlanRecovery),
    ];

    public bool IsLocationStep => _step == 0;
    public bool IsComfortStep => _step == Comfort;
    public bool IsHotkeyStep => _step == LastStep;
    public bool CanGoBack => _step > 0;
    public bool CanGoNext => _step < LastStep;

    public string ProgressText => Strings.OnboardingProgress(_step + 1, LastStep + 1);

    public string Title => _step switch
    {
        0 => Strings.OnboardingLocationTitle,
        Comfort => Strings.OnboardingComfortTitle,
        _ => Strings.OnboardingHotkeyTitle,
    };

    public string NextText => IsLocationStep && !LocationChosen ? Strings.OnboardingSkipLocation : Strings.OnboardingNext;

    public string MigraineHotkeyText => Strings.OnboardingMigraineHotkey(
        MigraineViewModel.FormatHotkey(_session.Saved.MigraineHotkeyModifiers, _session.Saved.MigraineHotkeyKey));

    public bool WantsReminders
    {
        get => _wantsReminders;
        set => SetProperty(ref _wantsReminders, value);
    }

    public string SelectedPlan
    {
        get => _selectedPlan;
        set
        {
            if (SetProperty(ref _selectedPlan, value ?? ""))
                ShowPreview();
        }
    }

    public string Error
    {
        get => _error;
        private set => SetProperty(ref _error, value);
    }

    private bool LocationChosen
        => _session.Draft.Latitude != _session.Saved.Latitude
            || _session.Draft.Longitude != _session.Saved.Longitude
            || _session.Draft.LocationConfirmed != _session.Saved.LocationConfirmed;

    private void Go(int step)
    {
        _step = Math.Clamp(step, 0, LastStep);
        ShowPreview();
        OnPropertyChanged(string.Empty);
        NextCommand.NotifyCanExecuteChanged();
        BackCommand.NotifyCanExecuteChanged();
    }

    private void ShowPreview()
    {
        if (IsComfortStep && SensoryComfortPlans.TryGetSchedule(_selectedPlan, out SensoryComfortSchedule plan))
            _session.Preview(plan.NightKelvin, plan.NightBrightness);
        else
            _session.EndPreview();
    }

    /// <summary>Keeps the choices. False, with <see cref="Error"/> set, when the location can't be saved.</summary>
    public bool Finish()
    {
        if (_finished)
            return true;
        _session.EndPreview();

        if (LocationChosen)
        {
            // Only the location is taken from the draft: anything changed elsewhere meanwhile stays.
            double latitude = _session.Draft.Latitude, longitude = _session.Draft.Longitude;
            bool confirmed = _session.Draft.LocationConfirmed;
            _session.Revert();
            _session.Draft.Latitude = latitude;
            _session.Draft.Longitude = longitude;
            _session.Draft.LocationConfirmed = confirmed;
            if (!_session.TrySave(out string error))
            {
                Error = error;
                return false;
            }
        }

        _finished = true;
        _applyChoices(WantsReminders, SelectedPlan);
        return true;
    }

    /// <summary>
    /// Whether the window may close. The first failure to save keeps it open so <see cref="Error"/>
    /// can be read; the next attempt closes it regardless.
    /// </summary>
    public bool CanClose()
    {
        if (Finish() || _closeWarned)
            return true;
        _closeWarned = true;
        return false;
    }

    /// <summary>The window has gone: keeps what can be kept and takes any preview off the screen.</summary>
    public void Dispose()
    {
        if (!Finish())
        {
            _finished = true;
            _applyChoices(WantsReminders, SelectedPlan);
        }
        _session.Dispose();
    }
}
