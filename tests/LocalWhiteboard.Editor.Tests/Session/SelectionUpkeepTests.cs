using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>
/// Keeping the selection right: switching to a tool other than Select or Lasso clears it, and ids no longer on the board
/// are dropped.
/// </summary>
public sealed class SelectionUpkeepTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public SelectionUpkeepTests()
    {
        _harness.Session.Board.Reset([Boxes.Filled(100, 100, 50, 50), Boxes.Filled(300, 100, 50, 50)], TestBoards.NoAssets);
        _harness.Session.SetTool(SelectTool.Instance);
        _harness.Click(120, 120);
        _harness.Click(320, 120, Modifiers.Shift);
    }

    public static TheoryData<ITool> ToolsThatClearTheSelection =>
        [PanTool.Instance, InkTool.Pen, InkTool.Pencil, InkTool.Highlighter, EraserTool.Instance, ShapeTool.Instance];

    public void Dispose() => _harness.Dispose();

    [Theory]
    [MemberData(nameof(ToolsThatClearTheSelection))]
    public void Changing_to_a_tool_other_than_Select_or_Lasso_clears_the_selection(ITool tool)
    {
        _harness.Session.SetTool(tool);

        Assert.Empty(_harness.Session.Selection);
    }

    [Fact]
    public void Choosing_Lasso_keeps_the_selection_so_a_lasso_can_add_to_it()
    {
        _harness.Session.SetTool(LassoTool.Instance);

        Assert.Equal(2, _harness.Session.Selection.Count);
    }

    [Fact]
    public void Choosing_Select_again_keeps_the_selection()
    {
        _harness.Session.SetTool(SelectTool.Instance);

        Assert.Equal(2, _harness.Session.Selection.Count);
    }

    [Fact]
    public void V_chooses_Select_and_Q_chooses_Lasso()
    {
        _harness.Session.KeyDown(new KeyInput(Key.Q));
        Assert.Same(LassoTool.Instance, _harness.Session.ActiveTool);

        _harness.Session.KeyDown(new KeyInput(Key.V));
        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void An_object_taken_off_the_board_leaves_the_selection()
    {
        var kept = _harness.Session.Board.Objects[1];

        _harness.Session.Board.Commit([kept]);

        Assert.Equal([kept.Id], _harness.Session.Selection);
    }

    [Fact]
    public void An_undo_that_takes_objects_away_drops_them_from_the_selection()
    {
        var added = Boxes.Filled(500, 100, 50, 50);
        _harness.Session.Board.Add(added);
        _harness.Click(520, 120, Modifiers.Shift);

        _harness.Session.Board.Undo();

        Assert.Equal(2, _harness.Session.Selection.Count);
        Assert.DoesNotContain(added.Id, _harness.Session.Selection);
    }

    [Fact]
    public void A_moved_object_keeps_its_id_so_it_stays_selected_after_the_move_and_its_undo()
    {
        _harness.Session.PointerPressed(Press.Mouse(120, 120));
        _harness.Session.PointerMoved(Press.Mouse(130, 130));
        _harness.Session.PointerReleased(Press.Mouse(130, 130));

        _harness.Session.Board.Undo();

        Assert.Equal(2, _harness.Session.Selection.Count);
    }
}
