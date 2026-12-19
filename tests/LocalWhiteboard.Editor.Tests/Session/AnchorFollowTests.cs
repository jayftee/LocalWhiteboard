using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>An attached end goes with its object, and moving a line away detaches it.</summary>
public sealed class AnchorFollowTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _left = Box(100, 100, 200, 160);
    private readonly ShapeObject _right = Box(400, 100, 500, 160);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Dragging_an_object_takes_the_attached_end_with_it_live_and_one_undo_restores_both()
    {
        var link = Link();
        OnBoard(_left, _right, link);

        _harness.Session.PointerPressed(Press.Mouse(120, 100));
        _harness.Session.PointerMoved(Press.Mouse(120, 140));

        var shown = _harness.Session.Scene.Objects.OfType<LineObject>().Single();
        Assert.Equal(((200f, 170f), (400f, 130f)), shown.Ends());
        _harness.Session.PointerReleased(Press.Mouse(120, 140));
        Assert.Equal(((200f, 170f), (400f, 130f)), Line().Ends());
        Assert.Equal(link.Attachments, Line().Attachments);
        _harness.Session.Board.Undo();
        Assert.Equal([_left, _right, link], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Nudging_an_object_takes_the_attached_end_with_it_and_one_undo_restores_both()
    {
        var link = Link();
        OnBoard(_left, _right, link);
        _harness.Click(120, 100);

        _harness.Session.KeyDown(new KeyInput(Key.Down));
        _harness.Session.KeyDown(new KeyInput(Key.Down));

        Assert.Equal((200f, 132f), Line().PositionOf(LineEnd.Start));
        _harness.Session.Board.Undo();
        Assert.Equal([_left, _right, link], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Nodes_stay_put_when_one_end_follows_its_object()
    {
        OnBoard(_left, _right, Path());

        _harness.Drag((120, 100), (120, 140));

        Assert.Equal([(200f, 170f), (300f, 130f), (300f, 200f), (400f, 130f)], BoardPath().Nodes);
    }

    [Fact]
    public void The_whole_path_moves_when_both_ends_move_by_the_same_offset()
    {
        OnBoard(_left, _right, Path());
        _harness.Click(120, 100);
        _harness.Click(420, 100, Modifiers.Shift);

        _harness.Drag((120, 100), (150, 140));

        Assert.Equal([(230f, 170f), (330f, 170f), (330f, 240f), (430f, 170f)], BoardPath().Nodes);
    }

    [Fact]
    public void Nodes_that_would_leave_the_workspace_stay_while_both_ends_follow()
    {
        var box = Box(49_800, 100, 49_900, 160);
        var loop = new MultiLineObject(
            ShapeKind.MultiLine,
            new ShapeCorners(49_850, 100, 49_850, 160),
            [(49_990, 100), (49_990, 160)],
            new ShapeAppearance(TestColors.Red, 4f, Fill: false))
        {
            Attachments = new EndAttachments(new Attachment(box.Id, AnchorSide.Top), new Attachment(box.Id, AnchorSide.Bottom)),
        };
        OnBoard(box, loop);
        _harness.Session.Viewport.Show(new BoardView(-49_600, 0, 1f));

        _harness.Drag((220, 100), (270, 100));

        Assert.Equal([(49_900f, 100f), (49_990f, 100f), (49_990f, 160f), (49_900f, 160f)], BoardPath().Nodes);
    }

    [Fact]
    public void Moving_a_line_away_from_its_objects_detaches_both_ends()
    {
        OnBoard(_left, _right, Link());

        _harness.Drag((300, 130), (300, 230));

        Assert.Equal(default, Line().Attachments);
        Assert.Equal(((200f, 230f), (400f, 230f)), Line().Ends());
    }

    [Fact]
    public void Nudging_a_line_detaches_it()
    {
        OnBoard(_left, _right, Path());
        _harness.Click(300, 170);

        _harness.Session.KeyDown(new KeyInput(Key.Right));

        Assert.Equal(default, BoardPath().Attachments);
        Assert.Equal((201f, 130f), BoardPath().Nodes[0]);
    }

    [Fact]
    public void A_line_moved_with_one_of_its_objects_stays_attached_to_that_one_only()
    {
        var link = Link();
        OnBoard(_left, _right, link);
        _harness.Click(120, 100);
        _harness.Click(300, 130, Modifiers.Shift);

        _harness.Drag((120, 100), (120, 140));

        Assert.Equal(new EndAttachments(link.From, null), Line().Attachments);
        Assert.Equal(((200f, 170f), (400f, 170f)), Line().Ends());
    }

    [Fact]
    public void A_drag_that_comes_back_to_where_it_began_leaves_the_line_attached()
    {
        var link = Link();
        OnBoard(_left, _right, link);

        _harness.Session.PointerPressed(Press.Mouse(300, 130));
        _harness.Session.PointerMoved(Press.Mouse(300, 200));
        _harness.Session.PointerMoved(Press.Mouse(300, 130));
        _harness.Session.PointerReleased(Press.Mouse(300, 130));

        Assert.Equal([_left, _right, link], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Dragging_an_attached_end_of_a_line_detaches_that_end_only()
    {
        var link = Link();
        OnBoard(_left, _right, link);
        _harness.Click(300, 130);

        _harness.Drag((200, 130), (250, 250));

        Assert.Equal(new EndAttachments(null, link.To), Line().Attachments);
        Assert.Equal((250f, 250f), Line().PositionOf(LineEnd.Start));
    }

    [Fact]
    public void Dragging_an_attached_end_node_detaches_that_end_only()
    {
        var path = Path();
        OnBoard(_left, _right, path);
        _harness.Click(300, 170);

        _harness.Drag((400, 130), (450, 250));

        Assert.Equal(new EndAttachments(path.From, null), BoardPath().Attachments);
        Assert.Equal((450f, 250f), BoardPath().Nodes[^1]);
    }

    [Fact]
    public void Dragging_a_node_between_the_ends_keeps_both_attached()
    {
        var path = Path();
        OnBoard(_left, _right, path);
        _harness.Click(300, 170);

        _harness.Drag((300, 200), (320, 220));

        Assert.Equal(path.Attachments, BoardPath().Attachments);
    }

    [Fact]
    public void Resizing_an_object_takes_the_attached_end_with_it()
    {
        OnBoard(_left, _right, Link());
        _harness.Click(120, 100);

        _harness.Drag((202, 162), (242, 202));

        Assert.Equal((240f, 150f), Line().PositionOf(LineEnd.Start));
    }

    [Fact]
    public void Deleting_an_object_leaves_the_line_where_it_is_with_that_end_free()
    {
        var link = Link();
        OnBoard(_left, _right, link);
        _harness.Click(120, 100);

        _harness.Session.KeyDown(new KeyInput(Key.Delete));

        Assert.Equal(new EndAttachments(null, link.To), Line().Attachments);
        Assert.Equal(((200f, 130f), (400f, 130f)), Line().Ends());
        _harness.Session.Board.Undo();
        Assert.Equal([_left, _right, link], _harness.Session.Board.Objects);
    }

    [Fact]
    public void A_duplicated_line_has_both_ends_free()
    {
        var link = Link();
        OnBoard(_left, _right, link);
        _harness.Click(300, 130);

        _harness.Session.Commands.Duplicate();

        var copy = Assert.IsType<LineObject>(_harness.Session.Board.Objects[^1]);
        Assert.Equal(default, copy.Attachments);
        Assert.Equal(((224f, 154f), (424f, 154f)), copy.Ends());
    }

    private static ShapeObject Box(float left, float top, float right, float bottom) =>
        new(ShapeKind.Rectangle, new ShapeCorners(left, top, right, bottom), new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    private EndAttachments Joined() => new(new Attachment(_left.Id, AnchorSide.Right), new Attachment(_right.Id, AnchorSide.Left));

    /// <summary>A straight line from the left box to the right one.</summary>
    private LineObject Link() =>
        new(ShapeKind.Line, new ShapeCorners(200, 130, 400, 130), new ShapeAppearance(TestColors.Red, 4f, Fill: false)) { Attachments = Joined() };

    /// <summary>A path from the left box to the right one, with two nodes between.</summary>
    private MultiLineObject Path() => new(
        ShapeKind.MultiArrow,
        new ShapeCorners(200, 130, 400, 130),
        [(300, 130), (300, 200)],
        new ShapeAppearance(TestColors.Red, 4f, Fill: false))
    {
        Attachments = Joined(),
    };

    private void OnBoard(params BoardObject[] boardObjects)
    {
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset(boardObjects, TestBoards.NoAssets);
    }

    private LineObject Line() => Assert.Single(_harness.Session.Board.Objects.OfType<LineObject>());

    private MultiLineObject BoardPath() => Assert.Single(_harness.Session.Board.Objects.OfType<MultiLineObject>());
}
