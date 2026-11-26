namespace LocalWhiteboard.Domain.Objects;

/// <summary>Which dimension of the frame a resize leaves alone: none for a corner handle, one for a side handle.</summary>
public enum KeptDimension
{
    /// <summary>A corner handle: both dimensions follow the pointer.</summary>
    None,

    /// <summary>A top or bottom handle: the width stays.</summary>
    Width,

    /// <summary>A left or right handle: the height stays.</summary>
    Height,
}
