using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Properties;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Group (Ctrl+Shift+G) and ungroup (Ctrl+Shift+U): a group is picked and acted on as one, grouping and ungrouping keep the
/// stacking order, and each is one undo step.
/// </summary>
public sealed class GroupCommandTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly ShapeObject _left = Boxes.Filled(100, 100, 50, 50);
    private readonly ShapeObject _between = Boxes.Filled(400, 400, 50, 50);
    private readonly ShapeObject _right = Boxes.Filled(300, 100, 50, 50);
    private readonly ShapeObject _apart = Boxes.Filled(600, 100, 50, 50);

    public GroupCommandTests()
    {
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Session.Board.Reset([_left, _between, _right, _apart], TestBoards.NoAssets);
    }

    private Grouping Grouping => _harness.Session.Board.Grouping;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Ctrl_Shift_G_joins_the_selected_objects_into_a_group_that_becomes_the_selection()
    {
        Pick(_right, _left);

        _harness.Session.KeyDown(new KeyInput(Key.G, Modifiers.Control | Modifiers.Shift));

        var group = Assert.Single(Grouping.Groups);
        Assert.Equal([_left.Id, _right.Id], group.MemberIds);
        Assert.Equal([group.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Grouping_and_ungrouping_leave_the_stacking_order_as_it_was()
    {
        Pick(_left, _right);

        _harness.Session.Commands.Group();
        Assert.Equal([_left, _between, _right, _apart], _harness.Session.Board.Objects);

        _harness.Session.Commands.Ungroup();
        Assert.Equal([_left, _between, _right, _apart], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Grouping_one_object_is_refused()
    {
        Pick(_left);

        _harness.Session.Commands.Group();

        Assert.Empty(Grouping.Groups);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Grouping_is_one_undo_step_and_redo_brings_the_group_back()
    {
        Pick(_left, _right);
        _harness.Session.Commands.Group();

        _harness.Session.Undo();
        Assert.Empty(Grouping.Groups);
        Assert.False(_harness.Session.Board.CanUndo);

        _harness.Session.Redo();
        Assert.Single(Grouping.Groups);
    }

    [Fact]
    public void A_click_on_any_member_selects_the_whole_group()
    {
        var group = GroupOf(_left, _right);
        _harness.Click(700, 700);

        _harness.Click(320, 120);

        Assert.Equal([group.Id], _harness.Session.Selection);
        Assert.Equal([_left, _right], _harness.Session.Scene.SelectedObjects);
    }

    [Fact]
    public void A_marquee_touching_one_member_picks_the_whole_group()
    {
        var group = GroupOf(_left, _right);
        _harness.Click(700, 700);

        _harness.Drag((90, 90), (130, 130));

        Assert.Equal([group.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Ctrl_click_on_a_member_of_a_selected_group_takes_the_whole_group_out()
    {
        GroupOf(_left, _right);
        _harness.Click(620, 120, Modifiers.Control);

        _harness.Click(120, 120, Modifiers.Control);

        Assert.Equal([_apart.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Dragging_a_member_moves_every_member_of_the_group()
    {
        GroupOf(_left, _right);

        _harness.Drag((120, 120), (120, 220));

        Assert.Equal(new Bounds(100, 200, 50, 50), _harness.Session.Board.Objects[0].Bounds);
        Assert.Equal(new Bounds(300, 200, 50, 50), _harness.Session.Board.Objects[2].Bounds);
        Assert.Equal(_between, _harness.Session.Board.Objects[1]);
    }

    [Fact]
    public void A_lasso_around_one_member_picks_the_whole_group()
    {
        var group = GroupOf(_left, _right);
        _harness.Session.SetTool(LassoTool.Instance);

        _harness.Session.PointerPressed(Press.Mouse(90, 90));
        _harness.Session.PointerMoved(Press.Mouse(160, 90));
        _harness.Session.PointerMoved(Press.Mouse(160, 160));
        _harness.Session.PointerMoved(Press.Mouse(90, 160));
        _harness.Session.PointerReleased(Press.Mouse(90, 160));

        Assert.Equal([group.Id], _harness.Session.Selection);
    }

    [Fact]
    public void A_nudge_moves_every_member()
    {
        GroupOf(_left, _right);

        _harness.Session.KeyDown(new KeyInput(Key.Right, Modifiers.Shift));

        Assert.Equal([110f, 400f, 310f, 600f], _harness.Session.Board.Objects.Select(boardObject => boardObject.Bounds.X));
    }

    [Fact]
    public void A_quarter_turn_turns_the_members_together_and_the_box_is_upright_around_them()
    {
        GroupOf(_left, _right);

        _harness.Session.Commands.RotateRight();

        Near.Box(new Bounds(200, 0, 50, 250), _harness.Session.Scene.SelectedGroupBounds[0]);
        Assert.Equal(0f, _harness.Session.Scene.SelectionBox!.Value.Angle);
    }

    [Fact]
    public void Align_is_offered_with_a_group_and_an_object_selected()
    {
        GroupOf(_left, _right);
        _harness.Click(620, 120, Modifiers.Control);

        Assert.True(_harness.Session.PanelState.CanAlign);
    }

    [Fact]
    public void A_colour_from_the_palette_recolours_every_member()
    {
        GroupOf(_left, _right);
        var blue = Palettes.Main[5];

        _harness.Session.PanelCommands.SetColor(blue);

        Assert.Equal(new Rgb?[] { blue, TestColors.Red, blue, TestColors.Red }, _harness.Session.Board.Objects.Select(boardObject => boardObject.PrimaryColor));
    }

    [Fact]
    public void Bringing_a_group_to_the_front_brings_all_its_members_keeping_their_order()
    {
        GroupOf(_left, _right);

        _harness.Session.Commands.BringToFront();

        Assert.Equal([_between, _apart, _left, _right], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Ctrl_Shift_U_ungroups_leaving_the_members_selected_in_stacking_order()
    {
        GroupOf(_right, _left);

        _harness.Session.KeyDown(new KeyInput(Key.U, Modifiers.Control | Modifiers.Shift));

        Assert.Empty(Grouping.Groups);
        Assert.Equal([_left.Id, _right.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Ungrouping_takes_away_one_level_only()
    {
        var inner = GroupOf(_left, _right);
        Pick(_left, _apart);
        _harness.Session.Commands.Group();

        _harness.Session.Commands.Ungroup();

        Assert.Equal([inner], Grouping.Groups);
        Assert.Equal([inner.Id, _apart.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Ungrouping_is_one_undo_step()
    {
        var group = GroupOf(_left, _right);

        _harness.Session.Commands.Ungroup();
        _harness.Session.Undo();

        Assert.Equal([group], Grouping.Groups);
        Assert.Equal([group.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Ungrouping_with_no_group_selected_does_nothing()
    {
        Pick(_left, _right);
        _harness.ForgetEvents();

        _harness.Session.Commands.Ungroup();

        Assert.False(_harness.Session.Board.CanUndo);
        Assert.Equal([_left.Id, _right.Id], _harness.Session.Selection);
    }

    [Fact]
    public void Ctrl_Shift_U_leaves_a_selected_text_as_it_is()
    {
        var text = Specimens.Make("text");
        _harness.Session.Board.Reset([text], TestBoards.NoAssets);
        _harness.Click(text.Bounds.Middle.X, text.Bounds.Middle.Y);

        _harness.Session.KeyDown(new KeyInput(Key.U, Modifiers.Control | Modifiers.Shift));

        Assert.Equal([text], _harness.Session.Board.Objects);
    }

    [Fact]
    public void Shift_G_toggles_snap_as_G_does()
    {
        _harness.Session.KeyDown(new KeyInput(Key.G, Modifiers.Shift));

        Assert.True(_harness.Session.SnapToGrid);
    }

    [Fact]
    public void The_panels_offer_group_with_two_or_more_items_and_ungroup_with_a_group_selected()
    {
        Pick(_left);
        Assert.False(_harness.Session.PanelState.CanGroup);
        Assert.False(_harness.Session.PanelState.CanUngroup);

        Pick(_left, _right);
        Assert.True(_harness.Session.PanelState.CanGroup);
        Assert.False(_harness.Session.PanelState.CanUngroup);

        _harness.Session.Commands.Group();
        Assert.False(_harness.Session.PanelState.CanGroup);
        Assert.True(_harness.Session.PanelState.CanUngroup);
    }

    [Fact]
    public void The_scene_outlines_a_selected_group_by_its_bounds()
    {
        GroupOf(_left, _right);

        Assert.Equal([new Bounds(100, 100, 250, 50)], _harness.Session.Scene.SelectedGroupBounds);
    }

    private Group GroupOf(params BoardObject[] boardObjects)
    {
        Pick(boardObjects);
        _harness.Session.Commands.Group();
        return Grouping.Groups[^1];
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
