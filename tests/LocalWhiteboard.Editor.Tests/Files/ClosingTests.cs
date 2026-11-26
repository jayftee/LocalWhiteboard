using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Editor.Session;
using LocalWhiteboard.Editor.Tests.Support;

namespace LocalWhiteboard.Editor.Tests.Files;

/// <summary>
/// Closing with unsaved work asks Save / Don't save / Cancel. "Don't save" forgets the autosave, after any write still
/// running, and nothing is autosaved after it. Otherwise a final autosave is written as the app exits, after any write
/// still running, so the two never collide and the older one cannot overwrite it; the exit waits up to 10 s for it, and one
/// that is not written in that time is reported (ticket 29).
/// </summary>
public sealed class ClosingTests : IDisposable
{
    private static readonly TimeSpan _delay = TimeSpan.FromMilliseconds(900);

    private readonly SessionHarness _harness = new();

    private DocumentSession Document => _harness.Session.Document;

    private string AutosavePath => _harness.Folders.Autosave.AutosavePath;

    public void Dispose() => _harness.Dispose();

    [Fact]
    public void With_nothing_unsaved_the_window_closes_without_asking()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Session.Undo();

        Assert.True(Document.CanCloseWithoutAsking());
    }

    [Fact]
    public async Task Unsaved_work_on_an_untitled_board_asks_to_save_this_board()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Assert.False(Document.CanCloseWithoutAsking());
        Assert.False(await Document.AskBeforeClosingAsync());

        var question = Assert.Single(_harness.Dialogs.CloseQuestions);
        Assert.Equal(new Question("Save this board before closing?", "Your changes will be lost if you don't save them."), question);
    }

    [Fact]
    public async Task Cancel_keeps_the_window_open_and_asks_again_next_time()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Assert.False(await Document.AskBeforeClosingAsync());

        Assert.False(Document.CanCloseWithoutAsking());
        Assert.False(File.Exists(AutosavePath));
    }

    [Fact]
    public async Task Save_on_a_board_with_a_file_names_it_and_saves_to_it_then_closes()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.FileDialogs.SavePath = _harness.Folders.NewFile("saved", "Plan.localwhiteboard");
        Assert.True(await Document.SaveAsync());
        _harness.Session.Board.Add(Boxes.Filled(50, 50, 10, 10));
        _harness.Dialogs.CloseAnswer = CloseAnswer.Save;

        Assert.True(await Document.AskBeforeClosingAsync());

        Assert.Equal("Save changes to Plan.localwhiteboard?", Assert.Single(_harness.Dialogs.CloseQuestions).Title);
        Assert.Equal(2, TestFolders.Read(_harness.FileDialogs.SavePath).Objects.Count);
        Assert.True(Document.CanCloseWithoutAsking());
    }

    [Fact]
    public async Task Save_with_a_cancelled_picker_keeps_the_window_open()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Dialogs.CloseAnswer = CloseAnswer.Save;

        Assert.False(await Document.AskBeforeClosingAsync());

        Assert.Single(_harness.FileDialogs.SaveChoices);
        Assert.False(Document.CanCloseWithoutAsking());
    }

    [Fact]
    public async Task Dont_save_closes_and_leaves_no_autosave_behind()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(_delay);
        Assert.True(File.Exists(AutosavePath));
        _harness.Dialogs.CloseAnswer = CloseAnswer.DontSave;

        Assert.True(await Document.AskBeforeClosingAsync());

        Assert.False(File.Exists(AutosavePath));
        Assert.True(Document.CanCloseWithoutAsking());
    }

    [Fact]
    public async Task After_dont_save_nothing_more_is_autosaved_not_even_on_exit()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Dialogs.CloseAnswer = CloseAnswer.DontSave;
        Assert.True(await Document.AskBeforeClosingAsync());

        _harness.Session.Board.Add(Boxes.Filled(50, 50, 10, 10));
        _harness.Clock.Advance(_delay);
        Document.AutosaveBeforeExit();

        Assert.False(File.Exists(AutosavePath));
    }

    [Fact]
    public async Task Dont_save_waits_for_a_write_still_running_so_it_cannot_bring_the_autosave_back()
    {
        _harness.Worker.IsHolding = true;
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(_delay);
        _harness.Dialogs.CloseAnswer = CloseAnswer.DontSave;

        var closing = Document.AskBeforeClosingAsync();
        Assert.False(closing.IsCompleted);
        _harness.Worker.RunWaiting();

        Assert.True(await closing);
        Assert.False(File.Exists(AutosavePath));
    }

    [Fact]
    public async Task Dont_save_forgets_the_autosave_after_10_s_even_with_a_write_still_running()
    {
        _harness.Folders.Autosave.Write(new([Boxes.Filled(0, 0, 10, 10)], TestBoards.NoAssets));
        _harness.Worker.IsHolding = true;
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(_delay);
        _harness.Dialogs.CloseAnswer = CloseAnswer.DontSave;

        var closing = Document.AskBeforeClosingAsync();
        _harness.Clock.Advance(TimeSpan.FromSeconds(9));
        Assert.False(closing.IsCompleted);
        _harness.Clock.Advance(TimeSpan.FromSeconds(1));

        Assert.True(await closing);
        Assert.False(File.Exists(AutosavePath));
    }

    [Fact]
    public void A_final_autosave_is_written_on_exit_without_waiting_for_the_900_ms()
    {
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Document.AutosaveBeforeExit();

        Assert.Single(TestFolders.Read(AutosavePath).Objects);
    }

    [Fact]
    public async Task The_final_autosave_waits_for_a_write_still_running_then_writes_the_board_as_it_is_now()
    {
        _harness.Worker.IsHolding = true;
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(_delay);
        _harness.Session.Board.Add(Boxes.Filled(50, 50, 10, 10));

        var exiting = Task.Run(Document.AutosaveBeforeExit);
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        Assert.False(exiting.IsCompleted);
        _harness.Worker.RunWaiting();
        await exiting;

        Assert.Equal(2, TestFolders.Read(AutosavePath).Objects.Count);
    }

    [Fact]
    public async Task A_slow_write_still_running_after_the_10_s_wait_cannot_overwrite_the_final_autosave()
    {
        _harness.Worker.IsHolding = true;
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(_delay);
        _harness.Session.Board.Add(Boxes.Filled(50, 50, 10, 10));

        await ExitWhileTheClockRunsAsync();
        _harness.Worker.RunWaiting();

        Assert.Equal(2, TestFolders.Read(AutosavePath).Objects.Count);
    }

    [Fact]
    public async Task A_final_autosave_not_written_within_10_s_is_reported()
    {
        _harness.Worker.IsHolding = true;
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(_delay);

        await ExitWhileTheClockRunsAsync();

        var (message, severity) = Assert.Single(_harness.Notifier.Notices);
        Assert.Equal("Could not autosave your last changes: they were not written within 10 seconds.", message);
        Assert.Equal(NoticeSeverity.Error, severity);
    }

    [Fact]
    public async Task The_10_s_limit_holds_even_when_the_window_s_thread_is_blocked_and_its_timers_cannot_fire()
    {
        _harness.Worker.IsHolding = true;
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));
        _harness.Clock.Advance(_delay);
        _harness.Clock.NewTimersFire = false;

        await ExitWhileTheClockRunsAsync();

        var (_, severity) = Assert.Single(_harness.Notifier.Notices);
        Assert.Equal(NoticeSeverity.Error, severity);
    }

    [Fact]
    public void A_final_autosave_that_cannot_be_written_is_reported()
    {
        Directory.CreateDirectory(_harness.Folders.Root);
        File.WriteAllText(_harness.Folders.DataFolder, "a file where the folder should be");
        _harness.Session.Board.Add(Boxes.Filled(0, 0, 10, 10));

        Document.AutosaveBeforeExit();

        var (message, severity) = Assert.Single(_harness.Notifier.Notices);
        Assert.StartsWith("Could not autosave your last changes: ", message, StringComparison.Ordinal);
        Assert.Equal(NoticeSeverity.Error, severity);
    }

    /// <summary>
    /// Runs the final autosave on another thread, moving the clock a second at a time until it is done, for at most 5 s of
    /// real time. A final autosave that is still waiting is left behind on its thread, where the held worker keeps it.
    /// </summary>
    private async Task ExitWhileTheClockRunsAsync()
    {
        var exiting = Task.Run(Document.AutosaveBeforeExit);
        var started = TimeProvider.System.GetTimestamp();
        while (exiting.IsCompleted == false && TimeProvider.System.GetElapsedTime(started) < TimeSpan.FromSeconds(5))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20));
            _harness.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.True(exiting.IsCompleted, "the final autosave was still waiting after 5 s of real time");
        await exiting;
    }
}
