using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// The cursor of the Select tool follows what the pointer is over: the selection, its handles and its rotation handle. The
/// numbers are the ones in the UI drivers Run-Cursors.ps1 and Run-Cursors2.ps1: a rectangle whose box is 204 × 104
/// about (200, 150).
/// </summary>
public sealed class SelectCursorTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public SelectCursorTests()
    {
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([Rectangle(), Ellipse()], TestBoards.NoAssets);
    }

    public static TheoryData<float, Handle, CursorKind> HandleCursors => new()
    {
        { 0f, Handle.TopLeft, CursorKind.ResizeNorthwestSoutheast },
        { 0f, Handle.Top, CursorKind.ResizeNorthSouth },
        { 0f, Handle.TopRight, CursorKind.ResizeNortheastSouthwest },
        { 0f, Handle.Right, CursorKind.ResizeWestEast },
        { 0f, Handle.BottomRight, CursorKind.ResizeNorthwestSoutheast },
        { 0f, Handle.Bottom, CursorKind.ResizeNorthSouth },
        { 0f, Handle.BottomLeft, CursorKind.ResizeNortheastSouthwest },
        { 0f, Handle.Left, CursorKind.ResizeWestEast },
        { 45f, Handle.TopLeft, CursorKind.ResizeNorthSouth },
        { 45f, Handle.Top, CursorKind.ResizeNortheastSouthwest },
        { 45f, Handle.TopRight, CursorKind.ResizeWestEast },
        { 45f, Handle.Right, CursorKind.ResizeNorthwestSoutheast },
        { 45f, Handle.BottomRight, CursorKind.ResizeNorthSouth },
        { 45f, Handle.Bottom, CursorKind.ResizeNortheastSouthwest },
        { 45f, Handle.BottomLeft, CursorKind.ResizeWestEast },
        { 45f, Handle.Left, CursorKind.ResizeNorthwestSoutheast },
        { 135f, Handle.TopLeft, CursorKind.ResizeWestEast },
        { 135f, Handle.Top, CursorKind.ResizeNorthwestSoutheast },
        { 135f, Handle.TopRight, CursorKind.ResizeNorthSouth },
        { 135f, Handle.Right, CursorKind.ResizeNortheastSouthwest },
    };

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Over_an_unselected_object_or_empty_board_it_is_the_arrow_and_over_the_selection_the_move_cursor()
    {
        Hover(525, 140);
        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);

        _harness.Click(200, 150);
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);

        Hover(700, 450);
        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);
    }

    [Theory]
    [MemberData(nameof(HandleCursors))]
    public void Each_handle_shows_the_resize_cursor_of_its_direction_on_the_screen(float degrees, Handle handle, CursorKind expected)
    {
        var angle = degrees * MathF.PI / 180f;
        Rotate(angle);
        _harness.Click(200, 150);

        var fraction = HandleLayout.Fractions(handle);
        Hover(Rotated(200 + ((fraction.X - 0.5f) * 204), 150 + ((fraction.Y - 0.5f) * 104), angle));

        Assert.Equal(expected, _harness.Session.Cursor);
    }

    [Fact]
    public void The_rotation_handle_shows_the_hand_where_it_is_on_a_rotated_box()
    {
        var angle = MathF.PI / 4;
        Rotate(angle);
        _harness.Click(200, 150);

        Hover(Rotated(200, 150 - 52 - 28, angle));
        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);

        Hover(200, 150 - 52 - 28);
        Assert.NotEqual(CursorKind.Hand, _harness.Session.Cursor);
    }

    [Fact]
    public void A_rotated_object_shows_the_move_cursor_over_its_own_outline_and_not_over_the_corner_it_left()
    {
        Rotate(MathF.PI / 4);
        _harness.Click(200, 150);

        Hover(200 + (0.7071f * 80), 150 + (0.7071f * 80));
        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);

        Hover(295, 105);
        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);
    }

    [Fact]
    public void Space_held_over_a_handle_shows_the_hand()
    {
        _harness.Click(200, 150);
        Hover(302, 150);

        _harness.Session.KeyDown(new KeyInput(Key.Space));

        Assert.Equal(CursorKind.Hand, _harness.Session.Cursor);
    }

    [Fact]
    public void Other_tools_ignore_the_selection_and_its_handles()
    {
        _harness.Click(200, 150);
        _harness.Session.SetTool(LassoTool.Instance);
        _harness.Session.Selection.Add(_harness.Session.Board.Objects[0].Id);

        Hover(302, 150);

        Assert.Equal(CursorKind.Cross, _harness.Session.Cursor);
    }

    [Fact]
    public void Selecting_the_object_under_a_still_pointer_changes_the_cursor_and_says_so()
    {
        Hover(200, 150);
        _harness.ForgetEvents();

        _harness.Session.PointerPressed(Press.Mouse(200, 150));

        Assert.Equal(CursorKind.Move, _harness.Session.Cursor);
        Assert.Equal(1, _harness.CursorChanges);
    }

    [Fact]
    public void Once_the_pointer_has_left_the_canvas_what_it_was_over_no_longer_counts()
    {
        _harness.Click(200, 150);
        _harness.Session.PointerExited();

        _harness.Session.KeyDown(new KeyInput(Key.Space));
        _harness.Session.KeyUp(new KeyInput(Key.Space));

        Assert.Equal(CursorKind.Arrow, _harness.Session.Cursor);
    }

    private static ShapeObject Rectangle() =>
        new(ShapeKind.Rectangle, new ShapeCorners(100, 100, 300, 200), new ShapeAppearance(TestColors.Red, 4f, Fill: true));

    private static ShapeObject Ellipse() =>
        new(ShapeKind.Ellipse, new ShapeCorners(450, 100, 600, 180), new ShapeAppearance(TestColors.Red, 4f, Fill: true));

    private static (float X, float Y) Rotated(float across, float down, float angle) => GeometryMath.Rotate((across, down), (200, 150), angle);

    private void Rotate(float angle)
    {
        var rectangle = Rectangle();
        _harness.Session.Board.Reset([rectangle.Rotated(rectangle.Middle, angle), Ellipse()], TestBoards.NoAssets);
    }

    private void Hover((float X, float Y) point) => Hover(point.X, point.Y);

    private void Hover(float across, float down) => _harness.Session.PointerMoved(Press.Mouse(across, down, PointerButtons.None));
}
