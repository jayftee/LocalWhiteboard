using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>The Select tool's clicks: a click picks the top-most object, Shift adds or removes it, and empty board clears.</summary>
public sealed class SelectToolTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _below = Boxes.Filled(100, 100, 100, 100);
    private readonly ShapeObject _above = Boxes.Filled(150, 150, 100, 100);
    private readonly ShapeObject _apart = Boxes.Filled(400, 100, 50, 50);

    public SelectToolTests()
    {
        _harness.Session.Board.Reset([_below, _above, _apart], TestBoards.NoAssets);
        _harness.Session.SetTool(SelectTool.Instance);
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_click_picks_the_top_most_object_under_the_pointer()
    {
        _harness.Click(175, 175);

        Assert.Equal([_above.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_click_on_another_object_picks_it_alone()
    {
        _harness.Click(175, 175);

        _harness.Click(120, 120);

        Assert.Equal([_below.Id], _harness.Session.Selection);
    }

    [Theory]
    [InlineData(1f, 455.9f)]
    [InlineData(2f, 452.9f)]
    public void A_click_hits_an_object_up_to_6_screen_pixels_away_at_any_zoom(float scale, float boardX)
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, scale));

        _harness.Click(boardX * scale, 120 * scale);

        Assert.Equal([_apart.Id], _harness.Session.Selection);
    }

    [Theory]
    [InlineData(1f, 456.1f)]
    [InlineData(2f, 453.1f)]
    public void A_click_misses_an_object_more_than_6_screen_pixels_away_at_any_zoom(float scale, float boardX)
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, scale));

        _harness.Click(boardX * scale, 120 * scale);

        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void Shift_click_adds_an_object_to_the_selection()
    {
        _harness.Click(120, 120);

        _harness.Click(420, 120, Modifiers.Shift);

        Assert.Equal(new HashSet<Guid> { _below.Id, _apart.Id }, _harness.Session.Selection.ToHashSet());
    }

    [Fact]
    public void Ctrl_click_adds_an_object_to_the_end_of_the_selection()
    {
        _harness.Click(120, 120);

        _harness.Click(420, 120, Modifiers.Control);

        Assert.Equal([_below.Id, _apart.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Taking_out_the_reference_and_adding_it_back_puts_it_last()
    {
        _harness.Click(120, 120);
        _harness.Click(175, 175, Modifiers.Control);
        _harness.Click(420, 120, Modifiers.Control);

        _harness.Click(120, 120, Modifiers.Control);
        Assert.Equal([_above.Id, _apart.Id], _harness.Session.Selection);

        _harness.Click(120, 120, Modifiers.Control);
        Assert.Equal([_above.Id, _apart.Id, _below.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Shift_click_takes_a_selected_object_out()
    {
        _harness.Click(120, 120);
        _harness.Click(420, 120, Modifiers.Shift);

        _harness.Click(420, 120, Modifiers.Shift);

        Assert.Equal([_below.Id], _harness.Session.Selection);
        Assert.Equal([_below, _above, _apart], _harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData(Modifiers.Shift)]
    [InlineData(Modifiers.Control)]
    public void A_drag_from_a_selected_object_with_Shift_or_Ctrl_moves_the_selection_and_takes_nothing_out(Modifiers modifiers)
    {
        _harness.Click(120, 120);
        _harness.Click(420, 120, Modifiers.Control);

        _harness.Drag((420, 120), (500, 200), modifiers);

        Assert.Equal([_below.Id, _apart.Id], _harness.Session.Selection);
        Assert.Equal(new Bounds(180, 180, 100, 100), _harness.Session.Board.Objects[0].Bounds);
        Assert.Equal(new Bounds(480, 180, 50, 50), _harness.Session.Board.Objects[2].Bounds);
    }

    [Theory]
    [InlineData(Modifiers.Shift)]
    [InlineData(Modifiers.Control)]
    public void A_drag_from_an_unselected_object_with_Shift_or_Ctrl_adds_it_and_moves_the_whole_selection(Modifiers modifiers)
    {
        _harness.Click(120, 120);

        _harness.Drag((420, 120), (500, 200), modifiers);

        Assert.Equal([_below.Id, _apart.Id], _harness.Session.Selection);
        Assert.Equal(new Bounds(180, 180, 100, 100), _harness.Session.Board.Objects[0].Bounds);
        Assert.Equal(new Bounds(480, 180, 50, 50), _harness.Session.Board.Objects[2].Bounds);
    }

    [Fact]
    public void When_the_reference_leaves_the_board_the_next_object_becomes_the_reference()
    {
        _harness.Click(420, 120);
        _harness.Click(120, 120, Modifiers.Control);
        _harness.Click(175, 175, Modifiers.Control);

        _harness.Session.Board.Commit([_below, _above]);

        Assert.Equal([_below.Id, _above.Id], _harness.Session.Selection);
    }

    [Theory]
    [InlineData(Modifiers.Shift)]
    [InlineData(Modifiers.Control)]
    public void A_marquee_with_Shift_or_Ctrl_adds_what_it_picks_after_the_selection(Modifiers modifiers)
    {
        _harness.Click(420, 120);

        _harness.Drag((50, 50), (300, 300), modifiers);

        Assert.Equal([_apart.Id, _below.Id, _above.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_marquee_with_Ctrl_keeps_the_place_of_what_was_already_selected()
    {
        _harness.Click(175, 175);

        _harness.Drag((50, 50), (600, 600), Modifiers.Control);

        Assert.Equal([_above.Id, _below.Id, _apart.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_marquee_without_Shift_or_Ctrl_replaces_the_selection()
    {
        _harness.Click(420, 120);

        _harness.Drag((50, 50), (300, 300));

        Assert.Equal([_below.Id, _above.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_marquee_picks_backmost_first()
    {
        _harness.Drag((50, 50), (600, 600));

        Assert.Equal([_below.Id, _above.Id, _apart.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_click_on_a_selected_object_keeps_the_rest_of_the_selection()
    {
        _harness.Click(120, 120);
        _harness.Click(420, 120, Modifiers.Shift);

        _harness.Click(120, 120);

        Assert.Equal(2, _harness.Session.Selection.Count);
    }

    [Fact]
    public void A_click_on_empty_board_clears_the_selection()
    {
        _harness.Click(120, 120);

        _harness.Click(700, 500);

        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void A_Shift_click_on_empty_board_keeps_the_selection()
    {
        _harness.Click(120, 120);

        _harness.Click(700, 500, Modifiers.Shift);

        Assert.Equal([_below.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_click_that_changes_the_selection_tells_the_panels()
    {
        _harness.ForgetEvents();

        _harness.Click(120, 120);

        Assert.True(_harness.PanelChanges > 0);
    }

    [Fact]
    public void A_click_does_not_change_the_board()
    {
        _harness.Click(120, 120);

        Assert.False(_harness.Session.Board.CanUndo);
    }
}
