using System.IO;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

/// <summary>One snooze choice, the same ones the tray menu offers.</summary>
internal sealed record SnoozeItem(string Label, RelayCommand Command);

/// <summary>The Breaks page: reminders, break history and the break actions.</summary>
internal sealed class BreaksViewModel : ObservableObject, IDisposable
{
    private readonly SettingsSession _session;
    private readonly IAppControl _control;
    private readonly Func<string?> _pickExportPath;
    private string _breakStatus;
    private string _historySummary = "";
    private string _exportStatus = "";

    public BreaksViewModel(SettingsSession session, IAppControl control, Func<string?> pickExportPath)
    {
        _session = session;
        _control = control;
        _pickExportPath = pickExportPath;
        _breakStatus = control.Snapshot().BreakStatus;
        Snoozes = control.SnoozeOptions
            .Select(option => new SnoozeItem(option.Label, new RelayCommand(() => control.Snooze(option.Duration()))))
            .ToList();
        ResumeCommand = new RelayCommand(control.ResumeBreakReminders);
        StartFocusBreakCommand = new RelayCommand(control.StartFocusBreak);
        TestReminderCommand = new RelayCommand(control.TestBreakReminder);
        ExportCommand = new RelayCommand(Export);
        _control.Changed += OnControlChanged;
        LoadHistorySummary();
    }

    private AppSettings Draft => _session.Draft;

    /// <summary>Raised after the draft was edited here.</summary>
    public event Action? Edited;

    public IReadOnlyList<SnoozeItem> Snoozes { get; }
    public RelayCommand StartFocusBreakCommand { get; }
    public RelayCommand TestReminderCommand { get; }
    public RelayCommand ExportCommand { get; }

    public string BreakStatus => _breakStatus;
    public bool IsSnoozed => _control.Snapshot().BreakSnoozed;
    public RelayCommand ResumeCommand { get; }

    public bool RemindersOn
    {
        get => Draft.BreakReminderEnabled;
        set => Edit(() => Draft.BreakReminderEnabled = value);
    }

    public bool CanEditDetails => Draft.BreakReminderEnabled;
    public bool CanEditHours => CanEditDetails && Draft.BreakReminderLimitToHours;
    public bool CanEditStandUpInterval => CanEditDetails && Draft.StandUpReminderEnabled;

    public int IntervalMinutes
    {
        get => Draft.BreakReminderIntervalMinutes;
        set => Edit(() => Draft.BreakReminderIntervalMinutes = Math.Clamp(value, 5, 60));
    }

    public string IntervalLabel => Strings.Minutes(Draft.BreakReminderIntervalMinutes);

    public bool HoldDuringCalls
    {
        get => Draft.BreakReminderHoldDuringCalls;
        set => Edit(() => Draft.BreakReminderHoldDuringCalls = value);
    }

    public bool LimitToHours
    {
        get => Draft.BreakReminderLimitToHours;
        set => Edit(() => Draft.BreakReminderLimitToHours = value);
    }

    public string From
    {
        get => Draft.BreakReminderFromLocal;
        set => Edit(() => Draft.BreakReminderFromLocal = value.Trim());
    }

    public string To
    {
        get => Draft.BreakReminderToLocal;
        set => Edit(() => Draft.BreakReminderToLocal = value.Trim());
    }

    public string Style
    {
        get => Draft.BreakReminderStyle;
        set => Edit(() => Draft.BreakReminderStyle = value);
    }

    public bool Sound
    {
        get => Draft.BreakReminderSound;
        set => Edit(() => Draft.BreakReminderSound = value);
    }

    public int FocusSeconds
    {
        get => Draft.BreakFocusSeconds;
        set => Edit(() => Draft.BreakFocusSeconds = Math.Clamp(value, 10, 120));
    }

    public string FocusLabel => Strings.Seconds(Draft.BreakFocusSeconds);

    public bool StandUpEnabled
    {
        get => Draft.StandUpReminderEnabled;
        set => Edit(() => Draft.StandUpReminderEnabled = value);
    }

    public int StandUpMinutes
    {
        get => Draft.StandUpIntervalMinutes;
        set => Edit(() => Draft.StandUpIntervalMinutes = Math.Clamp(value, 30, 180));
    }

    public string StandUpLabel
        => Draft.StandUpIntervalMinutes % 60 == 0
            ? Strings.Hours(Draft.StandUpIntervalMinutes / 60)
            : Strings.Minutes(Draft.StandUpIntervalMinutes);

    public bool HistoryEnabled
    {
        get => Draft.BreakHistoryEnabled;
        set
        {
            Edit(() => Draft.BreakHistoryEnabled = value);
            LoadHistorySummary();
        }
    }

    public string HistorySummary
    {
        get => _historySummary;
        private set => SetProperty(ref _historySummary, value);
    }

    public string ExportStatus
    {
        get => _exportStatus;
        private set => SetProperty(ref _exportStatus, value);
    }

    public void Refresh()
    {
        LoadHistorySummary();
        OnPropertyChanged(string.Empty);
    }

    /// <summary>The draft was replaced, so what was said here no longer applies.</summary>
    public void Reload()
    {
        _exportStatus = "";
        Refresh();
    }

    public void Dispose() => _control.Changed -= OnControlChanged;

    private void OnControlChanged()
    {
        _breakStatus = _control.Snapshot().BreakStatus;
        OnPropertyChanged(nameof(BreakStatus));
        OnPropertyChanged(nameof(IsSnoozed));
    }

    private void LoadHistorySummary()
        => HistorySummary = Draft.BreakHistoryEnabled
            ? BreakHistory.Describe(HistoryStore.Load(), DateTime.UtcNow, TimeZoneInfo.Local)
            : Strings.BreakHistoryOff;

    private void Export()
    {
        var events = HistoryStore.Load();
        if (BreakHistory.Range(events, DateTime.UtcNow, TimeZoneInfo.Local) is not (DateOnly from, DateOnly to))
        {
            ExportStatus = Strings.NoHistoryToExport;
            return;
        }
        if (_pickExportPath() is not string path)
            return;

        try
        {
            File.WriteAllText(path, BreakHistory.ToCsv(BreakHistory.BuildDaily(events, from, to, TimeZoneInfo.Local)));
            ExportStatus = Strings.SummaryExported(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ExportStatus = Strings.SummaryExportFailed(ex.Message);
        }
    }

    private void Edit(Action change, [CallerMemberName] string property = "")
    {
        change();
        DebugLog.Write($"Breaks draft changed: {property}");
        OnPropertyChanged(string.Empty);
        Edited?.Invoke();
    }
}
