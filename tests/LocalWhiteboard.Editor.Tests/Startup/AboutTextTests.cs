using System.Globalization;
using LocalWhiteboard.Editor.Startup;

namespace LocalWhiteboard.Editor.Tests.Startup;

/// <summary>
/// The About box names the build: the version's first three parts, and the date the build stamped, in the person's own
/// language. A build without them says so instead of failing.
/// </summary>
public sealed class AboutTextTests
{
    [Fact]
    public void The_line_has_the_three_part_version_and_the_stamped_date_written_out()
    {
        var line = AboutText.VersionLine(new Version(1, 0, 0, 0), "2026-11-23", CultureInfo.InvariantCulture);

        Assert.Equal("Version 1.0.0  ·  built 23 November 2026", line);
    }

    [Fact]
    public void The_date_is_written_in_the_persons_language()
    {
        var line = AboutText.VersionLine(new Version(2, 4, 13, 9), "2026-03-05", CultureInfo.GetCultureInfo("fr-FR"));

        Assert.Equal("Version 2.4.13  ·  built 5 mars 2026", line);
    }

    [Fact]
    public void A_build_with_no_version_says_unknown()
    {
        Assert.Equal("Version unknown  ·  built 23 November 2026", AboutText.VersionLine(null, "2026-11-23", CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("23/11/2026")]
    [InlineData("2026-13-01")]
    public void A_missing_or_unreadable_stamp_is_an_unknown_date(string? stamp)
    {
        Assert.Equal("Version 1.0.0  ·  built unknown date", AboutText.VersionLine(new Version(1, 0, 0), stamp, CultureInfo.InvariantCulture));
    }
}
