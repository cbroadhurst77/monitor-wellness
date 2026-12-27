using System.Windows;
using MonitorWellness.Resources;
using MonitorWellness.ViewModels;
using MessageBox = System.Windows.MessageBox;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace MonitorWellness;

/// <summary>The dialogs and app actions the General and History pages ask for.</summary>
public partial class App
{
    private const string SettingsFileFilter = "Monitor Wellness settings (*.json)|*.json|All files (*.*)|*.*";
    private const string HistoryFileFilter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";

    private GeneralSources CreateGeneralSources(Func<Window?> owner) => new(
        Confirm: message => Confirm(owner(), message),
        PickImportPath: () =>
        {
            var dialog = new OpenFileDialog { Filter = SettingsFileFilter, Title = Strings.ImportSettings };
            return dialog.ShowDialog(owner()) == true ? dialog.FileName : null;
        },
        PickExportPath: () => PickSavePath(owner(), "MonitorWellness-settings.json", SettingsFileFilter, Strings.ExportSettings),
        AskProfileName: current =>
        {
            var dialog = new ProfileNameDialog(current) { Owner = owner() };
            return dialog.ShowDialog() == true ? dialog.ProfileName : null;
        },
        // The tray item holds what Windows actually has registered, once that has been checked.
        StartupEnabled: () => _autoStartItem?.Checked ?? _settings.AutoStartEnabled,
        SetStartup: enabled =>
        {
            var result = CreateStartupService().SetEnabled(enabled);
            if (_autoStartItem is not null)
                _autoStartItem.Checked = result.EnabledNow;
            return result;
        },
        ShowAbout: () => ShowWindowSafely(ShowAboutWindow),
        ShowTroubleshooting: () => ShowWindowSafely(ShowTroubleshootingWindow),
        ShowStartupDiagnostics: ShowAutoStartDiagnostics,
        ExportDiagnosticBundle: () => _ = ExportDiagnosticBundleAsync(),
        OpenLogs: OpenLogsFolder,
        Restart: RestartApplication);

    private static HistorySources CreateHistorySources(Func<Window?> owner) => new(
        Confirm: message => Confirm(owner(), message),
        PickExportPath: () => PickSavePath(owner(), "MonitorWellness-history.csv", HistoryFileFilter, Strings.ExportHistory));

    private static bool Confirm(Window? owner, string message)
    {
        MessageBoxResult answer = owner is null
            ? MessageBox.Show(message, Strings.AppName, MessageBoxButton.YesNo, MessageBoxImage.Question)
            : MessageBox.Show(owner, message, Strings.AppName, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return answer == MessageBoxResult.Yes;
    }

    private static string? PickSavePath(Window? owner, string fileName, string filter, string title)
    {
        var dialog = new SaveFileDialog { FileName = fileName, Filter = filter, Title = title };
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
}
