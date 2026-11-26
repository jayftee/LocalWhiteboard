using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

/// <summary>Free text, measured by the fake measurer: width = characters x size x 0.5 + 10, height = size x 1.25.</summary>
public sealed class TextObjectTests
{
    [Fact]
    public void The_bounds_start_at_the_position_and_have_the_measured_size()
    {
        Near.Box(new Bounds(100, 200, 50, 25), Text().Bounds);
    }

    [Fact]
    public void Longer_text_and_bigger_text_make_a_bigger_frame()
    {
        Assert.True(Text("abcdefgh").Bounds.Width > Text("abcd").Bounds.Width);
        Assert.True(Text(size: 40).Bounds.Height > Text(size: 20).Bounds.Height);
    }

    [Theory]
    [InlineData(120, 210, 0)]
    [InlineData(100, 200, 0)]
    [InlineData(99, 200, 1)]
    [InlineData(120, 230, 5)]
    public void Text_is_hit_anywhere_in_its_frame_and_a_little_outside(float pointX, float pointY, float tolerance)
    {
        Assert.True(Text().HitTest((pointX, pointY), tolerance));
    }

    [Theory]
    [InlineData(99, 200, 0)]
    [InlineData(120, 230, 0)]
    public void Text_is_not_hit_outside_its_frame_beyond_the_tolerance(float pointX, float pointY, float tolerance)
    {
        Assert.False(Text().HitTest((pointX, pointY), tolerance));
    }

    [Fact]
    public void A_move_shifts_the_position_and_keeps_the_size()
    {
        var moved = Assert.IsType<TextObject>(Text().Transformed(Affine.Translate(10, -20)));

        Assert.Equal((110f, 180f, 20f), (moved.X, moved.Y, moved.Size));
    }

    [Fact]
    public void A_resize_changes_the_font_size_by_the_average_of_the_two_factors()
    {
        var scaled = Assert.IsType<TextObject>(Text().Transformed(Affine.Scale(0, 0, 2, 4)));

        Assert.Equal((200f, 800f), (scaled.X, scaled.Y));
        Assert.Equal(60f, scaled.Size);
    }

    [Fact]
    public void The_font_never_shrinks_below_6()
    {
        Assert.Equal(6f, ((TextObject)Text().Transformed(Affine.Scale(0, 0, 0.01f, 0.01f))).Size);
    }

    [Fact]
    public void A_duplicate_gets_the_new_id_and_a_plain_move_keeps_the_id()
    {
        var text = Text();
        var newId = Guid.NewGuid();

        Assert.Equal(newId, text.Transformed(Affine.Translate(1, 1), newId).Id);
        Assert.Equal(text.Id, text.Transformed(Affine.Translate(1, 1)).Id);
    }

    [Fact]
    public void Changing_the_colour_size_or_wording_keeps_the_id_and_the_rest()
    {
        var text = Text();
        var blue = new Rgb(0, 0, 255);

        var recoloured = (TextObject)text.WithColor(blue);
        var resized = (TextObject)text.WithStrokeWidth(4);
        var reworded = text.WithText("new words");

        Assert.Equal(blue, recoloured.Color);
        Assert.Equal(StrokeStyle.TextSize(4), resized.Size);
        Assert.Equal("new words", reworded.Text);
        Assert.All(new[] { recoloured, resized, reworded }, changed => Assert.Equal((text.Id, 100f, 200f), (changed.Id, changed.X, changed.Y)));
        Assert.Equal(TestColors.Red, text.PrimaryColor);
    }

    [Fact]
    public void Upright_plain_text_has_no_angle_or_outline_a_plain_style_and_ignores_fill_requests()
    {
        var text = Text();

        Assert.Equal(0f, text.Angle);
        Assert.Null(text.Outline);
        Assert.Equal(default(TextStyle), text.TextStyle);
        Assert.Same(text, text.WithFill());
        Assert.Same(text, text.WithoutFill());
        Assert.Equal(0f, text.Reach);
        Near.Point((125, 212.5f), text.Middle);
    }

    [Fact]
    public void Rotated_text_is_hit_where_it_now_is()
    {
        var rotated = new TextObject(new TextBlock("abcd", 100, 200), new TextAppearance(TestColors.Red, 20), FakeTextMeasurer.Instance, null, MathF.PI / 2);

        Assert.True(rotated.HitTest((125, 190), 0));
        Assert.True(rotated.HitTest((125, 235), 0));
        Assert.False(rotated.HitTest((105, 212.5f), 0));
    }

    [Fact]
    public void Every_copy_is_measured_by_the_measurer_the_text_was_made_with()
    {
        var wide = new FakeTextMeasurer(characterWidth: 1f);
        var text = new TextObject(new TextBlock("abcd", 100, 200), new TextAppearance(TestColors.Red, 20), wide, null, 0.4f);

        TextObject[] copies =
        [
            text,
            (TextObject)text.WithColor(new Rgb(0, 0, 255)),
            (TextObject)text.WithStrokeWidth(4),
            (TextObject)text.WithTextStyle(new TextStyle(Bold: true)),
            text.WithText("abcdefgh"),
            (TextObject)text.Transformed(Affine.Translate(5, 5)),
            (TextObject)text.Transformed(Affine.Scale(0, 0, 2, 2), Guid.NewGuid()),
            (TextObject)text.Rotated((0, 0), 1f),
            (TextObject)text.Resized(Specimens.FrameCorner(text, (0, 0)), Specimens.FrameCorner(text, (2, 2))),
            (TextObject)text.Resized(Specimens.FrameCorner(text, (0, 0.5f)), Specimens.FrameCorner(text, (0.5f, 0.5f)), KeptDimension.Height),
            (TextObject)text.Resized(Specimens.FrameCorner(text, (0.5f, 0)), Specimens.FrameCorner(text, (0.5f, 2)), KeptDimension.Width),
        ];

        Assert.All(copies, copy =>
        {
            var (width, height) = wide.Measure(copy.Text, copy.Size, copy.WrapWidth, copy.Style);
            Near.Equal(width, copy.Frame.Width);
            Near.Equal(height, copy.Frame.Height);
        });
    }

    [Fact]
    public void Every_copy_is_placed_by_the_measurer_the_text_was_made_with()
    {
        var wide = new FakeTextMeasurer(characterWidth: 1f);
        var text = new TextObject(new TextBlock("abcd", 100, 200), new TextAppearance(TestColors.Red, 20), wide, null, 0.4f);
        var corner = Specimens.FrameCorner(text, (0, 0));
        var (middleX, middleY) = text.Middle;

        Assert.All(
            new BoardObject[] { text.WithStrokeWidth(4), text.WithTextStyle(new TextStyle(Bold: true)), text.WithText("abcdefgh") },
            copy => Near.Point(corner, Specimens.FrameCorner(copy, (0, 0))));
        Near.Point((middleX * 2, middleY * 2), text.Transformed(Affine.Scale(0, 0, 2, 2)).Middle);
        Near.Point(corner, Specimens.FrameCorner(text.Resized(corner, Specimens.FrameCorner(text, (2, 2))), (0, 0)));
        Near.Point(corner, Specimens.FrameCorner(text.Resized(Specimens.FrameCorner(text, (0, 0.5f)), Specimens.FrameCorner(text, (0.5f, 0.5f)), KeptDimension.Height), (0, 0)));
        Near.Point(corner, Specimens.FrameCorner(text.Resized(Specimens.FrameCorner(text, (0.5f, 0)), Specimens.FrameCorner(text, (0.5f, 2)), KeptDimension.Width), (0, 0)));
    }

    [Fact]
    public void A_text_must_have_words_and_a_measurer()
    {
        var appearance = new TextAppearance(TestColors.Red, 20);

        Assert.Throws<ArgumentNullException>(() => new TextObject(new TextBlock(null!, 0, 0), appearance, FakeTextMeasurer.Instance));
        Assert.Throws<ArgumentNullException>(() => new TextObject(new TextBlock("a", 0, 0), appearance, null!));
    }

    private static TextObject Text(string text = "abcd", float size = 20) =>
        new(new TextBlock(text, 100, 200), new TextAppearance(TestColors.Red, size), FakeTextMeasurer.Instance);
}
