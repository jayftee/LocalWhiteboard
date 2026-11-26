using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Editor.Pictures;

namespace LocalWhiteboard.Editor.Ports;

/// <summary>What a picture of objects shows, and how it is laid out.</summary>
/// <param name="Objects">The objects to draw, bottom first.</param>
/// <param name="Layout">The picture's size, scale and offset.</param>
/// <param name="Assets">The pictures' encoded bytes by asset id.</param>
public sealed record PictureRequest(IReadOnlyList<BoardObject> Objects, PictureLayout Layout, IReadOnlyDictionary<string, byte[]> Assets)
{
    /// <summary>Gets a value indicating whether the picture is drawn on the dark board, where black ink shows as white.</summary>
    public bool DarkBoard { get; init; }
}
