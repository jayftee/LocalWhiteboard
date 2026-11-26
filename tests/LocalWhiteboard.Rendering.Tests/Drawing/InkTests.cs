using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Rendering.Drawing;

namespace LocalWhiteboard.Rendering.Tests.Drawing;

public sealed class InkTests
{
    private static readonly Rgb _defaultInk = new(0x1b, 0x1b, 0x1b);
    private static readonly Rgb _red = new(0xe0, 0x31, 0x31);

    [Fact]
    public void TheDefaultInkIsTheNearBlackFirstPaletteColour() => Assert.Equal((_defaultInk, _defaultInk), (Ink.Default, Palettes.Main[0]));

    [Fact]
    public void OnADarkBoardTheDefaultInkIsDrawnNearWhite() => Assert.Equal(new Rgb(0xec, 0xec, 0xec), Ink.OnDarkBoard(_defaultInk));

    [Fact]
    public void OnADarkBoardAnyOtherInkIsDrawnAsItIs() => Assert.Equal(_red, Ink.OnDarkBoard(_red));

    [Fact]
    public void AnOpaqueColourKeepsItsChannels()
    {
        var color = Ink.ToColor(_red);

        Assert.Equal((255, 0xe0, 0x31, 0x31), (color.A, color.R, color.G, color.B));
    }

    [Theory]
    [InlineData(0.35f, 89)]
    [InlineData(0.22f, 56)]
    [InlineData(1.5f, 255)]
    [InlineData(-1f, 0)]
    public void SeeThroughInkHasItsOpacityRoundedAndClamped(float alpha, byte expected) => Assert.Equal(expected, Ink.ToColor(_red, alpha).A);
}
