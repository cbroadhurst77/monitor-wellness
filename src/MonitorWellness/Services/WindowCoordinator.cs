namespace MonitorWellness.Services;

/// <summary>The pages of the rebuilt UI, in the order the navigation rail lists them.</summary>
internal enum AppPage { Today, Schedule, Migraine, Breaks, Screens, Apps, History, General }

internal interface IMainWindow
{
    bool HasUnsavedChanges { get; }
    event EventHandler? Closed;
    void Show();
    void Activate();
    void ShowPage(AppPage page);
    void AddRule(string processName);
}

/// <summary>
/// Opens and reuses the main window, the one place settings are edited, so nothing can save over
/// what another editor changed.
/// </summary>
internal sealed class WindowCoordinator(Func<IMainWindow> createMain, Action runTick)
{
    private IMainWindow? _main;

    public bool AnyOpen => _main is not null;

    public void OpenMain(AppPage page = AppPage.Today)
    {
        if (_main is null)
        {
            IMainWindow window = createMain();
            window.Closed += (_, _) =>
            {
                _main = null;
                runTick(); // clears any preview left on screen
            };
            _main = window;
            window.Show();
        }

        _main.Activate();
        _main.ShowPage(page);
    }

    /// <summary>Adds an app rule, opening the window on the Apps page.</summary>
    public void AddRule(string processName)
    {
        OpenMain(AppPage.Apps);
        _main!.AddRule(processName);
    }
}
