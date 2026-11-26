using LocalWhiteboard.Editor.Ports;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>A renderer that keeps each request and returns some bytes for it, or throws when told to.</summary>
internal sealed class FakePictureRenderer : IPictureRenderer
{
    public List<PictureRequest> Requests { get; } = [];

    public Exception? Failure { get; set; }

    public Task<byte[]> RenderPngAsync(PictureRequest request)
    {
        Requests.Add(request);
        return Failure is { } failure ? Task.FromException<byte[]>(failure) : Task.FromResult(new byte[] { 0x89, 0x50, 0x4e, 0x47 });
    }
}
