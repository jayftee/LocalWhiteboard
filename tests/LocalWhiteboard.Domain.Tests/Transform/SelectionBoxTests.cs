using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Transform;

/// <summary>The box a selection is shown with, the rotation handle, and resizing from the corner handle.</summary>
public sealed class SelectionBoxTests
{
    private const float QuarterRotation = MathF.PI / 2;

    public static TheoryData<string> Kinds => Specimens.Names;

    public static TheoryData<string> AngledKinds => [.. Specimens.AngledKinds];

    public static TheoryData<string, float> KindsAtAngles()
    {
        var data = new TheoryData<string, float>();
        foreach (var kind in Specimens.FreelySizedKinds)
        {
            foreach (var angle in new[] { 0f, 0.6f, -1.2f })
            {
                data.Add(kind, angle);
            }
        }

        return data;
    }

    [Fact]
    public void Nothing_selected_has_no_box()
    {
        Assert.Null(SelectionBox.Of([]));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void One_upright_object_has_exactly_the_box_it_always_had(string kind)
    {
        var specimen = Specimens.Make(kind);

        var box = SelectionBox.Of([specimen])!.Value;

        Near.Box(specimen.Bounds, UprightBox(box));
        Assert.Equal(0f, box.Angle);
    }

    [Fact]
    public void One_rotated_object_has_its_own_rotated_box_including_the_line_width()
    {
        var rotated = Rectangle(QuarterRotation);

        var box = SelectionBox.Of([rotated])!.Value;

        Assert.Equal((50f, 25f, 104f, 54f), (box.Middle.X, box.Middle.Y, box.Size.Width, box.Size.Height));
        Near.Equal(QuarterRotation, box.Angle);
    }

    [Fact]
    public void Several_objects_have_the_upright_box_round_all_of_them_even_when_they_are_rotated()
    {
        var first = Rectangle(0.7f);
        var second = new NoteObject("n", new Bounds(300, 200, 100, 60), new NoteAppearance(TestColors.Yellow), null, -1.1f);

        var box = SelectionBox.Of([first, second])!.Value;

        Near.Box(Bounds.Union(first.Bounds, second.Bounds), UprightBox(box));
        Assert.Equal(0f, box.Angle);
    }

    [Theory]
    [MemberData(nameof(AngledKinds))]
    public void The_corner_points_of_a_rotated_box_are_the_corners_of_the_objects_outline(string kind)
    {
        var rotated = Specimens.Make(kind, 0.9f);
        var box = SelectionBox.Of([rotated])!.Value;
        var outline = rotated.Outline!;

        Near.Point(outline[0], box.Point((0, 0)));
        Near.Point(outline[1], box.Point((1, 0)));
        Near.Point(outline[2], box.ResizeHandle);
        Near.Point(outline[3], box.Point((0, 1)));
        Near.Point(((outline[0].X + outline[1].X) / 2, (outline[0].Y + outline[1].Y) / 2), box.RotateStemStart);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(0.25f)]
    [InlineData(4f)]
    public void The_rotation_handle_is_a_fixed_number_of_screen_pixels_beyond_the_top_edge_at_any_zoom(float zoom)
    {
        var box = SelectionBox.Of([Rectangle()])!.Value;
        var start = box.RotateStemStart;

        var handle = box.RotateHandle(zoom);

        Near.Equal(SelectionBox.RotateStemPixels / zoom, GeometryMath.Hypot(handle.X - start.X, handle.Y - start.Y));
        Near.Equal(start.X, handle.X);
        Assert.True(handle.Y < start.Y);
    }

    [Theory]
    [InlineData(0.6f)]
    [InlineData(QuarterRotation)]
    [InlineData(-2.5f)]
    public void On_a_rotated_box_the_rotation_handle_is_beyond_the_top_edge_along_its_own_up_direction(float angle)
    {
        var box = SelectionBox.Of([Rectangle(angle)])!.Value;
        var start = box.RotateStemStart;
        var handle = box.RotateHandle(1f);

        var (backX, backY) = GeometryMath.Rotate((handle.X - start.X, handle.Y - start.Y), (0, 0), -angle);

        Near.Equal(0f, backX);
        Near.Equal(-SelectionBox.RotateStemPixels, backY);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(0.5f)]
    [InlineData(4f)]
    public void The_rotation_handle_is_hit_within_a_radius_of_screen_pixels_at_any_zoom(float zoom)
    {
        var box = SelectionBox.Of([Rectangle()])!.Value;
        var (handleX, handleY) = box.RotateHandle(zoom);

        Assert.True(box.HitRotateHandle((handleX + (10f / zoom), handleY), zoom, 11f));
        Assert.False(box.HitRotateHandle((handleX + (12f / zoom), handleY), zoom, 11f));
    }

    [Fact]
    public void The_rotation_handle_of_a_rotated_box_is_hit_where_it_now_is_not_where_it_was()
    {
        var upright = new SelectionBox((200, 100), (400, 200));
        var rotated = new SelectionBox((200, 100), (400, 200), QuarterRotation);

        Assert.True(rotated.HitRotateHandle(rotated.RotateHandle(1f), 1f, 11f));
        Assert.False(rotated.HitRotateHandle(upright.RotateHandle(1f), 1f, 11f));
    }

    [Theory]
    [MemberData(nameof(KindsAtAngles))]
    public void Dragging_the_handle_keeps_the_opposite_corner_and_follows_the_pointer(string kind, float angle)
    {
        var specimen = Specimens.Make(kind, angle);
        var box = SelectionBox.Of([specimen])!.Value;
        var press = box.ResizeHandle;
        var grab = HandleResize.GrabOffset(specimen, Handle.BottomRight, press);
        var flat = specimen.Frame.Height == 0;
        var drag = GeometryMath.Rotate((press.X + 40, press.Y + (flat ? 0 : 20)), press, specimen.Angle);

        var after = HandleResize.Resize(specimen, Handle.BottomRight, grab, drag, Proportion.Free);

        Near.Point(HandleResize.FrameCorner(specimen, (0, 0)), HandleResize.FrameCorner(after, (0, 0)));
        Near.Equal(specimen.Frame.Width + 40, after.Frame.Width);
        Near.Equal(flat ? 0f : specimen.Frame.Height + 20, after.Frame.Height);
        Near.Equal(specimen.Angle, after.Angle);
    }

    [Fact]
    public void Pressing_the_handle_without_moving_changes_nothing_however_far_outside_the_frame_the_handle_is()
    {
        var specimen = Specimens.Make("rectangle", 0.6f);
        var press = SelectionBox.Of([specimen])!.Value.ResizeHandle;
        var grab = HandleResize.GrabOffset(specimen, Handle.BottomRight, press);

        var after = HandleResize.Resize(specimen, Handle.BottomRight, grab, press, Proportion.Free);

        Near.Box(specimen.Frame, after.Frame);
        Near.Point(specimen.Middle, after.Middle);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.6f)]
    [InlineData(-2.0f)]
    public void A_proportional_drag_keeps_the_shape_of_a_picture_whichever_way_the_pointer_goes(float angle)
    {
        var picture = new PictureObject("a", new Bounds(0, 0, 100, 60), null, angle);
        var opposite = HandleResize.FrameCorner(picture, (0, 0));
        var far = GeometryMath.Rotate((opposite.X + 400, opposite.Y + 70), opposite, angle);

        var after = HandleResize.Resize(picture, Handle.BottomRight, (0f, 0f), far, Proportion.Kept);

        Near.Equal(100f / 60f, after.Frame.Width / after.Frame.Height);
        Near.Equal(400f, after.Frame.Width);
        Near.Point(opposite, HandleResize.FrameCorner(after, (0, 0)));
    }

    [Fact]
    public void A_free_drag_of_the_same_picture_stretches_it_as_pulled()
    {
        var picture = new PictureObject("a", new Bounds(0, 0, 100, 60));

        var after = HandleResize.Resize(picture, Handle.BottomRight, (0f, 0f), (400, 70), Proportion.Free);

        Near.Equal(400f, after.Frame.Width);
        Near.Equal(70f, after.Frame.Height);
    }

    private static Bounds UprightBox(SelectionBox box) =>
        new(box.Middle.X - (box.Size.Width / 2), box.Middle.Y - (box.Size.Height / 2), box.Size.Width, box.Size.Height);

    private static ShapeObject Rectangle(float angle = 0f) =>
        new(ShapeKind.Rectangle, new ShapeCorners(0, 0, 100, 50), new ShapeAppearance(TestColors.Red, 4, Fill: true), null, angle);
}
