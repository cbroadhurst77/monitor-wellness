using MonitorWellness.ViewModels;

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
    void SetEditingEnabled(bool enabled);
    void ReloadSettings();
}

/// <summary>The old settings window, which holds the pages that have not been rebuilt yet.</summary>
internal interface ISettingsEditor
{
    event EventHandler? Closed;
    void Show();
    void Activate();
    void SelectPage(AppPage page);
    void AddRule(string processName);
}

/// <summary>
/// Opens and reuses the app's two windows. Only one of them edits settings at a time, so one
/// cannot save over what the other changed.
/// </summary>
internal sealed class WindowCoordinator(
    Func<IMainWindow> createMain,
    Func<ISettingsEditor> createSettings,
    Action<bool> setPreviewActive,
    Action runTick)
{
    private IMainWindow? _main;
    private ISettingsEditor? _settings;

    public bool AnyOpen => _main is not null || _settings is not null;

    public void OpenMain(AppPage page = AppPage.Today)
    {
        if (_settings is not null)
        {
            _settings.Activate();
            return;
        }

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

        if (MainViewModel.IsMoved(page))
            _main.ShowPage(page);
        else if (!_main.HasUnsavedChanges)
            OpenSettings(page);
    }

    /// <summary>Adds an app rule in whichever window is editing, opening the Apps page if neither is.</summary>
    public void AddRule(string processName)
    {
        if (_settings is not null)
        {
            OpenSettings(ruleProcessName: processName);
            return;
        }

        OpenMain(AppPage.Apps);
        _main!.AddRule(processName);
    }

    /// <summary>False when the main window holds unsaved changes, which are brought forward instead.</summary>
    public bool OpenSettings(AppPage? page = null, string? ruleProcessName = null)
    {
        if (_main is { HasUnsavedChanges: true })
        {
            _main.Activate();
            return false;
        }

        if (_settings is null)
        {
            // Suspends the schedule so it does not overwrite a preview; never left set if this fails.
            setPreviewActive(true);
            try
            {
                ISettingsEditor window = createSettings();
                window.Closed += (_, _) =>
                {
                    _settings = null;
                    setPreviewActive(false);
                    _main?.ReloadSettings();
                    _main?.SetEditingEnabled(true);
                    runTick();
                };
                Prepare(window, page, ruleProcessName);
                window.Show();
                _settings = window;
                _main?.SetEditingEnabled(false);
            }
            catch
            {
                setPreviewActive(false);
                throw;
            }
        }
        else
        {
            Prepare(_settings, page, ruleProcessName);
        }

        _settings.Activate();
        return true;
    }

    private static void Prepare(ISettingsEditor window, AppPage? page, string? ruleProcessName)
    {
        if (page is { } selected)
            window.SelectPage(selected);
        if (!string.IsNullOrWhiteSpace(ruleProcessName))
            window.AddRule(ruleProcessName);
    }
}
