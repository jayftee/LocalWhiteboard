using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Properties;

/// <summary>What the properties panel has set for the next thing drawn. <see cref="PanelCommands"/> changes it.</summary>
public sealed class ToolSettings
{
    /// <summary>Gets the colour the pen, pencil, shapes and text share.</summary>
    public Rgb InkColor { get; internal set; } = Palettes.Main[0];

    /// <summary>Gets the highlighter's own colour.</summary>
    public Rgb HighlighterColor { get; internal set; } = Palettes.Main[3];

    /// <summary>Gets the colour of the next note.</summary>
    public Rgb NoteColor { get; internal set; } = Palettes.Note[0];

    /// <summary>Gets the width slider's value, from 1 to 40.</summary>
    public float Width { get; internal set; } = 4f;

    /// <summary>Gets the kind of shape the Shape tool draws.</summary>
    public ShapeKind ShapeKind { get; internal set; } = ShapeKind.Rectangle;

    /// <summary>Gets a value indicating whether the next shape is filled.</summary>
    public bool ShapeFill { get; internal set; }

    /// <summary>Gets how the next new text or note is set.</summary>
    public TextStyle NewTextStyle { get; internal set; }

    /// <summary>The colour an ink tool draws with.</summary>
    /// <param name="kind">The ink.</param>
    /// <returns>The highlighter's own colour for the highlighter, and the shared ink colour otherwise.</returns>
    public Rgb ColorFor(StrokeTool kind) => kind == StrokeTool.Highlighter ? HighlighterColor : InkColor;

    /// <summary>The colour a tool draws with.</summary>
    /// <param name="tool">The tool.</param>
    /// <returns>The colour, or null for a tool that draws nothing coloured.</returns>
    public Rgb? ColorFor(ITool tool) => tool switch
    {
        InkTool ink => ColorFor(ink.Kind),
        ShapeTool or TextTool => InkColor,
        _ => null,
    };
}
