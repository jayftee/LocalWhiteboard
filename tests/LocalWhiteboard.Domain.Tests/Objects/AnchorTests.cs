using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

/// <summary>Where a line or arrow can attach to each kind of object.</summary>
public sealed class AnchorTests
{
    private const float QuarterTurn = MathF.PI / 2;

    [Theory]
    [InlineData("rectangle")]
    [InlineData("ellipse")]
    [InlineData("diamond")]
    [InlineData("note")]
    [InlineData("picture")]
    [InlineData("text")]
    public void A_box_has_one_at_the_middle_of_each_side_of_its_frame(string kind)
    {
        var specimen = Specimens.Make(kind);
        var frame = specimen.Frame;
        var (middleX, middleY) = frame.Middle;

        Assert.Equal(
            [
                new Anchor(AnchorSide.Top, (middleX, frame.Y)),
                new Anchor(AnchorSide.Right, (frame.Right, middleY)),
                new Anchor(AnchorSide.Bottom, (middleX, frame.Bottom)),
                new Anchor(AnchorSide.Left, (frame.X, middleY)),
            ],
            specimen.Anchors);
    }

    [Fact]
    public void A_triangle_has_its_top_corner_and_the_middles_of_its_slanted_sides_and_base()
    {
        var triangle = Box(ShapeKind.Triangle, 0f);

        Assert.Equal(
            [
                new Anchor(AnchorSide.Top, (150f, 100f)),
                new Anchor(AnchorSide.Right, (175f, 130f)),
                new Anchor(AnchorSide.Bottom, (150f, 160f)),
                new Anchor(AnchorSide.Left, (125f, 130f)),
            ],
            triangle.Anchors);
    }

    [Theory]
    [InlineData(ShapeKind.Rectangle, 180f, 130f, 150f, 180f)]
    [InlineData(ShapeKind.Triangle, 180f, 130f, 150f, 155f)]
    public void They_turn_with_the_object(ShapeKind kind, float topX, float topY, float rightX, float rightY)
    {
        var turned = Box(kind, QuarterTurn);

        Near.Point((topX, topY), turned.Anchors[0].Position);
        Near.Point((rightX, rightY), turned.Anchors[1].Position);
    }

    [Theory]
    [InlineData("stroke")]
    [InlineData("line")]
    [InlineData("arrow")]
    [InlineData("multi-line")]
    [InlineData("multi-arrow")]
    public void Strokes_lines_and_arrows_have_none(string kind) => Assert.Empty(Specimens.Make(kind).Anchors);

    private static ShapeObject Box(ShapeKind kind, float angle) =>
        new(kind, new ShapeCorners(100, 100, 200, 160), new ShapeAppearance(TestColors.Red, 4, Fill: false), null, angle);
}
