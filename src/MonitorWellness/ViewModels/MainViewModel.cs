using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

/// <summary>The main window: which page is showing, and the one settings draft the pages share.</summary>
internal sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly SettingsSession _session;
    private readonly Action<AppPage> _openElsewhere;
    private AppPage _currentPage = AppPage.Today;
    private bool _isDirty;
    private bool _isEditingEnabled = true;
    private string _error = "";

    public MainViewModel(SettingsSession session, TodayViewModel today, Action<AppPage> openElsewhere,
        ScreenSources? screens = null, Func<string?>? lastOtherApp = null)
    {
        _session = session;
        Today = today;
        _openElsewhere = openElsewhere;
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
        SaveCommand = new RelayCommand(Save);
        RevertCommand = new RelayCommand(Revert);
        ResetCommand = new RelayCommand(Reset);
    }

    /// <summary>Pages built in this window so far; the rest still open in the old settings window.</summary>
    public static bool IsMoved(AppPage page) => page is AppPage.Today or AppPage.Schedule
        or AppPage.Migraine or AppPage.Breaks or AppPage.Screens or AppPage.Apps;

    public TodayViewModel Today { get; }
    public ScheduleViewModel Schedule { get; }
    public MigraineViewModel Migraine { get; }
    public BreaksViewModel Breaks { get; }
    public ScreensViewModel Screens { get; }
    public AppsViewModel Apps { get; }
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

    public bool IsEditingEnabled
    {
        get => _isEditingEnabled;
        set => SetProperty(ref _isEditingEnabled, value);
    }

    public string Error
    {
        get => _error;
        private set => SetProperty(ref _error, value);
    }

    public void Navigate(AppPage page)
    {
        if (IsMoved(page))
        {
            _session.EndPreview();
            CurrentPage = page;
        }
        else if (_session.IsDirty)
        {
            Error = Strings.SaveOrRevertFirst;
        }
        else
        {
            _openElsewhere(page);
        }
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
    }

    /// <summary>Drops the draft, after the other editor saved.</summary>
    public void Reload()
    {
        Revert();
        Today.Refresh();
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
        _session.EndPreview();
        _session.ResetToDefaults();
        Error = "";
        IsDirty = _session.IsDirty;
        ReloadPages();
    }

    private void ReloadPages()
    {
        Schedule.Reload();
        Migraine.Reload();
        Breaks.Reload();
        Screens.Reload();
        Apps.Reload();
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
