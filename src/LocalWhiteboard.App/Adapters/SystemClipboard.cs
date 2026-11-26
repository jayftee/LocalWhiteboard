using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using LocalWhiteboard.App.Platform;
using LocalWhiteboard.Editor.Ports;
using Microsoft.Extensions.Logging;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Streams;

namespace LocalWhiteboard.App.Adapters;

/// <summary>The Windows clipboard: text, pictures and files.</summary>
/// <param name="log">Where a picture that could not be handed to Windows is logged.</param>
internal sealed class SystemClipboard(ILogger log) : IClipboard, IDisposable
{
    private InMemoryRandomAccessStream? _lastPicture;

    /// <inheritdoc/>
    public void SetText(string text)
    {
        var package = new DataPackage();
        package.SetText(text);
        Clipboard.SetContent(package);
    }

    /// <inheritdoc/>
    public async Task SetPictureAsync(byte[] pngBytes)
    {
        var picture = new InMemoryRandomAccessStream();
        await picture.WriteAsync(pngBytes.AsBuffer());
        picture.Seek(0);
        var package = new DataPackage();
        package.SetBitmap(RandomAccessStreamReference.CreateFromStream(picture));
        Clipboard.SetContent(package);
        Flush();
        _lastPicture?.Dispose();
        _lastPicture = picture;
    }

    /// <inheritdoc/>
    public async Task<ClipboardContent> ReadAsync()
    {
        var view = Clipboard.GetContent();
        return new ClipboardContent
        {
            Picture = await PictureOnAsync(view),
            Files = await FilesOnAsync(view),
            Text = view.Contains(StandardDataFormats.Text) ? await view.GetTextAsync() : null,
        };
    }

    /// <summary>Lets go of the last picture put on the clipboard; the system has its own copy once flushed.</summary>
    public void Dispose() => _lastPicture?.Dispose();

    private static async Task<ReadOnlyMemory<byte>?> PictureOnAsync(DataPackageView view)
    {
        if (view.Contains(StandardDataFormats.Bitmap) == false)
        {
            return null;
        }

        using var picture = await (await view.GetBitmapAsync()).OpenReadAsync();
        using var memory = new MemoryStream();
        await picture.AsStreamForRead().CopyToAsync(memory);
        return memory.ToArray();
    }

    private static async Task<IReadOnlyList<IExternalFile>?> FilesOnAsync(DataPackageView view)
    {
        if (view.Contains(StandardDataFormats.StorageItems) == false)
        {
            return null;
        }

        return ExternalFile.AllOf(await view.GetStorageItemsAsync());
    }

    /// <summary>
    /// Hands the clipboard's content to Windows, so that a copied picture outlives the app. When that fails, the picture stays
    /// on the clipboard for as long as the app runs, and the failure is logged.
    /// </summary>
    private void Flush()
    {
        try
        {
            Clipboard.Flush();
        }
#pragma warning disable CA1031 // The picture is already on the clipboard; however handing it over fails, the copy has worked.
        catch (Exception failure)
#pragma warning restore CA1031
        {
            log.ClipboardNotFlushed(failure);
        }
    }
}
