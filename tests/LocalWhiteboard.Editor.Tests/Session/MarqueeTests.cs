using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>The marquee: a drag on empty board with the Select tool selects everything whose bounds it touches.</summary>
public sealed class MarqueeTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _left = Boxes.Filled(100, 100, 50, 50);
    private readonly ShapeObject _right = Boxes.Filled(300, 100, 50, 50);
    private readonly ShapeObject _hollow = new(
        ShapeKind.Rectangle, new ShapeCorners(100, 300, 300, 500), new ShapeAppearance(TestColors.Red, 0f, Fill: false));

    public MarqueeTests()
    {
        _harness.Session.Board.Reset([_left, _right, _hollow], TestBoards.NoAssets);
        _harness.Session.SetTool(SelectTool.Instance);
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_drag_on_empty_board_selects_every_object_whose_bounds_it_touches()
    {
        _harness.Drag((80, 80), (310, 120));

        Assert.Equal(new HashSet<Guid> { _left.Id, _right.Id }, _harness.Session.Selection.ToHashSet());
    }

    [Fact]
    public void An_object_the_marquee_does_not_reach_is_not_selected()
    {
        _harness.Drag((80, 80), (290, 120));

        Assert.Equal([_left.Id], _harness.Session.Selection);
    }

    [Fact]
    public void The_marquee_can_be_dragged_up_and_to_the_left()
    {
        _harness.Drag((360, 120), (80, 80));

        Assert.Equal(2, _harness.Session.Selection.Count);
    }

    [Fact]
    public void A_marquee_2_units_or_smaller_each_way_is_ignored()
    {
        _harness.Drag((200, 400), (202, 402));

        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void An_ignored_marquee_still_tells_the_panels_on_release()
    {
        _harness.Session.PointerPressed(Press.Mouse(200, 400) with { Modifiers = Modifiers.Shift });
        _harness.ForgetEvents();

        _harness.Session.PointerReleased(Press.Mouse(200, 400) with { Modifiers = Modifiers.Shift });

        Assert.Equal(1, _harness.PanelChanges);
    }

    [Fact]
    public void A_marquee_over_2_units_one_way_counts()
    {
        _harness.Drag((200, 400), (202.5f, 400));

        Assert.Equal([_hollow.Id], _harness.Session.Selection);
    }

    [Fact]
    public void The_marquee_is_measured_on_the_board_so_a_small_drag_zoomed_in_is_ignored()
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, 4f));

        _harness.Drag((800, 1600), (808, 1608));

        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void Without_Shift_the_marquee_replaces_the_selection()
    {
        _harness.Click(320, 120);

        _harness.Drag((80, 80), (290, 120));

        Assert.Equal([_left.Id], _harness.Session.Selection);
    }

    [Fact]
    public void With_Shift_the_marquee_adds_to_the_selection()
    {
        _harness.Click(320, 120);

        _harness.Drag((80, 80), (290, 120), Modifiers.Shift);

        Assert.Equal(new HashSet<Guid> { _left.Id, _right.Id }, _harness.Session.Selection.ToHashSet());
    }

    [Fact]
    public void The_marquee_is_shown_while_dragging_and_goes_away_on_release()
    {
        Assert.Null(_harness.Session.Marquee);

        _harness.Session.PointerPressed(Press.Mouse(80, 80));
        _harness.Session.PointerMoved(Press.Mouse(20, 120));

        Assert.Equal(new Bounds(20, 80, 60, 40), _harness.Session.Marquee);
        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);

        _harness.Session.PointerReleased(Press.Mouse(20, 120));

        Assert.Null(_harness.Session.Marquee);
    }

    [Fact]
    public void A_cancelled_marquee_selects_nothing()
    {
        _harness.Session.PointerPressed(Press.Mouse(80, 80));
        _harness.Session.PointerMoved(Press.Mouse(310, 120));
        _harness.Session.PointerCanceled(Press.Mouse(310, 120));

        Assert.Empty(_harness.Session.Selection);
        Assert.Null(_harness.Session.Marquee);
    }

    [Fact]
    public void The_marquee_does_not_change_the_board()
    {
        _harness.Drag((80, 80), (310, 120));

        Assert.False(_harness.Session.Board.CanUndo);
    }
}
