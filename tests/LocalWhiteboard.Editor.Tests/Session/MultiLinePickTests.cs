using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>A marquee or a lasso picks a multi-line by its path, not by the frame or the bounds around it.</summary>
public sealed class MultiLinePickTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(150, 150, 280, 250)]
    [InlineData(105, 120, 200, 290)]
    [InlineData(303, 100, 340, 340)]
    public void A_marquee_over_the_frame_but_clear_of_the_path_does_not_pick_it(float left, float top, float right, float bottom)
    {
        PutCorner();

        _harness.Drag((right, top), (left, bottom));

        Assert.Empty(_harness.Session.Selection);
    }

    [Theory]
    [InlineData(80, 150, 120, 200)]
    [InlineData(150, 280, 200, 320)]
    [InlineData(101, 150, 150, 200)]
    [InlineData(80, 80, 320, 320)]
    public void A_marquee_that_touches_the_drawn_path_picks_it(float left, float top, float right, float bottom)
    {
        var corner = PutCorner();

        _harness.Drag((left, top), (right, bottom));

        Assert.Equal([corner.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_lasso_over_the_frame_but_clear_of_the_path_does_not_pick_it()
    {
        PutCorner();

        DrawLoop((150, 80), (340, 80), (340, 250), (150, 250));

        Assert.Empty(_harness.Session.Selection);
    }

    [Theory]
    [InlineData(80, 80, 120, 120)]
    [InlineData(80, 150, 120, 200)]
    [InlineData(150, 280, 200, 320)]
    public void A_lasso_round_any_part_of_the_path_picks_it(float left, float top, float right, float bottom)
    {
        var corner = PutCorner();

        DrawLoop((left, top), (right, top), (right, bottom), (left, bottom));

        Assert.Equal([corner.Id], _harness.Session.Selection);
    }

    /// <summary>Down from (100, 100) and then right to (300, 300): its frame is mostly empty.</summary>
    private MultiLineObject PutCorner()
    {
        var corner = new MultiLineObject(ShapeKind.MultiLine, new ShapeCorners(100, 100, 300, 300), [(100, 300)], new ShapeAppearance(TestColors.Red, 4f, Fill: false));
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([corner], TestBoards.NoAssets);
        return corner;
    }

    private void DrawLoop(params (float X, float Y)[] points)
    {
        _harness.Session.SetTool(LassoTool.Instance);
        _harness.Session.PointerPressed(Press.Mouse(points[0].X, points[0].Y));
        foreach (var (across, down) in points[1..])
        {
            _harness.Session.PointerMoved(Press.Mouse(across, down));
        }

        _harness.Session.PointerReleased(Press.Mouse(points[^1].X, points[^1].Y));
    }
}
