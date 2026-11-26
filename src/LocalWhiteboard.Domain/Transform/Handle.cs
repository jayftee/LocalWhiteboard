namespace LocalWhiteboard.Domain.Transform;

/// <summary>The eight resize handles of a selection box: one on each corner and one in the middle of each side.</summary>
public enum Handle
{
    /// <summary>The top-left corner.</summary>
    TopLeft,

    /// <summary>The middle of the top side.</summary>
    Top,

    /// <summary>The top-right corner.</summary>
    TopRight,

    /// <summary>The middle of the right side.</summary>
    Right,

    /// <summary>The bottom-right corner.</summary>
    BottomRight,

    /// <summary>The middle of the bottom side.</summary>
    Bottom,

    /// <summary>The bottom-left corner.</summary>
    BottomLeft,

    /// <summary>The middle of the left side.</summary>
    Left,
}
