using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Transform;

/// <summary>
/// The eight resize handles of a selection box: a corner handle resizes both dimensions from the opposite corner, a handle in
/// the middle of a side resizes that one dimension from the opposite side. All of them work along the object's own sides.
/// The object-level side-handle cases are in <c>SideHandleResizeTests</c>.
/// </summary>
public sealed class EightHandlesTests
{
    private static readonly Bounds _groupBox = new(100, 200, 400, 300);

    public static TheoryData<Handle> AllHandles => [.. HandleLayout.All];

    public static TheoryData<string, float, Handle> KindsAtAnglesAndHandles()
    {
        var data = new TheoryData<string, float, Handle>();
        foreach (var kind in Specimens.FreelySizedKinds)
        {
            foreach (var angle in new[] { 0f, 0.6f, -1.2f })
            {
                foreach (var handle in HandleLayout.All)
                {
                    data.Add(kind, angle, handle);
                }
            }
        }

        return data;
    }

    [Theory]
    [InlineData(Handle.TopLeft, 0f, 0f, KeptDimension.None)]
    [InlineData(Handle.Top, 0.5f, 0f, KeptDimension.Width)]
    [InlineData(Handle.TopRight, 1f, 0f, KeptDimension.None)]
    [InlineData(Handle.Right, 1f, 0.5f, KeptDimension.Height)]
    [InlineData(Handle.BottomRight, 1f, 1f, KeptDimension.None)]
    [InlineData(Handle.Bottom, 0.5f, 1f, KeptDimension.Width)]
    [InlineData(Handle.BottomLeft, 0f, 1f, KeptDimension.None)]
    [InlineData(Handle.Left, 0f, 0.5f, KeptDimension.Height)]
    public void Each_handle_sits_where_it_should_and_fixes_the_opposite_corner_or_side(Handle handle, float fractionX, float fractionY, KeptDimension kept)
    {
        Assert.Equal((fractionX, fractionY), HandleLayout.Fractions(handle));
        Assert.Equal((1 - fractionX, 1 - fractionY), HandleLayout.OppositeFractions(handle));
        Assert.Equal(kept == KeptDimension.None, HandleLayout.IsCorner(handle));
        Assert.Equal(kept == KeptDimension.Width, HandleLayout.KeepsWidth(handle));
        Assert.Equal(kept == KeptDimension.Height, HandleLayout.KeepsHeight(handle));
        Assert.Equal(kept, HandleLayout.Kept(handle));
    }

    [Fact]
    public void There_are_eight_handles_four_corners_then_four_sides()
    {
        Assert.Equal(8, HandleLayout.All.Count);
        Assert.Equal(8, HandleLayout.All.Distinct().Count());
        Assert.All(HandleLayout.All.Take(4), handle => Assert.True(HandleLayout.IsCorner(handle)));
        Assert.All(HandleLayout.All.Skip(4), handle => Assert.False(HandleLayout.IsCorner(handle)));
    }

    [Theory]
    [MemberData(nameof(KindsAtAnglesAndHandles))]
    public void A_handle_is_where_the_objects_rotated_outline_has_that_corner_or_side_middle(string kind, float angle, Handle handle)
    {
        var specimen = Specimens.Make(kind, angle);
        var box = SelectionBox.Of([specimen])!.Value;
        var outline = specimen.Outline ?? UprightOutline(specimen);

        var (fx, fy) = HandleLayout.Fractions(handle);
        var expected = (
            X: ((1 - fx) * (1 - fy) * outline[0].X) + (fx * (1 - fy) * outline[1].X) + (fx * fy * outline[2].X) + ((1 - fx) * fy * outline[3].X),
            Y: ((1 - fx) * (1 - fy) * outline[0].Y) + (fx * (1 - fy) * outline[1].Y) + (fx * fy * outline[2].Y) + ((1 - fx) * fy * outline[3].Y));
        Near.Point(expected, box.Point(handle));
    }

    [Fact]
    public void A_roomy_box_shows_all_eight_handles_corners_first()
    {
        var box = SelectionBox.Of([Rectangle()])!.Value;

        var shown = box.VisibleHandles(1f).ToArray();

        Assert.Equal(8, shown.Length);
        Assert.All(shown.Take(4), handle => Assert.True(HandleLayout.IsCorner(handle)));
    }

    [Fact]
    public void A_side_too_short_on_screen_gets_no_handle_in_its_middle_but_its_corners_stay()
    {
        var narrow = new SelectionBox((0, 0), (20, 200));

        var shown = narrow.VisibleHandles(1f).ToArray();

        Assert.DoesNotContain(Handle.Top, shown);
        Assert.DoesNotContain(Handle.Bottom, shown);
        Assert.Contains(Handle.Left, shown);
        Assert.Contains(Handle.Right, shown);
        Assert.Equal(6, shown.Length);
    }

    [Fact]
    public void A_tiny_box_has_just_its_four_corners()
    {
        var tiny = new SelectionBox((0, 0), (20, 10));

        Assert.Equal(4, tiny.VisibleHandles(1f).Count);
    }

    [Fact]
    public void Whether_a_side_has_room_is_judged_on_the_screen_so_zooming_in_brings_the_handles_back()
    {
        var box = new SelectionBox((0, 0), (18, 18));

        Assert.Equal(4, box.VisibleHandles(1f).Count);
        Assert.Equal(8, box.VisibleHandles(3f).Count);
        Assert.Equal(4, box.VisibleHandles(0.2f).Count);
    }

    [Theory]
    [MemberData(nameof(AllHandles))]
    public void Pressing_exactly_on_a_handle_picks_that_handle(Handle handle)
    {
        var box = SelectionBox.Of([Rectangle(0.7f)])!.Value;

        Assert.Equal(handle, box.HandleAt(box.Point(handle), 1f, 11f));
    }

    [Fact]
    public void Pressing_away_from_every_handle_picks_none()
    {
        var box = SelectionBox.Of([Rectangle()])!.Value;

        Assert.Null(box.HandleAt(box.Middle, 1f, 11f));
        Assert.Null(box.HandleAt((box.Point(Handle.Right).X + 30, box.Point(Handle.Right).Y), 1f, 11f));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(0.5f)]
    [InlineData(4f)]
    public void The_reach_of_a_handle_is_in_screen_pixels_so_it_is_as_easy_to_grab_at_any_zoom(float zoom)
    {
        var box = new SelectionBox((0, 0), (1000, 1000));
        var (x, y) = box.Point(Handle.Right);

        Assert.Equal(Handle.Right, box.HandleAt((x + (10f / zoom), y), zoom, 11f));
        Assert.Null(box.HandleAt((x + (12f / zoom), y), zoom, 11f));
    }

    [Fact]
    public void Where_handles_crowd_together_the_nearest_wins_and_a_corner_beats_a_side_that_is_equally_near()
    {
        var box = new SelectionBox((0, 0), (60, 60));

        var (cornerX, cornerY) = box.Point(Handle.TopLeft);
        Assert.Equal(Handle.TopLeft, box.HandleAt((cornerX + 1, cornerY + 1), 1f, 11f));
        var (sideX, sideY) = box.Point(Handle.Top);
        Assert.Equal(Handle.Top, box.HandleAt((sideX, sideY + 1), 1f, 11f));
    }

    [Theory]
    [MemberData(nameof(KindsAtAnglesAndHandles))]
    public void Dragging_a_handle_keeps_the_opposite_corner_or_side_and_the_handle_follows_the_pointer(string kind, float angle, Handle handle)
    {
        var before = Specimens.Make(kind, angle);
        var box = SelectionBox.Of([before])!.Value;
        var press = box.Point(handle);
        var grab = HandleResize.GrabOffset(before, handle, press);
        var flat = before.Frame.Height == 0;
        var (directionX, directionY) = Direction(handle);
        var pull = (X: 40f * directionX, Y: (flat ? 0f : 20f) * directionY);
        var (shiftX, shiftY) = GeometryMath.Rotate(pull, (0, 0), before.Angle);

        var after = HandleResize.Resize(before, handle, grab, (press.X + shiftX, press.Y + shiftY), Proportion.Free);

        var opposite = HandleLayout.OppositeFractions(handle);
        var place = HandleLayout.Fractions(handle);
        Near.Point(HandleResize.FrameCorner(before, opposite), HandleResize.FrameCorner(after, opposite));
        var handleBefore = HandleResize.FrameCorner(before, place);
        Near.Point((handleBefore.X + shiftX, handleBefore.Y + shiftY), HandleResize.FrameCorner(after, place));
        Near.Equal(before.Frame.Width + (directionX == 0 ? 0 : 40), after.Frame.Width);
        Near.Equal(before.Frame.Height + (directionY == 0 || flat ? 0 : 20), after.Frame.Height);
        Near.Equal(before.Angle, after.Angle);
        Assert.Equal(before.Id, after.Id);
    }

    [Theory]
    [MemberData(nameof(KindsAtAnglesAndHandles))]
    public void Pressing_a_handle_and_letting_go_without_moving_changes_nothing(string kind, float angle, Handle handle)
    {
        var before = Specimens.Make(kind, angle);
        var press = SelectionBox.Of([before])!.Value.Point(handle);
        var grab = HandleResize.GrabOffset(before, handle, press);

        var after = HandleResize.Resize(before, handle, grab, press, Proportion.Free);

        Near.Box(before.Frame, after.Frame);
        Near.Point(before.Middle, after.Middle);
    }

    [Fact]
    public void A_note_cannot_be_made_narrower_than_40_by_a_side_handle_either()
    {
        var note = new NoteObject("n", new Bounds(0, 0, 100, 100), new NoteAppearance(TestColors.Yellow));

        var narrow = note.Resized((0, 50), (3, 50), KeptDimension.Height);

        Near.Box(new Bounds(0, 0, 40, 100), narrow.Frame);
    }

    [Theory]
    [InlineData(Handle.Right, 0f)]
    [InlineData(Handle.Left, 0f)]
    [InlineData(Handle.Top, 0.8f)]
    [InlineData(Handle.Bottom, -1.1f)]
    public void A_side_handle_on_a_picture_stretches_it_in_one_dimension_even_while_corners_keep_its_shape(Handle handle, float angle)
    {
        var picture = new PictureObject("a", new Bounds(0, 0, 100, 60), null, angle);
        var press = SelectionBox.Of([picture])!.Value.Point(handle);
        var grab = HandleResize.GrabOffset(picture, handle, press);
        var (directionX, directionY) = Direction(handle);
        var (shiftX, shiftY) = GeometryMath.Rotate((50f * directionX, 50f * directionY), (0, 0), angle);

        var after = HandleResize.Resize(picture, handle, grab, (press.X + shiftX, press.Y + shiftY), Proportion.Kept);

        Near.Equal(directionX == 0 ? 100f : 150f, after.Frame.Width);
        Near.Equal(directionY == 0 ? 60f : 110f, after.Frame.Height);
    }

    [Theory]
    [InlineData(Handle.TopLeft)]
    [InlineData(Handle.TopRight)]
    [InlineData(Handle.BottomRight)]
    [InlineData(Handle.BottomLeft)]
    public void Every_corner_of_text_keeps_the_opposite_corner_and_scales_the_font(Handle handle)
    {
        var text = (TextObject)Specimens.Make("text", 0.5f);
        var press = SelectionBox.Of([text])!.Value.Point(handle);
        var grab = HandleResize.GrabOffset(text, handle, press);
        var (directionX, directionY) = Direction(handle);
        var (shiftX, shiftY) = GeometryMath.Rotate((directionX * text.Frame.Width, directionY * text.Frame.Height), (0, 0), 0.5f);

        var after = (TextObject)HandleResize.Resize(text, handle, grab, (press.X + shiftX, press.Y + shiftY), Proportion.Kept);

        Near.Equal(text.Size * 2, after.Size);
        var opposite = HandleLayout.OppositeFractions(handle);
        Near.Point(HandleResize.FrameCorner(text, opposite), HandleResize.FrameCorner(after, opposite));
    }

    [Theory]
    [MemberData(nameof(AllHandles))]
    public void A_group_scaled_by_a_handle_leaves_the_opposite_corner_or_side_where_it_is(Handle handle)
    {
        var press = GroupPlace(handle);
        var grab = GroupResize.GrabOffset(_groupBox, handle, press);

        var scale = GroupResize.Scale(_groupBox, handle, grab, (press.X + 60, press.Y + 45), Proportion.Free);

        var (ox, oy) = HandleLayout.OppositeFractions(handle);
        float oppositeX = _groupBox.X + (_groupBox.Width * ox), oppositeY = _groupBox.Y + (_groupBox.Height * oy);
        Near.Equal(oppositeX, scale.MapX(oppositeX));
        Near.Equal(oppositeY, scale.MapY(oppositeY));
    }

    [Theory]
    [MemberData(nameof(AllHandles))]
    public void A_group_scaled_by_a_handle_puts_that_handle_where_the_pointer_took_it_on_the_axes_it_controls(Handle handle)
    {
        var (fx, fy) = HandleLayout.Fractions(handle);
        var (handleX, handleY) = GroupPlace(handle);
        var grab = GroupResize.GrabOffset(_groupBox, handle, (handleX, handleY));

        var scale = GroupResize.Scale(_groupBox, handle, grab, (handleX + 60, handleY + 45), Proportion.Free);

        if (fx == 0.5f)
        {
            Assert.Equal(1f, scale.ScaleX);
        }
        else
        {
            Near.Equal(handleX + 60, scale.MapX(handleX));
        }

        if (fy == 0.5f)
        {
            Assert.Equal(1f, scale.ScaleY);
        }
        else
        {
            Near.Equal(handleY + 45, scale.MapY(handleY));
        }
    }

    [Theory]
    [MemberData(nameof(AllHandles))]
    public void Pressing_a_group_handle_and_not_moving_changes_nothing_even_when_pressed_off_centre(Handle handle)
    {
        var (placeX, placeY) = GroupPlace(handle);
        var press = (placeX + 4, placeY - 3);
        var grab = GroupResize.GrabOffset(_groupBox, handle, press);

        var scale = GroupResize.Scale(_groupBox, handle, grab, press, Proportion.Free);

        Assert.Equal((1f, 1f), (scale.ScaleX, scale.ScaleY));
    }

    [Fact]
    public void A_proportional_corner_scales_both_ways_the_same_and_a_side_handle_ignores_proportional()
    {
        var box = new Bounds(0, 0, 400, 200);

        var corner = GroupResize.Scale(box, Handle.BottomRight, (0f, 0f), (800, 250), Proportion.Kept);
        var side = GroupResize.Scale(box, Handle.Right, (0f, 0f), (800, 250), Proportion.Kept);

        Assert.Equal(corner.ScaleX, corner.ScaleY);
        Near.Equal(2f, corner.ScaleX);
        Near.Equal(2f, side.ScaleX);
        Assert.Equal(1f, side.ScaleY);
    }

    [Theory]
    [InlineData(Handle.Left)]
    [InlineData(Handle.TopLeft)]
    [InlineData(Handle.Top)]
    public void A_group_handle_dragged_past_the_opposite_side_stops_at_a_twentieth_of_the_size_and_never_flips(Handle handle)
    {
        var scale = GroupResize.Scale(_groupBox, handle, (0f, 0f), (10_000, 10_000), Proportion.Free);

        Assert.True(scale.ScaleX >= 0.05f && scale.ScaleY >= 0.05f);
        if (HandleLayout.Fractions(handle).X != 0.5f)
        {
            Near.Equal(0.05f, scale.ScaleX);
        }
    }

    [Fact]
    public void A_group_scaled_from_the_left_or_top_extends_leftwards_or_upwards_with_the_far_side_fixed()
    {
        var leftWider = GroupResize.Scale(_groupBox, Handle.Left, (0f, 0f), (0, 350), Proportion.Free);
        var topTaller = GroupResize.Scale(_groupBox, Handle.Top, (0f, 0f), (300, 100), Proportion.Free);

        Near.Equal(500f / 400f, leftWider.ScaleX);
        Near.Equal(500f, leftWider.MapX(500));
        Near.Equal(0f, leftWider.MapX(100));
        Near.Equal(400f / 300f, topTaller.ScaleY);
        Near.Equal(500f, topTaller.MapY(500));
        Near.Equal(100f, topTaller.MapY(200));
    }

    private static (float X, float Y)[] UprightOutline(BoardObject specimen)
    {
        var bounds = specimen.Bounds;
        return [(bounds.X, bounds.Y), (bounds.Right, bounds.Y), (bounds.Right, bounds.Bottom), (bounds.X, bounds.Bottom)];
    }

    /// <summary>Which way a drag by this handle moves along each of the object's own axes: -1, 0 or +1.</summary>
    private static (float X, float Y) Direction(Handle handle)
    {
        var (fx, fy) = HandleLayout.Fractions(handle);
        return (Sign(fx), Sign(fy));
    }

    private static float Sign(float fraction) => fraction switch
    {
        1f => 1f,
        0f => -1f,
        _ => 0f,
    };

    private static (float X, float Y) GroupPlace(Handle handle)
    {
        var (fx, fy) = HandleLayout.Fractions(handle);
        return (_groupBox.X + (_groupBox.Width * fx), _groupBox.Y + (_groupBox.Height * fy));
    }

    private static ShapeObject Rectangle(float angle = 0f) =>
        new(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 50), new ShapeAppearance(TestColors.Red, 4, Fill: true), null, angle);
}
