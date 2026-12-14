using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Domain.Text;
using LocalWhiteboard.Domain.Transform;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Editor.Viewing;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Viewing;

/// <summary>The scene: everything one frame of the canvas draws, which the renderer only reads.</summary>
public sealed class SceneTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _inView = Boxes.Filled(100, 100, 50, 50);
    private readonly ShapeObject _alsoInView = Boxes.Filled(700, 500, 50, 50);
    private readonly ShapeObject _outOfView = Boxes.Filled(2_000, 100, 50, 50);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_frame_shows_only_the_objects_that_touch_the_view_bottom_first()
    {
        _harness.Session.Board.Reset([_alsoInView, _outOfView, _inView], TestBoards.NoAssets);

        var scene = _harness.Session.Scene;

        Assert.Equal([_alsoInView, _inView], scene.Objects);
        Assert.Equal(3, scene.ShownCount);
    }

    [Fact]
    public void A_crowded_view_is_drawn_coarse_while_it_moves_and_in_full_detail_once_it_is_still()
    {
        var crowdedObjects = Enumerable.Range(0, 2_000).Select(index => Boxes.Filled(index % 700, index / 4, 10, 10)).ToArray();
        _harness.Session.Board.Reset(crowdedObjects, TestBoards.NoAssets);

        _harness.Session.Viewport.PanTo(1, 1);
        var moving = _harness.Session.Scene;
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(300));
        var still = _harness.Session.Scene;

        Assert.Equal(6f, moving.Detail);
        Assert.Equal(1f, still.Detail);
    }

    [Fact]
    public void A_frame_carries_the_view_and_the_board_look()
    {
        _harness.Session.Viewport.PanTo(30, -40);
        _harness.Session.ToggleDark();
        _harness.Session.SetBackground(Backgrounds.Grid);

        var scene = _harness.Session.Scene;

        Assert.Equal(new BoardView(30, -40, 1f), scene.View);
        Assert.Equal(new Bounds(-30, 40, 800, 600), scene.VisibleArea);
        Assert.True(scene.Look.Dark);
        Assert.Equal(Backgrounds.Grid, scene.Look.Background);
    }

    [Fact]
    public void A_selection_is_outlined_and_with_Select_shows_its_box_with_handles()
    {
        _harness.SelectOnNewBoard(_inView, _alsoInView);

        var scene = _harness.Session.Scene;

        Assert.Equal([_inView, _alsoInView], scene.SelectedObjects);
        Assert.Equal(SelectionBox.Of([_inView, _alsoInView]), scene.SelectionBox);
    }

    [Fact]
    public void The_outline_follows_a_selection_being_moved_before_the_release()
    {
        _harness.SelectOnNewBoard(_inView);

        _harness.Session.PointerPressed(Press.Mouse(125, 125));
        _harness.Session.PointerMoved(Press.Mouse(225, 125));

        Assert.Equal(200, _harness.Session.Scene.SelectedObjects[0].Bounds.X);
    }

    [Fact]
    public void No_handles_are_shown_while_a_text_is_being_edited()
    {
        _harness.EditOnNewBoard(Specimens.Make("note"));

        var scene = _harness.Session.Scene;

        Assert.Null(scene.SelectionBox);
        Assert.Empty(scene.Objects);
        Assert.Equal(1, scene.ShownCount);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    public void The_text_being_edited_has_no_outline_and_the_rest_of_the_selection_keeps_its_own(float angle)
    {
        var words = Words("abcd", angle);
        _harness.SelectOnNewBoard(words, _inView);
        _harness.Session.DoubleClicked(words.Middle);
        _harness.Session.TextEdit.Type("abcdefghij");

        Assert.True(_harness.Session.TextEdit.IsOpen);
        Assert.Equal([_inView], _harness.Session.Scene.SelectedObjects);
    }

    [Fact]
    public void The_outline_is_back_at_the_new_size_once_the_edit_is_committed()
    {
        _harness.EditOnNewBoard(Words("abcd"));
        _harness.Session.TextEdit.Type("abcdefghij");

        _harness.Session.TextEdit.Commit();

        Assert.Equal([new Bounds(300, 300, 110, 25)], _harness.Session.Scene.SelectedObjects.Select(outlined => outlined.Bounds));
    }

    [Fact]
    public void A_group_holding_the_edited_text_is_outlined_around_the_words_as_typed()
    {
        var words = Words("abcd");
        _harness.SelectOnNewBoard(words, _inView, _alsoInView);
        _harness.Session.Selection.Remove(_alsoInView.Id);
        _harness.Session.Commands.Group();
        _harness.Session.Selection.Add(_alsoInView.Id);
        _harness.Session.DoubleClicked(words.Middle);

        _harness.Session.TextEdit.Type("abcdefghij");

        Assert.Equal([new Bounds(100, 100, 310, 225)], _harness.Session.Scene.SelectedGroupBounds);
        Assert.Equal([new Bounds(100, 100, 310, 225)], [_harness.Session.Scene.ReferenceGroupBounds!.Value]);
        Assert.Equal([_inView.Id, _alsoInView.Id], _harness.Session.Scene.SelectedObjects.Select(outlined => outlined.Id));
    }

    [Fact]
    public void A_group_holding_a_text_that_has_been_emptied_is_outlined_around_the_rest()
    {
        var words = Words("abcd");
        _harness.SelectOnNewBoard(words, _inView);
        _harness.Session.Commands.Group();
        _harness.Session.DoubleClicked(words.Middle);

        _harness.Session.TextEdit.Type(string.Empty);

        Assert.Equal([new Bounds(100, 100, 50, 50)], _harness.Session.Scene.SelectedGroupBounds);
    }

    [Fact]
    public void Typing_redraws_the_canvas_so_that_a_group_outline_follows_the_words()
    {
        _harness.EditOnNewBoard(Words("abcd"));
        _harness.ForgetEvents();

        _harness.Session.TextEdit.Type("abcdefghij");

        Assert.Equal(1, _harness.Redraws);
    }

    [Fact]
    public void A_style_change_during_an_edit_redraws_the_canvas_so_that_a_group_outline_follows_the_words()
    {
        _harness.EditOnNewBoard(Words("abcd"));
        _harness.ForgetEvents();

        _harness.Session.PanelCommands.ToggleBold();

        Assert.Equal(1, _harness.Redraws);
    }

    [Fact]
    public void A_stroke_being_drawn_is_shown_as_the_live_object()
    {
        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(200, 150));

        var scene = _harness.Session.Scene;

        Assert.IsType<StrokeObject>(scene.LiveObject);
        Assert.Null(scene.Marquee);
        Assert.Null(scene.LassoLoop);
    }

    [Fact]
    public void A_marquee_being_dragged_out_is_shown()
    {
        _harness.Session.SetTool(SelectTool.Instance);

        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(200, 150));

        Assert.Equal(new Bounds(100, 100, 100, 50), _harness.Session.Scene.Marquee);
    }

    [Fact]
    public void A_lasso_being_drawn_is_shown()
    {
        _harness.Session.SetTool(LassoTool.Instance);

        _harness.Session.PointerPressed(Press.Mouse(100, 100));
        _harness.Session.PointerMoved(Press.Mouse(200, 150));

        Assert.Equal([(100f, 100f), (200f, 150f)], _harness.Session.Scene.LassoLoop);
    }

    [Fact]
    public void The_ruler_is_in_the_frame_only_while_it_is_on()
    {
        var off = _harness.Session.Scene;
        _harness.Session.ToggleRuler();

        var on = _harness.Session.Scene;

        Assert.Null(off.Ruler);
        Assert.Equal(new RulerPose((400f, 300f), 0f), on.Ruler);
    }

    [Fact]
    public void The_eraser_shows_its_ring_where_the_pointer_hovers_until_it_leaves_the_canvas()
    {
        _harness.Session.SetTool(EraserTool.Instance);
        _harness.ForgetEvents();

        _harness.Session.PointerMoved(Press.Mouse(300, 200, PointerButtons.None));
        var hovering = _harness.Session.Scene;
        var redrawsWhileHovering = _harness.Redraws;
        _harness.Session.PointerExited();

        Assert.Equal((300f, 200f), hovering.EraserRing);
        Assert.Equal(1, redrawsWhileHovering);
        Assert.Null(_harness.Session.Scene.EraserRing);
        Assert.Equal(2, _harness.Redraws);
    }

    [Fact]
    public void Other_tools_show_no_eraser_ring()
    {
        _harness.Session.PointerMoved(Press.Mouse(300, 200, PointerButtons.None));

        Assert.Null(_harness.Session.Scene.EraserRing);
    }

    /// <summary>A text of 20 units at (300, 300): the fake measurer makes it 10 units a character, plus 10, by 25.</summary>
    private static TextObject Words(string text, float angle = 0f) =>
        new(new TextBlock(text, 300, 300), new TextAppearance(TestColors.Red, 20), FakeTextMeasurer.Instance, null, angle);
}
