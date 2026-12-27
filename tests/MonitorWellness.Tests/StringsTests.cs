using System.Globalization;
using System.Reflection;
using MonitorWellness.Resources;

namespace MonitorWellness.Tests;

public class StringsTests
{
    [Fact]
    public void EveryStringsPropertyHasAResxEntryAndViceVersa()
    {
        var properties = typeof(Strings).GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(p => p.PropertyType == typeof(string))
            .ToDictionary(p => p.Name, p => (string?)p.GetValue(null));
        var entries = Strings.ResourceManager
            .GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)!
            .Cast<System.Collections.DictionaryEntry>()
            .Select(e => (string)e.Key);

        Assert.NotEmpty(properties);
        Assert.Equal(properties.Keys.Order(), entries.Order());
        Assert.All(properties.Values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
    }
}
