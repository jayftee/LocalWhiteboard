using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Editing;

/// <summary>
/// Escape, a press anywhere on the canvas, a tool change, undo and redo each commit the edit first. While the edit box is
/// open the board's shortcuts leave the keys to it, and the object being edited is not drawn.
/// </summary>
public sealed class EndingTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public EndingTests()
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(100, 100);
        _harness.Session.TextEdit.Type("typed");
    }

    private string? CommittedText => (_harness.Session.Board.Objects.SingleOrDefault() as TextObject)?.Text;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Escape_commits_the_edit_and_then_clears_the_selection()
    {
        var selected = Specimens.Make("note");
        _harness.Session.Board.Reset([selected], TestBoards.NoAssets);
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Selection.Add(selected.Id);
        _harness.Session.KeyDown(new KeyInput(Key.F2));
        _harness.Session.TextEdit.Type("escaped");

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.Escape)));

        Assert.False(_harness.Session.TextEdit.IsOpen);
        Assert.Equal("escaped", ((NoteObject)_harness.Session.Board.Objects[0]).Text);
        Assert.Empty(_harness.Session.Selection);
    }

    [Theory]
    [InlineData(PointerButtons.Left)]
    [InlineData(PointerButtons.Right)]
    [InlineData(PointerButtons.Middle)]
    public void Any_press_on_the_canvas_commits_the_edit_first(PointerButtons buttons)
    {
        _harness.Session.PointerPressed(Press.Mouse(500, 500, buttons));

        Assert.Equal("typed", CommittedText);
    }

    [Fact]
    public void Changing_tool_commits_the_edit()
    {
        _harness.Session.SetTool(InkTool.Pen);

        Assert.Equal("typed", CommittedText);
        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void Undo_commits_the_edit_then_undoes_it()
    {
        _harness.Session.Undo();

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.TextEdit.IsOpen);
        _harness.Session.Redo();
        Assert.Equal("typed", CommittedText);
    }

    [Fact]
    public void Redo_commits_the_edit_first()
    {
        _harness.Session.Redo();

        Assert.Equal("typed", CommittedText);
        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Theory]
    [InlineData(Key.V, Modifiers.None)]
    [InlineData(Key.Delete, Modifiers.None)]
    [InlineData(Key.Left, Modifiers.None)]
    [InlineData(Key.Space, Modifiers.None)]
    [InlineData(Key.F2, Modifiers.None)]
    [InlineData(Key.Z, Modifiers.Control)]
    [InlineData(Key.A, Modifiers.Control)]
    [InlineData(Key.D, Modifiers.Control)]
    public void While_editing_the_boards_shortcuts_leave_the_keys_to_the_edit_box(Key key, Modifiers modifiers)
    {
        Assert.False(_harness.Session.KeyDown(new KeyInput(key, modifiers)));

        Assert.True(_harness.Session.TextEdit.IsOpen);
        Assert.Same(TextTool.Instance, _harness.Session.ActiveTool);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_object_being_edited_is_not_drawn_while_its_edit_box_is_open()
    {
        var shown = Specimens.Make("rectangle");
        var edited = Specimens.Make("text");
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.SelectOnNewBoard(shown, edited);
        _harness.Session.Selection.Remove(shown.Id);

        _harness.Session.KeyDown(new KeyInput(Key.F2));

        Assert.Equal([shown.Id], _harness.Session.ShownObjects.Select(boardObject => boardObject.Id));
        _harness.Session.TextEdit.Commit();
        Assert.Equal([shown.Id, edited.Id], _harness.Session.ShownObjects.Select(boardObject => boardObject.Id));
    }

    [Fact]
    public void While_editing_with_Select_the_selection_has_no_box_so_the_pointer_over_it_shows_the_plain_arrow()
    {
        var edited = _harness.EditOnNewBoard(Specimens.Make("note"));
        var (across, down) = Specimens.SurelyOn(edited)[0];

        _harness.Session.PointerMoved(Press.Mouse(across, down));
        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);

        _harness.Session.TextEdit.Commit();
        _harness.Session.PointerMoved(Press.Mouse(across, down));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);
    }

    [Fact]
    public void Losing_focus_within_400_ms_of_the_edit_starting_is_ignored_and_the_box_takes_focus_back()
    {
        _harness.Click(100, 300);
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(399));

        Assert.True(_harness.Session.TextEdit.FocusLost());

        Assert.True(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void Losing_focus_400_ms_or_more_after_the_edit_starts_commits_it()
    {
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(400));

        Assert.False(_harness.Session.TextEdit.FocusLost());

        Assert.False(_harness.Session.TextEdit.IsOpen);
        Assert.Equal("typed", CommittedText);
    }

    [Fact]
    public void Losing_focus_with_no_edit_open_does_nothing()
    {
        _harness.Session.TextEdit.Commit();

        Assert.False(_harness.Session.TextEdit.FocusLost());
    }
}
