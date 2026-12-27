using System.Windows;
using MonitorWellness.Core;
using MonitorWellness.Resources;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using MessageBox = System.Windows.MessageBox;
using UserControl = System.Windows.Controls.UserControl;

namespace MonitorWellness.Views.Pages;

public partial class ScreensPage : UserControl
{
    private bool _testing;

    public ScreensPage() => InitializeComponent();

    private async void Test_Click(object sender, RoutedEventArgs e)
    {
        if (_testing || sender is not FrameworkElement { DataContext: ScreenRow row })
            return;

        _testing = true;
        try
        {
            await TestAsync(row);
        }
        catch (Exception ex)
        {
            DebugLog.Write($"Hardware brightness test failed: {ex.Message}");
        }
        finally
        {
            _testing = false;
        }
    }

    /// <summary>Dims one monitor's backlight briefly; it is trusted only if the user confirms seeing it.</summary>
    private async Task TestAsync(ScreenRow row)
    {
        Window? owner = Window.GetWindow(this);
        if (owner is null || DataContext is not ScreensViewModel screens)
            return;

        if (MessageBox.Show(owner, Strings.HardwareTestConfirm(row.ShortName), Strings.HardwareTestTitle,
                MessageBoxButton.YesNo, MessageBoxImage.Information, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        // The schedule may write to the same monitor, so it waits until the test is over.
        using IDisposable hold = screens.HoldSchedule();
        DdcCiBrightnessTestSession? session = null;
        string error = "";
        try
        {
            bool opened = await Task.Run(() => DdcCiBrightnessProbe.TryOpenTestSession(row.DeviceName, out session, out error));
            if (!opened || session is null)
            {
                Tell(owner, Strings.HardwareTestUnavailable(error));
                return;
            }

            DdcCiBrightnessTestSession test = session;
            if (!await Task.Run(() => test.TryDimForTest(out error)))
            {
                Tell(owner, Strings.HardwareTestNotStarted(error));
                return;
            }

            var dialog = new HardwareBrightnessTestDialog { Owner = owner };
            dialog.ShowDialog();

            // Put the backlight back before reporting the result.
            await Task.Run(test.Dispose);
            session = null;
            if (dialog.Confirmed)
                Tell(owner, row.RecordVerified() ? Strings.HardwarePassed : Strings.HardwareNoIdentity);
        }
        finally
        {
            if (session is not null)
                await Task.Run(session.Dispose);
        }
    }

    private static void Tell(Window owner, string message)
        => MessageBox.Show(owner, message, Strings.HardwareTestTitle, MessageBoxButton.OK, MessageBoxImage.Information);
}
