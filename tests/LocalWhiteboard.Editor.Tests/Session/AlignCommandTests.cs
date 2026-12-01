using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Align: with several selected, every object but the reference lines up with it; with one, it lines up with the box around
/// everything else. By bounds, exact even with snap on, and one undo step.
/// </summary>
public sealed class AlignCommandTests : IDisposable
{
    private const string EdgeNotice = "That would put something past the edge of the workspace.";

    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _reference = Boxes.Filled(100, 100, 100, 60);
    private readonly ShapeObject _small = Boxes.Filled(300, 200, 40, 20);
    private readonly ShapeObject _tiny = Boxes.Filled(400, 50, 20, 20);

    public AlignCommandTests()
    {
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([_reference, _small, _tiny], TestBoards.NoAssets);
    }

    public void Dispose() => _harness.Dispose();

    [Theory]
    [InlineData(AlignEdge.Left, 100f, 200f, 100f, 50f)]
    [InlineData(AlignEdge.Center, 130f, 200f, 140f, 50f)]
    [InlineData(AlignEdge.Right, 160f, 200f, 180f, 50f)]
    [InlineData(AlignEdge.Top, 300f, 100f, 400f, 100f)]
    [InlineData(AlignEdge.Middle, 300f, 120f, 400f, 120f)]
    [InlineData(AlignEdge.Bottom, 300f, 140f, 400f, 140f)]
    public void With_several_selected_the_others_line_up_with_the_reference_which_stays(
        AlignEdge edge, float smallX, float smallY, float tinyX, float tinyY)
    {
        SelectAllInPickOrder(_reference, _small, _tiny);

        _harness.Session.Commands.Align(edge);

        var boardObjects = _harness.Session.Board.Objects;
        Assert.Equal(_reference, boardObjects[0]);
        Assert.Equal(new Bounds(smallX, smallY, 40, 20), boardObjects[1].Bounds);
        Assert.Equal(new Bounds(tinyX, tinyY, 20, 20), boardObjects[2].Bounds);
        Assert.Equal([_reference.Id, _small.Id, _tiny.Id], _harness.Session.Selection);
    }

    [Fact]
    public void The_reference_is_the_first_picked_whatever_the_stacking_order()
    {
        SelectAllInPickOrder(_tiny, _reference, _small);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.Equal([400f, 400f, 400f], _harness.Session.Board.Objects.Select(boardObject => boardObject.Bounds.X));
    }

    [Theory]
    [InlineData(AlignEdge.Left, 100f, 200f)]
    [InlineData(AlignEdge.Right, 380f, 200f)]
    [InlineData(AlignEdge.Center, 240f, 200f)]
    [InlineData(AlignEdge.Top, 300f, 50f)]
    [InlineData(AlignEdge.Bottom, 300f, 140f)]
    [InlineData(AlignEdge.Middle, 300f, 95f)]
    public void With_one_selected_it_lines_up_with_the_box_around_everything_else(AlignEdge edge, float left, float top)
    {
        SelectAllInPickOrder(_small);

        _harness.Session.Commands.Align(edge);

        Assert.Equal(new Bounds(left, top, 40, 20), _harness.Session.Board.Objects[1].Bounds);
        Assert.Equal([_reference, _tiny], _harness.Session.Board.Objects.Where(boardObject => boardObject.Id != _small.Id));
    }

    [Fact]
    public void An_align_is_one_undo_step()
    {
        SelectAllInPickOrder(_reference, _small, _tiny);

        _harness.Session.Commands.Align(AlignEdge.Left);
        _harness.Session.Undo();

        Assert.Equal([_reference, _small, _tiny], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Snap_does_not_change_where_an_align_puts_things()
    {
        var offGrid = Boxes.Filled(103, 107, 50, 50);
        _harness.Session.Board.Reset([offGrid, _small], TestBoards.NoAssets);
        _harness.Session.ToggleSnap();
        SelectAllInPickOrder(offGrid, _small);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.Equal(103f, _harness.Session.Board.Objects[1].Bounds.X);
    }

    [Fact]
    public void An_align_that_moves_nothing_commits_nothing()
    {
        var lined = Boxes.Filled(100, 300, 30, 30);
        _harness.Session.Board.Reset([_reference, lined], TestBoards.NoAssets);
        SelectAllInPickOrder(_reference, lined);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void With_one_object_on_the_board_an_align_does_nothing()
    {
        _harness.Session.Board.Reset([_small], TestBoards.NoAssets);
        SelectAllInPickOrder(_small);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.Equal([_small], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void An_align_that_would_put_anything_past_the_workspace_edge_is_refused_with_a_warning()
    {
        var edge = BoardLimits.WorkspaceExtent;
        var nearEdge = Boxes.Filled(edge - 100, 0, 50, 50);
        var wide = Boxes.Filled(0, 0, 400, 50);
        _harness.Session.Board.Reset([nearEdge, wide, _tiny], TestBoards.NoAssets);
        SelectAllInPickOrder(nearEdge, wide, _tiny);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.Equal([nearEdge, wide, _tiny], _harness.Session.Board.Objects);
        Assert.Equal([(EdgeNotice, NoticeSeverity.Warning)], _harness.Notifier.Notices);
    }

    [Fact]
    public void A_turned_object_lines_up_by_its_bounds()
    {
        var turned = _small.Rotated(_small.Bounds.Middle, MathF.PI / 4);
        _harness.Session.Board.Reset([_reference, turned], TestBoards.NoAssets);
        SelectAllInPickOrder(_reference, turned);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Near.Equal(100f, _harness.Session.Board.Objects[1].Bounds.X);
    }

    [Fact]
    public void The_panels_offer_align_only_when_there_is_something_to_line_up_with()
    {
        Assert.False(_harness.Session.PanelState.CanAlign);

        SelectAllInPickOrder(_small);
        Assert.True(_harness.Session.PanelState.CanAlign);

        _harness.Session.Board.Reset([_small], TestBoards.NoAssets);
        SelectAllInPickOrder(_small);
        Assert.False(_harness.Session.PanelState.CanAlign);
    }

    [Fact]
    public void With_several_selected_the_scene_names_the_reference_and_with_one_it_names_none()
    {
        SelectAllInPickOrder(_small, _reference);
        Assert.Equal(_small, _harness.Session.Scene.Reference);

        SelectAllInPickOrder(_small);
        Assert.Null(_harness.Session.Scene.Reference);
    }

    [Fact]
    public void With_the_Lasso_tool_align_is_offered_and_the_reference_is_shown_as_with_Select()
    {
        SelectAllInPickOrder(_small, _reference);

        _harness.Session.SetTool(LassoTool.Instance);

        Assert.True(_harness.Session.PanelState.CanAlign);
        Assert.Equal(_small, _harness.Session.Scene.Reference);
    }

    private void SelectAllInPickOrder(params BoardObject[] boardObjects)
    {
        _harness.Session.Selection.Clear();
        foreach (var boardObject in boardObjects)
        {
            _harness.Click(boardObject.Bounds.Middle.X, boardObject.Bounds.Middle.Y, Modifiers.Control);
        }
    }
}
