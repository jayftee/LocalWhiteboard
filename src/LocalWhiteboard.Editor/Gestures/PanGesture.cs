using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Viewing;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Panning: the view follows the pointer, measured from where the press was.</summary>
internal sealed class PanGesture : IGesture
{
    private readonly Viewport _viewport;
    private readonly (float X, float Y) _start;
    private readonly (float X, float Y) _startPan;

    /// <summary>Initializes a new instance of the <see cref="PanGesture"/> class.</summary>
    /// <param name="viewport">The view to pan.</param>
    /// <param name="start">Where the press was, in screen units.</param>
    public PanGesture(Viewport viewport, (float X, float Y) start)
    {
        _viewport = viewport;
        _start = start;
        _startPan = (viewport.View.PanX, viewport.View.PanY);
    }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Pan;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public void Move(PointerInput input) =>
        _viewport.PanTo(_startPan.X + input.Position.X - _start.X, _startPan.Y + input.Position.Y - _start.Y);

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }
}
