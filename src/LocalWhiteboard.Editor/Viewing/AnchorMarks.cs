using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;

namespace LocalWhiteboard.Editor.Viewing;

/// <summary>The anchors to draw while the start or end of a line, arrow or multi-line is near an object.</summary>
/// <param name="ShownAnchors">Every anchor to show, on the board.</param>
/// <param name="HighlightedAnchors">Those a start or end is on now.</param>
public sealed record AnchorMarks(IReadOnlyList<(float X, float Y)> ShownAnchors, IReadOnlyList<(float X, float Y)> HighlightedAnchors)
{
    /// <summary>How near an anchor a start or end snaps to it, on the board, at a zoom.</summary>
    /// <param name="zoom">The view's zoom.</param>
    /// <returns>The distance.</returns>
    internal static float ReachOn(float zoom) => AnchorSnap.ReachPixels / zoom;

    /// <summary>The marks for the ends of a line, arrow or multi-line that are being placed.</summary>
    /// <param name="objects">The board's objects.</param>
    /// <param name="link">The line, arrow or multi-line as it is now.</param>
    /// <param name="zoom">The view's zoom.</param>
    /// <param name="ends">The ends being drawn or dragged.</param>
    /// <returns>The marks, or null when no object is within reach of those ends.</returns>
    internal static AnchorMarks? Around(IEnumerable<BoardObject> objects, LinkObject link, float zoom, params LineEnd[] ends)
    {
        var shownAnchors = AnchorSnap.Around(objects, [.. ends.Select(link.PositionOf)], ReachOn(zoom));
        if (shownAnchors.Count == 0)
        {
            return null;
        }

        return new AnchorMarks(shownAnchors, [.. ends.Where(end => link.Attachments.At(end) is not null).Select(link.PositionOf)]);
    }
}
