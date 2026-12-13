using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Dragging the end of a selected line or arrow, or an end node of a multi-line, onto and off anchors.</summary>
public sealed class AnchorDragTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _left = Box(100, 100, 200, 160);
    private readonly ShapeObject _right = Box(400, 100, 500, 160);

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.Arrow)]
    [InlineData(ShapeKind.MultiLine)]
    [InlineData(ShapeKind.MultiArrow)]
    public void A_free_end_let_go_near_an_anchor_is_put_on_it_and_attached(ShapeKind kind)
    {
        SelectLink(Link(kind, (250, 300), (300, 300)));

        _harness.Drag((300, 300), (395, 134));

        Assert.Equal((400f, 130f), Edited().PositionOf(LineEnd.End));
        Assert.Equal(new EndAttachments(null, On(_right, AnchorSide.Left)), Edited().Attachments);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.MultiLine)]
    public void An_attached_end_let_go_near_another_anchor_moves_there(ShapeKind kind)
    {
        SelectLink(Link(kind, (200, 130), (300, 300), On(_left, AnchorSide.Right)));

        _harness.Drag((200, 130), (452, 165));

        Assert.Equal((450f, 160f), Edited().PositionOf(LineEnd.Start));
        Assert.Equal(new EndAttachments(On(_right, AnchorSide.Bottom), null), Edited().Attachments);
    }

    [Theory]
    [InlineData(ShapeKind.Arrow)]
    [InlineData(ShapeKind.MultiArrow)]
    public void An_attached_end_let_go_away_from_every_anchor_is_detached(ShapeKind kind)
    {
        SelectLink(Link(kind, (200, 130), (300, 300), On(_left, AnchorSide.Right)));

        _harness.Drag((200, 130), (250, 250));

        Assert.Equal((250f, 250f), Edited().PositionOf(LineEnd.Start));
        Assert.Equal(default, Edited().Attachments);
    }

    [Fact]
    public void An_end_snaps_by_its_own_place_not_by_the_pointers()
    {
        SelectLink(Link(ShapeKind.Line, (250, 300), (300, 300)));

        _harness.Drag((308, 300), (418, 130));

        Assert.Equal((400f, 130f), Edited().PositionOf(LineEnd.End));
        Assert.Equal(On(_right, AnchorSide.Left), Edited().To);
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(3f)]
    public void A_dragged_end_attaches_within_12_screen_pixels_at_any_zoom(float zoom)
    {
        DragTowardsTheBox(zoom, 11.9f);

        Assert.NotNull(Edited().To);
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(3f)]
    public void A_dragged_end_farther_than_12_screen_pixels_stays_free_at_any_zoom(float zoom)
    {
        DragTowardsTheBox(zoom, 12.1f);

        Assert.Null(Edited().To);
    }

    [Fact]
    public void An_anchor_wins_over_the_grid()
    {
        SelectLink(Link(ShapeKind.Line, (240, 312), (312, 312)));
        _harness.Session.ToggleSnap();

        _harness.Drag((312, 312), (395, 134));

        Assert.Equal((400f, 130f), Edited().PositionOf(LineEnd.End));
        Assert.NotNull(Edited().To);
    }

    [Fact]
    public void An_end_does_not_move_onto_the_anchor_the_other_end_is_on()
    {
        SelectLink(Link(ShapeKind.Line, (200, 130), (300, 300), On(_left, AnchorSide.Right)));

        _harness.Drag((300, 300), (205, 130));

        Assert.Null(Edited().To);
        Assert.Equal((205f, 130f), Edited().PositionOf(LineEnd.End));
    }

    [Fact]
    public void A_node_between_the_ends_never_attaches()
    {
        var path = AttachedPath(ShapeKind.MultiLine);
        SelectLink(path);

        _harness.Drag((300, 200), (397, 132));

        Assert.Equal((397f, 132f), Assert.IsType<MultiLineObject>(Edited()).Nodes[1]);
        Assert.Equal(path.Attachments, Edited().Attachments);
        Assert.Null(_harness.Session.Scene.Anchors);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.MultiArrow)]
    public void The_anchors_show_during_the_drag_and_the_one_snapped_to_is_highlighted(ShapeKind kind)
    {
        SelectLink(Link(kind, (250, 300), (300, 300)));

        _harness.Session.PointerPressed(Press.Mouse(300, 300));
        var away = _harness.Session.Scene.Anchors;
        _harness.Session.PointerMoved(Press.Mouse(390, 110));
        var near = _harness.Session.Scene.Anchors;
        _harness.Session.PointerMoved(Press.Mouse(395, 130));
        var on = _harness.Session.Scene.Anchors;
        _harness.Session.PointerReleased(Press.Mouse(395, 130));

        Assert.Null(away);
        Assert.Equal(_right.Anchors.Select(anchor => anchor.Position), near!.ShownAnchors);
        Assert.Empty(near.HighlightedAnchors);
        Assert.Equal([(400f, 130f)], on!.HighlightedAnchors);
        Assert.Null(_harness.Session.Scene.Anchors);
    }

    [Fact]
    public void Pressing_an_attached_end_shows_its_objects_anchors_with_that_one_highlighted()
    {
        SelectLink(Link(ShapeKind.Line, (200, 130), (300, 300), On(_left, AnchorSide.Right)));

        _harness.Session.PointerPressed(Press.Mouse(200, 130));

        Assert.Equal(_left.Anchors.Select(anchor => anchor.Position), _harness.Session.Scene.Anchors!.ShownAnchors);
        Assert.Equal([(200f, 130f)], _harness.Session.Scene.Anchors.HighlightedAnchors);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.MultiLine)]
    public void Shift_does_not_pull_a_dragged_end_off_an_anchor(ShapeKind kind)
    {
        SelectLink(Link(kind, (250, 300), (300, 300)));

        _harness.Drag((300, 300), (395, 134), Modifiers.Shift);

        Assert.Equal((400f, 130f), Edited().PositionOf(LineEnd.End));
        Assert.NotNull(Edited().To);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.MultiLine)]
    public void Each_drag_is_one_undo_step_that_restores_the_earlier_attachment(ShapeKind kind)
    {
        var link = Link(kind, (200, 130), (300, 300), On(_left, AnchorSide.Right));
        SelectLink(link);

        _harness.Drag((200, 130), (452, 165));
        _harness.Session.Board.Undo();

        Assert.Same(link, Edited());
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.MultiLine)]
    public void Escape_cancels_the_drag_and_keeps_the_attachment(ShapeKind kind)
    {
        var link = Link(kind, (200, 130), (300, 300), On(_left, AnchorSide.Right));
        SelectLink(link);

        _harness.Session.PointerPressed(Press.Mouse(200, 130));
        _harness.Session.PointerMoved(Press.Mouse(250, 250));
        _harness.Session.KeyDown(new KeyInput(Key.Escape));
        _harness.Session.PointerReleased(Press.Mouse(250, 250));

        Assert.Same(link, Edited());
        Assert.Null(_harness.Session.Scene.Anchors);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(ShapeKind.Line)]
    [InlineData(ShapeKind.MultiLine)]
    public void A_slip_on_an_attached_end_leaves_it_attached_with_snap_to_grid_on_or_off(ShapeKind kind)
    {
        var link = Link(kind, (200, 130), (300, 300), On(_left, AnchorSide.Right));
        SelectLink(link);

        _harness.Drag((200, 130), (202, 132));
        _harness.Session.ToggleSnap();
        _harness.Drag((200, 130), (202, 132));

        Assert.Same(link, Edited());
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_slip_on_a_free_end_does_not_make_it_jump_onto_an_anchor()
    {
        SelectLink(Link(ShapeKind.Line, (250, 300), (392, 130)));

        _harness.Drag((392, 130), (393, 130));

        Assert.Equal((393f, 130f), Edited().PositionOf(LineEnd.End));
        Assert.Null(Edited().To);
    }

    [Fact]
    public void A_free_end_lying_on_an_anchor_attaches_when_dragged_away_and_back()
    {
        SelectLink(Link(ShapeKind.Line, (250, 300), (400, 130)));

        _harness.Session.PointerPressed(Press.Mouse(400, 130));
        _harness.Session.PointerMoved(Press.Mouse(350, 250));
        _harness.Session.PointerMoved(Press.Mouse(401, 130));
        _harness.Session.PointerReleased(Press.Mouse(401, 130));

        Assert.Equal(On(_right, AnchorSide.Left), Edited().To);
    }

    [Theory]
    [InlineData(Modifiers.Alt)]
    [InlineData(Modifiers.Control | Modifiers.Alt)]
    public void Alt_clicks_on_an_attached_end_change_nothing(Modifiers modifiers)
    {
        foreach (var kind in (ShapeKind[])[ShapeKind.Line, ShapeKind.MultiLine])
        {
            var link = Link(kind, (200, 130), (300, 300), On(_left, AnchorSide.Right));
            SelectLink(link);

            _harness.Click(200, 130, modifiers);

            Assert.Same(link, Edited());
            Assert.Contains(link.Id, _harness.Session.Selection);
        }
    }

    [Fact]
    public void Alt_clicks_add_and_remove_nodes_on_a_line_with_both_ends_attached()
    {
        var path = AttachedPath(ShapeKind.MultiLine);
        SelectLink(path);

        _harness.Click(250, 165, Modifiers.Alt);
        var added = Assert.IsType<MultiLineObject>(Edited());
        _harness.Click(250, 165, Modifiers.Control | Modifiers.Alt);

        Assert.Equal(4, added.Nodes.Count);
        Assert.Equal(path.Attachments, added.Attachments);
        Assert.Equal(path.Attachments, Edited().Attachments);
        Assert.Equal(3, Assert.IsType<MultiLineObject>(Edited()).Nodes.Count);
    }

    private static ShapeObject Box(float left, float top, float right, float bottom) =>
        new(ShapeKind.Rectangle, new ShapeCorners(left, top, right, bottom), new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    private static Attachment On(BoardObject boardObject, AnchorSide side) => new(boardObject.Id, side);

    private static LinkObject Link(ShapeKind kind, (float X, float Y) start, (float X, float Y) end, Attachment? from = null) =>
        ((LinkObject)SpanObject.Of(kind, new ShapeCorners(start.X, start.Y, end.X, end.Y), new ShapeAppearance(TestColors.Red, 4f, Fill: false)))
        .WithAttachments(new EndAttachments(from, null));

    /// <summary>A path from the left box to the right one, by one node below them.</summary>
    private MultiLineObject AttachedPath(ShapeKind kind) => new(
        kind,
        new ShapeCorners(200, 130, 400, 130),
        [(300, 200)],
        new ShapeAppearance(TestColors.Red, 4f, Fill: false))
    {
        Attachments = new EndAttachments(On(_left, AnchorSide.Right), On(_right, AnchorSide.Left)),
    };

    /// <summary>Drags the free end of a line to some screen pixels short of the right box's left anchor.</summary>
    private void DragTowardsTheBox(float zoom, float pixels)
    {
        SelectLink(Link(ShapeKind.Line, (250, 300), (300, 300)));
        _harness.Session.Viewport.Show(new BoardView(0, 0, zoom));

        _harness.Drag((300 * zoom, 300 * zoom), ((400 * zoom) - pixels, 130 * zoom));
    }

    /// <summary>Puts the two boxes and the line on a fresh board, with the line alone selected.</summary>
    private void SelectLink(LinkObject link)
    {
        _harness.SelectOnNewBoard(_left, _right, link);
        _harness.Session.Selection.Clear();
        _harness.Session.Selection.Add(link.Id);
    }

    private LinkObject Edited() => Assert.IsType<LinkObject>(_harness.Session.Board.Objects[^1], exactMatch: false);
}
