using System.Windows;
using MonitorWellness.Core;
using MonitorWellness.ViewModels;

namespace MonitorWellness;

/// <summary>
/// Shown once, on the very first launch (AppSettings.HasCompletedOnboarding starts false).
/// Leaving it by any route keeps what was chosen and takes any preview off the screen; App
/// marks onboarding complete on Closed, so it can't get stuck re-showing.
/// </summary>
public partial class OnboardingWindow : Window
{
    private readonly OnboardingViewModel _model;

    internal OnboardingWindow(OnboardingViewModel model)
    {
        InitializeComponent();
        ThemeDetector.ApplyDarkThemeIfNeeded(this);
        ThemeDetector.EnableLiveThemeUpdates(this);
        Icon = AppIconSource.Default;
        MaxHeight = SystemParameters.WorkArea.Height; // the middle scrolls on a small or 200% screen
        DataContext = _model = model;
        Closing += (_, e) => e.Cancel = !_model.CanClose();
        Closed += (_, _) => _model.Dispose();
    }

    private void Finish_Click(object sender, RoutedEventArgs e)
    {
        if (_model.Finish())
            Close();
    }
}
