using LocalWhiteboard.Rendering.Drawing;

namespace LocalWhiteboard.Rendering.Tests.Drawing;

public sealed class PressureWidthTests
{
    [Fact]
    public void FullPressureDrawsAboutOneAndAThirdTimesTheBaseWidth() => Assert.Equal(13.5f, PressureWidth.Of(10f, 1f), 3);

    [Fact]
    public void NoPressureStillDrawsAQuarterOfTheBaseWidth() => Assert.Equal(2.5f, PressureWidth.Of(10f, 0f), 3);

    [Fact]
    public void AMousePressDrawsJustUnderTheBaseWidth() => Assert.Equal(8f, PressureWidth.Of(10f, 0.5f), 3);

    [Fact]
    public void HarderPressureDrawsWider() => Assert.True(PressureWidth.Of(4f, 0.7f) > PressureWidth.Of(4f, 0.3f));
}
