namespace LocalWhiteboard.Domain.Transform;

/// <summary>Whether a corner handle keeps the shape of what it resizes. A side handle always changes one dimension only.</summary>
public enum Proportion
{
    /// <summary>The width and height follow the pointer separately.</summary>
    Free,

    /// <summary>The shape is kept, and the larger of the two pulls decides the size: pictures and text, unless Shift is held.</summary>
    Kept,
}
