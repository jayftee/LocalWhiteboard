using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Rotating the selection by its rotation handle, always from the objects as they were when the drag began. The numbers are
/// the ones in the comments of the UI driver Run-Turning2.ps1.
/// </summary>
public sealed class RotateTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public RotateTests() => _harness.Session.SetTool(SelectTool.Instance);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_Shift_rotation_of_22_degrees_gives_exactly_15_degrees()
    {
        Put(Ellipse());
        _harness.Click(525, 140);

        _harness.Session.PointerPressed(Press.Mouse(525, 70));
        foreach (var degrees in new[] { 6f, 12f, 18f, 22f })
        {
            _harness.Session.PointerMoved(OnCircle(degrees) with { Modifiers = Modifiers.Shift });
        }

        _harness.Session.PointerReleased(OnCircle(22f) with { Modifiers = Modifiers.Shift });

        Assert.Equal(MathF.PI / 12f, Assert.Single(_harness.Session.Board.Objects).Angle);
    }

    [Fact]
    public void Without_Shift_the_rotation_follows_the_pointer()
    {
        Put(Ellipse());
        _harness.Click(525, 140);

        _harness.Drag((525, 70), Position(OnCircle(22f)));

        Near.Equal(22f * MathF.PI / 180f, Assert.Single(_harness.Session.Board.Objects).Angle);
    }

    [Fact]
    public void A_group_rotates_together_about_the_middle_of_its_shared_box()
    {
        Put(Rectangle(), Ellipse());
        _harness.Click(200, 150);
        _harness.Click(525, 140, Modifiers.Shift);

        _harness.Drag((350, 70), (430, 150));

        var objects = _harness.Session.Board.Objects;
        Near.Point((350f, 0f), objects[0].Middle);
        Near.Point((360f, 325f), objects[1].Middle);
        Near.Equal(MathF.PI / 2, objects[0].Angle);
        Near.Equal(MathF.PI / 2, objects[1].Angle);
    }

    [Fact]
    public void Rotating_out_and_back_to_where_it_began_leaves_exactly_the_original_and_commits_nothing()
    {
        var ellipse = Put(Ellipse());
        _harness.Click(525, 140);

        _harness.Session.PointerPressed(Press.Mouse(525, 70));
        foreach (var degrees in new[] { 17f, 45f, 93f, 160f, 61f, 3f, 0f })
        {
            _harness.Session.PointerMoved(OnCircle(degrees));
        }

        var shown = Assert.Single(_harness.Session.ShownObjects);
        Assert.Equal(0f, shown.Angle);
        Assert.Equal(ellipse.Frame, shown.Frame);
        _harness.Session.PointerReleased(OnCircle(0f));

        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_rotation_is_committed_as_one_undo_step_on_release()
    {
        var ellipse = Put(Ellipse());
        _harness.Click(525, 140);

        _harness.Drag((525, 70), Position(OnCircle(30f)));
        _harness.Session.Board.Undo();

        Assert.Equal([ellipse], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_rotation_that_would_cross_the_workspace_edge_is_not_made()
    {
        var square = Put(Boxes.Filled(49_900, 0, 98, 98));
        _harness.Session.Viewport.Show(new BoardView(-49_500, 300, 1f));
        _harness.Click(449, 349);

        _harness.Drag((449, 272), (449 + 54.4f, 349 - 54.4f));

        Assert.Equal([square], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void The_rotation_handle_shows_the_hand_and_rotating_keeps_it()
    {
        Put(Ellipse());
        _harness.Click(525, 140);

        _harness.Session.PointerMoved(Press.Mouse(525, 70));
        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);

        _harness.Session.PointerPressed(Press.Mouse(525, 70));
        _harness.Session.PointerMoved(Press.Mouse(600, 140));
        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);
    }

    private static ShapeObject Rectangle() =>
        new(ShapeKind.Rectangle, new ShapeCorners(100, 100, 300, 200), new ShapeAppearance(TestColors.Red, 4f, Fill: true));

    private static ShapeObject Ellipse() =>
        new(ShapeKind.Ellipse, new ShapeCorners(450, 100, 600, 180), new ShapeAppearance(TestColors.Red, 4f, Fill: true));

    /// <summary>A point 70 from the ellipse's middle, the given degrees clockwise from straight up, where its rotation handle starts.</summary>
    private static PointerInput OnCircle(float degrees)
    {
        var radians = degrees * MathF.PI / 180f;
        return Press.Mouse(525 + (70 * MathF.Sin(radians)), 140 - (70 * MathF.Cos(radians)));
    }

    private static (float X, float Y) Position(PointerInput input) => input.Position;

    private BoardObject Put(params BoardObject[] objects)
    {
        _harness.Session.Board.Reset(objects, TestBoards.NoAssets);
        return objects[0];
    }
}
