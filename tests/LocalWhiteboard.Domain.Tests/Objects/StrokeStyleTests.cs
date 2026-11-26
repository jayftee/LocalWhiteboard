using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Domain.Tests.Objects;

public sealed class StrokeStyleTests
{
    [Fact]
    public void The_size_slider_gives_each_tool_its_own_width_and_opacity()
    {
        Assert.Equal((1f, 1f), (StrokeStyle.Multiplier(StrokeTool.Pen), StrokeStyle.Alpha(StrokeTool.Pen)));
        Assert.Equal((0.6f, 0.85f), (StrokeStyle.Multiplier(StrokeTool.Pencil), StrokeStyle.Alpha(StrokeTool.Pencil)));
        Assert.Equal((3.5f, 0.35f), (StrokeStyle.Multiplier(StrokeTool.Highlighter), StrokeStyle.Alpha(StrokeTool.Highlighter)));
    }

    [Fact]
    public void The_slider_doubles_as_the_text_size_and_the_note_font_size_giving_18_at_the_default_of_4()
    {
        Assert.Equal(18f, StrokeStyle.TextSize(4));
        Assert.Equal(18f, StrokeStyle.NoteFontSize(4));
    }
}
