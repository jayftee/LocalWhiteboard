using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Selection;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Copying the selection by dragging it with Ctrl: copies follow the pointer and the originals stay, and on release the
/// copies are added as Duplicate adds its copies.
/// </summary>
internal sealed class CopyDragGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly Copies _unmoved;
    private readonly DragShift _shift;
    private readonly Guid? _takenOutUnlessMoved;
    private Copies? _moved;

    /// <summary>Initializes a new instance of the <see cref="CopyDragGesture"/> class.</summary>
    /// <param name="session">The session whose selection is copied.</param>
    /// <param name="start">Where the press was, on the board.</param>
    /// <param name="takenOutUnlessMoved">The object to take out of the selection if the release comes without a move.</param>
    public CopyDragGesture(EditorSession session, (float X, float Y) start, Guid? takenOutUnlessMoved)
    {
        _session = session;
        _takenOutUnlessMoved = takenOutUnlessMoved;
        _unmoved = Copies.Of(session.SelectedObjects(), session.Board.Grouping).WithNewIds();
        _shift = new DragShift(session, start, _unmoved.Objects);
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Move;

    /// <inheritdoc/>
    public bool EscapeCancels => true;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => _moved is { } moved ? [.. _session.Board.Objects, .. moved.Objects] : null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var (shiftX, shiftY) = _shift.ShiftFor(_session.Viewport.ToBoard(input.Position));
        _moved = shiftX != 0 || shiftY != 0 ? _unmoved.Moved(Affine.Translate(shiftX, shiftY)) : null;
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_moved is { } moved)
        {
            _session.Commands.AddAndSelect(moved);
        }
        else if (_takenOutUnlessMoved is { } id)
        {
            _session.Selection.Remove(id);
            _session.SelectionChanged();
        }
    }

    /// <inheritdoc/>
    public void Cancel() => _moved = null;
}
