using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Objects;

/// <summary>
/// Setting an object's angle to 0° stands it upright about the middle of its own frame. A line or arrow, judged by its
/// direction, ends up pointing right, horizontal through its middle.
/// </summary>
public sealed class UprightTests
{
    private static readonly ShapeAppearance _outlined = new(TestColors.Red, 2, Fill: false);

    public static TheoryData<string> FramedKinds => [.. Specimens.Kinds.Where(kind => kind is not ("line" or "arrow"))];

    [Theory]
    [MemberData(nameof(FramedKinds))]
    public void A_rotated_object_stands_upright_about_the_middle_of_its_own_frame(string kind)
    {
        var rotated = Specimens.Make(kind, 0.8f);

        var upright = rotated.Upright();

        Assert.Equal(0f, upright.Angle);
        Assert.Equal(rotated.Frame, upright.Frame);
        Assert.Equal(rotated.Id, upright.Id);
    }

    [Fact]
    public void A_slanted_line_never_rotated_goes_horizontal_through_its_middle_pointing_right_at_the_same_length()
    {
        var slanted = Line(10, 20, 90, 80);

        var upright = (ShapeObject)slanted.Upright();

        Assert.Equal(((0f, 50f), (100f, 50f)), upright.Ends());
        Assert.Equal(0f, upright.Angle);
        Assert.Equal(slanted.Id, upright.Id);
    }

    [Fact]
    public void A_rotated_arrow_goes_horizontal_through_its_middle_pointing_right()
    {
        var rotated = new ShapeObject(ShapeKind.Arrow, new ShapeCorners(0, 0, 100, 0), _outlined).Rotated((50, 0), 1f);

        var upright = (ShapeObject)rotated.Upright();

        var (start, end) = upright.Ends();
        Near.Point((0, 0), start);
        Near.Point((100, 0), end);
        Assert.Equal(0f, SelectionRotation.Direction(upright));
    }

    [Fact]
    public void A_line_pointing_left_turns_round_to_point_right()
    {
        var upright = (ShapeObject)Line(100, 0, 0, 0).Upright();

        Assert.Equal(((0f, 0f), (100f, 0f)), upright.Ends());
    }

    [Fact]
    public void An_upright_line_already_pointing_right_has_a_direction_of_exactly_zero()
    {
        var upright = Line(10, 20, 90, 80).Upright();

        Assert.Equal(0f, SelectionRotation.Direction(upright));
    }

    private static ShapeObject Line(float x1, float y1, float x2, float y2) => new(ShapeKind.Line, new ShapeCorners(x1, y1, x2, y2), _outlined);
}
