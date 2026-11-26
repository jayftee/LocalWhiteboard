using LocalWhiteboard.Editor.Ports;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>File pickers that return what a test lined up: the files the person picks, or nothing when they cancel.</summary>
internal sealed class FakeFileDialogs : IFileDialogs
{
    public IReadOnlyList<IExternalFile> PicturesToPick { get; set; } = [];

    public Exception? Failure { get; set; }

    public int PickersOpened { get; private set; }

    /// <summary>Gets or sets the board file the open picker gives, or null for a cancelled picker.</summary>
    public string? BoardToOpen { get; set; }

    /// <summary>Gets or sets the path the save picker gives, or null for a cancelled picker.</summary>
    public string? SavePath { get; set; }

    public List<string> OpenFolders { get; } = [];

    public List<SaveFileChoice> SaveChoices { get; } = [];

    public Task<IReadOnlyList<IExternalFile>> PickPicturesAsync()
    {
        PickersOpened++;
        return Failure is { } failure ? Task.FromException<IReadOnlyList<IExternalFile>>(failure) : Task.FromResult(PicturesToPick);
    }

    public Task<string?> PickBoardToOpenAsync(string folder)
    {
        OpenFolders.Add(folder);
        return Task.FromResult(BoardToOpen);
    }

    public Task<string?> PickSaveFileAsync(SaveFileChoice choice)
    {
        SaveChoices.Add(choice);
        return Task.FromResult(SavePath);
    }
}
