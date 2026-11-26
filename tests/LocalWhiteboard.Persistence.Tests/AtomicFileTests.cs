using System.Text;
using LocalWhiteboard.Persistence.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>
/// AtomicFile promises: the data goes to "&lt;file&gt;.saving" in the same folder, is forced to disk, and then replaces the
/// real file in one step, so a failed save leaves the old file as it was. Used by Save, autosave and PNG export.
/// </summary>
public sealed class AtomicFileTests : IDisposable
{
    private readonly TempFolder _folder = new();

    private string Target => _folder.File("board.localwhiteboard");

    private string TempFile => Target + ".saving";

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_normal_save_writes_the_content_and_leaves_no_temporary_file()
    {
        AtomicFile.WriteAllText(Target, "first version");

        Assert.Equal("first version", File.ReadAllText(Target));
        Assert.False(File.Exists(TempFile));
    }

    [Fact]
    public void Saving_over_a_longer_file_leaves_none_of_the_old_content()
    {
        File.WriteAllText(Target, new string('x', 10_000));

        AtomicFile.WriteAllText(Target, "short");

        Assert.Equal("short", File.ReadAllText(Target));
        Assert.Equal(5, new FileInfo(Target).Length);
    }

    [Fact]
    public void The_new_content_goes_to_the_temporary_file_first_and_the_real_file_stays_old_and_readable()
    {
        File.WriteAllText(Target, "old");
        string? realFileWhileWriting = null;
        bool? tempFileExistedWhileWriting = null;

        AtomicFile.Write(Target, stream =>
        {
            stream.Write("new"u8);
            stream.Flush();
            realFileWhileWriting = File.ReadAllText(Target);
            tempFileExistedWhileWriting = File.Exists(TempFile);
        });

        Assert.Equal("old", realFileWhileWriting);
        Assert.True(tempFileExistedWhileWriting);
        Assert.Equal("new", File.ReadAllText(Target));
    }

    [Fact]
    public void A_save_that_fails_halfway_reports_the_error_and_keeps_the_old_file()
    {
        File.WriteAllText(Target, "the old board");

        var failure = Assert.Throws<IOException>(() =>
            AtomicFile.Write(Target, stream =>
            {
                stream.Write([1, 2, 3, 4]);
                throw new IOException("disk full (simulated)");
            }));

        Assert.Equal("disk full (simulated)", failure.Message);
        Assert.Equal("the old board", File.ReadAllText(Target));
        Assert.False(File.Exists(TempFile));
    }

    [Fact]
    public void A_first_save_that_fails_leaves_neither_a_file_nor_a_temporary_file()
    {
        Assert.Throws<InvalidOperationException>(() =>
            AtomicFile.Write(Target, stream =>
            {
                stream.Write([1, 2, 3]);
                throw new InvalidOperationException("bug while serializing");
            }));

        Assert.False(File.Exists(Target));
        Assert.False(File.Exists(TempFile));
    }

    [Fact]
    public void A_save_that_cannot_replace_the_file_because_another_program_has_it_open_keeps_the_old_file_and_cleans_up()
    {
        File.WriteAllText(Target, "the old board");

        using (new FileStream(Target, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var failure = Assert.ThrowsAny<Exception>(() => AtomicFile.WriteAllText(Target, "the new board"));
            Assert.True(failure is IOException or UnauthorizedAccessException, $"Windows reports this as an I/O or access error, got {failure.GetType()}");
        }

        Assert.Equal("the old board", File.ReadAllText(Target));
        Assert.False(File.Exists(TempFile));
    }

    [Fact]
    public void A_save_over_a_read_only_file_is_refused_and_keeps_the_old_file()
    {
        File.WriteAllText(Target, "the old board");
        File.SetAttributes(Target, FileAttributes.ReadOnly);

        Assert.Throws<UnauthorizedAccessException>(() => AtomicFile.WriteAllText(Target, "the new board"));

        Assert.Equal("the old board", File.ReadAllText(Target));
        Assert.False(File.Exists(TempFile));
    }

    [Fact]
    public void A_leftover_temporary_file_from_an_earlier_crash_does_not_get_in_the_way()
    {
        File.WriteAllText(TempFile, "garbage from a crash, and much longer than the new content ........................");

        AtomicFile.WriteAllText(Target, "third version");

        Assert.Equal("third version", File.ReadAllText(Target));
        Assert.False(File.Exists(TempFile));
    }

    [Fact]
    public void A_missing_folder_is_reported_as_such()
    {
        Assert.Throws<DirectoryNotFoundException>(() => AtomicFile.WriteAllText(_folder.File(Path.Combine("nope", "x.localwhiteboard")), "x"));
    }

    [Fact]
    public void Binary_saves_such_as_the_picture_export_are_written_byte_for_byte()
    {
        var bytes = Enumerable.Range(0, 256).Select(index => (byte)index).ToArray();

        AtomicFile.WriteAllBytes(Target, bytes);

        Assert.Equal(bytes, File.ReadAllBytes(Target));
    }

    [Fact]
    public void Text_is_written_as_utf8_without_a_byte_order_mark()
    {
        const string Text = "{\"name\": \"café ✓\"}";

        AtomicFile.WriteAllText(Target, Text);

        var written = File.ReadAllBytes(Target);
        Assert.Equal((byte)'{', written[0]);
        Assert.Equal(Text, new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(written));
    }

    [Fact]
    public void A_large_file_is_written_completely()
    {
        var chunk = new byte[1024 * 1024];
#pragma warning disable CA5394 // Test data only: the numbers need to be repeatable, not secure.
        new Random(7).NextBytes(chunk);
#pragma warning restore CA5394

        AtomicFile.Write(Target, stream =>
        {
            for (var index = 0; index < 40; index++)
            {
                stream.Write(chunk);
            }
        });

        Assert.Equal(40L * chunk.Length, new FileInfo(Target).Length);
        using var read = File.OpenRead(Target);
        var firstChunk = new byte[chunk.Length];
        read.ReadExactly(firstChunk);
        Assert.Equal(chunk, firstChunk);
    }

    [Fact]
    public async Task Saving_through_the_async_helper_writes_the_same_file()
    {
        await AtomicFile.WriteAllTextAsync(Target, "from a worker thread");

        Assert.Equal("from a worker thread", await File.ReadAllTextAsync(Target));
        Assert.False(File.Exists(TempFile));
    }

    [Fact]
    public async Task Two_saves_at_once_to_the_same_file_never_leave_a_mixture_and_at_least_one_wins()
    {
        var first = new string('A', 3_000_000);
        var second = new string('B', 3_000_000);

        var outcomes = await Task.WhenAll(
            Task.Run(() => TrySave(first)),
            Task.Run(() => TrySave(second)));

        Assert.Contains(true, outcomes);
        var content = await File.ReadAllTextAsync(Target);
        Assert.True(content == first || content == second, "the file must be one complete version, never a blend");
        Assert.False(File.Exists(TempFile));
    }

    private bool TrySave(string text)
    {
        try
        {
            AtomicFile.WriteAllText(Target, text);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
