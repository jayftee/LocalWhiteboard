using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Editor.Tests.Files;

/// <summary>
/// The file flows write to the log (ADR 0010): how long opening, saving, autosaving and exporting took and how much they
/// handled, at Debug, and every failure, at Error. A failure the session drops so as not to interrupt the person is logged
/// as a warning. Times are read from the session's clock, which these tests hold still.
/// </summary>
[UseCulture("en-US")]
public sealed class LoggingTests : IDisposable
{
    private const string DamagedBoard =
        "{\"format\":\"local-whiteboard\",\"objs\":[" +
        "{\"type\":\"text\",\"x\":1,\"y\":1,\"text\":\"bad\",\"color\":\"#zzzzzz\"}," +
        "{\"type\":\"text\",\"x\":1,\"y\":1,\"text\":\"good\",\"color\":\"#000\"}]}";

    private readonly SessionHarness _harness = new();

    private DocumentSession Document => _harness.Session.Document;

    private LogRecorder Logs => _harness.Logs;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void Opening_a_board_logs_its_size_objects_points_and_how_long_reading_and_parsing_took_at_Debug()
    {
        BoardObject[] boardObjects = [TestBoards.Stroke(5), TestBoards.Stroke(3), TestBoards.Line()];
        var path = _harness.Folders.SaveBoard("boards", "Plan.localwhiteboard", new BoardDocument(boardObjects, TestBoards.NoAssets));

        Assert.True(Document.OpenFileAsync(path).IsCompletedSuccessfully);

        var opened = Logs.Single(LogLevel.Debug, "Read Plan.localwhiteboard: ");
        Assert.Equal(new FileInfo(path).Length, opened["Bytes"]);
        Assert.Equal(3, opened["Objects"]);
        Assert.Equal(8L, opened["Points"]);
        Assert.Equal(0, opened["Skipped"]);
        Assert.Equal(0d, opened["ReadMs"]);
        Assert.Equal(0d, opened["ParseMs"]);
    }

    [Fact]
    public void The_read_line_counts_the_damaged_objects_left_out()
    {
        var path = _harness.Folders.NewFile("boards", "Damaged.localwhiteboard");
        File.WriteAllText(path, DamagedBoard);

        Assert.True(Document.OpenFileAsync(path).IsCompletedSuccessfully);

        var read = Logs.Single(LogLevel.Debug, "Read Damaged.localwhiteboard: ");
        Assert.Equal(1, read["Objects"]);
        Assert.Equal(1, read["Skipped"]);
    }

    [Fact]
    public void A_file_too_big_to_open_is_logged_as_an_error_with_the_reason()
    {
        var path = _harness.Folders.NewFile("boards", "Huge.localwhiteboard");
        using (var huge = File.Create(path))
        {
            huge.SetLength(Domain.Document.BoardLimits.MaxFileBytes + 1);
        }

        Assert.True(Document.OpenFileAsync(path).IsCompletedSuccessfully);

        var error = Assert.Single(Logs.Entries, entry => entry.Level == LogLevel.Error);
        Assert.Equal("Could not open that file: This board file is 400 MB, more than Local Whiteboard can open safely (the limit is 400 MB).", error.Message);
    }

    [Fact]
    public void A_board_over_the_limits_is_logged_as_an_error_with_the_reason_after_its_read_line()
    {
        var path = _harness.Folders.SaveBoard("boards", "Full.localwhiteboard", new BoardDocument(TestBoards.Dots(50_001), TestBoards.NoAssets));

        Assert.True(Document.OpenFileAsync(path).IsCompletedSuccessfully);

        Assert.Equal(50_001, Logs.Single(LogLevel.Debug, "Read Full.localwhiteboard: ")["Objects"]);
        var error = Assert.Single(Logs.Entries, entry => entry.Level == LogLevel.Error);
        Assert.StartsWith("Could not open that file: This board has 50,001 pieces", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_file_that_cannot_be_read_is_logged_as_an_error_with_its_exception()
    {
        Assert.True(Document.OpenFileAsync(Path.Combine(_harness.Folders.Root, "Gone.localwhiteboard")).IsCompletedSuccessfully);

        var error = Assert.Single(Logs.Entries, entry => entry.Level == LogLevel.Error);
        Assert.StartsWith("Could not open that file: ", error.Message, StringComparison.Ordinal);
        Assert.IsType<FileNotFoundException>(error.Exception);
    }

    [Fact]
    public async Task Saving_logs_the_file_its_size_and_how_long_it_took_at_Debug()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        var path = _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Plan.localwhiteboard");

        Assert.True(await Document.SaveAsAsync());

        var saved = Logs.Single(LogLevel.Debug, "Saved Plan.localwhiteboard: ");
        Assert.Equal(new FileInfo(path).Length, saved["Bytes"]);
        Assert.Equal(0d, saved["Milliseconds"]);
    }

    [Fact]
    public async Task A_save_that_fails_is_logged_as_an_error_with_its_exception()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.FileDialogs.SavePath = Path.Combine(_harness.Folders.Root, "missing", "Plan.localwhiteboard");

        Assert.False(await Document.SaveAsync());

        var error = Assert.Single(Logs.Entries, entry => entry.Level == LogLevel.Error);
        Assert.StartsWith("Could not save the board: ", error.Message, StringComparison.Ordinal);
        Assert.IsType<DirectoryNotFoundException>(error.Exception);
    }

    [Fact]
    public void Each_autosave_logs_its_size_and_how_long_it_took_at_Debug()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        _harness.Clock.Advance(TimeSpan.FromMilliseconds(900));

        var autosaved = Logs.Single(LogLevel.Debug, "Autosaved: ");
        Assert.Equal(new FileInfo(_harness.Folders.Autosave.AutosavePath).Length, autosaved["Bytes"]);
        Assert.Equal(0d, autosaved["Milliseconds"]);
    }

    [Fact]
    public void The_final_autosave_is_logged_at_Debug_too()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Document.AutosaveBeforeExit();

        Logs.Single(LogLevel.Debug, "Autosaved: ");
    }

    [Fact]
    public void A_final_autosave_that_cannot_be_written_is_logged_as_an_error()
    {
        Directory.CreateDirectory(_harness.Folders.Root);
        File.WriteAllText(_harness.Folders.DataFolder, "a file where the folder should be");
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Document.AutosaveBeforeExit();

        var error = Assert.Single(Logs.Entries, entry => entry.Level == LogLevel.Error);
        Assert.StartsWith("Could not autosave your last changes: ", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Logs.Entries, entry => entry.Message.StartsWith("Autosaved", StringComparison.Ordinal));
    }

    [Fact]
    public void Exporting_logs_the_file_the_picture_s_size_and_how_long_it_took_at_Debug()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        var path = _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Board.png");

        Assert.True(Document.ExportPngAsync().IsCompletedSuccessfully);

        var layout = Assert.Single(_harness.PictureRenderer.Requests).Layout;
        var exported = Logs.Single(LogLevel.Debug, "Exported Board.png: ");
        Assert.Equal(layout.Width, exported["Width"]);
        Assert.Equal(layout.Height, exported["Height"]);
        Assert.Equal(new FileInfo(path).Length, exported["Bytes"]);
        Assert.Equal(0d, exported["Milliseconds"]);
    }

    [Fact]
    public void An_export_that_fails_is_logged_as_an_error_with_its_exception()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Board.png");
        var failure = _harness.PictureRenderer.Failure = new InvalidOperationException("No graphics device.");

        Assert.True(Document.ExportPngAsync().IsCompletedSuccessfully);

        var error = Assert.Single(Logs.Entries, entry => entry.Level == LogLevel.Error);
        Assert.Equal("Could not export the picture: No graphics device.", error.Message);
        Assert.Same(failure, error.Exception);
    }

    [Fact]
    public void A_failure_shown_as_a_lesser_notice_is_logged_as_a_warning_with_its_exception()
    {
        var failure = _harness.Clipboard.ReadFailure = new InvalidOperationException("The clipboard is busy.");

        Assert.True(_harness.Session.Clipboard.PasteAsync().IsCompletedSuccessfully);

        var warning = Assert.Single(Logs.Entries, entry => entry.Level == LogLevel.Warning);
        Assert.Equal("Paste failed: The clipboard is busy.", warning.Message);
        Assert.Same(failure, warning.Exception);
    }

    [Fact]
    public void An_autosave_that_cannot_be_written_is_logged_as_a_warning_with_its_exception()
    {
        Directory.CreateDirectory(_harness.Folders.Root);
        File.WriteAllText(_harness.Folders.DataFolder, "a file where the folder should be");
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        _harness.Clock.Advance(TimeSpan.FromMilliseconds(900));

        var warning = Logs.Single(LogLevel.Warning, "The autosave could not be written");
        Assert.IsAssignableFrom<IOException>(warning.Exception);
        Assert.Empty(_harness.Notifier.Notices);
    }

    [Fact]
    public async Task Dont_save_that_stops_waiting_for_a_write_after_10_s_is_logged_as_a_warning()
    {
        _harness.Worker.IsHolding = true;
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(900));
        _harness.Dialogs.CloseAnswer = CloseAnswer.DontSave;

        var closing = Document.AskBeforeClosingAsync();
        _harness.Clock.Advance(TimeSpan.FromSeconds(10));
        Assert.True(await closing);

        var warning = Logs.Single(LogLevel.Warning, "The autosave was discarded without waiting for a write still running");
        Assert.Equal(10d, warning["Seconds"]);
        Assert.IsType<TimeoutException>(warning.Exception);
    }

    [Fact]
    public async Task Dont_save_with_no_write_running_logs_nothing()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Dialogs.CloseAnswer = CloseAnswer.DontSave;

        Assert.True(await Document.AskBeforeClosingAsync());

        Assert.DoesNotContain(Logs.Entries, entry => entry.Level >= LogLevel.Warning);
    }

    [Fact]
    public void A_copy_the_clipboard_refuses_is_logged_as_a_warning_with_its_exception()
    {
        _harness.SelectOnNewBoard(Boxes.Filled(0, 0, 10, 10));
        var failure = _harness.Clipboard.SetTextFailure = new InvalidOperationException("locked");

        _harness.Session.Clipboard.Copy();

        var warning = Logs.Single(LogLevel.Warning, "The copy could not be put on the system clipboard");
        Assert.Same(failure, warning.Exception);
    }

    [Fact]
    public void An_autosave_that_cannot_be_read_at_launch_is_logged_as_a_warning()
    {
        Directory.CreateDirectory(_harness.Folders.DataFolder);
        File.WriteAllText(_harness.Folders.Autosave.AutosavePath, "not a board at all");

        Assert.True(Document.StartAsync(boardToOpen: null).IsCompletedSuccessfully);

        Logs.Single(LogLevel.Warning, "The autosave could not be read");
    }

    [Fact]
    public async Task Saving_when_My_Whiteboards_cannot_be_made_logs_the_fall_back_to_Documents_as_a_warning()
    {
        Directory.CreateDirectory(_harness.Folders.Documents);
        await File.WriteAllTextAsync(_harness.Folders.DataFolders.MyWhiteboardsFolder, "a file in the way");
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Plan.localwhiteboard");

        Assert.True(await Document.SaveAsAsync());

        Logs.Single(LogLevel.Warning, "My Whiteboards could not be created");
    }

    [Fact]
    public void Nothing_is_logged_at_Information_or_above_when_everything_works()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(TimeSpan.FromMilliseconds(900));

        Assert.DoesNotContain(Logs.Entries, entry => entry.Level >= LogLevel.Information);
    }
}
