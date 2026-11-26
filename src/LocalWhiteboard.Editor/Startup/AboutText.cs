using System.Globalization;

namespace LocalWhiteboard.Editor.Startup;

/// <summary>What the About box says about the app and this build.</summary>
public static class AboutText
{
    /// <summary>The app's name.</summary>
    public const string Name = "Local Whiteboard";

    /// <summary>Who built it.</summary>
    public const string Author = "Built by jayftee";

    /// <summary>Where to find the author.</summary>
    public const string Address = "https://github.com/jayftee";

    /// <summary>The note that the boards stay on this computer.</summary>
    public const string LocalOnlyNote = "Your boards are saved only on this computer, as .localwhiteboard files.";

    private const string StampFormat = "yyyy-MM-dd";
    private const string DateFormat = "d MMMM yyyy";

    /// <summary>"Version 1.0.0  ·  built 23 November 2026".</summary>
    /// <param name="version">The app's version, or null when the build has none.</param>
    /// <param name="buildDate">The date the build stamped, as yyyy-MM-dd, or null when it stamped none.</param>
    /// <param name="culture">The language the date is written in.</param>
    /// <returns>The line.</returns>
    public static string VersionLine(Version? version, string? buildDate, CultureInfo culture)
    {
        var versionText = version is null ? "unknown" : version.ToString(3);
        var dateText = DateTime.TryParseExact(buildDate, StampFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.ToString(DateFormat, culture)
            : "unknown date";
        return $"Version {versionText}  ·  built {dateText}";
    }
}
