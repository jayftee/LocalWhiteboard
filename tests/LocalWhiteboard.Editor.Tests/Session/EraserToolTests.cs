using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>The eraser: a drag removes every object its 14 screen-pixel ring touches, as one undo step.</summary>
public sealed class EraserToolTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly StrokeObject _left = Dot(100, 100);
    private readonly StrokeObject _middle = Dot(200, 100);
    private readonly StrokeObject _right = Dot(300, 100);

    public EraserToolTests()
    {
        _harness.Session.Board.Reset([_left, _middle, _right], new Dictionary<string, byte[]>());
        _harness.Session.SetTool(EraserTool.Instance);
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_drag_removes_what_it_touches_on_the_way_and_commits_once_on_release()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(300, 100));

        Assert.Equal([_middle], _harness.Session.ShownObjects);
        Assert.Equal(3, _harness.Session.Board.Objects.Count);

        _harness.Session.PointerReleased(Press.Mouse(300, 100));

        Assert.Equal([_middle], _harness.Session.Board.Objects);
        _harness.Session.Board.Undo();
        Assert.Equal([_left, _middle, _right], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(1f, 213.9f)]
    [InlineData(2f, 206.9f)]
    public void The_ring_erases_ink_up_to_14_screen_pixels_away_at_any_zoom(float scale, float boardX)
    {
        EraseOnceAt(scale, boardX);

        Assert.DoesNotContain(_middle, _harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData(1f, 214.1f)]
    [InlineData(2f, 207.1f)]
    public void The_ring_spares_ink_more_than_14_screen_pixels_away_at_any_zoom(float scale, float boardX)
    {
        EraseOnceAt(scale, boardX);

        Assert.Contains(_middle, _harness.Session.Board.Objects);
    }

    [Fact]
    public void A_drag_that_touches_nothing_adds_no_undo_step()
    {
        _harness.Session.PointerPressed(Press.Mouse(150, 300));
        _harness.Session.PointerMoved(Press.Mouse(250, 300));
        _harness.Session.PointerReleased(Press.Mouse(250, 300));

        Assert.Equal(3, _harness.Session.Board.Objects.Count);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_canceled_drag_leaves_the_board_as_it_was()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerCanceled(Press.Mouse(100, 100));

        Assert.Equal(3, _harness.Session.ShownObjects.Count);
        Assert.Equal(3, _harness.Session.Board.Objects.Count);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_pen_eraser_end_erases_whatever_tool_is_active()
    {
        var tool = new RecordingTool();
        _harness.Session.SetTool(tool);

        _harness.Session.PointerPressed(Press.Pen(200, 100) with { IsEraser = true });
        _harness.Session.PointerMoved(Press.Pen(300, 100) with { IsEraser = true });
        _harness.Session.PointerReleased(Press.Pen(300, 100) with { IsEraser = true });

        Assert.Empty(tool.Presses);
        Assert.Equal([_left], _harness.Session.Board.Objects);
    }

    [Fact]
    public void The_pen_eraser_end_erases_with_an_ink_tool_active_instead_of_drawing()
    {
        _harness.Session.SetTool(InkTool.Pen);

        _harness.Session.PointerPressed(Press.Pen(100, 100) with { IsEraser = true });
        _harness.Session.PointerReleased(Press.Pen(100, 100) with { IsEraser = true });

        Assert.Equal([_middle, _right], _harness.Session.Board.Objects);
    }

    private static StrokeObject Dot(float across, float down) =>
        new(new StrokeAppearance(StrokeTool.Pen, new Rgb(0, 0, 0), 0f, false), [new PenPoint(across, down, 0.5f)]);

    private void EraseOnceAt(float scale, float boardX)
    {
        _harness.Session.Viewport.Show(new BoardView(0, 0, scale));
        _harness.Session.PointerPressed(Press.Mouse(boardX * scale, 100 * scale));
        _harness.Session.PointerReleased(Press.Mouse(boardX * scale, 100 * scale));
    }
}
