using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// A shape spanned by two points: the corners of a closed shape (<see cref="ShapeObject"/>), the ends of a line or arrow
/// (<see cref="LineObject"/>), or the ends of a multi-line or multi-arrow (<see cref="MultiLineObject"/>). It is rotated
/// about the middle of its frame (ADR 0007), except a multi-line, which has no angle (ADR 0012).
/// </summary>
public abstract class SpanObject : BoardObject
{
    private readonly float _angle;

    /// <summary>Initializes a new instance of the <see cref="SpanObject"/> class.</summary>
    /// <param name="kind">The kind of shape.</param>
    /// <param name="corners">Its two corners, or its two ends.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    private protected SpanObject(ShapeKind kind, ShapeCorners corners, ShapeAppearance appearance, Guid? id, float angle)
        : base(id)
    {
        Kind = kind;
        Corners = corners;
        Appearance = appearance;
        _angle = GeometryMath.NormalizeAngle(angle);
    }

    /// <summary>Gets the kind of shape.</summary>
    public ShapeKind Kind { get; }

    /// <summary>Gets its two corners, or its two ends, before rotating.</summary>
    public ShapeCorners Corners { get; }

    /// <summary>Gets how it looks.</summary>
    public ShapeAppearance Appearance { get; }

    /// <summary>Gets the first corner's x.</summary>
    public float X1 => Corners.X1;

    /// <summary>Gets the first corner's y.</summary>
    public float Y1 => Corners.Y1;

    /// <summary>Gets the second corner's x.</summary>
    public float X2 => Corners.X2;

    /// <summary>Gets the second corner's y.</summary>
    public float Y2 => Corners.Y2;

    /// <summary>Gets its colour.</summary>
    public Rgb Color => Appearance.Color;

    /// <summary>Gets its line width.</summary>
    public float Width => Appearance.Width;

    /// <summary>Gets a value indicating whether its inside is filled.</summary>
    public bool Fill => Appearance.Fill;

    /// <inheritdoc/>
    public override float Angle => _angle;

    /// <summary>Gets the frame the two corners span, before rotating and without the line width.</summary>
    public override Bounds Frame => new(MathF.Min(X1, X2), MathF.Min(Y1, Y2), MathF.Abs(X2 - X1), MathF.Abs(Y2 - Y1));

    /// <inheritdoc/>
    public override float Reach => Width / 2;

    /// <inheritdoc/>
    public override Rgb? PrimaryColor => Color;

    /// <summary>A shape of the type its kind calls for.</summary>
    /// <param name="kind">The kind of shape.</param>
    /// <param name="corners">Its two corners, or its two ends.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    /// <returns>
    /// A <see cref="LineObject"/> for a line or arrow, a <see cref="MultiLineObject"/> of one segment, which has no angle,
    /// for a multi-line or multi-arrow, otherwise a <see cref="ShapeObject"/>.
    /// </returns>
    public static SpanObject Of(ShapeKind kind, ShapeCorners corners, ShapeAppearance appearance, Guid? id = null, float angle = 0f)
    {
        if (MultiLineObject.IsMultiLineKind(kind))
        {
            return new MultiLineObject(kind, corners, [], appearance, id);
        }

        return LineObject.IsLineKind(kind) ? new LineObject(kind, corners, appearance, id, angle) : new ShapeObject(kind, corners, appearance, id, angle);
    }

    /// <inheritdoc/>
    public override BoardObject Transformed(Affine transform, Guid? newId = null)
    {
        if (_angle == 0f)
        {
            return Kept(Remade(new ShapeCorners(transform.MapX(X1), transform.MapY(Y1), transform.MapX(X2), transform.MapY(Y2)), Appearance, newId ?? Id, 0f), newId);
        }

        var (middleX, middleY) = Middle;
        var newX = transform.MapX(middleX);
        var newY = transform.MapY(middleY);
        var scale = (transform.ScaleX + transform.ScaleY) / 2;
        float halfWidth = MathF.Abs(X2 - X1) / 2 * scale, halfHeight = MathF.Abs(Y2 - Y1) / 2 * scale;
        return Kept(Remade(Spanned((newX, newY), (halfWidth, halfHeight)), Appearance, newId ?? Id, _angle), newId);
    }

    /// <inheritdoc/>
    public override BoardObject WithColor(Rgb color) => Remade(Corners, Appearance with { Color = color }, Id, _angle);

    /// <inheritdoc/>
    public override BoardObject WithStrokeWidth(float sliderValue) => Remade(Corners, Appearance with { Width = sliderValue }, Id, _angle);

    /// <inheritdoc/>
    public override BoardObject WithFill() => Remade(Corners, Appearance with { Fill = true }, Id, _angle);

    /// <inheritdoc/>
    public override BoardObject WithoutFill() => Remade(Corners, Appearance with { Fill = false }, Id, _angle);

    /// <inheritdoc/>
    protected override BoardObject Placed((float X, float Y) shift, float angle) =>
        Remade(new ShapeCorners(X1 + shift.X, Y1 + shift.Y, X2 + shift.X, Y2 + shift.Y), Appearance, Id, angle);

    /// <summary>How long the head of an arrow of this line width is: four line widths, but at least 14.</summary>
    /// <param name="width">The line width.</param>
    /// <returns>The length.</returns>
    private protected static float HeadLengthFor(float width) => MathF.Max(14f, width * 4f);

    /// <summary>The copy a transform made; one with a new id, an independent duplicate, has its ends free.</summary>
    /// <param name="transformed">The transformed copy.</param>
    /// <param name="newId">The id given for a duplicate, or null.</param>
    /// <returns>The copy.</returns>
    private protected static BoardObject Kept(SpanObject transformed, Guid? newId) =>
        newId is not null && transformed is LinkObject link ? link.WithAttachments(default) : transformed;

    /// <summary>A shape of the same type and kind with these values.</summary>
    /// <param name="corners">Its two corners, or its two ends.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">Its id.</param>
    /// <param name="angle">Its angle.</param>
    /// <returns>The shape.</returns>
    private protected abstract SpanObject Remade(ShapeCorners corners, ShapeAppearance appearance, Guid id, float angle);

    /// <summary>Corners with the given middle and half size, kept in the order these ones were dragged.</summary>
    /// <param name="middle">The middle of the corners.</param>
    /// <param name="half">Half the width and height between them.</param>
    /// <returns>The corners.</returns>
    private protected ShapeCorners Spanned((float X, float Y) middle, (float Width, float Height) half)
    {
        float signX = X2 >= X1 ? 1 : -1, signY = Y2 >= Y1 ? 1 : -1;
        return new ShapeCorners(middle.X - (signX * half.Width), middle.Y - (signY * half.Height), middle.X + (signX * half.Width), middle.Y + (signY * half.Height));
    }

    /// <summary>A board point as the unrotated shape sees it.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The point, rotated back by the angle.</returns>
    private protected (float X, float Y) Unrotated((float X, float Y) point) => _angle == 0f ? point : GeometryMath.Rotate(point, Middle, -_angle);
}
