using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Input;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Files;

/// <summary>
/// Save writes the board to its file, asking where first when it has none; Save as always asks. The picker starts next to
/// the current file, else in My Whiteboards, and a cancelled picker means not saved. The file is written on the worker from
/// a snapshot taken when Save was chosen. Export PNG draws the whole board, at most 8,000 px on a side.
/// </summary>
public sealed class SaveAndExportTests : IDisposable
{
    private readonly SessionHarness _harness = new();

    private DocumentSession Document => _harness.Session.Document;

    private FakeFileDialogs Pickers => _harness.FileDialogs;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Ctrl_S_on_an_untitled_board_asks_where_starting_in_My_Whiteboards_which_it_creates()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.S, Modifiers.Control)));

        var choice = Assert.Single(Pickers.SaveChoices);
        Assert.Equal(new SaveFileChoice(_harness.Folders.DataFolders.MyWhiteboardsFolder, "board", ".localwhiteboard", "Local Whiteboard"), choice);
        Assert.True(Directory.Exists(_harness.Folders.DataFolders.MyWhiteboardsFolder));
    }

    [Fact]
    public async Task A_cancelled_save_picker_means_not_saved()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Assert.False(await Document.SaveAsync());
        Assert.True(Document.HasUnsavedWork);
        Assert.Null(Document.FilePath);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public async Task A_board_saved_to_the_picked_file_becomes_that_file_and_is_clean()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        var path = PickSavePath("Plan.localwhiteboard");

        Assert.True(await Document.SaveAsync());

        Assert.Equal(path, Document.FilePath);
        Assert.False(Document.IsDirty);
        Assert.Equal("Plan.localwhiteboard — Local Whiteboard", _harness.Session.PanelState.Title);
        Assert.Equal([("Saved Plan.localwhiteboard", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public async Task The_saved_file_holds_the_objects_view_and_look_but_no_autosave_fields()
    {
        var shape = Boxes.Filled(0, 0, 10, 10);
        _harness.Session.Board.Add(shape);
        _harness.Session.ToggleDark();
        _harness.Session.SetBackground(Backgrounds.Grid);
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);
        var path = PickSavePath("Plan.localwhiteboard");

        Assert.True(await Document.SaveAsync());

        var saved = TestFolders.Read(path);
        Assert.Equal(shape.Frame, Assert.Single(saved.Objects).Frame);
        Assert.Equal(new BoardLook(Backgrounds.Grid, Dark: true), saved.Look);
        Assert.Equal(_harness.Session.Viewport.View, saved.View);
        Assert.Null(saved.SourceFile);
        Assert.Null(saved.Unsaved);
    }

    [Fact]
    public async Task Ctrl_S_on_a_board_with_a_file_saves_to_it_without_asking()
    {
        var path = await SaveAsAsync("Plan.localwhiteboard");
        _harness.Session.Board.Add(Boxes.Filled(50, 50, 10, 10));

        Assert.True(await Document.SaveAsync());

        Assert.Single(Pickers.SaveChoices);
        Assert.Equal(2, TestFolders.Read(path).Objects.Count);
    }

    [Fact]
    public async Task Ctrl_Shift_S_always_asks_starting_next_to_the_current_file_with_its_name()
    {
        var path = await SaveAsAsync("Plan.localwhiteboard");
        var copy = PickSavePath("Copy.localwhiteboard");

        Assert.True(_harness.Session.KeyDown(new KeyInput(Key.S, Modifiers.Control | Modifiers.Shift)));

        Assert.Equal(new SaveFileChoice(Path.GetDirectoryName(path)!, "Plan", ".localwhiteboard", "Local Whiteboard"), Pickers.SaveChoices[^1]);
        Assert.Equal(copy, Document.FilePath);
        Assert.True(File.Exists(copy));
    }

    [Fact]
    public async Task The_file_is_written_on_the_worker_from_the_board_as_it_was_when_Save_was_chosen()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        var path = PickSavePath("Plan.localwhiteboard");
        _harness.Worker.IsHolding = true;

        var saving = Document.SaveAsync();
        _harness.Session.Board.Add(Boxes.Filled(50, 50, 10, 10));

        Assert.False(File.Exists(path));
        Assert.False(saving.IsCompleted);
        _harness.Worker.RunWaiting();
        Assert.True(await saving);
        Assert.Single(TestFolders.Read(path).Objects);
    }

    [Fact]
    public async Task A_save_that_fails_gives_an_error_and_leaves_the_board_unsaved()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        Pickers.SavePath = Path.Combine(_harness.Folders.Root, "missing", "Plan.localwhiteboard");

        Assert.False(await Document.SaveAsync());

        Assert.True(Document.HasUnsavedWork);
        Assert.Null(Document.FilePath);
        var (message, severity) = Assert.Single(_harness.Notifier.Notices);
        Assert.StartsWith("Could not save the board: ", message, StringComparison.Ordinal);
        Assert.Equal(NoticeSeverity.Error, severity);
    }

    [Fact]
    public void Exporting_an_empty_board_says_there_is_nothing_and_asks_nothing()
    {
        Assert.True(Document.ExportPngAsync().IsCompletedSuccessfully);

        Assert.Empty(Pickers.SaveChoices);
        Assert.Equal([("There is nothing on the board to export yet", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public async Task Export_asks_for_a_PNG_named_after_the_board_and_writes_what_the_renderer_drew()
    {
        await SaveAsAsync("Plan.localwhiteboard");
        var png = PickSavePath("Plan.png");

        Assert.True(Document.ExportPngAsync().IsCompletedSuccessfully);

        Assert.Equal(new SaveFileChoice(Path.GetDirectoryName(png)!, "Plan", ".png", "PNG picture"), Pickers.SaveChoices[^1]);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4e, 0x47 }, await File.ReadAllBytesAsync(png));
        var layout = Assert.Single(_harness.PictureRenderer.Requests).Layout;
        Assert.Equal(($"Exported Plan.png ({layout.Width} × {layout.Height})", NoticeSeverity.Informational), _harness.Notifier.Notices[^1]);
    }

    [Fact]
    public void Export_draws_the_whole_board_at_most_8000_px_on_a_side_on_the_board_s_colour()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 20_000, 10_000), Boxes.Filled(0, 0, 10, 10));
        _harness.Session.ToggleDark();
        PickSavePath("Board.png");

        Assert.True(Document.ExportPngAsync().IsCompletedSuccessfully);

        var request = Assert.Single(_harness.PictureRenderer.Requests);
        Assert.Equal(2, request.Objects.Count);
        Assert.InRange(request.Layout.Width, 7_999, 8_001);
        Assert.True(request.DarkBoard);
    }

    [Fact]
    public void A_cancelled_export_picker_draws_nothing()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Assert.True(Document.ExportPngAsync().IsCompletedSuccessfully);

        Assert.Equal("board", Assert.Single(Pickers.SaveChoices).SuggestedName);
        Assert.Empty(_harness.PictureRenderer.Requests);
    }

    [Fact]
    public async Task An_export_that_cannot_be_drawn_gives_an_error()
    {
        _harness.Session.Board.Reset([Boxes.Filled(0, 0, 10, 10)], TestBoards.NoAssets);
        PickSavePath("Board.png");
        _harness.PictureRenderer.Failure = new InvalidOperationException("No graphics device.");

        Assert.True(Document.ExportPngAsync().IsCompletedSuccessfully);

        Assert.Equal([("Could not export the picture: No graphics device.", NoticeSeverity.Error)], _harness.Notifier.Notices);
    }

    private string PickSavePath(string name) => Pickers.SavePath = _harness.Folders.NewFile("saved", name);

    private async Task<string> SaveAsAsync(string name)
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        var path = PickSavePath(name);
        Assert.True(await Document.SaveAsAsync());
        return path;
    }
}
