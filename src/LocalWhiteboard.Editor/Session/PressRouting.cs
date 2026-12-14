using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Session;

/// <summary>Which tool a press on the board goes to.</summary>
internal static class PressRouting
{
    /// <summary>
    /// The tool a press goes to. A right press does nothing. The middle button, a held Space and the Pan tool pan. The pen's
    /// eraser end erases. A mouse press without the left button does nothing. Anything else goes to the active tool.
    /// </summary>
    /// <param name="session">The session the press is in.</param>
    /// <param name="input">The press.</param>
    /// <returns>The tool, or null when the press does nothing.</returns>
    public static ITool? ToolFor(EditorSession session, PointerInput input)
    {
        if (input.Buttons.HasFlag(PointerButtons.Right))
        {
            return null;
        }

        if (input.Buttons.HasFlag(PointerButtons.Middle) || session.SpaceHeld || session.ActiveTool == PanTool.Instance)
        {
            return PanTool.Instance;
        }

        if (input.IsEraser)
        {
            return EraserTool.Instance;
        }

        return input.Buttons.HasFlag(PointerButtons.Left) || input.Device != PointerDevice.Mouse ? session.ActiveTool : null;
    }
}
