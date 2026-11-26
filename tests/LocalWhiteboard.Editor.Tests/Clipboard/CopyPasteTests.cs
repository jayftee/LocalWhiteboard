using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Clipboard;

/// <summary>
/// Ctrl+C keeps the selected objects inside the app and puts a marker text on the system clipboard, so a later Ctrl+V knows
/// the objects are still the latest thing copied. Each paste lands 24 units further down and right than the last.
/// </summary>
public sealed class CopyPasteTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Ctrl_C_puts_the_marker_text_on_the_clipboard_and_leaves_the_board_alone()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control)));

        Assert.Equal(["__local_whiteboard_objects__"], _harness.Clipboard.TextsSet);
        Assert.Single(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void Ctrl_V_pastes_new_copies_24_units_down_and_right_and_selects_only_them_as_one_undo_step()
    {
        var original = _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10), Boxes.Filled(50, 0, 10, 10));
        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));

        Paste();

        var objects = _harness.Session.Board.Objects;
        Assert.Equal(4, objects.Count);
        Assert.Equal(new Bounds(24, 24, 10, 10), objects[2].Frame);
        Assert.Equal(new Bounds(74, 24, 10, 10), objects[3].Frame);
        Assert.DoesNotContain(objects[2].Id, original.Select(boardObject => boardObject.Id));
        Assert.Equal(new[] { objects[2].Id, objects[3].Id }.Order(), _harness.Session.Selection.Order());
        _harness.Session.Board.Undo();
        Assert.Equal(2, _harness.Session.Board.Objects.Count);
    }

    [Fact]
    public void Each_paste_lands_24_units_further_on_than_the_last()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));
        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));

        Paste();
        Paste();

        Assert.Equal(new Bounds(48, 48, 10, 10), _harness.Session.Board.Objects[^1].Frame);
        Assert.NotEqual(_harness.Session.Board.Objects[1].Id, _harness.Session.Board.Objects[2].Id);
    }

    [Fact]
    public void Ctrl_X_copies_then_deletes_the_selection_and_Ctrl_V_brings_a_copy_back()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));

        _harness.Session.KeyDown(new KeyInput(Key.X, Modifiers.Control));
        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Equal(["__local_whiteboard_objects__"], _harness.Clipboard.TextsSet);

        Paste();
        Assert.Equal(new Bounds(24, 24, 10, 10), Assert.Single(_harness.Session.Board.Objects).Frame);
    }

    [Fact]
    public void Copying_with_nothing_selected_empties_what_the_app_holds_and_leaves_the_clipboard_alone()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));
        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));
        _harness.Session.Selection.Clear();

        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));
        Paste();

        Assert.Single(_harness.Clipboard.TextsSet);
        Assert.Single(_harness.Session.Board.Objects);
    }

    [Fact]
    public void A_clipboard_held_by_another_app_does_not_stop_the_copy_inside_the_app()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));
        _harness.Clipboard.SetTextFailure = new InvalidOperationException("locked");

        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));
        _harness.Clipboard.Content = ClipboardContent.Empty;
        Paste();

        Assert.Equal(2, _harness.Session.Board.Objects.Count);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void With_nothing_copied_in_the_app_the_marker_pastes_nothing()
    {
        _harness.Clipboard.Content = new ClipboardContent { Text = "__local_whiteboard_objects__" };

        Paste();

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.Board.CanUndo);
    }

    [Fact]
    public void A_paste_that_would_reach_past_the_workspace_edge_is_refused_with_a_notice()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(49_970, 0, 10, 10));
        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));

        Paste();

        Assert.Single(_harness.Session.Board.Objects);
        Assert.Single(_harness.Notifier.Notices);
    }

    [Fact]
    public void Pasting_switches_nothing_but_the_selection_even_with_another_tool()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));
        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control));
        _harness.Session.SetTool(InkTool.Pen);

        Paste();

        Assert.Same(InkTool.Pen, _harness.Session.ActiveTool);
        Assert.Single(_harness.Session.Selection);
    }

    private void Paste() => Assert.True(_harness.Session.KeyDown(new KeyInput(Key.V, Modifiers.Control)));
}
