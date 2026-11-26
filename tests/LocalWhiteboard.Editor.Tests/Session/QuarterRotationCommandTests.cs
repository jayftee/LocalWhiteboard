using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// The Turn left and Turn right buttons rotate the selection a quarter about the middle of its box, as one undo step, unless that
/// would put something past the workspace edge.
/// </summary>
public sealed class QuarterRotationCommandTests : IDisposable
{
    private const string EdgeNotice = "That would put something past the edge of the workspace.";

    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Rotate_right_rotates_one_object_a_quarter_clockwise_about_its_middle()
    {
        var box = PutAndSelect(Boxes.Filled(100, 100, 100, 50));

        _harness.Session.Commands.RotateRight();

        var rotated = Assert.Single(_harness.Session.Board.Objects);
        Assert.Equal(box.Id, rotated.Id);
        Near.Equal(MathF.PI / 2, rotated.Angle);
        Near.Point((150, 125), rotated.Middle);
        Near.Box(new Bounds(125, 75, 50, 100), rotated.Bounds);
    }

    [Fact]
    public void Rotate_left_rotates_one_object_a_quarter_anticlockwise()
    {
        PutAndSelect(Boxes.Filled(100, 100, 100, 50));

        _harness.Session.Commands.RotateLeft();

        Near.Equal(-MathF.PI / 2, Assert.Single(_harness.Session.Board.Objects).Angle);
    }

    [Fact]
    public void Several_objects_rotate_together_about_the_middle_of_their_shared_box()
    {
        PutAndSelect(Boxes.Filled(0, 0, 10, 10), Boxes.Filled(90, 0, 10, 10));

        _harness.Session.Commands.RotateRight();

        Near.Point((50, -40), _harness.Session.Board.Objects[0].Middle);
        Near.Point((50, 50), _harness.Session.Board.Objects[1].Middle);
    }

    [Fact]
    public void A_quarter_rotation_is_one_undo_step()
    {
        var box = PutAndSelect(Boxes.Filled(100, 100, 100, 50));

        _harness.Session.Commands.RotateRight();
        _harness.Session.Commands.RotateRight();

        _harness.Session.Board.Undo();
        Near.Equal(MathF.PI / 2, Assert.Single(_harness.Session.Board.Objects).Angle);
        _harness.Session.Board.Undo();
        Assert.Equal([box], _harness.Session.Board.Objects);
    }

    [Fact]
    public void A_quarter_rotation_that_would_reach_past_the_workspace_edge_is_refused_with_a_notice()
    {
        var edge = BoardLimits.WorkspaceExtent;
        var box = PutAndSelect(Boxes.Filled(edge - 20, 0, 10, 100));

        _harness.Session.Commands.RotateLeft();

        Assert.Equal([box], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Equal([(EdgeNotice, NoticeSeverity.Warning)], _harness.Notifier.Notices);
    }

    [Fact]
    public void With_nothing_selected_a_quarter_rotation_does_nothing()
    {
        _harness.Session.Board.Reset([Boxes.Filled(100, 100, 50, 50)], TestBoards.NoAssets);

        _harness.Session.Commands.RotateRight();

        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Empty(_harness.Notifier.Notices);
    }

    private BoardObject PutAndSelect(params BoardObject[] boardObjects)
    {
        _harness.Session.Board.Reset(boardObjects, TestBoards.NoAssets);
        foreach (var boardObject in boardObjects)
        {
            _harness.Session.Selection.Add(boardObject.Id);
        }

        return boardObjects[0];
    }
}
