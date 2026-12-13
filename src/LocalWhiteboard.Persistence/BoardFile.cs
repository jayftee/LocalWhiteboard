namespace LocalWhiteboard.Persistence;

/// <summary>What makes a file a board file: its extension, and the format name inside it.</summary>
public static class BoardFile
{
    /// <summary>The value of the <c>format</c> key. A file with any other value is refused.</summary>
    public const string FormatName = "local-whiteboard";

    /// <summary>The newest value of the <c>version</c> key that the app understands; a higher one is from a newer version.</summary>
    public const int NewestVersion = 2;

    /// <summary>The value of the <c>appUrl</c> key: where someone who finds a board file can get the app.</summary>
    public const string AppUrl = "https://github.com/jayftee/LocalWhiteboard";

    /// <summary>
    /// The only extension the app saves and opens. ".whiteboard" belongs to Microsoft Whiteboard, which Windows hands to
    /// OneDrive's launcher, so a file with it could never be double-clicked open in this app.
    /// </summary>
    public const string Extension = ".localwhiteboard";

    /// <summary>Whether a path names a board file, by its extension in any case.</summary>
    /// <param name="path">The path.</param>
    /// <returns>True for a <c>.localwhiteboard</c> file.</returns>
    public static bool IsBoardFile(string path) => string.Equals(Path.GetExtension(path), Extension, StringComparison.OrdinalIgnoreCase);
}
