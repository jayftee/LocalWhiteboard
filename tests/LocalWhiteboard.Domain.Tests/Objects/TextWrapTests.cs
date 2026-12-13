using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

/// <summary>
/// A text given a wrap width becomes exactly that wide, with the words flowing onto as many lines as they need. The fake
/// measurer counts characters: 10 units to a character at size 20, 25 high a line, 10 units of margin a line.
/// </summary>
public sealed class TextWrapTests
{
    private static readonly (float X, float Y) _left = (0f, 0.5f);
    private static readonly (float X, float Y) _right = (1f, 0.5f);

    public static TheoryData<string, float, string, float> Pulls()
    {
        var data = new TheoryData<string, float, string, float>();
        foreach (var kind in new[] { "text", "wrapped text" })
        {
            foreach (var angle in new[] { 0f, 0.7f, -1.9f })
            {
                foreach (var side in new[] { "left", "right" })
                {
                    foreach (var outward in new[] { -60f, 50f })
                    {
                        data.Add(kind, angle, side, outward);
                    }
                }
            }
        }

        return data;
    }

    [Fact]
    public void Text_is_unwrapped_unless_given_a_width()
    {
        var text = Plain();

        Assert.False(text.IsWrapped);
        Assert.Equal(0f, text.WrapWidth);
        Near.Box(new Bounds(10, 20, 150, 25), text.Frame);
    }

    [Fact]
    public void A_wrapped_text_is_as_wide_as_its_wrap_width_and_as_tall_as_its_lines_need()
    {
        var text = Wrapped();

        Assert.True(text.IsWrapped);
        Near.Box(new Bounds(10, 20, 130, 100), text.Frame);
    }

    [Theory]
    [InlineData(70f, 200f)]
    [InlineData(130f, 100f)]
    [InlineData(250f, 50f)]
    [InlineData(500f, 25f)]
    public void The_narrower_the_wrap_width_the_taller_the_text_and_the_wider_the_shorter(float width, float height)
    {
        var text = Text(Specimens.LongWords, width);

        Near.Equal(width, text.Frame.Width);
        Near.Equal(height, text.Frame.Height);
    }

    [Theory]
    [InlineData(-5f, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(float.NaN, 0f)]
    [InlineData(float.PositiveInfinity, 0f)]
    [InlineData(5f, TextObject.MinWrapWidth)]
    [InlineData(TextObject.MinWrapWidth, TextObject.MinWrapWidth)]
    [InlineData(300f, 300f)]
    public void A_wrap_width_that_makes_no_sense_means_unwrapped_and_a_tiny_one_is_made_the_smallest_allowed(float given, float expected)
    {
        Assert.Equal(expected, Text("abc", given).WrapWidth);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.9f)]
    public void Scaling_scales_the_font_and_the_wrap_width_together_so_the_lines_break_in_the_same_places(float angle)
    {
        var text = Wrapped(angle);

        var doubled = (TextObject)text.Transformed(Affine.Scale(0, 0, 2, 2));

        Assert.Equal(40f, doubled.Size);
        Near.Equal(260f, doubled.WrapWidth);
        Near.Equal(text.Frame.Height * 2, doubled.Frame.Height);
        Near.Equal(text.Angle, doubled.Angle);
    }

    [Fact]
    public void The_font_never_goes_below_6_and_the_wrap_width_follows_the_font_not_the_pointer()
    {
        var tiny = (TextObject)Wrapped().Transformed(Affine.Scale(0, 0, 0.01f, 0.01f));

        Assert.Equal(6f, tiny.Size);
        Near.Equal(130f * 6f / 20f, tiny.WrapWidth);
    }

    [Fact]
    public void Moving_rotating_recolouring_and_rewording_all_keep_the_wrap_width()
    {
        var text = Wrapped();

        Assert.Equal(130f, ((TextObject)text.Transformed(Affine.Translate(5, 5))).WrapWidth);
        Assert.Equal(130f, ((TextObject)text.Rotated((100, 100), 1f)).WrapWidth);
        Assert.Equal(130f, ((TextObject)text.WithColor(new Rgb(0, 0, 255))).WrapWidth);
        Assert.Equal(130f, text.WithText("different words").WrapWidth);
        Assert.Equal(130f, ((TextObject)text.WithStrokeWidth(8)).WrapWidth);
    }

    [Fact]
    public void Changing_the_font_size_of_wrapped_text_reflows_it_in_the_same_width()
    {
        var text = Wrapped();

        var bigger = (TextObject)text.WithStrokeWidth(12);

        Assert.Equal(StrokeStyle.TextSize(12), bigger.Size);
        Near.Equal(130f, bigger.Frame.Width);
        Assert.True(bigger.Frame.Height > text.Frame.Height);
    }

    [Fact]
    public void Rewording_rotated_wrapped_text_keeps_its_top_left_corner_on_the_board()
    {
        var text = Wrapped(0.9f);
        var before = Specimens.FrameCorner(text, (0, 0));

        var longer = text.WithText(text.Text + " and a great many more words after those");

        Assert.True(longer.Frame.Height > text.Frame.Height);
        Near.Point(before, Specimens.FrameCorner(longer, (0, 0)));
        Near.Equal(130f, longer.Frame.Width);
    }

    [Fact]
    public void Wrapped_text_is_hit_anywhere_in_its_frame_including_the_empty_end_of_a_short_last_line()
    {
        var text = Wrapped();

        Assert.True(text.HitTest((135, 115), 0));
        Assert.False(text.HitTest((145, 115), 0));
        Assert.False(text.HitTest((135, 125), 0));
    }

    [Fact]
    public void A_text_can_change_its_width_but_not_its_height()
    {
        Assert.True(Plain().CanChangeWidth);
        Assert.False(Plain().CanChangeHeight);
        Assert.True(Wrapped().CanChangeWidth);
        Assert.False(Wrapped().CanChangeHeight);
    }

    [Theory]
    [MemberData(nameof(Pulls))]
    public void A_side_handle_sets_the_wrap_width_and_leaves_the_font_and_the_far_top_corner_alone(string kind, float angle, string side, float outward)
    {
        var text = (TextObject)Specimens.Make(kind, angle);
        var farFraction = side == "right" ? 0f : 1f;
        var nearFraction = 1f - farFraction;

        var after = Pull(text, side, outward);

        Assert.True(after.IsWrapped);
        Near.Equal(text.Frame.Width + outward, after.Frame.Width);
        Near.Equal(after.Frame.Width, after.WrapWidth);
        Assert.Equal(text.Size, after.Size);
        Near.Equal(text.Angle, after.Angle);
        Near.Point(Specimens.FrameCorner(text, (farFraction, 0)), Specimens.FrameCorner(after, (farFraction, 0)));
        var (shiftX, shiftY) = GeometryMath.Rotate(((side == "right" ? 1f : -1f) * outward, 0), (0, 0), text.Angle);
        var nearBefore = Specimens.FrameCorner(text, (nearFraction, 0));
        Near.Point((nearBefore.X + shiftX, nearBefore.Y + shiftY), Specimens.FrameCorner(after, (nearFraction, 0)));
        Assert.Equal(text.Id, after.Id);
    }

    [Theory]
    [MemberData(nameof(Pulls))]
    public void Narrower_makes_the_text_taller_and_wider_makes_it_shorter_with_its_top_staying_put(string kind, float angle, string side, float outward)
    {
        var text = (TextObject)Specimens.Make(kind, angle);

        var after = Pull(text, side, outward);

        Assert.True(outward < 0 ? after.Frame.Height >= text.Frame.Height : after.Frame.Height <= text.Frame.Height, $"{text.Frame.Height} -> {after.Frame.Height}");
        var top = side == "right" ? 0f : 1f;
        Near.Point(Specimens.FrameCorner(text, (top, 0)), Specimens.FrameCorner(after, (top, 0)));
    }

    [Fact]
    public void The_first_pull_on_a_side_turns_one_unwrapped_line_into_wrapped_text_that_reflows()
    {
        var text = Plain();

        var narrow = Pull(text, "right", -90);

        Assert.False(text.IsWrapped);
        Assert.True(narrow.IsWrapped);
        Near.Equal(60f, narrow.Frame.Width);
        Near.Equal(75f, narrow.Frame.Height);
    }

    [Fact]
    public void Pulling_a_side_wide_again_puts_the_text_back_on_one_line_but_it_stays_wrapped()
    {
        var wide = Pull(Wrapped(), "right", 600);

        Assert.True(wide.IsWrapped);
        Near.Equal(25f, wide.Frame.Height);
    }

    [Fact]
    public void A_side_cannot_be_pulled_narrower_than_the_smallest_wrap_width_and_the_opposite_shape_handle_stays()
    {
        var text = Wrapped();
        var opposite = Specimens.FrameCorner(text, (0, 0));

        var narrowest = Pull(text, "right", -(text.Frame.Width - 5));

        Assert.Equal(TextObject.MinWrapWidth, narrowest.WrapWidth);
        Near.Point(opposite, Specimens.FrameCorner(narrowest, (0, 0)));
    }

    [Fact]
    public void Pulling_a_side_past_the_other_one_makes_the_text_grow_on_the_far_side_of_the_opposite_shape_handle()
    {
        var text = Wrapped();
        var opposite = Specimens.FrameCorner(text, (0, 0));

        var flipped = Pull(text, "right", -(text.Frame.Width + 40));

        Near.Equal(40f, flipped.Frame.Width);
        Near.Point(opposite, Specimens.FrameCorner(flipped, (1, 0)));
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.8f)]
    public void A_corner_handle_scales_the_font_and_the_wrap_width_together_and_keeps_the_opposite_corner(float angle)
    {
        var text = Wrapped(angle);

        var after = (TextObject)HandleDrag.Along(text, (1, 1), (text.Frame.Width, text.Frame.Height));

        Near.Equal(text.Size * 2, after.Size);
        Near.Equal(text.WrapWidth * 2, after.WrapWidth);
        Near.Equal(text.Frame.Height * 2, after.Frame.Height);
        Near.Point(Specimens.FrameCorner(text, (0, 0)), Specimens.FrameCorner(after, (0, 0)));
    }

    [Fact]
    public void A_corner_on_unwrapped_text_still_gives_unwrapped_text()
    {
        var after = (TextObject)HandleDrag.By(Plain(), (1, 1), (150, 25));

        Assert.False(after.IsWrapped);
        Assert.Equal(40f, after.Size);
    }

    [Fact]
    public void A_top_or_bottom_handle_scales_the_font_by_the_height_it_was_dragged()
    {
        var text = Wrapped();

        var after = (TextObject)HandleDrag.By(text, (0.5f, 1), (999, text.Frame.Height));

        Assert.Equal(40f, after.Size);
        Near.Equal(260f, after.WrapWidth);
        Near.Point(Specimens.FrameCorner(text, (0, 0)), Specimens.FrameCorner(after, (0, 0)));
    }

    private static TextObject Plain(float angle = 0f) => (TextObject)Specimens.Make("text", angle);

    private static TextObject Wrapped(float angle = 0f) => (TextObject)Specimens.Make("wrapped text", angle);

    private static TextObject Text(string words, float wrapWidth) =>
        new(new TextBlock(words, 10, 20, wrapWidth), new TextAppearance(TestColors.Red, 20), FakeTextMeasurer.Instance);

    private static TextObject Pull(TextObject text, string side, float outward) =>
        (TextObject)HandleDrag.Along(text, side == "right" ? _right : _left, ((side == "right" ? 1f : -1f) * outward, 0));
}
