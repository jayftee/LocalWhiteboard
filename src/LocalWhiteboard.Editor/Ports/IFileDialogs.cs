namespace LocalWhiteboard.Editor.Ports;

/// <summary>The system's file pickers.</summary>
public interface IFileDialogs
{
    /// <summary>Lets the person pick one or more pictures (see <see cref="Pictures.PictureFiles.Extensions"/>).</summary>
    /// <returns>The files picked, or none when the picker was cancelled.</returns>
    Task<IReadOnlyList<IExternalFile>> PickPicturesAsync();

    /// <summary>Lets the person pick a board file to open.</summary>
    /// <param name="folder">The folder the picker opens in.</param>
    /// <returns>The full path of the file picked, or null when the picker was cancelled.</returns>
    Task<string?> PickBoardToOpenAsync(string folder);

    /// <summary>Lets the person choose where to save a file.</summary>
    /// <param name="choice">How the picker starts.</param>
    /// <returns>The full path chosen, or null when the picker was cancelled.</returns>
    Task<string?> PickSaveFileAsync(SaveFileChoice choice);
}
