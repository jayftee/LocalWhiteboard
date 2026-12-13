using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// A multi-line or multi-arrow: straight segments from its first end, through the nodes between, to its second. Every node
/// is a position on the board and there is no angle of its own (ADR 0012). It is never filled.
/// </summary>
public sealed class MultiLineObject : SpanObject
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

    /// <summary>Whether the kind is a multi-line or multi-arrow.</summary>
    /// <param name="kind">The kind of shape.</param>
    /// <returns>True for a multi-line or multi-arrow.</returns>
    public static bool IsMultiLineKind(ShapeKind kind) => kind is ShapeKind.MultiLine or ShapeKind.MultiArrow;

    /// <inheritdoc/>
    public override bool HitTest((float X, float Y) point, float tolerance)
    {
        var radius = (Width / 2) + tolerance;
        for (var index = 1; index < _nodes.Length; index++)
        {
            if (GeometryMath.DistanceToSegment(point, _nodes[index - 1], _nodes[index]) <= radius)
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc/>
    public override BoardObject Transformed(Affine transform, Guid? newId = null) =>
        Mapped(node => (transform.MapX(node.X), transform.MapY(node.Y)), newId ?? Id);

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
        new MultiLineObject(Kind, corners, _nodes[1..^1], appearance, id);

    private MultiLineObject Mapped(Func<(float X, float Y), (float X, float Y)> map, Guid id)
    {
        (float X, float Y)[] movedNodes = [.. _nodes.Select(map)];
        var ends = new ShapeCorners(movedNodes[0].X, movedNodes[0].Y, movedNodes[^1].X, movedNodes[^1].Y);
        return new MultiLineObject(Kind, ends, movedNodes[1..^1], Appearance, id);
    }
}
