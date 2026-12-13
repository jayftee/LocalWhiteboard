namespace LocalWhiteboard.Domain.Objects;

/// <summary>Which of an object's four anchors. A triangle's are its top corner, its slanted sides and its base.</summary>
public enum AnchorSide
{
    /// <summary>The top side, or a triangle's top corner.</summary>
    Top,

    /// <summary>The right side.</summary>
    Right,

    /// <summary>The bottom side.</summary>
    Bottom,

    /// <summary>The left side.</summary>
    Left,
}
