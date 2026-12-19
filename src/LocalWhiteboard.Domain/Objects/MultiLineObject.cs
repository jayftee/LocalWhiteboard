using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// A multi-line or multi-arrow: straight segments from its first end, through the nodes between, to its second. Every node
/// is a position on the board and there is no angle of its own (ADR 0012). It is never filled.
/// </summary>
public sealed class MultiLineObject : LinkObject
{
    private readonly (float X, float Y)[] _nodes;
    private readonly Bounds _frame;

    /// <summary>Initializes a new instance of the <see cref="MultiLineObject"/> class.</summary>
    /// <param name="kind">Multi-line or multi-arrow.</param>
    /// <param name="ends">Its two ends.</param>
    /// <param name="betweenNodes">The nodes between the ends, in order.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <exception cref="ArgumentException">The kind is not a multi-line or multi-arrow.</exception>
    public MultiLineObject(ShapeKind kind, ShapeCorners ends, IReadOnlyList<(float X, float Y)> betweenNodes, ShapeAppearance appearance, Guid? id = null)
        : base(kind, ends, appearance with { Fill = false }, id, 0f)
    {
        ArgumentNullException.ThrowIfNull(betweenNodes);
        if (IsMultiLineKind(kind) == false)
        {
            throw new ArgumentException("Only a multi-line or multi-arrow has nodes.", nameof(kind));
        }

        _nodes = [(ends.X1, ends.Y1), .. betweenNodes, (ends.X2, ends.Y2)];
        _frame = GeometryMath.BoundsOfPoints(_nodes);
    }

    /// <summary>Gets every node in order along the path, the two ends included.</summary>
    public IReadOnlyList<(float X, float Y)> Nodes => _nodes;

    /// <summary>Gets the smallest upright box around every node.</summary>
    public override Bounds Frame => _frame;

    /// <summary>Gets how long the path is, over all its segments.</summary>
    public float PathLength
    {
        get
        {
            var length = 0f;
            for (var index = 1; index < _nodes.Length; index++)
            {
                length += GeometryMath.Hypot(_nodes[index].X - _nodes[index - 1].X, _nodes[index].Y - _nodes[index - 1].Y);
            }

            return length;
        }
    }

    /// <summary>Gets how long a multi-arrow's head is: four line widths, but at least 14.</summary>
    public float ArrowHeadLength => HeadLengthFor(Width);

    /// <summary>Gets the way a multi-arrow's head points: along its last segment that has a length. Null when there is no head.</summary>
    public float? HeadDirection
    {
        get
        {
            if (Kind != ShapeKind.MultiArrow)
            {
                return null;
            }

            var (tipX, tipY) = _nodes[^1];
            for (var index = _nodes.Length - 2; index >= 0; index--)
            {
                var (fromX, fromY) = _nodes[index];
                if (fromX != tipX || fromY != tipY)
                {
                    return MathF.Atan2(tipY - fromY, tipX - fromX);
                }
            }

            return null;
        }
    }

    /// <inheritdoc/>
    public override float Reach => base.Reach + (Kind == ShapeKind.MultiArrow ? ArrowHeadLength : 0f);

    /// <summary>Gets a value indicating whether it can be rotated alone: it cannot, as its nodes set its path.</summary>
    public override bool RotatesAlone => false;

    /// <inheritdoc/>
    protected override bool KeepsFlatness => true;

    private IEnumerable<((float X, float Y) Start, (float X, float Y) End)> Segments => _nodes.Zip(_nodes.Skip(1));

    /// <summary>Whether the kind is a multi-line or multi-arrow.</summary>
    /// <param name="kind">The kind of shape.</param>
    /// <returns>True for a multi-line or multi-arrow.</returns>
    public static bool IsMultiLineKind(ShapeKind kind) => kind is ShapeKind.MultiLine or ShapeKind.MultiArrow;

    /// <inheritdoc/>
    public override (float X, float Y) PositionOf(LineEnd which) => which == LineEnd.Start ? _nodes[0] : _nodes[^1];

    /// <inheritdoc/>
    public override MultiLineObject WithEnd(LineEnd which, (float X, float Y) position) =>
        WithNodeMoved(which == LineEnd.Start ? 0 : _nodes.Length - 1, position);

    /// <inheritdoc/>
    public override MultiLineObject WithAttachments(EndAttachments attachments) => new(Kind, Corners, _nodes[1..^1], Appearance, Id) { Attachments = attachments };

    /// <inheritdoc/>
    public override bool HitTest((float X, float Y) point, float tolerance) => SegmentAt(point, tolerance) is not null;

    /// <summary>Whether a marquee reaches the drawn path; the empty part of the frame does not count.</summary>
    /// <param name="marquee">The marquee, on the board.</param>
    /// <returns>True when a segment, at its line width, is in the marquee.</returns>
    public override bool IsTouchedBy(Bounds marquee)
    {
        var half = Width / 2;
        var widened = new Bounds(marquee.X - half, marquee.Y - half, marquee.Width + Width, marquee.Height + Width);
        return Segments.Any(segment => GeometryMath.SegmentTouches(segment.Start, segment.End, widened));
    }

    /// <summary>Whether a lasso reaches the path: some part of a segment is inside the loop.</summary>
    /// <param name="lassoPoints">The loop's points in order.</param>
    /// <returns>True when some of the path is inside the loop.</returns>
    public override bool IsCaughtBy(IReadOnlyList<(float X, float Y)> lassoPoints)
    {
        ArgumentNullException.ThrowIfNull(lassoPoints);
        return Segments.Any(segment => GeometryMath.SegmentEnters(segment.Start, segment.End, lassoPoints));
    }

    /// <summary>The segment under a point, or null; the nearest one wins.</summary>
    /// <param name="point">The point on the board.</param>
    /// <param name="tolerance">How far off the drawn line the point may be and still count.</param>
    /// <returns>The index in <see cref="Nodes"/> of the node the segment ends at, or null.</returns>
    public int? SegmentAt((float X, float Y) point, float tolerance)
    {
        int? nearest = null;
        var nearestDistance = (Width / 2) + tolerance;
        for (var index = 1; index < _nodes.Length; index++)
        {
            var distance = GeometryMath.DistanceToSegment(point, _nodes[index - 1], _nodes[index]);
            if (distance <= nearestDistance)
            {
                nearest = index;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    /// <summary>A copy with a node added within a segment, splitting it in two.</summary>
    /// <param name="segment">The segment, as <see cref="SegmentAt"/> numbers it.</param>
    /// <param name="position">Where the node goes, on the board.</param>
    /// <returns>The copy.</returns>
    public MultiLineObject WithNodeAdded(int segment, (float X, float Y) position)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(segment, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(segment, _nodes.Length);
        return Through([.. _nodes[..segment], position, .. _nodes[segment..]], Id);
    }

    /// <summary>Whether a node is one of those between the two ends.</summary>
    /// <param name="node">The index of the node in <see cref="Nodes"/>.</param>
    /// <returns>True when it is neither end.</returns>
    public bool IsBetweenEnds(int node) => node > 0 && node < _nodes.Length - 1;

    /// <summary>A copy without one of the nodes between the ends, its two neighbours joined by one segment.</summary>
    /// <param name="node">The index of the node in <see cref="Nodes"/>; an end cannot be removed.</param>
    /// <returns>The copy.</returns>
    public MultiLineObject WithNodeRemoved(int node)
    {
        if (IsBetweenEnds(node) == false)
        {
            throw new ArgumentOutOfRangeException(nameof(node), node, "Only a node between the ends can be removed.");
        }

        return Through([.. _nodes[..node], .. _nodes[(node + 1)..]], Id);
    }

    /// <summary>A copy with one node moved; every other stays.</summary>
    /// <param name="node">The index of the node in <see cref="Nodes"/>, an end included.</param>
    /// <param name="position">Where it goes, on the board.</param>
    /// <returns>The copy.</returns>
    public MultiLineObject WithNodeMoved(int node, (float X, float Y) position)
    {
        (float X, float Y)[] movedNodes = [.. _nodes];
        movedNodes[node] = position;
        return Through(movedNodes, Id);
    }

    /// <inheritdoc/>
    public override BoardObject Transformed(Affine transform, Guid? newId = null) =>
        Kept(Mapped(node => (transform.MapX(node.X), transform.MapY(node.Y)), newId ?? Id), newId);

    /// <inheritdoc/>
    public override BoardObject Rotated((float X, float Y) pivot, float radians) =>
        Mapped(node => GeometryMath.Rotate(node, pivot, radians), Id);

    /// <inheritdoc/>
    public override BoardObject WithFill() => this;

    /// <inheritdoc/>
    public override BoardObject WithoutFill() => this;

    /// <inheritdoc/>
    protected override BoardObject Placed((float X, float Y) shift, float angle) =>
        Mapped(node => (node.X + shift.X, node.Y + shift.Y), Id);

    /// <inheritdoc/>
    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept)
    {
        float scaleX = _frame.Width > 0 ? size.Width / _frame.Width : 1f, scaleY = _frame.Height > 0 ? size.Height / _frame.Height : 1f;
        var (oldX, oldY) = Middle;
        return Mapped(node => (middle.X + ((node.X - oldX) * scaleX), middle.Y + ((node.Y - oldY) * scaleY)), Id);
    }

    /// <inheritdoc/>
    private protected override SpanObject Remade(ShapeCorners corners, ShapeAppearance appearance, Guid id, float angle) =>
        new MultiLineObject(Kind, corners, _nodes[1..^1], appearance, id) { Attachments = Attachments };

    private MultiLineObject Mapped(Func<(float X, float Y), (float X, float Y)> map, Guid id) => Through([.. _nodes.Select(map)], id);

    private MultiLineObject Through((float X, float Y)[] nodes, Guid id)
    {
        var ends = new ShapeCorners(nodes[0].X, nodes[0].Y, nodes[^1].X, nodes[^1].Y);
        return new MultiLineObject(Kind, ends, nodes[1..^1], Appearance, id) { Attachments = Attachments };
    }
}
