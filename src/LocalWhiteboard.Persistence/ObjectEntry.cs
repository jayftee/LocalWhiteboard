using System.Text.Json;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// One JSON object of the file, read in a single pass: its plain values by key, and its pen points parsed straight off
/// the reader, so a stroke's points never become a tree. Reads are lenient: a missing key, or one of the wrong kind,
/// gives the default.
/// </summary>
internal sealed class ObjectEntry
{
    private const float DefaultPressure = 0.5f;

    private readonly Dictionary<string, Value> _values = new(StringComparer.Ordinal);

    private ObjectEntry()
    {
    }

    /// <summary>Gets the pen points under <c>pts</c>, or null when there is no array of points or one of them is damaged.</summary>
    public PenPoint[]? Points { get; private set; }

    /// <summary>Gets a value indicating whether there is a <c>pts</c> value that could not be read as points.</summary>
    public bool HasDamagedPoints { get; private set; }

    /// <summary>Gets what the first end of a line or arrow is attached to, or null when <c>from</c> is missing or damaged.</summary>
    public Attachment? From { get; private set; }

    /// <summary>Gets what the second end of a line or arrow is attached to, or null when <c>to</c> is missing or damaged.</summary>
    public Attachment? To { get; private set; }

    /// <summary>Gets the id written in the entry, or null when it is missing or not an id.</summary>
    public Guid? Id => _values.TryGetValue("id", out var value) && value.Unreadable is false && Guid.TryParse(value.Text, out var id) ? id : null;

    /// <summary>Reads one JSON object, leaving the reader on its end.</summary>
    /// <param name="reader">The reader, on the object's start.</param>
    /// <returns>The object's values.</returns>
    /// <exception cref="JsonException">The JSON itself is broken.</exception>
    public static ObjectEntry Read(ref Utf8JsonReader reader)
    {
        var entry = new ObjectEntry();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            var key = TextOf(ref reader);
            reader.Read();
            if (key is null)
            {
                reader.Skip();
            }
            else if (key is "from" or "to" && reader.TokenType == JsonTokenType.StartObject)
            {
                entry.Attach(key, AttachmentOf(Read(ref reader)));
            }
            else if (key == "pts" && reader.TokenType == JsonTokenType.StartArray)
            {
                entry.Points = ReadPoints(ref reader);
                entry.HasDamagedPoints = entry.Points is null;
                entry._values.Remove(key);
            }
            else
            {
                entry._values[key] = ReadValue(ref reader);
                entry.Points = key == "pts" ? null : entry.Points;
                entry.HasDamagedPoints = key == "pts" || entry.HasDamagedPoints;
            }
        }

        return entry;
    }

    /// <summary>A text value.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The text, or null when it is missing or not text.</returns>
    /// <exception cref="FormatException">The text is not valid UTF-8.</exception>
    public string? Text(string key) => _values.TryGetValue(key, out var value) && value.Unreadable ? throw new FormatException($"Unreadable text '{key}'.") : value.Text;

    /// <summary>A true or false value.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The value, or null when it is missing or not <c>true</c> or <c>false</c>.</returns>
    public bool? Flag(string key) => _values.TryGetValue(key, out var value) ? value.Flag : null;

    /// <summary>A value that counts as true when it is <c>true</c> or any text that is not empty, as the web version wrote it.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the value counts as true.</returns>
    public bool Truthy(string key) => Flag(key) == true || string.IsNullOrEmpty(Text(key)) == false;

    /// <summary>A number that may be left out.</summary>
    /// <param name="key">The key.</param>
    /// <param name="fallback">The value when it is missing or not a number.</param>
    /// <returns>The number.</returns>
    public float Number(string key, float fallback) => TryNumber(key) ?? fallback;

    /// <summary>A number that must be there.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The number.</returns>
    /// <exception cref="FormatException">The number is missing or is not a number.</exception>
    public float RequiredNumber(string key) => TryNumber(key) ?? throw new FormatException($"Missing number '{key}'.");

    /// <summary>The object's angle in radians, from the degrees in the file. Missing, or not a number, means not rotated.</summary>
    /// <returns>The angle in radians.</returns>
    public float Angle() => (float)(Number("angle", 0f) * Math.PI / 180.0);

    /// <summary>Bold, italic, underline and alignment; anything missing or unreadable is plain and left-aligned.</summary>
    /// <returns>The style.</returns>
    public TextStyle Style() => new(Flag("bold") == true, Flag("italic") == true, Flag("underline") == true, FileNames.TextAlignNamed(Text("align")));

    private static Attachment? AttachmentOf(ObjectEntry end) =>
        end.Id is { } objectId && FileNames.AnchorSideNamed(end._values.GetValueOrDefault("at").Text) is { } side
            ? new Attachment(objectId, side)
            : null;

    private static Value ReadValue(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return TextOf(ref reader) is { } text ? new Value(Text: text) : new Value(Unreadable: true);
            case JsonTokenType.Number:
                return new Value(Number: reader.TryGetDouble(out var number) ? (float)number : null);
            case JsonTokenType.True or JsonTokenType.False:
                return new Value(Flag: reader.GetBoolean());
            default:
                reader.Skip();
                return default;
        }
    }

    /// <summary>Each point is <c>[x, y]</c> or <c>[x, y, pressure]</c>; numbers past the third are ignored. One damaged point spoils them all.</summary>
    private static PenPoint[]? ReadPoints(ref Utf8JsonReader reader)
    {
        var points = new List<PenPoint>();
        var damaged = false;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType == JsonTokenType.StartArray && ReadPoint(ref reader) is { } point)
            {
                points.Add(point);
            }
            else
            {
                reader.Skip();
                damaged = true;
            }
        }

        return damaged ? null : [.. points];
    }

    /// <summary>Reads one point, leaving the reader on its end, or on the first value that is not a number.</summary>
    private static PenPoint? ReadPoint(ref Utf8JsonReader reader)
    {
        Span<float> values = [0f, 0f, DefaultPressure];
        var count = 0;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.Number || reader.TryGetDouble(out var number) == false)
            {
                SkipToEndOfPoint(ref reader);
                return null;
            }

            if (count < values.Length)
            {
                values[count] = (float)number;
            }

            count++;
        }

        return count < 2 ? null : new PenPoint(values[0], values[1], values[2]);
    }

    /// <summary>The string the reader is on, or null when its bytes are not valid UTF-8.</summary>
    private static string? TextOf(ref Utf8JsonReader reader)
    {
        try
        {
            return reader.GetString();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static void SkipToEndOfPoint(ref Utf8JsonReader reader)
    {
        var depth = reader.CurrentDepth;
        do
        {
            reader.Skip();
        }
        while (reader.Read() && (reader.TokenType != JsonTokenType.EndArray || reader.CurrentDepth >= depth));
    }

    private void Attach(string key, Attachment? attachment)
    {
        if (key == "from")
        {
            From = attachment;
        }
        else
        {
            To = attachment;
        }
    }

    private float? TryNumber(string key) => _values.TryGetValue(key, out var value) ? value.Number : null;

    /// <summary>A plain value: one of its parts is set, or none for null, an array or an object; text that is not valid UTF-8 is unreadable.</summary>
    private readonly record struct Value(string? Text = null, float? Number = null, bool? Flag = null, bool Unreadable = false);
}
