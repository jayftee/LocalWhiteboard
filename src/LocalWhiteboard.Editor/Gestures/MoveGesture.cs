using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Moving the selection: a working copy of the board follows the pointer, and is committed on release as one undo step,
/// or not at all when nothing moved. A press that would take an object out of the selection takes it out only when it is
/// released without moving.
/// </summary>
internal sealed class MoveGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly WorkingSelection _working;
    private readonly (float X, float Y) _start;
    private readonly (float X, float Y) _frameCorner;
    private readonly Bounds _selectionBounds;
    private readonly Guid? _takenOutUnlessMoved;
    private bool _moved;

    /// <summary>Initializes a new instance of the <see cref="MoveGesture"/> class.</summary>
    /// <param name="session">The session whose selection moves.</param>
    /// <param name="start">Where the press was, on the board.</param>
    /// <param name="takenOutUnlessMoved">The object to take out of the selection if the release comes without a move.</param>
    public MoveGesture(EditorSession session, (float X, float Y) start, Guid? takenOutUnlessMoved = null)
    {
        _session = session;
        _start = start;
        _takenOutUnlessMoved = takenOutUnlessMoved;
        _working = new WorkingSelection(session);
        var frameBox = GridSnap.FrameBounds(_working.Originals);
        _frameCorner = (frameBox.X, frameBox.Y);
        _selectionBounds = Board.BoundsOf(_working.Originals) ?? default;
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Move;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => _working.Objects;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var (shiftX, shiftY) = Shift(_session.Viewport.ToBoard(input.Position));
        var translation = Affine.Translate(shiftX, shiftY);
        _working.Show([.. _working.Originals.Select(original => original.Transformed(translation))]);

        _moved = shiftX != 0 || shiftY != 0;
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_moved)
        {
            _working.Commit();
        }
        else if (_takenOutUnlessMoved is { } id)
        {
            _session.Selection.Remove(id);
            _session.SelectionChanged();
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    /// <summary>How far to move: the drag, put on the grid when snap is on, and stopped at the workspace edge.</summary>
    private (float X, float Y) Shift((float X, float Y) pointer)
    {
        (float X, float Y) shift = (pointer.X - _start.X, pointer.Y - _start.Y);
        if (_session.SnapToGrid)
        {
            shift = GridSnap.Move(_frameCorner, shift);
        }

        const float Edge = BoardLimits.WorkspaceExtent;
        return (
            MathF.Max(-Edge - _selectionBounds.X, MathF.Min(Edge - _selectionBounds.Right, shift.X)),
            MathF.Max(-Edge - _selectionBounds.Y, MathF.Min(Edge - _selectionBounds.Bottom, shift.Y)));
    }
}
