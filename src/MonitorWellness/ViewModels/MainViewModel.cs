using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

internal enum UnsavedChoice { Save, Discard, Cancel }

/// <summary>The main window: which page is showing, and the one settings draft the pages share.</summary>
internal sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly SettingsSession _session;
    private readonly Func<bool> _confirmReset;
    private AppPage _currentPage = AppPage.Today;
    private bool _isDirty;
    private string _error = "";

    public MainViewModel(SettingsSession session, TodayViewModel today, ScreenSources? screens = null,
        Func<string?>? lastOtherApp = null, GeneralSources? general = null, HistorySources? history = null, Func<bool>? confirmReset = null)
    {
        _session = session;
        Today = today;
        Schedule = new ScheduleViewModel(session);
        Schedule.Edited += () => IsDirty = _session.IsDirty;
        Migraine = new MigraineViewModel(session, today.Control);
        Migraine.Edited += () => IsDirty = _session.IsDirty;
        Breaks = new BreaksViewModel(session, today.Control, PickExportPath);
        Breaks.Edited += () => IsDirty = _session.IsDirty;
        Screens = new ScreensViewModel(session, screens ?? ScreenSources.None);
        Screens.Edited += () => IsDirty = _session.IsDirty;
        Apps = new AppsViewModel(session, lastOtherApp ?? (() => null));
        Apps.Edited += () => IsDirty = _session.IsDirty;
        History = new HistoryViewModel(session, history ?? HistorySources.None);
        History.Edited += () => IsDirty = _session.IsDirty;
        General = new GeneralViewModel(session, general ?? GeneralSources.None);
        General.Edited += () => IsDirty = _session.IsDirty;
        General.Loaded += () =>
        {
            Error = "";
            IsDirty = _session.IsDirty;
            ReloadDraftPages();
        };
        SaveCommand = new RelayCommand(Save);
        RevertCommand = new RelayCommand(Revert);
        ResetCommand = new RelayCommand(Reset);
        _confirmReset = confirmReset ?? (() => true);
    }

    public TodayViewModel Today { get; }
    public ScheduleViewModel Schedule { get; }
    public MigraineViewModel Migraine { get; }
    public BreaksViewModel Breaks { get; }
    public ScreensViewModel Screens { get; }
    public AppsViewModel Apps { get; }
    public HistoryViewModel History { get; }
    public GeneralViewModel General { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand RevertCommand { get; }
    public RelayCommand ResetCommand { get; }

    public AppPage CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    public bool IsDirty
    {
        get => _isDirty;
        private set => SetProperty(ref _isDirty, value);
    }

    public string Error
    {
        get => _error;
        private set => SetProperty(ref _error, value);
    }

    public void Navigate(AppPage page)
    {
        _session.EndPreview();
        if (page == AppPage.History)
            History.Refresh();
        CurrentPage = page;
    }

    public void Refresh()
    {
        _session.SyncWithLive();
        IsDirty = _session.IsDirty;
        Today.Refresh();
        Schedule.Refresh();
        Migraine.Refresh();
        Breaks.Refresh();
        Screens.Refresh();
        Apps.Refresh();
        History.Refresh();
        General.Refresh();
    }

    public void Dispose()
    {
        Today.Dispose();
        Migraine.Dispose();
        Breaks.Dispose();
        _session.Dispose();
    }

    private void Save()
    {
        Error = _session.TrySave(out string error) ? "" : error;
        IsDirty = _session.IsDirty;
        Schedule.Refresh();
        Migraine.Refresh();
        Breaks.Refresh();
        Screens.Refresh();
        Apps.Refresh();
        History.Refresh();
        General.Refresh();
    }

    /// <summary>True when the window may close: nothing is unsaved, or the person chose what to do with it.</summary>
    public bool ConfirmClose(Func<UnsavedChoice> ask)
    {
        Refresh();
        if (!IsDirty)
            return true;

        switch (ask())
        {
            case UnsavedChoice.Save:
                Save();
                return Error.Length == 0;
            case UnsavedChoice.Discard:
                Revert();
                return true;
            default:
                return false;
        }
    }

    private void Revert()
    {
        _session.EndPreview();
        _session.Revert();
        Error = "";
        IsDirty = false;
        ReloadPages();
    }

    private void Reset()
    {
        if (!_confirmReset())
            return;
        _session.EndPreview();
        _session.ResetToDefaults();
        Error = "";
        IsDirty = _session.IsDirty;
        ReloadPages();
    }

    private void ReloadPages()
    {
        ReloadDraftPages();
        General.Reload();
    }

    private void ReloadDraftPages()
    {
        Schedule.Reload();
        Migraine.Reload();
        Breaks.Reload();
        Screens.Reload();
        Apps.Reload();
        History.Reload();
    }

    private static string? PickExportPath()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = "MonitorWellness-daily-summary.csv",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            Title = "Export Daily Summary",
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
