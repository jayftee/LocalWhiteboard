using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Text;
using LocalWhiteboard.Rendering.Tests.Support;
using LocalWhiteboard.Rendering.Text;

namespace LocalWhiteboard.Rendering.Tests;

[Trait("Category", "Graphics")]
public sealed class TextMeasuringTests
{
    private const float FontSize = 20f;

    public static TheoryData<string> Measurers => ["fake", "Win2D"];

    [GraphicsTheory]
    [MemberData(nameof(Measurers))]
    public void AWrappedTextIsExactlyItsWrapWidthWide(string measurer)
    {
        var (width, _) = Make(measurer).Measure(Specimens.LongWords, FontSize, 130f, default);

        Assert.Equal(130f, width);
    }

    [GraphicsTheory]
    [MemberData(nameof(Measurers))]
    public void ATextIsAtLeastOneLineTall(string measurer)
    {
        var textMeasurer = Make(measurer);

        Assert.True(textMeasurer.Measure("x", FontSize, 0f, default).Height >= FontSize * 1.25f);
        Assert.True(textMeasurer.Measure("x", FontSize, 300f, default).Height >= FontSize * 1.25f);
    }

    [GraphicsTheory]
    [MemberData(nameof(Measurers))]
    public void AnEmptyTextMeasuresAsOneSpace(string measurer)
    {
        var textMeasurer = Make(measurer);

        Assert.Equal(textMeasurer.Measure(" ", FontSize, 100f, default), textMeasurer.Measure(string.Empty, FontSize, 100f, default));
        Assert.Equal(textMeasurer.Measure(" ", FontSize, 0f, default).Height, textMeasurer.Measure(string.Empty, FontSize, 0f, default).Height);
    }

    [GraphicsTheory]
    [MemberData(nameof(Measurers))]
    public void BoldMakesLettersWider(string measurer)
    {
        var textMeasurer = Make(measurer);

        Assert.True(textMeasurer.Measure("Some words", FontSize, 0f, new TextStyle(Bold: true)).Width > textMeasurer.Measure("Some words", FontSize, 0f, default).Width);
    }

    [GraphicsTheory]
    [MemberData(nameof(Measurers))]
    public void AlignmentAndUnderlineDoNotChangeTheSize(string measurer)
    {
        var textMeasurer = Make(measurer);

        Assert.Equal(
            textMeasurer.Measure("Some words", FontSize, 0f, default),
            textMeasurer.Measure("Some words", FontSize, 0f, new TextStyle(Underline: true, Align: TextAlign.Right)));
        Assert.Equal(
            textMeasurer.Measure(Specimens.LongWords, FontSize, 120f, default),
            textMeasurer.Measure(Specimens.LongWords, FontSize, 120f, new TextStyle(Underline: true, Align: TextAlign.Center)));
    }

    [GraphicsFact]
    public void AWrappedTextTakesMoreLinesWhenItIsNarrower()
    {
        var measurer = new Win2DTextMeasurer();

        Assert.True(measurer.Measure(Specimens.LongWords, FontSize, 80f, default).Height > measurer.Measure(Specimens.LongWords, FontSize, 400f, default).Height);
    }

    [GraphicsFact]
    public void AnUnwrappedTextBreaksOnlyAtNewlines()
    {
        var measurer = new Win2DTextMeasurer();
        var oneLine = measurer.Measure("one two", FontSize, 0f, default);
        var twoLines = measurer.Measure("one\ntwo", FontSize, 0f, default);

        Assert.True(twoLines.Height > oneLine.Height);
        Assert.True(twoLines.Width < oneLine.Width);
    }

    private static ITextMeasurer Make(string measurer) => measurer == "fake" ? FakeTextMeasurer.Instance : new Win2DTextMeasurer();
}
