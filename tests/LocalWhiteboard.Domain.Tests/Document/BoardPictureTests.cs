using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Document;

/// <summary>
/// The pictures' assets and their limit: 128 MB of pictures on the board, 32 MB each. Identical pictures are stored once, and
/// removed pictures are kept for undo until a new picture needs their room.
/// </summary>
[UseCulture("en-US")]
public sealed class BoardPictureTests
{
    private static readonly string[] _fourIds = ["a", "b", "c", "d"];

    [Fact]
    public void The_total_picture_limit_is_judged_on_the_encoded_size_and_is_exact()
    {
        var board = BoardHoldingPictureBytes(BoardLimits.MaxPictureBytes - 10);
        Assert.Equal(BoardLimits.MaxPictureBytes - 10, board.PictureBytesOnBoard);

        Assert.Null(board.PictureRefusal(new byte[10]));
        Assert.Equal(
            "The pictures on this board already take 128 MB, and 128 MB is the most a board can hold. Remove a picture first.",
            board.PictureRefusal(new byte[11]));
    }

    [Fact]
    public void One_picture_may_be_at_most_the_single_picture_limit_whatever_else_is_on_the_board()
    {
        var board = new Board();

        Assert.Null(board.PictureRefusal(new byte[BoardLimits.MaxSinglePictureBytes]));
        Assert.Equal(
            "This picture is 32 MB, and 32 MB is the most one picture can be. Use a smaller one.",
            board.PictureRefusal(new byte[BoardLimits.MaxSinglePictureBytes + 1]));
    }

    [Fact]
    public void The_limit_for_one_picture_is_a_quarter_of_the_total_so_four_biggest_pictures_fit_exactly() =>
        Assert.Equal(BoardLimits.MaxPictureBytes, 4 * BoardLimits.MaxSinglePictureBytes);

    [Fact]
    public void The_same_picture_added_twice_is_stored_and_counted_once()
    {
        var board = new Board();

        var first = board.AddAsset(new byte[1000]);
        var second = board.AddAsset(new byte[1000]);

        Assert.Equal(first, second);
        Assert.Equal(1000, board.AssetBytes);
        Assert.Single(board.Assets);
    }

    [Fact]
    public void A_pictures_id_is_the_hash_of_its_bytes()
    {
        var board = new Board();

        var id = board.AddAsset([1, 2, 3]);

        Assert.Equal("039058C6F2C0CB492C533B0A4D14EF77CC0F78ABCCCED5287D84A1A2011CFB81", id);
    }

    [Fact]
    public void Reset_counts_the_pictures_it_is_given_and_forgets_the_ones_held_before()
    {
        var board = new Board();
        board.AddAsset(new byte[700]);

        board.Reset([], new Dictionary<string, byte[]> { ["a"] = new byte[300], ["b"] = new byte[200] });

        Assert.Equal(500, board.AssetBytes);
        Assert.Equal(["a", "b"], board.Assets.Keys.Order());
    }

    [Fact]
    [Trait("Category", "Slow")]
    public void A_picture_that_is_already_held_is_not_refused_when_the_pictures_are_at_the_limit()
    {
        var pictures = Enumerable.Range(1, 4).Select(DistinctFullSizePicture).ToArray();
        var board = new Board();
        foreach (var picture in pictures)
        {
            Assert.True(board.Add(TestBoards.Picture(board.AddAsset(picture))));
        }

        Assert.Equal(BoardLimits.MaxPictureBytes, board.PictureBytesOnBoard);

        Assert.Null(board.PictureRefusal(pictures[2]));
        Assert.NotNull(board.PictureRefusal(new byte[1000]));
    }

    [Fact]
    public void Removing_pictures_from_the_board_gives_their_room_back_at_once()
    {
        var board = BoardWithFourFullSizePictures();
        Assert.NotNull(board.PictureRefusal([1]));

        Assert.True(board.Commit([.. board.Objects.Skip(1)]));

        Assert.Null(board.PictureRefusal(new byte[BoardLimits.MaxSinglePictureBytes]));
    }

    [Fact]
    public void Adding_a_picture_after_removing_others_lets_go_of_the_removed_ones_and_stays_within_the_limit()
    {
        var board = BoardWithFourFullSizePictures();
        board.Commit([]);

        var fresh = DistinctFullSizePicture(9);
        Assert.Null(board.PictureRefusal(fresh));
        var id = board.AddAsset(fresh);
        Assert.True(board.Add(TestBoards.Picture(id)));

        Assert.Equal(BoardLimits.MaxSinglePictureBytes, board.AssetBytes);
        Assert.Equal(BoardLimits.MaxSinglePictureBytes, board.PictureBytesOnBoard);
    }

    [Fact]
    public void Undo_still_brings_a_removed_picture_back_when_nothing_has_needed_its_room()
    {
        var board = new Board();
        var id = board.AddAsset(new byte[5_000]);
        board.Add(TestBoards.Picture(id));
        board.Commit([]);

        board.Undo();

        var picture = Assert.IsType<PictureObject>(Assert.Single(board.Objects));
        Assert.Equal(5_000, board.Assets[picture.AssetId].Length);
    }

    [Fact]
    public void When_room_is_needed_the_undo_steps_that_showed_a_removed_picture_are_dropped_and_the_rest_kept()
    {
        var board = new Board();
        board.Reset([], FourFullSizeAssets());
        var shape = TestBoards.Line();
        board.Add(shape);
        board.Commit([.. board.Objects, .. _fourIds.Select(TestBoards.Picture)]);
        board.Commit([shape]);
        var changes = 0;
        board.Changed += (_, _) => changes++;

        board.AddAsset([1, 2, 3]);

        Assert.Equal(1, changes);
        Assert.Equal(3, board.AssetBytes);
        board.Undo();
        Assert.Equal([shape], board.Objects);
        board.Undo();
        Assert.Empty(board.Objects);
        Assert.False(board.CanUndo);
    }

    [Fact]
    public void Releasing_removed_pictures_that_no_step_shows_raises_nothing()
    {
        var board = new Board();
        board.Reset([], FourFullSizeAssets());
        var changes = 0;
        board.Changed += (_, _) => changes++;

        board.AddAsset([1, 2, 3]);

        Assert.Equal(0, changes);
        Assert.Equal(3, board.AssetBytes);
    }

    [Fact]
    public void Pictures_on_the_board_are_never_released_to_make_room()
    {
        var board = BoardWithFourFullSizePictures();

        board.AddAsset([1, 2, 3]);

        Assert.Equal(BoardLimits.MaxPictureBytes + 3, board.AssetBytes);
        Assert.Equal(5, board.Assets.Count);
    }

    [Fact]
    public void A_picture_refused_for_the_object_limit_does_not_keep_the_picture_budget_busy()
    {
        var board = TestBoards.WithObjects(TestBoards.Dots(BoardLimits.MaxObjects));
        var id = board.AddAsset(new byte[BoardLimits.MaxSinglePictureBytes]);
        Assert.False(board.Add(TestBoards.Picture(id)));

        Assert.Equal(0, board.PictureBytesOnBoard);
        Assert.Null(board.PictureRefusal(new byte[BoardLimits.MaxSinglePictureBytes]));
    }

    private static byte[] DistinctFullSizePicture(int mark)
    {
        var data = new byte[BoardLimits.MaxSinglePictureBytes];
        data[0] = (byte)mark;
        return data;
    }

    /// <summary>Four assets of the most one picture can be, sharing one array so the test needs little memory.</summary>
    private static Dictionary<string, byte[]> FourFullSizeAssets()
    {
        var shared = new byte[BoardLimits.MaxSinglePictureBytes];
        return _fourIds.ToDictionary(id => id, _ => shared);
    }

    private static Board BoardWithFourFullSizePictures()
    {
        var board = new Board();
        board.Reset([.. _fourIds.Select(TestBoards.Picture)], FourFullSizeAssets());
        return board;
    }

    /// <summary>A board holding exactly <paramref name="bytes"/> of pictures, all on the board, built from a few shared arrays.</summary>
    private static Board BoardHoldingPictureBytes(long bytes)
    {
        var shared = new byte[BoardLimits.MaxSinglePictureBytes];
        var assets = new Dictionary<string, byte[]>();
        for (var remaining = bytes; remaining > 0; remaining -= shared.Length)
        {
            assets[$"held{assets.Count}"] = remaining >= shared.Length ? shared : new byte[remaining];
        }

        var board = new Board();
        board.Reset([.. assets.Keys.Select(TestBoards.Picture)], assets);
        return board;
    }
}
