using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class ResizeTests
{
    public static TheoryData<string, float> KindsAtAngles()
    {
        var data = new TheoryData<string, float>();
        foreach (var kind in Specimens.FreelySizedKinds)
        {
            foreach (var angle in new[] { 0f, 0.6f, -1.2f, 3.0f })
            {
                data.Add(kind, angle);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(KindsAtAngles))]
    public void The_opposite_shape_handle_stays_put_and_the_dragged_corner_follows_the_pointer(string kind, float angle)
    {
        var before = Specimens.Make(kind, angle);
        var opposite = Specimens.FrameCorner(before, (0, 0));
        var flat = before.Frame.Height == 0;
        var pointer = Dragged(before, (40, flat ? 0 : 20));

        var after = before.Resized(opposite, pointer);

        Near.Point(opposite, Specimens.FrameCorner(after, (0, 0)));
        Near.Point(pointer, Specimens.FrameCorner(after, (1, 1)));
        Near.Equal(before.Frame.Width + 40, after.Frame.Width);
        Near.Equal(flat ? 0f : before.Frame.Height + 20, after.Frame.Height);
        Near.Equal(before.Angle, after.Angle);
        Assert.Equal(before.Id, after.Id);
    }

    [Theory]
    [MemberData(nameof(KindsAtAngles))]
    public void Shrinking_keeps_the_opposite_shape_handle_too(string kind, float angle)
    {
        var before = Specimens.Make(kind, angle);
        var opposite = Specimens.FrameCorner(before, (0, 0));
        var flat = before.Frame.Height == 0;
        var pointer = Dragged(before, (-30, flat ? 0 : -15));

        var after = before.Resized(opposite, pointer);

        Near.Point(opposite, Specimens.FrameCorner(after, (0, 0)));
        Near.Point(pointer, Specimens.FrameCorner(after, (1, 1)));
    }

    [Fact]
    public void A_rectangle_dragged_larger_upright_is_exactly_the_frame_the_two_corners_span()
    {
        var rectangle = Rectangle(new ShapeCorners(0, 0, 100, 50));

        var resized = Assert.IsType<ShapeObject>(rectangle.Resized((0, 0), (200, 100)));

        Near.Box(new Bounds(0, 0, 200, 100), resized.Frame);
    }

    [Fact]
    public void A_rotated_rectangle_grows_along_its_own_sides_with_the_opposite_shape_handle_fixed_and_keeps_its_angle()
    {
        var rotated = Rectangle(new ShapeCorners(0, 0, 100, 50), MathF.PI / 2);

        var resized = Assert.IsType<ShapeObject>(rotated.Resized((75, -25), (-25, 175)));

        Near.Box(new Bounds(-75, 25, 200, 100), resized.Frame);
        Near.Equal(MathF.PI / 2, resized.Angle);
        Near.Point((25, 75), resized.Middle);
    }

    [Fact]
    public void Dragging_past_the_opposite_shape_handle_makes_the_frame_grow_on_the_other_side_of_it_and_mirrors_nothing()
    {
        var rectangle = Rectangle(new ShapeCorners(10, 20, 110, 80));

        var resized = Assert.IsType<ShapeObject>(rectangle.Resized((10, 20), (-30, -40)));

        Near.Box(new Bounds(-30, -40, 40, 60), resized.Frame);
        Assert.Equal(0f, resized.Angle);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.9f)]
    public void A_stroke_keeps_each_point_at_the_same_fraction_of_its_frame(float angle)
    {
        var stroke = (StrokeObject)Specimens.Make("stroke", angle);
        var frame = stroke.Frame;
        var opposite = Specimens.FrameCorner(stroke, (0, 0));
        var pointer = Dragged(stroke, (100, 60));

        var resized = (StrokeObject)stroke.Resized(opposite, pointer);

        var newFrame = resized.Frame;
        for (var index = 0; index < stroke.Points.Count; index++)
        {
            Near.Equal((stroke.Points[index].X - frame.X) / frame.Width, (resized.Points[index].X - newFrame.X) / newFrame.Width);
            Near.Equal((stroke.Points[index].Y - frame.Y) / frame.Height, (resized.Points[index].Y - newFrame.Y) / newFrame.Height);
            Assert.Equal(stroke.Points[index].Pressure, resized.Points[index].Pressure);
        }

        Assert.Equal(stroke.Width, resized.Width);
    }

    [Fact]
    public void A_flat_stroke_stays_flat_whatever_the_pointer_does_across_it()
    {
        var flat = (StrokeObject)Specimens.Make("flat stroke");

        var resized = (StrokeObject)flat.Resized((0, 0), (250, 80));

        Near.Equal(250f, resized.Frame.Width);
        Assert.All(resized.Points, point => Near.Equal(0f, point.Y));
    }

    [Fact]
    public void A_rotated_line_is_stretched_along_its_own_length_with_its_start_fixed()
    {
        var line = (LineObject)Specimens.Make("line");
        var straight = (LineObject)line.Rotated(line.Middle, 0.4f);
        var (start, end) = straight.Ends();
        var along = ((end.X - start.X) / 100f, (end.Y - start.Y) / 100f);
        (float X, float Y) pointer = (start.X + (along.Item1 * 160), start.Y + (along.Item2 * 160));

        var resized = (LineObject)straight.Resized(start, pointer);

        var (newStart, newEnd) = resized.Ends();
        Near.Point(start, newStart);
        Near.Point(pointer, newEnd);
        Near.Equal(0f, resized.Frame.Height);
    }

    [Fact]
    public void A_note_cannot_be_dragged_smaller_than_40_nor_a_picture_than_20()
    {
        var note = new NoteObject("n", new Bounds(0, 0, 100, 100), new NoteAppearance(TestColors.Yellow));
        var picture = new PictureObject("a", new Bounds(0, 0, 100, 100));

        var smallNote = Assert.IsType<NoteObject>(note.Resized((0, 0), (3, 3)));
        var smallPicture = Assert.IsType<PictureObject>(picture.Resized((0, 0), (3, 3)));

        Near.Box(new Bounds(0, 0, 40, 40), smallNote.Frame);
        Near.Box(new Bounds(0, 0, 20, 20), smallPicture.Frame);
    }

    [Fact]
    public void Text_takes_a_font_size_not_a_box_so_its_opposite_shape_handle_stays_and_its_size_follows_the_average_stretch()
    {
        var text = new TextObject(new TextBlock("abcd", 100, 200), new TextAppearance(TestColors.Red, 20), FakeTextMeasurer.Instance);
        var frame = text.Frame;

        var resized = Assert.IsType<TextObject>(text.Resized((100, 200), (frame.Right + 50, frame.Bottom + 25)));

        Assert.Equal(40f, resized.Size);
        Near.Point((100, 200), (resized.Frame.X, resized.Frame.Y));
    }

    [Fact]
    public void Resizing_does_not_change_the_original()
    {
        var rectangle = Rectangle(new ShapeCorners(0, 0, 100, 50));

        rectangle.Resized((0, 0), (500, 500));

        Near.Box(new Bounds(0, 0, 100, 50), rectangle.Frame);
    }

    private static ShapeObject Rectangle(ShapeCorners corners, float angle = 0f) =>
        new(ShapeKind.Rectangle, corners, new ShapeAppearance(TestColors.Red, 4, Fill: false), null, angle);

    private static (float X, float Y) Dragged(BoardObject specimen, (float X, float Y) growth)
    {
        var opposite = Specimens.FrameCorner(specimen, (0, 0));
        return GeometryMath.Rotate((opposite.X + specimen.Frame.Width + growth.X, opposite.Y + specimen.Frame.Height + growth.Y), opposite, specimen.Angle);
    }
}
