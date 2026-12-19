using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Objects;

/// <summary>
/// Anything on the board. Objects are immutable: an edit makes a new object with the same <see cref="Id"/>. Each is stored
/// as an upright <see cref="Frame"/> plus an <see cref="Angle"/> about the frame's middle (ADR 0007).
/// </summary>
public abstract class BoardObject
{
    private const float ReframeSlack = 1e-4f;

    /// <summary>Initializes a new instance of the <see cref="BoardObject"/> class.</summary>
    /// <param name="id">The id to keep, or null for a new one.</param>
    protected BoardObject(Guid? id) => Id = id ?? Guid.NewGuid();

    /// <summary>Gets the id, which every edit of the object keeps.</summary>
    public Guid Id { get; }

    /// <summary>Gets the smallest upright box around the object's geometry, before rotating and without its reach.</summary>
    public abstract Bounds Frame { get; }

    /// <summary>Gets how far the object is rotated about the middle of its frame, in radians, clockwise on screen.</summary>
    public virtual float Angle => 0f;

    /// <summary>Gets how far the drawing extends beyond the frame on every side.</summary>
    public virtual float Reach => 0f;

    /// <summary>Gets a value indicating whether it can be rotated when it is the only thing selected.</summary>
    public virtual bool RotatesAlone => true;

    /// <summary>Gets a value indicating whether the object is a straight vertical line, which a resize never widens.</summary>
    public bool HasNoWidth => KeepsFlatness && Frame.Width == 0;

    /// <summary>Gets a value indicating whether the object is a straight horizontal line, which a resize never thickens.</summary>
    public bool HasNoHeight => KeepsFlatness && Frame.Height == 0;

    /// <summary>Gets a value indicating whether a handle on the left or right side can change the object.</summary>
    public virtual bool CanChangeWidth => HasNoWidth == false;

    /// <summary>Gets a value indicating whether a handle on the top or bottom side can change the object.</summary>
    public virtual bool CanChangeHeight => HasNoHeight == false;

    /// <summary>Gets the upright box around the object as it appears on the board: its rotated frame, grown by its reach.</summary>
    public virtual Bounds Bounds => Grown(GeometryMath.RotatedFrameBounds(Frame, Angle), Reach);

    /// <summary>Gets the point the object rotates about on its own: the middle of its frame.</summary>
    public (float X, float Y) Middle => Frame.Middle;

    /// <summary>Gets the four corners of the rotated frame grown by the reach, or null when the object is upright.</summary>
    public IReadOnlyList<(float X, float Y)>? Outline => Angle == 0f ? null : GeometryMath.FrameCorners(Grown(Frame, Reach), Angle);

    /// <summary>Gets where a line or arrow can attach: the middle of each side of the frame, turned with the object.</summary>
    public virtual IReadOnlyList<Anchor> Anchors => AnchorsAt((0.5f, 0f), (1f, 0.5f), (0.5f, 1f), (0f, 0.5f));

    /// <summary>Gets the main colour, or null when the object has none.</summary>
    public virtual Rgb? PrimaryColor => null;

    /// <summary>Gets how the object's words are set, or null when it has no words.</summary>
    public virtual TextStyle? TextStyle => null;

    /// <summary>Gets the smallest width or height a resize may give the frame.</summary>
    protected virtual float MinFrameSize => 0f;

    /// <summary>Gets a value indicating whether the object can be perfectly thin, so a resize keeps a flat side flat.</summary>
    protected virtual bool KeepsFlatness => false;

    /// <summary>Whether a point on the board is on the object.</summary>
    /// <param name="point">The point.</param>
    /// <param name="tolerance">How far off the object the point may be and still count.</param>
    /// <returns>True when the point is on the object.</returns>
    public abstract bool HitTest((float X, float Y) point, float tolerance);

    /// <summary>Whether a marquee reaches the object: its box shares some area with the bounds.</summary>
    /// <param name="marquee">The marquee, on the board.</param>
    /// <returns>True when the marquee picks the object.</returns>
    public virtual bool IsTouchedBy(Bounds marquee) => Bounds.Intersects(marquee);

    /// <summary>Whether a lasso reaches the object: the middle or a corner of its bounds is inside the loop.</summary>
    /// <param name="lassoPoints">The loop's points in order; it closes from the last back to the first.</param>
    /// <returns>True when the lasso picks the object.</returns>
    public virtual bool IsCaughtBy(IReadOnlyList<(float X, float Y)> lassoPoints)
    {
        var box = Bounds;
        (float X, float Y)[] points = [box.Middle, (box.X, box.Y), (box.Right, box.Y), (box.X, box.Bottom), (box.Right, box.Bottom)];
        return points.Any(point => GeometryMath.PointInPolygon(point, lassoPoints));
    }

    /// <summary>A moved or resized copy. An upright object follows the transform exactly; a rotated one moves by its middle and scales evenly.</summary>
    /// <param name="transform">The move or resize.</param>
    /// <param name="newId">The id for an independent duplicate, or null to keep this object's id.</param>
    /// <returns>The copy.</returns>
    public abstract BoardObject Transformed(Affine transform, Guid? newId = null);

    /// <summary>A copy in another colour, or this object when it has no colour.</summary>
    /// <param name="color">The new colour.</param>
    /// <returns>The copy.</returns>
    public virtual BoardObject WithColor(Rgb color) => this;

    /// <summary>A copy with the line width the size slider gives, or this object when it has no line.</summary>
    /// <param name="sliderValue">The size slider's value; the tool's multiplier is applied here.</param>
    /// <returns>The copy.</returns>
    public virtual BoardObject WithStrokeWidth(float sliderValue) => this;

    /// <summary>A filled copy, or this object when it cannot be filled.</summary>
    /// <returns>The copy.</returns>
    public virtual BoardObject WithFill() => this;

    /// <summary>An outlined copy with no fill, or this object when it cannot be filled.</summary>
    /// <returns>The copy.</returns>
    public virtual BoardObject WithoutFill() => this;

    /// <summary>A copy whose words are set another way, or this object when it has no words.</summary>
    /// <param name="style">The new style.</param>
    /// <returns>The copy.</returns>
    public virtual BoardObject WithTextStyle(TextStyle style) => this;

    /// <summary>A copy rotated clockwise about a pivot: its middle swings round the pivot and its angle grows by the same amount.</summary>
    /// <param name="pivot">The point to rotate about.</param>
    /// <param name="radians">How far to rotate.</param>
    /// <returns>The copy.</returns>
    public virtual BoardObject Rotated((float X, float Y) pivot, float radians)
    {
        var middle = Middle;
        var (movedX, movedY) = GeometryMath.Rotate(middle, pivot, radians);
        return Placed((movedX - middle.X, movedY - middle.Y), GeometryMath.NormalizeAngle(Angle + radians));
    }

    /// <summary>A copy with its angle set to 0°, standing upright about the middle of its own frame.</summary>
    /// <returns>The copy, or this object when it is already upright.</returns>
    public virtual BoardObject Upright() => Angle == 0f ? this : Placed((0f, 0f), 0f);

    /// <summary>
    /// A copy resized by dragging a handle. The opposite shape handle stays where it is, the dragged handle follows the pointer to <paramref name="handle"/>, and the
    /// object stretches along its own sides, so a rotated object keeps its angle. Dragging past it grows the frame on
    /// the other side; nothing is mirrored.
    /// </summary>
    /// <param name="opposite">The opposite shape handle: the opposite corner, or the middle of the opposite side, on the board.</param>
    /// <param name="handle">Where the dragged handle now is, on the board.</param>
    /// <param name="kept">The dimension a side handle leaves alone.</param>
    /// <returns>The copy.</returns>
    public BoardObject Resized((float X, float Y) opposite, (float X, float Y) handle, KeptDimension kept = KeptDimension.None)
    {
        var frame = Frame;
        var keepWidth = kept == KeptDimension.Width;
        var keepHeight = kept == KeptDimension.Height;
        var (localX, localY) = GeometryMath.Rotate(handle, opposite, -Angle);
        var dx = localX - opposite.X;
        var dy = localY - opposite.Y;
        float signX = dx < 0 ? -1 : 1, signY = dy < 0 ? -1 : 1;
        var width = keepWidth ? frame.Width : ResizedLength(frame.Width, dx);
        var height = keepHeight ? frame.Height : ResizedLength(frame.Height, dy);

        float offsetX = keepWidth ? 0 : signX * width / 2, offsetY = keepHeight ? 0 : signY * height / 2;
        var middle = GeometryMath.Rotate((opposite.X + offsetX, opposite.Y + offsetY), opposite, Angle);
        var resized = Reframed(middle, (width, height), kept);

        var actual = resized.Frame;
        if (MathF.Abs(actual.Width - width) > ReframeSlack || MathF.Abs(actual.Height - height) > ReframeSlack)
        {
            var (shiftX, shiftY) = GeometryMath.Rotate(
                (keepWidth ? (actual.Width - width) / 2 : signX * (actual.Width - width) / 2, keepHeight ? (actual.Height - height) / 2 : signY * (actual.Height - height) / 2),
                (0, 0),
                Angle);
            resized = resized.Transformed(Affine.Translate(shiftX, shiftY));
        }

        return resized;
    }

    /// <summary>A copy moved and given an angle.</summary>
    /// <param name="shift">How far to move it.</param>
    /// <param name="angle">Its new angle.</param>
    /// <returns>The copy.</returns>
    protected abstract BoardObject Placed((float X, float Y) shift, float angle);

    /// <summary>A copy at the same angle whose frame has the given middle and size.</summary>
    /// <param name="middle">The middle of the new frame.</param>
    /// <param name="size">The size of the new frame.</param>
    /// <param name="kept">The dimension a side handle left alone.</param>
    /// <returns>The copy.</returns>
    protected abstract BoardObject Reframed((float X, float Y) middle, (float Width, float Height) size, KeptDimension kept);

    /// <summary>The four anchors at these fractions of the frame's width and height (0, 0 is its top-left corner).</summary>
    /// <param name="top">The top anchor's fractions.</param>
    /// <param name="right">The right anchor's fractions.</param>
    /// <param name="bottom">The bottom anchor's fractions.</param>
    /// <param name="left">The left anchor's fractions.</param>
    /// <returns>The anchors, turned with the object.</returns>
    protected IReadOnlyList<Anchor> AnchorsAt((float X, float Y) top, (float X, float Y) right, (float X, float Y) bottom, (float X, float Y) left)
    {
        var frame = Frame;
        var middle = frame.Middle;
        Anchor At(AnchorSide side, (float X, float Y) fraction) =>
            new(side, GeometryMath.Rotate((frame.X + (frame.Width * fraction.X), frame.Y + (frame.Height * fraction.Y)), middle, Angle));

        return [At(AnchorSide.Top, top), At(AnchorSide.Right, right), At(AnchorSide.Bottom, bottom), At(AnchorSide.Left, left)];
    }

    private static Bounds Grown(Bounds box, float reach) => new(box.X - reach, box.Y - reach, box.Width + (2 * reach), box.Height + (2 * reach));

    private float ResizedLength(float current, float dragged) => KeepsFlatness && current == 0 ? 0 : MathF.Max(MinFrameSize, MathF.Abs(dragged));
}
