using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Dragging the ruler's rotation handle: the ruler rotates about its middle to face the pointer, by 15° steps with Shift.</summary>
internal sealed class RulerRotateGesture : IGesture
{
    private const float MinReachSquared = 1e-6f;

    private readonly EditorSession _session;
    private readonly Ruler _ruler;

    /// <summary>Initializes a new instance of the <see cref="RulerRotateGesture"/> class.</summary>
    /// <param name="session">The session the ruler is in.</param>
    /// <param name="ruler">The ruler.</param>
    public RulerRotateGesture(EditorSession session, Ruler ruler)
    {
        _session = session;
        _ruler = ruler;
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Rotate;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var point = _session.Viewport.ToBoard(input.Position);
        float offsetX = point.X - _ruler.Middle.X, offsetY = point.Y - _ruler.Middle.Y;
        if ((offsetX * offsetX) + (offsetY * offsetY) < MinReachSquared)
        {
            return;
        }

        var angle = SelectionRotation.AngleOf(point, _ruler.Middle);
        _ruler.Angle = input.Modifiers.HasFlag(Modifiers.Shift) ? SelectionRotation.Snapped(angle) : angle;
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
