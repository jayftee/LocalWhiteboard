using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using LocalWhiteboard.Domain.Document;
using LocalWhiteboard.Domain.Objects;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// Writes a board file: JSON indented with 4 spaces, accents left readable, one pen point per line, and pictures as
/// <c>data:</c> URLs. It streams, handing its output on every 64 KB and after each picture, so a board with millions of
/// pen points is saved without holding the whole file in memory.
/// </summary>
public static class BoardFileWriter
{
    /// <summary>How much output the writer may hold before handing it on to the stream.</summary>
    internal const int FlushThreshold = 64 * 1024;

    /// <summary>Indented with 4 spaces, with accents left readable rather than escaped.</summary>
    internal static readonly JsonWriterOptions Options = new()
    {
        Indented = true,
        IndentCharacter = ' ',
        IndentSize = 4,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>The whole file as text, exactly as <see cref="Write"/> streams it.</summary>
    /// <param name="document">The board.</param>
    /// <returns>The file's text.</returns>
    public static string ToText(BoardDocument document)
    {
        using var buffer = new MemoryStream();
        Write(buffer, document);
        return Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    /// <summary>Writes the board to a stream as it goes. The stream is left open.</summary>
    /// <param name="output">Where the file goes.</param>
    /// <param name="document">The board.</param>
    public static void Write(Stream output, BoardDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        using var writer = new Utf8JsonWriter(output, Options);
        writer.WriteStartObject();
        writer.WriteString("format", BoardFile.FormatName);
        writer.WriteNumber("version", VersionFor(document));
        writer.WriteString("appUrl", BoardFile.AppUrl);
        var assetIds = WriteObjects(writer, document.Objects);
        WriteGroups(writer, document.Grouping);
        WriteAssets(writer, assetIds, document.Assets);
        WriteSettings(writer, document);
        writer.WriteEndObject();
        writer.Flush();
    }

    /// <summary>Hands the writer's output on to the stream once it holds <see cref="FlushThreshold"/> bytes or more.</summary>
    /// <param name="writer">The writer.</param>
    internal static void FlushIfLarge(Utf8JsonWriter writer)
    {
        if (writer.BytesPending >= FlushThreshold)
        {
            writer.Flush();
        }
    }

    /// <summary>The oldest version that holds everything on the board.</summary>
    private static int VersionFor(BoardDocument document) => document.Objects.Any(NeedsVersion2) ? 2 : 1;

    private static bool NeedsVersion2(BoardObject boardObject) =>
        boardObject is MultiLineObject || (boardObject is LinkObject { Attachments: var attachments } && attachments != default);

    private static List<string> WriteObjects(Utf8JsonWriter writer, IReadOnlyList<BoardObject> objects)
    {
        var assetIds = new List<string>();
        var writtenAssetIds = new HashSet<string>(StringComparer.Ordinal);
        writer.WriteStartArray("objs");
        foreach (var boardObject in objects)
        {
            ObjectWriter.Write(writer, boardObject);
            if (boardObject is PictureObject picture && writtenAssetIds.Add(picture.AssetId))
            {
                assetIds.Add(picture.AssetId);
            }

            FlushIfLarge(writer);
        }

        writer.WriteEndArray();
        return assetIds;
    }

    private static void WriteGroups(Utf8JsonWriter writer, Grouping grouping)
    {
        if (grouping.Groups.Count == 0)
        {
            return;
        }

        writer.WriteStartArray("groups");
        foreach (var group in grouping.Groups)
        {
            writer.WriteStartObject();
            writer.WriteString("id", group.Id.ToString());
            writer.WriteStartArray("members");
            foreach (var memberId in group.MemberIds)
            {
                writer.WriteStringValue(memberId.ToString());
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteAssets(Utf8JsonWriter writer, List<string> assetIds, IReadOnlyDictionary<string, byte[]> assets)
    {
        writer.WriteStartObject("assets");
        foreach (var id in assetIds)
        {
            if (assets.TryGetValue(id, out var bytes))
            {
                writer.WriteString(id, DataUrl.From(bytes));
                writer.Flush();
            }
        }

        writer.WriteEndObject();
    }

    private static void WriteSettings(Utf8JsonWriter writer, BoardDocument document)
    {
        writer.WriteStartObject("view");
        writer.WriteNumber("tx", ObjectWriter.Finite(document.View.PanX));
        writer.WriteNumber("ty", ObjectWriter.Finite(document.View.PanY));
        writer.WriteNumber("s", ObjectWriter.Finite(document.View.Scale));
        writer.WriteEndObject();

        writer.WriteString("bg", document.Look.Background);
        writer.WriteBoolean("dark", document.Look.Dark);
        if (document.Look.Snap)
        {
            writer.WriteBoolean("snap", true);
        }

        if (document.SourceFile is not null)
        {
            writer.WriteString("sourceFile", document.SourceFile);
        }

        if (document.Unsaved is { } unsaved)
        {
            writer.WriteBoolean("unsaved", unsaved);
        }

        if (document.SavedByNewerVersion)
        {
            writer.WriteBoolean("newerVersion", true);
        }
    }
}
