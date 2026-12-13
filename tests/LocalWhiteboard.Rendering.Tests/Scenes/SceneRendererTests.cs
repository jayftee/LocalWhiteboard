using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Persistence;
using LocalWhiteboard.Rendering.Drawing;
using LocalWhiteboard.Rendering.Objects;
using LocalWhiteboard.Rendering.Scenes;
using LocalWhiteboard.Rendering.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Tests.Scenes;

/// <summary>One frame of the canvas, drawn offscreen from a scene.</summary>
[Trait("Category", "Graphics")]
public sealed class SceneRendererTests
{
    private static readonly Color _dot = Color.FromArgb(255, 204, 204, 204);
    private static readonly ShapeObject _box = new(
        ShapeKind.Rectangle, new ShapeCorners(20, 20, 80, 60), new ShapeAppearance(TestColors.Red, 2f, Fill: true));

    public static TheoryData<string, string, float> EveryBackgroundOnEachBoardAtSeveralZooms()
    {
        var cases = new TheoryData<string, string, float>();
        foreach (var background in Backgrounds.All)
        {
            foreach (var zoom in (float[])[2f, 1f, 0.05f, 0.005f])
            {
                cases.Add(background, "light", zoom);
                cases.Add(background, "dark", zoom);
            }
        }

        return cases;
    }

    [GraphicsTheory]
    [MemberData(nameof(EveryBackgroundOnEachBoardAtSeveralZooms))]
    public void A_frame_with_every_overlay_is_drawn_on_any_background_board_and_zoom(string background, string board, float zoom)
    {
        var scene = Busy(new BoardView(100, 100, zoom), new BoardLook(background, Dark: board == "dark"));
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();

        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);
    }

    [GraphicsFact]
    public void The_frame_is_cleared_to_the_board_colour()
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();

        canvas.Draw(session => renderer.Draw(session, Plain(new BoardView(0, 0, 1f), new BoardLook(Backgrounds.None, Dark: true))), Offscreen.White);

        Assert.Equal(BoardColors.Dark, canvas.PixelAt(100, 100));
    }

    [GraphicsFact]
    public void The_dots_are_a_grid_step_apart_at_100_percent()
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();

        canvas.Draw(session => renderer.Draw(session, Plain(new BoardView(0, 0, 1f), BoardLook.Default)), Offscreen.White);

        Assert.Equal(_dot, canvas.PixelAt(40, 40));
        Assert.Equal(Offscreen.White, canvas.PixelAt(20, 20));
    }

    [GraphicsFact]
    public void Zoomed_out_the_dots_thin_out_by_doubling_until_they_are_at_least_14_pixels_apart()
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();

        canvas.Draw(session => renderer.Draw(session, Plain(new BoardView(0, 0, 0.25f), BoardLook.Default)), Offscreen.White);

        Assert.Equal(_dot, canvas.PixelAt(20, 20));
        Assert.Equal(Offscreen.White, canvas.PixelAt(10, 10));
    }

    [GraphicsFact]
    public void Beyond_the_workspace_edge_the_board_is_shaded()
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();
        var edgeInTheMiddle = new BoardView(100 - 50_000, 100 - 50_000, 1f);

        canvas.Draw(session => renderer.Draw(session, Plain(edgeInTheMiddle, new BoardLook(Backgrounds.None))), Offscreen.White);

        Assert.Equal(Offscreen.White, canvas.PixelAt(50, 50));
        Assert.Equal(Color.FromArgb(255, 207, 207, 207), canvas.PixelAt(150, 150));
    }

    [GraphicsFact]
    public void The_eraser_ring_is_drawn_14_pixels_round_the_pointer_whatever_the_zoom()
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();
        var scene = Plain(new BoardView(0, 0, 3f), new BoardLook(Backgrounds.None)) with { EraserRing = (100f, 100f) };

        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);

        Assert.NotEqual(Offscreen.White, canvas.PixelAt(114, 100));
        Assert.Equal(Offscreen.White, canvas.PixelAt(100, 100));
    }

    [GraphicsFact]
    public void Each_anchor_shown_is_a_ring_and_a_highlighted_one_is_filled()
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();
        var scene = Plain(new BoardView(0, 0, 1f), new BoardLook(Backgrounds.None)) with
        {
            Anchors = new AnchorMarks(new (float X, float Y)[] { (50f, 100f), (150f, 100f) }, new (float X, float Y)[] { (150f, 100f) }),
        };

        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);

        Assert.NotEqual(Offscreen.White, canvas.PixelAt(54, 100));
        Assert.Equal(Offscreen.White, canvas.PixelAt(50, 100));
        Assert.NotEqual(Offscreen.White, canvas.PixelAt(150, 100));
    }

    [GraphicsFact]
    public void A_selected_group_is_outlined_by_its_bounds()
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();
        var scene = Plain(new BoardView(0, 0, 1f), new BoardLook(Backgrounds.None)) with
        {
            SelectedGroupBounds = new[] { new Bounds(30.5f, 30.5f, 100, 100) },
        };

        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);

        Assert.Contains(Enumerable.Range(31, 10), down => canvas.PixelAt(30, down) != Offscreen.White);
        Assert.Equal(Offscreen.White, canvas.PixelAt(80, 80));
    }

    [GraphicsFact]
    public void A_group_as_reference_is_outlined_more_heavily_than_another_selected_group()
    {
        Assert.NotEqual(Offscreen.White, PixelJustOutsideTheGroupOutline(new Bounds(30.5f, 30.5f, 100, 100)));
        Assert.Equal(Offscreen.White, PixelJustOutsideTheGroupOutline(null));
    }

    [GraphicsFact]
    public void The_reference_is_outlined_more_heavily_than_the_rest_of_the_selection()
    {
        Assert.NotEqual(Offscreen.White, PixelJustOutsideTheOutline(reference: _box));
        Assert.Equal(Offscreen.White, PixelJustOutsideTheOutline(reference: null));
    }

    [GraphicsFact]
    public void The_object_being_edited_is_not_in_the_scene_so_only_the_shown_objects_are_drawn()
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();
        var scene = Plain(new BoardView(0, 0, 1f), new BoardLook(Backgrounds.None)) with { Objects = new BoardObject[] { _box } };

        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);

        Assert.NotEqual(Offscreen.White, canvas.PixelAt(50, 40));
    }

    [GraphicsFact]
    public void Each_frame_is_timed_when_diagnostics_are_on()
    {
        var timings = new List<FrameTiming>();
        using var renderer = new SceneRenderer(NewBoardRenderer(), timings.Add);
        using var canvas = new Offscreen();
        var scene = Plain(new BoardView(0, 0, 0.5f), BoardLook.Default) with { Objects = new BoardObject[] { _box }, ShownCount = 3 };

        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);
        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);

        Assert.Equal(2, timings.Count);
        Assert.Equal((1, 3, 0.5f), (timings[0].Drawn, timings[0].Total, timings[0].Zoom));
        Assert.True(timings[0].Milliseconds >= 0);
    }

    private static Color PixelJustOutsideTheGroupOutline(Bounds? referenceGroupBounds)
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();
        var scene = Plain(new BoardView(0, 0, 1f), new BoardLook(Backgrounds.None)) with
        {
            SelectedGroupBounds = new[] { new Bounds(30.5f, 30.5f, 100, 100) },
            ReferenceGroupBounds = referenceGroupBounds,
        };

        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);
        return canvas.PixelAt(29, 60);
    }

    private static Color PixelJustOutsideTheOutline(BoardObject? reference)
    {
        using var renderer = NewRenderer();
        using var canvas = new Offscreen();
        var scene = Plain(new BoardView(0, 0, 1f), new BoardLook(Backgrounds.None)) with
        {
            SelectedObjects = new BoardObject[] { _box },
            Reference = reference,
        };

        canvas.Draw(session => renderer.Draw(session, scene), Offscreen.White);
        return canvas.PixelAt(17, 40);
    }

    private static SceneRenderer NewRenderer() => new(NewBoardRenderer());

    private static BoardRenderer NewBoardRenderer() => new(_ => null, () => { }, NullLogger.Instance);

    private static Scene Plain(BoardView view, BoardLook look) => new()
    {
        View = view,
        VisibleArea = new Bounds(-view.PanX / view.Scale, -view.PanY / view.Scale, Offscreen.Size / view.Scale, Offscreen.Size / view.Scale),
        Look = look,
        Objects = Array.Empty<BoardObject>(),
        ShownCount = 0,
        Detail = 1f,
        SelectedObjects = Array.Empty<BoardObject>(),
        SelectionBox = null,
    };

    private static Scene Busy(BoardView view, BoardLook look)
    {
        var turned = Specimens.Make("note", 0.5f);
        BoardObject[] selectedObjects = [_box, turned];
        return Plain(view, look) with
        {
            Objects = new BoardObject[] { _box, turned, Specimens.Make("text") },
            ShownCount = 3,
            Detail = 6f,
            SelectedObjects = selectedObjects,
            SelectionBox = SelectionBox.Of(new BoardObject[] { turned }),
            LiveObject = Specimens.Make("stroke"),
            Marquee = new Bounds(10, 10, 50, 30),
            LassoLoop = new (float X, float Y)[] { (0f, 0f), (40f, 10f), (20f, 50f) },
            Ruler = new RulerPose((0f, 0f), 0.3f),
            EraserRing = (60f, 60f),
            Anchors = new AnchorMarks(new (float X, float Y)[] { (20f, 40f), (80f, 40f) }, new (float X, float Y)[] { (80f, 40f) }),
        };
    }
}
