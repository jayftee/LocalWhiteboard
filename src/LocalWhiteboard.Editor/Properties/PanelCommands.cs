using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Properties;

/// <summary>
/// The commands the properties panel calls. With Select or Lasso they change the selection, each as one undo step; otherwise they set
/// what the next thing drawn gets.
/// </summary>
public sealed class PanelCommands
{
    private const string WidthRun = "width";

    private const float MinWidth = 1f;

    private const float MaxWidth = 40f;

    private readonly EditorSession _session;

    /// <summary>Initializes a new instance of the <see cref="PanelCommands"/> class.</summary>
    /// <param name="session">The session the commands act on.</param>
    internal PanelCommands(EditorSession session) => _session = session;

    private ToolSettings Settings => _session.Settings;

    private bool ToolPicks => _session.ActiveTool.Picks;

    /// <summary>
    /// A main-palette swatch: with Select or Lasso it recolours the selected lines, shapes and text, and notes and pictures keep their
    /// own colour. Otherwise it sets the active tool's colour, if it has one.
    /// </summary>
    /// <param name="color">The swatch's colour.</param>
    public void SetColor(Rgb color)
    {
        var tool = _session.ActiveTool;
        if (ToolPicks)
        {
            ApplyToSelection(boardObject => boardObject is NoteObject or PictureObject ? boardObject : boardObject.WithColor(color));
        }
        else if (tool == InkTool.Highlighter)
        {
            Settings.HighlighterColor = color;
        }
        else if (Settings.ColorFor(tool) is not null)
        {
            Settings.InkColor = color;
        }

        _session.SettingsChanged();
    }

    /// <summary>A note-palette swatch: it sets the next note's colour, and with Select or Lasso it recolours the selected notes.</summary>
    /// <param name="color">The swatch's colour.</param>
    public void SetNoteColor(Rgb color)
    {
        Settings.NoteColor = color;
        if (ToolPicks)
        {
            ApplyToSelection(boardObject => boardObject is NoteObject ? boardObject.WithColor(color) : boardObject);
        }

        _session.SettingsChanged();
    }

    /// <summary>The width slider moved: it sets the width, and with Select or Lasso resizes the selection. A drag is one undo step.</summary>
    /// <param name="value">The slider's value, kept from 1 to 40.</param>
    public void SetWidth(float value)
    {
        value = Math.Clamp(value, MinWidth, MaxWidth);
        Settings.Width = value;
        if (ToolPicks)
        {
            ApplyToSelection(boardObject => boardObject.WithStrokeWidth(value), WidthRun);
        }

        _session.SettingsChanged();
    }

    /// <summary>The fill box was checked: with Select or Lasso it fills the selected shapes, and otherwise the next shape is filled.</summary>
    public void Fill() => ChangeFill(boardObject => boardObject.WithFill(), () => Settings.ShapeFill = true);

    /// <summary>The fill box was cleared: with Select or Lasso it empties the selected shapes, and otherwise the next shape is outlined.</summary>
    public void ClearFill() => ChangeFill(boardObject => boardObject.WithoutFill(), () => Settings.ShapeFill = false);

    /// <summary>A shape-kind button: it picks the kind and switches to the Shape tool.</summary>
    /// <param name="kind">The kind of shape.</param>
    public void SetShapeKind(ShapeKind kind)
    {
        if (kind != Settings.ShapeKind)
        {
            _session.Drawing.Finish();
        }

        Settings.ShapeKind = kind;
        _session.SetTool(ShapeTool.Instance);
    }

    /// <summary>The Bold button, or Ctrl+B: it turns bold on or off for what the text style buttons apply to.</summary>
    public void ToggleBold() => _session.TextEdit.ChangeStyle(style => style with { Bold = style.Bold == false });

    /// <summary>The Italic button, or Ctrl+I: it turns italic on or off for what the text style buttons apply to.</summary>
    public void ToggleItalic() => _session.TextEdit.ChangeStyle(style => style with { Italic = style.Italic == false });

    /// <summary>The Underline button, or Ctrl+U: it turns underline on or off for what the text style buttons apply to.</summary>
    public void ToggleUnderline() => _session.TextEdit.ChangeStyle(style => style with { Underline = style.Underline == false });

    /// <summary>An alignment button: it aligns what the text style buttons apply to.</summary>
    /// <param name="align">The alignment.</param>
    public void AlignText(TextAlign align) => _session.TextEdit.ChangeStyle(style => style with { Align = align });

    private void ChangeFill(Func<BoardObject, BoardObject> edit, Action setNextShape)
    {
        if (ToolPicks)
        {
            ApplyToSelection(edit);
        }
        else
        {
            setNextShape();
        }

        _session.SettingsChanged();
    }

    private void ApplyToSelection(Func<BoardObject, BoardObject> edit, string? coalesceKey = null) =>
        _session.Commands.ReplaceSelected([.. _session.SelectedObjects().Select(edit)], coalesceKey);
}
