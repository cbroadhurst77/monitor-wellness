namespace MonitorWellness.Core;

/// <summary>Everything the "Currently: ..." line depends on.</summary>
internal sealed record StatusInputs(
    bool MigraineActive,
    bool MigraineMild,
    DateTime? AutoRevertAtLocal,
    bool FadingOut,
    string? OverrideDescription,
    double SunElevationDegrees,
    string LocationSuffix);

/// <summary>Plain-language description of what the screen is doing right now.</summary>
internal static class StatusText
{
    public static string Describe(StatusInputs inputs)
    {
        if (inputs.MigraineActive)
        {
            string mildSuffix = inputs.MigraineMild ? " (mild)" : "";
            return inputs.AutoRevertAtLocal is DateTime revertAt
                ? $"Currently: Migraine relief ON{mildSuffix} — turns off automatically at {revertAt:h:mm tt}."
                : $"Currently: Migraine relief ON{mildSuffix} — stays on until you turn it off.";
        }
        if (inputs.FadingOut)
            return "Currently: Migraine relief easing off — back to normal shortly.";

        if (inputs.OverrideDescription is string overrideStatus)
            return overrideStatus;

        double elevation = inputs.SunElevationDegrees;
        string phase = elevation <= ScheduleCurve.DeepNightThresholdDeg ? "Deep Night mode"
            : elevation <= ScheduleCurve.NightThresholdDeg ? "Night mode"
            : elevation >= ScheduleCurve.DayThresholdDeg ? "Day mode"
            : "transitioning between day and night";
        return $"Currently: {phase}.{inputs.LocationSuffix}";
    }
}
