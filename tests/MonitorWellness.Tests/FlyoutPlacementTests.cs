using System.Windows;
using MonitorWellness.Views;
using Xunit;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace MonitorWellness.Tests;

public class FlyoutPlacementTests
{
    private static readonly Size Flyout = new(360, 480);

    [Theory]
    // taskbar bottom, top, left, right; then a secondary screen left of the primary
    [InlineData(0, 0, 1920, 1032)]
    [InlineData(0, 48, 1920, 1032)]
    [InlineData(48, 0, 1872, 1080)]
    [InlineData(0, 0, 1872, 1080)]
    [InlineData(-1920, 0, 1920, 1032)]
    public void PlacementStaysInsideWorkArea(double x, double y, double width, double height)
    {
        var work = new Rect(x, y, width, height);
        // The corners of the whole screen, which include points on the taskbar outside the work area.
        foreach (double clickX in new[] { work.Left - 48, work.Left, work.Right, work.Right + 48 })
        {
            foreach (double clickY in new[] { work.Top - 48, work.Top, work.Bottom, work.Bottom + 48 })
            {
                var placed = new Rect(FlyoutPlacement.For(work, new Point(clickX, clickY), Flyout), Flyout);
                Assert.True(work.Contains(placed), $"click {clickX},{clickY} placed {placed} outside {work}");
            }
        }
    }

    [Fact]
    public void FlyoutSitsNextToTheClick()
    {
        var work = new Rect(0, 0, 1920, 1032);

        Point placed = FlyoutPlacement.For(work, new Point(1000, 1060), Flyout);

        Assert.Equal(new Point(820, 552), placed);
    }

    [Fact]
    public void OversizedFlyoutIsPinnedToWorkAreaOrigin()
    {
        var work = new Rect(-800, 20, 300, 400);

        Point placed = FlyoutPlacement.For(work, new Point(-600, 450), Flyout);

        Assert.Equal(new Point(-800, 20), placed);
    }
}
