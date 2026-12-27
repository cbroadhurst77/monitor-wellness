using System.IO;
using System.Windows.Media;
using System.Xml.Linq;
using MonitorWellness.Core;
using Color = System.Windows.Media.Color;

namespace MonitorWellness.Tests;

public class VisibilityFloorTests
{
    [Fact]
    public void Direct_tints_release_hardware_brightness_first_but_schedule_dimming_does_not()
    {
        // Empty maps: no overlay window is created, so nothing on screen changes.
        using var overlay = new OverlayController();
        int releases = 0;
        overlay.ReleaseHardwareBrightness = _ =>
        {
            releases++;
            return new Dictionary<string, double>();
        };

        overlay.ApplyDim(new Dictionary<string, double>(), Colors.Black);
        Assert.Equal(0, releases);

        overlay.Apply(new Dictionary<string, (Color Color, double Opacity)>());
        Assert.Equal(1, releases);
    }

    [Fact]
    public void The_app_has_a_placeholder_main_window_before_any_overlay_exists()
    {
        // WPF makes the first window created the main window, and theming repaints that one.
        string source = File.ReadAllText(Path.Combine(RepositoryRoot(), "src", "MonitorWellness", "App.xaml.cs"));
        int placeholder = source.IndexOf("MainWindow = new Window();", StringComparison.Ordinal);

        Assert.InRange(placeholder, 0, source.IndexOf("new OverlayController", StringComparison.Ordinal));
    }

    private sealed class HandbackRig
    {
        public Dictionary<string, double> Dimmed { get; } = new() { ["D1"] = 0.4 };
        public Action? Restored { get; private set; }
        public List<string> Tinted { get; } = new();
        public HardwareHandbackTint Handback { get; }

        public HandbackRig()
        {
            Handback = new HardwareHandbackTint(map => Tinted.Add(string.Join(",", map.OrderBy(entry => entry.Key)
                .Select(entry => FormattableString.Invariant($"{entry.Key}:{entry.Value.Opacity:0.##}")))))
            {
                Release = restored =>
                {
                    Restored = restored;
                    return new Dictionary<string, double>(Dimmed);
                },
            };
        }

        public void Apply() => Handback.Apply(new Dictionary<string, (Color Color, double Opacity)>
        {
            ["D1"] = (Colors.Black, 0.5),
            ["D2"] = (Colors.Black, 0.5),
        });
    }

    [Fact]
    public void A_display_still_dimmed_in_hardware_gets_only_as_much_tint_as_keeps_it_visible()
    {
        var rig = new HandbackRig();

        rig.Apply();
        Assert.Equal("D1:0.5,D2:0.5", Assert.Single(rig.Tinted)); // 0.4 hardware x 0.5 = the floor

        rig.Dimmed["D1"] = 0.25;
        rig.Apply();
        Assert.Equal("D1:0.2,D2:0.5", rig.Tinted[^1]);

        rig.Dimmed.Clear();
        rig.Restored!();
        Assert.Equal("D1:0.5,D2:0.5", rig.Tinted[^1]);
    }

    [Fact]
    public void A_late_restore_does_not_bring_back_a_tint_that_has_been_replaced()
    {
        var rig = new HandbackRig();
        rig.Apply();

        rig.Handback.Supersede();
        rig.Restored!();

        Assert.Single(rig.Tinted);
    }

    [Theory]
    [InlineData("SchedulePage", "{x:Static res:Strings.ScheduleDayBrightness}", "Minimum", "0.2")]
    [InlineData("SchedulePage", "{x:Static res:Strings.ScheduleNightBrightness}", "Minimum", "0.2")]
    [InlineData("SchedulePage", "{x:Static res:Strings.ScheduleDeepNightBrightness}", "Minimum", "0.2")]
    [InlineData("MigrainePage", "{x:Static res:Strings.MigraineOpacityName}", "Maximum", "0.8")]
    public void Settings_sliders_cannot_ask_for_less_than_twenty_percent(string page, string name, string attribute, string expected)
    {
        var slider = XDocument.Load(Path.Combine(RepositoryRoot(), "src", "MonitorWellness", "Views", "Pages", page + ".xaml"))
            .Descendants().Single(element => element.Name.LocalName == "Slider" && (string?)element.Attribute("AutomationProperties.Name") == name);

        Assert.Equal(expected, (string?)slider.Attribute(attribute));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src")))
            directory = directory.Parent;
        return directory!.FullName;
    }
}
