using Color = System.Windows.Media.Color;

namespace MonitorWellness.Core;

/// <summary>
/// Orders a tint that does not come from the schedule (migraine mode, previews) after hardware
/// brightness has been handed back, without making the UI thread wait for the monitor. A display
/// that may still be dimmed in hardware gets only as much tint as keeps it visible underneath, and
/// the full tint once it has been restored. UI thread only.
/// </summary>
internal sealed class HardwareHandbackTint(Action<IReadOnlyDictionary<string, (Color Color, double Opacity)>> tint)
{
    private int _generation;

    /// <summary>
    /// Starts handing hardware brightness back and returns the displays that may still be dimmed,
    /// with the lowest level each may be at.
    /// The argument is called, on the UI thread, once they have been restored.
    /// </summary>
    public Func<Action, IReadOnlyDictionary<string, double>>? Release { get; set; }

    public void Apply(IReadOnlyDictionary<string, (Color Color, double Opacity)> byDevice)
    {
        int generation = ++_generation;
        IReadOnlyDictionary<string, double>? held = Release?.Invoke(() =>
        {
            if (generation == _generation)
                Apply(byDevice);
        });

        tint(held is null || held.Count == 0
            ? byDevice
            : byDevice.ToDictionary(
                entry => entry.Key,
                entry => held.TryGetValue(entry.Key, out double level)
                    ? (entry.Value.Color, Math.Min(entry.Value.Opacity, BrightnessSafety.MaximumOverlayOpacityOver(level)))
                    : entry.Value));
    }

    /// <summary>Something else now decides what is on screen: drop any tint still waiting for a restore.</summary>
    public void Supersede() => _generation++;
}
