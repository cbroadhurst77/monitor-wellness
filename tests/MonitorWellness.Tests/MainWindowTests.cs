using System.Windows.Controls;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using MonitorWellness.Views;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

[Collection("AppDataStores")] // saves write the (redirected) settings file
public class MainWindowTests
{
    private sealed class Gamma : IGammaSource
    {
        public IReadOnlyCollection<IGammaController> Controllers { get; } = [];
        public void RestoreAllToBaseline() { }
    }

    private sealed class Overlay : IPreviewOverlay
    {
        public IReadOnlyCollection<string> DeviceNames { get; } = [];
        public void Apply(IReadOnlyDictionary<string, (Color, double)> opacityByDevice) { }
        public void ApplyDim(IReadOnlyDictionary<string, double> brightnessByDevice, Color dimColor) { }
        public void Clear() { }
        public void IdentifyMonitors(TimeSpan duration) { }
    }

    private sealed class MainFake : IMainWindow
    {
        public bool AllowClose = true;
        public bool ConfirmClose() => AllowClose;
        public bool HasUnsavedChanges { get; set; }
        public int Activations, Shows;
        public List<AppPage> Pages = new();
        public event EventHandler? Closed;
        public void Show() => Shows++;
        public void Activate() => Activations++;
        public void ShowPage(AppPage page) => Pages.Add(page);
        public List<string> Rules = new();
        public void AddRule(string processName) => Rules.Add(processName);
        public void Close() => Closed?.Invoke(this, EventArgs.Empty);
    }

    private readonly List<MainFake> _mains = new();
    private int _ticks;

    private WindowCoordinator Coordinator() => new(
        () => { var w = new MainFake(); _mains.Add(w); return w; },
        () => _ticks++);

    [Fact]
    public void OpeningMainWindowTwiceReusesIt()
    {
        var windows = Coordinator();

        windows.OpenMain();
        windows.OpenMain();

        Assert.Single(_mains);
        Assert.Equal(2, _mains[0].Activations);
        Assert.True(windows.AnyOpen);

        _mains[0].Close();
        Assert.False(windows.AnyOpen);
        Assert.Equal(1, _ticks);
    }

    [Fact]
    public void EveryPageOpensInTheOneMainWindow()
    {
        var windows = Coordinator();

        foreach (AppPage page in Enum.GetValues<AppPage>())
        {
            windows.OpenMain(page);
        }

        Assert.Equal(Enum.GetValues<AppPage>(), Assert.Single(_mains).Pages);
    }

    [Fact]
    public void AddingARuleOpensTheAppsPage()
    {
        var windows = Coordinator();

        windows.AddRule("notepad");

        Assert.Equal([AppPage.Apps], Assert.Single(_mains).Pages);
        Assert.Equal(["notepad"], _mains[0].Rules);
    }

    [Fact]
    public void AnUntouchedDraftFollowsSettingsChangedElsewhere()
    {
        var live = new AppSettings();
        using var model = Model(live, out var session);

        live.AutoStartEnabled = !live.AutoStartEnabled;
        model.Refresh();

        Assert.False(model.IsDirty);
        Assert.Equal(live.AutoStartEnabled, session.Draft.AutoStartEnabled);
    }

    [Fact]
    public void AnEditedDraftSurvivesRefreshAndCanBeSavedOrReverted()
    {
        var live = new AppSettings();
        using var model = Model(live, out var session);

        session.Draft.DayKelvin = 5000;
        model.Refresh();
        Assert.True(model.IsDirty);
        Assert.Equal(5000, session.Draft.DayKelvin);

        model.RevertCommand.Execute(null);
        Assert.False(model.IsDirty);

        session.Draft.DayKelvin = 5000;
        model.SaveCommand.Execute(null);
        Assert.Equal(5000, live.DayKelvin);
        Assert.False(model.IsDirty);
    }

    [Fact]
    public void ARejectedSaveShowsTheReasonInPlace()
    {
        using var model = Model(new AppSettings(), out var session);
        session.Draft.NightKelvin = 1900;

        model.SaveCommand.Execute(null);

        Assert.Contains("1900K", model.Error);
        Assert.True(model.IsDirty);
    }

    [Fact]
    public void TheWindowHasEightPagesAndShowsTodaysStatus()
    {
        OnStaThread(() =>
        {
            using var model = Model(new AppSettings(), out _);
            var window = new MainWindow(model);

            var rail = (System.Windows.Controls.Panel)window.FindName("Rail");
            Assert.Equal(
                [Strings.PageToday, Strings.PageSchedule, Strings.PageMigraine, Strings.PageBreaks,
                    Strings.PageScreens, Strings.PageApps, Strings.PageHistory, Strings.PageGeneral],
                rail.Children.OfType<Wpf.Ui.Controls.Button>().Select(b => (string)b.Content));
            var today = (Wpf.Ui.Controls.Button)rail.Children[0];
            Assert.Equal(Wpf.Ui.Controls.ControlAppearance.Secondary, today.Appearance); // the page being shown is marked
            var page = Assert.IsType<MonitorWellness.Views.Pages.TodayPage>(((ContentControl)window.FindName("PageHost")).Content);
            Assert.Same(model.Today, page.DataContext);
            window.Close();
        });
    }

    private static MainViewModel Model(AppSettings live, out SettingsSession session)
    {
        session = new SettingsSession(live, new Gamma(), new Overlay(), () => { });
        return new MainViewModel(session, new TodayViewModel(new FakeAppControl()));
    }

    private static void OnStaThread(Action body)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { body(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
            throw new InvalidOperationException("The window test failed on its UI thread.", failure);
    }
}
