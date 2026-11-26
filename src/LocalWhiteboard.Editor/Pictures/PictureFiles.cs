namespace LocalWhiteboard.Editor.Pictures;

/// <summary>The kinds of file that can be added to the board as a picture.</summary>
public static class PictureFiles
{
    /// <summary>Gets the file extensions of the pictures the board accepts, in lower case with their dot.</summary>
    public static IReadOnlyList<string> Extensions { get; } = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp"];

    /// <summary>Whether a file's extension is one of a picture's, whatever its case.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>True for a picture file.</returns>
    public static bool IsPicture(string path) => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
}
