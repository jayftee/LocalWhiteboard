using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Text;
using LocalWhiteboard.Editor.Clipboard;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Editing;
using LocalWhiteboard.Editor.Gestures;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Pictures;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Editor.Selection;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Session;

/// <summary>
/// The editor: the board, the view, the selection, the active tool and the gesture in progress. The window sends it pointer
/// and key input, and applies what its events tell it (ADR 0004).
/// </summary>
public sealed class EditorSession : IDisposable
{
    private readonly INotifier _notifier;
    private readonly RefineTimer _refine;
    private readonly KeyMap _keys = new();
    private readonly KeyMap _editKeys = new();
    private readonly Contacts _contacts = new();
    private IGesture? _gesture;
    private IGesture? _lastStarted;
    private Pinch? _pinch;
    private (float X, float Y)? _hover;

    /// <summary>Initializes a new instance of the <see cref="EditorSession"/> class, with an empty board.</summary>
    /// <param name="ports">Everything the session needs from outside the Editor.</param>
    public EditorSession(EditorPorts ports)
    {
        ArgumentNullException.ThrowIfNull(ports);
        _notifier = ports.Notifier;
        TextMeasurer = ports.TextMeasurer;
        Viewport = new Viewport(ports.Clock);
        _refine = new RefineTimer(ports.Clock);
        Viewport.Changed += (_, _) => OnViewChanged();
        _refine.Due += (_, _) => Redraw();
        Board.Changed += (_, _) => OnBoardChanged();
        Board.LimitReached += (_, refusal) => _notifier.Notify(refusal.Message, NoticeSeverity.Warning);
        Drawing = new MultiLineDrawing(this);
        Commands = new SelectionCommands(this);
        PanelCommands = new PanelCommands(this);
        TextEdit = new TextEditSession(this, ports.Clock);
        Clipboard = new ClipboardCommands(this, ports);
        Pictures = new PictureCommands(this, ports);
        Document = new DocumentSession(this, ports);
        StandardKeys.Bind(_keys, this);
        StandardKeys.BindWhileEditing(_editKeys, this);
        Cursor = ChooseCursor();
    }

    /// <summary>Raised when the canvas needs drawing again.</summary>
    public event EventHandler? RedrawNeeded;

    /// <summary>Raised when something the panels show may have changed: the tool, the selection, the board or the zoom.</summary>
    public event EventHandler<PanelStateChangedEventArgs>? PanelStateChanged;

    /// <summary>Raised when <see cref="Cursor"/> changes.</summary>
    public event EventHandler? CursorChanged;

    /// <summary>Raised when the edit box opens, has to move, or closes.</summary>
    public event EventHandler<EditBoxChangedEventArgs>? EditBoxChanged;

    /// <summary>Gets the board being edited.</summary>
    public Board Board { get; } = new();

    /// <summary>Gets the view of the board.</summary>
    public Viewport Viewport { get; }

    /// <summary>Gets the selected objects.</summary>
    public SelectionSet Selection { get; } = new();

    /// <summary>Gets the commands that act on the selection, for the key map and the actions-panel buttons.</summary>
    public SelectionCommands Commands { get; }

    /// <summary>Gets the commands the properties panel's palettes, slider, fill box and shape-kind buttons call.</summary>
    public PanelCommands PanelCommands { get; }

    /// <summary>Gets copy, cut, paste and copy as picture, for the key map and the toolbar.</summary>
    public ClipboardCommands Clipboard { get; }

    /// <summary>Gets the ways pictures are added, for the Image tool and for files dropped on the canvas.</summary>
    public PictureCommands Pictures { get; }

    /// <summary>Gets the board as a file: new, open, save, export, the autosave and closing.</summary>
    public DocumentSession Document { get; }

    /// <summary>Gets the text or note being edited in the edit box, if any.</summary>
    public TextEditSession TextEdit { get; }

    /// <summary>Gets the ruler, a drawing aid over the board that is never saved.</summary>
    public Ruler Ruler { get; } = new();

    /// <summary>Gets what the properties panel has set for the next thing drawn.</summary>
    public ToolSettings Settings { get; } = new();

    /// <summary>Gets what the panels and toolbar show now.</summary>
    public PanelState PanelState => PanelState.Of(this);

    /// <summary>Gets the background, dark board and snap settings, which are saved with the board.</summary>
    public BoardLook Look { get; private set; } = BoardLook.Default;

    /// <summary>Gets a value indicating whether what is drawn and moved lands on the grid.</summary>
    public bool SnapToGrid => Look.Snap;

    /// <summary>Gets the tool a press on the board uses.</summary>
    public ITool ActiveTool { get; private set; } = InkTool.Pen;

    /// <summary>
    /// Gets the objects to draw: the board's, or the gesture in progress's working copy of them. The text or note being edited
    /// is left out, as its edit box shows it.
    /// </summary>
    public IReadOnlyList<BoardObject> ShownObjects => TextEdit.EditedId is { } edited
        ? [.. Board.Objects.Where(boardObject => boardObject.Id != edited)]
        : _gesture?.ShownObjects ?? Board.Objects;

    /// <summary>
    /// Gets the object being made, drawn on top of the others until it is added to the board, or null: what the gesture is
    /// drawing, or else the multi-line being drawn click by click.
    /// </summary>
    public BoardObject? LiveObject => _gesture?.LiveObject ?? Drawing.Preview;

    /// <summary>Gets the anchors to show around a start or end being placed, or null.</summary>
    public AnchorMarks? Anchors => _gesture?.Anchors ?? Drawing.Anchors;

    /// <summary>Gets the marquee being dragged out, on the board, or null.</summary>
    public Bounds? Marquee => (_gesture as MarqueeGesture)?.Box;

    /// <summary>Gets the lasso loop being drawn, on the board, or null.</summary>
    public IReadOnlyList<(float X, float Y)>? LassoLoop => (_gesture as LassoGesture)?.Loop;

    /// <summary>Gets the scene: everything the canvas draws now, for the renderer.</summary>
    public Scene Scene => SceneBuilder.Of(this);

    /// <summary>Gets the mouse cursor to show over the canvas.</summary>
    public CursorKind Cursor { get; private set; }

    /// <summary>Gets the multi-line being drawn click by click.</summary>
    internal MultiLineDrawing Drawing { get; }

    /// <summary>Gets the one channel for messages to the person, for the tools and gestures.</summary>
    internal INotifier Notifier => _notifier;

    /// <summary>Gets what measures the new texts the tools make.</summary>
    internal ITextMeasurer TextMeasurer { get; }

    /// <summary>Gets a value indicating whether Space is held, so that presses pan.</summary>
    internal bool SpaceHeld { get; private set; }

    /// <summary>Gets where the pointer last was over the canvas, on the screen, or null once it has left.</summary>
    internal (float X, float Y)? Hover => _hover;

    /// <summary>Gets the gesture in progress, or null.</summary>
    internal IGesture? Gesture => _gesture;

    /// <summary>Switches tool. Most tools clear the selection.</summary>
    /// <param name="tool">The tool to use.</param>
    public void SetTool(ITool tool)
    {
        ArgumentNullException.ThrowIfNull(tool);
        TextEdit.Commit();
        if (tool != ActiveTool)
        {
            Drawing.Finish();
        }

        ActiveTool = tool;
        if (tool.Picks == false)
        {
            Selection.Clear();
        }

        RaisePanelStateChanged();
        UpdateCursor();
        Redraw();
    }

    /// <summary>Turns snap to grid on when it is off, and off when it is on. It is part of the board's look.</summary>
    public void ToggleSnap() => ChangeLook(Look with { Snap = Look.Snap == false });

    /// <summary>Turns the dark board on when it is off, and off when it is on.</summary>
    public void ToggleDark() => ChangeLook(Look with { Dark = Look.Dark == false });

    /// <summary>Changes the background pattern.</summary>
    /// <param name="background">One of <see cref="Backgrounds.All"/>; any other name gives dots.</param>
    public void SetBackground(string background) => ChangeLook(Look with { Background = Backgrounds.Named(background) });

    /// <summary>Turns the ruler on or off. It first appears upright at the middle of the view.</summary>
    public void ToggleRuler()
    {
        Ruler.Toggle(Viewport.MiddleOnBoard);
        RaisePanelStateChanged();
        UpdateCursor();
        Redraw();
    }

    /// <summary>
    /// Commits any edit or line being drawn, then steps the board back one change, if there is one. A line with only its
    /// start placed is dropped, and that is all.
    /// </summary>
    public void Undo()
    {
        var onlyDropsTheStart = Drawing.HasOnlyTheStart;
        CommitPending();
        if (onlyDropsTheStart == false)
        {
            Board.Undo();
        }
    }

    /// <summary>Commits any edit or line being drawn, then steps the board forward one undone change, if there is one.</summary>
    public void Redo()
    {
        CommitPending();
        Board.Redo();
    }

    /// <summary>Goes back to 100%, keeping what is in the middle of the canvas where it is.</summary>
    public void ResetZoom() => Viewport.ResetZoom();

    /// <summary>Shows everything on the board, as large as fits; an empty board goes back to no pan at 100%.</summary>
    public void FitToContent() => Viewport.Fit(Board.ContentBounds());

    /// <summary>Takes the canvas's new size.</summary>
    /// <param name="width">The canvas width, in screen units.</param>
    /// <param name="height">The canvas height, in screen units.</param>
    public void Resize(float width, float height) => Viewport.Resize(width, height);

    /// <summary>Acts on a turn of the mouse wheel: it zooms or scrolls the view.</summary>
    /// <param name="wheel">The wheel turn.</param>
    public void Wheel(WheelInput wheel) => Viewport.Wheel(wheel);

    /// <summary>
    /// Runs the shortcut for a key going down, if it has one. While a text or note is being edited only Escape and the text
    /// style shortcuts are taken, and every other key is left to the edit box.
    /// </summary>
    /// <param name="input">The key and the modifiers held.</param>
    /// <returns>True when the key was a shortcut.</returns>
    public bool KeyDown(KeyInput input) => TextEdit.IsOpen ? _editKeys.Press(input) : _keys.Press(input);

    /// <summary>
    /// Whether the window leaves a key unhandled after <see cref="KeyDown"/> runs its shortcut. Ask before
    /// sending the key, as the shortcut may open or close an edit.
    /// </summary>
    /// <param name="input">The key and the modifiers held.</param>
    /// <returns>True for the plain tool and toggle keys, Escape and the bare brackets, while no text is being edited.</returns>
    public bool PassesKeyOn(KeyInput input) => TextEdit.IsOpen ? _editKeys.PassesOn(input) : _keys.PassesOn(input);

    /// <summary>
    /// Runs the shortcut for a key going down, and says whether the window marks the key handled: the plain tool and toggle
    /// keys, Escape and the bare brackets are left unhandled after running their shortcuts.
    /// </summary>
    /// <param name="input">The key and the modifiers held.</param>
    /// <returns>True when a shortcut ran and the key is not one passed on.</returns>
    public bool KeyDownMarksHandled(KeyInput input)
    {
        var passesOn = PassesKeyOn(input);
        return KeyDown(input) && passesOn == false;
    }

    /// <summary>Acts on a key coming up, if it matters.</summary>
    /// <param name="input">The key.</param>
    /// <returns>True when the key mattered.</returns>
    public bool KeyUp(KeyInput input) => _keys.Release(input);

    /// <summary>
    /// A pointer went down. A second finger starts a pinch, and any other extra pointer is ignored. Otherwise the ruler gets the
    /// first claim on the press, and then it goes to the tool it is meant for (see <see cref="PressRouting"/>), which may start a
    /// gesture.
    /// </summary>
    /// <param name="input">The press.</param>
    public void PointerPressed(PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        TextEdit.Commit();
        _contacts.Down(input);
        _hover = input.Position;
        if (_contacts.Count == 1)
        {
            Drawing.PointAt(input);
        }

        if (input.Device == PointerDevice.Touch && _contacts.TouchCount == 2 && _contacts.TwoTouches() is (var first, var second))
        {
            DropGesture();
            _pinch = Viewport.StartPinch(first, second);
        }
        else if (_contacts.Count == 1 && PressRouting.ToolFor(this, input) is { } tool)
        {
            if (tool == EraserTool.Instance)
            {
                Drawing.Finish();
            }

            _gesture = Ruler.Claim(this, input, tool) ?? tool.Press(this, input);
            _lastStarted = _gesture;
            UpdateCursor();
        }
        else
        {
            return;
        }

        Redraw();
    }

    /// <summary>A pointer moved: a pinch follows the two fingers, and otherwise the gesture in progress follows the pointer.</summary>
    /// <param name="input">The move.</param>
    public void PointerMoved(PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        _contacts.Moved(input);
        _hover = input.Position;
        if (_pinch is not null)
        {
            if (_contacts.TwoTouches() is (var first, var second))
            {
                _pinch.Move(first, second);
            }

            return;
        }

        Drawing.PointAt(input);
        if (_gesture is not null)
        {
            _gesture.Move(input);
            Redraw();
        }
        else if (ActiveTool == EraserTool.Instance || Drawing.IsUnderWay)
        {
            Redraw();
        }

        UpdateCursor();
    }

    /// <summary>A pointer came up: the gesture in progress finishes, or a pinch ends once fewer than two fingers are down.</summary>
    /// <param name="input">The release.</param>
    public void PointerReleased(PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        _contacts.Up(input.Id);
        if (_pinch is not null)
        {
            if (_contacts.TwoTouches() is null)
            {
                _pinch = null;
            }

            return;
        }

        var gesture = _gesture;
        _gesture = null;
        gesture?.Release(input);
        UpdateCursor();
        Redraw();
    }

    /// <summary>The system took the pointer away: the pinch or gesture in progress is dropped.</summary>
    /// <param name="input">The pointer.</param>
    public void PointerCanceled(PointerInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        _contacts.Up(input.Id);
        _pinch = null;
        DropGesture();
        UpdateCursor();
        Redraw();
    }

    /// <summary>
    /// A double-click with Select edits the text or note under it, if it is the top-most object there. With the Shape tool it
    /// ends the multi-line being drawn.
    /// </summary>
    /// <param name="position">Where it was, on the screen.</param>
    public void DoubleClicked((float X, float Y) position)
    {
        if (ActiveTool == SelectTool.Instance)
        {
            TextEdit.EditAt(Viewport.ToBoard(position));
        }
        else if (ActiveTool == ShapeTool.Instance)
        {
            DoubleClickedWithShapeTool();
        }
    }

    /// <summary>The pointer left the canvas: the cursor no longer depends on what it was over, and the eraser ring goes.</summary>
    public void PointerExited()
    {
        _hover = null;
        Drawing.PointerLeft();
        if (ActiveTool == EraserTool.Instance || Drawing.IsUnderWay)
        {
            Redraw();
        }
    }

    /// <summary>Stops the full-detail redraw and the autosave still waiting.</summary>
    public void Dispose()
    {
        _refine.Dispose();
        Document.Dispose();
    }

    /// <summary>The selected objects, in board order: every object whose outermost group, or which itself, is selected.</summary>
    /// <returns>The selected objects.</returns>
    internal IReadOnlyList<BoardObject> SelectedObjects() => [.. Board.Objects.Where(IsSelected)];

    /// <summary>Whether an object is selected: whether the group at the top of its groups, or it itself when it is in none, is.</summary>
    /// <param name="boardObject">The object.</param>
    /// <returns>True when it is selected.</returns>
    internal bool IsSelected(BoardObject boardObject) => Selection.Contains(OutermostIdOf(boardObject.Id));

    /// <summary>The id of the group at the top of an object's or a group's groups, or its own id when it is in none.</summary>
    /// <param name="id">An object's or a group's id.</param>
    /// <returns>The outermost group's id, or the id itself.</returns>
    internal Guid OutermostIdOf(Guid id) => Board.Grouping.OutermostOf(id);

    /// <summary>Ends the line being drawn and commits any text being typed, so that the board holds both.</summary>
    internal void CommitPending()
    {
        Drawing.Finish();
        TextEdit.Commit();
    }

    /// <summary>
    /// Escape: drops the line being drawn, and the gesture in progress when Escape cancels it, and then clears the selection.
    /// </summary>
    internal void CancelGestureAndClearSelection()
    {
        var isPlacingNode = _gesture is NodeClickGesture;
        Drawing.Drop();
        if (isPlacingNode || _gesture?.EscapeCancels == true)
        {
            DropGesture();
        }

        Commands.ClearSelection();
    }

    /// <summary>The tools and gestures changed the selection: the panels, the cursor and the canvas show it.</summary>
    internal void SelectionChanged()
    {
        RaisePanelStateChanged();
        UpdateCursor();
        Redraw();
    }

    /// <summary>The line being drawn gained or lost a node, or ended: the canvas shows it.</summary>
    internal void DrawingChanged() => Redraw();

    /// <summary>The file or the unsaved state changed: the title shows it.</summary>
    internal void DocumentChanged() => RaisePanelStateChanged();

    /// <summary>
    /// Shows a board in place of this one (New, Open, restoring the autosave): any edit is committed, the gesture in progress
    /// and the selection are dropped, the history starts again, and the view and look are the board's own.
    /// </summary>
    /// <param name="board">The board to show.</param>
    internal void Load(BoardDocument board)
    {
        TextEdit.Commit();
        DropGesture();
        Drawing.Drop();
        Selection.Clear();
        Board.Reset(board.Objects, board.Grouping, board.Assets);
        Viewport.Show(board.View);
        ShowLook(board.Look with { Background = Backgrounds.Named(board.Look.Background) });
    }

    /// <summary>The board as it is now, as an immutable snapshot that a worker can write while the person carries on.</summary>
    /// <returns>The objects, the groups joining them, the pictures they show, the view and the look.</returns>
    internal BoardDocument Snapshot() => new(Board.Objects, new Dictionary<string, byte[]>(Board.Assets))
    {
        Grouping = Board.Grouping,
        View = Viewport.View,
        Look = Look,
    };

    /// <summary>The properties panel changed a setting: the panels show it.</summary>
    internal void SettingsChanged() => RaisePanelStateChanged();

    /// <summary>An edit opened or closed: the edit box, the panels, the cursor and the canvas show it.</summary>
    internal void EditOpenedOrClosed()
    {
        EditBoxChanged?.Invoke(this, new EditBoxChangedEventArgs(TextEdit.Box, TextEdit.IsOpen));
        RaisePanelStateChanged();
        UpdateCursor();
        Redraw();
    }

    /// <summary>The words, the style or the view changed while an edit is open: the window lays the edit box out again.</summary>
    internal void RaiseEditBoxChanged() => EditBoxChanged?.Invoke(this, new EditBoxChangedEventArgs(TextEdit.Box, opened: false));

    /// <summary>The words or their style changed in the edit box: the box and the canvas are both shown again.</summary>
    internal void EditChanged()
    {
        RaiseEditBoxChanged();
        Redraw();
    }

    /// <summary>Space went down: presses pan until it comes up.</summary>
    internal void PressSpace()
    {
        SpaceHeld = true;
        UpdateCursor();
    }

    /// <summary>Space came up.</summary>
    internal void ReleaseSpace()
    {
        SpaceHeld = false;
        UpdateCursor();
    }

    /// <summary>
    /// The line under way ends at a double-click of presses that drew, not of ones that panned or moved the ruler. A first
    /// press still down is the second click of a double-click whose first ended a line on an anchor, so it starts no line.
    /// </summary>
    private void DoubleClickedWithShapeTool()
    {
        if (_lastStarted is not (NodeClickGesture or ShapeGesture))
        {
            return;
        }

        if (Drawing.IsUnderWay)
        {
            if (_gesture is NodeClickGesture)
            {
                DropGesture();
            }
            else
            {
                Drawing.TakeOutASecondTap();
            }

            Drawing.Finish();
        }
        else if (_gesture is ShapeGesture { IsStartingClickByClick: true })
        {
            DropGesture();
            Redraw();
        }
    }

    private void DropGesture()
    {
        _gesture?.Cancel();
        _gesture = null;
    }

    private void OnViewChanged()
    {
        if (TextEdit.IsOpen)
        {
            RaiseEditBoxChanged();
        }

        _refine.ViewChanged(Board.Objects.Count);
        Document.ViewChanged();
        UpdateCursor();
        RaisePanelStateChanged();
        Redraw();
    }

    private void OnBoardChanged()
    {
        var grouping = Board.Grouping;
        var presentIds = Board.Objects.Select(boardObject => boardObject.Id).Concat(grouping.Groups.Select(group => group.Id)).ToHashSet();
        Selection.Retarget(id => presentIds.Contains(id) ? grouping.OutermostOf(id) : null);
        Document.BoardChanged();
        RaisePanelStateChanged();
        Redraw();
    }

    private void ShowLook(BoardLook look)
    {
        Look = look;
        RaisePanelStateChanged();
        Redraw();
    }

    private void ChangeLook(BoardLook look)
    {
        Drawing.Finish();
        Document.BoardChanged();
        ShowLook(look);
    }

    private void RaisePanelStateChanged() => PanelStateChanged?.Invoke(this, new PanelStateChangedEventArgs(PanelState));

    private void Redraw() => RedrawNeeded?.Invoke(this, EventArgs.Empty);

    private CursorKind ChooseCursor() => CursorRules.Choose(CursorSituationBuilder.Of(this, _hover));

    private void UpdateCursor()
    {
        var cursor = ChooseCursor();
        if (cursor != Cursor)
        {
            Cursor = cursor;
            CursorChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
