using System.Security.Cryptography;
using System.Text;

namespace LocalWhiteboard.Editor.Startup;

/// <summary>
/// The names that keep one copy of the app per data folder: a mutex marks the first copy, and a pipe carries later launches to
/// it. Copies with different data folders get different names, so a test copy with its own folder runs beside the real one.
/// </summary>
/// <param name="Mutex">The mutex's name, in the session's namespace.</param>
/// <param name="Pipe">The pipe's name.</param>
public sealed record InstanceNames(string Mutex, string Pipe)
{
    private const string Prefix = "LocalWhiteboard.";
    private const int IdLength = 16;

    /// <summary>The names for one data folder. The folder's case does not matter, as on Windows.</summary>
    /// <param name="dataFolder">The folder that holds the autosave.</param>
    /// <returns>The names.</returns>
    public static InstanceNames For(string dataFolder)
    {
        ArgumentNullException.ThrowIfNull(dataFolder);
#pragma warning disable CA1308 // The lower-case folder is hashed, so two spellings of one folder give the same names.
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dataFolder.ToLowerInvariant())))[..IdLength];
#pragma warning restore CA1308
        return new InstanceNames(@"Local\" + Prefix + id, Prefix + id);
    }
}
