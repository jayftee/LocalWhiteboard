using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;

namespace LocalWhiteboard.Domain.Tests.Transform;

/// <summary>Aligning: how far a box moves so its edge or middle lines up with the same edge or middle of a target.</summary>
public sealed class AlignmentTests
{
    private static readonly Bounds _target = new(100, 100, 100, 60);
    private static readonly Bounds _box = new(300, 200, 40, 20);

    [Theory]
    [InlineData(AlignEdge.Left, -200f, 0f)]
    [InlineData(AlignEdge.Center, -170f, 0f)]
    [InlineData(AlignEdge.Right, -140f, 0f)]
    [InlineData(AlignEdge.Top, 0f, -100f)]
    [InlineData(AlignEdge.Middle, 0f, -80f)]
    [InlineData(AlignEdge.Bottom, 0f, -60f)]
    public void A_box_moves_only_across_or_only_down_to_line_up_with_the_target(AlignEdge edge, float across, float down)
    {
        Assert.Equal((across, down), Alignment.ShiftFor(_box, _target, edge));
    }

    [Fact]
    public void A_turned_object_lines_up_by_its_bounds_not_its_frame()
    {
        var turned = new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(300, 200, 340, 220), new ShapeAppearance(TestColors.Red, 0f, true)).Rotated((320, 210), MathF.PI / 4);

        var aligned = Alignment.Aligned(turned, _target, AlignEdge.Left);

        Near.Equal(100f, aligned.Bounds.X);
        Near.Equal(turned.Bounds.Y, aligned.Bounds.Y);
        Assert.Equal(turned.Id, aligned.Id);
        Assert.Equal(turned.Angle, aligned.Angle);
    }

    [Fact]
    public void A_thick_line_lines_up_by_its_painted_edge()
    {
        var thick = new ShapeObject(ShapeKind.Rectangle, new ShapeCorners(300, 200, 340, 220), new ShapeAppearance(TestColors.Red, 10f, false));

        var aligned = Alignment.Aligned(thick, _target, AlignEdge.Right);

        Near.Equal(200f, aligned.Bounds.Right);
        Near.Equal(195f, aligned.Frame.Right);
    }
}
