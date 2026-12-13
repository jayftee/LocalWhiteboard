using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Distribute: the two at the ends along the direction stay, and the rest move along it so that every gap between
/// neighbouring bounds is the same. It takes three, keeps the stacking order, and is exact even with snap on.
/// </summary>
public sealed class DistributeCommandTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _wide = Boxes.Filled(0, 100, 100, 50);
    private readonly ShapeObject _narrow = Boxes.Filled(150, 350, 20, 50);
    private readonly ShapeObject _middling = Boxes.Filled(200, 0, 60, 50);
    private readonly ShapeObject _square = Boxes.Filled(480, 200, 40, 40);

    public DistributeCommandTests()
    {
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([_wide, _narrow, _middling, _square], TestBoards.NoAssets);
    }

    private IReadOnlyList<BoardObject> Objects => _harness.Session.Board.Objects;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Horizontally_makes_the_gaps_across_equal_and_moves_nothing_up_or_down()
    {
        Pick(_wide, _narrow, _middling, _square);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        Assert.Equal(
            [_wide.Bounds, new Bounds(200, 350, 20, 50), new Bounds(320, 0, 60, 50), _square.Bounds],
            Objects.Select(boardObject => boardObject.Bounds));
    }

    [Fact]
    public void Vertically_makes_the_gaps_down_equal_and_moves_nothing_left_or_right()
    {
        Pick(_wide, _narrow, _middling, _square);

        _harness.Session.Commands.Distribute(DistributeDirection.Vertical);

        Assert.Equal(
            [new Bounds(0, 120, 100, 50), _narrow.Bounds, _middling.Bounds, new Bounds(480, 240, 40, 40)],
            Objects.Select(boardObject => boardObject.Bounds));
    }

    [Fact]
    public void The_pick_order_makes_no_difference_and_the_stacking_order_is_kept()
    {
        Pick(_square, _middling, _wide, _narrow);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        Assert.Equal([_wide.Id, _narrow.Id, _middling.Id, _square.Id], Objects.Select(boardObject => boardObject.Id));
        Assert.Equal([0f, 200f, 320f, 480f], Objects.Select(boardObject => boardObject.Bounds.X));
    }

    [Fact]
    public void When_there_is_not_room_neighbours_overlap_by_the_same_amount_without_a_warning()
    {
        var left = Boxes.Filled(0, 0, 100, 20);
        var between = Boxes.Filled(20, 30, 100, 20);
        var right = Boxes.Filled(120, 60, 100, 20);
        _harness.Session.Board.Reset([left, between, right], TestBoards.NoAssets);
        Pick(left, between, right);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        Assert.Equal([0f, 60f, 120f], Objects.Select(boardObject => boardObject.Bounds.X));
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void A_distribute_is_one_undo_step_and_doing_it_again_commits_nothing()
    {
        Pick(_wide, _narrow, _middling, _square);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);
        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);
        _harness.Session.Undo();

        Assert.Equal([_wide, _narrow, _middling, _square], Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Doing_it_again_commits_nothing_with_many_objects_far_from_the_origin()
    {
        var boxes = Enumerable.Range(0, 100)
            .Select(index => Boxes.Filled(40_000.3f + (index * 41.7f) + (index % 7), index * 3, 10.1f + (index % 5), 2))
            .ToArray<BoardObject>();
        _harness.Session.Board.Reset(boxes, TestBoards.NoAssets);
        _harness.Session.Commands.SelectAll();

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);
        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);
        _harness.Session.Undo();

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Snap_does_not_change_where_a_distribute_puts_things()
    {
        _harness.Session.ToggleSnap();
        Pick(_wide, _narrow, _square);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        Assert.Equal(280f, Objects[1].Bounds.X);
    }

    [Fact]
    public void A_turned_object_is_spaced_by_its_bounds()
    {
        var turned = Boxes.Filled(150, 0, 100, 20).Rotated((200, 10), MathF.PI / 2);
        _harness.Session.Board.Reset([_wide, turned, _square], TestBoards.NoAssets);
        Pick(_wide, turned, _square);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        Near.Equal(280f, Objects[1].Bounds.X);
    }

    [Fact]
    public void A_group_counts_as_one_and_moves_all_its_members_by_the_same_amount()
    {
        Pick(_narrow, _middling);
        _harness.Session.Commands.Group();
        Pick(_wide, _narrow, _square);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        Assert.Equal([0f, 235f, 285f, 480f], Objects.Select(boardObject => boardObject.Bounds.X));
        Assert.Equal([350f, 0f], Objects.Skip(1).Take(2).Select(boardObject => boardObject.Bounds.Y));
    }

    [Fact]
    public void A_group_and_one_object_are_only_two_so_nothing_happens()
    {
        Pick(_wide, _narrow);
        _harness.Session.Commands.Group();
        Pick(_wide, _square);

        Assert.False(_harness.Session.PanelState.CanDistribute);
        _harness.Session.Commands.Distribute(DistributeDirection.Vertical);

        Assert.Equal([_wide, _narrow, _middling, _square], Objects);
    }

    [Fact]
    public void The_panels_offer_distribute_from_three_picked_under_Select_and_Lasso()
    {
        Pick(_wide, _narrow);
        Assert.False(_harness.Session.PanelState.CanDistribute);

        Pick(_wide, _narrow, _square);
        Assert.True(_harness.Session.PanelState.CanDistribute);

        _harness.Session.SetTool(LassoTool.Instance);
        Assert.True(_harness.Session.PanelState.CanDistribute);
    }

    [Fact]
    public void A_long_object_between_two_ends_near_the_workspace_edge_that_would_reach_past_it_is_refused_with_a_warning()
    {
        var edge = BoardLimits.WorkspaceExtent;
        var first = Boxes.Filled(edge - 600, 0, 500, 50);
        var between = Boxes.Filled(edge - 600, 100, 600, 50);
        var last = Boxes.Filled(edge - 10, 200, 10, 50);
        _harness.Session.Board.Reset([first, between, last], TestBoards.NoAssets);
        _harness.Session.Commands.SelectAll();

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        Assert.Equal([first, between, last], Objects);
        Assert.Equal([("That would put something past the edge of the workspace.", NoticeSeverity.Warning)], _harness.Notifier.Notices);
    }

    private void Pick(params BoardObject[] boardObjects)
    {
        _harness.Session.Selection.Clear();
        foreach (var boardObject in boardObjects)
        {
            var (across, down) = boardObject.Bounds.Middle;
            _harness.Click(across, down, Modifiers.Control);
        }
    }
}
