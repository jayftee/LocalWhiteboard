using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Domain.Text;

namespace LocalWhiteboard.Persistence;

/// <summary>
/// Builds one object from one entry of the file's <c>objs</c> array, or nothing when the entry is unknown or damaged.
/// An object keeps the id the caller gives it, which is the one in the file when that is usable, or gets a fresh one.
/// </summary>
internal sealed class ObjectReader(ITextMeasurer measurer)
{
    private const float DefaultLineWidth = 4f;
    private const float DefaultFontSize = 18f;
    private const float DefaultNoteSize = 180f;
    private const float DefaultPictureSize = 100f;

    /// <summary>Builds the object an entry describes.</summary>
    /// <param name="entry">One entry of the <c>objs</c> array.</param>
    /// <param name="id">The object's id, or null for a fresh one.</param>
    /// <returns>The object, or null for an unknown type or kind, a stroke with no points or a damaged one, or a picture with no asset id.</returns>
    /// <exception cref="FormatException">A required value is missing or unreadable.</exception>
    public BoardObject? Read(ObjectEntry entry, Guid? id) => entry.Text("type") switch
    {
        "stroke" => ReadStroke(entry, id),
        "shape" => ReadShape(entry, id),
        "text" => ReadText(entry, id),
        "note" => ReadNote(entry, id),
        "image" => ReadPicture(entry, id),
        _ => null,
    };

    private static Rgb ColourOf(ObjectEntry entry) => Rgb.Parse(entry.Text("color") ?? throw new FormatException("Missing colour."));

    private static StrokeObject? ReadStroke(ObjectEntry entry, Guid? id)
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
        return new StrokeObject(appearance, points, id, entry.Angle());
    }

    private static SpanObject? ReadShape(ObjectEntry entry, Guid? id)
    {
        if (FileNames.ShapeKindNamed(entry.Text("kind")) is not { } kind)
        {
            return null;
        }

        var corners = new ShapeCorners(entry.RequiredNumber("x1"), entry.RequiredNumber("y1"), entry.RequiredNumber("x2"), entry.RequiredNumber("y2"));
        var appearance = new ShapeAppearance(ColourOf(entry), entry.Number("width", DefaultLineWidth), entry.Truthy("fill"));
        var shape = MultiLineObject.IsMultiLineKind(kind)
            ? ReadMultiLine(entry, kind, corners, appearance, id)
            : SpanObject.Of(kind, corners, appearance, id, entry.Angle());
        return shape is LinkObject link ? link.WithAttachments(new EndAttachments(entry.From, entry.To)) : shape;
    }

    private static MultiLineObject? ReadMultiLine(ObjectEntry entry, ShapeKind kind, ShapeCorners ends, ShapeAppearance appearance, Guid? id)
    {
        if (entry.HasDamagedPoints)
        {
            return null;
        }

        (float X, float Y)[] betweenNodes = [.. (entry.Points ?? []).Select(point => (point.X, point.Y))];
        return new MultiLineObject(kind, ends, betweenNodes, appearance, id);
    }

    private static NoteObject ReadNote(ObjectEntry entry, Guid? id)
    {
        var appearance = new NoteAppearance(ColourOf(entry), entry.Number("size", DefaultFontSize), entry.Style());
        return new NoteObject(entry.Text("text") ?? string.Empty, FrameOf(entry, DefaultNoteSize), appearance, id, entry.Angle());
    }

    private static PictureObject? ReadPicture(ObjectEntry entry, Guid? id) =>
        entry.Text("aid") is { } assetId ? new PictureObject(assetId, FrameOf(entry, DefaultPictureSize), id, entry.Angle()) : null;

    private static Bounds FrameOf(ObjectEntry entry, float defaultSize) =>
        new(entry.RequiredNumber("x"), entry.RequiredNumber("y"), entry.Number("w", defaultSize), entry.Number("h", defaultSize));

    private TextObject ReadText(ObjectEntry entry, Guid? id)
    {
        var block = new TextBlock(entry.Text("text") ?? string.Empty, entry.RequiredNumber("x"), entry.RequiredNumber("y"), entry.Number("w", 0f));
        var appearance = new TextAppearance(ColourOf(entry), entry.Number("size", DefaultFontSize), entry.Style());
        return new TextObject(block, appearance, measurer, id, entry.Angle());
    }
}
