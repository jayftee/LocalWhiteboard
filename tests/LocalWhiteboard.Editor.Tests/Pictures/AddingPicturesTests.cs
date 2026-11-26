using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Pictures;

/// <summary>
/// A picture is decoded, shrunk to 2,400 px when bigger, fitted to at most 500 units, centred on its target, put on the grid
/// with snap on, and kept inside the workspace. It is then selected and the tool switches to Select. The Image tool's
/// picker, a drop and a paste all add pictures this way.
/// </summary>
public sealed class AddingPicturesTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    private PictureObject OnlyPicture => Assert.IsType<PictureObject>(Assert.Single(_harness.Session.Board.Objects));

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(1000, 500, 500f, 250f)]
    [InlineData(300, 900, 166.66667f, 500f)]
    [InlineData(120, 80, 120f, 80f)]
    public void A_picture_is_at_most_500_units_on_its_longer_side_and_never_enlarged(int width, int height, float boardWidth, float boardHeight)
    {
        Drop((400, 300), FakeFile.Picture("a.png", width, height));

        var frame = OnlyPicture.Frame;
        Assert.Equal(boardWidth, frame.Width, 3);
        Assert.Equal(boardHeight, frame.Height, 3);
        Assert.Equal((400f, 300f), frame.Middle);
    }

    [Fact]
    public void A_picture_over_2400_px_is_stored_shrunk_by_the_decoder()
    {
        Drop((400, 300), FakeFile.Picture("big.jpg", 4800, 1200));

        Assert.Equal([2400], _harness.ImageDecoder.LargestSidesAsked);
        Assert.Equal(FakeImageDecoder.Encode(2400, 600), _harness.Session.Board.Assets[OnlyPicture.AssetId]);
        Assert.Equal(new Bounds(150, 237.5f, 500, 125), OnlyPicture.Frame);
    }

    [Fact]
    public void With_snap_on_the_pictures_top_left_corner_goes_to_the_grid()
    {
        _harness.Session.ToggleSnap();

        Drop((400, 300), FakeFile.Picture("a.png", 100, 50));

        Assert.Equal(new Bounds(360, 280, 100, 50), OnlyPicture.Frame);
    }

    [Fact]
    public void A_picture_near_the_workspace_edge_is_kept_inside_it()
    {
        _harness.Session.Viewport.PanTo(-49_500, 50_200);

        Drop((400, 300), FakeFile.Picture("a.png", 400, 400));

        var frame = OnlyPicture.Frame;
        Assert.Equal((BoardLimits.WorkspaceExtent - 400, -BoardLimits.WorkspaceExtent), (frame.X, frame.Y));
    }

    [Fact]
    public void An_added_picture_is_selected_alone_the_tool_switches_to_Select_and_it_is_one_undo_step()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));
        _harness.Session.SetTool(ShapeTool.Instance);

        Drop((400, 300), FakeFile.Picture("a.png", 100, 50));

        var picture = _harness.Session.Board.Objects[^1];
        Assert.Equal([picture.Id], _harness.Session.Selection);
        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
        _harness.Session.Board.Undo();
        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void The_same_picture_twice_shares_one_stored_asset()
    {
        Drop((400, 300), FakeFile.Picture("a.png", 100, 50), FakeFile.Picture("again.png", 100, 50));

        Assert.Equal(2, _harness.Session.Board.Objects.Count);
        Assert.Single(_harness.Session.Board.Assets);
    }

    [Fact]
    public void A_picture_the_board_refuses_is_not_added_and_the_notice_gives_the_reason()
    {
        Drop((400, 300), new FakeFile("huge.png", FakeImageDecoder.Encode(100, 100, paddedTo: checked((int)BoardLimits.MaxSinglePictureBytes) + 1)));

        Assert.Empty(_harness.Session.Board.Objects);
        var (message, severity) = Assert.Single(_harness.Notifier.Notices);
        Assert.Contains("the most one picture can be", message, StringComparison.Ordinal);
        Assert.Equal(NoticeSeverity.Warning, severity);
    }

    [Fact]
    public void Dropped_pictures_land_from_the_drop_point_on_the_board_30_units_apart_at_any_zoom()
    {
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);

        Drop((200, 100), FakeFile.Picture("a.png", 20, 20), new FakeFile("readme.md", [1]), FakeFile.Picture("b.gif", 20, 20));

        Assert.Collection(
            _harness.Session.Board.Objects,
            first => Assert.Equal((100f, 50f), first.Frame.Middle),
            second => Assert.Equal((130f, 80f), second.Frame.Middle));
    }

    [Fact]
    public void A_dropped_board_file_is_opened_after_the_pictures_before_it_and_the_files_after_it_are_ignored()
    {
        var board = _harness.Folders.SaveBoard("boards", "Plan.LocalWhiteboard", new BoardDocument([Boxes.Filled(0, 0, 10, 10)], TestBoards.NoAssets));
        _harness.Dialogs.ConfirmAnswer = false;

        Drop((400, 300), FakeFile.Picture("a.png", 20, 20), new FakeFile(board, []), FakeFile.Picture("b.png", 20, 20));

        Assert.IsType<PictureObject>(Assert.Single(_harness.Session.Board.Objects));
        Assert.Equal("Open another board?", Assert.Single(_harness.Dialogs.Confirmations).Question.Title);
    }

    [Fact]
    public void A_board_file_dropped_alone_opens_in_place_of_the_board()
    {
        var shape = Boxes.Filled(0, 0, 10, 10);
        var board = _harness.Folders.SaveBoard("boards", "Plan.localwhiteboard", new BoardDocument([shape], TestBoards.NoAssets));

        Drop((400, 300), new FakeFile(board, []));

        Assert.Equal(board, _harness.Session.Document.FilePath);
        Assert.Equal(shape.Frame, Assert.Single(_harness.Session.Board.Objects).Frame);
    }

    [Fact]
    public void A_dropped_file_that_cannot_be_read_gives_a_drop_notice()
    {
        Drop((400, 300), new FakeFile("a.png", [], new IOException("Access denied.")));

        Assert.Equal([("Drop failed: Access denied.", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public void A_click_with_the_Image_tool_adds_the_picked_pictures_from_the_click_on()
    {
        _harness.FileDialogs.PicturesToPick = [FakeFile.Picture("a.png", 20, 20), FakeFile.Picture("b.png", 20, 20)];
        _harness.Session.SetTool(ImageTool.Instance);

        _harness.Click(100, 200);

        Assert.Equal(1, _harness.FileDialogs.PickersOpened);
        Assert.Collection(
            _harness.Session.Board.Objects,
            first => Assert.Equal((100f, 200f), first.Frame.Middle),
            second => Assert.Equal((130f, 230f), second.Frame.Middle));
        Assert.Equal([_harness.Session.Board.Objects[1].Id], _harness.Session.Selection);
        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void The_Image_tool_opens_the_picker_on_release_not_on_press()
    {
        _harness.Session.SetTool(ImageTool.Instance);

        _harness.Session.PointerPressed(Press.Mouse(100, 200));
        Assert.Equal(0, _harness.FileDialogs.PickersOpened);
        _harness.Session.PointerReleased(Press.Mouse(100, 200));
        Assert.Equal(1, _harness.FileDialogs.PickersOpened);
    }

    [Fact]
    public void Cancelling_the_picker_adds_nothing_and_keeps_the_Image_tool()
    {
        _harness.Session.SetTool(ImageTool.Instance);

        _harness.Click(100, 200);

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Same(ImageTool.Instance, _harness.Session.ActiveTool);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void A_picker_or_a_picked_file_that_fails_gives_a_notice_that_the_picture_could_not_be_opened()
    {
        _harness.Session.SetTool(ImageTool.Instance);
        _harness.FileDialogs.Failure = new InvalidOperationException("No picker.");
        _harness.Click(100, 200);

        _harness.FileDialogs.Failure = null;
        _harness.FileDialogs.PicturesToPick = [new FakeFile("a.png", [], new IOException("Gone."))];
        _harness.Click(100, 200);

        Assert.Equal(
            [("Could not open the picture: No picker.", NoticeSeverity.Informational), ("Could not open the picture: Gone.", NoticeSeverity.Informational)],
            _harness.Notifier.Notices);
    }

    [Fact]
    public void I_picks_the_Image_tool_which_clears_the_selection()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));

        _harness.Session.KeyDown(new KeyInput(Key.I));

        Assert.Same(ImageTool.Instance, _harness.Session.ActiveTool);
        Assert.Empty(_harness.Session.Selection);
    }

    private void Drop((float X, float Y) position, params IExternalFile[] files) =>
        Assert.True(_harness.Session.Pictures.DropAsync(files, position).IsCompletedSuccessfully);
}
