using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Dragging the handle of an end or node of the only selected object to anywhere: it keeps the distance it was grabbed at, goes to the grid
/// when snap is on, and stops at the workspace edge. A drag that ends where it began, or that leaves the object shorter
/// than drawing one would keep, changes nothing.
/// </summary>
internal abstract class HandleDragGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly WorkingSelection _working;
    private readonly (float X, float Y) _origin;
    private readonly (float X, float Y) _grab;
    private BoardObject? _moved;

    /// <summary>Initializes a new instance of the <see cref="HandleDragGesture"/> class.</summary>
    /// <param name="session">The session with one object selected.</param>
    /// <param name="origin">Where the dragged handle is, on the board.</param>
    /// <param name="press">Where the press was, on the board.</param>
    protected HandleDragGesture(EditorSession session, (float X, float Y) origin, (float X, float Y) press)
    {
        _session = session;
        _working = new WorkingSelection(session);
        _origin = origin;
        _grab = (press.X - origin.X, press.Y - origin.Y);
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
        var place = PlaceFor(input);
        if (place == _origin)
        {
            _working.Show(_working.Originals);
            _moved = null;
            return;
        }

        var moved = MovedTo(place, input.Modifiers);
        if (Workspace.Contains(moved.Bounds))
        {
            _working.Show([moved]);
            _moved = moved;
        }
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_moved is not null && IsLongEnough(LengthOf(_moved)))
        {
            _working.Commit();
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    /// <summary>The object with the dragged end or node at a place.</summary>
    /// <param name="place">Where it goes, on the board, already on the grid when snap is on.</param>
    /// <param name="modifiers">The modifier keys held.</param>
    /// <returns>The edited object.</returns>
    protected abstract BoardObject MovedTo((float X, float Y) place, Modifiers modifiers);

    /// <summary>How long an object made by <see cref="MovedTo"/> is, on the board.</summary>
    /// <param name="moved">The object.</param>
    /// <returns>The length.</returns>
    protected abstract float LengthOf(BoardObject moved);

    /// <summary>Whether a length on the board is longer on the screen than the shortest drawing one would keep.</summary>
    /// <param name="length">The length, on the board.</param>
    /// <returns>True when it is.</returns>
    protected bool IsLongEnough(float length) => ShapeGesture.IsLongEnough(length, _session.Viewport.View.Scale);

    private (float X, float Y) PlaceFor(PointerInput input)
    {
        var (pointerX, pointerY) = _session.Viewport.ToBoard(input.Position);
        var place = (X: pointerX - _grab.X, Y: pointerY - _grab.Y);
        return _session.SnapToGrid && place != _origin ? GridSnap.To(place) : place;
    }
}
