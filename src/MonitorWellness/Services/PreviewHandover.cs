using MonitorWellness.Core;

namespace MonitorWellness.Services;

/// <summary>Gives the screen back when a settings preview starts or ends.</summary>
internal static class PreviewHandover
{
    public static void Changed(bool previewing, ScheduleOverrideState overrides, MigraineModeController? migraine, Action runTick)
    {
        overrides.SettingsPreviewActive = previewing;
        if (previewing)
            return;

        // The tick leaves the screen alone during Migraine Mode, so it puts its own look back.
        if (migraine?.IsActive == true)
            migraine.Reapply();
        else
            runTick();
    }
}
