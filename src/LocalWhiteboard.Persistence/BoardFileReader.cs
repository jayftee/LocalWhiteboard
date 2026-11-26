using System.Text;
using System.Text.Json;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Text;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// Opens a board file. It reads one object at a time instead of building a tree of the whole file, so a board with
/// millions of pen points opens without needing hundreds of bytes of memory per point. It is lenient: unknown keys are
/// skipped, a damaged object is left out and counted, and a missing or unreadable optional value takes its default.
/// </summary>
public sealed class BoardFileReader
{
    private const int MaxDepth = 32;
    private const string NotABoard = "This file is not a Local Whiteboard board.";

    private readonly ObjectReader _objectReader;

    /// <summary>Initializes a new instance of the <see cref="BoardFileReader"/> class.</summary>
    /// <param name="measurer">What measures the texts it reads (ADR 0003).</param>
    public BoardFileReader(ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(measurer);
        _objectReader = new ObjectReader(measurer);
    }

    /// <summary>Opens a board from the file's text.</summary>
    /// <param name="json">The file's text.</param>
    /// <returns>The board.</returns>
    /// <exception cref="FormatException">The text is not a board file.</exception>
    public BoardDocument Read(string json) => Read(Encoding.UTF8.GetBytes(json));

    /// <summary>Opens a board from the file's bytes.</summary>
    /// <param name="utf8">The file's bytes, in UTF-8.</param>
    /// <returns>The board.</returns>
    /// <exception cref="FormatException">The data is not a board file.</exception>
    public BoardDocument Read(ReadOnlyMemory<byte> utf8)
    {
        try
        {
            return ReadDocument(utf8.Span);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw new FormatException("This is not a valid whiteboard file (" + ex.Message + ").", ex);
        }
    }

    private static void ReadAssets(ref Utf8JsonReader reader, DocumentParts parts)
    {
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var id = reader.GetString()!;
            reader.Read();
            if (reader.TokenType == JsonTokenType.String && DataUrl.BytesOf(reader.GetString()!) is { } bytes)
            {
                parts.AddAsset(id, bytes);
            }
            else
            {
                reader.Skip();
            }
        }
    }

    private static BoardView ReadView(ref Utf8JsonReader reader)
    {
        var entry = ObjectEntry.Read(ref reader);
        return new BoardView(entry.Number("tx", 0f), entry.Number("ty", 0f), Math.Clamp(entry.Number("s", 1f), BoardView.MinScale, BoardView.MaxScale));
    }

    private static string? TextValue(ref Utf8JsonReader reader) => reader.TokenType == JsonTokenType.String ? reader.GetString() : null;

    private static bool? FlagValue(ref Utf8JsonReader reader) => reader.TokenType switch
    {
        JsonTokenType.True => true,
        JsonTokenType.False => false,
        _ => null,
    };

    private BoardDocument ReadDocument(ReadOnlySpan<byte> utf8)
    {
        var reader = new Utf8JsonReader(utf8, new JsonReaderOptions { MaxDepth = MaxDepth });
        if (reader.Read() == false || reader.TokenType != JsonTokenType.StartObject)
        {
            throw new FormatException(NotABoard);
        }

        var parts = new DocumentParts();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var name = reader.GetString();
            reader.Read();
            ReadProperty(ref reader, name, parts);
        }

        return parts.Format == BoardFile.FormatName ? parts.ToDocument() : throw new FormatException(NotABoard);
    }

    private void ReadProperty(ref Utf8JsonReader reader, string? name, DocumentParts parts)
    {
        switch (name)
        {
            case "format": parts.Format = TextValue(ref reader); break;
            case "bg": parts.Background = TextValue(ref reader); break;
            case "sourceFile": parts.SourceFile = TextValue(ref reader); break;
            case "dark": parts.Dark = FlagValue(ref reader); break;
            case "snap": parts.Snap = FlagValue(ref reader) == true; break;
            case "unsaved": parts.Unsaved = FlagValue(ref reader); break;
            case "objs" when reader.TokenType == JsonTokenType.StartArray: ReadObjects(ref reader, parts); break;
            case "assets" when reader.TokenType == JsonTokenType.StartObject: ReadAssets(ref reader, parts); break;
            case "view" when reader.TokenType == JsonTokenType.StartObject: parts.View = ReadView(ref reader); break;
            default: reader.Skip(); break;
        }
    }

    /// <summary>The reader is on the array's start. Each object is parsed on its own and then let go.</summary>
    private void ReadObjects(ref Utf8JsonReader reader, DocumentParts parts)
    {
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                reader.Skip();
                parts.SkipObject();
                continue;
            }

            var boardObject = ReadObject(ObjectEntry.Read(ref reader));
            if (boardObject is null)
            {
                parts.SkipObject();
            }
            else
            {
                parts.AddObject(boardObject);
            }
        }
    }

    private BoardObject? ReadObject(ObjectEntry entry)
    {
        try
        {
            return _objectReader.Read(entry);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            return null;
        }
    }

    private sealed class DocumentParts
    {
        private readonly List<BoardObject> _objects = [];
        private readonly Dictionary<string, byte[]> _assets = new(StringComparer.Ordinal);
        private int _skippedObjects;

        public string? Format { get; set; }

        public string? Background { get; set; }

        public string? SourceFile { get; set; }

        public bool? Dark { get; set; }

        public bool Snap { get; set; }

        public bool? Unsaved { get; set; }

        public BoardView View { get; set; } = BoardView.Default;

        public void AddObject(BoardObject boardObject) => _objects.Add(boardObject);

        public void SkipObject() => _skippedObjects++;

        public void AddAsset(string id, byte[] bytes) => _assets[id] = bytes;

        public BoardDocument ToDocument() => new(_objects, _assets)
        {
            View = View,
            Look = new BoardLook(Background ?? BoardLook.DefaultBackground, Dark ?? false, Snap),
            SourceFile = SourceFile,
            Unsaved = Unsaved,
            SkippedObjects = _skippedObjects,
        };
    }
}
