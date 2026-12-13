using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Every command that changes an object carries a multi-line's whole path, nodes included, and takes it back with one undo.
/// </summary>
public sealed class MultiLineCommandTests : IDisposable
{
    /// <summary>Down from (100, 100) and then right to (300, 300), 4 wide, so its bounds run from 98 to 302.</summary>
    private static readonly MultiLineObject _corner = new(
        ShapeKind.MultiLine,
        new ShapeCorners(100, 100, 300, 300),
        [(100, 300)],
        new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    private static readonly ShapeObject _box = Boxes.Filled(400, 100, 100, 100);

    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Rotating_it_with_another_object_rotates_its_nodes()
    {
        _harness.SelectOnNewBoard(_corner, _box);

        _harness.Session.Commands.RotateRight();

        AssertNodes(Single(), (399, 1), (199, 1), (199, 201));
        Assert.Equal(0f, Single().Angle);
        AssertUndone(_corner, _box);
    }

    [Fact]
    public void Selected_alone_with_nodes_neither_the_Turn_buttons_nor_the_rotation_shortcuts_change_it()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Session.Commands.RotateLeft();
        _harness.Session.Commands.RotateStepRight();
        _harness.Session.KeyDown(new KeyInput(Key.Up, Modifiers.Control));

        AssertUnchanged(_corner);
    }

    [Fact]
    public void Ctrl_Up_does_nothing_to_it_among_other_objects()
    {
        _harness.SelectOnNewBoard(_corner, _box);

        _harness.Session.KeyDown(new KeyInput(Key.Up, Modifiers.Control));

        AssertUnchanged(_corner, _box);
    }

    [Fact]
    public void Resizing_it_with_another_object_scales_its_nodes()
    {
        _harness.SelectOnNewBoard(_corner, _box);

        _harness.Drag((500, 302), (902, 506));

        AssertNodes(Single(), (102, 102), (102, 502), (502, 502));
        Assert.Equal(4f, Single().Width);
        AssertUndone(_corner, _box);
    }

    [Fact]
    public void A_group_holding_it_resizes_it_with_the_rest()
    {
        _harness.SelectOnNewBoard(_corner, _box);
        _harness.Session.Commands.Group();

        _harness.Drag((500, 302), (902, 506));

        AssertNodes(Single(), (102, 102), (102, 502), (502, 502));
        _harness.Session.Undo();
        Assert.Equal([_corner, _box], _harness.Session.Board.Objects);
    }

    [Fact]
    public void A_group_holding_it_rotates_it_with_the_rest()
    {
        _harness.SelectOnNewBoard(_corner, _box);
        _harness.Session.Commands.Group();

        _harness.Session.Commands.RotateRight();

        AssertNodes(Single(), (399, 1), (199, 1), (199, 201));
        _harness.Session.Undo();
        Assert.Equal([_corner, _box], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Dragging_it_moves_the_whole_path()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Drag((100, 200), (130, 240));

        AssertNodes(Single(), (130, 140), (130, 340), (330, 340));
        AssertUndone(_corner);
    }

    [Fact]
    public void Nudging_it_moves_the_whole_path()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Session.KeyDown(new KeyInput(Key.Right, Modifiers.Shift));
        _harness.Session.KeyDown(new KeyInput(Key.Down));

        AssertNodes(Single(), (110, 101), (110, 301), (310, 301));
        AssertUndone(_corner);
    }

    [Fact]
    public void Aligning_it_moves_the_whole_path_by_its_bounds()
    {
        _harness.SelectOnNewBoard(_box, _corner);

        _harness.Session.Commands.Align(AlignEdge.Left);

        AssertNodes(Single(), (402, 100), (402, 300), (602, 300));
        AssertUndone(_box, _corner);
    }

    [Fact]
    public void Distributing_moves_the_whole_path()
    {
        var first = Boxes.Filled(-200, 100, 100, 100);
        _harness.SelectOnNewBoard(first, _corner, _box);

        _harness.Session.Commands.Distribute(DistributeDirection.Horizontal);

        AssertNodes(Single(), (50, 100), (50, 300), (250, 300));
        AssertUndone(first, _corner, _box);
    }

    [Fact]
    public void Grouped_it_moves_with_the_group()
    {
        _harness.SelectOnNewBoard(_corner, _box);
        _harness.Session.Commands.Group();

        _harness.Drag((450, 150), (460, 170));

        AssertNodes(Single(), (110, 120), (110, 320), (310, 320));
        _harness.Session.Undo();
        _harness.Session.Undo();
        Assert.Equal([_corner, _box], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Duplicating_it_copies_the_whole_path()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Session.Commands.Duplicate();

        AssertCopy((124, 124), (124, 324), (324, 324));
    }

    [Fact]
    public void Dragging_it_with_Ctrl_copies_the_whole_path()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Drag((100, 200), (130, 240), Modifiers.Control);

        AssertCopy((130, 140), (130, 340), (330, 340));
    }

    [Fact]
    public void Copying_and_pasting_it_copies_the_whole_path()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));
        Paste();

        AssertCopy((124, 124), (124, 324), (324, 324));
    }

    [Fact]
    public void Cutting_and_pasting_it_keeps_the_whole_path()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Session.KeyDown(new KeyInput(Key.X, Modifiers.Control));

        Assert.Empty(_harness.Session.Board.Objects);
        Paste();
        AssertNodes(Single(), (124, 124), (124, 324), (324, 324));
        _harness.Session.Undo();
        _harness.Session.Undo();
        Assert.Equal([_corner], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Deleting_it_removes_it()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Session.KeyDown(new KeyInput(Key.Delete));

        Assert.Empty(_harness.Session.Board.Objects);
        AssertUndone(_corner);
    }

    [Theory]
    [InlineData(100, 200)]
    [InlineData(200, 300)]
    public void The_eraser_takes_it_whole_from_any_of_its_segments(float across, float down)
    {
        _harness.SelectOnNewBoard(_corner);
        _harness.Session.SetTool(EraserTool.Instance);

        _harness.Click(across, down);

        Assert.Empty(_harness.Session.Board.Objects);
        AssertUndone(_corner);
    }

    [Fact]
    public void The_eraser_over_its_frame_but_clear_of_the_path_leaves_it()
    {
        _harness.SelectOnNewBoard(_corner);
        _harness.Session.SetTool(EraserTool.Instance);

        _harness.Click(200, 200);

        AssertUnchanged(_corner);
    }

    [Fact]
    public void A_colour_applies_to_it_and_leaves_its_nodes()
    {
        var blue = new Rgb(0x19, 0x71, 0xc2);
        _harness.SelectOnNewBoard(_corner);

        _harness.Session.PanelCommands.SetColor(blue);

        Assert.Equal(blue, Single().Color);
        Assert.Equal(_corner.Nodes, Single().Nodes);
        AssertUndone(_corner);
    }

    [Fact]
    public void A_width_applies_to_it_and_leaves_its_nodes()
    {
        _harness.SelectOnNewBoard(_corner);

        _harness.Session.PanelCommands.SetWidth(12);

        Assert.Equal(12f, Single().Width);
        Assert.Equal(_corner.Nodes, Single().Nodes);
        AssertUndone(_corner);
    }

    private static void AssertNodes(MultiLineObject multiLine, params (float X, float Y)[] expectedNodes)
    {
        Assert.Equal(expectedNodes.Length, multiLine.Nodes.Count);
        foreach (var (node, place) in multiLine.Nodes.Zip(expectedNodes))
        {
            Assert.Equal(place.X, node.X, 0.01f);
            Assert.Equal(place.Y, node.Y, 0.01f);
        }
    }

    private MultiLineObject Single() => Assert.Single(_harness.Session.Board.Objects.OfType<MultiLineObject>());

    private void Paste()
    {
        _harness.Clipboard.Content = new ClipboardContent { Text = "__local_whiteboard_objects__" };
        _harness.Session.KeyDown(new KeyInput(Key.V, Modifiers.Control));
    }

    /// <summary>The original is as it was, and on top of it is a copy with these nodes, which one undo takes away.</summary>
    private void AssertCopy(params (float X, float Y)[] expectedNodes)
    {
        Assert.Equal(2, _harness.Session.Board.Objects.Count);
        Assert.Same(_corner, _harness.Session.Board.Objects[0]);
        var copy = Assert.IsType<MultiLineObject>(_harness.Session.Board.Objects[1]);
        Assert.NotEqual(_corner.Id, copy.Id);
        AssertNodes(copy, expectedNodes);
        AssertUndone(_corner);
    }

    private void AssertUndone(params BoardObject[] originals)
    {
        _harness.Session.Undo();

        Assert.Equal(originals, _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    private void AssertUnchanged(params BoardObject[] originals)
    {
        Assert.Equal(originals, _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }
}
