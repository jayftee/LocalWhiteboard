using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence.Tests.Support;
using Microsoft.Extensions.Logging;

namespace LocalWhiteboard.Persistence.Tests;

/// <summary>
/// Where the app keeps its own data and where it suggests boards go. Each test gives the folders a private environment
/// and private special folders, so the real user's folders are never read or touched.
/// </summary>
public sealed class DataFoldersTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly LogRecorder _logs = new();

    private ILogger Log => _logs.CreateLogger<DataFolders>();

    private string LocalAppData => _folder.File("AppData");

    private string Documents => _folder.File("Documents");

    public void Dispose()
    {
        _folder.Dispose();
        _logs.Dispose();
    }

    [Fact]
    public void The_autosave_lives_in_the_local_application_data_folder_by_default()
    {
        var folders = FoldersWith(overrideValue: null);

        Assert.Equal(Path.Combine(LocalAppData, "LocalWhiteboard"), folders.AutosaveFolder);
    }

    [Fact]
    public void The_local_whiteboard_data_variable_moves_the_autosave_elsewhere_for_a_portable_setup_or_a_test()
    {
        var custom = _folder.File("portable");

        var folders = FoldersWith(custom);

        Assert.Equal(custom, folders.AutosaveFolder);
    }

    [Fact]
    public void An_empty_data_override_is_ignored()
    {
        var folders = FoldersWith(string.Empty);

        Assert.Equal(Path.Combine(LocalAppData, "LocalWhiteboard"), folders.AutosaveFolder);
    }

    [Fact]
    public void My_whiteboards_is_in_documents_and_is_not_created_until_it_is_needed()
    {
        var folders = FoldersWith(overrideValue: null);

        Assert.Equal(Path.Combine(Documents, "My Whiteboards"), folders.MyWhiteboardsFolder);
        Assert.Equal(Documents, folders.DocumentsFolder);
        Assert.False(Directory.Exists(folders.MyWhiteboardsFolder));
    }

    [Fact]
    public void Asking_for_my_whiteboards_to_save_into_creates_it()
    {
        Directory.CreateDirectory(Documents);
        var folders = FoldersWith(overrideValue: null);

        var saveFolder = folders.EnsureMyWhiteboardsFolder(Log);

        Assert.Equal(folders.MyWhiteboardsFolder, saveFolder);
        Assert.True(Directory.Exists(saveFolder));
        Assert.Empty(_logs.Entries);
    }

    [Fact]
    public void When_my_whiteboards_cannot_be_created_documents_itself_is_used()
    {
        Directory.CreateDirectory(Documents);
        File.WriteAllText(Path.Combine(Documents, "My Whiteboards"), "a file in the way");
        var folders = FoldersWith(overrideValue: null);

        var saveFolder = folders.EnsureMyWhiteboardsFolder(Log);

        Assert.Equal(Documents, saveFolder);
    }

    [Fact]
    public void Falling_back_to_documents_is_logged_as_a_warning_with_the_reason()
    {
        Directory.CreateDirectory(Documents);
        File.WriteAllText(Path.Combine(Documents, "My Whiteboards"), "a file in the way");
        var folders = FoldersWith(overrideValue: null);

        _ = folders.EnsureMyWhiteboardsFolder(Log);

        var warning = _logs.Single(LogLevel.Warning, "My Whiteboards could not be created");
        Assert.Equal(folders.MyWhiteboardsFolder, warning["Folder"]);
        Assert.Equal(Documents, warning["Fallback"]);
        Assert.IsType<IOException>(warning.Exception);
    }

    [Fact]
    public void The_real_users_folders_put_my_whiteboards_in_their_documents()
    {
        var folders = DataFolders.ForThisUser();

        Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), folders.DocumentsFolder);
        Assert.Equal(Path.Combine(folders.DocumentsFolder, "My Whiteboards"), folders.MyWhiteboardsFolder);
    }

    private DataFolders FoldersWith(string? overrideValue) => new(name => name == "LOCAL_WHITEBOARD_DATA" ? overrideValue : null, FakeSpecialFolder);

    private string FakeSpecialFolder(Environment.SpecialFolder folder) => folder switch
    {
        Environment.SpecialFolder.LocalApplicationData => LocalAppData,
        Environment.SpecialFolder.MyDocuments => Documents,
        _ => throw new ArgumentOutOfRangeException(nameof(folder), folder, "the data folders only use local application data and documents"),
    };
}
