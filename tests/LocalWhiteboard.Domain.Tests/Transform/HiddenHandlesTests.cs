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

    [Theory]
    [InlineData(0f, 50f, 300f, 50f)]
    [InlineData(50f, 0f, 50f, 300f)]
    [InlineData(0f, 0f, 200f, 150f)]
    public void A_line_has_a_handle_on_each_end_and_no_resize_handles_whatever_its_direction(float x1, float y1, float x2, float y2)
    {
        var box = SelectionBox.Of([Line(new ShapeCorners(x1, y1, x2, y2))])!.Value;

        Assert.Empty(box.VisibleHandles(1f));
        Assert.Equal([(x1, y1), (x2, y2)], box.HandlePlaces(1f));
    }

    [Fact]
    public void A_rotated_lines_end_handles_are_where_its_ends_appear()
    {
        var rotated = Line(new ShapeCorners(100, 200, 300, 200)).Rotated((200, 200), MathF.PI / 2);

        var places = SelectionBox.Of([rotated])!.Value.HandlePlaces(1f);

        Near.Point((200f, 100f), places[0]);
        Near.Point((200f, 300f), places[1]);
    }

    [Fact]
    public void An_arrow_has_end_handles_too()
    {
        var arrow = new LineObject(ShapeKind.Arrow, new ShapeCorners(0, 0, 200, 0), new ShapeAppearance(TestColors.Red, 4, Fill: false));

        Assert.Equal([(0f, 0f), (200f, 0f)], SelectionBox.Of([arrow])!.Value.HandlePlaces(1f));
    }

    [Theory]
    [InlineData(10f, 1f, LineEnd.Start)]
    [InlineData(290f, 1f, LineEnd.End)]
    [InlineData(310f, 0.5f, LineEnd.End)]
    public void An_end_handle_is_picked_within_its_radius_in_screen_pixels(float across, float zoom, LineEnd expected)
    {
        var box = SelectionBox.Of([Line(new ShapeCorners(0, 50, 300, 50))])!.Value;

        Assert.Equal(expected, box.LineEndAt((across, 50), zoom, 11f));
    }

    [Fact]
    public void Away_from_both_ends_and_on_anything_but_a_line_there_is_no_end_handle()
    {
        Assert.Null(SelectionBox.Of([Line(new ShapeCorners(0, 50, 300, 50))])!.Value.LineEndAt((150, 50), 1f, 11f));
        Assert.Null(SelectionBox.Of([Specimens.Make("rectangle")])!.Value.LineEndAt((0, 0), 1f, 11f));
    }

    [Fact]
    public void Where_both_ends_are_in_reach_the_nearer_one_is_picked()
    {
        var box = SelectionBox.Of([Line(new ShapeCorners(0, 0, 8, 0))])!.Value;

        Assert.Equal(LineEnd.Start, box.LineEndAt((3, 0), 1f, 11f));
        Assert.Equal(LineEnd.End, box.LineEndAt((5, 0), 1f, 11f));
    }

    [Fact]
    public void A_flat_stroke_shows_just_its_two_ends()
    {
        Assert.Equal(2, Shown(Specimens.Make("flat stroke")).Length);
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

    private static Handle[] Shown(BoardObject specimen, float zoom = 1f) => [.. SelectionBox.Of([specimen])!.Value.VisibleHandles(zoom)];

    private static LineObject Line(ShapeCorners corners) => new(ShapeKind.Line, corners, new ShapeAppearance(TestColors.Red, 4, Fill: false));
}
