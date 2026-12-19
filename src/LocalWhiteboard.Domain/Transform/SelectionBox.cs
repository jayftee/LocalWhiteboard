using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Transform;

/// <summary>
/// The box a selection is shown with, and where its handles are. One selected object has its own rotated box; several have
/// the upright box around all of them. A line or arrow selected alone has a handle on each end in place of the eight, and a
/// multi-line one on each node. None of those has a rotation handle.
/// </summary>
/// <param name="Middle">The middle of the box, which is also the pivot it rotates about.</param>
/// <param name="Size">The width and height of the box, before it is rotated.</param>
/// <param name="Angle">How far the box is rotated about its middle.</param>
/// <param name="Limits">What its side handles cannot do for what is selected.</param>
public readonly record struct SelectionBox((float X, float Y) Middle, (float Width, float Height) Size, float Angle = 0f, SideLimits Limits = SideLimits.None)
{
    /// <summary>How far the rotation handle sits beyond the top edge, in screen pixels, so it is the same at any zoom.</summary>
    public const float RotateStemPixels = 28f;

    /// <summary>A side shorter than this on the screen gets no handle in its middle: it would sit on top of the corner handles.</summary>
    public const float MinSideForHandlePixels = 24f;

    private static readonly Handle[] _corners = [Handle.TopLeft, Handle.TopRight, Handle.BottomRight, Handle.BottomLeft];

    /// <summary>Gets a value indicating whether the box has a rotation handle and its selection can be rotated.</summary>
    public bool CanRotate { get; init; } = true;

    /// <summary>Gets the two ends of the line or arrow that is the only thing selected, or null for anything else.</summary>
    public ((float X, float Y) Start, (float X, float Y) End)? LineEnds { get; init; }

    /// <summary>Gets the nodes of the multi-line that is the only thing selected, or null for anything else.</summary>
    public IReadOnlyList<(float X, float Y)>? Nodes { get; init; }

    /// <summary>Gets the bottom-right corner handle.</summary>
    public (float X, float Y) ResizeHandle => Point(Handle.BottomRight);

    /// <summary>Gets the middle of the top edge, where the rotation handle's stem starts.</summary>
    public (float X, float Y) RotateStemStart => Point((0.5f, 0f));

    /// <summary>The box for these objects, or null when nothing is selected.</summary>
    /// <param name="selected">The selected objects.</param>
    /// <returns>The box.</returns>
    public static SelectionBox? Of(IReadOnlyList<BoardObject> selected)
    {
        ArgumentNullException.ThrowIfNull(selected);
        if (selected.Count == 1)
        {
            var only = selected[0];
            var frame = only.Frame;
            var reach = 2 * only.Reach;
            return new SelectionBox(only.Middle, (frame.Width + reach, frame.Height + reach), only.Angle, LimitsOf(only))
            {
                LineEnds = only is LineObject line ? line.Ends() : null,
                Nodes = only is MultiLineObject multiLine ? multiLine.Nodes : null,
                CanRotate = only.RotatesAlone,
            };
        }

        return Board.BoundsOf(selected) is { } union ? new SelectionBox(union.Middle, (union.Width, union.Height)) : null;
    }

    /// <summary>Where the point at these fractions of the box's width and height is on the board (0, 0 is its top-left corner).</summary>
    /// <param name="fraction">The fractions of the width and height.</param>
    /// <returns>The point on the board.</returns>
    public (float X, float Y) Point((float X, float Y) fraction) =>
        GeometryMath.Rotate((Middle.X + ((fraction.X - 0.5f) * Size.Width), Middle.Y + ((fraction.Y - 0.5f) * Size.Height)), Middle, Angle);

    /// <summary>Where a resize handle is on the board.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The point on the board.</returns>
    public (float X, float Y) Point(Handle handle) => Point(HandleLayout.Fractions(handle));

    /// <summary>
    /// The handles worth showing at this zoom: only those that can do something for what is selected. Usually the four corners,
    /// and the middle of a side when that side is long enough on the screen to leave room for it. A text has no top or bottom
    /// handle; a flat stroke has just its two ends; a single point has none, and neither has a line or arrow, which has
    /// <see cref="LineEnds"/> instead, nor a multi-line, which has <see cref="Nodes"/>. Corners come first, so where handles overlap a corner wins.
    /// </summary>
    /// <param name="zoom">The view's zoom.</param>
    /// <returns>The handles to show.</returns>
    public IReadOnlyList<Handle> VisibleHandles(float zoom)
    {
        if (LineEnds is not null || Nodes is not null)
        {
            return [];
        }

        var flatness = Limits & (SideLimits.NoWidth | SideLimits.NoHeight);
        if (flatness != SideLimits.None)
        {
            return flatness switch
            {
                SideLimits.NoHeight => [Handle.Left, Handle.Right],
                SideLimits.NoWidth => [Handle.Top, Handle.Bottom],
                _ => [],
            };
        }

        var shown = new List<Handle>(_corners);
        if (HasRoom(SideLimits.FixedHeight, Size.Width, zoom))
        {
            shown.AddRange([Handle.Top, Handle.Bottom]);
        }

        if (HasRoom(SideLimits.FixedWidth, Size.Height, zoom))
        {
            shown.AddRange([Handle.Left, Handle.Right]);
        }

        return shown;
    }

    /// <summary>The handle under a point, or null. Distances are in screen pixels, so it is the same at any zoom; the nearest handle wins.</summary>
    /// <param name="point">The point on the board.</param>
    /// <param name="zoom">The view's zoom.</param>
    /// <param name="radiusPixels">How far from a handle a press still picks it, in screen pixels.</param>
    /// <returns>The handle, or null.</returns>
    public Handle? HandleAt((float X, float Y) point, float zoom, float radiusPixels)
    {
        Handle? best = null;
        var bestDistance = radiusPixels;
        foreach (var handle in VisibleHandles(zoom))
        {
            var distance = ScreenDistance(Point(handle), point, zoom);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = handle;
            }
        }

        return best;
    }

    /// <summary>The end handle of a line or arrow under a point, or null; the nearer end wins.</summary>
    /// <param name="point">The point on the board.</param>
    /// <param name="zoom">The view's zoom.</param>
    /// <param name="radiusPixels">How far from a handle a press still picks it, in screen pixels.</param>
    /// <returns>The end, or null.</returns>
    public LineEnd? LineEndAt((float X, float Y) point, float zoom, float radiusPixels)
    {
        if (LineEnds is not { } ends)
        {
            return null;
        }

        float toStart = ScreenDistance(ends.Start, point, zoom), toEnd = ScreenDistance(ends.End, point, zoom);
        if (MathF.Min(toStart, toEnd) >= radiusPixels)
        {
            return null;
        }

        return toStart < toEnd ? LineEnd.Start : LineEnd.End;
    }

    /// <summary>The node handle of a multi-line under a point, or null; the nearest node wins.</summary>
    /// <param name="point">The point on the board.</param>
    /// <param name="zoom">The view's zoom.</param>
    /// <param name="radiusPixels">How far from a handle a press still picks it, in screen pixels.</param>
    /// <returns>The index of the node, or null.</returns>
    public int? NodeAt((float X, float Y) point, float zoom, float radiusPixels)
    {
        if (Nodes is not { } nodes)
        {
            return null;
        }

        int? best = null;
        var bestDistance = radiusPixels;
        for (var index = 0; index < nodes.Count; index++)
        {
            var distance = ScreenDistance(nodes[index], point, zoom);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = index;
            }
        }

        return best;
    }

    /// <summary>Where the square handles to draw are: the two ends of a line or arrow, the nodes of a multi-line, otherwise the visible resize handles.</summary>
    /// <param name="zoom">The view's zoom.</param>
    /// <returns>The places on the board.</returns>
    public IReadOnlyList<(float X, float Y)> HandlePlaces(float zoom)
    {
        if (LineEnds is { } ends)
        {
            return [ends.Start, ends.End];
        }

        if (Nodes is not null)
        {
            return Nodes;
        }

        var box = this;
        return [.. VisibleHandles(zoom).Select(handle => box.Point(handle))];
    }

    /// <summary>Whether a point is on the round rotation handle. Distances are in screen pixels, so it is the same at any zoom.</summary>
    /// <param name="point">The point on the board.</param>
    /// <param name="zoom">The view's zoom.</param>
    /// <param name="radiusPixels">How far from the handle a press still hits it, in screen pixels.</param>
    /// <returns>True when the point is on the handle; never when there is none.</returns>
    public bool HitRotateHandle((float X, float Y) point, float zoom, float radiusPixels) => CanRotate && ScreenDistance(RotateHandle(zoom), point, zoom) <= radiusPixels;

    /// <summary>The rotation handle: beyond the middle of the top edge, away from the box, at a fixed distance on the screen.</summary>
    /// <param name="zoom">The view's zoom.</param>
    /// <returns>The handle's place on the board.</returns>
    public (float X, float Y) RotateHandle(float zoom)
    {
        var (startX, startY) = RotateStemStart;
        var (dx, dy) = GeometryMath.Rotate((0f, -RotateStemPixels / zoom), (0f, 0f), Angle);
        return (startX + dx, startY + dy);
    }

    private static SideLimits LimitsOf(BoardObject only) =>
        (only.CanChangeWidth ? SideLimits.None : SideLimits.FixedWidth)
        | (only.CanChangeHeight ? SideLimits.None : SideLimits.FixedHeight)
        | (only.HasNoWidth ? SideLimits.NoWidth : SideLimits.None)
        | (only.HasNoHeight ? SideLimits.NoHeight : SideLimits.None);

    private static float ScreenDistance((float X, float Y) from, (float X, float Y) to, float zoom) =>
        GeometryMath.Hypot((from.X - to.X) * zoom, (from.Y - to.Y) * zoom);

    private bool HasRoom(SideLimits fixedSide, float sideLength, float zoom) => (Limits & fixedSide) == SideLimits.None && sideLength * zoom >= MinSideForHandlePixels;
}
