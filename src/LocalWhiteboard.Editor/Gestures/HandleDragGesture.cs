using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Snapping;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Viewing;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Dragging the handle of an end or node of the only selected line, arrow or multi-line to anywhere: it keeps the distance it was grabbed at, goes to the grid
/// when snap is on, and stops at the workspace edge. An end jumps onto an anchor that is within reach, and is attached to
/// it; let go away from every anchor it is free. A drag that ends where it began, or that leaves the object shorter than
/// drawing one would keep, changes nothing; a free end that was lying on an anchor and comes back to it does become attached.
/// </summary>
internal abstract class HandleDragGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly WorkingSelection _working;
    private readonly (float X, float Y) _origin;
    private readonly (float X, float Y) _grab;
    private readonly LinkObject _original;
    private readonly LineEnd? _end;
    private LinkObject? _moved;
    private bool _isDrag;

    /// <summary>Initializes a new instance of the <see cref="HandleDragGesture"/> class.</summary>
    /// <param name="session">The session with one object selected.</param>
    /// <param name="original">That line, arrow or multi-line.</param>
    /// <param name="end">The end being dragged, or null for a node between the ends, which never attaches.</param>
    /// <param name="origin">Where the dragged handle is, on the board.</param>
    /// <param name="press">Where the press was, on the board.</param>
    protected HandleDragGesture(EditorSession session, LinkObject original, LineEnd? end, (float X, float Y) origin, (float X, float Y) press)
    {
        _session = session;
        _working = new WorkingSelection(session);
        _original = original;
        _end = end;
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
    public AnchorMarks? Anchors => _end is { } end ? AnchorMarks.Around(_session.Board.Objects, _moved ?? _original, _session.Viewport.View.Scale, end) : null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var (place, attachment) = PlaceFor(input);
        if (place == _origin && (attachment is null || attachment == HeldBy(_original)))
        {
            _working.Show(_working.Originals);
            _moved = null;
            return;
        }

        var moved = MovedTo(place, attachment is null ? input.Modifiers : input.Modifiers & ~Modifiers.Shift);
        if (_end is { } end)
        {
            moved = moved.WithAttachments(moved.Attachments.With(end, attachment));
        }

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

    /// <summary>The object with the dragged end or node at a place, attached as it was.</summary>
    /// <param name="place">Where it goes, on the board, already on an anchor or the grid.</param>
    /// <param name="modifiers">The modifier keys held, without Shift for an end on an anchor, which it must not pull off.</param>
    /// <returns>The edited object.</returns>
    protected abstract LinkObject MovedTo((float X, float Y) place, Modifiers modifiers);

    /// <summary>How long an object made by <see cref="MovedTo"/> is, on the board.</summary>
    /// <param name="moved">The object.</param>
    /// <returns>The length.</returns>
    protected abstract float LengthOf(LinkObject moved);

    /// <summary>Whether a length on the board is longer on the screen than the shortest drawing one would keep.</summary>
    /// <param name="length">The length, on the board.</param>
    /// <returns>True when it is.</returns>
    protected bool IsLongEnough(float length) => ShapeGesture.IsLongEnough(length, _session.Viewport.View.Scale);

    private Attachment? HeldBy(LinkObject link) => _end is { } end ? link.Attachments.At(end) : null;

    /// <summary>
    /// Where the pointer puts the end or node: an end on an anchor within reach, else on the grid when snap is on. Until the
    /// pointer has gone farther than a slip on a click, an attached end stays and a free one does not jump to an anchor.
    /// </summary>
    private ((float X, float Y) Point, Attachment? Attachment) PlaceFor(PointerInput input)
    {
        var (pointerX, pointerY) = _session.Viewport.ToBoard(input.Position);
        var place = (X: pointerX - _grab.X, Y: pointerY - _grab.Y);
        _isDrag |= IsLongEnough(GeometryMath.Hypot(place.X - _origin.X, place.Y - _origin.Y));
        if (_end is { } end)
        {
            if (_isDrag == false && HeldBy(_original) is { } held)
            {
                return (_origin, held);
            }

            var other = _original.Attachments.At(end == LineEnd.Start ? LineEnd.End : LineEnd.Start);
            var reach = AnchorMarks.ReachOn(_session.Viewport.View.Scale);
            if (_isDrag && AnchorSnap.Nearest(_session.Board.Objects, place, reach, other) is { } hit)
            {
                return (hit.Position, hit.Attachment);
            }
        }

        return (_session.SnapToGrid && place != _origin ? GridSnap.To(place) : place, null);
    }
}
