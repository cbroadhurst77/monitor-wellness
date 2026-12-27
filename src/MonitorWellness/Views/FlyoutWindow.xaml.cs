using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using MonitorWellness.Core;
using MonitorWellness.ViewModels;
using Wpf.Ui.Controls;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Point = System.Windows.Point;
using Rect = System.Windows.Rect;
using Size = System.Windows.Size;

namespace MonitorWellness.Views;

/// <summary>The tray flyout. It closes on Escape or when it loses focus, and is built afresh for each opening.</summary>
internal partial class FlyoutWindow : FluentWindow
{
    private const uint NoSize = 0x0001, NoZOrder = 0x0004, NoActivate = 0x0010;
    private const int NearestMonitor = 2;

    private readonly System.Drawing.Point _click;
    private readonly System.Drawing.Rectangle _work;
    private readonly double _scale;
    private bool _closing;

    /// <param name="model">What the flyout shows.</param>
    /// <param name="click">Where the tray icon was clicked, in physical pixels.</param>
    public FlyoutWindow(FlyoutViewModel model, System.Drawing.Point click)
    {
        InitializeComponent();
        ThemeDetector.ApplyDarkThemeIfNeeded(this);
        Icon = AppIconSource.Default;
        DataContext = model;

        _click = click;
        _work = System.Windows.Forms.Screen.FromPoint(click).WorkingArea;
        _scale = ScaleAt(click);
        MaxHeight = _work.Height / _scale;

        // Move onto the clicked screen first, so the window is sized with that screen's scaling.
        SourceInitialized += (_, _) => Move(_work.X, _work.Y);
        SizeChanged += (_, _) => Place();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }

        base.OnPreviewKeyDown(e);
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (!_closing)
            Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _closing = true;
        base.OnClosing(e);
    }

    private void Place()
    {
        var work = new Rect(_work.X / _scale, _work.Y / _scale, _work.Width / _scale, _work.Height / _scale);
        Point at = FlyoutPlacement.For(work, new Point(_click.X / _scale, _click.Y / _scale), new Size(ActualWidth, ActualHeight));
        Move((int)Math.Round(at.X * _scale), (int)Math.Round(at.Y * _scale));
    }

    // Physical pixels: Window.Left/Top are unreliable across screens with different scaling.
    private void Move(int x, int y) =>
        SetWindowPos(new WindowInteropHelper(this).Handle, IntPtr.Zero, x, y, 0, 0, NoSize | NoZOrder | NoActivate);

    private static double ScaleAt(System.Drawing.Point point) =>
        GetDpiForMonitor(MonitorFromPoint(point, NearestMonitor), 0, out uint dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1.0;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(System.Drawing.Point point, int flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
}
