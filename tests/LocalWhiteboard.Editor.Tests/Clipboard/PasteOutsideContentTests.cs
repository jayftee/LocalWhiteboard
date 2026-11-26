using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Clipboard;

/// <summary>
/// Ctrl+V takes, in order: a picture; picture files, as pictures 30 units apart; the marker, as the objects
/// copied in the app; any other text, as a new text at the view centre made as the Text tool makes one; and with none of
/// these, the objects copied in the app.
/// The canvas is 800 × 600 at 100%, so the view centre is (400, 300).
/// </summary>
public sealed class PasteOutsideContentTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public PasteOutsideContentTests()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));
        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));
        _harness.Session.SetTool(InkTool.Pen);
    }

    private IReadOnlyList<BoardObject> PastedObjects => [.. _harness.Session.Board.Objects.Skip(1)];

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_picture_wins_over_everything_else_and_becomes_a_picture_centred_on_the_view()
    {
        _harness.Clipboard.Content = new ClipboardContent
        {
            Picture = FakeImageDecoder.Encode(100, 50),
            Files = [FakeFile.Picture("a.png", 10, 10)],
            Text = "words",
        };

        Paste();

        var picture = Assert.IsType<PictureObject>(Assert.Single(PastedObjects));
        Assert.Equal(new Bounds(350, 275, 100, 50), picture.Frame);
    }

    [Fact]
    public void Picture_files_win_over_text_and_each_lands_30_units_further_down_and_right()
    {
        _harness.Clipboard.Content = new ClipboardContent
        {
            Files = [FakeFile.Picture("a.PNG", 100, 100), new FakeFile("notes.txt", [1, 2, 3]), FakeFile.Picture("b.webp", 40, 20)],
            Text = "words",
        };

        Paste();

        Assert.Collection(
            PastedObjects,
            first => Assert.Equal(new Bounds(350, 250, 100, 100), first.Frame),
            second => Assert.Equal(new Bounds(410, 320, 40, 20), second.Frame));
    }

    [Fact]
    public void Files_with_no_picture_among_them_paste_nothing_even_with_text_or_copied_objects()
    {
        _harness.Clipboard.Content = new ClipboardContent { Files = [new FakeFile("notes.txt", [1])], Text = "words" };

        Paste();

        Assert.Empty(PastedObjects);
    }

    [Fact]
    public void Other_text_becomes_a_text_like_a_placed_one_with_its_corner_at_the_view_centre_and_is_selected()
    {
        _harness.Session.PanelCommands.SetColor(Palettes.Main[2]);
        _harness.Session.PanelCommands.SetWidth(10f);
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Session.PanelCommands.ToggleBold();
        _harness.Session.SetTool(InkTool.Pen);
        _harness.Clipboard.Content = new ClipboardContent { Text = "hello" };

        Paste();

        var text = Assert.IsType<TextObject>(Assert.Single(PastedObjects));
        Assert.Equal(("hello", 400f, 300f, StrokeStyle.TextSize(10f)), (text.Text, text.X, text.Y, text.Size));
        Assert.Equal(Palettes.Main[2], text.Color);
        Assert.Equal(new TextStyle(Bold: true), text.Style);
        Assert.Equal([text.Id], _harness.Session.Selection);
    }

    [Fact]
    public void With_snap_on_text_pasted_at_a_view_centre_of_417_309_has_its_top_left_on_the_40_unit_grid_at_400_320()
    {
        _harness.Session.Viewport.PanTo(-17, -9);
        _harness.Session.ToggleSnap();
        _harness.Clipboard.Content = new ClipboardContent { Text = "hello" };

        Paste();

        var text = Assert.IsType<TextObject>(Assert.Single(PastedObjects));
        Assert.Equal((400f, 320f), (text.X, text.Y));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \r\n")]
    public void Blank_text_pastes_nothing_not_even_the_copied_objects(string blank)
    {
        _harness.Clipboard.Content = new ClipboardContent { Text = blank };

        Paste();

        Assert.Empty(PastedObjects);
    }

    [Fact]
    public void The_marker_text_pastes_the_objects_copied_in_the_app()
    {
        _harness.Clipboard.Content = new ClipboardContent { Text = "__local_whiteboard_objects__" };

        Paste();

        Assert.Equal(new Bounds(24, 24, 10, 10), Assert.Single(PastedObjects).Frame);
    }

    [Fact]
    public void With_nothing_the_board_can_use_on_the_clipboard_the_objects_copied_in_the_app_are_pasted()
    {
        _harness.Clipboard.Content = ClipboardContent.Empty;

        Paste();

        Assert.Equal(new Bounds(24, 24, 10, 10), Assert.Single(PastedObjects).Frame);
    }

    [Fact]
    public void A_pasted_picture_is_selected_and_the_tool_switches_to_Select()
    {
        _harness.Clipboard.Content = new ClipboardContent { Picture = FakeImageDecoder.Encode(100, 50) };

        Paste();

        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
        Assert.Equal([PastedObjects[0].Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_clipboard_that_cannot_be_read_gives_a_notice()
    {
        _harness.Clipboard.ReadFailure = new InvalidOperationException("The clipboard is busy.");

        Paste();

        Assert.Equal([("Paste failed: The clipboard is busy.", NoticeSeverity.Informational)], _harness.Notifier.Notices);
        Assert.Empty(PastedObjects);
    }

    [Fact]
    public void A_picture_file_that_cannot_be_read_gives_a_paste_notice()
    {
        _harness.Clipboard.Content = new ClipboardContent { Files = [new FakeFile("a.png", [], new IOException("The file is gone."))] };

        Paste();

        Assert.Equal([("Paste failed: The file is gone.", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public void A_clipboard_picture_that_cannot_be_decoded_gives_a_notice_that_it_could_not_be_added()
    {
        _harness.Clipboard.Content = new ClipboardContent { Picture = new byte[] { 1, 2, 3 } };

        Paste();

        Assert.Equal([("Could not add the picture: The bytes are not a picture.", NoticeSeverity.Informational)], _harness.Notifier.Notices);
        Assert.Same(InkTool.Pen, _harness.Session.ActiveTool);
    }

    private void Paste() => Assert.True(_harness.Session.KeyDown(new KeyInput(Key.V, Modifiers.Control)));
}
