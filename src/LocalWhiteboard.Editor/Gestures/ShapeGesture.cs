using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Viewing;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// Drawing a shape: a preview follows the pointer, and it is added to the board on release. The start and end of a line or
/// arrow jump onto an anchor that is within reach, and are attached to it. A multi-line whose press is not dragged is drawn
/// click by click instead (see <see cref="MultiLineDrawing"/>).
/// </summary>
internal sealed class ShapeGesture : IGesture
{
    /// <summary>A line or shape no longer than this on the screen is dropped.</summary>
    internal const float MinScreenLength = 4f;

    private readonly EditorSession _session;
    private readonly ShapeKind _kind;
    private readonly ShapeAppearance _appearance;
    private readonly (float X, float Y) _start;
    private readonly Attachment? _startAttachment;
    private readonly (float X, float Y) _pressedAt;
    private SpanObject _preview;
    private bool _isDragged;

    /// <summary>Initializes a new instance of the <see cref="ShapeGesture"/> class.</summary>
    /// <param name="session">The session to draw in.</param>
    /// <param name="press">The press, at the first corner or end.</param>
    public ShapeGesture(EditorSession session, PointerInput press)
    {
        _session = session;
        var settings = session.Settings;
        _appearance = new ShapeAppearance(settings.InkColor, settings.Width, settings.ShapeFill);
        _kind = settings.ShapeKind;
        _pressedAt = press.Position;
        (_start, _startAttachment) = PlaceFor(press, taken: null);
        _preview = Spanning(_start, attachment: null);
    }

    /// <summary>
    /// Gets a value indicating whether a release now would start a multi-line drawn click by click: its press has not been
    /// dragged.
    /// </summary>
    public bool IsStartingClickByClick => MultiLineObject.IsMultiLineKind(_kind) && _isDragged == false;

    /// <inheritdoc/>
    public CursorDrag Drag => CursorDrag.Tool;

    /// <inheritdoc/>
    public BoardObject? LiveObject => _preview;

    /// <inheritdoc/>
    public IReadOnlyList<BoardObject>? ShownObjects => null;

    /// <inheritdoc/>
    public AnchorMarks? Anchors => _preview is LinkObject link ? AnchorMarks.Around(_session.Board.Objects, link, _session.Viewport.View.Scale, LineEnd.Start, LineEnd.End) : null;

    private bool IsLink => LinkObject.IsLinkKind(_kind);

    /// <inheritdoc/>
    public void Move(PointerInput input)
    {
        _isDragged |= HasTravelled(input);
        var (end, attachment) = PlaceFor(input, _startAttachment);
        var held = input.Modifiers.HasFlag(Modifiers.Shift) && _startAttachment is null && attachment is null;
        _preview = Spanning(held ? Constrained(end) : end, attachment);
    }

    /// <inheritdoc/>
    public void Release(PointerInput input)
    {
        if (IsStartingClickByClick && HasTravelled(input) == false)
        {
            _session.Drawing.Start(_kind, _appearance, _start, _startAttachment, input);
        }
        else if (IsLongEnough(GeometryMath.Hypot(_preview.X2 - _preview.X1, _preview.Y2 - _preview.Y1), _session.Viewport.View.Scale)
            && (_startAttachment is null || HasTravelled(input)))
        {
            _session.Board.Add(_preview);
        }
    }

    /// <inheritdoc/>
    public void Cancel()
    {
    }

    /// <summary>Whether a length on the board is longer on the screen than <see cref="MinScreenLength"/>.</summary>
    /// <param name="length">The length, on the board.</param>
    /// <param name="zoom">The view's zoom.</param>
    /// <returns>True when it is long enough to keep.</returns>
    internal static bool IsLongEnough(float length, float zoom) => length * zoom > MinScreenLength;

    /// <summary>Where a press or move puts a corner or an end; only the end of a line or arrow attaches.</summary>
    private ((float X, float Y) Point, Attachment? Attachment) PlaceFor(PointerInput input, Attachment? taken) =>
        IsLink ? EndPlacement.Attaching(_session, input, taken) : (EndPlacement.Free(_session, input), null);

    /// <summary>A start that jumped onto an anchor is away from the pointer, so the pointer itself has to have moved.</summary>
    private bool HasTravelled(PointerInput release) =>
        GeometryMath.Hypot(release.Position.X - _pressedAt.X, release.Position.Y - _pressedAt.Y) > MinScreenLength;

    private (float X, float Y) Constrained((float X, float Y) end)
    {
        if (IsLink)
        {
            return AngleConstraint.Apply(_start, end);
        }

        float acrossX = end.X - _start.X, acrossY = end.Y - _start.Y;
        var side = MathF.Max(MathF.Abs(acrossX), MathF.Abs(acrossY));
        return (_start.X + (acrossX < 0 ? -side : side), _start.Y + (acrossY < 0 ? -side : side));
    }

    private SpanObject Spanning((float X, float Y) end, Attachment? attachment)
    {
        var spanned = SpanObject.Of(_kind, new ShapeCorners(_start.X, _start.Y, end.X, end.Y), _appearance);
        return spanned is LinkObject link ? link.WithAttachments(new EndAttachments(_startAttachment, attachment)) : spanned;
    }
}
