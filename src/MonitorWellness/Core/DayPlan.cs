using System.Globalization;

namespace MonitorWellness.Core;

/// <summary>What the schedule plans for one moment of the day.</summary>
public sealed record DaySample(TimeSpan Time, int Kelvin, double Brightness);

/// <summary>A marked time on the day strip, and which setting moving it would change.</summary>
public sealed record DayHandle(string Setting, TimeSpan Time, bool Draggable);

/// <summary>A whole day of the schedule, worked out by the same calculation the screens follow.</summary>
public static class DayPlan
{
    public static IReadOnlyList<DaySample> Sample(AppSettings settings, DateTime localDate, int stepMinutes = 10)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stepMinutes);

        var samples = new List<DaySample>();
        for (var time = TimeSpan.Zero; time < TimeSpan.FromDays(1); time += TimeSpan.FromMinutes(stepMinutes))
        {
            DateTime local = DateTime.SpecifyKind(localDate.Date + time, DateTimeKind.Local);
            double elevation = ScheduleSource.GetElevationDegrees(settings, local.ToUniversalTime(), local);
            // The dim colour is not drawn, and a half-typed one must not stop the strip.
            ScheduleTarget target = ScheduleTargetCalculator.Compute(
                ScheduleTargetInputs.From(settings, elevation, local) with { DeepNightOverlayColorHex = "#000000" });
            samples.Add(new DaySample(time, target.Kelvin, target.GlobalBrightness));
        }
        return samples;
    }

    /// <summary>Times the person chose can be dragged; times worked out from the sun are shown only.</summary>
    public static IReadOnlyList<DayHandle> Handles(AppSettings settings, DateTime localDate)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var handles = new List<DayHandle>();
        if (ScheduleSource.UsesFixedTimes(settings))
        {
            Add(nameof(AppSettings.FixedSunriseLocal), settings.FixedSunriseLocal);
            Add(nameof(AppSettings.FixedSunsetLocal), settings.FixedSunsetLocal);
        }
        else
        {
            DateTime start = DateTime.SpecifyKind(localDate.Date, DateTimeKind.Local).ToUniversalTime();
            AddSun(nameof(AppSettings.FixedSunriseLocal), SolarCalculator.FindSunriseInWindowUtc(start, settings.Latitude, settings.Longitude));
            AddSun(nameof(AppSettings.FixedSunsetLocal), SolarCalculator.FindSunsetInWindowUtc(start, settings.Latitude, settings.Longitude));
        }
        Add(nameof(AppSettings.BedtimeLocal), settings.BedtimeLocal);
        return handles;

        void Add(string setting, string? text)
        {
            if (FixedTimeSchedule.TryParseTimeOfDay(text, out TimeSpan time))
                handles.Add(new DayHandle(setting, time, Draggable: true));
        }

        void AddSun(string setting, DateTime? utc)
        {
            if (utc is { } moment)
                handles.Add(new DayHandle(setting, DateTime.SpecifyKind(moment, DateTimeKind.Utc).ToLocalTime().TimeOfDay, Draggable: false));
        }
    }

    public static string Format(TimeSpan time) => time.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
}
