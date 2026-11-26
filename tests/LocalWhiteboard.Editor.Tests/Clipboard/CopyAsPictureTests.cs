using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Clipboard;

/// <summary>
/// Ctrl+Shift+C copies the selection, or the whole board, as a picture with a 40-unit margin, at twice the size when that
/// fits and at most 4,000 px on a side. The sizes are the ones the UI driver Run-CopyPicture.ps1 checks: a 200 × 100
/// rectangle drawn 4 wide is a 204 × 104 box, so (204 + 80) × 2 by (104 + 80) × 2.
/// </summary>
public sealed class CopyAsPictureTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void The_selection_alone_is_copied_with_its_margin_at_twice_the_size()
    {
        var rectangle = Rectangle(0f);
        _harness.SelectOnNewBoard(rectangle, Boxes.Filled(500, 500, 50, 50));
        _harness.Session.Selection.Remove(_harness.Session.Board.Objects[1].Id);

        CopyAsPicture();

        var request = Assert.Single(_harness.PictureRenderer.Requests);
        Assert.Equal([rectangle], request.Objects);
        Assert.Equal((568, 368), (request.Layout.Width, request.Layout.Height));
        Assert.Equal(2f, request.Layout.Scale);
        Assert.Single(_harness.Clipboard.PicturesSet);
        Assert.Equal([("Copied the selection as a picture (568 × 368)", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public void A_rotated_rectangle_gives_a_picture_of_the_swapped_size()
    {
        _harness.SelectOnNewBoard(Rectangle(MathF.PI / 2));

        CopyAsPicture();

        Assert.Equal((368, 568), (_harness.PictureRenderer.Requests[0].Layout.Width, _harness.PictureRenderer.Requests[0].Layout.Height));
    }

    [Fact]
    public void With_nothing_selected_the_whole_board_is_copied_with_its_pictures()
    {
        _harness.Session.Board.Reset([Rectangle(0f), Boxes.Filled(500, 500, 50, 50)], TestBoards.NoAssets);

        CopyAsPicture();

        var request = Assert.Single(_harness.PictureRenderer.Requests);
        Assert.Equal(2, request.Objects.Count);
        Assert.Same(_harness.Session.Board.Assets, request.Assets);
        Assert.StartsWith("Copied the whole board as a picture (", _harness.Notifier.Notices[0].Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_board_too_big_for_4000_px_is_drawn_smaller_to_fit()
    {
        _harness.Session.Board.Reset([Boxes.Filled(0, 0, 20_000, 10_000)], TestBoards.NoAssets);

        CopyAsPicture();

        Assert.InRange(_harness.PictureRenderer.Requests[0].Layout.Width, 3_999, 4_001);
    }

    [Fact]
    public void An_empty_board_gives_a_notice_and_copies_nothing()
    {
        CopyAsPicture();

        Assert.Empty(_harness.PictureRenderer.Requests);
        Assert.Empty(_harness.Clipboard.PicturesSet);
        Assert.Equal([("There is nothing on the board to copy yet", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public void A_drawing_failure_gives_a_notice_and_leaves_the_clipboard_alone()
    {
        _harness.Session.Board.Reset([Rectangle(0f)], TestBoards.NoAssets);
        _harness.PictureRenderer.Failure = new InvalidOperationException("No graphics device.");

        CopyAsPicture();

        Assert.Empty(_harness.Clipboard.PicturesSet);
        Assert.Equal([("Could not copy the picture: No graphics device.", NoticeSeverity.Warning)], _harness.Notifier.Notices);
    }

    [Fact]
    public void Text_still_being_typed_is_committed_first_and_copied()
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(100, 100);
        _harness.Session.TextEdit.Type("typed");

        Assert.True(_harness.Session.Clipboard.CopyAsPictureAsync().IsCompletedSuccessfully);

        Assert.IsType<TextObject>(Assert.Single(Assert.Single(_harness.PictureRenderer.Requests).Objects));
    }

    [Fact]
    public void Ctrl_C_alone_puts_no_picture_on_the_clipboard()
    {
        _harness.SelectOnNewBoard(Rectangle(0f));

        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));

        Assert.Empty(_harness.PictureRenderer.Requests);
        Assert.Empty(_harness.Clipboard.PicturesSet);
    }

    [Fact]
    public void A_copied_picture_pasted_back_becomes_a_picture_on_the_board()
    {
        _harness.Session.Board.Reset([Rectangle(0f)], TestBoards.NoAssets);
        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control | Modifiers.Shift));
        _harness.Clipboard.Content = new ClipboardContent { Picture = FakeImageDecoder.Encode(568, 368) };

        _harness.Session.KeyDown(new KeyInput(Key.V, Modifiers.Control));

        Assert.IsType<PictureObject>(_harness.Session.Board.Objects[^1]);
    }

    private static ShapeObject Rectangle(float angle) =>
        new(ShapeKind.Rectangle, new ShapeCorners(100, 100, 300, 200), new ShapeAppearance(TestColors.Red, 4f, Fill: false), null, angle);

    private void CopyAsPicture() => Assert.True(_harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control | Modifiers.Shift)));
}
