using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Text;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// Builds one object from one entry of the file's <c>objs</c> array, or nothing when the entry is unknown or damaged.
/// Every object gets a fresh id: nothing refers to the ids stored in a file.
/// </summary>
internal sealed class ObjectReader(ITextMeasurer measurer)
{
    private const float DefaultLineWidth = 4f;
    private const float DefaultFontSize = 18f;
    private const float DefaultNoteSize = 180f;
    private const float DefaultPictureSize = 100f;

    /// <summary>Builds the object an entry describes.</summary>
    /// <param name="entry">One entry of the <c>objs</c> array.</param>
    /// <returns>The object, or null for an unknown type or kind, a stroke with no points or a damaged one, or a picture with no asset id.</returns>
    /// <exception cref="FormatException">A required value is missing or unreadable.</exception>
    public BoardObject? Read(ObjectEntry entry) => entry.Text("type") switch
    {
        "stroke" => ReadStroke(entry),
        "shape" => ReadShape(entry),
        "text" => ReadText(entry),
        "note" => ReadNote(entry),
        "image" => ReadPicture(entry),
        _ => null,
    };

    private static Rgb ColourOf(ObjectEntry entry) => Rgb.Parse(entry.Text("color") ?? throw new FormatException("Missing colour."));

    private static StrokeObject? ReadStroke(ObjectEntry entry)
    {
        if (entry.Points is not { Length: > 0 } points)
        {
            return null;
        }

        var appearance = new StrokeAppearance(
            FileNames.StrokeToolNamed(entry.Text("tool")),
            ColourOf(entry),
            entry.Number("width", DefaultLineWidth),
            entry.Flag("pressure") ?? false);
        return new StrokeObject(appearance, points, null, entry.Angle());
    }

    private static ShapeObject? ReadShape(ObjectEntry entry)
    {
        if (FileNames.ShapeKindNamed(entry.Text("kind")) is not { } kind)
        {
            return null;
        }

        var corners = new ShapeCorners(entry.RequiredNumber("x1"), entry.RequiredNumber("y1"), entry.RequiredNumber("x2"), entry.RequiredNumber("y2"));
        var appearance = new ShapeAppearance(ColourOf(entry), entry.Number("width", DefaultLineWidth), entry.Truthy("fill"));
        return new ShapeObject(kind, corners, appearance, null, entry.Angle());
    }

    private static NoteObject ReadNote(ObjectEntry entry)
    {
        var appearance = new NoteAppearance(ColourOf(entry), entry.Number("size", DefaultFontSize), entry.Style());
        return new NoteObject(entry.Text("text") ?? string.Empty, FrameOf(entry, DefaultNoteSize), appearance, null, entry.Angle());
    }

    private static PictureObject? ReadPicture(ObjectEntry entry) =>
        entry.Text("aid") is { } assetId ? new PictureObject(assetId, FrameOf(entry, DefaultPictureSize), null, entry.Angle()) : null;

    private static Bounds FrameOf(ObjectEntry entry, float defaultSize) =>
        new(entry.RequiredNumber("x"), entry.RequiredNumber("y"), entry.Number("w", defaultSize), entry.Number("h", defaultSize));

    private TextObject ReadText(ObjectEntry entry)
    {
        var block = new TextBlock(entry.Text("text") ?? string.Empty, entry.RequiredNumber("x"), entry.RequiredNumber("y"), entry.Number("w", 0f));
        var appearance = new TextAppearance(ColourOf(entry), entry.Number("size", DefaultFontSize), entry.Style());
        return new TextObject(block, appearance, measurer, null, entry.Angle());
    }
}
