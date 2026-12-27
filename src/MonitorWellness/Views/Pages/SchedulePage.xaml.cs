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
        LocationBanner.Text = LocationStatus.BannerText;
        AmbientText.Text = AmbientLightSensor.IsAvailable
            ? "An ambient light sensor was found on this device."
            : "No ambient light sensor was found on this device — most desktops don't have one (it's mostly a laptop/tablet feature), so this option will have no effect here even if turned on.";
        MapImage.Source = LoadMap();

        Strip.HandleMoved += (setting, time) => Model?.SetHandle(setting, time);
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is INotifyPropertyChanged old)
                old.PropertyChanged -= OnModelChanged;
            if (e.NewValue is INotifyPropertyChanged model)
                model.PropertyChanged += OnModelChanged;
            PlaceMarker();
        };
    }

    private ScheduleViewModel? Model => DataContext as ScheduleViewModel;

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e) => PlaceMarker();

    private void PlaceMarker()
    {
        if (Model is null
            || !double.TryParse(Model.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out double latitude)
            || !double.TryParse(Model.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out double longitude))
            return;

        Canvas.SetLeft(MapMarker, (longitude + 180) / 360 * Map.Width - MapMarker.Width / 2);
        Canvas.SetTop(MapMarker, (90 - latitude) / 180 * Map.Height - MapMarker.Height / 2);
    }

    private void Map_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var point = e.GetPosition(Map);
        Map.Focus();
        Model?.SetLocation(90 - point.Y / Map.Height * 180, point.X / Map.Width * 360 - 180);
    }

    private void Map_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        double step = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 10 : 1;
        (double north, double east) = e.Key switch
        {
            Key.Up => (step, 0.0),
            Key.Down => (-step, 0.0),
            Key.Left => (0.0, -step),
            Key.Right => (0.0, step),
            _ => (0.0, 0.0),
        };
        if ((north == 0 && east == 0) || Model is null
            || !double.TryParse(Model.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out double latitude)
            || !double.TryParse(Model.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out double longitude))
            return;

        Model.SetLocation(latitude + north, longitude + east);
        e.Handled = true;
    }

    private static BitmapImage LoadMap()
    {
        using var stream = typeof(SchedulePage).Assembly.GetManifestResourceStream("MonitorWellness.Assets.worldmap.jpg")!;
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }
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
