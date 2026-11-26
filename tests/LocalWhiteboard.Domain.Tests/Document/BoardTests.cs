using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Document;

/// <summary>The board's history: commits, undo and redo, coalescing, and the events they raise.</summary>
public sealed class BoardTests
{
    [Fact]
    public void An_empty_board_has_no_content_bounds()
    {
        Assert.Null(new Board().ContentBounds());
        Assert.Null(Board.BoundsOf([]));
    }

    [Fact]
    public void The_content_bounds_hold_every_object()
    {
        var appearance = new ShapeAppearance(TestColors.Red, 0, Fill: false);
        var board = new Board();
        board.Add(new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(0, 0, 10, 10), appearance));
        board.Add(new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(100, 50, 120, 70), appearance));

        Near.Box(new Bounds(0, 0, 120, 70), board.ContentBounds()!.Value);
    }

    [Fact]
    public void Undo_and_redo_walk_the_history_and_a_new_change_drops_what_could_be_redone()
    {
        var board = new Board();
        board.Add(TestBoards.Dot(1));
        board.Add(TestBoards.Dot(2));

        board.Undo();
        Assert.Single(board.Objects);
        Assert.True(board.CanRedo);
        board.Redo();
        Assert.Equal(2, board.Objects.Count);

        board.Undo();
        board.Add(TestBoards.Dot(3));
        Assert.False(board.CanRedo);
        board.Redo();
        Assert.Equal(2, board.Objects.Count);
    }

    [Fact]
    public void Undo_and_redo_with_nothing_to_do_change_nothing_and_raise_nothing()
    {
        var board = new Board();
        var changes = 0;
        board.Changed += (_, _) => changes++;

        board.Undo();
        board.Redo();

        Assert.Equal(0, changes);
    }

    [Fact]
    public void The_history_keeps_the_last_200_steps()
    {
        var board = new Board();
        for (var index = 0; index < 250; index++)
        {
            board.Add(TestBoards.Dot(index));
        }

        var steps = 0;
        while (board.CanUndo)
        {
            board.Undo();
            steps++;
        }

        Assert.Equal(200 - 1, steps);
    }

    [Fact]
    public void Steps_under_one_key_coalesce_into_one_undo_step_and_a_different_key_starts_a_new_one()
    {
        var board = new Board();
        board.Add(TestBoards.Dot(0));
        for (var index = 1; index <= 5; index++)
        {
            board.Commit([TestBoards.Dot(index)], coalesceKey: "nudge");
        }

        board.Commit([TestBoards.Dot(99)], coalesceKey: "other");

        board.Undo();
        Assert.Equal(5f, FirstX(board));
        board.Undo();
        Assert.Equal(0f, FirstX(board));
    }

    [Fact]
    public void The_first_step_of_the_history_is_never_coalesced_into()
    {
        var board = new Board();
        board.Commit([TestBoards.Dot(1)], coalesceKey: "nudge");
        board.Commit([TestBoards.Dot(2)], coalesceKey: "nudge");

        board.Undo();

        Assert.Empty(board.Objects);
    }

    [Fact]
    public void Undo_and_redo_break_a_run_of_steps_under_one_key()
    {
        var board = new Board();
        board.Add(TestBoards.Dot(0));
        board.Commit([TestBoards.Dot(1)], coalesceKey: "nudge");
        board.Undo();
        board.Redo();
        board.Commit([TestBoards.Dot(2)], coalesceKey: "nudge");

        board.Undo();

        Assert.Equal(1f, FirstX(board));
    }

    [Fact]
    public void Changed_is_raised_by_every_commit_undo_redo_and_reset()
    {
        var board = new Board();
        var changes = 0;
        board.Changed += (_, _) => changes++;

        board.Add(TestBoards.Dot());
        board.Undo();
        board.Redo();
        board.Reset([], TestBoards.NoAssets);

        Assert.Equal(4, changes);
    }

    [Fact]
    public void Reset_gives_the_board_its_own_copy_of_the_list()
    {
        var objects = new List<BoardObject> { TestBoards.Dot() };
        var board = new Board();
        board.Reset(objects, TestBoards.NoAssets);

        objects.Add(TestBoards.Dot());

        Assert.Single(board.Objects);
    }

    [Fact]
    public void Reset_forgets_the_history()
    {
        var board = new Board();
        board.Add(TestBoards.Dot());
        board.Add(TestBoards.Dot());
        board.Undo();

        board.Reset([TestBoards.Dot()], TestBoards.NoAssets);

        Assert.False(board.CanUndo);
        Assert.False(board.CanRedo);
    }

    private static float FirstX(Board board) => ((StrokeObject)board.Objects[0]).Points[0].X;
}
