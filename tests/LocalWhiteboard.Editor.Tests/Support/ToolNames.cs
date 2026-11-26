using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>The tools by the names on their buttons, so that a table of test rows can name them.</summary>
internal static class ToolNames
{
    private static readonly Dictionary<string, ITool> _tools = new()
    {
        ["Select"] = SelectTool.Instance,
        ["Lasso"] = LassoTool.Instance,
        ["Hand"] = PanTool.Instance,
        ["Pen"] = InkTool.Pen,
        ["Pencil"] = InkTool.Pencil,
        ["Highlighter"] = InkTool.Highlighter,
        ["Eraser"] = EraserTool.Instance,
        ["Shape"] = ShapeTool.Instance,
        ["Text"] = TextTool.Instance,
        ["Note"] = NoteTool.Instance,
        ["Image"] = ImageTool.Instance,
    };

    public static ITool Named(string name) => _tools[name];
}
