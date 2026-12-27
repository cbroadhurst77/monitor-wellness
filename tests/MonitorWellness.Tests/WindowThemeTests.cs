using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Xml.Linq;
using MonitorWellness.Core;
using MonitorWellness.Theme;
using Application = System.Windows.Application;

namespace MonitorWellness.Tests;

public class WindowThemeTests
{
    private static readonly string[] Files =
    [
        "AboutWindow.xaml", "BlackoutPreviewDialog.xaml", "BreakFocusWindow.xaml", "BreakPromptWindow.xaml",
        "DisplayCapabilityWindow.xaml", "HardwareBrightnessTestDialog.xaml", "MigraineRatingWindow.xaml",
        "OnboardingWindow.xaml", "ProfileNameDialog.xaml", "SettingsWindow.xaml", "TroubleshootingWindow.xaml"
    ];

    public static TheoryData<string> WindowFiles => new(Files);

    [Theory]
    [MemberData(nameof(WindowFiles))]
    public void NoWindowXamlHardCodesAColour(string xamlFile)
    {
        var literals = Load(xamlFile).Descendants().SelectMany(e => e.Attributes())
            .Where(a => a.Name.LocalName is "Foreground" or "Background" or "BorderBrush")
            .Where(a => !a.Value.StartsWith('{') && a.Value != "Transparent")
            .Select(a => $"{a.Parent!.Name.LocalName}.{a.Name.LocalName}={a.Value}");

        Assert.Empty(literals);
    }

    [Theory]
    [MemberData(nameof(WindowFiles))]
    public void EveryWindowPaintsTheThemedColours(string xamlFile)
    {
        XElement root = Load(xamlFile).Root!;

        Assert.Equal("{DynamicResource MW.Window}", root.Attribute("Background")?.Value);
        Assert.Equal("{DynamicResource MW.Text}", root.Attribute("Foreground")?.Value);
    }

    [Theory]
    [InlineData(AppThemeKind.Light)]
    [InlineData(AppThemeKind.Dark)]
    [InlineData(AppThemeKind.HighContrast)]
    public void EveryReferencedThemeKeyResolvesUnder(AppThemeKind kind)
    {
        List<ResourceDictionary> dictionaries = AppDictionaries(kind);

        foreach (string file in Files)
        {
            var keys = Load(file).Descendants().SelectMany(e => e.Attributes())
                .Select(a => Regex.Match(a.Value, @"^\{DynamicResource (MW\.\w+)\}$"))
                .Where(m => m.Success)
                .Select(m => m.Groups[1].Value);
            Assert.All(keys, key => Assert.True(dictionaries.Any(d => d.Contains(key)), $"{file}: {key} is missing under {kind}"));
        }
    }

    [Theory]
    [InlineData(AppThemeKind.Light)]
    [InlineData(AppThemeKind.Dark)]
    [InlineData(AppThemeKind.HighContrast)]
    public void OverlayWindowKeepsItsOwnBackground(AppThemeKind kind)
    {
        // Implicit styles match by exact type, so WPF UI's Window style cannot reach the overlay.
        Assert.All(AppDictionaries(kind), d => Assert.False(d.Contains(typeof(OverlayWindow))));
        Assert.Equal("Transparent", Load("Core/OverlayWindow.xaml").Root!.Attribute("Background")?.Value);
    }

    [Theory]
    [InlineData(typeof(System.Windows.Controls.TabItem))]
    [InlineData(typeof(System.Windows.Controls.CheckBox))]
    public void OurImplicitStylesKeepWpfUiChrome(Type control)
    {
        // A style whose BasedOn silently came out null falls back to the old Windows look.
        var ours = (Style)AppDictionaries(AppThemeKind.Dark)[1][control];

        var inherited = new List<string>();
        for (Style? style = ours.BasedOn; style is not null; style = style.BasedOn)
            inherited.AddRange(style.Setters.Cast<Setter>().Select(s => s.Property.Name));
        Assert.Contains("Template", inherited);
    }

    [Fact]
    public void CheckBoxesTakeOnlyTheWidthTheyNeed()
    {
        // WPF UI's 120-wide minimum pushed the monitor name and "Test HW" out of the monitor rows.
        var ours = (Style)AppDictionaries(AppThemeKind.Dark)[1][typeof(System.Windows.Controls.CheckBox)];

        var minWidth = ours.Setters.Cast<Setter>().Single(s => s.Property == FrameworkElement.MinWidthProperty);
        Assert.Equal(0d, minWidth.Value);
    }

    [Fact]
    public void LabelsUseTheThemedTextColour()
    {
        // WPF UI draws Label in a faint grey that is hard to read on the light background.
        var ours = (Style)AppDictionaries(AppThemeKind.Light)[1][typeof(System.Windows.Controls.Label)];

        // WPF UI's Label style has no template; keeping its other setters is what BasedOn is for.
        Assert.NotEmpty(ours.BasedOn!.BasedOn!.Setters);
        var foreground = ours.Setters.Cast<Setter>().Single(s => s.Property == System.Windows.Controls.Control.ForegroundProperty);
        Assert.Equal("MW.Text", ((DynamicResourceExtension)foreground.Value).ResourceKey);
    }

    private static List<ResourceDictionary> AppDictionaries(AppThemeKind kind)
    {
        _ = Application.Current; // registers the pack:// scheme
        var merged = new List<ResourceDictionary>
        {
            new Wpf.Ui.Markup.ControlsDictionary(),
            new() { Source = new Uri("pack://application:,,,/MonitorWellness;component/Theme/Controls.xaml") }
        };
        ThemeService.SwapPalette(merged, kind);
        return merged;
    }

    private static XDocument Load(string file)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string path = Path.Combine(directory.FullName, "src", "MonitorWellness", file);
            if (File.Exists(path))
                return XDocument.Load(path);
            directory = directory.Parent;
        }
        throw new FileNotFoundException($"{file} was not found above the test directory.");
    }
}
