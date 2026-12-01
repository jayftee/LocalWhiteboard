using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Rotating the selection by its rotation handle, about the middle of its box. Each move rotates the objects as they were
/// when the drag began, so no error builds up. Shift snaps to 15 degrees, and the rotation stops at the workspace edge.
/// </summary>
internal sealed class RotateGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly WorkingSelection _working;
    private readonly (float X, float Y) _pivot;
    private readonly float _startAngle;
    private bool _changed;

    /// <summary>Initializes a new instance of the <see cref="RotateGesture"/> class.</summary>
    /// <param name="session">The session whose selection rotates.</param>
    /// <param name="box">The selection's box, whose middle is the pivot.</param>
    /// <param name="press">Where the press was, on the board.</param>
    public RotateGesture(EditorSession session, SelectionBox box, (float X, float Y) press)
    {
        _session = session;
        _working = new WorkingSelection(session);
        _pivot = box.Middle;
        _startAngle = SelectionRotation.AngleOf(press, _pivot);
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Rotate;

    /// <inheritdoc/>
    public bool EscapeCancels => true;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => _working.Objects;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var pointer = _session.Viewport.ToBoard(input.Position);
        var delta = SelectionRotation.Delta(_startAngle, SelectionRotation.AngleOf(pointer, _pivot));
        if (input.Modifiers.HasFlag(Modifiers.Shift))
        {
            delta = SelectionRotation.SnappedDelta(_working.Originals, delta);
        }

        var rotated = SelectionRotation.Rotate(_working.Originals, delta);
        if (SelectionRotation.AllInsideWorkspace(rotated))
        {
            _working.Show(rotated);
            _changed = delta != 0f;
        }
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_changed)
        {
            _working.Commit();
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }
}
