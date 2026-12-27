using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

/// <summary>What the General page needs from the app: dialogs, Start with Windows and the support tools.</summary>
internal sealed record GeneralSources(
    Func<string, bool> Confirm,
    Func<string?> PickImportPath,
    Func<string?> PickExportPath,
    Func<string, string?> AskProfileName,
    Func<bool> StartupEnabled,
    Func<bool, StartupChangeResult> SetStartup,
    Action ShowAbout,
    Action ShowTroubleshooting,
    Action ShowStartupDiagnostics,
    Action ExportDiagnosticBundle,
    Action OpenLogs,
    Action Restart)
{
    public static GeneralSources None { get; } = new(
        _ => false, () => null, () => null, _ => null,
        () => false, _ => new StartupChangeResult(false, null, null),
        () => { }, () => { }, () => { }, () => { }, () => { }, () => { });
}

internal sealed record DefaultPlanOption(string Value, string Label);

/// <summary>The General page: profiles, backup, starting with Windows, updates and support.</summary>
internal sealed class GeneralViewModel : ObservableObject
{
    private readonly SettingsSession _session;
    private readonly GeneralSources _sources;
    private bool _startWithWindows;
    private string? _selectedProfile;
    private string _startupMessage = "";
    private string _status = "";
    private string _error = "";

    public GeneralViewModel(SettingsSession session, GeneralSources sources)
    {
        _session = session;
        _sources = sources;
        LoadProfileCommand = new RelayCommand(LoadProfile);
        SaveProfileCommand = new RelayCommand(SaveProfile);
        DeleteProfileCommand = new RelayCommand(DeleteProfile);
        ImportCommand = new RelayCommand(Import);
        ExportCommand = new RelayCommand(Export);
        AboutCommand = new RelayCommand(sources.ShowAbout);
        TroubleshootingCommand = new RelayCommand(sources.ShowTroubleshooting);
        StartupDiagnosticsCommand = new RelayCommand(sources.ShowStartupDiagnostics);
        DiagnosticBundleCommand = new RelayCommand(sources.ExportDiagnosticBundle);
        OpenLogsCommand = new RelayCommand(sources.OpenLogs);
        RestartCommand = new RelayCommand(sources.Restart);
        _startWithWindows = sources.StartupEnabled();
        RefreshProfiles();
    }

    /// <summary>One value in the draft changed.</summary>
    public event Action? Edited;

    /// <summary>A profile or a file replaced values that other pages show.</summary>
    public event Action? Loaded;

    public ObservableCollection<string> Profiles { get; } = [];
    public RelayCommand LoadProfileCommand { get; }
    public RelayCommand SaveProfileCommand { get; }
    public RelayCommand DeleteProfileCommand { get; }
    public RelayCommand ImportCommand { get; }
    public RelayCommand ExportCommand { get; }
    public RelayCommand AboutCommand { get; }
    public RelayCommand TroubleshootingCommand { get; }
    public RelayCommand StartupDiagnosticsCommand { get; }
    public RelayCommand DiagnosticBundleCommand { get; }
    public RelayCommand OpenLogsCommand { get; }
    public RelayCommand RestartCommand { get; }

    public IReadOnlyList<DefaultPlanOption> DefaultPlanOptions { get; } =
    [
        new("", Strings.PlanNone),
        new(SensoryComfortPlans.Balanced, Strings.PlanBalanced),
        new(SensoryComfortPlans.Reading, Strings.PlanReading),
        new(SensoryComfortPlans.ColourCritical, Strings.PlanColourCritical),
        new(SensoryComfortPlans.EarlySensitivity, Strings.PlanEarlySensitivity),
        new(SensoryComfortPlans.Recovery, Strings.PlanRecovery),
    ];

    public string VersionText { get; } =
        Strings.RunningVersion(typeof(GeneralViewModel).Assembly.GetName().Version?.ToString(3) ?? "");

    public string? SelectedProfile
    {
        get => _selectedProfile;
        set => SetProperty(ref _selectedProfile, value);
    }

    public string DefaultComfortPlan
    {
        get => _session.Draft.DefaultComfortPlan ?? "";
        set => Edit(() => _session.Draft.DefaultComfortPlan = value ?? "");
    }

    public bool CheckForUpdates
    {
        get => _session.Draft.CheckForUpdatesEnabled;
        set => Edit(() => _session.Draft.CheckForUpdatesEnabled = value);
    }

    public bool IncludePreReleases
    {
        get => _session.Draft.UpdateNotifyPreReleases;
        set => Edit(() => _session.Draft.UpdateNotifyPreReleases = value);
    }

    /// <summary>Takes effect at once, as it does from the tray; it is not part of the draft.</summary>
    public bool StartWithWindows
    {
        get => _startWithWindows;
        set
        {
            StartupChangeResult result = _sources.SetStartup(value);
            _startWithWindows = result.EnabledNow;
            StartupMessage = result.Warning ?? result.Note ?? "";
            OnPropertyChanged();
        }
    }

    public string StartupMessage
    {
        get => _startupMessage;
        private set => SetProperty(ref _startupMessage, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public string Error
    {
        get => _error;
        private set => SetProperty(ref _error, value);
    }

    public void Refresh()
    {
        _startWithWindows = _sources.StartupEnabled();
        RefreshProfiles();
        OnPropertyChanged(string.Empty);
    }

    public void Reload()
    {
        Status = "";
        Error = "";
        OnPropertyChanged(string.Empty);
    }

    private void Edit(Action change, [System.Runtime.CompilerServices.CallerMemberName] string property = "")
    {
        change();
        DebugLog.Write($"General setting changed: {property}");
        Edited?.Invoke();
    }

    private void RefreshProfiles()
    {
        string? selected = SelectedProfile;
        Profiles.Clear();
        foreach (string name in ProfileStore.ListNames())
            Profiles.Add(name);
        SelectedProfile = selected is not null && Profiles.Contains(selected) ? selected : Profiles.FirstOrDefault();
    }

    private void Report(string status, string error = "")
    {
        Status = status;
        Error = error;
    }

    private void LoadProfile()
    {
        if (SelectedProfile is not string name)
            return;
        if (ProfileStore.Load(name) is not AppSettings profile)
        {
            Report("", Strings.ProfileLoadFailed(name));
            return;
        }
        _session.LoadPreferences(profile);
        Report(Strings.ProfileLoaded);
        Loaded?.Invoke();
    }

    private void SaveProfile()
    {
        if (_sources.AskProfileName(SelectedProfile ?? "") is not string name)
            return;
        try
        {
            ProfileStore.Save(name, _session.Draft.Clone());
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Report("", Strings.ProfileSaveFailed(ex.Message));
            return;
        }
        SelectedProfile = null;
        RefreshProfiles();
        SelectedProfile = Profiles.FirstOrDefault(p => string.Equals(p, name.Trim(), StringComparison.OrdinalIgnoreCase));
        Report("");
    }

    private void DeleteProfile()
    {
        if (SelectedProfile is not string name || !_sources.Confirm(Strings.ProfileDeleteConfirm(name)))
            return;
        bool deleted = ProfileStore.Delete(name);
        RefreshProfiles();
        Report("", deleted ? "" : Strings.ProfileDeleteFailed(name));
    }

    private void Import()
    {
        if (_sources.PickImportPath() is not string path)
            return;
        if (!SettingsStore.TryImportFrom(path, out AppSettings? imported, out string error))
        {
            Report("", error);
            return;
        }
        _session.LoadImported(imported!);
        Report(Strings.SettingsImported);
        Loaded?.Invoke();
    }

    private void Export()
    {
        if (_sources.PickExportPath() is not string path)
            return;
        try
        {
            SettingsStore.ExportTo(_session.Saved, path);
            Report(Strings.SettingsExported(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Report("", Strings.SettingsExportFailed(ex.Message));
        }
    }
}
