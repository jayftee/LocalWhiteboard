namespace LocalWhiteboard.Domain.Transform;

/// <summary>The direction a distribute spaces things along.</summary>
public enum DistributeDirection
{
    /// <summary>Across: only left and right positions change.</summary>
    Horizontal,

    /// <summary>Down: only top and bottom positions change.</summary>
    Vertical,
}
