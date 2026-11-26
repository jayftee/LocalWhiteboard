using System.Globalization;
using System.Security.Cryptography;

namespace LocalWhiteboard.Domain.Document;

/// <summary>
/// The pictures' encoded bytes, keyed by a hash of those bytes, so identical pictures are stored once. It holds pictures that
/// were removed from the board too, for undo, until the board releases them.
/// </summary>
internal sealed class AssetStore
{
    private readonly Dictionary<string, byte[]> _assets = [];

    /// <summary>Gets the bytes by asset id.</summary>
    public IReadOnlyDictionary<string, byte[]> All => _assets;

    /// <summary>Gets the total encoded size of every picture held, on the board or not.</summary>
    public long TotalBytes { get; private set; }

    /// <summary>The id the bytes are stored under.</summary>
    /// <param name="bytes">The encoded picture.</param>
    /// <returns>The SHA-256 of the bytes, in upper-case hex.</returns>
    public static string IdOf(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    /// <summary>Whether storing the bytes would take the pictures held past the limit.</summary>
    /// <param name="bytes">The encoded picture.</param>
    /// <returns>True when they are new and there is no room for them.</returns>
    public bool NeedsRoomFor(byte[] bytes) => _assets.ContainsKey(IdOf(bytes)) == false && TotalBytes + bytes.Length > BoardLimits.MaxPictureBytes;

    /// <summary>Stores the bytes, unless identical bytes are held already.</summary>
    /// <param name="bytes">The encoded picture.</param>
    /// <returns>Their id.</returns>
    public string Add(byte[] bytes)
    {
        var id = IdOf(bytes);
        if (_assets.TryAdd(id, bytes))
        {
            TotalBytes += bytes.Length;
        }

        return id;
    }

    /// <summary>Forgets every picture held and holds the given ones instead.</summary>
    /// <param name="assets">The bytes by asset id.</param>
    public void Replace(IReadOnlyDictionary<string, byte[]> assets)
    {
        _assets.Clear();
        TotalBytes = 0;
        foreach (var (id, bytes) in assets)
        {
            _assets[id] = bytes;
            TotalBytes += bytes.Length;
        }
    }

    /// <summary>The ids held that are not among the given ones.</summary>
    /// <param name="keptIds">The ids to leave out.</param>
    /// <returns>The other ids.</returns>
    public IReadOnlySet<string> IdsOtherThan(IReadOnlySet<string> keptIds) => _assets.Keys.Where(id => keptIds.Contains(id) == false).ToHashSet();

    /// <summary>Forgets the pictures.</summary>
    /// <param name="ids">Their ids.</param>
    public void Release(IEnumerable<string> ids)
    {
        foreach (var id in ids)
        {
            if (_assets.Remove(id, out var bytes))
            {
                TotalBytes -= bytes.Length;
            }
        }
    }

    /// <summary>The total encoded size of the pictures held under the ids.</summary>
    /// <param name="ids">The ids; any not held count nothing.</param>
    /// <returns>Their size in bytes.</returns>
    public long BytesOf(IEnumerable<string> ids) => ids.Sum(id => _assets.TryGetValue(id, out var bytes) ? bytes.LongLength : 0L);

    /// <summary>
    /// Why the picture cannot be put on the board, in plain words, or null when it can. A picture already on the board costs
    /// nothing more, and pictures removed from the board do not count.
    /// </summary>
    /// <param name="bytes">The encoded picture.</param>
    /// <param name="idsOnBoard">The ids of the pictures on the board now.</param>
    /// <returns>Why not, or null.</returns>
    public string? Refusal(byte[] bytes, IReadOnlySet<string> idsOnBoard)
    {
        if (bytes.Length > BoardLimits.MaxSinglePictureBytes)
        {
            return string.Format(
                CultureInfo.CurrentCulture,
                "This picture is {0}, and {1} is the most one picture can be. Use a smaller one.",
                BoardLimits.Describe(bytes.Length),
                BoardLimits.Describe(BoardLimits.MaxSinglePictureBytes));
        }

        if (idsOnBoard.Contains(IdOf(bytes)))
        {
            return null;
        }

        var onBoard = BytesOf(idsOnBoard);
        return onBoard + bytes.Length > BoardLimits.MaxPictureBytes
            ? string.Format(
                CultureInfo.CurrentCulture,
                "The pictures on this board already take {0}, and {1} is the most a board can hold. Remove a picture first.",
                BoardLimits.Describe(onBoard),
                BoardLimits.Describe(BoardLimits.MaxPictureBytes))
            : null;
    }
}
