using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Drawing a line or arrow onto an anchor: the start or end jumps onto it, and is attached there.</summary>
public sealed class AnchorDrawTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    [InlineData(ShapeKind.MultiLine)]
    [InlineData(ShapeKind.MultiArrow)]
    public void An_end_let_go_near_an_anchor_is_put_on_it_and_attached(ShapeKind kind)
    {
        var box = Box(100, 100, 200, 160);
        OnBoard(box);
        Draws(kind);

        _harness.Drag((20, 130), (95, 133));

        var drawn = Drawn();
        Assert.Equal((20f, 130f), drawn.PositionOf(LineEnd.Start));
        Assert.Equal((100f, 130f), drawn.PositionOf(LineEnd.End));
        Assert.Null(drawn.From);
        Assert.Equal(new Attachment(box.Id, AnchorSide.Left), drawn.To);
    }

    [Fact]
    public void A_start_pressed_near_an_anchor_is_put_on_it_and_attached()
    {
        var box = Box(100, 100, 200, 160);
        OnBoard(box);
        Draws(ShapeKind.Arrow);

        _harness.Drag((204, 127), (300, 130));

        var drawn = Drawn();
        Assert.Equal((200f, 130f), drawn.PositionOf(LineEnd.Start));
        Assert.Equal(new Attachment(box.Id, AnchorSide.Right), drawn.From);
        Assert.Null(drawn.To);
    }

    [Theory]
    [InlineData(0.5f, 11.9f)]
    [InlineData(1f, 12f)]
    [InlineData(3f, 11.9f)]
    public void An_end_within_12_screen_pixels_attaches_at_any_zoom(float zoom, float pixels)
    {
        DrawsTowardsTheBox(zoom, pixels);

        Assert.NotNull(Drawn().To);
    }

    [Theory]
    [InlineData(0.5f, 12.1f)]
    [InlineData(1f, 12.1f)]
    [InlineData(3f, 12.1f)]
    public void An_end_farther_than_12_screen_pixels_stays_free_at_any_zoom(float zoom, float pixels)
    {
        DrawsTowardsTheBox(zoom, pixels);

        Assert.Null(Drawn().To);
    }

    [Fact]
    public void An_anchor_snaps_with_snap_to_grid_on_and_wins_over_the_grid()
    {
        OnBoard(Box(100, 100, 200, 160));
        _harness.Session.ToggleSnap();
        Draws(ShapeKind.Line);

        _harness.Drag((204, 126), (95, 133));

        Assert.Equal((200f, 130f), Drawn().PositionOf(LineEnd.Start));
        Assert.Equal((100f, 130f), Drawn().PositionOf(LineEnd.End));
    }

    [Theory]
    [InlineData(204, 0, AnchorSide.Right)]
    [InlineData(206, 1, AnchorSide.Left)]
    [InlineData(205, 1, AnchorSide.Left)]
    public void The_nearer_of_two_anchors_wins_and_at_equal_distance_the_frontmost_objects(float across, int winner, AnchorSide side)
    {
        BoardObject[] boxes = [Box(100, 100, 200, 160), Box(210, 100, 310, 160)];
        OnBoard(boxes);
        Draws(ShapeKind.Line);

        _harness.Drag((10, 10), (across, 130));

        Assert.Equal(new Attachment(boxes[winner].Id, side), Drawn().To);
    }

    [Fact]
    public void Shift_does_not_hold_the_angle_when_the_start_is_attached()
    {
        OnBoard(Box(100, 100, 200, 160));
        Draws(ShapeKind.Line);

        _harness.Drag((200, 130), (300, 143), Modifiers.Shift);

        Assert.Equal((300f, 143f), Drawn().PositionOf(LineEnd.End));
    }

    [Fact]
    public void Shift_does_not_pull_an_end_off_an_anchor()
    {
        OnBoard(Box(100, 100, 200, 160));
        Draws(ShapeKind.Line);

        _harness.Drag((10, 10), (95, 133), Modifiers.Shift);

        Assert.Equal((100f, 130f), Drawn().PositionOf(LineEnd.End));
        Assert.NotNull(Drawn().To);
    }

    [Fact]
    public void Both_ends_attach_to_one_object_on_different_anchors()
    {
        var box = Box(100, 100, 200, 160);
        OnBoard(box);
        Draws(ShapeKind.MultiArrow);

        _harness.Drag((150, 98), (202, 131));

        Assert.Equal(new Attachment(box.Id, AnchorSide.Top), Drawn().From);
        Assert.Equal(new Attachment(box.Id, AnchorSide.Right), Drawn().To);
    }

    [Fact]
    public void An_end_does_not_attach_to_the_anchor_its_start_is_on()
    {
        OnBoard(Box(100, 100, 200, 160));
        Draws(ShapeKind.Line);

        _harness.Drag((200, 130), (208, 130));

        Assert.Null(Drawn().To);
        Assert.Equal((208f, 130f), Drawn().PositionOf(LineEnd.End));
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.MultiArrow)]
    public void A_click_near_an_anchor_with_a_slip_draws_nothing(ShapeKind kind)
    {
        OnBoard(Box(100, 100, 200, 160));
        Draws(kind);

        _harness.Drag((209, 130), (210, 130));

        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void Moving_back_out_of_reach_lets_go()
    {
        OnBoard(Box(100, 100, 200, 160));
        Draws(ShapeKind.Line);

        _harness.Session.PointerPressed(Press.Mouse(10, 130));
        _harness.Session.PointerMoved(Press.Mouse(95, 130));
        _harness.Session.PointerMoved(Press.Mouse(60, 130));
        _harness.Session.PointerReleased(Press.Mouse(60, 130));

        Assert.Null(Drawn().To);
        Assert.Equal((60f, 130f), Drawn().PositionOf(LineEnd.End));
    }

    [Fact]
    public void An_object_inside_a_group_can_be_attached_to()
    {
        var box = Box(100, 100, 200, 160);
        var other = Box(300, 100, 400, 160);
        OnBoard(box, other);
        _harness.Session.Board.Commit([box, other], Grouping.None.With(new Group(Guid.NewGuid(), [box.Id, other.Id])));
        Draws(ShapeKind.Line);

        _harness.Drag((10, 10), (100, 130));

        Assert.Equal(new Attachment(box.Id, AnchorSide.Left), Assert.IsType<LineObject>(_harness.Session.Board.Objects[^1]).To);
    }

    [Fact]
    public void A_closed_shape_does_not_snap_to_anchors()
    {
        OnBoard(Box(100, 100, 200, 160));
        Draws(ShapeKind.Rectangle);

        _harness.Drag((204, 130), (300, 200));

        Assert.Equal(204f, Assert.IsType<ShapeObject>(_harness.Session.Board.Objects[^1]).X1);
    }

    [Fact]
    public void The_anchors_of_an_object_within_reach_of_its_bounds_show_and_the_one_snapped_to_is_highlighted()
    {
        var box = Box(100, 100, 200, 160);
        OnBoard(box);
        Draws(ShapeKind.Line);
        _harness.Session.PointerPressed(Press.Mouse(10, 10));

        _harness.Session.PointerMoved(Press.Mouse(215, 110));
        var far = _harness.Session.Scene.Anchors;
        _harness.Session.PointerMoved(Press.Mouse(210, 110));
        var near = _harness.Session.Scene.Anchors;
        _harness.Session.PointerMoved(Press.Mouse(205, 130));
        var on = _harness.Session.Scene.Anchors;
        _harness.Session.PointerReleased(Press.Mouse(205, 130));

        Assert.Null(far);
        Assert.Equal(box.Anchors.Select(anchor => anchor.Position), near!.ShownAnchors);
        Assert.Empty(near.HighlightedAnchors);
        Assert.Equal([(200f, 130f)], on!.HighlightedAnchors);
        Assert.Null(_harness.Session.Scene.Anchors);
    }

    [Fact]
    public void The_anchors_show_from_the_press_on_one()
    {
        OnBoard(Box(100, 100, 200, 160));
        Draws(ShapeKind.Arrow);

        _harness.Session.PointerPressed(Press.Mouse(203, 130));

        Assert.Equal([(200f, 130f)], _harness.Session.Scene.Anchors!.HighlightedAnchors);
    }

    private static ShapeObject Box(float left, float top, float right, float bottom) =>
        new(ShapeKind.Rectangle, new ShapeCorners(left, top, right, bottom), new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    /// <summary>Draws a line ending some screen pixels short of a box's left anchor.</summary>
    private void DrawsTowardsTheBox(float zoom, float pixels)
    {
        OnBoard(Box(100, 100, 200, 160));
        _harness.Session.Viewport.Show(new BoardView(0, 0, zoom));
        Draws(ShapeKind.Line);

        _harness.Drag((10, 10), ((100 * zoom) - pixels, 130 * zoom));
    }

    private void OnBoard(params BoardObject[] boardObjects) => _harness.Session.Board.Reset(boardObjects, TestBoards.NoAssets);

    private void Draws(ShapeKind kind) => _harness.Session.PanelCommands.SetShapeKind(kind);

    private LinkObject Drawn() => Assert.IsType<LinkObject>(_harness.Session.Board.Objects[^1], exactMatch: false);
}
