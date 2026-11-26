using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Rendering.Drawing;

namespace LocalWhiteboard.Rendering.Tests.Drawing;

public sealed class NoteShadowTests
{
    [Fact]
    public void AnUprightNotesShadowFallsStraightDown()
    {
        var (across, down) = NoteShadow.Down(0f);

        Assert.Equal((0f, 1f), (across, down));
    }

    [Theory]
    [InlineData(0.3f)]
    [InlineData(1.5707964f)]
    [InlineData(-2.5f)]
    public void ARotatedNotesShadowStillFallsStraightDownTheScreen(float angle)
    {
        var (across, down) = GeometryMath.Rotate(NoteShadow.Down(angle), (0f, 0f), angle);

        Assert.Equal(0f, across, 4);
        Assert.Equal(1f, down, 4);
    }

    [Fact]
    public void TheShadowHasThreeLayersFadingAsTheyFallFurther()
    {
        Assert.Equal([(4f, 18), (2.5f, 26), (1f, 34)], NoteShadow.Layers.ToList());
    }
}
