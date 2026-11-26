namespace LocalWhiteboard.Launcher.Tests;

/// <summary>
/// Double-clicking a <c>.localwhiteboard</c> file opens it with the launcher, for the current user only. The
/// extension is the app's own, because ".whiteboard" belongs to Microsoft Whiteboard. The files show the launcher's icon.
/// </summary>
public sealed class FileTypeEntriesTests
{
    private const string Exe = @"D:\release\LocalWhiteboard.exe";

    [Fact]
    public void The_entries_tie_the_extension_to_the_launcher_under_the_users_classes()
    {
        var expected = new[]
        {
            new RegistryDefault(".localwhiteboard", "LocalWhiteboard.Board"),
            new RegistryDefault("LocalWhiteboard.Board", "Local Whiteboard board"),
            new RegistryDefault(@"LocalWhiteboard.Board\DefaultIcon", "\"D:\\release\\LocalWhiteboard.exe\",0"),
            new RegistryDefault(@"LocalWhiteboard.Board\shell\open\command", "\"D:\\release\\LocalWhiteboard.exe\" \"%1\""),
        };

        Assert.Equal(expected, FileTypeEntries.For(Exe));
        Assert.Equal(@"Software\Classes", FileTypeEntries.ClassesKey);
    }

    [Fact]
    public void Unregistering_removes_the_type_and_the_extension()
    {
        Assert.Equal(["LocalWhiteboard.Board", ".localwhiteboard"], FileTypeEntries.KeysToRemove);
    }
}
