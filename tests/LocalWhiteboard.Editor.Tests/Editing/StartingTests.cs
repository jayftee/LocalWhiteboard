using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Editing;

/// <summary>
/// An edit of a text or note already on the board starts with a double-click with Select, with F2 when it is the only thing
/// selected, or with a click of the Text or Note tool on it when it is the top-most object there.
/// </summary>
public sealed class StartingTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData("text")]
    [InlineData("note")]
    public void A_double_click_with_Select_edits_the_text_or_note_under_it(string kind)
    {
        var target = OnBoard(Specimens.Make(kind));
        _harness.Session.SetTool(SelectTool.Instance);

        _harness.Session.DoubleClicked(Specimens.SurelyOn(target)[0]);

        Assert.Equal(target.Id, _harness.Session.TextEdit.EditedId);
    }

    [Fact]
    public void A_double_click_reaches_a_text_within_4_screen_pixels_whatever_the_zoom()
    {
        var target = OnBoard(Specimens.Make("note"));
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);
        _harness.Session.SetTool(SelectTool.Instance);
        var justRightOfIt = _harness.Session.Viewport.ToScreen((target.Frame.Right + 1.9f, target.Frame.Y + 10));
        var tooFar = _harness.Session.Viewport.ToScreen((target.Frame.Right + 2.1f, target.Frame.Y + 10));

        _harness.Session.DoubleClicked(tooFar);
        Assert.False(_harness.Session.TextEdit.IsOpen);
        _harness.Session.DoubleClicked(justRightOfIt);
        Assert.True(_harness.Session.TextEdit.IsOpen);
    }

    [Theory]
    [InlineData("Text")]
    [InlineData("Pen")]
    [InlineData("Lasso")]
    public void A_double_click_with_any_other_tool_does_not_edit(string tool)
    {
        var target = OnBoard(Specimens.Make("text"));
        _harness.Session.SetTool(ToolNames.Named(tool));

        _harness.Session.DoubleClicked(Specimens.SurelyOn(target)[0]);

        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void A_double_click_on_a_shape_over_a_text_does_not_reach_through_to_it()
    {
        var target = OnBoard(Specimens.Make("text"), Boxes.Filled(0, 0, 400, 400));
        _harness.Session.SetTool(SelectTool.Instance);

        _harness.Session.DoubleClicked(Specimens.SurelyOn(target)[0]);

        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void A_double_click_on_empty_board_does_not_edit()
    {
        _harness.Session.SetTool(SelectTool.Instance);

        _harness.Session.DoubleClicked((500, 500));

        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Theory]
    [InlineData("text")]
    [InlineData("wrapped text")]
    [InlineData("note")]
    public void F2_edits_the_only_selected_text_or_note(string kind)
    {
        var target = _harness.SelectOnNewBoard(Specimens.Make(kind))[0];

        _harness.Session.KeyDown(new KeyInput(Key.F2));

        Assert.Equal(target.Id, _harness.Session.TextEdit.EditedId);
    }

    [Fact]
    public void F2_with_two_selected_does_not_edit()
    {
        _harness.SelectOnNewBoard(Specimens.Make("text"), Specimens.Make("note"));

        _harness.Session.KeyDown(new KeyInput(Key.F2));

        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void F2_with_a_shape_selected_does_not_edit()
    {
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"));

        _harness.Session.KeyDown(new KeyInput(Key.F2));

        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Theory]
    [InlineData("Text", "text")]
    [InlineData("Text", "note")]
    [InlineData("Note", "text")]
    [InlineData("Note", "note")]
    public void A_click_with_the_Text_or_Note_tool_on_a_text_or_note_edits_it_instead_of_placing_another(string tool, string kind)
    {
        var target = OnBoard(Specimens.Make(kind));
        _harness.Session.SetTool(ToolNames.Named(tool));

        var (across, down) = Specimens.SurelyOn(target)[0];
        _harness.Click(across, down);

        Assert.Equal(target.Id, _harness.Session.TextEdit.EditedId);
        _harness.Session.TextEdit.Commit();
        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void A_click_with_the_Text_tool_on_a_shape_over_a_text_places_a_new_text()
    {
        var target = OnBoard(Specimens.Make("text"), Boxes.Filled(0, 0, 400, 400));
        _harness.Session.SetTool(TextTool.Instance);

        var (across, down) = Specimens.SurelyOn(target)[0];
        _harness.Click(across, down);

        Assert.True(_harness.Session.TextEdit.IsOpen);
        Assert.NotEqual(target.Id, _harness.Session.TextEdit.EditedId);
    }

    [Fact]
    public void Starting_an_edit_commits_the_one_already_open()
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(100, 100);
        _harness.Session.TextEdit.Type("first");

        _harness.Click(100, 400);

        Assert.Equal("first", Assert.IsType<Domain.Objects.TextObject>(Assert.Single(_harness.Session.Board.Objects)).Text);
        Assert.True(_harness.Session.TextEdit.IsOpen);
    }

    /// <summary>Puts the objects on a fresh board, bottom first, and returns the first.</summary>
    private Domain.Objects.BoardObject OnBoard(params Domain.Objects.BoardObject[] boardObjects)
    {
        _harness.Session.Board.Reset(boardObjects, TestBoards.NoAssets);
        return boardObjects[0];
    }
}
