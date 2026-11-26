using LocalWhiteboard.Domain.Tests.Support;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>
/// A private data folder and Documents folder under the system's temporary folder, made only when something is written to
/// them, and deleted with everything in them at the end of the test.
/// </summary>
internal sealed class TestFolders : IDisposable
{
    public static readonly BoardFileReader Reader = new(FakeTextMeasurer.Instance);

    public TestFolders()
    {
        DataFolders = new DataFolders(_ => DataFolder, folder => folder == Environment.SpecialFolder.MyDocuments ? Documents : Path.Combine(Root, "AppData"));
        Autosave = new AutosaveStore(DataFolder, Reader, NullLogger.Instance);
    }

    public string Root { get; } = Path.Combine(Path.GetTempPath(), "local-whiteboard-editor-tests-" + Guid.NewGuid().ToString("N"));

    public string DataFolder => Path.Combine(Root, "data");

    public string Documents => Path.Combine(Root, "Documents");

    public DataFolders DataFolders { get; }

    /// <summary>Gets a store on the same autosave the session writes, for the tests to put one there or read it back.</summary>
    public AutosaveStore Autosave { get; }

    public static BoardDocument Read(string path) => Reader.Read(File.ReadAllBytes(path));

    /// <summary>A path in a folder of its own under the root, which is created.</summary>
    public string NewFile(string folder, string name) => Path.Combine(Directory.CreateDirectory(Path.Combine(Root, folder)).FullName, name);

    /// <summary>Saves a board file and gives its path.</summary>
    public string SaveBoard(string folder, string name, BoardDocument board)
    {
        var path = NewFile(folder, name);
        File.WriteAllText(path, BoardFileWriter.ToText(board));
        return path;
    }

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }
}
