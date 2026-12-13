using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>Dragging a marquee on empty board: on release it adds every object it touches to the selection: by its bounds, or a multi-line by its path.</summary>
internal sealed class MarqueeGesture : IGesture
{
    private const float MaxIgnoredSize = 2f;

    private readonly EditorSession _session;
    private readonly (float X, float Y) _start;

    /// <summary>Initializes a new instance of the <see cref="MarqueeGesture"/> class.</summary>
    /// <param name="session">The session to select in.</param>
    /// <param name="start">Where the press was, on the board: one corner of the marquee.</param>
    public MarqueeGesture(EditorSession session, (float X, float Y) start)
    {
        _session = session;
        _start = start;
        Box = new Bounds(start.X, start.Y, 0, 0);
    }

    /// <summary>Gets the marquee so far, on the board.</summary>
    public Bounds Box { get; private set; }

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Marquee;

    /// <inheritdoc/>
    public bool EscapeCancels => true;

    /// <inheritdoc/>
    public BoardObject? LiveObject => null;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        var (x, y) = _session.Viewport.ToBoard(input.Position);
        Box = new Bounds(MathF.Min(_start.X, x), MathF.Min(_start.Y, y), MathF.Abs(x - _start.X), MathF.Abs(y - _start.Y));
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (Box.Width > MaxIgnoredSize || Box.Height > MaxIgnoredSize)
        {
            foreach (var boardObject in _session.Board.Objects.Where(boardObject => boardObject.IsTouchedBy(Box)))
            {
                _session.Selection.Add(_session.OutermostIdOf(boardObject.Id));
            }
        }

        _session.SelectionChanged();
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }
}
