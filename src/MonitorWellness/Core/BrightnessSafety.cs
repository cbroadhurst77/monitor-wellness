namespace MonitorWellness.Core;

/// <summary>
/// The visibility floor: no screen is ever dimmed below 20% visible, in any mode (schedule, deep
/// night, migraine, preview), whatever the settings file or a per-monitor multiplier asks for.
/// </summary>
public static class BrightnessSafety
{
    public const double MinimumVisibleBrightness = 0.20;

    public const double MaximumOverlayOpacity = 1.0 - MinimumVisibleBrightness;

    /// <summary>
    /// The lowest a backlight is ever set over DDC/CI; the overlay makes up the rest. It keeps room
    /// for the overlay while a write is on its way, so a low target never shows at full brightness.
    /// </summary>
    public const double MinimumHardwareBrightness = 0.45;

    public static double ClampOverlayOpacity(double opacity) => Math.Clamp(opacity, 0.0, MaximumOverlayOpacity);

    /// <summary>The most a display already dimmed in hardware to <paramref name="level"/> may be covered and stay visible.</summary>
    public static double MaximumOverlayOpacityOver(double level)
        => level <= MinimumVisibleBrightness ? 0.0 : ClampOverlayOpacity(1.0 - MinimumVisibleBrightness / level);

    public static double CalculateEffectiveBrightness(double globalBrightness, double multiplier)
    {
        double clampedGlobalBrightness = Math.Clamp(globalBrightness, MinimumVisibleBrightness, 1.0);
        double clampedMultiplier = Math.Clamp(multiplier, 0.0, 5.0);
        double proposedBrightness = 1.0 - (1.0 - clampedGlobalBrightness) * clampedMultiplier;
        return Math.Clamp(proposedBrightness, MinimumVisibleBrightness, 1.0);
    }
}
