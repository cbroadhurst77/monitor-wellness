using System.IO;
using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")]
public sealed class GeneralAndHistoryViewModelTests : IDisposable
{
        private sealed class Gamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers => [];
        public void RestoreAllToBaseline() { }
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public IReadOnlyCollection<string> DeviceNames => [];
        public void Apply(IReadOnlyDictionary<string, (Color Color, double Opacity)> targets) { }
        public void ApplyDim(IReadOnlyDictionary<string, double> brightness, Color color) { }
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private readonly AppSettings _live = new();
    private readonly SettingsSession _session;
    private bool _confirm = true;
    private string? _path;
    private string? _profileName;
    private bool _uacAccepted = true;
    private string? _note;

    public GeneralAndHistoryViewModelTests()
    {
        _session = new SettingsSession(_live, new Gamma(), new Overlay(), () => { });
        HistoryStore.Clear();
    }

    public void Dispose()
    {
        _session.Dispose();
        HistoryStore.Clear();
        foreach (string name in ProfileStore.ListNames())
            ProfileStore.Delete(name);
    }

    private GeneralViewModel General()
    {
        var startup = new StartupService(_live, () => _uacAccepted, () => _uacAccepted, () => _note, () => { });
        return new GeneralViewModel(_session, GeneralSources.None with
        {
            Confirm = _ => _confirm,
            PickImportPath = () => _path,
            PickExportPath = () => _path,
            AskProfileName = _ => _profileName,
            StartupEnabled = () => _live.AutoStartEnabled,
            SetStartup = startup.SetEnabled,
        });
    }

    private HistoryViewModel History() => new(_session, new HistorySources(_ => _confirm, () => _path));

    private static string TempFile(string extension) =>
        Path.Combine(Path.GetTempPath(), $"mw-{Guid.NewGuid():N}.{extension}");

    [Fact]
    public void LoadProfileMarksDraftDirty()
    {
        ProfileStore.Save("Bright", new AppSettings { DayKelvin = 5100 });
        GeneralViewModel model = General();
        model.SelectedProfile = "Bright";

        model.LoadProfileCommand.Execute(null);

        Assert.Equal(5100, _session.Draft.DayKelvin);
        Assert.True(_session.IsDirty);
        Assert.NotEqual(5100, _live.DayKelvin);
    }

    [Fact]
    public void SavedProfileIsListedAndCanBeDeleted()
    {
        GeneralViewModel model = General();
        _profileName = "Evening";

        model.SaveProfileCommand.Execute(null);
        Assert.Equal("Evening", model.SelectedProfile);
        Assert.Contains("Evening", model.Profiles);

        _confirm = false;
        model.DeleteProfileCommand.Execute(null);
        Assert.Contains("Evening", model.Profiles);

        _confirm = true;
        model.DeleteProfileCommand.Execute(null);
        Assert.Empty(model.Profiles);
    }

    [Fact]
    public void ImportOfBadFileShowsErrorAndKeepsDraft()
    {
        _session.Draft.DayKelvin = 5200;
        _path = TempFile("json");
        File.WriteAllText(_path, "not json");
        GeneralViewModel model = General();

        model.ImportCommand.Execute(null);

        Assert.NotEmpty(model.Error);
        Assert.Equal(5200, _session.Draft.DayKelvin);
        File.Delete(_path);
    }

    [Fact]
    public void ImportLoadsIntoTheDraftOnly()
    {
        _path = TempFile("json");
        SettingsStore.ExportTo(new AppSettings { NightKelvin = 3500, DefaultComfortPlan = "Reading" }, _path);
        GeneralViewModel model = General();

        model.ImportCommand.Execute(null);

        Assert.Equal("", model.Error);
        Assert.Equal(3500, _session.Draft.NightKelvin);
        Assert.Equal("Reading", model.DefaultComfortPlan);
        Assert.NotEqual(3500, _live.NightKelvin);
        File.Delete(_path);
    }

    [Fact]
    public void ExportWritesTheSavedSettingsNotTheDraft()
    {
        _session.Draft.DayKelvin = 5200;
        _path = TempFile("json");

        General().ExportCommand.Execute(null);

        Assert.True(SettingsStore.TryImportFrom(_path, out AppSettings? exported, out _));
        Assert.Equal(_live.DayKelvin, exported!.DayKelvin);
        File.Delete(_path);
    }

    [Fact]
    public void StartWithWindowsShowsWarningFromResult()
    {
        _uacAccepted = false;
        GeneralViewModel model = General();

        model.StartWithWindows = true;

        Assert.Contains("administrator approval", model.StartupMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void UacDeclineLeavesToggleOff()
    {
        _uacAccepted = false;
        GeneralViewModel model = General();

        model.StartWithWindows = true;

        Assert.False(model.StartWithWindows);
        Assert.False(_live.AutoStartEnabled);
    }

    [Fact]
    public void StartWithWindowsSurvivesSavingAnOpenDraft()
    {
        _session.Draft.DayKelvin = 5200;
        GeneralViewModel model = General();
        _note = "Using the registry.";

        model.StartWithWindows = true;
        Assert.Equal("Using the registry.", model.StartupMessage);
        Assert.True(_session.TrySave(out _));

        Assert.True(_live.AutoStartEnabled);
    }

    [Fact]
    public void ClearHistoryAsksFirst()
    {
        HistoryStore.Append(new HistoryEvent(DateTime.UtcNow, "MigraineActivated", false, 60));
        HistoryViewModel model = History();

        _confirm = false;
        model.ClearCommand.Execute(null);
        Assert.Single(HistoryStore.Load());

        _confirm = true;
        model.ClearCommand.Execute(null);
        Assert.Empty(HistoryStore.Load());
    }

    [Fact]
    public void TurningHistoryOffAlsoTurnsOffTheRatingPrompt()
    {
        HistoryViewModel model = History();
        model.HistoryEnabled = true;
        model.PromptForRating = true;
        Assert.True(_session.Draft.PromptForMigraineRating);

        model.HistoryEnabled = false;

        Assert.False(model.PromptForRating);
        Assert.False(_session.Draft.PromptForMigraineRating);
        Assert.Equal("History tracking is off.", model.Summary);
    }

    [Fact]
    public void ExportWritesACsvWithOneRowPerEvent()
    {
        HistoryStore.Append(new HistoryEvent(DateTime.UtcNow, "MigraineActivated", true, 60, 4));
        _path = TempFile("csv");

        History().ExportCommand.Execute(null);

        string[] lines = File.ReadAllLines(_path);
        Assert.Equal("TimestampUtc,EventType,GentleResponse,DurationSeconds,Rating", lines[0]);
        Assert.EndsWith(",MigraineActivated,True,60,4", lines[1], StringComparison.Ordinal);
        File.Delete(_path);
    }
}
