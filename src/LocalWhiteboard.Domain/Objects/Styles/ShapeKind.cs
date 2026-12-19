namespace LocalWhiteboard.Domain.Objects.Styles;

/// <summary>The kinds of shape.</summary>
public enum ShapeKind
{
    /// <summary>A rectangle filling its frame.</summary>
    Rectangle,

    /// <summary>An ellipse filling its frame.</summary>
    Ellipse,

    /// <summary>A triangle with its apex at the middle of the top of its frame.</summary>
    Triangle,

    /// <summary>A diamond touching the middle of each side of its frame.</summary>
    Diamond,

    /// <summary>A straight line between its two ends.</summary>
    Line,

    /// <summary>A straight line with a head at its second end.</summary>
    Arrow,

    /// <summary>A path of straight segments between its two ends, through its nodes.</summary>
    MultiLine,

    /// <summary>A multi-line with a head at its second end.</summary>
    MultiArrow,
}
