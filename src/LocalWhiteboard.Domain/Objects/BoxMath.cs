using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>The maths shared by the objects whose whole frame is the object, rotated: notes, pictures and text.</summary>
internal static class BoxMath
{
    /// <summary>Whether a point is in the rotated frame or within the tolerance of it.</summary>
    /// <param name="point">The point on the board.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="angle">How far the frame is rotated about its middle.</param>
    /// <param name="tolerance">How far outside the frame still counts.</param>
    /// <returns>True when the point is on the object.</returns>
    public static bool Hit((float X, float Y) point, Bounds frame, float angle, float tolerance)
    {
        if (angle != 0f)
        {
            point = GeometryMath.Rotate(point, frame.Middle, -angle);
        }

        return point.X >= frame.X - tolerance && point.X <= frame.Right + tolerance && point.Y >= frame.Y - tolerance && point.Y <= frame.Bottom + tolerance;
    }

    /// <summary>A moved or resized frame. An upright frame follows the transform exactly; a rotated one moves by its middle and scales evenly.</summary>
    /// <param name="transform">The move or resize.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="angle">How far the frame is rotated about its middle.</param>
    /// <param name="minSize">The smallest width or height the frame may have.</param>
    /// <returns>The new frame.</returns>
    public static Bounds Apply(Affine transform, Bounds frame, float angle, float minSize)
    {
        if (angle == 0f)
        {
            return new Bounds(transform.MapX(frame.X), transform.MapY(frame.Y), MathF.Max(minSize, frame.Width * transform.ScaleX), MathF.Max(minSize, frame.Height * transform.ScaleY));
        }

        var scale = (transform.ScaleX + transform.ScaleY) / 2;
        float width = MathF.Max(minSize, frame.Width * scale), height = MathF.Max(minSize, frame.Height * scale);
        float middleX = transform.MapX(frame.X + (frame.Width / 2)), middleY = transform.MapY(frame.Y + (frame.Height / 2));
        return new Bounds(middleX - (width / 2), middleY - (height / 2), width, height);
    }

    /// <summary>A frame of the given size about the given middle.</summary>
    /// <param name="middle">The middle.</param>
    /// <param name="size">The size.</param>
    /// <returns>The frame.</returns>
    public static Bounds Around((float X, float Y) middle, (float Width, float Height) size) =>
        new(middle.X - (size.Width / 2), middle.Y - (size.Height / 2), size.Width, size.Height);
}
