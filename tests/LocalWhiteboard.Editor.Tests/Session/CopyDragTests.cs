using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Ctrl+drag on the selection: copies follow the pointer and are dropped in front, and the originals stay.</summary>
public sealed class CopyDragTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _box = Boxes.Filled(100, 100, 50, 50);
    private readonly ShapeObject _other = Boxes.Filled(300, 100, 50, 50);

    public CopyDragTests()
    {
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([_box, _other], TestBoards.NoAssets);
    }

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Ctrl_drag_on_a_selected_object_drops_a_copy_in_front_and_selects_it()
    {
        _harness.Click(120, 120);

        _harness.Drag((120, 120), (220, 220), Modifiers.Control);

        var boardObjects = _harness.Session.Board.Objects;
        Assert.Equal(3, boardObjects.Count);
        Assert.Equal([_box, _other], boardObjects.Take(2));
        var copy = boardObjects[2];
        Assert.NotEqual(_box.Id, copy.Id);
        Assert.Equal(new Bounds(200, 200, 50, 50), copy.Bounds);
        Assert.Equal([copy.Id], _harness.Session.Selection);
    }

    [Fact]
    public void One_undo_takes_the_copies_away()
    {
        _harness.Click(120, 120);
        _harness.Drag((120, 120), (220, 220), Modifiers.Control);

        _harness.Session.Undo();

        Assert.Equal([_box, _other], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Ctrl_drag_on_an_unselected_object_adds_it_and_copies_the_whole_selection()
    {
        _harness.Click(120, 120);

        _harness.Drag((320, 120), (320, 320), Modifiers.Control);

        var boardObjects = _harness.Session.Board.Objects;
        Assert.Equal(4, boardObjects.Count);
        Assert.Equal([new Bounds(100, 300, 50, 50), new Bounds(300, 300, 50, 50)], boardObjects.Skip(2).Select(copy => copy.Bounds));
        Assert.Equal(boardObjects.Skip(2).Select(copy => copy.Id), _harness.Session.Selection);
    }

    [Fact]
    public void While_dragging_the_copies_are_shown_beside_the_originals_and_the_board_is_unchanged()
    {
        _harness.Click(120, 120);

        _harness.Session.PointerPressed(Press.Mouse(120, 120) with { Modifiers = Modifiers.Control });
        _harness.Session.PointerMoved(Press.Mouse(220, 220) with { Modifiers = Modifiers.Control });

        Assert.Equal([_box, _other], _harness.Session.Board.Objects);
        Assert.Equal(
            [_box.Bounds, _other.Bounds, new Bounds(200, 200, 50, 50)],
            _harness.Session.ShownObjects.Select(boardObject => boardObject.Bounds));
    }

    [Fact]
    public void With_snap_on_the_copies_go_to_the_grid_as_a_move_would()
    {
        var box = Boxes.Filled(105, 103, 50, 50);
        _harness.Session.Board.Reset([box], TestBoards.NoAssets);
        _harness.Session.ToggleSnap();
        _harness.Click(120, 120);

        _harness.Drag((120, 120), (130, 130), Modifiers.Control);

        Assert.Equal(new Bounds(120, 120, 50, 50), _harness.Session.Board.Objects[1].Frame);
    }

    [Fact]
    public void The_copies_stop_where_they_meet_the_workspace_edge()
    {
        _harness.Session.Board.Reset([Boxes.Filled(49_900, 0, 50, 50)], TestBoards.NoAssets);
        _harness.Session.Viewport.Show(new BoardView(-49_500, 300, 1f));
        _harness.Click(425, 325);

        _harness.Drag((425, 325), (600, 325), Modifiers.Control);

        Assert.Equal(new Bounds(49_950, 0, 50, 50), _harness.Session.Board.Objects[1].Bounds);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void On_a_full_board_the_copies_are_refused_with_the_boards_notice_and_the_selection_stays()
    {
        _harness.Session.Board.Reset([.. TestBoards.Dots(BoardLimits.MaxObjects - 1), _box], TestBoards.NoAssets);
        _harness.Click(120, 120);

        _harness.Drag((120, 120), (220, 220), Modifiers.Control);

        Assert.Equal(BoardLimits.MaxObjects, _harness.Session.Board.Objects.Count);
        Assert.Equal([_box.Id], _harness.Session.Selection);
        var notice = Assert.Single(_harness.Notifier.Notices);
        Assert.StartsWith("This board is full", notice.Message, StringComparison.Ordinal);
        Assert.Equal(NoticeSeverity.Warning, notice.Severity);
    }

    [Fact]
    public void Letting_go_of_Ctrl_during_the_drag_still_copies()
    {
        _harness.Click(120, 120);

        _harness.Session.PointerPressed(Press.Mouse(120, 120) with { Modifiers = Modifiers.Control });
        _harness.Session.PointerMoved(Press.Mouse(220, 220));
        _harness.Session.PointerReleased(Press.Mouse(220, 220));

        Assert.Equal(3, _harness.Session.Board.Objects.Count);
        Assert.Equal(_box, _harness.Session.Board.Objects[0]);
    }

    [Fact]
    public void Escape_during_the_drag_cancels_it_and_leaves_the_board_as_it_was()
    {
        _harness.Click(120, 120);

        _harness.Session.PointerPressed(Press.Mouse(120, 120) with { Modifiers = Modifiers.Control });
        _harness.Session.PointerMoved(Press.Mouse(220, 220) with { Modifiers = Modifiers.Control });
        _harness.Session.KeyDown(new KeyInput(Key.Escape));
        _harness.Session.PointerReleased(Press.Mouse(220, 220) with { Modifiers = Modifiers.Control });

        Assert.Equal([_box, _other], _harness.Session.Board.Objects);
        Assert.Equal([_box, _other], _harness.Session.ShownObjects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Escape_with_Ctrl_still_held_cancels_the_drag_too()
    {
        _harness.Click(120, 120);

        _harness.Session.PointerPressed(Press.Mouse(120, 120) with { Modifiers = Modifiers.Control });
        _harness.Session.PointerMoved(Press.Mouse(220, 220) with { Modifiers = Modifiers.Control });
        _harness.Session.KeyDown(new KeyInput(Key.Escape, Modifiers.Control));
        _harness.Session.PointerReleased(Press.Mouse(220, 220) with { Modifiers = Modifiers.Control });

        Assert.Equal([_box, _other], _harness.Session.Board.Objects);
    }

    [Fact]
    public void The_copies_keep_the_stacking_order_of_their_originals_whatever_the_pick_order()
    {
        _harness.Click(320, 120);
        _harness.Click(120, 120, Modifiers.Control);

        _harness.Drag((120, 120), (120, 320), Modifiers.Control);

        Assert.Equal(
            [new Bounds(100, 300, 50, 50), new Bounds(300, 300, 50, 50)],
            _harness.Session.Board.Objects.Skip(2).Select(copy => copy.Bounds));
    }

    [Fact]
    public void A_Ctrl_click_on_a_selected_object_still_takes_it_out_and_copies_nothing()
    {
        _harness.Click(120, 120);
        _harness.Click(320, 120, Modifiers.Control);

        _harness.Click(120, 120, Modifiers.Control);

        Assert.Equal([_other.Id], _harness.Session.Selection);
        Assert.Equal([_box, _other], _harness.Session.Board.Objects);
    }
}
