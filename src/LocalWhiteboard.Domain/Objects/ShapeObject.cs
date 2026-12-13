using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>A closed shape spanned by two opposite corners of its frame.</summary>
public sealed class ShapeObject : SpanObject
{
    private const float MinEllipseRadius = 0.01f;

    /// <summary>Initializes a new instance of the <see cref="ShapeObject"/> class.</summary>
    /// <param name="kind">The kind of shape; not a line, arrow, multi-line or multi-arrow.</param>
    /// <param name="corners">Its two corners.</param>
    /// <param name="appearance">How it looks.</param>
    /// <param name="id">The id to keep, or null for a new one.</param>
    /// <param name="angle">How far it is rotated about the middle of its frame.</param>
    /// <exception cref="ArgumentException">The kind is a line or arrow.</exception>
    public ShapeObject(ShapeKind kind, ShapeCorners corners, ShapeAppearance appearance, Guid? id = null, float angle = 0f)
        : base(kind, corners, appearance, id, angle)
    {
        if (LineObject.IsLineKind(kind) || MultiLineObject.IsMultiLineKind(kind))
        {
            throw new ArgumentException("A line or arrow of any sort is not a closed shape.", nameof(kind));
        }
    }

    /// <summary>Gets its anchors: a triangle's are its top corner and the middles of its slanted sides and base.</summary>
    public override IReadOnlyList<Anchor> Anchors =>
        Kind == ShapeKind.Triangle ? AnchorsAt((0.5f, 0f), (0.75f, 0.5f), (0.5f, 1f), (0.25f, 0.5f)) : base.Anchors;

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
        point = Unrotated(point);
        return Kind == ShapeKind.Ellipse ? HitsEllipse(point, Frame, hitDistance) : HitsPolygon(point, hitDistance);
    }

    /// <inheritdoc/>
    protected override BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept) =>
        Remade(Spanned(middle, (size.Width / 2, size.Height / 2)), Appearance, Id, Angle);

    /// <inheritdoc/>
    private protected override SpanObject Remade(ShapeCorners corners, ShapeAppearance appearance, Guid id, float angle) =>
        new ShapeObject(Kind, corners, appearance, id, angle);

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
}
