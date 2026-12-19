using System.Globalization;
using System.Text.Json;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Persistence;

/// <summary>Writes one object as one entry of the file's <c>objs</c> array. Optional keys are written only when they differ from the default.</summary>
internal static class ObjectWriter
{
    private const int LongestNumber = 32;

    /// <summary>Writes the object as a JSON object, with its id first.</summary>
    /// <param name="writer">The writer, inside the <c>objs</c> array.</param>
    /// <param name="boardObject">The object.</param>
    public static void Write(Utf8JsonWriter writer, BoardObject boardObject)
    {
        writer.WriteStartObject();
        writer.WriteString("id", boardObject.Id.ToString());
        switch (boardObject)
        {
            case StrokeObject stroke:
                WriteStroke(writer, stroke);
                break;
            case SpanObject shape:
                WriteShape(writer, shape);
                break;
            case TextObject text:
                WriteText(writer, text);
                break;
            case NoteObject note:
                WriteNote(writer, note);
                break;
            case PictureObject picture:
                WritePicture(writer, picture);
                break;
        }

        writer.WriteEndObject();
    }

    /// <summary>JSON cannot hold NaN or infinity, and one bad number must not make the whole board unsavable.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The number, or 0 when it is NaN or infinite.</returns>
    public static float Finite(float value) => float.IsFinite(value) ? value : 0f;

    private static void WriteStroke(Utf8JsonWriter writer, StrokeObject stroke)
    {
        writer.WriteString("type", "stroke");
        writer.WriteString("tool", FileNames.Of(stroke.Tool));
        writer.WriteString("color", stroke.Color.ToString());
        writer.WriteNumber("width", Finite(stroke.Width));
        writer.WriteNumber("alpha", Finite(stroke.Alpha));
        writer.WriteBoolean("pressure", stroke.PressureSensitive);
        WriteAngle(writer, stroke.Angle);
        writer.WriteStartArray("pts");
        WritePoints(writer, stroke.Points);
        writer.WriteEndArray();
    }

    private static void WriteShape(Utf8JsonWriter writer, SpanObject shape)
    {
        writer.WriteString("type", "shape");
        writer.WriteString("kind", FileNames.Of(shape.Kind));
        writer.WriteNumber("x1", Finite(shape.X1));
        writer.WriteNumber("y1", Finite(shape.Y1));
        writer.WriteNumber("x2", Finite(shape.X2));
        writer.WriteNumber("y2", Finite(shape.Y2));
        writer.WriteString("color", shape.Color.ToString());
        writer.WriteNumber("width", Finite(shape.Width));
        writer.WriteBoolean("fill", shape.Fill);
        WriteAngle(writer, shape.Angle);
        if (shape is LinkObject link)
        {
            WriteAttachment(writer, "from", link.From);
            WriteAttachment(writer, "to", link.To);
        }

        if (shape is MultiLineObject multiLine)
        {
            WriteNodesBetween(writer, multiLine.Nodes);
        }
    }

    private static void WriteAttachment(Utf8JsonWriter writer, string key, Attachment? attachment)
    {
        if (attachment is not { } end)
        {
            return;
        }

        writer.WriteStartObject(key);
        writer.WriteString("id", end.ObjectId.ToString());
        writer.WriteString("at", FileNames.Of(end.Side));
        writer.WriteEndObject();
    }

    private static void WriteNodesBetween(Utf8JsonWriter writer, IReadOnlyList<(float X, float Y)> nodes)
    {
        if (nodes.Count <= 2)
        {
            return;
        }

        writer.WriteStartArray("pts");
        var rows = new RowWriter(writer, stackalloc char[RowLength(writer)]);
        for (var index = 1; index < nodes.Count - 1; index++)
        {
            rows.Write([nodes[index].X, nodes[index].Y]);
        }

        writer.WriteEndArray();
    }

    private static void WriteText(Utf8JsonWriter writer, TextObject text)
    {
        writer.WriteString("type", "text");
        writer.WriteNumber("x", Finite(text.X));
        writer.WriteNumber("y", Finite(text.Y));
        writer.WriteString("text", text.Text);
        writer.WriteNumber("size", Finite(text.Size));
        writer.WriteString("color", text.Color.ToString());
        if (text.IsWrapped)
        {
            writer.WriteNumber("w", Finite(text.WrapWidth));
        }

        WriteStyle(writer, text.Style);
        WriteAngle(writer, text.Angle);
    }

    private static void WriteNote(Utf8JsonWriter writer, NoteObject note)
    {
        writer.WriteString("type", "note");
        WriteFrame(writer, note.Frame);
        writer.WriteString("color", note.Color.ToString());
        writer.WriteString("text", note.Text);
        writer.WriteNumber("size", Finite(note.FontSize));
        WriteStyle(writer, note.Style);
        WriteAngle(writer, note.Angle);
    }

    private static void WritePicture(Utf8JsonWriter writer, PictureObject picture)
    {
        writer.WriteString("type", "image");
        writer.WriteString("aid", picture.AssetId);
        WriteFrame(writer, picture.Frame);
        WriteAngle(writer, picture.Angle);
    }

    private static void WriteFrame(Utf8JsonWriter writer, Bounds frame)
    {
        writer.WriteNumber("x", Finite(frame.X));
        writer.WriteNumber("y", Finite(frame.Y));
        writer.WriteNumber("w", Finite(frame.Width));
        writer.WriteNumber("h", Finite(frame.Height));
    }

    private static void WriteStyle(Utf8JsonWriter writer, TextStyle style)
    {
        if (style.Bold)
        {
            writer.WriteBoolean("bold", true);
        }

        if (style.Italic)
        {
            writer.WriteBoolean("italic", true);
        }

        if (style.Underline)
        {
            writer.WriteBoolean("underline", true);
        }

        if (style.Align != TextAlign.Left)
        {
            writer.WriteString("align", FileNames.Of(style.Align));
        }
    }

    /// <summary>In degrees, rounded to 4 decimals so 15 stays 15, and only when the object is rotated at all.</summary>
    private static void WriteAngle(Utf8JsonWriter writer, float radians)
    {
        if (radians != 0f)
        {
            writer.WriteNumber("angle", Math.Round(radians * 180.0 / Math.PI, 4));
        }
    }

    /// <summary>Each point as <c>[x, y, pressure]</c>.</summary>
    private static void WritePoints(Utf8JsonWriter writer, IReadOnlyList<PenPoint> points)
    {
        var rows = new RowWriter(writer, stackalloc char[RowLength(writer)]);
        foreach (var point in points)
        {
            rows.Write([point.X, point.Y, point.Pressure]);
        }
    }

    private static int RowLength(Utf8JsonWriter writer) =>
        BoardFileWriter.Options.NewLine.Length + (writer.CurrentDepth * BoardFileWriter.Options.IndentSize) + (3 * LongestNumber);

    private static int Format(Span<char> destination, float value)
    {
        Finite(value).TryFormat(destination, out var written, default, CultureInfo.InvariantCulture);
        return written;
    }

    /// <summary>
    /// Writes up to three numbers as an array on a line of its own rather than a line for each. The writer does not lay out
    /// raw values, so the line break and indentation are written here to match the rest of the file.
    /// </summary>
    private readonly ref struct RowWriter
    {
        private readonly Utf8JsonWriter _writer;
        private readonly Span<char> _line;
        private readonly int _start;

        public RowWriter(Utf8JsonWriter writer, Span<char> line)
        {
            var newline = BoardFileWriter.Options.NewLine;
            var indent = writer.CurrentDepth * BoardFileWriter.Options.IndentSize;
            newline.AsSpan().CopyTo(line);
            line.Slice(newline.Length, indent).Fill(' ');
            _writer = writer;
            _line = line;
            _start = newline.Length + indent;
        }

        public void Write(ReadOnlySpan<float> numbers)
        {
            var length = _start;
            _line[length++] = '[';
            foreach (var number in numbers)
            {
                if (length > _start + 1)
                {
                    _line[length++] = ',';
                    _line[length++] = ' ';
                }

                length += Format(_line[length..], number);
            }

            _line[length++] = ']';
            _writer.WriteRawValue(_line[..length], skipInputValidation: true);
            BoardFileWriter.FlushIfLarge(_writer);
        }
    }
}
