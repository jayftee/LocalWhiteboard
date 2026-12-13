using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Dragging one end of the selected line or arrow to anywhere; the other end stays.</summary>
internal sealed class LineEndGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly WorkingSelection _working;
    private readonly LineObject _original;
    private readonly LineEnd _end;
    private readonly (float X, float Y) _grab;
    private readonly (float X, float Y) _fixedEnd;
    private LineObject? _moved;

    /// <summary>Initializes a new instance of the <see cref="LineEndGesture"/> class.</summary>
    /// <param name="session">The session whose only selected object is a line or arrow.</param>
    /// <param name="end">The end whose handle was pressed.</param>
    /// <param name="press">Where the press was, on the board.</param>
    public LineEndGesture(EditorSession session, LineEnd end, (float X, float Y) press)
    {
        _session = session;
        _end = end;
        _working = new WorkingSelection(session);
        _original = (LineObject)_working.Originals[0];
        var (endX, endY) = _original.PositionOf(end);
        _grab = (press.X - endX, press.Y - endY);
        _fixedEnd = _original.PositionOf(end == LineEnd.Start ? LineEnd.End : LineEnd.Start);
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Move;

    /// <inheritdoc/>
    public bool EscapeCancels => true;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => _working.Objects;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var moved = _original.WithEnd(_end, PlaceFor(input));
        if (Workspace.Contains(moved.Bounds))
        {
            _working.Show([moved]);
            _moved = moved;
        }
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_moved is not null && LongEnough(_moved))
        {
            _working.Commit();
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    private bool LongEnough(LineObject line)
    {
        var (start, end) = line.Ends();
        return GeometryMath.Hypot(end.X - start.X, end.Y - start.Y) * _session.Viewport.View.Scale > ShapeGesture.MinScreenLength;
    }

    private (float X, float Y) PlaceFor(PointerInput input)
    {
        var (pointerX, pointerY) = _session.Viewport.ToBoard(input.Position);
        var place = (X: pointerX - _grab.X, Y: pointerY - _grab.Y);
        if (_session.SnapToGrid)
        {
            place = GridSnap.To(place);
        }

        return input.Modifiers.HasFlag(Modifiers.Shift) ? AngleConstraint.Apply(_fixedEnd, place) : place;
    }
}
