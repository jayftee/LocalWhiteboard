using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

/// <summary>
/// Bold, italic, underline and alignment of a text or note: the whole object is set one way. The fake measurer makes bold
/// letters 10% wider and italic ones 3% wider; underline and alignment do not change the size.
/// </summary>
public sealed class TextStyleTests
{
    private static readonly TextStyle _bold = new(Bold: true);
    private static readonly TextStyle _italic = new(Italic: true);
    private static readonly TextStyle _underlined = new(Underline: true);
    private static readonly TextStyle _centred = new(Align: TextAlign.Center);
    private static readonly TextStyle _everything = new(Bold: true, Italic: true, Underline: true, Align: TextAlign.Right);

    public static TheoryData<string> StyledKinds => ["styled text", "styled wrapped text", "styled note"];

    public static TheoryData<float, float> TextHandles => new() { { 0f, 0.5f }, { 1f, 0.5f }, { 1f, 1f }, { 0f, 0f } };

    public static TheoryData<float, float> NoteHandles => new() { { 0f, 0.5f }, { 1f, 1f } };

    [Fact]
    public void The_default_style_is_plain_and_left_aligned()
    {
        var plain = new TextStyle(Bold: false);

        Assert.False(plain.Bold || plain.Italic || plain.Underline);
        Assert.Equal(TextAlign.Left, plain.Align);
        Assert.Equal(default(TextStyle), plain);
    }

    [Fact]
    public void Text_and_notes_report_their_style_and_everything_else_has_none()
    {
        Assert.Equal(_everything, Text("a", _everything).TextStyle);
        Assert.Equal(_everything, Note(_everything).TextStyle);
        Assert.Null(Specimens.Make("rectangle").TextStyle);
        Assert.Null(Specimens.Make("stroke").TextStyle);
        Assert.Null(Specimens.Make("picture").TextStyle);
    }

    [Fact]
    public void Bold_makes_text_wider_and_italic_a_little_wider_but_neither_taller()
    {
        var plain = Text().Frame;
        var bold = Text(style: _bold).Frame;
        var italic = Text(style: _italic).Frame;

        Assert.True(bold.Width > plain.Width);
        Assert.True(italic.Width > plain.Width && italic.Width < bold.Width);
        Assert.Equal(plain.Height, bold.Height);
        Assert.Equal(plain.Height, italic.Height);
    }

    [Fact]
    public void Underline_and_alignment_do_not_change_the_size_at_all()
    {
        var plain = Text().Frame;

        Assert.Equal(plain, Text(style: _underlined).Frame);
        Assert.Equal(plain, Text(style: _centred).Frame);
        Assert.Equal(plain, Text(style: new TextStyle(Align: TextAlign.Right)).Frame);
    }

    [Fact]
    public void Bold_wrapped_text_takes_more_lines_in_the_same_width_as_its_letters_are_wider()
    {
        var plain = Text(wrap: 130);
        var bold = Text(style: _bold, wrap: 130);
        var plainLong = Text(Specimens.LongWords, wrap: 130);
        var boldLong = Text(Specimens.LongWords, _bold, wrap: 130);

        Assert.Equal(130f, bold.Frame.Width);
        Assert.True(boldLong.Frame.Height > plainLong.Frame.Height);
        Assert.Equal(plain.Frame.Width, bold.Frame.Width);
    }

    [Fact]
    public void Changing_a_texts_style_gives_the_same_text_with_the_new_style_and_nothing_else_different()
    {
        var text = new TextObject(new TextBlock("hello", 30, 40), new TextAppearance(TestColors.Red, 24, _italic), FakeTextMeasurer.Instance);

        var changed = Assert.IsType<TextObject>(text.WithTextStyle(_everything));

        Assert.Equal(_everything, changed.Style);
        Assert.Equal(
            (text.Id, text.Text, text.Size, text.Color, text.X, text.Y, text.WrapWidth, text.Angle),
            (changed.Id, changed.Text, changed.Size, changed.Color, changed.X, changed.Y, changed.WrapWidth, changed.Angle));
        Assert.Equal(_italic, text.Style);
    }

    [Fact]
    public void Making_rotated_text_bold_keeps_its_top_left_corner_where_it_is_on_the_board()
    {
        var text = Text(angle: 0.9f);
        var before = Specimens.FrameCorner(text, (0, 0));

        var bold = text.WithTextStyle(_bold);

        Assert.True(bold.Frame.Width > text.Frame.Width);
        Near.Point(before, Specimens.FrameCorner(bold, (0, 0)));
        Near.Equal(text.Angle, bold.Angle);
    }

    [Fact]
    public void Changing_a_notes_style_changes_only_its_style_and_the_frame_stays_exactly_as_it_was()
    {
        var note = new NoteObject("hello", new Bounds(10, 20, 100, 60), new NoteAppearance(TestColors.Yellow), null, 0.4f);

        var changed = Assert.IsType<NoteObject>(note.WithTextStyle(_everything));

        Assert.Equal(_everything, changed.Style);
        Assert.Equal((note.Id, note.Text, note.Frame, note.Angle, note.Color, note.FontSize), (changed.Id, changed.Text, changed.Frame, changed.Angle, changed.Color, changed.FontSize));
    }

    [Theory]
    [InlineData("rectangle")]
    [InlineData("picture")]
    [InlineData("stroke")]
    public void Shapes_pictures_and_strokes_ignore_a_request_to_change_their_text_style(string kind)
    {
        var other = Specimens.Make(kind);

        Assert.Same(other, other.WithTextStyle(_everything));
    }

    [Theory]
    [MemberData(nameof(StyledKinds))]
    public void Moving_rotating_scaling_recolouring_and_rewording_keep_the_style(string kind)
    {
        var specimen = Specimens.Make(kind, 0.5f);
        var style = specimen.TextStyle!.Value;

        Assert.Equal(style, specimen.Transformed(Affine.Translate(5, 5)).TextStyle);
        Assert.Equal(style, specimen.Transformed(Affine.Scale(0, 0, 2, 2)).TextStyle);
        Assert.Equal(style, specimen.Transformed(Affine.Translate(5, 5), Guid.NewGuid()).TextStyle);
        Assert.Equal(style, specimen.Rotated((100, 100), 1f).TextStyle);
        Assert.Equal(style, specimen.WithColor(new Rgb(0, 0, 255)).TextStyle);
        Assert.Equal(style, specimen.WithStrokeWidth(10).TextStyle);
        Assert.Equal(style, Specimens.Make(kind).Transformed(Affine.Translate(1, 1)).TextStyle);
    }

    [Fact]
    public void Rewording_keeps_the_style_of_a_text_and_of_a_note()
    {
        Assert.Equal(_everything, Text("a", _everything).WithText("b").Style);
        Assert.Equal(_everything, Note(_everything).WithText("b").Style);
    }

    [Theory]
    [MemberData(nameof(TextHandles))]
    public void Resizing_text_by_any_handle_keeps_its_style(float handleX, float handleY)
    {
        var text = Text(style: _everything, angle: 0.6f, wrap: 130);

        var after = HandleDrag.By(text, (handleX, handleY), (25, 15));

        Assert.Equal(_everything, after.TextStyle);
    }

    [Theory]
    [MemberData(nameof(NoteHandles))]
    public void Resizing_a_note_keeps_its_style(float handleX, float handleY)
    {
        var note = new NoteObject("n", new Bounds(0, 0, 100, 60), new NoteAppearance(TestColors.Yellow, 18f, _everything), null, 0.3f);

        Assert.Equal(_everything, HandleDrag.By(note, (handleX, handleY), (-20, 10)).TextStyle);
    }

    private static TextObject Text(string words = Specimens.ShortWords, TextStyle style = default, float angle = 0f, float wrap = 0f) =>
        new(new TextBlock(words, 10, 20, wrap), new TextAppearance(TestColors.Red, 20, style), FakeTextMeasurer.Instance, null, angle);

    private static NoteObject Note(TextStyle style) => new("a", new Bounds(0, 0, 50, 50), new NoteAppearance(TestColors.Yellow, 18f, style));
}
