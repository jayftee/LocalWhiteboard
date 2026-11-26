using System.Text.RegularExpressions;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Tests.Support;

namespace LocalWhiteboard.Persistence.Tests.Support;

/// <summary>Short ways for the tests to save objects to file text and to open file text again.</summary>
internal static partial class BoardFiles
{
    public static readonly BoardFileReader Reader = new(FakeTextMeasurer.Instance);

    public static string Save(params BoardObject[] objects) => BoardFileWriter.ToText(new BoardDocument(objects, TestBoards.NoAssets));

    public static string Save(BoardDocument document) => BoardFileWriter.ToText(document);

    public static BoardDocument Open(string json) => Reader.Read(json);

    public static IReadOnlyList<BoardObject> OpenObjects(string json) => Reader.Read(json).Objects;

    /// <summary>A board's file text with one object inside a hand-written file.</summary>
    public static string HandWritten(string objectJson) => "{\"format\":\"local-whiteboard\",\"objs\":[" + objectJson + "]}";

    /// <summary>Every object gets a new id when a file is read, so ids are left out when two saves are compared.</summary>
    public static string WithoutIds(string json) => IdLine().Replace(json, string.Empty);

    [GeneratedRegex("\"id\": \"[^\"]*\",?")]
    private static partial Regex IdLine();
}
