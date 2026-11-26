using LocalWhiteboard.Domain.Geometry;

namespace LocalWhiteboard.Domain.Document;

/// <summary>The bounded square of the board where objects may exist.</summary>
public static class Workspace
{
    /// <summary>Whether the whole of a box lies inside the workspace.</summary>
    /// <param name="box">The box.</param>
    /// <returns>True when no part of the box is past an edge.</returns>
    public static bool Contains(Bounds box)
    {
        const float Edge = BoardLimits.WorkspaceExtent;
        return box.X >= -Edge && box.Y >= -Edge && box.Right <= Edge && box.Bottom <= Edge;
    }
}
