using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// Everything a board file holds: the objects, the groups joining them, the pictures they show, the view and look the board was left with, and, in
/// the autosave only, the file the board belongs to. Opening a file gives one; saving writes one.
/// </summary>
/// <param name="Objects">The objects, bottom first.</param>
/// <param name="Assets">Picture bytes by asset id. Only the pictures that objects show are written.</param>
public sealed record BoardDocument(IReadOnlyList<BoardObject> Objects, IReadOnlyDictionary<string, byte[]> Assets)
{
    /// <summary>Gets the groups joining the objects.</summary>
    public Grouping Grouping { get; init; } = Grouping.None;

    /// <summary>Gets where the board was panned to and how far it was zoomed.</summary>
    public BoardView View { get; init; } = BoardView.Default;

    /// <summary>Gets the background, dark board and snap settings.</summary>
    public BoardLook Look { get; init; } = BoardLook.Default;

    /// <summary>Gets, in the autosave only, the file this board was opened from or saved to; null in a board file.</summary>
    public string? SourceFile { get; init; }

    /// <summary>Gets, in the autosave only, whether the board has changes that are not in <see cref="SourceFile"/>; null when unknown.</summary>
    public bool? Unsaved { get; init; }

    /// <summary>
    /// Gets a value indicating whether a newer version of the app saved the board, so that what was read may not be all of
    /// it. Writing such a document gives it a version higher than the app understands, which keeps the mark in the autosave.
    /// </summary>
    public bool SavedByNewerVersion { get; init; }

    /// <summary>
    /// Gets how many entries in the file were damaged or unknown, and left out when it was opened: objects, and groups that
    /// were damaged or did not hold up.
    /// </summary>
    public int SkippedObjects { get; init; }
}
