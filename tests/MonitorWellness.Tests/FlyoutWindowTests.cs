using MonitorWellness.ViewModels;
using MonitorWellness.Views;
using Xunit;

namespace MonitorWellness.Tests;

public class FlyoutWindowTests
{
    [Fact]
    public void TheFlyoutStaysOffTheTaskbarAndOnTop() => OnStaThread(() =>
    {
        using var model = new FlyoutViewModel(new FakeAppControl(), null, () => { }, () => { }, () => { });
        var window = new FlyoutWindow(model, new System.Drawing.Point(100, 100));

        Assert.Equal(360, window.Width);
        Assert.False(window.ShowInTaskbar);
        Assert.True(window.Topmost);
        window.Close();
    });

    private static void OnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }
}
