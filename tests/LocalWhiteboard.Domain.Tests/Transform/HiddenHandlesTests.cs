using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Transform;

/// <summary>
/// Only the handles that can do something for what is selected are shown, and so only they get a cursor and can be pressed.
/// The stroke, rectangle and line cases of what each object says about itself are in <c>SideHandleResizeTests</c>.
/// </summary>
public sealed class HiddenHandlesTests
{
    private static readonly Handle[] _corners = [Handle.TopLeft, Handle.TopRight, Handle.BottomRight, Handle.BottomLeft];

    [Fact]
    public void A_text_shows_its_corners_and_its_left_and_right_handles_but_no_top_or_bottom()
    {
        var shown = Shown(Specimens.Make("text"));

        Assert.Equal(6, shown.Length);
        Assert.All(_corners, corner => Assert.Contains(corner, shown));
        Assert.Contains(Handle.Left, shown);
        Assert.Contains(Handle.Right, shown);
        Assert.DoesNotContain(Handle.Top, shown);
        Assert.DoesNotContain(Handle.Bottom, shown);
    }

    [Fact]
    public void Wrapped_text_is_the_same()
    {
        var shown = Shown(Specimens.Make("wrapped text"));

        Assert.DoesNotContain(Handle.Top, shown);
        Assert.DoesNotContain(Handle.Bottom, shown);
        Assert.Contains(Handle.Left, shown);
        Assert.Contains(Handle.Right, shown);
    }

    [Fact]
    public void Small_text_gets_its_side_handles_back_when_the_view_is_zoomed_in_far_enough_to_leave_room()
    {
        var small = new TextObject(new TextBlock("tiny", 0, 0), new TextAppearance(TestColors.Red, 10), FakeTextMeasurer.Instance);

        Assert.Equal(4, Shown(small, 1f).Length);
        Assert.Contains(Handle.Left, Shown(small, 2f));
        Assert.DoesNotContain(Handle.Top, Shown(small, 5f));
    }

    [Fact]
    public void A_rotated_text_keeps_the_same_choice_of_handles()
    {
        var shown = Shown(Specimens.Make("text", 0.8f));

        Assert.DoesNotContain(Handle.Top, shown);
        Assert.Contains(Handle.Left, shown);
    }

    [Fact]
    public void Pressing_where_a_texts_top_handle_would_be_picks_nothing_but_pressing_its_side_picks_the_side()
    {
        var box = SelectionBox.Of([Specimens.Make("text")])!.Value;

        Assert.Null(box.HandleAt(box.Point(Handle.Top), 1f, 11f));
        Assert.Equal(Handle.Right, box.HandleAt(box.Point(Handle.Right), 1f, 11f));
    }

    [Fact]
    public void A_horizontal_line_shows_just_its_two_ends()
    {
        var shown = Shown(Line(new ShapeCorners(0, 50, 300, 50)));

        Assert.True(new HashSet<Handle> { Handle.Left, Handle.Right }.SetEquals(shown), string.Join(", ", shown));
    }

    [Fact]
    public void A_vertical_line_shows_just_its_two_ends()
    {
        var shown = Shown(Line(new ShapeCorners(50, 0, 50, 300)));

        Assert.True(new HashSet<Handle> { Handle.Top, Handle.Bottom }.SetEquals(shown), string.Join(", ", shown));
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(4f)]
    public void A_flat_line_keeps_its_two_end_handles_at_any_zoom_even_though_the_box_is_a_few_pixels_thin(float zoom)
    {
        Assert.Equal(2, Shown(Line(new ShapeCorners(0, 50, 300, 50)), zoom).Length);
    }

    [Fact]
    public void A_diagonal_line_that_was_never_rotated_shows_all_eight_as_its_box_has_both_dimensions()
    {
        Assert.Equal(8, Shown(Line(new ShapeCorners(0, 0, 200, 150))).Length);
    }

    [Fact]
    public void A_line_rotated_to_any_direction_is_stored_straight_and_shows_just_its_two_ends()
    {
        var rotated = Line(new ShapeCorners(0, 0, 200, 150)).Rotated((100, 75), 0.3f);

        Assert.True(new HashSet<Handle> { Handle.Left, Handle.Right }.SetEquals(Shown(rotated)));
    }

    [Fact]
    public void A_flat_stroke_and_an_arrow_are_the_same()
    {
        Assert.Equal(2, Shown(Specimens.Make("flat stroke")).Length);
        Assert.Equal(2, Shown(new ShapeObject(ShapeKind.Arrow, new ShapeCorners(0, 0, 200, 0), new ShapeAppearance(TestColors.Red, 4, Fill: false))).Length);
    }

    [Fact]
    public void Pressing_next_to_a_flat_lines_end_picks_the_end_handle_not_a_corner_that_is_not_there()
    {
        var box = SelectionBox.Of([Line(new ShapeCorners(0, 50, 300, 50))])!.Value;

        Assert.Equal(Handle.Left, box.HandleAt(box.Point(Handle.TopLeft), 1f, 11f));
    }

    [Fact]
    public void A_single_point_has_no_resize_handles()
    {
        Assert.Empty(Shown(TestBoards.Dot(10, 10)));
    }

    [Theory]
    [InlineData("stroke")]
    [InlineData("rectangle")]
    [InlineData("ellipse")]
    [InlineData("triangle")]
    [InlineData("diamond")]
    [InlineData("note")]
    [InlineData("picture")]
    public void Anything_with_a_box_of_its_own_shows_all_eight_handles_when_there_is_room(string kind)
    {
        Assert.Equal(8, Shown(Specimens.Make(kind)).Length);
        Assert.Equal(8, Shown(Specimens.Make(kind, 0.7f)).Length);
    }

    [Fact]
    public void A_group_shows_all_eight_whatever_it_holds()
    {
        var group = new BoardObject[] { Line(new ShapeCorners(0, 50, 300, 50)), Specimens.Make("text"), Specimens.Make("rectangle") };

        Assert.Equal(8, SelectionBox.Of(group)!.Value.VisibleHandles(1f).Count);
    }

    [Fact]
    public void A_group_of_two_flat_lines_still_shows_all_eight_as_scaling_the_group_moves_them()
    {
        var group = new BoardObject[] { Line(new ShapeCorners(0, 50, 300, 50)), Line(new ShapeCorners(0, 150, 300, 150)) };

        Assert.Equal(8, SelectionBox.Of(group)!.Value.VisibleHandles(1f).Count);
    }

    [Theory]
    [InlineData("note")]
    [InlineData("picture")]
    public void A_note_or_picture_can_change_both_sides_and_has_both_dimensions(string kind)
    {
        var specimen = Specimens.Make(kind);

        Assert.Equal((true, true, false, false), (specimen.CanChangeWidth, specimen.CanChangeHeight, specimen.HasNoWidth, specimen.HasNoHeight));
    }

    [Theory]
    [InlineData("text")]
    [InlineData("wrapped text")]
    public void A_text_can_change_its_width_but_not_its_height_and_has_both_dimensions(string kind)
    {
        var specimen = Specimens.Make(kind);

        Assert.Equal((true, false, false, false), (specimen.CanChangeWidth, specimen.CanChangeHeight, specimen.HasNoWidth, specimen.HasNoHeight));
    }

    [Fact]
    public void Resizing_still_works_by_the_handles_a_flat_line_does_show()
    {
        var line = Line(new ShapeCorners(0, 50, 300, 50));
        var press = SelectionBox.Of([line])!.Value.Point(Handle.Right);
        var grab = HandleResize.GrabOffset(line, Handle.Right, press);

        var longer = HandleResize.Resize(line, Handle.Right, grab, (press.X + 100, press.Y + 30), Proportion.Free);

        Near.Equal(400f, longer.Frame.Width);
        Near.Equal(0f, longer.Frame.Height);
    }

    private static Handle[] Shown(BoardObject specimen, float zoom = 1f) => [.. SelectionBox.Of([specimen])!.Value.VisibleHandles(zoom)];

    private static ShapeObject Line(ShapeCorners corners) => new(ShapeKind.Line, corners, new ShapeAppearance(TestColors.Red, 4, Fill: false));
}
