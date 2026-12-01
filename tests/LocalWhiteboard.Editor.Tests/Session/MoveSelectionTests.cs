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

/// <summary>Dragging the selection with the Select tool: one undo step on release, snapped when snap is on, stopped at the workspace edge.</summary>
public sealed class MoveSelectionTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public MoveSelectionTests() => _harness.Session.SetTool(SelectTool.Instance);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_drag_on_an_object_moves_it_by_the_drag_and_commits_one_undo_step_on_release()
    {
        var box = Put(Boxes.Filled(100, 100, 50, 50));

        _harness.Session.PointerPressed(Press.Mouse(120, 120));
        _harness.Session.PointerMoved(Press.Mouse(150, 110));

        Assert.Equal(new Bounds(130, 90, 50, 50), Single(_harness.Session.ShownObjects).Bounds);
        Assert.Equal([box], _harness.Session.Board.Objects);

        _harness.Session.PointerReleased(Press.Mouse(150, 110));

        var moved = Single(_harness.Session.Board.Objects);
        Assert.Equal(new Bounds(130, 90, 50, 50), moved.Bounds);
        Assert.Equal(box.Id, moved.Id);
        Assert.Equal([box.Id], _harness.Session.Selection);
        _harness.Session.Board.Undo();
        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Escape_during_a_move_cancels_it_and_leaves_the_board_as_it_was()
    {
        var box = Put(Boxes.Filled(100, 100, 50, 50));

        _harness.Session.PointerPressed(Press.Mouse(120, 120));
        _harness.Session.PointerMoved(Press.Mouse(150, 110));
        _harness.Session.KeyDown(new KeyInput(Key.Escape));
        _harness.Session.PointerReleased(Press.Mouse(150, 110));

        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.Equal([box], _harness.Session.ShownObjects);
        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void Every_selected_object_moves_together_and_the_others_stay()
    {
        Put(Boxes.Filled(100, 100, 50, 50), Boxes.Filled(300, 100, 50, 50), Boxes.Filled(500, 100, 50, 50));
        _harness.Click(120, 120);
        _harness.Click(320, 120, Modifiers.Shift);

        _harness.Drag((320, 120), (330, 140));

        Assert.Equal(
            [new Bounds(110, 120, 50, 50), new Bounds(310, 120, 50, 50), new Bounds(500, 100, 50, 50)],
            _harness.Session.Board.Objects.Select(boardObject => boardObject.Bounds));
    }

    [Fact]
    public void A_press_and_release_without_a_move_commits_nothing()
    {
        Put(Boxes.Filled(100, 100, 50, 50));

        _harness.Click(120, 120);

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_drag_that_ends_where_it_began_commits_nothing()
    {
        Put(Boxes.Filled(100, 100, 50, 50));

        _harness.Session.PointerPressed(Press.Mouse(120, 120));
        _harness.Session.PointerMoved(Press.Mouse(200, 200));
        _harness.Session.PointerMoved(Press.Mouse(120, 120));
        _harness.Session.PointerReleased(Press.Mouse(120, 120));

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_drag_is_measured_on_the_board_so_it_follows_the_zoom()
    {
        Put(Boxes.Filled(100, 100, 50, 50));
        _harness.Session.Viewport.Show(new BoardView(0, 0, 2f));

        _harness.Drag((240, 240), (260, 300));

        Assert.Equal(new Bounds(110, 130, 50, 50), Single(_harness.Session.Board.Objects).Bounds);
    }

    [Fact]
    public void With_snap_on_the_top_left_of_the_frames_goes_to_the_nearest_grid_point_leaving_out_the_line_width()
    {
        var box = Put(Outlined(105, 103, 50, 50, lineWidth: 10f));
        _harness.Session.ToggleSnap();

        _harness.Drag((105, 120), (115, 130));

        var moved = Single(_harness.Session.Board.Objects);
        Assert.Equal(new Bounds(120, 120, 50, 50), moved.Frame);
        Assert.Equal(box.Frame.Width, moved.Frame.Width);
    }

    [Fact]
    public void With_snap_on_a_group_keeps_its_shape_and_its_shared_top_left_goes_to_the_grid()
    {
        Put(Boxes.Filled(105, 103, 50, 50), Boxes.Filled(200, 190, 50, 50));
        _harness.Session.ToggleSnap();
        _harness.Click(120, 120);
        _harness.Click(220, 210, Modifiers.Shift);

        _harness.Drag((120, 120), (130, 130));

        Assert.Equal(
            [new Bounds(120, 120, 50, 50), new Bounds(215, 207, 50, 50)],
            _harness.Session.Board.Objects.Select(boardObject => boardObject.Frame));
    }

    [Fact]
    public void The_move_stops_where_the_selection_meets_the_workspace_edge()
    {
        Put(Boxes.Filled(49_900, 0, 50, 50));
        _harness.Session.Viewport.Show(new BoardView(-49_500, 300, 1f));

        _harness.Drag((425, 325), (600, 325));

        Assert.Equal(new Bounds(49_950, 0, 50, 50), Single(_harness.Session.Board.Objects).Bounds);
    }

    [Fact]
    public void The_move_stops_at_the_edge_by_the_drawn_bounds_including_the_line_width()
    {
        Put(Outlined(-49_900, 0, 50, 50, lineWidth: 10f));
        _harness.Session.Viewport.Show(new BoardView(50_300, 300, 1f));

        _harness.Drag((410, 325), (0, 325));

        Assert.Equal(-50_000f, Single(_harness.Session.Board.Objects).Bounds.X);
    }

    [Fact]
    public void A_cancelled_move_leaves_the_board_as_it_was()
    {
        var box = Put(Boxes.Filled(100, 100, 50, 50));

        _harness.Session.PointerPressed(Press.Mouse(120, 120));
        _harness.Session.PointerMoved(Press.Mouse(200, 200));
        _harness.Session.PointerCanceled(Press.Mouse(200, 200));

        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.Equal([box], _harness.Session.ShownObjects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Moving_shows_the_move_cursor_and_the_Select_tool_shows_the_arrow()
    {
        Put(Boxes.Filled(100, 100, 50, 50));
        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);

        _harness.Session.PointerPressed(Press.Mouse(120, 120));

        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);
    }

    private static ShapeObject Outlined(float left, float top, float width, float height, float lineWidth) =>
        new(ShapeKind.Rectangle, new ShapeCorners(left, top, left + width, top + height), new ShapeAppearance(TestColors.Red, lineWidth, Fill: true));

    private static BoardObject Single(IReadOnlyList<BoardObject> objects) => Assert.Single(objects);

    private BoardObject Put(params BoardObject[] objects)
    {
        _harness.Session.Board.Reset(objects, TestBoards.NoAssets);
        return objects[0];
    }
}
