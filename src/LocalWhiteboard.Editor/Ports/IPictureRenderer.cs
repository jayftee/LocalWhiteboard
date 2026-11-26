namespace LocalWhiteboard.Editor.Ports;

/// <summary>Draws objects onto a PNG picture.</summary>
public interface IPictureRenderer
{
    /// <summary>Draws the objects as the request lays them out.</summary>
    /// <param name="request">What to draw, and how.</param>
    /// <returns>The encoded PNG.</returns>
    Task<byte[]> RenderPngAsync(PictureRequest request);
}
