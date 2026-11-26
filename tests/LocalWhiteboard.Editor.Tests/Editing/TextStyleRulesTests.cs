using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Editing;

/// <summary>
/// Bold, italic, underline and the alignments apply to the text being edited, else to every selected text and note. With the
/// Text or Note tool they also set the style for new text, but not while editing a text that was already on the board.
/// </summary>
public sealed class TextStyleRulesTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    private TextStyle NewTextStyle => _harness.Session.Settings.NewTextStyle;

    private TextStyle Shown => _harness.Session.PanelState.TextStyle;

    private IReadOnlyList<BoardObject> Objects => _harness.Session.Board.Objects;

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(Key.B, "bold")]
    [InlineData(Key.I, "italic")]
    [InlineData(Key.U, "underline")]
    public void Ctrl_B_I_and_U_turn_bold_italic_and_underline_on_and_off_again(Key key, string expected)
    {
        _harness.Session.SetTool(TextTool.Instance);

        Assert.True(_harness.Session.KeyDown(new KeyInput(key, Modifiers.Control)));
        Assert.Equal(expected, Describe(NewTextStyle));
        _harness.Session.KeyDown(new KeyInput(key, Modifiers.Control));
        Assert.Equal(default, NewTextStyle);
    }

    [Theory]
    [InlineData(TextAlign.Center)]
    [InlineData(TextAlign.Right)]
    [InlineData(TextAlign.Left)]
    public void The_alignment_buttons_set_the_alignment(TextAlign align)
    {
        _harness.Session.SetTool(NoteTool.Instance);
        _harness.Session.PanelCommands.AlignText(TextAlign.Center);

        _harness.Session.PanelCommands.AlignText(align);

        Assert.Equal(align, NewTextStyle.Align);
    }

    [Fact]
    public void While_editing_a_new_text_the_style_goes_to_it_and_to_the_style_for_new_text()
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(100, 100);
        _harness.Session.TextEdit.Type("hi");

        _harness.Session.KeyDown(new KeyInput(Key.B, Modifiers.Control));
        _harness.Session.TextEdit.Commit();

        Assert.Equal(new TextStyle(Bold: true), ((TextObject)_harness.Session.Board.Objects[0]).Style);
        Assert.Equal(new TextStyle(Bold: true), NewTextStyle);
    }

    [Fact]
    public void While_editing_a_text_already_on_the_board_the_style_for_new_text_is_left_alone()
    {
        var existing = OnBoard(Specimens.Make("text"));
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(Specimens.SurelyOn(existing)[0].X, Specimens.SurelyOn(existing)[0].Y);

        _harness.Session.PanelCommands.ToggleItalic();
        _harness.Session.TextEdit.Commit();

        Assert.Equal(new TextStyle(Italic: true), ((TextObject)_harness.Session.Board.Objects[0]).Style);
        Assert.Equal(default, NewTextStyle);
    }

    [Theory]
    [InlineData("text")]
    [InlineData("note")]
    public void A_style_change_with_no_typing_is_still_a_change_committed_as_one_undo_step(string kind)
    {
        var original = _harness.EditOnNewBoard(Specimens.Make(kind));

        _harness.Session.PanelCommands.ToggleUnderline();
        _harness.Session.TextEdit.Commit();

        var changed = Assert.Single(_harness.Session.Board.Objects);
        Assert.Equal(original.Id, changed.Id);
        Assert.True(changed.TextStyle!.Value.Underline);
        _harness.Session.Board.Undo();
        Assert.Same(original, Assert.Single(_harness.Session.Board.Objects));
    }

    [Fact]
    public void After_editing_a_text_already_on_the_board_the_buttons_set_the_style_for_new_text_again()
    {
        var existing = OnBoard(Specimens.Make("text"));
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(Specimens.SurelyOn(existing)[0].X, Specimens.SurelyOn(existing)[0].Y);
        _harness.Session.TextEdit.Commit();

        _harness.Session.PanelCommands.ToggleBold();

        Assert.Equal(new TextStyle(Bold: true), NewTextStyle);
    }

    [Fact]
    public void With_Select_and_only_shapes_selected_Ctrl_B_does_nothing_and_adds_no_undo_step()
    {
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"));

        _harness.Session.KeyDown(new KeyInput(Key.B, Modifiers.Control));

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Editing_with_Select_leaves_the_selection_and_the_style_for_new_text_alone()
    {
        var other = Specimens.Make("note");
        var edited = Specimens.Make("styled text");
        _harness.SelectOnNewBoard(other, edited);
        _harness.Session.DoubleClicked(Specimens.SurelyOn(edited)[0]);

        _harness.Session.PanelCommands.ToggleBold();
        _harness.Session.TextEdit.Commit();

        Assert.Same(other, Objects[0]);
        Assert.False(Objects[1].TextStyle!.Value.Bold);
        Assert.Equal(default, NewTextStyle);
    }

    [Fact]
    public void With_Select_the_style_goes_to_every_selected_text_and_note_as_one_undo_step_and_others_are_left_alone()
    {
        var shape = Specimens.Make("rectangle");
        _harness.SelectOnNewBoard(Specimens.Make("text"), shape, Specimens.Make("note"));

        _harness.Session.PanelCommands.AlignText(TextAlign.Right);

        var objects = _harness.Session.Board.Objects;
        Assert.Equal(TextAlign.Right, objects[0].TextStyle!.Value.Align);
        Assert.Same(shape, objects[1]);
        Assert.Equal(TextAlign.Right, objects[2].TextStyle!.Value.Align);
        Assert.Equal(default, NewTextStyle);
        _harness.Session.Board.Undo();
        Assert.All(_harness.Session.Board.Objects, boardObject => Assert.NotEqual(TextAlign.Right, boardObject.TextStyle?.Align));
    }

    [Fact]
    public void A_toggle_with_Select_starts_from_the_first_selected_style_and_sets_it_on_all()
    {
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"), Specimens.Make("styled text"), Specimens.Make("note"));

        _harness.Session.PanelCommands.ToggleBold();

        Assert.All(Objects.Skip(1), boardObject => Assert.False(boardObject.TextStyle!.Value.Bold));
        Assert.True(Objects[2].TextStyle!.Value.Italic);
    }

    [Theory]
    [InlineData("Pen")]
    [InlineData("Shape")]
    [InlineData("Select")]
    public void With_nothing_it_applies_to_a_style_change_changes_nothing(string tool)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        _harness.Session.KeyDown(new KeyInput(Key.B, Modifiers.Control));

        Assert.Equal(default, NewTextStyle);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_buttons_show_the_style_of_the_text_being_edited_first()
    {
        _harness.SelectOnNewBoard(Specimens.Make("note"), Specimens.Make("styled text"));
        _harness.Session.DoubleClicked(Specimens.SurelyOn(_harness.Session.Board.Objects[1])[0]);

        Assert.Equal(_harness.Session.Board.Objects[1].TextStyle, Shown);
        _harness.Session.PanelCommands.ToggleBold();
        Assert.False(Shown.Bold);
    }

    [Fact]
    public void The_buttons_show_the_style_of_the_first_selected_text_or_note_with_Select()
    {
        var styled = Specimens.Make("styled text");
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"), styled, Specimens.Make("note"));

        Assert.Equal(styled.TextStyle, Shown);
    }

    [Fact]
    public void Otherwise_the_buttons_show_the_style_for_new_text()
    {
        _harness.Session.SetTool(NoteTool.Instance);
        _harness.Session.PanelCommands.ToggleUnderline();

        Assert.Equal(new TextStyle(Underline: true), Shown);
    }

    [Theory]
    [InlineData("Text")]
    [InlineData("Note")]
    public void The_text_style_buttons_show_with_the_Text_or_Note_tool(string tool)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        Assert.True(_harness.Session.PanelState.ShowsText);
    }

    [Theory]
    [InlineData("Select")]
    [InlineData("Pen")]
    public void The_text_style_buttons_hide_with_other_tools_and_nothing_to_style(string tool)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        Assert.False(_harness.Session.PanelState.ShowsText);
    }

    [Fact]
    public void The_text_style_buttons_show_while_editing_with_Select()
    {
        _harness.EditOnNewBoard(Specimens.Make("text"));
        _harness.Session.Selection.Clear();

        Assert.True(_harness.Session.PanelState.ShowsText);
    }

    [Fact]
    public void A_style_change_tells_the_panels()
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.ForgetEvents();

        _harness.Session.PanelCommands.ToggleBold();

        Assert.Equal(1, _harness.PanelChanges);
    }

    private static string Describe(TextStyle style) =>
        string.Join(' ', new[] { style.Bold ? "bold" : null, style.Italic ? "italic" : null, style.Underline ? "underline" : null }.OfType<string>());

    private BoardObject OnBoard(BoardObject boardObject)
    {
        _harness.Session.Board.Reset([boardObject], TestBoards.NoAssets);
        return boardObject;
    }
}
