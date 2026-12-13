using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Properties;

/// <summary>
/// The panels show only what applies to the tool, or with Select or Lasso to the selection. The properties panel shows when any of its
/// groups does, and the actions panel when Select has something selected.
/// </summary>
public sealed class PanelStateTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData("Select", "")]
    [InlineData("Lasso", "")]
    [InlineData("Hand", "")]
    [InlineData("Pen", "colour width")]
    [InlineData("Pencil", "colour width")]
    [InlineData("Highlighter", "colour width")]
    [InlineData("Eraser", "")]
    [InlineData("Shape", "colour width fill")]
    [InlineData("Text", "colour width text")]
    [InlineData("Note", "note text")]
    [InlineData("Image", "")]
    public void Each_tool_shows_its_own_groups_with_nothing_selected(string tool, string groups)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        var state = _harness.Session.PanelState;

        Assert.Equal(groups, GroupsShown(state));
        Assert.Equal(string.IsNullOrEmpty(groups) == false, state.ShowsProperties);
        Assert.False(state.ShowsActions);
        Assert.Same(ToolNames.Named(tool), state.Tool);
    }

    [Theory]
    [InlineData("stroke", "colour width")]
    [InlineData("flat stroke", "colour width")]
    [InlineData("rectangle", "colour width fill")]
    [InlineData("ellipse", "colour width fill")]
    [InlineData("triangle", "colour width fill")]
    [InlineData("diamond", "colour width fill")]
    [InlineData("line", "colour width fill")]
    [InlineData("arrow", "colour width fill")]
    [InlineData("multi-line", "colour width")]
    [InlineData("multi-arrow", "colour width")]
    [InlineData("note", "note width text")]
    [InlineData("styled note", "note width text")]
    [InlineData("picture", "")]
    [InlineData("text", "colour width text")]
    [InlineData("wrapped text", "colour width text")]
    [InlineData("styled text", "colour width text")]
    [InlineData("styled wrapped text", "colour width text")]
    public void With_Select_a_selected_object_shows_the_groups_for_its_kind_and_the_actions(string kind, string groups)
    {
        _harness.SelectOnNewBoard(Specimens.Make(kind));

        var state = _harness.Session.PanelState;

        Assert.Equal(groups, GroupsShown(state));
        Assert.Equal(string.IsNullOrEmpty(groups) == false, state.ShowsProperties);
        Assert.True(state.ShowsActions);
    }

    [Fact]
    public void With_Lasso_the_selection_shows_its_groups_and_the_actions_as_with_Select()
    {
        _harness.SelectOnNewBoard(Specimens.Make("note"));

        _harness.Session.SetTool(LassoTool.Instance);
        var state = _harness.Session.PanelState;

        Assert.Equal("note width text", GroupsShown(state));
        Assert.True(state.ShowsActions);
    }

    [Fact]
    public void Every_specimen_kind_has_a_row_in_the_selection_table()
    {
        var rows = typeof(PanelStateTests).GetMethod(nameof(With_Select_a_selected_object_shows_the_groups_for_its_kind_and_the_actions))!
            .GetCustomAttributes(typeof(InlineDataAttribute), false)
            .Cast<InlineDataAttribute>()
            .Select(row => (string)row.GetData(null!).Single()[0]);

        Assert.Equal(Specimens.Kinds.Order(), rows.Order());
    }

    [Fact]
    public void A_mixed_selection_shows_every_group_any_of_its_objects_needs()
    {
        _harness.SelectOnNewBoard(Specimens.Make("picture"), Specimens.Make("note"), Specimens.Make("rectangle"));

        Assert.Equal("colour note width fill text", GroupsShown(_harness.Session.PanelState));
    }

    [Fact]
    public void A_multi_line_selected_first_does_not_decide_whether_the_fill_box_is_checked()
    {
        _harness.SelectOnNewBoard(Specimens.Make("multi-line"), Specimens.Make("rectangle"));

        Assert.True(_harness.Session.PanelState.FillChecked);
    }

    [Fact]
    public void Only_pictures_selected_shows_no_properties_but_still_the_actions()
    {
        _harness.SelectOnNewBoard(Specimens.Make("picture"));

        var state = _harness.Session.PanelState;

        Assert.False(state.ShowsProperties);
        Assert.True(state.ShowsActions);
    }

    [Fact]
    public void With_Select_and_nothing_selected_neither_panel_shows()
    {
        _harness.Session.SetTool(SelectTool.Instance);

        var state = _harness.Session.PanelState;

        Assert.False(state.ShowsProperties);
        Assert.False(state.ShowsActions);
    }

    [Theory]
    [InlineData("Pen", 0)]
    [InlineData("Shape", 0)]
    [InlineData("Highlighter", 3)]
    [InlineData("Text", 0)]
    public void The_main_palette_marks_the_active_tools_colour(string tool, int swatch)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        var state = _harness.Session.PanelState;

        Assert.Equal(swatch, state.ActiveSwatch);
        Assert.False(state.PaletteDimmed);
    }

    [Theory]
    [InlineData("Eraser")]
    [InlineData("Hand")]
    [InlineData("Lasso")]
    public void With_a_tool_that_draws_nothing_coloured_the_main_palette_is_dimmed_with_no_swatch_marked(string tool)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        var state = _harness.Session.PanelState;

        Assert.Null(state.ActiveSwatch);
        Assert.True(state.PaletteDimmed);
    }

    [Fact]
    public void With_Select_the_main_palette_marks_the_first_selected_colour_skipping_notes_and_pictures()
    {
        _harness.SelectOnNewBoard(Specimens.Make("picture"), Specimens.Make("note"), Specimens.Make("stroke"), Boxes.Filled(0, 0, 10, 10).WithColor(Palettes.Main[6]));

        var state = _harness.Session.PanelState;

        Assert.Equal(1, state.ActiveSwatch);
        Assert.False(state.PaletteDimmed);
    }

    [Fact]
    public void With_Select_and_only_notes_and_pictures_selected_the_main_palette_is_dimmed()
    {
        _harness.SelectOnNewBoard(Specimens.Make("note"), Specimens.Make("picture"));

        Assert.True(_harness.Session.PanelState.PaletteDimmed);
    }

    [Fact]
    public void A_selected_colour_that_is_not_in_the_palette_marks_no_swatch_without_dimming()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10).WithColor(new Rgb(1, 2, 3)));

        var state = _harness.Session.PanelState;

        Assert.Null(state.ActiveSwatch);
        Assert.False(state.PaletteDimmed);
    }

    [Fact]
    public void The_note_palette_marks_the_next_notes_colour()
    {
        _harness.Session.PanelCommands.SetNoteColor(Palettes.Note[2]);

        Assert.Equal(2, _harness.Session.PanelState.ActiveNoteSwatch);
    }

    [Fact]
    public void With_Select_the_note_palette_marks_the_first_selected_notes_colour()
    {
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"), Specimens.Make("note").WithColor(Palettes.Note[4]), Specimens.Make("note"));

        Assert.Equal(4, _harness.Session.PanelState.ActiveNoteSwatch);
    }

    [Fact]
    public void With_Select_and_no_note_selected_the_note_palette_marks_the_next_notes_colour()
    {
        _harness.Session.PanelCommands.SetNoteColor(Palettes.Note[5]);
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"));

        Assert.Equal(5, _harness.Session.PanelState.ActiveNoteSwatch);
    }

    [Fact]
    public void With_the_Shape_tool_the_fill_box_shows_the_next_shapes_fill()
    {
        _harness.Session.SetTool(ShapeTool.Instance);
        Assert.False(_harness.Session.PanelState.FillChecked);

        _harness.Session.PanelCommands.Fill();

        Assert.True(_harness.Session.PanelState.FillChecked);
    }

    [Theory]
    [InlineData("rectangle", "line")]
    [InlineData("stroke", "rectangle")]
    public void With_Select_the_fill_box_is_checked_when_the_first_selected_shape_is_filled(string first, string second)
    {
        _harness.Session.SetTool(ShapeTool.Instance);
        _harness.Session.PanelCommands.ClearFill();
        _harness.SelectOnNewBoard(Specimens.Make(first), Specimens.Make(second));

        Assert.True(_harness.Session.PanelState.FillChecked);
    }

    [Fact]
    public void With_Select_the_fill_box_is_clear_when_the_first_selected_shape_is_not_filled_whatever_the_next_shapes_fill()
    {
        _harness.Session.SetTool(ShapeTool.Instance);
        _harness.Session.PanelCommands.Fill();
        _harness.SelectOnNewBoard(Specimens.Make("line"), Specimens.Make("rectangle"));

        Assert.False(_harness.Session.PanelState.FillChecked);
    }

    [Fact]
    public void With_Select_the_text_buttons_show_the_first_selected_texts_style()
    {
        var styled = Specimens.Make("styled text");
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"), styled, Specimens.Make("text"));

        Assert.Equal(styled.TextStyle, _harness.Session.PanelState.TextStyle);
    }

    [Fact]
    public void With_no_text_selected_the_text_buttons_show_the_style_for_new_text_which_starts_plain()
    {
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"));

        Assert.Equal(default(TextStyle), _harness.Session.PanelState.TextStyle);
    }

    [Theory]
    [InlineData("Pen", null)]
    [InlineData("Select", null)]
    [InlineData("Shape", ShapeKind.Rectangle)]
    public void Only_the_Shape_tool_checks_a_shape_kind_button(string tool, ShapeKind? kind)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        Assert.Equal(kind, _harness.Session.PanelState.CheckedShapeKind);
    }

    [Fact]
    public void The_width_slider_shows_the_width_setting_which_starts_at_4()
    {
        Assert.Equal(4f, _harness.Session.PanelState.Width);

        _harness.Session.PanelCommands.SetWidth(17f);

        Assert.Equal(17f, _harness.Session.PanelState.Width);
    }

    [Fact]
    public void Undo_and_redo_are_enabled_only_when_there_is_a_step_to_take()
    {
        Assert.False(_harness.Session.PanelState.CanUndo);
        Assert.False(_harness.Session.PanelState.CanRedo);

        _harness.Session.Board.Add(Specimens.Make("rectangle"));
        Assert.True(_harness.Session.PanelState.CanUndo);
        Assert.False(_harness.Session.PanelState.CanRedo);

        _harness.Session.Undo();
        Assert.False(_harness.Session.PanelState.CanUndo);
        Assert.True(_harness.Session.PanelState.CanRedo);
    }

    [Fact]
    public void The_snap_toggle_and_the_zoom_label_follow_the_session()
    {
        Assert.False(_harness.Session.PanelState.SnapChecked);
        Assert.Equal(100, _harness.Session.PanelState.ZoomPercent);

        _harness.Session.ToggleSnap();
        _harness.Session.Viewport.ZoomIn();

        Assert.True(_harness.Session.PanelState.SnapChecked);
        Assert.Equal(125, _harness.Session.PanelState.ZoomPercent);
    }

    [Fact]
    public void The_panel_state_event_carries_the_state_after_the_change()
    {
        var raisedStates = new List<PanelState>();
        _harness.Session.PanelStateChanged += (_, changed) => raisedStates.Add(changed.State);

        _harness.Session.Board.Add(Specimens.Make("rectangle"));

        Assert.True(Assert.Single(raisedStates).CanUndo);
    }

    private static string GroupsShown(PanelState state) => string.Join(
        ' ',
        new (bool Shown, string Name)[] { (state.ShowsColor, "colour"), (state.ShowsNoteColor, "note"), (state.ShowsWidth, "width"), (state.ShowsFill, "fill"), (state.ShowsText, "text") }
            .Where(group => group.Shown)
            .Select(group => group.Name));
}
