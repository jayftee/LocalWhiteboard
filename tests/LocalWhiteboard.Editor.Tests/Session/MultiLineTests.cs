using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>A multi-line or multi-arrow: drawn by one drag, then picked, moved, rotated, deleted and undone by its whole path.</summary>
public sealed class MultiLineTests : IDisposable
{
    private static readonly (float X, float Y)[] _staircaseNodes = [(100, 100), (100, 180), (200, 180), (300, 300)];

    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(ShapeKind.MultiLine)]
    [InlineData(ShapeKind.MultiArrow)]
    public void One_drag_draws_a_single_segment_as_one_undo_step(ShapeKind kind)
    {
        Draws(kind);

        _harness.Drag((100, 100), (300, 180));

        var drawn = Single();
        Assert.Equal(kind, drawn.Kind);
        Assert.Equal([(100f, 100f), (300f, 180f)], drawn.Nodes);
        _harness.Session.Board.Undo();
        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void Shift_holds_the_segment_to_a_multiple_of_15_degrees_as_for_a_line()
    {
        Draws(ShapeKind.MultiLine);

        _harness.Drag((100, 100), (200, 205), Modifiers.Shift);

        var length = MathF.Sqrt((100f * 100f) + (105f * 105f));
        Near.Point((100 + (length * MathF.Sqrt(0.5f)), 100 + (length * MathF.Sqrt(0.5f))), Single().Nodes[^1]);
    }

    [Fact]
    public void A_drag_no_longer_than_4_screen_pixels_draws_nothing()
    {
        Draws(ShapeKind.MultiArrow);

        _harness.Drag((100, 100), (104, 100));

        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData(100, 140)]
    [InlineData(200, 182)]
    [InlineData(250, 240)]
    public void A_click_on_any_segment_picks_it(float across, float down)
    {
        var staircase = OnBoard(ShapeKind.MultiLine);

        _harness.Click(across, down);

        Assert.Equal([staircase.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_click_inside_its_frame_but_off_the_path_picks_nothing()
    {
        OnBoard(ShapeKind.MultiLine);

        _harness.Click(250, 120);

        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void Selected_alone_its_nodes_are_its_handles()
    {
        OnBoard(ShapeKind.MultiLine);

        _harness.Click(100, 140);

        Assert.Equal(_staircaseNodes, _harness.Session.Scene.SelectionBox!.Value.HandlePlaces(1f));
    }

    [Fact]
    public void Dragging_it_moves_every_node_as_one_undo_step()
    {
        var staircase = OnBoard(ShapeKind.MultiLine);

        _harness.Drag((150, 180), (170, 210));

        Assert.Equal([(120f, 130f), (120f, 210f), (220f, 210f), (320f, 330f)], Single().Nodes);
        _harness.Session.Board.Undo();
        Assert.Equal([staircase], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Its_rotation_handle_swings_the_nodes_about_the_middle_of_its_box()
    {
        _harness.SelectOnNewBoard(OnBoard(ShapeKind.MultiLine));
        var box = _harness.Session.Scene.SelectionBox!.Value;
        var (handleX, handleY) = box.RotateHandle(1f);
        var (middleX, middleY) = box.Middle;
        var stem = middleY - handleY;

        _harness.Drag((handleX, handleY), (middleX + stem, middleY), Modifiers.Shift);

        Near.Point((300, 100), Single().Nodes[0]);
        Near.Point((220, 200), Single().Nodes[2]);
        Near.Point((100, 300), Single().Nodes[^1]);
    }

    [Fact]
    public void Deleting_it_is_one_undo_step()
    {
        var staircase = OnBoard(ShapeKind.MultiLine);
        _harness.Click(100, 140);

        _harness.Session.KeyDown(new KeyInput(Key.Delete));

        Assert.Empty(_harness.Session.Board.Objects);
        _harness.Session.Board.Undo();
        Assert.Equal([staircase], _harness.Session.Board.Objects);
    }

    [Fact]
    public async Task A_saved_board_opens_again_with_the_whole_path()
    {
        OnBoard(ShapeKind.MultiArrow);
        _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Plan.localwhiteboard");
        Assert.True(await _harness.Session.Document.SaveAsAsync());
        _harness.Session.Board.Reset([], TestBoards.NoAssets);

        Assert.True(_harness.Session.Document.OpenFileAsync(_harness.FileDialogs.SavePath).IsCompletedSuccessfully);

        Assert.Equal(ShapeKind.MultiArrow, Single().Kind);
        Assert.Equal(_staircaseNodes, Single().Nodes);
    }

    /// <summary>A path down, across and down again to the right, alone on a new board with the Select tool.</summary>
    private MultiLineObject OnBoard(ShapeKind kind)
    {
        var staircase = new MultiLineObject(
            kind,
            new ShapeCorners(100, 100, 300, 300),
            [(100, 180), (200, 180)],
            new ShapeAppearance(TestColors.Red, 4f, Fill: false));
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([staircase], TestBoards.NoAssets);
        return staircase;
    }

    private void Draws(ShapeKind kind) => _harness.Session.PanelCommands.SetShapeKind(kind);

    private MultiLineObject Single() => Assert.IsType<MultiLineObject>(Assert.Single(_harness.Session.Board.Objects));
}
