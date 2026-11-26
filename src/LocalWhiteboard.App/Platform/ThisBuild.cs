using System.Globalization;
using System.Reflection;
using LocalWhiteboard.Editor.Startup;

namespace LocalWhiteboard.App.Platform;

/// <summary>This build's version and the date the build stamped, as the About box and the log show them.</summary>
internal static class ThisBuild
{
    private const string BuildDateKey = "BuildDate";

    /// <summary>"Version 1.0.0  ·  built 26 November 2026".</summary>
    /// <param name="culture">The language the date is written in.</param>
    /// <returns>The line.</returns>
    public static string VersionLine(CultureInfo culture)
    {
        var assembly = typeof(ThisBuild).Assembly;
        var buildDate = assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(attribute => attribute.Key == BuildDateKey)?.Value;
        return AboutText.VersionLine(assembly.GetName().Version, buildDate, culture);
    }
}
