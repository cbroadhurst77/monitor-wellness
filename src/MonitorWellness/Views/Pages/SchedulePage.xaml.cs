using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using MonitorWellness.Core;
using MonitorWellness.Services;
using MonitorWellness.ViewModels;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using UserControl = System.Windows.Controls.UserControl;

namespace MonitorWellness.Views.Pages;

public partial class SchedulePage : UserControl
{
    public SchedulePage()
    {
        InitializeComponent();
        AmbientText.Text = AmbientLightSensor.IsAvailable
            ? "An ambient light sensor was found on this device."
            : "No ambient light sensor was found on this device — most desktops don't have one (it's mostly a laptop/tablet feature), so this option will have no effect here even if turned on.";

        Strip.HandleMoved += (setting, time) => Model?.SetHandle(setting, time);
    }

    private ScheduleViewModel? Model => DataContext as ScheduleViewModel;
}

/// <summary>Shows a 0–1 brightness as a whole percentage, and reads one back.</summary>
internal sealed class PercentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => Math.Round((double)value * 100).ToString(culture);

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => double.TryParse((string)value, NumberStyles.Float, culture, out double percent)
            ? percent / 100
            : System.Windows.Data.Binding.DoNothing;
}
