using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Resizing the selection by a handle: one object along its own sides, several by their shared upright box. Pictures and text
/// keep their proportions on a corner unless Shift is held; anything else keeps them only while Shift is held.
/// </summary>
internal sealed class ResizeGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly WorkingSelection _working;
    private readonly Bounds _uprightBox;
    private readonly (float X, float Y) _grab;
    private readonly bool _keepsProportionsUnlessShift;
    private bool _changed;

    /// <summary>Initializes a new instance of the <see cref="ResizeGesture"/> class.</summary>
    /// <param name="session">The session whose selection is resized.</param>
    /// <param name="handle">The handle pressed.</param>
    /// <param name="press">Where the press was, on the board.</param>
    public ResizeGesture(EditorSession session, Handle handle, (float X, float Y) press)
    {
        _session = session;
        Handle = handle;
        _working = new WorkingSelection(session);
        var originals = _working.Originals;
        _uprightBox = Board.BoundsOf(originals) ?? default;
        _grab = IsSingle ? HandleResize.GrabOffset(originals[0], handle, press) : GroupResize.GrabOffset(_uprightBox, handle, press);
        _keepsProportionsUnlessShift = originals.Any(original => original is PictureObject or TextObject);
    }

    /// <summary>Gets the handle being dragged.</summary>
    public Handle Handle { get; }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Resize;

    /// <inheritdoc/>
    public bool EscapeCancels => true;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => _working.Objects;

    private bool IsSingle => _working.Originals.Count == 1;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var pointer = _session.Viewport.ToBoard(input.Position);
        var proportion = _keepsProportionsUnlessShift ^ input.Modifiers.HasFlag(Modifiers.Shift) ? Proportion.Kept : Proportion.Free;
        if (IsSingle)
        {
            ResizeOne(pointer, proportion);
        }
        else
        {
            ResizeGroup(pointer, proportion);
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

    private void ResizeOne((float X, float Y) pointer, Proportion proportion)
    {
        var original = _working.Originals[0];
        if (_session.SnapToGrid && original.Angle == 0f)
        {
            pointer = Snapped(pointer, HandleResize.FrameCorner(original, HandleLayout.OppositeFractions(Handle)));
        }

        var resized = HandleResize.Resize(original, Handle, _grab, pointer, proportion);
        if (Workspace.Contains(resized.Bounds))
        {
            _working.Show([resized]);
            _changed = true;
        }
    }

    private void ResizeGroup((float X, float Y) pointer, Proportion proportion)
    {
        if (_session.SnapToGrid)
        {
            var (oppositeX, oppositeY) = HandleLayout.OppositeFractions(Handle);
            pointer = Snapped(pointer, (_uprightBox.X + (_uprightBox.Width * oppositeX), _uprightBox.Y + (_uprightBox.Height * oppositeY)));
        }

        var scaling = GroupResize.Scale(_uprightBox, Handle, _grab, pointer, proportion);
        _working.Show([.. _working.Originals.Select(original => original.Transformed(scaling))]);
        _changed = true;
    }

    /// <summary>The pointer moved so that the handle itself, a grab offset away from it, lands on the grid.</summary>
    private (float X, float Y) Snapped((float X, float Y) pointer, (float X, float Y) opposite)
    {
        var (handleX, handleY) = GridSnap.HandlePoint(Handle, (pointer.X - _grab.X, pointer.Y - _grab.Y), opposite);
        return (handleX + _grab.X, handleY + _grab.Y);
    }
}
