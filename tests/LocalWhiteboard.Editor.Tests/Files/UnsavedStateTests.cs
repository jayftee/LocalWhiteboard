using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Tests.Files;

/// <summary>
/// The board is dirty once its objects or its look change, and the title says so with a dot. The view is saved with the
/// board but moving it is not a change. "Unsaved work", which New, Open and closing ask about, is a dirty board with
/// something on it.
/// </summary>
public sealed class UnsavedStateTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    private DocumentSession Document => _harness.Session.Document;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void A_new_session_is_an_untitled_board_with_nothing_unsaved()
    {
        Assert.False(Document.IsDirty);
        Assert.False(Document.HasUnsavedWork);
        Assert.Null(Document.FilePath);
        Assert.Equal("Untitled — Local Whiteboard", _harness.Session.PanelState.Title);
    }

    [Fact]
    public void A_change_to_the_objects_makes_the_board_dirty_and_puts_a_dot_in_the_title()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Assert.True(Document.HasUnsavedWork);
        Assert.Equal("• Untitled — Local Whiteboard", _harness.Session.PanelState.Title);
    }

    [Fact]
    public void A_dirty_but_empty_board_has_no_unsaved_work()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Session.Undo();

        Assert.True(Document.IsDirty);
        Assert.False(Document.HasUnsavedWork);
    }

    [Fact]
    public void Moving_the_view_is_not_a_change_to_the_board()
    {
        _harness.Session.Viewport.ZoomIn();

        Assert.False(Document.IsDirty);
    }

    [Fact]
    public void Snap_from_the_G_key_is_part_of_the_look_and_makes_the_board_dirty()
    {
        _harness.Session.KeyDown(new KeyInput(Key.G));

        Assert.True(_harness.Session.Look.Snap);
        Assert.True(_harness.Session.SnapToGrid);
        Assert.True(Document.IsDirty);
    }

    [Fact]
    public void The_dark_board_turns_on_and_off_makes_the_board_dirty_and_shows_in_the_panels()
    {
        var states = new List<bool>();
        _harness.Session.PanelStateChanged += (_, changed) => states.Add(changed.State.DarkChecked);

        _harness.Session.ToggleDark();
        _harness.Session.ToggleDark();

        Assert.Equal([true, false], states);
        Assert.True(Document.IsDirty);
    }

    [Theory]
    [InlineData(Backgrounds.Grid, "grid")]
    [InlineData(Backgrounds.Lines, "lines")]
    [InlineData(Backgrounds.None, "none")]
    [InlineData("stripes", "dots")]
    public void A_background_is_chosen_by_its_file_name_and_a_name_that_is_not_one_gives_dots(string chosen, string shown)
    {
        _harness.Session.SetBackground(chosen);

        Assert.Equal(shown, _harness.Session.PanelState.Background);
        Assert.Equal(shown, _harness.Session.Look.Background);
        Assert.True(Document.IsDirty);
    }

    [Fact]
    public void The_title_changes_in_the_one_panel_event_of_the_change_that_made_the_board_dirty()
    {
        var titles = new List<string>();
        _harness.Session.PanelStateChanged += (_, changed) => titles.Add(changed.State.Title);

        _harness.Session.ToggleSnap();

        Assert.Equal(["• Untitled — Local Whiteboard"], titles);
    }

    [Fact]
    public void Text_still_being_typed_is_committed_by_a_file_action_and_counts_as_unsaved_work()
    {
        _harness.Session.SetTool(TextTool.Instance);
        _harness.Click(100, 100);
        _harness.Session.TextEdit.Type("typed");

        Assert.False(Document.CanCloseWithoutAsking());

        Assert.Single(_harness.Session.Board.Objects);
        Assert.False(_harness.Session.TextEdit.IsOpen);
    }

    [Fact]
    public void A_picture_copied_from_the_dark_board_is_drawn_dark()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Session.ToggleDark();

        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control | Modifiers.Shift));

        Assert.True(Assert.Single(_harness.PictureRenderer.Requests).DarkBoard);
    }

    [Fact]
    public void A_board_on_the_light_board_is_drawn_light()
    {
        _harness.Session.Board.Reset([Boxes.Filled(0, 0, 10, 10)], TestBoards.NoAssets);

        _harness.Session.KeyDown(new KeyInput(Key.C, Modifiers.Control | Modifiers.Shift));

        Assert.False(Assert.Single(_harness.PictureRenderer.Requests).DarkBoard);
        Assert.Equal(NoticeSeverity.Informational, Assert.Single(_harness.Notifier.Notices).Severity);
    }
}
