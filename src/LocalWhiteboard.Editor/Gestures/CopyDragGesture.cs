using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Copying the selection by dragging it with Ctrl: copies follow the pointer and the originals stay, and on release the
/// copies are added as Duplicate adds its copies.
/// </summary>
internal sealed class CopyDragGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly IReadOnlyList<BoardObject> _originals;
    private readonly Guid[] _copyIds;
    private readonly DragShift _shift;
    private readonly Guid? _takenOutUnlessMoved;
    private IReadOnlyList<BoardObject> _copies = [];

    /// <summary>Initializes a new instance of the <see cref="CopyDragGesture"/> class.</summary>
    /// <param name="session">The session whose selection is copied.</param>
    /// <param name="start">Where the press was, on the board.</param>
    /// <param name="takenOutUnlessMoved">The object to take out of the selection if the release comes without a move.</param>
    public CopyDragGesture(EditorSession session, (float X, float Y) start, Guid? takenOutUnlessMoved)
    {
        _session = session;
        _takenOutUnlessMoved = takenOutUnlessMoved;
        _originals = session.SelectedObjects();
        _copyIds = [.. _originals.Select(_ => Guid.NewGuid())];
        _shift = new DragShift(session, start, _originals);
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Move;

    /// <inheritdoc/>
    public bool EscapeCancels => true;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => _copies.Count > 0 ? [.. _session.Board.Objects, .. _copies] : null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var (shiftX, shiftY) = _shift.ShiftFor(_session.Viewport.ToBoard(input.Position));
        var translation = Affine.Translate(shiftX, shiftY);
        _copies = shiftX != 0 || shiftY != 0
            ? [.. _originals.Select((original, index) => original.Transformed(translation, _copyIds[index]))]
            : [];
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (_copies.Count > 0)
        {
            _session.Commands.AddAndSelect(_copies);
        }
        else if (_takenOutUnlessMoved is { } id)
        {
            _session.Selection.Remove(id);
            _session.SelectionChanged();
        }
    }

    /// <inheritdoc/>
    public void Cancel() => _copies = [];
}
