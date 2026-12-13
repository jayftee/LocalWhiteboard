using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// A line, arrow, multi-line or multi-arrow selected alone is not rotated: its direction is set by its ends. As one of
/// several selected objects it rotates with the rest.
/// </summary>
public sealed class LineRotationTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public static TheoryData<ShapeKind> LineKinds => [ShapeKind.Line, ShapeKind.Arrow, ShapeKind.MultiLine, ShapeKind.MultiArrow];

    public void Dispose() => _harness.Dispose();

    [Theory]
    [MemberData(nameof(LineKinds))]
    public void Selected_alone_it_has_no_rotation_handle(ShapeKind kind)
    {
        Alone(kind);
        var box = _harness.Session.Scene.SelectionBox!.Value;
        var (handleX, handleY) = box.RotateHandle(1f);

        _harness.Session.PointerMoved(Press.Mouse(handleX, handleY, PointerButtons.None));

        Assert.False(box.CanRotate);
        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);
    }

    [Theory]
    [MemberData(nameof(LineKinds))]
    public void Selected_alone_no_rotation_command_changes_it(ShapeKind kind)
    {
        var line = Alone(kind);

        foreach (var (key, modifiers) in new (Key Key, Modifiers Modifiers)[]
        {
            (Key.Left, Modifiers.Control),
            (Key.Right, Modifiers.Control | Modifiers.Shift),
            (Key.Up, Modifiers.Control),
        })
        {
            _harness.Session.KeyDown(new KeyInput(key, modifiers));
        }

        _harness.Session.Commands.RotateRight();

        Assert.Equal([line], _harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Empty(_harness.Notifier.Notices);
        Assert.False(_harness.Session.PanelState.CanRotate);
    }

    [Theory]
    [MemberData(nameof(LineKinds))]
    public void With_another_object_it_rotates_with_the_rest(ShapeKind kind)
    {
        var line = Line(kind);
        _harness.SelectOnNewBoard(line, Boxes.Filled(400, 100, 50, 50));

        _harness.Session.Commands.RotateRight();

        Assert.True(_harness.Session.Scene.SelectionBox!.Value.CanRotate);
        Assert.True(_harness.Session.PanelState.CanRotate);
        Assert.NotEqual(line.Bounds, _harness.Session.Board.Objects[0].Bounds);
    }

    private static SpanObject Line(ShapeKind kind) =>
        SpanObject.Of(kind, new ShapeCorners(100, 200, 300, 260), new ShapeAppearance(TestColors.Red, 4f, Fill: false));

    private SpanObject Alone(ShapeKind kind)
    {
        var line = Line(kind);
        _harness.SelectOnNewBoard(line);
        return line;
    }
}
