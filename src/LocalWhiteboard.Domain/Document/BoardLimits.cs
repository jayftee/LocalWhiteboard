using System.Globalization;

namespace LocalWhiteboard.Domain.Document;

/// <summary>How big a board may get. Past these, saving, opening and drawing slow down and eventually fail.</summary>
public static class BoardLimits
{
    /// <summary>How far the workspace runs from the origin in every direction.</summary>
    public const float WorkspaceExtent = 50_000f;

    /// <summary>The most objects a board holds.</summary>
    public const int MaxObjects = 50_000;

    /// <summary>The most pen points over all strokes.</summary>
    public const long MaxPoints = 4_000_000;

    /// <summary>The most points in one unbroken stroke.</summary>
    public const int MaxPointsPerStroke = 50_000;

    /// <summary>The most nodes a multi-line holds between its two ends.</summary>
    public const int MaxNodesBetweenEnds = 100;

    /// <summary>The most encoded bytes of all pictures on the board together.</summary>
    public const long MaxPictureBytes = 128L * 1024 * 1024;

    /// <summary>The most encoded bytes of one picture.</summary>
    public const long MaxSinglePictureBytes = 32L * 1024 * 1024;

    /// <summary>The largest board file Open will read.</summary>
    public const long MaxFileBytes = 400L * 1024 * 1024;

    private const long OneMegabyte = 1L << 20;

    /// <summary>Gets why a node past the most is refused, in plain words.</summary>
    public static string TooManyNodes => string.Format(
        CultureInfo.CurrentCulture,
        "This line has as many nodes as it can hold ({0:N0} between its ends).",
        MaxNodesBetweenEnds);

    /// <summary>A size in plain words: whole kilobytes below a megabyte, whole megabytes from there on.</summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <returns>The size, such as "32 MB".</returns>
    public static string Describe(long bytes) => bytes >= OneMegabyte
        ? string.Format(CultureInfo.CurrentCulture, "{0:0} MB", bytes / (1024.0 * 1024.0))
        : string.Format(CultureInfo.CurrentCulture, "{0:0} KB", bytes / 1024.0);
}
