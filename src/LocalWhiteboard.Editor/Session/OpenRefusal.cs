using System.Globalization;
using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Session;

/// <summary>Why a board file is not opened, in plain words: it is too big to read safely, or its board is over a limit.</summary>
internal static class OpenRefusal
{
    /// <summary>Why a file of this size is not read, or null when it may be.</summary>
    /// <param name="fileBytes">The file's size.</param>
    /// <returns>Why not, or null.</returns>
    public static string? ForSize(long fileBytes) => fileBytes > BoardLimits.MaxFileBytes
        ? string.Format(
            CultureInfo.CurrentCulture,
            "This board file is {0}, more than Local Whiteboard can open safely (the limit is {1}).",
            BoardLimits.Describe(fileBytes),
            BoardLimits.Describe(BoardLimits.MaxFileBytes))
        : null;

    /// <summary>Why a board that was read is not opened, or null when it is within every limit.</summary>
    /// <param name="board">The board read from the file.</param>
    /// <returns>Why not, or null.</returns>
    public static string? ForContent(BoardDocument board)
    {
        var usage = BoardUsage.Of(board.Objects);
        var pictureBytes = board.Assets.Values.Sum(bytes => (long)bytes.Length);
        if (usage.Objects <= BoardLimits.MaxObjects && usage.Points <= BoardLimits.MaxPoints && pictureBytes <= BoardLimits.MaxPictureBytes)
        {
            return null;
        }

        return string.Format(
            CultureInfo.CurrentCulture,
            "This board has {0:N0} pieces, {1:N0} pen points and {2} of pictures. Local Whiteboard can hold {3:N0} pieces, {4:N0} points and {5} of pictures, so it was not opened.",
            usage.Objects,
            usage.Points,
            BoardLimits.Describe(pictureBytes),
            BoardLimits.MaxObjects,
            BoardLimits.MaxPoints,
            BoardLimits.Describe(BoardLimits.MaxPictureBytes));
    }
}
