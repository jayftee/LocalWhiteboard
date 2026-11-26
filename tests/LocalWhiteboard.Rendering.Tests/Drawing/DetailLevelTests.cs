using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Rendering.Drawing;

namespace LocalWhiteboard.Rendering.Tests.Drawing;

public sealed class DetailLevelTests
{
    [Fact]
    public void AnObjectUnderFourTenthsOfAPixelOnScreenIsNotDrawn() =>
        Assert.True(DetailLevel.IsTooSmallToSee(new Bounds(0, 0, 0.39f, 0.2f), zoom: 1f));

    [Theory]
    [InlineData(0.4f)]
    [InlineData(40f)]
    public void AnObjectOfFourTenthsOfAPixelOrMoreIsDrawn(float pixels) =>
        Assert.False(DetailLevel.IsTooSmallToSee(new Bounds(0, 0, pixels, pixels / 2), zoom: 1f));

    [Fact]
    public void TheLongerSideOfAnObjectDecidesWhetherItIsSeen() =>
        Assert.False(DetailLevel.IsTooSmallToSee(new Bounds(0, 0, 0f, 1f), zoom: 0.5f));

    [Fact]
    public void BeingTooSmallToSeeDoesNotDependOnTheDetail() =>
        Assert.False(DetailLevel.IsTooSmallToSee(new Bounds(0, 0, 10f, 10f), zoom: 0.05f));

    [Theory]
    [InlineData(2.4f, StrokeLook.Dot)]
    [InlineData(2.5f, StrokeLook.Sketch)]
    [InlineData(13.9f, StrokeLook.Sketch)]
    [InlineData(14f, StrokeLook.Full)]
    public void AStrokeIsADotUnderTwoAndAHalfPixelsAndTwoSegmentsUnderFourteen(float pixels, StrokeLook look) =>
        Assert.Equal(look, DetailLevel.StrokeLookFor(new Bounds(0, 0, pixels * 10, 1f), zoom: 0.1f, detail: 1f));

    [Theory]
    [InlineData(14f, StrokeLook.Dot)]
    [InlineData(15f, StrokeLook.Sketch)]
    [InlineData(83f, StrokeLook.Sketch)]
    [InlineData(84f, StrokeLook.Full)]
    public void ACoarserDetailDrawsBiggerStrokesAsDotsAndSketches(float pixels, StrokeLook look) =>
        Assert.Equal(look, DetailLevel.StrokeLookFor(new Bounds(0, 0, 1f, pixels), zoom: 1f, detail: 6f));

    [Theory]
    [InlineData(3f, 0.1f, 12f)]
    [InlineData(3f, 1f, 3f)]
    public void ADotIsNeverSmallerThanAboutAPixel(float width, float zoom, float size) =>
        Assert.Equal(size, DetailLevel.DotSize(width, zoom), 3);

    [Theory]
    [InlineData(3f, 0.1f, 10f)]
    [InlineData(3f, 1f, 3f)]
    public void ASketchIsNeverThinnerThanOnePixel(float width, float zoom, float thickness) =>
        Assert.Equal(thickness, DetailLevel.SketchThickness(width, zoom), 3);
}
