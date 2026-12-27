using System.IO;
using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace MonitorWellness.Tests;

public class CheckBoxContentTests
{
    // The app-wide CheckBox style's ContentTemplate renders the content as text, so an
    // element child shows up on screen as its type name.
    [Fact]
    public void CheckBoxLabelsArePlainTextNotElements()
    {
        var offenders = Directory.EnumerateFiles(ViewsFolder(), "*.xaml", SearchOption.AllDirectories)
            .SelectMany(file => XDocument.Load(file).Descendants()
                .Where(e => e.Name.LocalName == "CheckBox"
                    && e.Elements().Any(child => !child.Name.LocalName.Contains('.')))
                .Select(_ => Path.GetFileName(file)))
            .ToList();

        Assert.Empty(offenders);
    }

    private static string ViewsFolder([CallerFilePath] string thisFile = "")
        => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "src", "MonitorWellness", "Views"));
}
