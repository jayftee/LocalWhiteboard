using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Properties;

/// <summary>
/// Everything the panels and toolbar show, worked out from the session so that the window only applies it (ADR 0004). The
/// groups show for the tool, or with Select or Lasso for the selection.
/// </summary>
public sealed record PanelState
{
    /// <summary>Gets the tool whose button is checked.</summary>
    public required ITool Tool { get; init; }

    /// <summary>Gets the shape-kind button that is checked: the Shape tool's kind, or null with any other tool.</summary>
    public required ShapeKind? CheckedShapeKind { get; init; }

    /// <summary>Gets a value indicating whether the snap toggle is checked.</summary>
    public required bool SnapChecked { get; init; }

    /// <summary>Gets a value indicating whether the ruler toggle is checked.</summary>
    public required bool RulerChecked { get; init; }

    /// <summary>Gets a value indicating whether the main palette shows.</summary>
    public required bool ShowsColor { get; init; }

    /// <summary>Gets a value indicating whether the note palette shows.</summary>
    public required bool ShowsNoteColor { get; init; }

    /// <summary>Gets a value indicating whether the width slider shows.</summary>
    public required bool ShowsWidth { get; init; }

    /// <summary>Gets a value indicating whether the fill check box shows.</summary>
    public required bool ShowsFill { get; init; }

    /// <summary>Gets a value indicating whether the text style buttons show: while editing, with the Text or Note tool, or for a selected text or note.</summary>
    public required bool ShowsText { get; init; }

    /// <summary>Gets a value indicating whether the properties panel shows: it does when it has any group to show.</summary>
    public bool ShowsProperties => ShowsColor || ShowsNoteColor || ShowsWidth || ShowsFill || ShowsText;

    /// <summary>Gets a value indicating whether the actions panel shows: with Select or Lasso, when something is selected.</summary>
    public required bool ShowsActions { get; init; }

    /// <summary>Gets a value indicating whether the Turn left and Turn right buttons are enabled: the selection can be rotated.</summary>
    public required bool CanRotate { get; init; }

    /// <summary>Gets a value indicating whether the Group button is enabled: two or more objects or groups are selected.</summary>
    public required bool CanGroup { get; init; }

    /// <summary>Gets a value indicating whether the Ungroup button is enabled: a group is selected.</summary>
    public required bool CanUngroup { get; init; }

    /// <summary>Gets a value indicating whether the Align menu is enabled: there is something to line the selection up with.</summary>
    public required bool CanAlign { get; init; }

    /// <summary>Gets a value indicating whether the Distribute menu is enabled: three or more objects or groups are selected.</summary>
    public required bool CanDistribute { get; init; }

    /// <summary>Gets a value indicating whether the fill check box is checked.</summary>
    public required bool FillChecked { get; init; }

    /// <summary>Gets the width slider's value.</summary>
    public required float Width { get; init; }

    /// <summary>Gets the style the text style buttons show: the edited text's, else the first selected text's or note's, else the style for new text.</summary>
    public required TextStyle TextStyle { get; init; }

    /// <summary>Gets the index in <see cref="Palettes.Main"/> of the swatch marked active, or null when none is.</summary>
    public required int? ActiveSwatch { get; init; }

    /// <summary>Gets a value indicating whether the main palette is dimmed, because nothing it would act on has a colour.</summary>
    public required bool PaletteDimmed { get; init; }

    /// <summary>Gets the index in <see cref="Palettes.Note"/> of the swatch marked active, or null when none is.</summary>
    public required int? ActiveNoteSwatch { get; init; }

    /// <summary>Gets a value indicating whether the Undo button is enabled.</summary>
    public required bool CanUndo { get; init; }

    /// <summary>Gets a value indicating whether the Redo button is enabled.</summary>
    public required bool CanRedo { get; init; }

    /// <summary>Gets the zoom the zoom label shows, in percent.</summary>
    public required int ZoomPercent { get; init; }

    /// <summary>Gets the window's title, which names the board's file and says whether it has unsaved changes.</summary>
    public required string Title { get; init; }

    /// <summary>Gets a value indicating whether the dark board button is checked.</summary>
    public required bool DarkChecked { get; init; }

    /// <summary>Gets the background pattern the toolbar button shows and its menu ticks: one of <see cref="Session.Backgrounds.All"/>.</summary>
    public required string Background { get; init; }

    /// <summary>Works out what the panels show for the session as it is now.</summary>
    /// <param name="session">The session.</param>
    /// <returns>The panel state.</returns>
    internal static PanelState Of(EditorSession session)
    {
        var tool = session.ActiveTool;
        var settings = session.Settings;
        var selectedObjects = tool.Picks ? session.SelectedObjects() : [];
        var drawsInColor = settings.ColorFor(tool) is not null;
        var activeColor = tool.Picks ? selectedObjects.Select(boardObject => boardObject.PrimaryColor).FirstOrDefault(color => color is not null) : settings.ColorFor(tool);
        return new PanelState
        {
            Tool = tool,
            CheckedShapeKind = tool == ShapeTool.Instance ? settings.ShapeKind : null,
            SnapChecked = session.SnapToGrid,
            RulerChecked = session.Ruler.IsOn,
            ShowsColor = drawsInColor || selectedObjects.Any(boardObject => boardObject.PrimaryColor is not null),
            ShowsNoteColor = tool == NoteTool.Instance || selectedObjects.Any(boardObject => boardObject is NoteObject),
            ShowsWidth = drawsInColor || selectedObjects.Any(boardObject => boardObject is StrokeObject or SpanObject or TextObject or NoteObject),
            ShowsFill = tool == ShapeTool.Instance || selectedObjects.Any(CanBeFilled),
            ShowsText = session.TextEdit.StyleApplies,
            ShowsActions = selectedObjects.Count > 0,
            CanAlign = tool.Picks && session.Commands.CanAlign,
            CanDistribute = tool.Picks && session.Commands.CanDistribute,
            CanRotate = tool.Picks && session.Commands.CanRotate,
            CanGroup = tool.Picks && session.Commands.CanGroup,
            CanUngroup = tool.Picks && session.Commands.CanUngroup,
            FillChecked = selectedObjects.Where(CanBeFilled).Cast<SpanObject>().FirstOrDefault()?.Fill ?? settings.ShapeFill,
            Width = settings.Width,
            TextStyle = session.TextEdit.CurrentStyle,
            ActiveSwatch = Palettes.SwatchOf(Palettes.Main, activeColor),
            PaletteDimmed = activeColor is null,
            ActiveNoteSwatch = Palettes.SwatchOf(Palettes.Note, NoteColorShown(selectedObjects, settings)),
            CanUndo = session.Board.CanUndo,
            CanRedo = session.Board.CanRedo,
            ZoomPercent = session.Viewport.ZoomPercent,
            Title = session.Document.Title,
            DarkChecked = session.Look.Dark,
            Background = session.Look.Background,
        };
    }

    private static bool CanBeFilled(BoardObject boardObject) => boardObject is SpanObject and not MultiLineObject;

    private static Rgb NoteColorShown(IReadOnlyList<BoardObject> selectedObjects, ToolSettings settings) =>
        selectedObjects.OfType<NoteObject>().Select(note => note.Color).FirstOrDefault(settings.NoteColor);
}
