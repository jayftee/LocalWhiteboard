using LocalWhiteboard.Rendering.Scenes;

namespace LocalWhiteboard.Rendering.Tests.Scenes;

public sealed class FrameSummaryTests
{
    [Fact]
    public void FramesWithinTheFirstSecondGiveNoSummary()
    {
        var summary = new FrameSummary();

        Assert.Null(summary.Add(new FrameTiming(5, 10, 20, 1f), elapsedMs: 0));
        Assert.Null(summary.Add(new FrameTiming(7, 10, 20, 1f), elapsedMs: 999));
    }

    [Fact]
    public void TheFrameThatEndsASecondGivesTheCountAverageAndSlowestOfEveryFrameSinceTheLastSummary()
    {
        var summary = new FrameSummary();
        summary.Add(new FrameTiming(4, 1, 2, 1f), elapsedMs: 100);
        summary.Add(new FrameTiming(10, 1, 2, 1f), elapsedMs: 500);

        var last = new FrameTiming(7, 300, 1_200, 0.5f);

        var line = summary.Add(last, elapsedMs: 1_000);

        Assert.Equal(new FrameSummaryLine(Frames: 3, AverageMs: 7, SlowestMs: 10, last), line);
    }

    [Fact]
    public void EachSummaryStartsAfreshAndTheNextComesASecondLater()
    {
        var summary = new FrameSummary();
        summary.Add(new FrameTiming(50, 1, 1, 1f), elapsedMs: 1_000);

        Assert.Null(summary.Add(new FrameTiming(2, 1, 1, 1f), elapsedMs: 1_999));
        var line = summary.Add(new FrameTiming(4, 1, 1, 1f), elapsedMs: 2_000);

        Assert.Equal(2, line?.Frames);
        Assert.Equal(3, line?.AverageMs);
        Assert.Equal(4, line?.SlowestMs);
    }
}
