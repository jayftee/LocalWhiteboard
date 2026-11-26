using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Cursor;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Cursor;

/// <summary>Which mouse cursor goes with each tool, drag and place the pointer can be over.</summary>
public sealed class CursorRulesTests
{
    private const float RightAngle = MathF.PI / 2;

    private static readonly Dictionary<string, ITool> _tools = new()
    {
        ["Select"] = SelectTool.Instance,
        ["Lasso"] = LassoTool.Instance,
        ["Hand"] = PanTool.Instance,
        ["Pen"] = InkTool.Pen,
        ["Pencil"] = InkTool.Pencil,
        ["Highlighter"] = InkTool.Highlighter,
        ["Eraser"] = EraserTool.Instance,
        ["Shape"] = ShapeTool.Instance,
        ["Text"] = TextTool.Instance,
        ["Note"] = NoteTool.Instance,
        ["Image"] = ImageTool.Instance,
    };

    [Theory]
    [InlineData("Select", CursorKind.Arrow)]
    [InlineData("Hand", CursorKind.Hand)]
    [InlineData("Lasso", CursorKind.Cross)]
    [InlineData("Pen", CursorKind.Cross)]
    [InlineData("Pencil", CursorKind.Cross)]
    [InlineData("Highlighter", CursorKind.Cross)]
    [InlineData("Eraser", CursorKind.Cross)]
    [InlineData("Shape", CursorKind.Cross)]
    [InlineData("Text", CursorKind.IBeam)]
    [InlineData("Note", CursorKind.Cross)]
    [InlineData("Image", CursorKind.Cross)]
    public void Each_tool_has_its_own_cursor_when_the_pointer_is_idle(string tool, CursorKind expected)
    {
        Assert.Equal(expected, Choose(tool));
    }

    [Fact]
    public void Every_tool_has_a_cursor()
    {
        foreach (var tool in _tools.Keys)
        {
            Assert.True(Enum.IsDefined(Choose(tool)));
        }
    }

    [Fact]
    public void The_select_tool_shows_the_plain_arrow_over_empty_board()
    {
        Assert.Equal(CursorKind.Arrow, Choose("Select"));
    }

    [Fact]
    public void Over_a_selected_object_it_shows_the_move_cursor()
    {
        Assert.Equal(CursorKind.Move, Choose("Select", over: PointerOver.Selection));
    }

    [Fact]
    public void Over_the_round_rotation_handle_it_shows_the_hand()
    {
        Assert.Equal(CursorKind.Hand, Choose("Select", over: PointerOver.RotateHandle));
    }

    [Fact]
    public void Over_a_resize_handle_it_shows_that_handles_resize_cursor_even_though_the_pointer_is_also_over_the_object()
    {
        Assert.Equal(CursorKind.ResizeNorthwestSoutheast, Choose("Select", handle: Handle.BottomRight, over: PointerOver.Selection));
    }

    [Fact]
    public void A_handle_wins_over_the_object_and_the_rotation_handle_wins_over_both_as_when_pressing()
    {
        Assert.Equal(CursorKind.Hand, Choose("Select", handle: Handle.Top, over: PointerOver.RotateHandle | PointerOver.Selection));
    }

    [Theory]
    [InlineData("Pen")]
    [InlineData("Eraser")]
    [InlineData("Text")]
    public void Other_tools_ignore_the_selection_and_its_handles(string tool)
    {
        var plain = Choose(tool);

        Assert.Equal(plain, Choose(tool, handle: Handle.Left, over: PointerOver.RotateHandle | PointerOver.Selection));
    }

    [Theory]
    [InlineData(CursorDrag.Pan, CursorKind.Move)]
    [InlineData(CursorDrag.Move, CursorKind.Move)]
    [InlineData(CursorDrag.Rotate, CursorKind.Hand)]
    [InlineData(CursorDrag.Marquee, CursorKind.Arrow)]
    public void While_dragging_the_cursor_shows_what_is_happening(CursorDrag drag, CursorKind expected)
    {
        Assert.Equal(expected, Choose("Select", drag));
    }

    [Theory]
    [InlineData("Pen", CursorKind.Cross)]
    [InlineData("Shape", CursorKind.Cross)]
    [InlineData("Lasso", CursorKind.Cross)]
    [InlineData("Eraser", CursorKind.Cross)]
    [InlineData("Text", CursorKind.IBeam)]
    public void While_drawing_or_placing_the_tools_own_cursor_stays(string tool, CursorKind expected)
    {
        Assert.Equal(expected, Choose(tool, CursorDrag.Tool));
    }

    [Fact]
    public void While_resizing_the_cursor_is_the_one_for_the_handle_being_dragged_whatever_is_under_the_pointer_now()
    {
        Assert.Equal(CursorKind.ResizeNorthSouth, Choose("Select", CursorDrag.Resize, Handle.Bottom, over: PointerOver.Selection));
        Assert.Equal(CursorKind.ResizeNortheastSouthwest, Choose("Select", CursorDrag.Resize, Handle.TopRight));
    }

    [Fact]
    public void Resizing_with_no_handle_known_falls_back_to_the_arrow()
    {
        Assert.Equal(CursorKind.Arrow, Choose("Select", CursorDrag.Resize));
    }

    [Fact]
    public void Panning_beats_the_tool_so_a_pen_being_panned_with_the_middle_button_shows_the_move_cursor()
    {
        Assert.Equal(CursorKind.Move, Choose("Pen", CursorDrag.Pan));
    }

    [Theory]
    [InlineData(PointerOver.None)]
    [InlineData(PointerOver.Selection)]
    [InlineData(PointerOver.RotateHandle)]
    [InlineData(PointerOver.Selection | PointerOver.RotateHandle)]
    public void The_hand_is_shown_wherever_the_pointer_is_not_dragging_even_over_a_selection(PointerOver over)
    {
        Assert.Equal(CursorKind.Hand, Choose("Hand", handle: Handle.Right, over: over));
    }

    [Fact]
    public void The_hand_tool_ignores_the_ruler_as_pressing_does()
    {
        Assert.Equal(CursorKind.Hand, Choose("Hand", ruler: RulerPart.Body));
    }

    [Fact]
    public void Over_the_rulers_body_the_move_cursor_and_over_its_rotation_handle_the_hand()
    {
        Assert.Equal(CursorKind.Move, Choose("Select", ruler: RulerPart.Body));
        Assert.Equal(CursorKind.Hand, Choose("Select", ruler: RulerPart.RotateHandle));
    }

    [Theory]
    [InlineData("Pen")]
    [InlineData("Shape")]
    [InlineData("Select")]
    [InlineData("Text")]
    public void The_ruler_claims_the_press_first_so_it_decides_the_cursor_over_it_whatever_the_tool(string tool)
    {
        Assert.Equal(CursorKind.Move, Choose(tool, ruler: RulerPart.Body, over: PointerOver.Selection));
        Assert.Equal(CursorKind.Hand, Choose(tool, ruler: RulerPart.RotateHandle, handle: Handle.Right));
    }

    [Theory]
    [InlineData(CursorDrag.Move)]
    [InlineData(CursorDrag.Rotate)]
    public void Moving_or_rotating_the_ruler_shows_the_same_cursors_as_moving_or_rotating_a_selection(CursorDrag drag)
    {
        Assert.Equal(Choose("Select", drag), Choose("Pen", drag));
    }

    [Theory]
    [InlineData(Handle.TopLeft, CursorKind.ResizeNorthwestSoutheast)]
    [InlineData(Handle.BottomRight, CursorKind.ResizeNorthwestSoutheast)]
    [InlineData(Handle.TopRight, CursorKind.ResizeNortheastSouthwest)]
    [InlineData(Handle.BottomLeft, CursorKind.ResizeNortheastSouthwest)]
    [InlineData(Handle.Top, CursorKind.ResizeNorthSouth)]
    [InlineData(Handle.Bottom, CursorKind.ResizeNorthSouth)]
    [InlineData(Handle.Left, CursorKind.ResizeWestEast)]
    [InlineData(Handle.Right, CursorKind.ResizeWestEast)]
    public void On_an_upright_box_corners_resize_along_their_diagonal_and_sides_across_themselves(Handle handle, CursorKind expected)
    {
        Assert.Equal(expected, CursorRules.ForHandle(handle, 0f));
    }

    [Theory]
    [InlineData(Handle.Right, 45f, CursorKind.ResizeNorthwestSoutheast)]
    [InlineData(Handle.Left, 45f, CursorKind.ResizeNorthwestSoutheast)]
    [InlineData(Handle.Bottom, 45f, CursorKind.ResizeNortheastSouthwest)]
    [InlineData(Handle.Top, 45f, CursorKind.ResizeNortheastSouthwest)]
    [InlineData(Handle.TopLeft, 45f, CursorKind.ResizeNorthSouth)]
    [InlineData(Handle.BottomRight, 45f, CursorKind.ResizeNorthSouth)]
    [InlineData(Handle.TopRight, 45f, CursorKind.ResizeWestEast)]
    [InlineData(Handle.BottomLeft, 45f, CursorKind.ResizeWestEast)]
    [InlineData(Handle.Right, 90f, CursorKind.ResizeNorthSouth)]
    [InlineData(Handle.Top, 90f, CursorKind.ResizeWestEast)]
    [InlineData(Handle.BottomRight, 90f, CursorKind.ResizeNortheastSouthwest)]
    [InlineData(Handle.TopRight, 90f, CursorKind.ResizeNorthwestSoutheast)]
    [InlineData(Handle.Right, -45f, CursorKind.ResizeNortheastSouthwest)]
    [InlineData(Handle.BottomRight, -45f, CursorKind.ResizeWestEast)]
    [InlineData(Handle.TopLeft, 180f, CursorKind.ResizeNorthwestSoutheast)]
    [InlineData(Handle.Left, -180f, CursorKind.ResizeWestEast)]
    [InlineData(Handle.Top, 360f, CursorKind.ResizeNorthSouth)]
    public void On_a_rotated_box_the_cursor_follows_the_handles_direction_on_the_screen(Handle handle, float degrees, CursorKind expected)
    {
        Assert.Equal(expected, CursorRules.ForHandle(handle, Degrees(degrees)));
    }

    [Theory]
    [InlineData(20f, CursorKind.ResizeWestEast)]
    [InlineData(25f, CursorKind.ResizeNorthwestSoutheast)]
    [InlineData(65f, CursorKind.ResizeNorthwestSoutheast)]
    [InlineData(70f, CursorKind.ResizeNorthSouth)]
    [InlineData(-20f, CursorKind.ResizeWestEast)]
    [InlineData(-25f, CursorKind.ResizeNortheastSouthwest)]
    public void The_direction_is_snapped_to_the_nearest_of_the_four_arrows(float degrees, CursorKind expected)
    {
        Assert.Equal(expected, CursorRules.ForHandle(Handle.Right, Degrees(degrees)));
    }

    [Fact]
    public void Opposite_handles_always_show_the_same_cursor_at_every_angle()
    {
        var opposites = new (Handle, Handle)[]
        {
            (Handle.TopLeft, Handle.BottomRight), (Handle.TopRight, Handle.BottomLeft), (Handle.Top, Handle.Bottom), (Handle.Left, Handle.Right),
        };

        for (var degrees = -400; degrees <= 400; degrees++)
        {
            foreach (var (first, second) in opposites)
            {
                Assert.Equal(CursorRules.ForHandle(first, Degrees(degrees)), CursorRules.ForHandle(second, Degrees(degrees)));
            }
        }
    }

    [Fact]
    public void Rotating_by_180_degrees_never_changes_the_cursor_because_a_line_has_no_front()
    {
        foreach (var handle in HandleLayout.All)
        {
            for (var degrees = -200; degrees <= 200; degrees += 3)
            {
                Assert.Equal(CursorRules.ForHandle(handle, Degrees(degrees)), CursorRules.ForHandle(handle, Degrees(degrees + 180)));
            }
        }
    }

    [Fact]
    public void Rotating_a_box_90_degrees_swaps_the_sides_and_the_diagonals()
    {
        foreach (var degrees in new[] { 0f, 10f, 30f, 60f, 100f, 170f })
        {
            var sidesNow = CursorRules.ForHandle(Handle.Right, Degrees(degrees));
            var sidesAfter = CursorRules.ForHandle(Handle.Right, Degrees(degrees) + RightAngle);
            Assert.NotEqual(sidesNow, sidesAfter);
            Assert.Equal(CursorRules.ForHandle(Handle.Top, Degrees(degrees)), sidesAfter);
        }
    }

    private static float Degrees(float degrees) => degrees * MathF.PI / 180f;

    private static CursorKind Choose(
        string tool,
        CursorDrag drag = CursorDrag.None,
        Handle? handle = null,
        PointerOver over = PointerOver.None,
        RulerPart ruler = RulerPart.None) =>
        CursorRules.Choose(new CursorSituation(_tools[tool], drag, handle is { } which ? new HandleOnBox(which) : null, over, ruler));
}
