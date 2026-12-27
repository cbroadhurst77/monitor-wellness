using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using MonitorWellness.Core;
using Brushes = System.Windows.Media.Brushes;
using Control = System.Windows.Controls.Control;
using SystemColors = System.Windows.SystemColors;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using Size = System.Windows.Size;
using Color = System.Windows.Media.Color;
using FlowDirection = System.Windows.FlowDirection;

namespace MonitorWellness.Views;

/// <summary>
/// The whole day as one band, coloured the way the screens are planned to look, with a marker for now and a
/// handle for each time that matters. Handles move by dragging or with the arrow keys.
/// </summary>
internal sealed class DayStrip : Canvas
{
    private const double BandTop = 34;
    private const double BandHeight = 40;
    private const double HandleWidth = 12;
    private const double HandleHeight = BandHeight + 8;
    private static readonly TimeSpan KeyStep = TimeSpan.FromMinutes(5);

    public static readonly DependencyProperty SamplesProperty = DependencyProperty.Register(
        nameof(Samples), typeof(IReadOnlyList<DaySample>), typeof(DayStrip),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty HandlesProperty = DependencyProperty.Register(
        nameof(Handles), typeof(IReadOnlyList<DayHandle>), typeof(DayStrip),
        new FrameworkPropertyMetadata(null, (d, _) => ((DayStrip)d).SyncThumbs()));

    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
        nameof(IsReadOnly), typeof(bool), typeof(DayStrip),
        new FrameworkPropertyMetadata(false, (d, _) => ((DayStrip)d).SyncThumbs()));

    // Kept by setting name, so a handle keeps its focus and drag while the plan is redrawn around it.
    private readonly Dictionary<string, Thumb> _thumbs = [];

    public DayStrip()
    {
        Height = BandTop + BandHeight + 24;
        Background = Brushes.Transparent;
        SizeChanged += (_, _) =>
        {
            PlaceThumbs();
            InvalidateVisual();
        };
    }

    /// <summary>A handle was moved: the setting it stands for and the time asked for.</summary>
    public event Action<string, TimeSpan>? HandleMoved;

    public IReadOnlyList<DaySample>? Samples
    {
        get => (IReadOnlyList<DaySample>?)GetValue(SamplesProperty);
        set => SetValue(SamplesProperty, value);
    }

    public IReadOnlyList<DayHandle>? Handles
    {
        get => (IReadOnlyList<DayHandle>?)GetValue(HandlesProperty);
        set => SetValue(HandlesProperty, value);
    }

    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public static string Label(DayHandle handle) => handle.Setting switch
    {
        nameof(AppSettings.BedtimeLocal) => "Bedtime",
        nameof(AppSettings.FixedSunriseLocal) => handle.Draggable ? "Day starts" : "Sunrise",
        _ => handle.Draggable ? "Evening starts" : "Sunset",
    };

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double width = ActualWidth;
        if (width <= 0)
            return;

        var text = Resource("MW.Text", SystemColors.ControlTextBrush);
        var muted = Resource("MW.Muted", SystemColors.GrayTextBrush);

        if (Samples is { Count: > 0 } samples)
        {
            double slice = width / samples.Count;
            for (int i = 0; i < samples.Count; i++)
            {
                // A little wider than the slice, so no hairline shows between neighbours.
                dc.DrawRectangle(new SolidColorBrush(Shade(samples[i])), null,
                    new Rect(i * slice, BandTop, Math.Min(slice + 0.6, width - i * slice), BandHeight));
            }
        }

        for (int hour = 0; hour <= 24; hour += 6)
            Write(dc, DayPlan.Format(TimeSpan.FromHours(hour % 24)), width * hour / 24, BandTop + BandHeight + 6, muted);

        foreach (DayHandle handle in Handles ?? [])
        {
            double row = handle.Setting == nameof(AppSettings.BedtimeLocal) ? 0 : 16;
            Write(dc, $"{Label(handle)} {DayPlan.Format(handle.Time)}", X(handle.Time), row, text);
        }

        double now = X(DateTime.Now.TimeOfDay);
        dc.DrawLine(new Pen(Brushes.Black, 4), new Point(now, BandTop - 3), new Point(now, BandTop + BandHeight + 3));
        dc.DrawLine(new Pen(Brushes.White, 1.5), new Point(now, BandTop - 3), new Point(now, BandTop + BandHeight + 3));
    }

    private void SyncThumbs()
    {
        var handles = IsReadOnly ? [] : Handles ?? [];
        foreach (string gone in _thumbs.Keys.Where(key => handles.All(h => h.Setting != key)).ToList())
        {
            Children.Remove(_thumbs[gone]);
            _thumbs.Remove(gone);
        }

        foreach (DayHandle handle in handles)
        {
            if (!_thumbs.TryGetValue(handle.Setting, out Thumb? thumb))
                Children.Add(_thumbs[handle.Setting] = thumb = CreateThumb(handle.Setting));

            thumb.Tag = handle;
            // A time the sun decides is drawn hollow: it can be read, not moved.
            if (handle.Draggable)
                thumb.SetResourceReference(Control.BackgroundProperty, "MW.Action");
            else
                thumb.Background = Brushes.Transparent;
            thumb.Cursor = handle.Draggable ? System.Windows.Input.Cursors.SizeWE : null;

            string name = $"{Label(handle)} {DayPlan.Format(handle.Time)}";
            string help = handle.Draggable ? "Drag, or use the left and right arrow keys to move." : "Set by the sun at your location.";
            AutomationProperties.SetName(thumb, name);
            AutomationProperties.SetHelpText(thumb, help);
            thumb.ToolTip = $"{name}. {help}";
        }

        PlaceThumbs();
        InvalidateVisual();
    }

    private Thumb CreateThumb(string setting)
    {
        var body = new FrameworkElementFactory(typeof(Border));
        body.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding(nameof(Control.Background))
        {
            RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent,
        });
        body.SetValue(Border.BorderBrushProperty, Brushes.White);
        body.SetValue(Border.BorderThicknessProperty, new Thickness(2));
        body.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));

        var thumb = new Thumb
        {
            Width = HandleWidth,
            Height = HandleHeight,
            Focusable = true,
            Template = new ControlTemplate(typeof(Thumb)) { VisualTree = body },
        };
        SetTop(thumb, BandTop - 4);
        thumb.DragDelta += (_, _) => Move(thumb, setting, TimeAt(Mouse.GetPosition(this).X));
        thumb.PreviewMouseLeftButtonDown += (_, _) => thumb.Focus();
        thumb.KeyDown += (_, e) => OnThumbKey(thumb, setting, e);
        return thumb;
    }

    private void OnThumbKey(Thumb thumb, string setting, KeyEventArgs e)
    {
        if (e.Key is not (Key.Left or Key.Right) || thumb.Tag is not DayHandle handle)
            return;

        Move(thumb, setting, handle.Time + (e.Key == Key.Left ? -KeyStep : KeyStep));
        e.Handled = true;
    }

    private void Move(Thumb thumb, string setting, TimeSpan time)
    {
        if (thumb.Tag is DayHandle { Draggable: true })
            HandleMoved?.Invoke(setting, time);
    }

    private void PlaceThumbs()
    {
        foreach (Thumb thumb in _thumbs.Values)
        {
            if (thumb.Tag is DayHandle handle)
                SetLeft(thumb, X(handle.Time) - HandleWidth / 2);
        }
    }

    private double X(TimeSpan time) => ActualWidth * time.TotalMinutes / 1440;

    // Stops short of midnight at both ends, so a drag past the edge does not jump to the other side.
    private TimeSpan TimeAt(double x)
        => TimeSpan.FromMinutes(ActualWidth <= 0 ? 0 : Math.Clamp(x / ActualWidth * 1440, 0, 1435));

    private static Color Shade(DaySample sample)
    {
        var (r, g, b) = ColorTemperature.KelvinToRgbFactors(sample.Kelvin);
        double level = Math.Clamp(sample.Brightness, BrightnessSafety.MinimumVisibleBrightness, 1) * 255;
        return Color.FromRgb(Byte(r * level), Byte(g * level), Byte(b * level));

        static byte Byte(double value) => (byte)Math.Clamp(value, 0, 255);
    }

    private System.Windows.Media.Brush Resource(string key, System.Windows.Media.Brush fallback)
        => TryFindResource(key) as System.Windows.Media.Brush ?? fallback;

    private void Write(DrawingContext dc, string value, double centre, double top, System.Windows.Media.Brush brush)
    {
        var text = new FormattedText(value, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI Variable Text, Segoe UI"), 11, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        double left = Math.Clamp(centre - text.Width / 2, 0, Math.Max(0, ActualWidth - text.Width));
        dc.DrawText(text, new Point(left, top));
    }
}
