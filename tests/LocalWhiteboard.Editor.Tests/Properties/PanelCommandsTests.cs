using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Properties;

/// <summary>
/// The palettes, the width slider, the fill box and the shape-kind buttons. With Select or Lasso they change the selection, as one undo
/// step; otherwise they set what the next thing drawn gets.
/// </summary>
public sealed class PanelCommandsTests : IDisposable
{
    private static readonly Rgb _blue = Palettes.Main[5];
    private static readonly Rgb _green = Palettes.Note[3];

    private readonly SessionHarness _harness = new();

    private PanelCommands Commands => _harness.Session.PanelCommands;

    private ToolSettings Settings => _harness.Session.Settings;

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData("Pen")]
    [InlineData("Pencil")]
    [InlineData("Shape")]
    public void The_main_palette_sets_the_ink_colour_the_pen_pencil_and_shapes_share(string tool)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        Commands.SetColor(_blue);

        Assert.Equal(_blue, Settings.InkColor);
        Assert.Equal(Palettes.Main[3], Settings.HighlighterColor);
    }

    [Fact]
    public void With_the_highlighter_the_main_palette_sets_only_the_highlighters_own_colour()
    {
        _harness.Session.SetTool(InkTool.Highlighter);

        Commands.SetColor(_blue);

        Assert.Equal(_blue, Settings.HighlighterColor);
        Assert.Equal(Palettes.Main[0], Settings.InkColor);
    }

    [Theory]
    [InlineData("Lasso")]
    [InlineData("Hand")]
    [InlineData("Eraser")]
    public void With_a_tool_that_draws_nothing_coloured_the_main_palette_sets_nothing(string tool)
    {
        _harness.Session.SetTool(ToolNames.Named(tool));

        Commands.SetColor(_blue);

        Assert.Equal(Palettes.Main[0], Settings.InkColor);
        Assert.Equal(Palettes.Main[3], Settings.HighlighterColor);
    }

    [Fact]
    public void With_Select_the_main_palette_recolours_lines_shapes_and_text_but_skips_notes_and_pictures()
    {
        var kinds = new[] { "stroke", "rectangle", "line", "text", "note", "picture" };
        var originals = _harness.SelectOnNewBoard([.. kinds.Select(kind => Specimens.Make(kind))]);

        Commands.SetColor(_blue);

        var objects = _harness.Session.Board.Objects;
        Assert.Equal([_blue, _blue, _blue, _blue], objects.Take(4).Select(boardObject => boardObject.PrimaryColor));
        Assert.Same(originals[4], objects[4]);
        Assert.Same(originals[5], objects[5]);
        Assert.Equal(Palettes.Main[0], Settings.InkColor);
    }

    [Fact]
    public void With_Lasso_the_main_palette_recolours_the_selection_as_with_Select()
    {
        var originals = _harness.SelectOnNewBoard(Specimens.Make("rectangle"));
        _harness.Session.SetTool(LassoTool.Instance);

        Commands.SetColor(_blue);

        Assert.Equal(_blue, _harness.Session.Board.Objects[0].PrimaryColor);
        Assert.Equal(Palettes.Main[0], Settings.InkColor);
        Assert.NotEqual(originals, _harness.Session.Board.Objects);
    }

    [Fact]
    public void Recolouring_the_selection_is_one_undo_step()
    {
        var originals = _harness.SelectOnNewBoard(Specimens.Make("stroke"), Specimens.Make("rectangle"));

        Commands.SetColor(_blue);
        _harness.Session.Undo();

        Assert.Equal(originals, _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void With_Select_and_nothing_selected_the_main_palette_changes_nothing()
    {
        _harness.Session.SetTool(SelectTool.Instance);

        Commands.SetColor(_blue);

        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Equal(Palettes.Main[0], Settings.InkColor);
    }

    [Fact]
    public void The_note_palette_sets_the_colour_of_the_next_note()
    {
        Commands.SetNoteColor(_green);

        Assert.Equal(_green, Settings.NoteColor);
    }

    [Fact]
    public void With_Select_the_note_palette_recolours_only_the_selected_notes_and_also_sets_the_next_notes_colour()
    {
        var originals = _harness.SelectOnNewBoard(Specimens.Make("note"), Specimens.Make("rectangle"), Specimens.Make("styled note"));

        Commands.SetNoteColor(_green);

        var objects = _harness.Session.Board.Objects;
        Assert.Equal(_green, Assert.IsType<NoteObject>(objects[0]).Color);
        Assert.Same(originals[1], objects[1]);
        Assert.Equal(_green, Assert.IsType<NoteObject>(objects[2]).Color);
        Assert.Equal(_green, Settings.NoteColor);
        _harness.Session.Undo();
        Assert.Equal(originals, _harness.Session.Board.Objects);
    }

    [Fact]
    public void The_width_slider_sets_the_width_of_the_next_thing_drawn()
    {
        Commands.SetWidth(12f);

        Assert.Equal(12f, Settings.Width);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void With_Select_the_width_slider_resizes_every_selected_line_shape_text_and_note()
    {
        _harness.SelectOnNewBoard(Specimens.Make("stroke"), Specimens.Make("rectangle"), Specimens.Make("text"), Specimens.Make("note"));

        Commands.SetWidth(10f);

        var objects = _harness.Session.Board.Objects;
        Assert.Equal(10f * StrokeStyle.Multiplier(StrokeTool.Pen), Assert.IsType<StrokeObject>(objects[0]).Width, 0.0001f);
        Assert.Equal(10f, Assert.IsAssignableFrom<SpanObject>(objects[1]).Width, 0.0001f);
        Assert.Equal(StrokeStyle.TextSize(10f), Assert.IsType<TextObject>(objects[2]).Size, 0.0001f);
        Assert.Equal(StrokeStyle.NoteFontSize(10f), Assert.IsType<NoteObject>(objects[3]).FontSize, 0.0001f);
        Assert.Equal(10f, Settings.Width);
    }

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(55f, 40f)]
    public void The_width_is_kept_between_1_and_40(float value, float kept)
    {
        Commands.SetWidth(value);

        Assert.Equal(kept, Settings.Width);
    }

    [Fact]
    public void The_highlighters_starting_yellow_is_in_the_main_palette_so_it_can_be_picked_again()
    {
        Assert.Contains(Settings.HighlighterColor, Palettes.Main);
    }

    [Fact]
    public void Dragging_the_width_slider_over_the_selection_is_one_undo_step()
    {
        var originals = _harness.SelectOnNewBoard(Specimens.Make("rectangle"));

        Commands.SetWidth(5f);
        Commands.SetWidth(6f);
        Commands.SetWidth(7f);
        _harness.Session.Undo();

        Assert.Equal(originals, _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Another_change_between_slider_moves_ends_the_run()
    {
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"));

        Commands.SetWidth(5f);
        Commands.SetColor(_blue);
        Commands.SetWidth(7f);
        _harness.Session.Undo();

        var shape = Assert.IsAssignableFrom<SpanObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal(5f, shape.Width, 0.0001f);
        Assert.Equal(_blue, shape.Color);
    }

    [Fact]
    public void The_fill_box_sets_whether_the_next_shape_is_filled()
    {
        _harness.Session.SetTool(ShapeTool.Instance);

        Commands.Fill();

        Assert.True(Settings.ShapeFill);
        Assert.True(_harness.Session.PanelState.FillChecked);
    }

    [Fact]
    public void With_Select_the_fill_box_fills_and_empties_the_selected_shapes_without_changing_the_next_shapes_fill()
    {
        var originals = _harness.SelectOnNewBoard(Specimens.Make("line"), Specimens.Make("stroke"));

        Commands.Fill();
        Assert.True(Assert.IsAssignableFrom<SpanObject>(_harness.Session.Board.Objects[0]).Fill);
        Assert.Same(originals[1], _harness.Session.Board.Objects[1]);

        Commands.ClearFill();
        Assert.False(Assert.IsAssignableFrom<SpanObject>(_harness.Session.Board.Objects[0]).Fill);
        Assert.False(Settings.ShapeFill);
        _harness.Session.Undo();
        _harness.Session.Undo();
        Assert.Equal(originals, _harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData(ShapeKind.Ellipse)]
    [InlineData(ShapeKind.Arrow)]
    public void A_shape_kind_button_picks_the_kind_and_switches_to_the_Shape_tool(ShapeKind kind)
    {
        _harness.SelectOnNewBoard(Specimens.Make("rectangle"));

        Commands.SetShapeKind(kind);

        Assert.Equal(kind, Settings.ShapeKind);
        Assert.Same(ShapeTool.Instance, _harness.Session.ActiveTool);
        Assert.Empty(_harness.Session.Selection);
        Assert.Equal(kind, _harness.Session.PanelState.CheckedShapeKind);
    }

    [Fact]
    public void A_setting_change_raises_the_panel_state_with_the_new_state()
    {
        var raisedStates = new List<PanelState>();
        _harness.Session.PanelStateChanged += (_, changed) => raisedStates.Add(changed.State);

        Commands.SetColor(_blue);

        Assert.Equal(5, Assert.Single(raisedStates).ActiveSwatch);
    }

    [Fact]
    public void Each_setting_command_tells_the_panels()
    {
        _harness.ForgetEvents();

        Commands.SetColor(_blue);
        Commands.SetNoteColor(_green);
        Commands.SetWidth(9f);
        Commands.Fill();

        Assert.Equal(4, _harness.PanelChanges);
    }
}
