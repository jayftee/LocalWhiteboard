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
/// Align with groups: a group aligns by its bounds, the box around all its members, and moves its members all by the same
/// offset. It can be the reference, and a single selected group lines up with everything else on the board.
/// </summary>
public sealed class AlignGroupTests : IDisposable
{
    private const string EdgeNotice = "That would put something past the edge of the workspace.";

    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _groupedTop = Boxes.Filled(100, 100, 50, 50);
    private readonly ShapeObject _groupedBelow = Boxes.Filled(200, 200, 50, 50);
    private readonly ShapeObject _loose = Boxes.Filled(500, 400, 20, 20);
    private readonly ShapeObject _other = Boxes.Filled(700, 50, 30, 30);

    public AlignGroupTests()
    {
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([_groupedTop, _groupedBelow, _loose, _other], TestBoards.NoAssets);
        Pick(_groupedTop, _groupedBelow);
        _harness.Session.Commands.Group();
    }

    private IReadOnlyList<BoardObject> Objects => _harness.Session.Board.Objects;

    private Group TheGroup => _harness.Session.Board.Grouping.Groups[0];

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_group_as_reference_stays_and_the_others_line_up_with_its_bounds()
    {
        Pick(_groupedTop, _loose);

        _harness.Session.Commands.Align(AlignEdge.Right);

        Assert.Equal([_groupedTop, _groupedBelow], Objects.Take(2));
        Assert.Equal(new Bounds(230, 400, 20, 20), Objects[2].Bounds);
    }

    [Fact]
    public void A_group_that_moves_keeps_its_members_where_they_are_to_each_other()
    {
        Pick(_loose, _groupedBelow);

        _harness.Session.Commands.Align(AlignEdge.Top);

        Assert.Equal(new Bounds(100, 400, 50, 50), Objects[0].Bounds);
        Assert.Equal(new Bounds(200, 500, 50, 50), Objects[1].Bounds);
        Assert.Equal(_loose, Objects[2]);
    }

    [Fact]
    public void A_group_inside_another_moves_with_the_outer_group_as_one()
    {
        Pick(_groupedTop, _other);
        _harness.Session.Commands.Group();
        Pick(_loose, _groupedTop);

        _harness.Session.Commands.Align(AlignEdge.Bottom);

        Assert.Equal([new Bounds(100, 270, 50, 50), new Bounds(200, 370, 50, 50), _loose.Bounds, new Bounds(700, 220, 30, 30)], Objects.Select(boardObject => boardObject.Bounds));
    }

    [Fact]
    public void An_align_that_moves_nothing_commits_nothing()
    {
        var lined = Boxes.Filled(100, 400, 10, 10);
        _harness.Session.Board.Commit([.. Objects, lined]);
        Pick(_groupedTop, lined);

        _harness.Session.Commands.Align(AlignEdge.Left);
        _harness.Session.Undo();

        Assert.DoesNotContain(lined, Objects);
    }

    [Fact]
    public void A_single_selected_group_lines_up_with_everything_else_but_its_own_members()
    {
        Pick(_groupedTop);

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.Equal(new Bounds(500, 100, 50, 50), Objects[0].Bounds);
        Assert.Equal(new Bounds(600, 200, 50, 50), Objects[1].Bounds);
    }

    [Fact]
    public void A_marquee_makes_the_group_with_the_backmost_object_the_reference()
    {
        _harness.Drag((40, 40), (760, 460));

        Assert.Equal([TheGroup.Id, _loose.Id, _other.Id], _harness.Session.Selection);
        _harness.Session.Commands.Align(AlignEdge.Left);
        Assert.Equal([100f, 200f, 100f, 100f], Objects.Select(boardObject => boardObject.Bounds.X));
    }

    [Fact]
    public void An_align_that_would_put_a_member_past_the_workspace_edge_is_refused()
    {
        var edge = BoardLimits.WorkspaceExtent;
        var nearEdge = Boxes.Filled(edge - 100, 0, 50, 50);
        _harness.Session.Board.Commit([.. Objects, nearEdge]);
        _harness.Session.Viewport.Show(new BoardView(-edge + 400, 0, 1f));
        _harness.Session.Commands.ClearSelection();
        _harness.Click(325, 25);
        _harness.Session.Viewport.Show(new BoardView(0, 0, 1f));
        _harness.Click(125, 125, Modifiers.Control);
        var before = Objects;

        _harness.Session.Commands.Align(AlignEdge.Left);

        Assert.Equal(before, Objects);
        Assert.Equal([(EdgeNotice, NoticeSeverity.Warning)], _harness.Notifier.Notices);
    }

    [Fact]
    public void Align_is_offered_for_a_single_group_only_when_there_is_something_else_to_line_up_with()
    {
        Pick(_groupedTop);
        Assert.True(_harness.Session.PanelState.CanAlign);

        _harness.Session.Board.Commit([_groupedTop, _groupedBelow]);
        Pick(_groupedTop);
        Assert.False(_harness.Session.PanelState.CanAlign);
    }

    [Fact]
    public void A_group_as_reference_is_outlined_heavily_as_a_whole()
    {
        Pick(_groupedTop, _loose);

        var scene = _harness.Session.Scene;

        Assert.Equal(new Bounds(100, 100, 150, 150), scene.ReferenceGroupBounds);
        Assert.Null(scene.Reference);
    }

    [Fact]
    public void With_one_group_selected_no_reference_is_outlined()
    {
        Pick(_groupedTop);

        Assert.Null(_harness.Session.Scene.ReferenceGroupBounds);
        Assert.Null(_harness.Session.Scene.Reference);
    }

    private void Pick(params BoardObject[] boardObjects)
    {
        _harness.Session.Commands.ClearSelection();
        foreach (var boardObject in boardObjects)
        {
            _harness.Click(boardObject.Bounds.Middle.X, boardObject.Bounds.Middle.Y, Modifiers.Control);
        }
    }
}
