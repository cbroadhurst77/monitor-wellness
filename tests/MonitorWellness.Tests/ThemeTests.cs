using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;
using MonitorWellness.Theme;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;

namespace MonitorWellness.Tests;

public class ThemeTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Theory]
    [InlineData(false, false, AppThemeKind.Light)]
    [InlineData(true, false, AppThemeKind.Dark)]
    [InlineData(true, true, AppThemeKind.HighContrast)]
    [InlineData(false, true, AppThemeKind.HighContrast)]
    public void ResolvePicksTheme(bool dark, bool highContrast, AppThemeKind expected)
        => Assert.Equal(expected, ThemeService.Resolve(dark, highContrast));

    [Theory]
    [InlineData("Light", "MW.Window", "#E9EEEA")]
    [InlineData("Light", "MW.Surface", "#F6F8F6")]
    [InlineData("Light", "MW.Text", "#1F2A24")]
    [InlineData("Light", "MW.Muted", "#53635A")]
    [InlineData("Light", "MW.Action", "#2F6B4A")]
    [InlineData("Light", "MW.Warmth", "#B87A2E")]
    [InlineData("Dark", "MW.Window", "#1C2320")]
    [InlineData("Dark", "MW.Surface", "#252E2A")]
    [InlineData("Dark", "MW.Text", "#DCE5DF")]
    [InlineData("Dark", "MW.Muted", "#9DADA3")]
    [InlineData("Dark", "MW.Action", "#8DC3A0")]
    [InlineData("Dark", "MW.Warmth", "#D9A45B")]
    public void PaletteHasExactSpecColours(string theme, string key, string hex)
        => Assert.Equal(hex, Palette(theme)[key], ignoreCase: true);

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void TextAndMutedMeetContrast(string theme)
    {
        Dictionary<string, string> palette = Palette(theme);
        foreach (string foreground in new[] { "MW.Text", "MW.Muted", "MW.Action", "MW.HelperText", "MW.SafetyText", "MW.WarningText" })
        foreach (string background in new[] { "MW.Window", "MW.Surface" })
        {
            double ratio = Contrast(palette[foreground], palette[background]);
            Assert.True(ratio >= 4.5, $"{theme}: {foreground} on {background} is {ratio:F2}:1");
        }
    }

    [Fact]
    public void HighContrastPaletteUsesOnlySystemColours()
    {
        Dictionary<string, string> palette = Palette("HighContrast");
        Assert.Equal(10, palette.Count);
        Assert.All(palette.Values, value => Assert.Contains("SystemColors.", value, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    [InlineData("HighContrast")]
    public void NoPaletteUsesPureWhite(string theme)
        => Assert.DoesNotContain(Palette(theme).Values, value =>
            value.EndsWith("FFFFFF", StringComparison.OrdinalIgnoreCase)
            || value.Equals("White", StringComparison.OrdinalIgnoreCase));

    [Theory]
    [InlineData(AppThemeKind.Dark, "#1C2320")]
    [InlineData(AppThemeKind.Light, "#E9EEEA")]
    public void SwapPaletteLeavesExactlyTheRequestedPalette(AppThemeKind kind, string window)
    {
        _ = Application.Current; // registers the pack:// scheme used by the palette URIs
        var merged = new List<ResourceDictionary> { new() };
        ThemeService.SwapPalette(merged, AppThemeKind.HighContrast);

        ThemeService.SwapPalette(merged, kind);

        Assert.Equal(2, merged.Count);
        var brush = Assert.IsType<SolidColorBrush>(merged[1]["MW.Window"]);
        Assert.Equal((Color)ColorConverter.ConvertFromString(window), brush.Color);
    }

    private static Dictionary<string, string> Palette(string theme)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string path = Path.Combine(directory.FullName, "src", "MonitorWellness", "Theme", $"Palette.{theme}.xaml");
            if (File.Exists(path))
            {
                return XDocument.Load(path).Root!.Elements()
                    .ToDictionary(e => e.Attribute(Xaml + "Key")!.Value, e => e.Attribute("Color")!.Value);
            }
            directory = directory.Parent;
        }
        throw new FileNotFoundException($"Palette.{theme}.xaml was not found above the test directory.");
    }

    private static double Contrast(string a, string b)
    {
        double first = Luminance(a), second = Luminance(b);
        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int start)
        {
            double c = int.Parse(hex.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(1) + 0.7152 * Channel(3) + 0.0722 * Channel(5);
    }

    [Fact]
    public void Accent_shades_stay_on_the_palette_action_colour()
    {
        // WPF UI's derived dark shades turned the dark palette's green into near-white.
        var action = System.Windows.Media.Color.FromRgb(0x8D, 0xC3, 0xA0);

        Assert.Equal((action, action, action, action), ThemeService.AccentShades(action));
    }
}
