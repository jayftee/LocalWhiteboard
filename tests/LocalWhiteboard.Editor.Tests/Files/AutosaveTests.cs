using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Tests.Files;

/// <summary>
/// The autosave is written 900 ms after the last change to the board, its look or its view, one write at a time, and a
/// write that fails never interrupts the person. At launch it is restored, carrying on with its file and its unsaved state;
/// a board named on the command line keeps it as the previous autosave and opens instead.
/// </summary>
public sealed class AutosaveTests : IDisposable
{
    private static readonly TimeSpan _delay = TimeSpan.FromMilliseconds(900);

    private readonly SessionHarness _harness = new();

    private DocumentSession Document => _harness.Session.Document;

    private string AutosavePath => _harness.Folders.Autosave.AutosavePath;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void The_autosave_is_written_900_ms_after_a_change_with_no_file_and_unsaved()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        _harness.Clock.Advance(_delay - TimeSpan.FromMilliseconds(1));
        Assert.False(File.Exists(AutosavePath));
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(1));

        var autosave = TestFolders.Read(AutosavePath);
        Assert.Single(autosave.Objects);
        Assert.Null(autosave.SourceFile);
        Assert.True(autosave.Unsaved);
    }

    [Fact]
    public void Each_change_starts_the_900_ms_again()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(600));
        _harness.Session.ToggleSnap();
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(600));

        Assert.False(File.Exists(AutosavePath));
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(300));
        Assert.True(TestFolders.Read(AutosavePath).Look.Snap);
    }

    [Fact]
    public void A_view_change_is_autosaved_so_the_board_opens_where_it_was_left()
    {
        _harness.Session.Viewport.ZoomAt((0, 0), 2f);

        _harness.Clock.Advance(_delay);

        var autosave = TestFolders.Read(AutosavePath);
        Assert.Equal(_harness.Session.Viewport.View, autosave.View);
        Assert.False(autosave.Unsaved);
    }

    [Fact]
    public void After_a_save_the_autosave_names_the_file_and_has_nothing_unsaved()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Plan.localwhiteboard");
        Assert.True(Document.SaveAsync().IsCompletedSuccessfully);

        _harness.Clock.Advance(_delay);

        var autosave = TestFolders.Read(AutosavePath);
        Assert.Equal(_harness.FileDialogs.SavePath, autosave.SourceFile);
        Assert.False(autosave.Unsaved);
    }

    [Fact]
    public void Autosaves_are_written_one_at_a_time_on_the_worker_in_the_order_they_were_taken()
    {
        _harness.Worker.IsHolding = true;
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(_delay);
        _harness.Session.Board.Add(Boxes.Filled(50, 50, 10, 10));
        _harness.Clock.Advance(_delay);

        Assert.Equal(1, _harness.Worker.WaitingCount);
        Assert.False(File.Exists(AutosavePath));
        _harness.Worker.RunWaiting();
        Assert.Equal(2, TestFolders.Read(AutosavePath).Objects.Count);
    }

    [Fact]
    public void An_autosave_that_cannot_be_written_is_dropped_without_a_word()
    {
        Directory.CreateDirectory(_harness.Folders.Root);
        File.WriteAllText(_harness.Folders.DataFolder, "a file where the folder should be");
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        _harness.Clock.Advance(_delay);

        Assert.Empty(_harness.Notifier.Notices);
        Assert.False(File.Exists(AutosavePath));
    }

    [Fact]
    public void Launch_with_no_autosave_shows_an_empty_untitled_board()
    {
        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.Empty(_harness.Session.Board.Objects);
        Assert.Equal("Untitled — Local Whiteboard", Document.Title);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void Launch_with_an_empty_autosave_restores_nothing()
    {
        _harness.Folders.Autosave.Write(new BoardDocument([], TestBoards.NoAssets) { Look = new BoardLook(Backgrounds.Grid) });

        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.Equal(BoardLook.Default, _harness.Session.Look);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public void Launch_restores_the_autosave_of_an_untitled_board_with_its_view_and_look_as_unsaved()
    {
        var view = new BoardView(30, 40, 2);
        var look = new BoardLook(Backgrounds.None, Dark: true, Snap: true);
        _harness.Folders.Autosave.Write(Autosave(null) with { Unsaved = true, View = view, Look = look });

        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.Single(_harness.Session.Board.Objects);
        Assert.Equal(view, _harness.Session.Viewport.View);
        Assert.Equal(look, _harness.Session.Look);
        Assert.Null(Document.FilePath);
        Assert.True(Document.HasUnsavedWork);
        Assert.Equal("• Untitled — Local Whiteboard", _harness.Session.PanelState.Title);
        Assert.Equal([("Restored your last session", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public void Launch_carries_on_with_the_autosave_s_file_while_it_still_exists_with_nothing_unsaved()
    {
        var source = SavedSource();
        _harness.Folders.Autosave.Write(Autosave(source) with { Unsaved = false });

        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.Equal(source, Document.FilePath);
        Assert.False(Document.IsDirty);
        Assert.Equal("Plan.localwhiteboard — Local Whiteboard", _harness.Session.PanelState.Title);
        Assert.Equal([("Reopened Plan.localwhiteboard", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public void Launch_carries_on_with_the_autosave_s_file_and_its_unsaved_changes()
    {
        var source = SavedSource();
        _harness.Folders.Autosave.Write(Autosave(source) with { Unsaved = true });

        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.Equal(source, Document.FilePath);
        Assert.True(Document.IsDirty);
    }

    [Fact]
    public void An_autosave_that_does_not_say_whether_it_was_unsaved_is_taken_as_unsaved()
    {
        _harness.Folders.Autosave.Write(Autosave(SavedSource()));

        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.True(Document.IsDirty);
    }

    [Fact]
    public void Launch_restores_an_autosave_whose_file_has_gone_as_an_unsaved_untitled_board()
    {
        _harness.Folders.Autosave.Write(Autosave(Path.Combine(_harness.Folders.Root, "Gone.localwhiteboard")) with { Unsaved = false });

        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.Null(Document.FilePath);
        Assert.True(Document.HasUnsavedWork);
        Assert.Equal([("Restored your last session", NoticeSeverity.Informational)], _harness.Notifier.Notices);
    }

    [Fact]
    public void A_board_named_on_the_command_line_keeps_the_autosave_as_the_previous_autosave_and_opens_instead()
    {
        _harness.Folders.Autosave.Write(Autosave(null));
        var board = _harness.Folders.SaveBoard("boards", "Plan.localwhiteboard", new BoardDocument([Boxes.Filled(5, 5, 1, 1), Boxes.Filled(9, 9, 1, 1)], TestBoards.NoAssets));

        Assert.True(Document.StartAsync(board).IsCompletedSuccessfully);

        Assert.Equal(board, Document.FilePath);
        Assert.Equal(2, _harness.Session.Board.Objects.Count);
        Assert.Single(TestFolders.Read(_harness.Folders.Autosave.PreviousAutosavePath).Objects);
        Assert.Empty(_harness.Dialogs.Confirmations);
    }

    [Fact]
    public void Launch_restores_an_autosave_from_a_newer_version_with_a_warning_that_saving_it_may_lose_content()
    {
        _harness.Folders.Autosave.Write(Autosave(null) with { SavedByNewerVersion = true });

        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.Single(_harness.Session.Board.Objects);
        Assert.Equal(
            [
                ("Restored your last session", NoticeSeverity.Informational),
                ("This board was saved by a newer version of Local Whiteboard. Saving it may lose content.", NoticeSeverity.Warning),
            ],
            _harness.Notifier.Notices);
    }

    [Fact]
    public void A_newer_autosave_with_nothing_readable_on_it_is_restored_so_that_it_is_warned_about()
    {
        _harness.Folders.Autosave.Write(new BoardDocument([], TestBoards.NoAssets) { SavedByNewerVersion = true });

        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        Assert.Equal(NoticeSeverity.Warning, _harness.Notifier.Notices[^1].Severity);
    }

    [Fact]
    public void A_restored_board_from_a_newer_version_is_still_marked_as_such_in_the_next_autosave()
    {
        _harness.Folders.Autosave.Write(Autosave(SavedSource()) with { SavedByNewerVersion = true, Unsaved = false });
        Assert.True(Document.StartAsync(null).IsCompletedSuccessfully);

        _harness.Session.ToggleSnap();
        _harness.Clock.Advance(_delay);

        Assert.True(TestFolders.Read(AutosavePath).SavedByNewerVersion);
    }

    [Fact]
    public void An_opened_board_from_a_newer_version_is_marked_as_such_in_the_autosave_until_it_is_saved()
    {
        var board = _harness.Folders.SaveBoard("boards", "Plan.localwhiteboard", Autosave(null) with { SavedByNewerVersion = true });
        Assert.True(Document.OpenFileAsync(board).IsCompletedSuccessfully);
        _harness.Session.ToggleSnap();
        _harness.Clock.Advance(_delay);
        Assert.True(TestFolders.Read(AutosavePath).SavedByNewerVersion);

        Assert.True(Document.SaveAsync().IsCompletedSuccessfully);
        _harness.Clock.Advance(_delay);

        Assert.False(TestFolders.Read(board).SavedByNewerVersion);
        Assert.False(TestFolders.Read(AutosavePath).SavedByNewerVersion);
    }

    private static BoardDocument Autosave(string? sourceFile) => new([Boxes.Filled(0, 0, 10, 10)], TestBoards.NoAssets) { SourceFile = sourceFile };

    private string SavedSource() => _harness.Folders.SaveBoard("boards", "Plan.localwhiteboard", new BoardDocument([], TestBoards.NoAssets));
}
