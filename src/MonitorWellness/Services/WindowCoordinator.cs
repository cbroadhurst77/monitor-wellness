namespace MonitorWellness.Services;

/// <summary>The pages of the rebuilt UI, in the order the navigation rail lists them.</summary>
internal enum AppPage { Today, Schedule, Migraine, Breaks, Screens, Apps, History, General }

internal interface IMainWindow
{
    bool HasUnsavedChanges { get; }

    /// <summary>False when the person wants to keep the window, and its edits, open.</summary>
    bool ConfirmClose();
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
            try
            {
                window.Show();
            }
            catch
            {
                _main = null; // or every later open would activate a window that never appeared
                throw;
            }
        }

        _main.Activate();
        _main.ShowPage(page);
    }

    /// <summary>Whether the app may close: unsaved settings have been dealt with.</summary>
    public bool ConfirmExit() => _main?.ConfirmClose() ?? true;

    /// <summary>Adds an app rule, opening the window on the Apps page.</summary>
    public void AddRule(string processName)
    {
        OpenMain(AppPage.Apps);
        _main!.AddRule(processName);
    }
}
