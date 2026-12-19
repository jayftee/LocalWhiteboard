using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Where the pointer puts a corner, end or node of what is being drawn.</summary>
internal static class EndPlacement
{
    /// <summary>Where the pointer is, on the grid when snap is on.</summary>
    /// <param name="session">The session being drawn in.</param>
    /// <param name="input">Where the pointer is.</param>
    /// <returns>The point on the board.</returns>
    public static (float X, float Y) Free(EditorSession session, PointerInput input)
    {
        var point = session.Viewport.ToBoard(input.Position);
        return session.SnapToGrid ? GridSnap.To(point) : point;
    }

    /// <summary>Where a start or end that attaches goes: on an anchor within reach, which wins over the grid, else free.</summary>
    /// <param name="session">The session being drawn in.</param>
    /// <param name="input">Where the pointer is.</param>
    /// <param name="taken">The anchor the other end is on, or null.</param>
    /// <returns>The point on the board, and the anchor it is on, or null.</returns>
    public static ((float X, float Y) Point, Attachment? Attachment) Attaching(EditorSession session, PointerInput input, Attachment? taken)
    {
        var point = session.Viewport.ToBoard(input.Position);
        return AnchorSnap.Nearest(session.Board.Objects, point, AnchorSnap.ReachOn(session.Viewport.View.Scale), taken) is { } hit
            ? (hit.Position, hit.Attachment)
            : (Free(session, input), null);
    }
}
