using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Dragging the ruler's body: the ruler keeps the same place under the pointer.</summary>
internal sealed class RulerMoveGesture : IGesture
{
    private readonly EditorSession _session;
    private readonly Ruler _ruler;
    private readonly (float X, float Y) _grabToMiddle;

    /// <summary>Initializes a new instance of the <see cref="RulerMoveGesture"/> class.</summary>
    /// <param name="session">The session the ruler is in.</param>
    /// <param name="ruler">The ruler.</param>
    /// <param name="press">The press, on the board.</param>
    public RulerMoveGesture(EditorSession session, Ruler ruler, (float X, float Y) press)
    {
        _session = session;
        _ruler = ruler;
        _grabToMiddle = (ruler.Middle.X - press.X, ruler.Middle.Y - press.Y);
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Move;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var point = _session.Viewport.ToBoard(input.Position);
        _ruler.Middle = (point.X + _grabToMiddle.X, point.Y + _grabToMiddle.Y);
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }
}
