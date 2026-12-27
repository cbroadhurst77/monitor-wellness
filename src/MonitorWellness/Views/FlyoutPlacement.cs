using Point = System.Windows.Point;
using Rect = System.Windows.Rect;
using Size = System.Windows.Size;

namespace MonitorWellness.Views;

internal static class FlyoutPlacement
{
    /// <summary>
    /// Where the flyout's top-left corner goes: centred above the click, then pushed inside the work area,
    /// which handles a taskbar on any edge. A flyout larger than the area starts at its origin.
    /// </summary>
    public static Point For(Rect workArea, Point click, Size flyout) => new(
        Math.Max(workArea.Left, Math.Min(click.X - flyout.Width / 2, workArea.Right - flyout.Width)),
        Math.Max(workArea.Top, Math.Min(click.Y - flyout.Height, workArea.Bottom - flyout.Height)));
}
