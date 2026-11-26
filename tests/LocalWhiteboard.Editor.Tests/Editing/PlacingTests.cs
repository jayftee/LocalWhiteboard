using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Editing;

/// <summary>The Text and Note tools place a new text or note on release, and open its edit box.</summary>
public sealed class PlacingTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_click_with_the_Text_tool_opens_a_new_text_there_and_committing_adds_what_was_typed()
    {
        _harness.Session.SetTool(TextTool.Instance);

        _harness.Click(100, 200);
        Assert.True(_harness.Session.TextEdit.IsOpen);
        _harness.Session.TextEdit.Type("hello");
        _harness.Session.TextEdit.Commit();

        var text = Assert.IsType<TextObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal("hello", text.Text);
        Assert.Equal((100f, 200f), (text.X, text.Y));
        Assert.False(text.IsWrapped);
        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void A_new_text_takes_the_ink_colour_the_sliders_text_size_and_the_style_for_new_text()
    {
        var red = Palettes.Main[1];
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Session.PanelCommands.SetColor(red);
        _harness.Session.PanelCommands.SetWidth(10f);
        _harness.Session.PanelCommands.ToggleBold();

        var text = Assert.IsType<TextObject>(PlaceAndCommit(100, 200, "styled"));

        Assert.Equal(red, text.Color);
        Assert.Equal(StrokeStyle.TextSize(10f), text.Size);
        Assert.Equal(new TextStyle(Bold: true), text.Style);
    }

    [Fact]
    public void The_text_is_placed_where_the_press_was_not_where_the_pointer_was_released()
    {
        _harness.Session.SetTool(TextTool.Instance);

        _harness.Drag((100, 200), (300, 400));
        _harness.Session.TextEdit.Type("here");
        _harness.Session.TextEdit.Commit();

        var text = Assert.IsType<TextObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal((100f, 200f), (text.X, text.Y));
    }

    [Fact]
    public void Nothing_opens_until_the_pointer_comes_up()
    {
        _harness.Session.SetTool(NoteTool.Instance);

        _harness.Session.PointerPressed(Press.Mouse(100, 200));

        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void A_canceled_press_places_nothing()
    {
        _harness.Session.SetTool(TextTool.Instance);

        _harness.Session.PointerPressed(Press.Mouse(100, 200));
        _harness.Session.PointerMoved(Press.Mouse(110, 210));
        _harness.Session.PointerCanceled(Press.Mouse(110, 210));

        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void With_snap_on_a_new_texts_top_left_goes_to_the_grid()
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Session.ToggleSnap();

        var text = Assert.IsType<TextObject>(PlaceAndCommit(97, 141, "snapped"));

        Assert.Equal((80f, 160f), (text.X, text.Y));
    }

    [Fact]
    public void A_new_note_is_180_square_centred_on_the_click_in_the_note_colour_and_the_style_for_new_text()
    {
        var blue = Palettes.Note[2];
        _harness.Session.SetTool(NoteTool.Instance);
        _harness.Session.PanelCommands.SetNoteColor(blue);
        _harness.Session.PanelCommands.AlignText(TextAlign.Right);

        var note = Assert.IsType<NoteObject>(PlaceAndCommit(300, 250, "note"));

        Assert.Equal(new Bounds(210, 160, 180, 180), note.Frame);
        Assert.Equal(blue, note.Color);
        Assert.Equal(new TextStyle(Align: TextAlign.Right), note.Style);
        Assert.Equal("note", note.Text);
    }

    [Fact]
    public void With_snap_on_a_new_notes_top_left_corner_goes_to_the_grid_after_centring()
    {
        _harness.Session.SetTool(NoteTool.Instance);
        _harness.Session.ToggleSnap();

        var note = Assert.IsType<NoteObject>(PlaceAndCommit(300, 250, string.Empty));

        Assert.Equal(new Bounds(200, 160, 180, 180), note.Frame);
    }

    [Fact]
    public void A_new_text_is_placed_where_the_click_lands_on_the_board_at_any_zoom()
    {
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);
        _harness.Session.SetTool(TextTool.Instance);

        var text = Assert.IsType<TextObject>(PlaceAndCommit(100, 200, "zoomed"));

        Assert.Equal((50f, 100f), (text.X, text.Y));
    }

    [Theory]
    [InlineData(Key.T, "Text")]
    [InlineData(Key.M, "Note")]
    public void T_and_M_pick_the_Text_and_Note_tools(Key key, string tool)
    {
        _harness.Session.KeyDown(new KeyInput(key));

        Assert.Same(ToolNames.Named(tool), _harness.Session.ActiveTool);
    }

    [Theory]
    [InlineData("Text")]
    [InlineData("Note")]
    public void Picking_the_Text_or_Note_tool_clears_the_selection(string tool)
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));

        _harness.Session.SetTool(ToolNames.Named(tool));

        Assert.Empty(_harness.Session.Selection);
    }

    private BoardObject PlaceAndCommit(float across, float down, string typed)
    {
        _harness.Click(across, down);
        _harness.Session.TextEdit.Type(typed);
        _harness.Session.TextEdit.Commit();
        return Assert.Single(_harness.Session.Board.Objects);
    }
}
