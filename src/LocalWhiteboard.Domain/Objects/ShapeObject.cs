using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// A shape spanned by two corners (or two ends, for a line or arrow), rotated about the middle of its frame. A rotated line is
/// stored straight: horizontal through its middle, with the angle carrying its direction (ADR 0007).
/// </summary>
public sealed class ShapeObject : BoardObject
{
    private const float MinEllipseRadius = 0.01f;
    private readonly float _angle;

    /// <summary>Initializes a new instance of the <see cref="ShapeObject"/> class.</summary>
    /// <param name="kind">The kind of shape.</param>
    /// <param name="corners">Its two corners, or its two ends.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    public ShapeObject(ShapeKind kind, ShapeCorners corners, ShapeAppearance appearance, Guid? id = null, float angle = 0f)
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

    /// <summary>Gets a value indicating whether the shape is a line or an arrow.</summary>
    public bool IsLinear => Kind is ShapeKind.Line or ShapeKind.Arrow;

    /// <summary>Gets how long an arrow's head is: four line widths, but at least 14.</summary>
    public float ArrowHeadLength => MathF.Max(14f, Width * 4f);

    /// <summary>Gets the frame the two corners span, before rotating and without the line width.</summary>
    public override Bounds Frame => new(MathF.Min(X1, X2), MathF.Min(Y1, Y2), MathF.Abs(X2 - X1), MathF.Abs(Y2 - Y1));

    /// <inheritdoc/>
    public override float Reach => (Width / 2) + (Kind == ShapeKind.Arrow ? ArrowHeadLength : 0f);

    /// <inheritdoc/>
    public override Rgb? PrimaryColor => Color;

    /// <inheritdoc/>
    protected override bool KeepsFlatness => IsLinear;

    /// <summary>The two ends of a line or arrow where they appear on the board.</summary>
    /// <returns>The first and second ends.</returns>
    public ((float X, float Y) Start, (float X, float Y) End) Ends()
    {
        var middle = Middle;
        return (GeometryMath.Rotate((X1, Y1), middle, _angle), GeometryMath.Rotate((X2, Y2), middle, _angle));
    }

    /// <summary>The corners of a rectangle, triangle or diamond, before rotating.</summary>
    /// <returns>The corners in order around the shape.</returns>
    public IReadOnlyList<(float X, float Y)> Vertices()
    {
        var box = Frame;
        return Kind switch
        {
            ShapeKind.Triangle => [(box.X + (box.Width / 2), box.Y), (box.Right, box.Bottom), (box.X, box.Bottom)],
            ShapeKind.Diamond => [(box.X + (box.Width / 2), box.Y), (box.Right, box.Y + (box.Height / 2)), (box.X + (box.Width / 2), box.Bottom), (box.X, box.Y + (box.Height / 2))],
            _ => [(box.X, box.Y), (box.Right, box.Y), (box.Right, box.Bottom), (box.X, box.Bottom)],
        };
    }

    /// <inheritdoc/>
    public override bool HitTest((float X, float Y) point, float tolerance)
    {
        var hitDistance = (Width / 2) + tolerance;
        var frame = Frame;
        if (_angle != 0f)
        {
            point = GeometryMath.Rotate(point, frame.Middle, -_angle);
        }

        return Kind switch
        {
            ShapeKind.Line or ShapeKind.Arrow => GeometryMath.DistanceToSegment(point, (X1, Y1), (X2, Y2)) <= hitDistance,
            ShapeKind.Ellipse => HitsEllipse(point, frame, hitDistance),
            _ => HitsPolygon(point, hitDistance),
        };
    }

    /// <inheritdoc/>
    public override BoardObject Transformed(Affine transform, Guid? newId = null)
    {
        if (_angle == 0f)
        {
            return new ShapeObject(Kind, new ShapeCorners(transform.MapX(X1), transform.MapY(Y1), transform.MapX(X2), transform.MapY(Y2)), Appearance, newId ?? Id);
        }

        var (middleX, middleY) = Middle;
        var newX = transform.MapX(middleX);
        var newY = transform.MapY(middleY);
        var scale = (transform.ScaleX + transform.ScaleY) / 2;
        float halfWidth = MathF.Abs(X2 - X1) / 2 * scale, halfHeight = MathF.Abs(Y2 - Y1) / 2 * scale;
        return new ShapeObject(Kind, Spanned((newX, newY), (halfWidth, halfHeight)), Appearance, newId ?? Id, _angle);
    }

    /// <inheritdoc/>
    public override BoardObject Rotated((float X, float Y) pivot, float radians)
    {
        if (IsLinear)
        {
            var (start, end) = Ends();
            return Straight(GeometryMath.Rotate(start, pivot, radians), GeometryMath.Rotate(end, pivot, radians));
        }

        return base.Rotated(pivot, radians);
    }

    /// <inheritdoc/>
    /// <remarks>A line or arrow, which is judged by its direction, ends up pointing right, horizontal through its middle.</remarks>
    public override BoardObject Upright()
    {
        if (IsLinear is false)
        {
            return base.Upright();
        }

        var (middleX, middleY) = Middle;
        var halfLength = GeometryMath.Hypot(X2 - X1, Y2 - Y1) / 2;
        return new ShapeObject(Kind, new ShapeCorners(middleX - halfLength, middleY, middleX + halfLength, middleY), Appearance, Id);
    }

    /// <inheritdoc/>
    public override BoardObject WithColor(Rgb color) => new ShapeObject(Kind, Corners, Appearance with { Color = color }, Id, _angle);

    /// <inheritdoc/>
    public override BoardObject WithStrokeWidth(float sliderValue) => new ShapeObject(Kind, Corners, Appearance with { Width = sliderValue }, Id, _angle);

    /// <inheritdoc/>
    public override BoardObject WithFill() => new ShapeObject(Kind, Corners, Appearance with { Fill = true }, Id, _angle);

    /// <inheritdoc/>
    public override BoardObject WithoutFill() => new ShapeObject(Kind, Corners, Appearance with { Fill = false }, Id, _angle);

    /// <inheritdoc/>
    protected override BoardObject Placed((float X, float Y) shift, float angle) =>
        new ShapeObject(Kind, new ShapeCorners(X1 + shift.X, Y1 + shift.Y, X2 + shift.X, Y2 + shift.Y), Appearance, Id, angle);

    /// <inheritdoc/>
    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept)
    {
        if (IsLinear)
        {
            return Stretched(middle, size);
        }

        return new ShapeObject(Kind, Spanned(middle, (size.Width / 2, size.Height / 2)), Appearance, Id, _angle);
    }

    private bool HitsEllipse((float X, float Y) point, Bounds frame, float hitDistance)
    {
        var radiusX = MathF.Max(frame.Width / 2, MinEllipseRadius);
        var radiusY = MathF.Max(frame.Height / 2, MinEllipseRadius);
        var scaledDistance = GeometryMath.Hypot((point.X - frame.X - radiusX) / radiusX, (point.Y - frame.Y - radiusY) / radiusY);
        return (Fill && scaledDistance <= 1) || MathF.Abs(scaledDistance - 1) * MathF.Min(radiusX, radiusY) <= hitDistance;
    }

    private bool HitsPolygon((float X, float Y) point, float hitDistance)
    {
        var vertices = Vertices();
        if (Fill && GeometryMath.PointInPolygon(point, vertices))
        {
            return true;
        }

        for (var index = 0; index < vertices.Count; index++)
        {
            if (GeometryMath.DistanceToSegment(point, vertices[index], vertices[(index + 1) % vertices.Count]) <= hitDistance)
            {
                return true;
            }
        }

        return false;
    }

    private ShapeCorners Spanned((float X, float Y) middle, (float Width, float Height) half)
    {
        float signX = X2 >= X1 ? 1 : -1, signY = Y2 >= Y1 ? 1 : -1;
        return new ShapeCorners(middle.X - (signX * half.Width), middle.Y - (signY * half.Height), middle.X + (signX * half.Width), middle.Y + (signY * half.Height));
    }

    private ShapeObject Straight((float X, float Y) start, (float X, float Y) end)
    {
        float middleX = (start.X + end.X) / 2, middleY = (start.Y + end.Y) / 2;
        var length = GeometryMath.Hypot(end.X - start.X, end.Y - start.Y);
        var direction = length == 0f ? 0f : MathF.Atan2(end.Y - start.Y, end.X - start.X);
        return new ShapeObject(Kind, new ShapeCorners(middleX - (length / 2), middleY, middleX + (length / 2), middleY), Appearance, Id, direction);
    }

    private ShapeObject Stretched((float X, float Y) middle, (float Width, float Height) size)
    {
        var frame = Frame;
        float scaleX = frame.Width > 0 ? size.Width / frame.Width : 1f, scaleY = frame.Height > 0 ? size.Height / frame.Height : 1f;
        var (oldX, oldY) = Middle;
        var corners = new ShapeCorners(
            middle.X + ((X1 - oldX) * scaleX),
            middle.Y + ((Y1 - oldY) * scaleY),
            middle.X + ((X2 - oldX) * scaleX),
            middle.Y + ((Y2 - oldY) * scaleY));
        return new ShapeObject(Kind, corners, Appearance, Id, _angle);
    }
}
