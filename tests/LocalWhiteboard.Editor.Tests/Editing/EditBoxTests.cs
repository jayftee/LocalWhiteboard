using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Editing;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Editing;

/// <summary>
/// The session tells the window where the edit box goes, on the board, so the window only positions it. The fake measurer
/// makes "abc" at 18 units 37 wide (three characters of 9, and 10 of margin) and 22.5 tall.
/// </summary>
public sealed class EditBoxTests : IDisposable
{
    private const float Size = 18f;

    private readonly SessionHarness _harness = new();
    private readonly List<EditBoxChangedEventArgs> _changes = [];

    public EditBoxTests() => _harness.Session.EditBoxChanged += (_, change) => _changes.Add(change);

    private EditBox Box => _harness.Session.TextEdit.Box ?? throw new InvalidOperationException("no edit box");

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void There_is_no_edit_box_with_no_edit_open()
    {
        Assert.Null(_harness.Session.TextEdit.Box);
    }

    [Fact]
    public void A_left_aligned_text_gets_a_box_at_its_corner_at_least_120_pixels_wide_and_28_more_than_the_text()
    {
        Edit(Text("abc"));

        Near.Box(new Bounds(10, 20, 120, 28.5f), Box.Box);
        Assert.False(Box.Wraps);
        Near.Equal(Size, Box.FontSize);
        Assert.Equal(0f, Box.Padding);

        _harness.Session.TextEdit.Type(new string('w', 20));
        Near.Box(new Bounds(10, 20, (20 * 9) + 10 + 28, 28.5f), Box.Box);
    }

    [Theory]
    [InlineData(TextAlign.Center)]
    [InlineData(TextAlign.Right)]
    public void A_centred_or_right_aligned_text_gets_a_box_that_hugs_it_with_12_pixels_to_spare(TextAlign align)
    {
        Edit(Text("abc", new TextStyle(Align: align)));

        Near.Box(new Bounds(10, 20, 37 + 12, 28.5f), Box.Box);
        Assert.Equal(align, Box.Style.Align);
    }

    [Fact]
    public void A_wrapped_text_is_edited_at_its_wrap_width_plus_2_pixels_and_wraps()
    {
        Edit(Text("abc", wrapWidth: 130f));

        Near.Box(new Bounds(10, 20, 132, 28.5f), Box.Box);
        Assert.True(Box.Wraps);
    }

    [Fact]
    public void The_box_is_at_least_one_and_a_half_lines_tall_and_6_pixels_taller_than_the_text()
    {
        Edit(Text("abc", wrapWidth: 30f));

        Near.Equal((2 * Size * 1.25f) + 6, Box.Box.Height);
    }

    [Fact]
    public void The_pixel_margins_stay_the_same_on_the_screen_at_any_zoom()
    {
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);
        Edit(Text("abc"));

        Near.Box(new Bounds(10, 20, 60, 27), Box.Box);
        Near.Equal(Size, Box.FontSize);
        Near.Point((18.5f / 60, 11.25f / 27), Box.Pivot);
    }

    [Fact]
    public void The_font_is_never_smaller_than_one_pixel_on_the_screen()
    {
        _harness.Session.Viewport.ZoomAt((0, 0), 0.01f);
        Edit(Text("abc"));

        Near.Equal(1f / _harness.Session.Viewport.View.Scale, Box.FontSize);
    }

    [Fact]
    public void An_upright_text_turns_about_the_middle_of_the_text_not_of_the_box()
    {
        Edit(Text("abc"));

        Assert.Equal(0f, Box.Angle);
        Near.Point((18.5f / 120, 11.25f / 28.5f), Box.Pivot);
    }

    [Fact]
    public void A_rotated_text_gets_its_angle_and_keeps_its_top_left_corner_on_the_board_as_it_grows()
    {
        var text = Text("abc", angle: 0.5f);
        var corner = GeometryMath.Rotate((text.X, text.Y), text.Middle, text.Angle);
        Edit(text);

        _harness.Session.TextEdit.Type("abcdefghij");

        Assert.Equal(0.5f, Box.Angle);
        var grown = text.WithText("abcdefghij");
        Near.Point((grown.X, grown.Y), (Box.Box.X, Box.Box.Y));
        var (width, height) = (grown.Frame.Width, grown.Frame.Height);
        Near.Point(corner, GeometryMath.Rotate((Box.Box.X, Box.Box.Y), (Box.Box.X + (width / 2), Box.Box.Y + (height / 2)), Box.Angle));
        Near.Point((width / 2 / Box.Box.Width, height / 2 / Box.Box.Height), Box.Pivot);
    }

    [Fact]
    public void A_text_is_written_in_its_own_colour_on_no_background()
    {
        Edit(Text("abc"));

        Assert.Equal(TestColors.Red, Box.TextColor);
        Assert.Null(Box.Background);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.7f)]
    public void A_note_is_edited_in_its_frame_with_its_padding_turning_about_its_middle(float angle)
    {
        var note = new NoteObject("words", new Bounds(10, 20, 100, 60), new NoteAppearance(TestColors.Yellow, 24f, new TextStyle(Italic: true)), null, angle);
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);
        Edit(note);

        Assert.Equal(note.Frame, Box.Box);
        Assert.Equal(NoteObject.Padding, Box.Padding);
        Near.Equal(24f, Box.FontSize);
        Assert.True(Box.Wraps);
        Assert.Equal(angle, Box.Angle);
        Assert.Equal((0.5f, 0.5f), Box.Pivot);
        Assert.Equal(new TextStyle(Italic: true), Box.Style);
        Assert.Equal(new Rgb(0x22, 0x22, 0x22), Box.TextColor);
        Assert.Equal(TestColors.Yellow, Box.Background);
        Assert.Equal("words", Box.Text);
    }

    [Fact]
    public void Opening_the_box_says_so_with_the_words_to_show()
    {
        Edit(Text("abc"));

        var opened = Assert.Single(_changes);
        Assert.True(opened.Opened);
        Assert.Equal("abc", opened.Box!.Text);
    }

    [Fact]
    public void Typing_a_style_change_and_a_zoom_move_the_box()
    {
        Edit(Text("abc"));

        _harness.Session.TextEdit.Type("abcd");
        _harness.Session.PanelCommands.AlignText(TextAlign.Center);
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);

        Assert.Equal(4, _changes.Count);
        Assert.All(_changes.Skip(1), change => Assert.False(change.Opened));
        Assert.Equal(TextAlign.Center, _changes[^1].Box!.Style.Align);
        Assert.Equal("abcd", _changes[^1].Box!.Text);
    }

    [Fact]
    public void Committing_closes_the_box_and_tells_the_panels_and_canvas()
    {
        Edit(Text("abc"));
        _harness.ForgetEvents();

        _harness.Session.TextEdit.Commit();

        Assert.Null(_changes[^1].Box);
        Assert.False(_changes[^1].Opened);
        Assert.True(_harness.PanelChanges > 0);
        Assert.True(_harness.Redraws > 0);
    }

    [Fact]
    public void Opening_the_box_tells_the_panels_and_canvas()
    {
        _harness.Session.SetTool(NoteTool.Instance);
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.ForgetEvents();

        _harness.Session.PointerReleased(Press.Mouse(100, 100));

        Assert.True(_harness.PanelChanges > 0);
        Assert.True(_harness.Redraws > 0);
    }

    [Fact]
    public void On_the_screen_the_box_is_mapped_through_the_view_in_pixels()
    {
        Edit(new NoteObject("words", new Bounds(10, 20, 100, 60), new NoteAppearance(TestColors.Yellow)));
        _harness.Session.Viewport.Show(new BoardView(30, -40, 2f));

        var onScreen = Box.OnScreen(_harness.Session.Viewport.View);

        Assert.Equal(new ScreenEditBox(new Bounds(50, 0, 200, 120), FontSize: 36, Padding: 24), onScreen);
    }

    [Fact]
    public void A_zoom_with_no_edit_open_says_nothing_about_the_box()
    {
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);

        Assert.Empty(_changes);
    }

    private static TextObject Text(string words, TextStyle style = default, float wrapWidth = 0f, float angle = 0f) =>
        new(new TextBlock(words, 10, 20, wrapWidth), new TextAppearance(TestColors.Red, Size, style), FakeTextMeasurer.Instance, null, angle);

    private void Edit(BoardObject boardObject) => _harness.EditOnNewBoard(boardObject);
}
