using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Editing;

/// <summary>
/// The text or note being edited in the edit box laid over the canvas. The window reports what is typed and when the box
/// loses focus, and the edit is written to the board as one undo step when it ends.
/// </summary>
public sealed class TextEditSession
{
    /// <summary>How near a text or note a click still counts as on it, in screen pixels.</summary>
    private const float HitTolerancePixels = 4f;

    /// <summary>How long after an edit starts losing focus is ignored.</summary>
    private static readonly TimeSpan _focusGrace = TimeSpan.FromMilliseconds(400);

    private readonly EditorSession _session;
    private readonly TimeProvider _clock;
    private BoardObject? _target;
    private BoardObject? _original;
    private string _text = string.Empty;
    private bool _styleChanged;
    private long _startedAt;

    /// <summary>Initializes a new instance of the <see cref="TextEditSession"/> class.</summary>
    /// <param name="session">The session whose board the edits go to.</param>
    /// <param name="clock">The clock the focus grace is timed by.</param>
    internal TextEditSession(EditorSession session, TimeProvider clock)
    {
        _session = session;
        _clock = clock;
    }

    /// <summary>Gets a value indicating whether a text or note is being edited.</summary>
    public bool IsOpen => _target is not null;

    /// <summary>Gets the id of the text or note being edited, which is not drawn while its edit box is open, or null.</summary>
    public Guid? EditedId => _target?.Id;

    /// <summary>Gets where the edit box goes now, or null when no edit is open.</summary>
    public EditBox? Box => _target is { } target ? EditBoxLayout.For(target, _text, _session.Viewport.View.Scale) : null;

    /// <summary>
    /// Gets the text or note being edited as it would be committed now, or null when no edit is open or the commit would
    /// leave nothing, as for an emptied text.
    /// </summary>
    internal BoardObject? AsTyped => _target switch
    {
        TextObject words when string.IsNullOrWhiteSpace(_text) == false => words.WithText(_text),
        NoteObject note => note.WithText(_text),
        _ => null,
    };

    /// <summary>
    /// Gets a value indicating whether the text style buttons apply: while editing, with the Text or Note tool, or with Select or Lasso
    /// when a text or note is selected.
    /// </summary>
    internal bool StyleApplies =>
        IsOpen || PlacesText || (ToolPicks && _session.SelectedObjects().Any(boardObject => boardObject.TextStyle is not null));

    /// <summary>Gets the style the buttons show: the edited text's, else the first selected text's or note's, else the style for new text.</summary>
    internal TextStyle CurrentStyle =>
        _target?.TextStyle
        ?? (ToolPicks ? _session.SelectedObjects().Select(boardObject => boardObject.TextStyle).FirstOrDefault(style => style is not null) : null)
        ?? _session.Settings.NewTextStyle;

    private bool PlacesText => _session.ActiveTool is TextTool or NoteTool;

    private bool ToolPicks => _session.ActiveTool.Picks;

    /// <summary>The words in the edit box changed.</summary>
    /// <param name="text">The words in it now.</param>
    public void Type(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (IsOpen)
        {
            _text = text;
            _session.EditChanged();
        }
    }

    /// <summary>The edit box lost focus, which commits the edit, except just after it started (see the focus grace in the glossary).</summary>
    /// <returns>True when the edit is still open and the edit box should take focus back.</returns>
    public bool FocusLost()
    {
        if (IsOpen && _clock.GetElapsedTime(_startedAt) < _focusGrace)
        {
            return true;
        }

        Commit();
        return false;
    }

    /// <summary>
    /// Ends the edit, if one is open, and writes it to the board as one undo step. An empty new text is dropped and emptying
    /// a text deletes it, but a note is kept even when empty. A style change with no typing still counts as a change.
    /// </summary>
    public void Commit()
    {
        if (_target is not { } target)
        {
            return;
        }

        var original = _original;
        var updated = AsTyped;
        _target = null;
        _original = null;

        var board = _session.Board;
        if (original is null)
        {
            if (updated is not null)
            {
                board.Add(updated);
            }
        }
        else if (updated is null)
        {
            board.Commit([.. board.Objects.Where(boardObject => boardObject.Id != target.Id)]);
        }
        else if (_text != TextOf(original) || _styleChanged)
        {
            board.Commit([.. board.Objects.Select(boardObject => boardObject.Id == target.Id ? updated : boardObject)]);
        }

        _session.EditOpenedOrClosed();
    }

    /// <summary>Edits the top-most text or note at a point on the board, or else places a new one there.</summary>
    /// <param name="point">The point on the board.</param>
    /// <param name="make">Makes the new, empty text or note for the point.</param>
    internal void EditOrPlace((float X, float Y) point, Func<(float X, float Y), BoardObject> make)
    {
        if (TargetAt(point) is { } existing)
        {
            Start(existing, existing);
        }
        else
        {
            Start(make(point), null);
        }
    }

    /// <summary>Edits the top-most object at a point on the board, if it is a text or note.</summary>
    /// <param name="point">The point on the board.</param>
    internal void EditAt((float X, float Y) point)
    {
        if (TargetAt(point) is { } existing)
        {
            Start(existing, existing);
        }
    }

    /// <summary>Edits the selection when it is exactly one text or note.</summary>
    internal void EditSelected()
    {
        if (_session.SelectedObjects() is [TextObject or NoteObject] and [var only])
        {
            Start(only, only);
        }
    }

    /// <summary>
    /// Changes the style of the text being edited, else of every selected text and note, and does nothing when the style
    /// buttons do not apply. With the Text or Note tool it also becomes the style for new text, unless the text being edited
    /// was already on the board.
    /// </summary>
    /// <param name="change">The change to the style shown now.</param>
    internal void ChangeStyle(Func<TextStyle, TextStyle> change)
    {
        if (StyleApplies == false)
        {
            return;
        }

        var next = change(CurrentStyle);
        if (PlacesText && _original is null)
        {
            _session.Settings.NewTextStyle = next;
        }

        if (_target is { } target)
        {
            _target = target.WithTextStyle(next);
            _styleChanged = true;
            _session.EditChanged();
        }
        else if (ToolPicks)
        {
            _session.Commands.ReplaceSelected([.. _session.SelectedObjects().Select(boardObject => boardObject.TextStyle is null ? boardObject : boardObject.WithTextStyle(next))]);
        }

        _session.SettingsChanged();
    }

    private static string TextOf(BoardObject boardObject) => boardObject switch
    {
        TextObject words => words.Text,
        NoteObject note => note.Text,
        _ => string.Empty,
    };

    private BoardObject? TargetAt((float X, float Y) point) =>
        EditTarget.At(_session.Board.Objects, point, HitTolerancePixels / _session.Viewport.View.Scale);

    /// <summary>Opens the edit box on a text or note, committing any edit already open.</summary>
    /// <param name="target">The text or note.</param>
    /// <param name="original">The object on the board it edits, or null for a new one.</param>
    private void Start(BoardObject target, BoardObject? original)
    {
        Commit();
        _target = target;
        _original = original;
        _text = TextOf(target);
        _styleChanged = false;
        _startedAt = _clock.GetTimestamp();
        _session.EditOpenedOrClosed();
    }
}
