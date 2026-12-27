using System.Globalization;
using System.Resources;

namespace MonitorWellness.Resources;

/// <summary>User-facing text of the rebuilt UI: one property per entry in Strings.resx.</summary>
public static class Strings
{
    public static ResourceManager ResourceManager { get; } =
        new("MonitorWellness.Resources.Strings", typeof(Strings).Assembly);

    public static string AppName => Get(nameof(AppName));

    private static string Get(string name) => ResourceManager.GetString(name, CultureInfo.CurrentUICulture) ?? name;
}
