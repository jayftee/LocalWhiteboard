namespace LocalWhiteboard.Domain.Transform;

/// <summary>Which edge or middle an align lines up.</summary>
public enum AlignEdge
{
    /// <summary>The left edges.</summary>
    Left,

    /// <summary>The middles across.</summary>
    Center,

    /// <summary>The right edges.</summary>
    Right,

    /// <summary>The top edges.</summary>
    Top,

    /// <summary>The middles down.</summary>
    Middle,

    /// <summary>The bottom edges.</summary>
    Bottom,
}
