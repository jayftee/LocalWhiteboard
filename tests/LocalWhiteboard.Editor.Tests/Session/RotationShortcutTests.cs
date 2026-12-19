using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Ctrl+Left and Ctrl+Right rotate the selection a quarter turn, Ctrl+Shift+Left and Ctrl+Shift+Right rotate it by 15°, and
/// Ctrl+Up sets each selected object's angle to 0°.
/// </summary>
public sealed class RotationShortcutTests : IDisposable
{
    private const float Step = MathF.PI / 12;

    private const string EdgeNotice = "That would put something past the edge of the workspace.";

    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Ctrl_Shift_Right_rotates_the_selection_15_degrees_clockwise_about_the_middle_of_its_box()
    {
        PutAndSelect(Boxes.Filled(100, 100, 100, 50));

        Assert.True(Press(Key.Right, Modifiers.Control | Modifiers.Shift));

        var rotated = Assert.Single(_harness.Session.Board.Objects);
        Near.Equal(Step, rotated.Angle);
        Near.Point((150, 125), rotated.Middle);
    }

    [Theory]
    [InlineData(Key.Left, Modifiers.Control, -90f)]
    [InlineData(Key.Right, Modifiers.Control, 90f)]
    [InlineData(Key.Left, Modifiers.Control | Modifiers.Shift, -15f)]
    [InlineData(Key.Right, Modifiers.Control | Modifiers.Shift, 15f)]
    public void Each_Ctrl_arrow_rotates_the_selection_by_its_amount_as_one_undo_step(Key key, Modifiers modifiers, float degrees)
    {
        var box = PutAndSelect(Boxes.Filled(100, 100, 100, 50));

        Assert.True(Press(key, modifiers));

        Near.Equal(degrees * MathF.PI / 180f, Assert.Single(_harness.Session.Board.Objects).Angle);
        _harness.Session.Board.Undo();
        Assert.Equal([box], _harness.Session.Board.Objects);
    }

    [Theory]
    [InlineData(Modifiers.Control)]
    [InlineData(Modifiers.Control | Modifiers.Shift)]
    public void Ctrl_Up_stands_each_object_of_a_mixed_selection_upright_about_its_own_middle_and_points_lines_right(Modifiers modifiers)
    {
        var box = Boxes.Filled(100, 100, 100, 50).Rotated((150, 125), 0.7f);
        var line = Line(ShapeKind.Line, 300, 0, 380, 60);
        var arrow = Line(ShapeKind.Arrow, 500, 0, 600, 0).Rotated((550, 0), 2.5f);
        PutAndSelect(box, line, arrow);

        Assert.True(Press(Key.Up, modifiers));

        var objects = _harness.Session.Board.Objects;
        Assert.Equal(0f, objects[0].Angle);
        Near.Box(new Bounds(100, 100, 100, 50), objects[0].Frame);
        AssertPointsRight(objects[1], (290, 30), (390, 30));
        AssertPointsRight(objects[2], (500, 0), (600, 0));
        _harness.Session.Board.Undo();
        Assert.Equal([box, line, arrow], _harness.Session.Board.Objects);
    }

    [Fact]
    public void The_15_degree_commands_rotate_by_15_degrees_not_to_the_next_multiple_of_15()
    {
        var box = PutAndSelect(Boxes.Filled(100, 100, 100, 50).Rotated((150, 125), 0.1f));

        _harness.Session.Commands.RotateStepRight();
        Near.Equal(0.1f + Step, Assert.Single(_harness.Session.Board.Objects).Angle);
        _harness.Session.Commands.RotateStepLeft();
        _harness.Session.Commands.RotateStepLeft();

        Near.Equal(0.1f - Step, Assert.Single(_harness.Session.Board.Objects).Angle);
        Assert.Equal(box.Id, _harness.Session.Board.Objects[0].Id);
    }

    [Fact]
    public void Setting_the_angle_to_0_called_directly_stands_a_rotated_picture_upright()
    {
        PutAndSelect(new PictureObject("asset", new Bounds(10, 20, 100, 60), null, -1.2f));

        _harness.Session.Commands.SetAngleToZero();

        var picture = Assert.Single(_harness.Session.Board.Objects);
        Assert.Equal(0f, picture.Angle);
        Assert.Equal(new Bounds(10, 20, 100, 60), picture.Frame);
    }

    [Fact]
    public void Setting_the_angle_to_0_when_everything_is_already_upright_and_pointing_right_adds_no_undo_step()
    {
        PutAndSelect(Boxes.Filled(100, 100, 100, 50), Line(ShapeKind.Arrow, 0, 0, 100, 0));

        _harness.Session.Commands.SetAngleToZero();

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Setting_the_angle_to_0_twice_adds_only_one_undo_step()
    {
        PutAndSelect(Line(ShapeKind.Line, 300, 0, 380, 60), Boxes.Filled(100, 100, 100, 50));

        _harness.Session.Commands.SetAngleToZero();
        _harness.Session.Commands.SetAngleToZero();

        _harness.Session.Board.Undo();
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Theory]
    [InlineData(Key.Right, Modifiers.Control | Modifiers.Shift)]
    [InlineData(Key.Up, Modifiers.Control)]
    public void A_rotation_that_would_reach_past_the_workspace_edge_is_refused_with_the_same_edge_notice_as_the_quarter_rotations(Key key, Modifiers modifiers)
    {
        var edge = BoardLimits.WorkspaceExtent;
        var tall = Boxes.Filled(edge - 60, 0, 100, 10).Rotated((edge - 10, 5), MathF.PI / 2);
        PutAndSelect(tall);

        Press(key, modifiers);

        Assert.Equal([tall], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Equal([(EdgeNotice, NoticeSeverity.Warning)], _harness.Notifier.Notices);
    }

    [Theory]
    [InlineData(Key.Left, Modifiers.Control)]
    [InlineData(Key.Right, Modifiers.Control | Modifiers.Shift)]
    [InlineData(Key.Up, Modifiers.Control)]
    public void With_nothing_selected_a_rotation_key_does_nothing(Key key, Modifiers modifiers)
    {
        _harness.Session.Board.Reset([Boxes.Filled(100, 100, 50, 50).Rotated((125, 125), 0.5f)], TestBoards.NoAssets);

        Press(key, modifiers);

        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Theory]
    [InlineData(Modifiers.Control)]
    [InlineData(Modifiers.Control | Modifiers.Shift)]
    public void Ctrl_Down_is_not_bound_and_leaves_the_selection_alone(Modifiers modifiers)
    {
        var box = PutAndSelect(Boxes.Filled(100, 100, 100, 50).Rotated((150, 125), 0.5f));

        Assert.False(Press(Key.Down, modifiers));

        Assert.Equal([box], _harness.Session.Board.Objects);
    }

    private static LineObject Line(ShapeKind kind, float x1, float y1, float x2, float y2) =>
        new(kind, new ShapeCorners(x1, y1, x2, y2), new ShapeAppearance(TestColors.Red, 2, Fill: false));

    private static void AssertPointsRight(BoardObject boardObject, (float X, float Y) start, (float X, float Y) end)
    {
        var ends = Assert.IsType<LineObject>(boardObject).Ends();
        Near.Point(start, ends.Start);
        Near.Point(end, ends.End);
    }

    private bool Press(Key key, Modifiers modifiers) => _harness.Session.KeyDown(new KeyInput(key, modifiers));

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
