using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;

namespace MonitorWellness.ViewModels;

internal sealed record HistorySources(Func<string, bool> Confirm, Func<string?> PickExportPath)
{
    public static HistorySources None { get; } = new(_ => false, () => null);
}

/// <summary>The History page: the optional, local record of Migraine Mode use.</summary>
internal sealed class HistoryViewModel : ObservableObject
{
    private readonly SettingsSession _session;
    private readonly HistorySources _sources;
    private string _summary = "";
    private string _trend = "";
    private string _status = "";

    public HistoryViewModel(SettingsSession session, HistorySources sources)
    {
        _session = session;
        _sources = sources;
        ClearCommand = new RelayCommand(Clear);
        ExportCommand = new RelayCommand(Export);
        Summarize();
    }

    public event Action? Edited;

    public RelayCommand ClearCommand { get; }
    public RelayCommand ExportCommand { get; }

    public bool HistoryEnabled
    {
        get => _session.Draft.HistoryTrackingEnabled;
        set
        {
            _session.Draft.HistoryTrackingEnabled = value;
            // Ratings are stored in the history, so there is nothing to ask for without it.
            if (!value)
                _session.Draft.PromptForMigraineRating = false;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PromptForRating));
            Summarize();
            Edited?.Invoke();
        }
    }

    public bool PromptForRating
    {
        get => _session.Draft.PromptForMigraineRating;
        set
        {
            _session.Draft.PromptForMigraineRating = value && HistoryEnabled;
            OnPropertyChanged();
            Edited?.Invoke();
        }
    }

    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public string Trend
    {
        get => _trend;
        private set => SetProperty(ref _trend, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public void Refresh()
    {
        Summarize();
        OnPropertyChanged(string.Empty);
    }

    public void Reload()
    {
        Status = "";
        Refresh();
    }

    private void Summarize()
    {
        if (!HistoryEnabled)
        {
            Trend = "";
            Summary = Strings.HistoryOff;
            return;
        }

        var events = HistoryStore.Load();
        Trend = HistoryTrend.Describe(events, DateTime.UtcNow);
        HistorySummary summary = HistorySummarizer.Summarize(events, DateTime.UtcNow);
        CultureInfo culture = CultureInfo.CurrentCulture;
        Summary = summary.TotalActivations == 0
            ? "No Migraine Mode activations recorded yet."
            : string.Create(culture, $"{summary.TotalActivations} total activation(s) ({summary.FullCount} strong, {summary.MildCount} gentle) — ") +
              string.Create(culture, $"recent activity: {summary.ActivationsLast7Days} in the last 7 days and {summary.ActivationsPrevious7Days} in the 7 days before that; {summary.ActivationsLast30Days} in the last 30.") +
              (summary.AverageDurationMinutes is double avg ? string.Create(culture, $" Average duration: {avg:F0} min.") : "") +
              (summary.PauseCount > 0 ? string.Create(culture, $" Schedule paused {summary.PauseCount} time(s).") : "") +
              (summary.AverageRating is double rating ? string.Create(culture, $" Average helpfulness: {rating:F1}/5 ({summary.RatingCount} rating(s)).") : "") +
              " Activity counts are personal records, not medical insight.";
    }

    private void Clear()
    {
        if (!_sources.Confirm(Strings.HistoryClearConfirm))
            return;
        HistoryStore.Clear();
        Status = "";
        Summarize();
    }

    private void Export()
    {
        if (_sources.PickExportPath() is not string path)
            return;
        try
        {
            var lines = new List<string> { "TimestampUtc,EventType,GentleResponse,DurationSeconds,Rating" };
            lines.AddRange(HistoryStore.Load().Select(evt => string.Join(",",
                evt.TimestampUtc.ToString("O", CultureInfo.InvariantCulture),
                evt.EventType,
                evt.Mild?.ToString() ?? "",
                evt.DurationSeconds?.ToString(CultureInfo.InvariantCulture) ?? "",
                evt.Rating?.ToString(CultureInfo.InvariantCulture) ?? "")));
            File.WriteAllLines(path, lines);
            Status = Strings.HistoryExported(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Status = Strings.HistoryExportFailed(ex.Message);
        }
    }
}
