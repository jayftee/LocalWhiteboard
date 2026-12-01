using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>
/// The autosave: the board as it was last left, written in the background so a crash or a close loses nothing, together
/// with the file it belongs to and whether it had unsaved changes. What goes wrong with it never stops the app, and is
/// logged as a warning (ADR 0010).
/// </summary>
public sealed class AutosaveStoreTests : IDisposable
{
    private const string PlanFile = @"C:\boards\plan.localwhiteboard";

    private readonly TempFolder _folder = new();

    public AutosaveStoreTests() => Store = new AutosaveStore(DataFolder, BoardFiles.Reader, Logs.CreateLogger<AutosaveStore>());

    private string DataFolder => _folder.File("data");

    private AutosaveStore Store { get; }

    private LogRecorder Logs { get; } = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_restored_autosave_has_the_board_its_source_file_and_its_unsaved_flag()
    {
        Store.Write(Board(TestBoards.Dot(3, 4)) with { SourceFile = PlanFile, Unsaved = true });

        var restored = Store.TryRestore();

        Assert.NotNull(restored);
        Assert.Single(restored.Objects);
        Assert.Equal(PlanFile, restored.SourceFile);
        Assert.True(restored.Unsaved);
    }

    [Fact]
    public void A_restored_autosave_has_the_boards_groups()
    {
        var first = TestBoards.Dot(1);
        var second = TestBoards.Dot(2);
        var group = new Group(Guid.NewGuid(), [first.Id, second.Id]);

        Store.Write(Board(first, second) with { Grouping = Grouping.None.With(group) });

        Assert.Equal([(group.Id, group.MemberIds)], Store.TryRestore()!.Grouping.Groups.Select(restored => (restored.Id, restored.MemberIds)));
    }

    [Fact]
    public void A_board_saved_to_its_file_is_autosaved_as_having_nothing_unsaved()
    {
        Store.Write(Board(TestBoards.Dot()) with { SourceFile = PlanFile, Unsaved = false });

        Assert.False(Store.TryRestore()!.Unsaved);
    }

    [Fact]
    public void The_autosave_is_written_into_the_data_folder_which_is_created_if_need_be()
    {
        Store.Write(Board(TestBoards.Dot()));

        Assert.Equal(Path.Combine(DataFolder, "autosave.localwhiteboard"), Store.AutosavePath);
        Assert.True(File.Exists(Store.AutosavePath));
        Assert.False(File.Exists(Store.AutosavePath + ".saving"));
    }

    [Fact]
    public void There_is_nothing_to_restore_before_the_first_autosave()
    {
        Assert.Null(Store.TryRestore());
        Assert.Empty(Logs.Entries);
    }

    [Fact]
    public void Restoring_ignores_an_autosave_with_an_empty_board()
    {
        Store.Write(Board() with { SourceFile = PlanFile, Unsaved = true });

        Assert.Null(Store.TryRestore());
    }

    [Fact]
    public void Restoring_ignores_an_autosave_that_is_not_a_board()
    {
        Directory.CreateDirectory(DataFolder);
        File.WriteAllText(Store.AutosavePath, "not a board at all");

        Assert.Null(Store.TryRestore());
    }

    [Fact]
    public void An_autosave_that_cannot_be_read_is_logged_as_a_warning_with_the_reason()
    {
        Directory.CreateDirectory(DataFolder);
        File.WriteAllText(Store.AutosavePath, "not a board at all");

        _ = Store.TryRestore();

        var warning = Logs.Single(LogLevel.Warning, "The autosave could not be read");
        Assert.Equal(Store.AutosavePath, warning["Path"]);
        Assert.NotNull(warning.Exception);
    }

    [Fact]
    public void An_autosave_with_an_empty_board_is_not_a_failure()
    {
        Store.Write(Board());

        _ = Store.TryRestore();

        Assert.Empty(Logs.Entries);
    }

    [Fact]
    public void Backing_up_copies_the_autosave_to_the_previous_autosave_and_replaces_an_older_copy()
    {
        Store.Write(Board(TestBoards.Dot()));
        Store.BackUp();
        Store.Write(Board(TestBoards.Dot(), TestBoards.Dot(1, 1)));

        Assert.True(Store.BackUp());

        Assert.Equal(Path.Combine(DataFolder, "autosave-previous.localwhiteboard"), Store.PreviousAutosavePath);
        Assert.Equal(File.ReadAllBytes(Store.AutosavePath), File.ReadAllBytes(Store.PreviousAutosavePath));
    }

    [Fact]
    public void Backing_up_when_there_is_no_autosave_does_nothing()
    {
        Assert.False(Store.BackUp());

        Assert.False(File.Exists(Store.PreviousAutosavePath));
    }

    [Fact]
    public void Discarding_removes_the_autosave_so_the_changes_do_not_come_back_at_the_next_launch()
    {
        Store.Write(Board(TestBoards.Dot()));

        Assert.True(Store.Discard());

        Assert.False(File.Exists(Store.AutosavePath));
        Assert.Null(Store.TryRestore());
    }

    [Fact]
    public void Discarding_when_there_is_no_autosave_is_harmless()
    {
        Assert.True(Store.Discard());

        Assert.False(File.Exists(Store.AutosavePath));
    }

    [Fact]
    public void Backing_up_or_discarding_an_autosave_another_program_holds_open_fails_quietly()
    {
        Store.Write(Board(TestBoards.Dot()));

        using (new FileStream(Store.AutosavePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(Store.BackUp());
            Assert.False(Store.Discard());
        }

        Assert.True(File.Exists(Store.AutosavePath));
        Assert.False(File.Exists(Store.PreviousAutosavePath));
    }

    [Fact]
    public void An_autosave_that_cannot_be_backed_up_or_discarded_is_logged_as_a_warning_with_the_reason()
    {
        Store.Write(Board(TestBoards.Dot()));

        using (new FileStream(Store.AutosavePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            _ = Store.BackUp();
            _ = Store.Discard();
        }

        Assert.IsType<IOException>(Logs.Single(LogLevel.Warning, "The autosave could not be backed up").Exception);
        Assert.IsType<IOException>(Logs.Single(LogLevel.Warning, "The autosave could not be discarded").Exception);
    }

    [Fact]
    public void Backing_up_and_discarding_that_work_log_nothing()
    {
        Store.Write(Board(TestBoards.Dot()));

        _ = Store.BackUp();
        _ = Store.Discard();

        Assert.Empty(Logs.Entries);
    }

    private static BoardDocument Board(params BoardObject[] objects) => new(objects, TestBoards.NoAssets);
}
