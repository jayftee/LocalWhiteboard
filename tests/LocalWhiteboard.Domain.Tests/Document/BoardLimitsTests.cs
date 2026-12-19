using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Document;

/// <summary>
/// The limits on objects and pen points. Refusals say why in plain words (the app shows that text in a banner), and removing
/// things is always allowed.
/// </summary>
[UseCulture("en-US")]
public sealed class BoardLimitsTests
{
    [Fact]
    public void The_documented_numbers_are_the_ones_in_the_code()
    {
        Assert.Equal(50_000, BoardLimits.MaxObjects);
        Assert.Equal(4_000_000, BoardLimits.MaxPoints);
        Assert.Equal(50_000, BoardLimits.MaxPointsPerStroke);
        Assert.Equal(100, BoardLimits.MaxNodesBetweenEnds);
        Assert.Equal(128L * 1024 * 1024, BoardLimits.MaxPictureBytes);
        Assert.Equal(32L * 1024 * 1024, BoardLimits.MaxSinglePictureBytes);
        Assert.Equal(400L * 1024 * 1024, BoardLimits.MaxFileBytes);
        Assert.Equal(50_000f, BoardLimits.WorkspaceExtent);
    }

    [Fact]
    public void A_board_can_hold_exactly_the_most_objects_and_one_more_is_refused()
    {
        var (board, messages) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects - 1));

        Assert.True(board.Add(TestBoards.Dot()));
        Assert.Equal(BoardLimits.MaxObjects, board.Objects.Count);
        Assert.False(board.Add(TestBoards.Dot()));

        Assert.Equal(BoardLimits.MaxObjects, board.Objects.Count);
        Assert.Equal(BoardLimits.MaxObjects, board.Usage.Objects);
        Assert.Single(messages);
    }

    [Fact]
    public void The_refusal_explains_in_words_what_is_full_and_what_the_limit_is()
    {
        var (board, messages) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects));

        board.Add(TestBoards.Dot());

        Assert.Equal(
            "This board is full: it already has 50,000 pieces, which is the most it can hold (50,000). Delete something or start a new board.",
            Assert.Single(messages));
    }

    [Fact]
    public void A_change_that_adds_several_objects_at_once_is_refused_whole_not_partly()
    {
        var (board, _) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects - 3));

        var accepted = board.Commit([.. board.Objects, .. TestBoards.Dots(5)]);

        Assert.False(accepted);
        Assert.Equal(BoardLimits.MaxObjects - 3, board.Objects.Count);
    }

    [Fact]
    public void A_change_that_adds_and_removes_objects_is_judged_by_the_total_it_leaves()
    {
        var (board, _) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects));

        BoardObject[] swappedObjects = [.. board.Objects.Skip(5), .. TestBoards.Dots(5)];

        Assert.True(board.Commit(swappedObjects));
        Assert.Equal(BoardLimits.MaxObjects, board.Objects.Count);
    }

    [Fact]
    public void Removing_objects_from_a_full_board_is_always_allowed_and_adding_works_again_afterwards()
    {
        var (board, _) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects));

        Assert.True(board.Commit([.. board.Objects.Skip(10)]));
        Assert.Equal(BoardLimits.MaxObjects - 10, board.Objects.Count);
        Assert.True(board.Add(TestBoards.Dot()));
        Assert.True(board.Add(TestBoards.Dot()));
    }

    [Fact]
    public void A_board_already_over_the_limit_can_shrink_or_stay_the_same_size_but_not_grow()
    {
        var (board, _) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects + 5));

        Assert.False(board.Add(TestBoards.Dot()));
        Assert.True(board.Commit([.. board.Objects.Reverse()]));
        Assert.True(board.Commit([.. board.Objects.Skip(1)]));
        Assert.Equal(BoardLimits.MaxObjects + 4, board.Objects.Count);
    }

    [Fact]
    public void Points_are_counted_over_all_strokes_and_only_strokes_have_them()
    {
        BoardObject[] objects = [TestBoards.Stroke(7), TestBoards.Stroke(3), TestBoards.Line(), TestBoards.Picture("asset")];

        var usage = BoardUsage.Of(objects);

        Assert.Equal(new BoardUsage(4, 10), usage);
    }

    [Fact]
    public void A_multi_line_from_a_file_with_too_many_nodes_can_be_reshaped_but_not_given_more()
    {
        var overfull = WithNodesBetween(150);
        var (board, messages) = FullBoardWith([overfull]);
        Assert.Equal(50, board.Usage.SurplusNodes);

        Assert.True(board.Commit([overfull.WithNodeMoved(1, (1, 5))]));
        Assert.Empty(messages);

        Assert.False(board.Commit([overfull.WithNodeAdded(1, (1, 5))]));
        Assert.Single(messages);
    }

    [Fact]
    public void A_board_can_hold_exactly_the_most_points_and_one_more_is_refused_with_its_own_message()
    {
        var (board, messages) = FullBoardWith([TestBoards.BlankStroke(BoardLimits.MaxPoints.ToInt() - 1)]);

        Assert.True(board.Add(TestBoards.Dot()));
        Assert.Equal(BoardLimits.MaxPoints, board.Usage.Points);
        Assert.False(board.Add(TestBoards.Dot()));

        Assert.Equal(
            "This board is full: its pen strokes are as detailed as it can hold (4,000,000 points). Delete something or start a new board.",
            Assert.Single(messages));
    }

    [Fact]
    public void Making_a_stroke_longer_on_a_full_board_is_refused_and_making_it_shorter_is_allowed()
    {
        var stroke = TestBoards.BlankStroke(BoardLimits.MaxPoints.ToInt());
        var (board, _) = FullBoardWith([stroke]);

        var longer = TestBoards.BlankStroke(BoardLimits.MaxPoints.ToInt() + 1);
        var shorter = TestBoards.BlankStroke(BoardLimits.MaxPoints.ToInt() - 1);

        Assert.False(board.Commit([longer]));
        Assert.Same(stroke, board.Objects[0]);
        Assert.True(board.Commit([shorter]));
    }

    [Fact]
    public void Clearing_a_board_that_is_at_the_points_limit_is_allowed()
    {
        var (board, _) = FullBoardWith([TestBoards.BlankStroke(BoardLimits.MaxPoints.ToInt())]);

        Assert.True(board.Commit([]));
        Assert.Equal(0, board.Usage.Points);
    }

    [Fact]
    public void A_refused_change_changes_nothing_and_does_not_throw_away_the_redo_steps()
    {
        var (board, _) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects - 1));
        board.Add(TestBoards.Dot());
        board.Undo();
        Assert.True(board.CanRedo);
        var changes = 0;
        board.Changed += (_, _) => changes++;

        var accepted = board.Commit([.. board.Objects, .. TestBoards.Dots(3)]);

        Assert.False(accepted);
        Assert.True(board.CanRedo, "a refused change must not erase the redo history");
        Assert.Equal(0, changes);
        Assert.Equal(BoardLimits.MaxObjects - 1, board.Usage.Objects);
    }

    [Fact]
    public void A_refused_change_leaves_no_step_to_undo()
    {
        var (board, _) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects));

        board.Add(TestBoards.Dot());

        Assert.False(board.CanUndo);
    }

    [Fact]
    public void A_refused_change_does_not_break_a_run_of_steps_under_one_key()
    {
        var board = TestBoards.WithObjects(TestBoards.Dots(BoardLimits.MaxObjects - 1));
        board.Add(TestBoards.Dot());
        board.Commit([.. board.Objects.Skip(1)], coalesceKey: "nudge");
        board.Commit([.. board.Objects, .. TestBoards.Dots(10)], coalesceKey: "nudge");
        board.Commit([.. board.Objects.Skip(1)], coalesceKey: "nudge");

        board.Undo();

        Assert.Equal(BoardLimits.MaxObjects, board.Objects.Count);
    }

    [Fact]
    public void Undo_and_redo_keep_the_usage_in_step_with_the_objects()
    {
        var (board, _) = FullBoardWith(TestBoards.Dots(BoardLimits.MaxObjects));
        Assert.True(board.Commit([.. board.Objects.Skip(10)]));
        Assert.True(board.Add(TestBoards.Dot()));
        Assert.True(board.Add(TestBoards.Dot()));

        board.Undo();
        board.Undo();
        board.Undo();
        Assert.Equal(BoardLimits.MaxObjects, board.Usage.Objects);
        Assert.Equal(board.Objects.Count, board.Usage.Objects);

        board.Redo();
        Assert.Equal(BoardLimits.MaxObjects - 10, board.Usage.Objects);
        Assert.Equal(board.Objects.Count, board.Usage.Objects);
    }

    [Fact]
    public void Steps_coalesced_under_one_key_are_judged_against_the_board_as_it_was_before_the_first_of_them()
    {
        var board = TestBoards.WithObjects(TestBoards.Dots(BoardLimits.MaxObjects - 1));
        board.Add(TestBoards.Dot());
        Assert.True(board.Commit([.. board.Objects.Skip(1)], coalesceKey: "nudge"));
        Assert.True(board.Commit([.. board.Objects.Skip(1)], coalesceKey: "nudge"));
        var usageAfterCoalescing = board.Usage.Objects;

        var refused = board.Commit([.. board.Objects, .. TestBoards.Dots(10)], coalesceKey: "nudge");

        Assert.False(refused);
        Assert.Equal(usageAfterCoalescing, board.Usage.Objects);
        Assert.Equal(board.Objects.Count, board.Usage.Objects);
    }

    [Theory]
    [InlineData(0, "0 KB")]
    [InlineData(1024, "1 KB")]
    [InlineData((1024 * 1024) - 1, "1024 KB")]
    [InlineData(1024 * 1024, "1 MB")]
    [InlineData(400L * 1024 * 1024, "400 MB")]
    public void Sizes_are_described_in_kilobytes_below_a_megabyte_and_megabytes_above(long bytes, string expected) =>
        Assert.Equal(expected, BoardLimits.Describe(bytes));

    private static (Board Board, List<string> Messages) FullBoardWith(IReadOnlyList<BoardObject> objects)
    {
        var board = TestBoards.WithObjects(objects);
        var messages = new List<string>();
        board.LimitReached += (_, reached) => messages.Add(reached.Message);
        return (board, messages);
    }

    private static MultiLineObject WithNodesBetween(int count) => new(
        ShapeKind.MultiLine,
        new ShapeCorners(0, 0, 1000, 0),
        [.. Enumerable.Range(1, count).Select(step => (X: (float)step, Y: 0f))],
        new ShapeAppearance(TestColors.Red, 4f, Fill: false));
}
