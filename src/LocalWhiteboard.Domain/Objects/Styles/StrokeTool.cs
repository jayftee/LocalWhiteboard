namespace LocalWhiteboard.Domain.Objects.Styles;

/// <summary>The ink tool a stroke was drawn with, which sets how wide and how see-through it is.</summary>
public enum StrokeTool
{
    /// <summary>The pen: full width, opaque.</summary>
    Pen,

    /// <summary>The pencil: thinner and slightly see-through.</summary>
    Pencil,

    /// <summary>The highlighter: wide and mostly see-through.</summary>
    Highlighter,
}
