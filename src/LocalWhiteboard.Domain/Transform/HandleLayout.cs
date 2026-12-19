using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Domain.Transform;

/// <summary>Where each resize handle sits on a box, and what a drag of it changes.</summary>
public static class HandleLayout
{
    /// <summary>Gets every handle, the corners first: when handles overlap on a small box, a corner is the one that is picked.</summary>
    public static IReadOnlyList<Handle> All { get; } =
        [Handle.TopLeft, Handle.TopRight, Handle.BottomRight, Handle.BottomLeft, Handle.Top, Handle.Right, Handle.Bottom, Handle.Left];

    /// <summary>Where the handle sits on the box, as fractions of its width and height (0, 0 is the top-left corner).</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The fractions.</returns>
    public static (float X, float Y) Fractions(Handle handle) => handle switch
    {
        Handle.TopLeft => (0f, 0f),
        Handle.Top => (0.5f, 0f),
        Handle.TopRight => (1f, 0f),
        Handle.Right => (1f, 0.5f),
        Handle.BottomRight => (1f, 1f),
        Handle.Bottom => (0.5f, 1f),
        Handle.BottomLeft => (0f, 1f),
        _ => (0f, 0.5f),
    };

    /// <summary>The opposite shape handle of a resize by this handle, as fractions of the box: the opposite corner, or the middle of the opposite side.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The fractions.</returns>
    public static (float X, float Y) OppositeFractions(Handle handle)
    {
        var (x, y) = Fractions(handle);
        return (1f - x, 1f - y);
    }

    /// <summary>Whether the handle is on a corner.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>True for a corner.</returns>
    public static bool IsCorner(Handle handle) => handle is Handle.TopLeft or Handle.TopRight or Handle.BottomRight or Handle.BottomLeft;

    /// <summary>Whether the handle is on the top or bottom side, so it changes the height only.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>True when the width stays.</returns>
    public static bool KeepsWidth(Handle handle) => handle is Handle.Top or Handle.Bottom;

    /// <summary>Whether the handle is on the left or right side, so it changes the width only.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>True when the height stays.</returns>
    public static bool KeepsHeight(Handle handle) => handle is Handle.Left or Handle.Right;

    /// <summary>The dimension a drag of this handle leaves alone.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>None for a corner, or the dimension a side handle keeps.</returns>
    public static KeptDimension Kept(Handle handle) => KeepsWidth(handle) ? KeptDimension.Width : KeepsHeight(handle) ? KeptDimension.Height : KeptDimension.None;
}
