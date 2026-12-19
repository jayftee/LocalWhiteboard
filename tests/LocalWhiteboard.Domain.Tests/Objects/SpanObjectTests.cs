using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class SpanObjectTests
{
    private static readonly ShapeCorners _corners = new(0, 0, 100, 50);
    private static readonly ShapeAppearance _appearance = new(TestColors.Red, 4, Fill: false);

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    public void Lines_and_arrows_are_their_own_kind_of_object(ShapeKind kind)
    {
        Assert.IsType<LineObject>(SpanObject.Of(kind, _corners, _appearance));
        Assert.Throws<ArgumentException>(() => new ShapeObject(kind, _corners, _appearance));
    }

    [Theory]
    [InlineData(ShapeKind.Rectangle)]
    [InlineData(ShapeKind.Ellipse)]
    [InlineData(ShapeKind.Triangle)]
    [InlineData(ShapeKind.Diamond)]
    public void Closed_shapes_are_not_lines(ShapeKind kind)
    {
        Assert.IsType<ShapeObject>(SpanObject.Of(kind, _corners, _appearance));
        Assert.Throws<ArgumentException>(() => new LineObject(kind, _corners, _appearance));
    }
}
