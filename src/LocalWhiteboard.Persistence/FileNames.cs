using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Persistence;

/// <summary>The names the file uses for shape kinds, tools and alignments.</summary>
internal static class FileNames
{
    private static readonly (ShapeKind Kind, string Name)[] _shapeNames =
    [
        (ShapeKind.Rectangle, "rect"),
        (ShapeKind.Ellipse, "ellipse"),
        (ShapeKind.Triangle, "triangle"),
        (ShapeKind.Diamond, "diamond"),
        (ShapeKind.Line, "line"),
        (ShapeKind.Arrow, "arrow"),
        (ShapeKind.MultiLine, "multiline"),
        (ShapeKind.MultiArrow, "multiarrow"),
    ];

    private static readonly (AnchorSide Side, string Name)[] _anchorNames =
    [
        (AnchorSide.Top, "top"),
        (AnchorSide.Right, "right"),
        (AnchorSide.Bottom, "bottom"),
        (AnchorSide.Left, "left"),
    ];

    /// <summary>The file's name for a shape kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its name, such as <c>rect</c>.</returns>
    public static string Of(ShapeKind kind) => _shapeNames.First(entry => entry.Kind == kind).Name;

    /// <summary>The shape kind a name in the file stands for.</summary>
    /// <param name="name">The name, or null.</param>
    /// <returns>The kind, or null for a name the file does not use.</returns>
    public static ShapeKind? ShapeKindNamed(string? name) =>
        _shapeNames.Where(entry => entry.Name == name).Select(entry => (ShapeKind?)entry.Kind).FirstOrDefault();

    /// <summary>The file's name for an anchor.</summary>
    /// <param name="side">The anchor.</param>
    /// <returns><c>top</c>, <c>right</c>, <c>bottom</c> or <c>left</c>.</returns>
    public static string Of(AnchorSide side) => _anchorNames.First(entry => entry.Side == side).Name;

    /// <summary>The anchor a name in the file stands for.</summary>
    /// <param name="name">The name, or null.</param>
    /// <returns>The anchor, or null for a name the file does not use.</returns>
    public static AnchorSide? AnchorSideNamed(string? name) =>
        _anchorNames.Where(entry => entry.Name == name).Select(entry => (AnchorSide?)entry.Side).FirstOrDefault();

    /// <summary>The file's name for an ink tool.</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>Its name in lower case.</returns>
    public static string Of(StrokeTool tool) => tool switch
    {
        StrokeTool.Pencil => "pencil",
        StrokeTool.Highlighter => "highlighter",
        _ => "pen",
    };

    /// <summary>The ink tool a name in the file stands for, in any case.</summary>
    /// <param name="name">The name, or null.</param>
    /// <returns>The tool, or the pen for a name that is not a tool.</returns>
    public static StrokeTool StrokeToolNamed(string? name) =>
        Enum.TryParse<StrokeTool>(name, ignoreCase: true, out var tool) ? tool : StrokeTool.Pen;

    /// <summary>The file's name for an alignment. Left is never written, because it is the default.</summary>
    /// <param name="align">The alignment.</param>
    /// <returns><c>left</c>, <c>center</c> or <c>right</c>.</returns>
    public static string Of(TextAlign align) => align switch
    {
        TextAlign.Center => "center",
        TextAlign.Right => "right",
        _ => "left",
    };

    /// <summary>The alignment a name in the file stands for.</summary>
    /// <param name="name">The name, or null.</param>
    /// <returns>The alignment, or left for anything but <c>center</c> and <c>right</c>.</returns>
    public static TextAlign TextAlignNamed(string? name) => name switch
    {
        "center" => TextAlign.Center,
        "right" => TextAlign.Right,
        _ => TextAlign.Left,
    };
}
