using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>How far a drag carries the objects it moves: the drag, put on the grid when snap is on, and stopped at the workspace edge.</summary>
internal sealed class DragShift
{
    private readonly EditorSession _session;
    private readonly (float X, float Y) _start;
    private readonly (float X, float Y) _frameCorner;
    private readonly Bounds _bounds;

    /// <summary>Initializes a new instance of the <see cref="DragShift"/> class.</summary>
    /// <param name="session">The session whose snap setting applies.</param>
    /// <param name="start">Where the press was, on the board.</param>
    /// <param name="draggedObjects">The objects the drag carries, as they were at the press.</param>
    public DragShift(EditorSession session, (float X, float Y) start, IReadOnlyList<BoardObject> draggedObjects)
    {
        _session = session;
        _start = start;
        var frameBox = GridSnap.FrameBounds(draggedObjects);
        _frameCorner = (frameBox.X, frameBox.Y);
        _bounds = Board.BoundsOf(draggedObjects) ?? default;
    }

    /// <summary>How far to carry the objects for the pointer at a point.</summary>
    /// <param name="pointer">Where the pointer is, on the board.</param>
    /// <returns>The shift across and down.</returns>
    public (float X, float Y) ShiftFor((float X, float Y) pointer)
    {
        (float X, float Y) shift = (pointer.X - _start.X, pointer.Y - _start.Y);
        if (_session.SnapToGrid)
        {
            shift = GridSnap.Move(_frameCorner, shift);
        }

        const float Edge = BoardLimits.WorkspaceExtent;
        return (
            MathF.Max(-Edge - _bounds.X, MathF.Min(Edge - _bounds.Right, shift.X)),
            MathF.Max(-Edge - _bounds.Y, MathF.Min(Edge - _bounds.Bottom, shift.Y)));
    }
}
