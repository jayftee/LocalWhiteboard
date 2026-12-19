using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// A straight line or arrow between two ends. A rotated one is stored straight: horizontal through its middle, with the
/// angle carrying its direction (ADR 0007).
/// </summary>
public sealed class LineObject : LinkObject
{
    /// <summary>Initializes a new instance of the <see cref="LineObject"/> class.</summary>
    /// <param name="kind">Line or arrow.</param>
    /// <param name="ends">Its two ends.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    /// <exception cref="ArgumentException">The kind is a closed shape.</exception>
    public LineObject(ShapeKind kind, ShapeCorners ends, ShapeAppearance appearance, Guid? id = null, float angle = 0f)
        : base(kind, ends, appearance, id, angle)
    {
        if (IsLineKind(kind) == false)
        {
            throw new ArgumentException("A closed shape is a ShapeObject.", nameof(kind));
        }
    }

    /// <summary>Gets how long an arrow's head is: four line widths, but at least 14.</summary>
    public float ArrowHeadLength => HeadLengthFor(Width);

    /// <inheritdoc/>
    public override float Reach => base.Reach + (Kind == ShapeKind.Arrow ? ArrowHeadLength : 0f);

    /// <summary>Gets a value indicating whether it can be rotated alone: it cannot, as its ends set its direction.</summary>
    public override bool RotatesAlone => false;

    /// <inheritdoc/>
    protected override bool KeepsFlatness => true;

    /// <summary>The two ends where they appear on the board.</summary>
    /// <returns>The first and second ends.</returns>
    public ((float X, float Y) Start, (float X, float Y) End) Ends()
    {
        var middle = Middle;
        return (GeometryMath.Rotate((X1, Y1), middle, Angle), GeometryMath.Rotate((X2, Y2), middle, Angle));
    }

    /// <inheritdoc/>
    public override (float X, float Y) PositionOf(LineEnd which)
    {
        var (start, end) = Ends();
        return which == LineEnd.Start ? start : end;
    }

    /// <inheritdoc/>
    /// <remarks>The copy has no angle of its own, as a line is drawn.</remarks>
    public override LineObject WithEnd(LineEnd which, (float X, float Y) position)
    {
        var (start, end) = Ends();
        (start, end) = which == LineEnd.Start ? (position, end) : (start, position);
        return new LineObject(Kind, new ShapeCorners(start.X, start.Y, end.X, end.Y), Appearance, Id) { Attachments = Attachments };
    }

    /// <inheritdoc/>
    public override LineObject WithAttachments(EndAttachments attachments) => new(Kind, Corners, Appearance, Id, Angle) { Attachments = attachments };

    /// <inheritdoc/>
    public override bool HitTest((float X, float Y) point, float tolerance) =>
        GeometryMath.DistanceToSegment(Unrotated(point), (X1, Y1), (X2, Y2)) <= (Width / 2) + tolerance;

    /// <inheritdoc/>
    public override BoardObject Rotated((float X, float Y) pivot, float radians)
    {
        var (start, end) = Ends();
        return Straight(GeometryMath.Rotate(start, pivot, radians), GeometryMath.Rotate(end, pivot, radians));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// A line or arrow, which is judged by its direction, ends up pointing right: horizontal through its middle, or through
    /// its attached end, which stays where it is. One attached at both ends is left as it is.
    /// </remarks>
    public override BoardObject Upright()
    {
        if (IsAttachedAtBothEnds)
        {
            return this;
        }

        var (start, end) = Ends();
        var length = GeometryMath.Hypot(X2 - X1, Y2 - Y1);
        var (middleX, middleY) = Middle;
        (float X, float Y) left = From is not null ? start : To is not null ? (end.X - length, end.Y) : (middleX - (length / 2), middleY);
        return new LineObject(Kind, new ShapeCorners(left.X, left.Y, left.X + length, left.Y), Appearance, Id) { Attachments = Attachments };
    }

    /// <summary>Whether the kind is a line or arrow.</summary>
    /// <param name="kind">The kind of shape.</param>
    /// <returns>True for a line or arrow.</returns>
    internal static bool IsLineKind(ShapeKind kind) => kind is ShapeKind.Line or ShapeKind.Arrow;

    /// <inheritdoc/>
    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept)
    {
        var frame = Frame;
        float scaleX = frame.Width > 0 ? size.Width / frame.Width : 1f, scaleY = frame.Height > 0 ? size.Height / frame.Height : 1f;
        var (oldX, oldY) = Middle;
        var ends = new ShapeCorners(
            middle.X + ((X1 - oldX) * scaleX),
            middle.Y + ((Y1 - oldY) * scaleY),
            middle.X + ((X2 - oldX) * scaleX),
            middle.Y + ((Y2 - oldY) * scaleY));
        return Remade(ends, Appearance, Id, Angle);
    }

    /// <inheritdoc/>
    private protected override SpanObject Remade(ShapeCorners corners, ShapeAppearance appearance, Guid id, float angle) =>
        new LineObject(Kind, corners, appearance, id, angle) { Attachments = Attachments };

    private LineObject Straight((float X, float Y) start, (float X, float Y) end)
    {
        float middleX = (start.X + end.X) / 2, middleY = (start.Y + end.Y) / 2;
        var length = GeometryMath.Hypot(end.X - start.X, end.Y - start.Y);
        var direction = length == 0f ? 0f : MathF.Atan2(end.Y - start.Y, end.X - start.X);
        return new LineObject(Kind, new ShapeCorners(middleX - (length / 2), middleY, middleX + (length / 2), middleY), Appearance, Id, direction) { Attachments = Attachments };
    }
}
