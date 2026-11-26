using LocalWhiteboard.Editor.Pictures;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Persistence;
using Microsoft.UI;
using Microsoft.Windows.Storage.Pickers;

namespace LocalWhiteboard.App.Adapters;

/// <summary>The system's file pickers, all from the Windows App SDK, which can suggest a folder to start in.</summary>
/// <param name="window">The window the pickers belong to.</param>
internal sealed class FilePickers(WindowId window) : IFileDialogs
{
    /// <inheritdoc/>
    public async Task<IReadOnlyList<IExternalFile>> PickPicturesAsync()
    {
        var picker = new FileOpenPicker(window) { SuggestedStartLocation = PickerLocationId.PicturesLibrary };
        foreach (var extension in PictureFiles.Extensions)
        {
            picker.FileTypeFilter.Add(extension);
        }

        var pickedFiles = await picker.PickMultipleFilesAsync();
        return pickedFiles.Select(result => (IExternalFile)ExternalFile.At(result.Path)).ToArray();
    }

    /// <inheritdoc/>
    public async Task<string?> PickBoardToOpenAsync(string folder)
    {
        var picker = new FileOpenPicker(window) { SuggestedFolder = folder };
        picker.FileTypeFilter.Add(BoardFile.Extension);
        return (await picker.PickSingleFileAsync())?.Path;
    }

    /// <inheritdoc/>
    public async Task<string?> PickSaveFileAsync(SaveFileChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var picker = new FileSavePicker(window)
        {
            SuggestedFolder = choice.Folder,
            SuggestedFileName = choice.SuggestedName,
            DefaultFileExtension = choice.Extension,
        };
        picker.FileTypeChoices.Add(choice.Description, [choice.Extension]);
        return (await picker.PickSaveFileAsync())?.Path;
    }
}
