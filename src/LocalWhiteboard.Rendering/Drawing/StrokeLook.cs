namespace LocalWhiteboard.Rendering.Drawing;

/// <summary>How much of a stroke's shape is worth drawing at its size on screen.</summary>
public enum StrokeLook
{
    /// <summary>A small square at its middle.</summary>
    Dot,

    /// <summary>Two straight segments, through its first, middle and last points.</summary>
    Sketch,

    /// <summary>Its whole smoothed shape.</summary>
    Full,
}
