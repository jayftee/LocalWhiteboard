using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class RotationTests
{
    private const float QuarterRotation = MathF.PI / 2;

    public static TheoryData<string> NamesOnly => Specimens.Names;

    public static TheoryData<string, float, (float X, float Y)> Rotations() => RotationsOf(Specimens.Kinds);

    public static TheoryData<string, float, (float X, float Y)> AngledRotations() => RotationsOf(Specimens.AngledKinds);

    [Theory]
    [MemberData(nameof(Rotations))]
    public void Rotating_moves_every_point_of_the_object_as_a_rigid_whole_about_the_pivot(string kind, float radians, (float X, float Y) pivot)
    {
        var before = Specimens.Make(kind);
        var after = before.Rotated(pivot, radians);

        var expected = Specimens.OnObject(before).Select(point => GeometryMath.Rotate(point, pivot, radians)).ToArray();
        var actual = Specimens.OnObject(after);

        Assert.Equal(expected.Length, actual.Length);
        AllNear(expected, actual);
        Assert.Equal(before.Id, after.Id);
    }

    [Theory]
    [MemberData(nameof(Rotations))]
    public void After_rotating_the_object_is_hit_where_it_now_is(string kind, float radians, (float X, float Y) pivot)
    {
        var before = Specimens.Make(kind);
        var after = before.Rotated(pivot, radians);

        foreach (var point in Specimens.SurelyOn(before))
        {
            var rotated = GeometryMath.Rotate(point, pivot, radians);
            Assert.True(after.HitTest(rotated, 0.01f), $"{kind}: the rotated object should be hit at {rotated}");
        }
    }

    [Theory]
    [MemberData(nameof(NamesOnly))]
    public void After_swinging_far_round_a_pivot_the_object_is_no_longer_hit_where_it_was(string kind)
    {
        var before = Specimens.Make(kind);

        var after = before.Rotated((-80f, 130f), QuarterRotation);

        foreach (var point in Specimens.SurelyOn(before))
        {
            Assert.False(after.HitTest(point, 0.01f), $"{kind}: nothing should be left at {point}");
        }
    }

    [Theory]
    [MemberData(nameof(Rotations))]
    public void The_bounds_of_a_rotated_object_hold_all_of_it(string kind, float radians, (float X, float Y) pivot)
    {
        var after = Specimens.Make(kind).Rotated(pivot, radians);
        var bounds = after.Bounds;

        foreach (var (pointX, pointY) in Specimens.OnObject(after))
        {
            Assert.InRange(pointX, bounds.X - 1e-3f, bounds.Right + 1e-3f);
            Assert.InRange(pointY, bounds.Y - 1e-3f, bounds.Bottom + 1e-3f);
        }
    }

    [Theory]
    [MemberData(nameof(AngledRotations))]
    public void The_outline_is_the_rotated_frame_grown_to_surround_the_drawn_object_and_an_upright_object_has_none(string kind, float radians, (float X, float Y) pivot)
    {
        var before = Specimens.Make(kind);
        var after = before.Rotated(pivot, radians);
        var frame = after.Frame;
        var reach = (after.Bounds.Width - GeometryMath.RotatedFrameBounds(frame, after.Angle).Width) / 2;

        Assert.Null(before.Outline);
        var corners = Assert.IsAssignableFrom<IReadOnlyList<(float X, float Y)>>(after.Outline);
        Assert.Equal(4, corners.Count);
        Near.Point(GeometryMath.Rotate((frame.X - reach, frame.Y - reach), after.Middle, after.Angle), corners[0]);
        Near.Point(GeometryMath.Rotate((frame.Right + reach, frame.Bottom + reach), after.Middle, after.Angle), corners[2]);
        Near.Equal(after.Reach, reach);
        Assert.True(reach >= 0);
    }

    [Theory]
    [MemberData(nameof(Rotations))]
    public void A_rotation_followed_by_the_opposite_rotation_brings_the_object_back(string kind, float radians, (float X, float Y) pivot)
    {
        var before = Specimens.Make(kind);

        var back = before.Rotated(pivot, radians).Rotated(pivot, -radians);

        AllNear(Specimens.OnObject(before), Specimens.OnObject(back));
    }

    [Theory]
    [MemberData(nameof(NamesOnly))]
    public void Eight_eighth_rotations_make_a_full_circle_and_leave_the_object_where_it_began(string kind)
    {
        var before = Specimens.Make(kind);
        var rotated = before;
        for (var step = 0; step < 8; step++)
        {
            rotated = rotated.Rotated((35, -20), QuarterRotation / 2);
        }

        var expected = Specimens.OnObject(before);
        var actual = Specimens.OnObject(rotated);
        for (var index = 0; index < expected.Length; index++)
        {
            Assert.Equal(expected[index].X, actual[index].X, 0.05f);
            Assert.Equal(expected[index].Y, actual[index].Y, 0.05f);
        }
    }

    [Theory]
    [MemberData(nameof(NamesOnly))]
    public void Rotating_about_the_objects_own_middle_does_not_move_it(string kind)
    {
        var before = Specimens.Make(kind);

        var after = before.Rotated(before.Middle, 1.1f);

        Near.Point(before.Middle, after.Middle);
    }

    [Theory]
    [MemberData(nameof(NamesOnly))]
    public void Rotating_by_nothing_changes_nothing(string kind)
    {
        var before = Specimens.Make(kind);

        var after = before.Rotated((12, 34), 0f);

        AllNear(Specimens.OnObject(before), Specimens.OnObject(after));
        Near.Box(before.Bounds, after.Bounds);
    }

    [Theory]
    [MemberData(nameof(NamesOnly))]
    public void An_object_made_with_an_angle_is_the_same_as_the_upright_one_rotated_about_its_middle(string kind)
    {
        var upright = Specimens.Make(kind);

        var made = Specimens.Make(kind, 0.8f);
        var rotated = upright.Rotated(upright.Middle, 0.8f);

        AllNear(Specimens.OnObject(rotated), Specimens.OnObject(made));
    }

    [Theory]
    [MemberData(nameof(NamesOnly))]
    public void Moving_a_rotated_object_moves_it_without_rotating_it_back(string kind)
    {
        var rotated = Specimens.Make(kind, 0.8f);

        var moved = rotated.Transformed(Affine.Translate(25, -40));

        AllNear([.. Specimens.OnObject(rotated).Select(point => (point.X + 25, point.Y - 40))], Specimens.OnObject(moved));
        Near.Equal(rotated.Angle, moved.Angle);
    }

    [Fact]
    public void Changing_rotated_texts_wording_keeps_its_top_left_corner_where_it_is_on_the_board()
    {
        var text = (TextObject)Specimens.Make("text", 0.9f);
        var cornerBefore = Specimens.FrameCorner(text, (0, 0));

        var longer = text.WithText("some text here, and a good deal more of it");

        Near.Point(cornerBefore, Specimens.FrameCorner(longer, (0, 0)));
        Near.Equal(text.Angle, longer.Angle);
        Assert.True(longer.Frame.Width > text.Frame.Width);
    }

    [Fact]
    public void Changing_rotated_texts_size_keeps_its_top_left_corner_and_its_angle()
    {
        var text = (TextObject)Specimens.Make("text", -1.3f);
        var cornerBefore = Specimens.FrameCorner(text, (0, 0));

        var bigger = (TextObject)text.WithStrokeWidth(12);

        Near.Point(cornerBefore, Specimens.FrameCorner(bigger, (0, 0)));
        Near.Equal(text.Angle, bigger.Angle);
        Assert.Equal(StrokeStyle.TextSize(12), bigger.Size);
    }

    [Fact]
    public void Upright_text_keeps_its_position_when_its_wording_or_size_changes_as_it_always_did()
    {
        var text = (TextObject)Specimens.Make("text");

        var changed = (TextObject)text.WithText("different").WithStrokeWidth(9);

        Assert.Equal((text.X, text.Y), (changed.X, changed.Y));
    }

    [Fact]
    public void Recolouring_rotated_text_keeps_it_rotated()
    {
        var text = Specimens.Make("text", 0.7f);

        Near.Equal(0.7f, text.WithColor(new Rgb(1, 2, 3)).Angle);
    }

    [Fact]
    public void Moving_and_scaling_rotated_text_moves_it_by_its_middle_and_scales_the_font_evenly()
    {
        var text = (TextObject)Specimens.Make("text", 0.9f);
        var (middleX, middleY) = text.Middle;

        var scaled = (TextObject)text.Transformed(Affine.Scale(0, 0, 2, 2));

        Assert.Equal(text.Size * 2, scaled.Size);
        Near.Point((middleX * 2, middleY * 2), scaled.Middle);
        Near.Equal(text.Angle, scaled.Angle);
    }

    private static TheoryData<string, float, (float X, float Y)> RotationsOf(IReadOnlyList<string> kinds)
    {
        var data = new TheoryData<string, float, (float X, float Y)>();
        foreach (var name in kinds)
        {
            data.Add(name, 0.6f, (0f, 0f));
            data.Add(name, -2.2f, (55f, 45f));
            data.Add(name, QuarterRotation, (-80f, 130f));
        }

        return data;
    }

    private static void AllNear((float X, float Y)[] expectedPoints, (float X, float Y)[] actualPoints)
    {
        for (var index = 0; index < expectedPoints.Length; index++)
        {
            Near.Point(expectedPoints[index], actualPoints[index]);
        }
    }
}
