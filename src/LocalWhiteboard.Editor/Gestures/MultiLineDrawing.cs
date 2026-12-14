using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Viewing;

namespace LocalWhiteboard.Editor.Gestures;

/// <summary>
/// The multi-line or multi-arrow being drawn click by click. It lasts over several gestures, and nothing is on the board
/// until it is finished.
/// </summary>
internal sealed class MultiLineDrawing
{
    /// <summary>
    /// How far apart, on the screen, the two clicks of a double-click or double-tap may be for the second to count as the
    /// same node.
    /// </summary>
    private const float DoubleClickPixels = 12f;

    /// <summary>The start, the most nodes between the ends, and the end.</summary>
    private const int MostNodes = BoardLimits.MaxNodesBetweenEnds + 2;

    private readonly EditorSession _session;
    private readonly List<(float X, float Y)> _nodes = [];
    private ShapeKind _kind;
    private ShapeAppearance _appearance;
    private Attachment? _from;
    private PointerInput? _pointer;
    private (float X, float Y)? _lastClick;
    private bool _lastClickMayBeASecondTap;

    /// <summary>Initializes a new instance of the <see cref="MultiLineDrawing"/> class, with no line under way.</summary>
    /// <param name="session">The session to draw in.</param>
    public MultiLineDrawing(EditorSession session) => _session = session;

    /// <summary>Gets a value indicating whether a start has been placed and the line not yet finished or dropped.</summary>
    public bool IsUnderWay => _nodes.Count > 0;

    /// <summary>Gets a value indicating whether a line is under way with no node placed after its start.</summary>
    public bool HasOnlyTheStart => _nodes.Count == 1;

    /// <summary>
    /// Gets the line so far, its last segment reaching the pointer while that is over the canvas, or null when none is under
    /// way.
    /// </summary>
    public MultiLineObject? Preview
    {
        get
        {
            if (IsUnderWay == false)
            {
                return null;
            }

            if (_pointer is { } pointer)
            {
                var (end, attachment) = Next(pointer);
                return Through([.. _nodes, end], attachment);
            }

            return Through(_nodes.Count > 1 ? _nodes : [_nodes[0], _nodes[0]], to: null);
        }
    }

    /// <summary>Gets the anchors to show around the pointer, where the next node would go, or null.</summary>
    public AnchorMarks? Anchors => _pointer is not null && Preview is { } preview
        ? AnchorMarks.Around(_session.Board.Objects, preview, _session.Viewport.View.Scale, LineEnd.End)
        : null;

    /// <summary>Places the start. The selection is cleared, so that no key acts on anything but the line.</summary>
    /// <param name="kind">Multi-line or multi-arrow.</param>
    /// <param name="appearance">How the line looks.</param>
    /// <param name="start">Where it starts, on the board.</param>
    /// <param name="from">The anchor it starts on, or null.</param>
    /// <param name="click">The release of the click that placed it.</param>
    public void Start(ShapeKind kind, ShapeAppearance appearance, (float X, float Y) start, Attachment? from, PointerInput click)
    {
        _kind = kind;
        _appearance = appearance;
        _from = from;
        _nodes.Clear();
        _nodes.Add(start);
        _pointer = click;
        _lastClick = _session.Viewport.ToBoard(click.Position);
        _lastClickMayBeASecondTap = false;
        _session.Commands.ClearSelection();
    }

    /// <summary>The pointer moved: the last segment follows it.</summary>
    /// <param name="input">Where it is now.</param>
    public void PointAt(PointerInput input) => _pointer = input;

    /// <summary>The pointer left the canvas: the line shows only the nodes placed.</summary>
    public void PointerLeft() => _pointer = null;

    /// <summary>
    /// A click places the next node, and one on an anchor ends the line there. A click where the last one was, or on the
    /// last node, adds nothing. A line that is full refuses it, and says so.
    /// </summary>
    /// <param name="click">The release of the click.</param>
    public void Click(PointerInput click)
    {
        if (IsUnderWay == false)
        {
            return;
        }

        _lastClickMayBeASecondTap = false;
        var pressed = _session.Viewport.ToBoard(click.Position);
        var (point, attachment) = Next(click);
        if ((_lastClick is { } last && IsWithin(last, pressed, ShapeGesture.MinScreenLength))
            || IsWithin(_nodes[^1], point, ShapeGesture.MinScreenLength))
        {
            return;
        }

        if (_nodes.Count >= MostNodes)
        {
            _session.Notifier.Notify(BoardLimits.TooManyNodes, NoticeSeverity.Warning);
            return;
        }

        _lastClickMayBeASecondTap = _lastClick is { } previous && IsWithin(previous, pressed, DoubleClickPixels);
        _lastClick = pressed;
        _nodes.Add(point);
        if (attachment is not null)
        {
            Finish(attachment);
        }
    }

    /// <summary>
    /// The second click of a double-click adds no node. Where it has already placed one, just beside the one the first click
    /// placed, that one is taken out.
    /// </summary>
    public void TakeOutASecondTap()
    {
        if (_lastClickMayBeASecondTap)
        {
            TakeBack();
        }
    }

    /// <summary>Backspace: takes back the last node of the line under way, and with none under way does something else.</summary>
    /// <param name="otherwise">What to do when no line is under way.</param>
    public void TakeBackOr(Action otherwise)
    {
        if (IsUnderWay)
        {
            TakeBack();
        }
        else
        {
            otherwise();
        }
    }

    /// <summary>Takes back the last node placed; taking back the start drops the line.</summary>
    public void TakeBack()
    {
        _nodes.RemoveAt(_nodes.Count - 1);
        _lastClick = null;
        _lastClickMayBeASecondTap = false;
        _session.DrawingChanged();
    }

    /// <summary>Drops the line, leaving the board as it was.</summary>
    public void Drop()
    {
        if (IsUnderWay)
        {
            _nodes.Clear();
            _session.DrawingChanged();
        }
    }

    /// <summary>
    /// Ends the line at the last node placed, if one is under way, and adds it to the board when it is long enough to keep.
    /// </summary>
    public void Finish() => Finish(to: null);

    private void Finish(Attachment? to)
    {
        if (IsUnderWay == false)
        {
            return;
        }

        var line = _nodes.Count > 1 ? Through(_nodes, to) : null;
        Drop();
        if (line is not null && ShapeGesture.IsLongEnough(line.PathLength, _session.Viewport.View.Scale))
        {
            _session.Board.Add(line);
        }
    }

    private bool IsWithin((float X, float Y) from, (float X, float Y) to, float screenPixels) =>
        GeometryMath.Hypot(to.X - from.X, to.Y - from.Y) * _session.Viewport.View.Scale <= screenPixels;

    /// <summary>Where the next node goes for a pointer there; Shift holds its segment unless it is on an anchor.</summary>
    private ((float X, float Y) Point, Attachment? Attachment) Next(PointerInput input)
    {
        var (point, attachment) = EndPlacement.Attaching(_session, input, _from);
        var held = input.Modifiers.HasFlag(Modifiers.Shift) && attachment is null;
        return (held ? AngleConstraint.Apply(_nodes[^1], point) : point, attachment);
    }

    private MultiLineObject Through(List<(float X, float Y)> nodes, Attachment? to)
    {
        var ends = new ShapeCorners(nodes[0].X, nodes[0].Y, nodes[^1].X, nodes[^1].Y);
        return new MultiLineObject(_kind, ends, [.. nodes.Skip(1).SkipLast(1)], _appearance) { Attachments = new EndAttachments(_from, to) };
    }
}
