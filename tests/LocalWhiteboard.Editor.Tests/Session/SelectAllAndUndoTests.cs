using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Session;

/// <summary>Ctrl+A selects everything with the Select tool, Escape clears the selection, and Ctrl+Z, Ctrl+Shift+Z and Ctrl+Y undo and redo.</summary>
public sealed class SelectAllAndUndoTests : IDisposable
{
    private readonly SessionHarness _harness = new();
    private readonly BoardObject _first = Boxes.Filled(100, 100, 50, 50);
    private readonly BoardObject _second = Boxes.Filled(300, 100, 50, 50);

    public SelectAllAndUndoTests() => _harness.Session.Board.Reset([_first, _second], TestBoards.NoAssets);

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Ctrl_A_switches_to_Select_and_selects_everything()
    {
        Assert.Same(InkTool.Pen, _harness.Session.ActiveTool);
        _harness.ForgetEvents();

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.A, Modifiers.Control)));

        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
        Assert.Equal(new[] { _first.Id, _second.Id }.Order(), _harness.Session.Selection.Order());
        Assert.True(_harness.PanelChanges > 0);
        Assert.True(_harness.Redraws > 0);
    }

    [Fact]
    public void Select_all_as_a_command_does_the_same()
    {
        _harness.Session.Commands.SelectAll();

        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
        Assert.Equal(2, _harness.Session.Selection.Count);
    }

    [Fact]
    public void Escape_clears_the_selection_and_tells_the_panels()
    {
        _harness.Session.Commands.SelectAll();
        _harness.ForgetEvents();

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.Escape)));

        Assert.Empty(_harness.Session.Selection);
        Assert.True(_harness.PanelChanges > 0);
        Assert.Same(SelectTool.Instance, _harness.Session.ActiveTool);
    }

    [Fact]
    public void Clear_selection_as_a_command_does_the_same()
    {
        _harness.Session.Commands.SelectAll();

        _harness.Session.Commands.ClearSelection();

        Assert.Empty(_harness.Session.Selection);
    }

    [Theory]
    [InlineData(Key.Z, Modifiers.Control | Modifiers.Shift)]
    [InlineData(Key.Y, Modifiers.Control)]
    public void Ctrl_Z_undoes_and_both_redo_keys_redo(Key redoKey, Modifiers redoModifiers)
    {
        _harness.Session.Commands.SelectAll();
        _harness.Session.Commands.Delete();

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.Z, Modifiers.Control)));
        Assert.Equal([_first, _second], _harness.Session.Board.Objects);

        Assert.True(_harness.Session.KeyDown(new KeyInput(redoKey, redoModifiers)));
        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void Undo_and_redo_as_commands_step_the_history()
    {
        _harness.Session.Commands.SelectAll();
        _harness.Session.Commands.Delete();

        _harness.Session.Undo();
        Assert.Equal(2, _harness.Session.Board.Objects.Count);

        _harness.Session.Redo();
        Assert.Empty(_harness.Session.Board.Objects);
    }

    [Fact]
    public void An_undo_ends_a_run_of_nudges_so_the_next_run_is_its_own_step()
    {
        _harness.Session.Selection.Add(_first.Id);
        _harness.Session.KeyDown(new KeyInput(Key.Right));
        _harness.Session.KeyDown(new KeyInput(Key.Z, Modifiers.Control));

        _harness.Session.KeyDown(new KeyInput(Key.Right));
        _harness.Session.KeyDown(new KeyInput(Key.Right));
        Assert.Equal(new Bounds(102, 100, 50, 50), _harness.Session.Board.Objects[0].Bounds);

        _harness.Session.KeyDown(new KeyInput(Key.Z, Modifiers.Control));
        Assert.Equal([_first, _second], _harness.Session.Board.Objects);
    }

    [Fact]
    public void A_redo_ends_a_run_of_nudges_too()
    {
        _harness.Session.Selection.Add(_first.Id);
        _harness.Session.KeyDown(new KeyInput(Key.Right));
        _harness.Session.KeyDown(new KeyInput(Key.Z, Modifiers.Control));
        _harness.Session.KeyDown(new KeyInput(Key.Y, Modifiers.Control));

        _harness.Session.KeyDown(new KeyInput(Key.Down));
        Assert.Equal(new Bounds(101, 101, 50, 50), _harness.Session.Board.Objects[0].Bounds);

        _harness.Session.KeyDown(new KeyInput(Key.Z, Modifiers.Control));
        Assert.Equal(new Bounds(101, 100, 50, 50), _harness.Session.Board.Objects[0].Bounds);
    }
}
