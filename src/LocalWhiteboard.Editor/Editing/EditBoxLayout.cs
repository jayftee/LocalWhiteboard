using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;

namespace LocalWhiteboard.Editor.Editing;

/// <summary>Works out where the edit box goes for a text or note, with its screen-pixel margins at the zoom given.</summary>
internal static class EditBoxLayout
{
    private const float LeftAlignedMinPixels = 120f;
    private const float LeftAlignedSparePixels = 28f;
    private const float HuggingSparePixels = 12f;
    private const float WrappedSparePixels = 2f;
    private const float SpareHeightPixels = 6f;
    private const float MinLines = 1.5f;
    private const float MinFontPixels = 1f;

    /// <summary>The words of a note are always dark.</summary>
    private static readonly Rgb _noteTextColor = new(0x22, 0x22, 0x22);

    /// <summary>The edit box for a text or note.</summary>
    /// <param name="target">The text or note, with the style it is being edited in.</param>
    /// <param name="text">The words in the box.</param>
    /// <param name="zoom">The view's scale.</param>
    /// <returns>The edit box, or null for any other kind of object.</returns>
    public static EditBox? For(BoardObject target, string text, float zoom) => target switch
    {
        TextObject words => ForText(words.WithText(text), zoom),
        NoteObject note => ForNote(note, text, zoom),
        _ => null,
    };

    /// <summary>The edit box for a text, laid out where the text will be once the edit is committed.</summary>
    private static EditBox ForText(TextObject preview, float zoom)
    {
        var (width, height) = (preview.Frame.Width, preview.Frame.Height);
        var boxWidth = preview.IsWrapped ? preview.WrapWidth + (WrappedSparePixels / zoom)
            : preview.Style.Align == TextAlign.Left ? MathF.Max(LeftAlignedMinPixels / zoom, width + (LeftAlignedSparePixels / zoom))
            : width + (HuggingSparePixels / zoom);
        var boxHeight = MathF.Max(height + (SpareHeightPixels / zoom), preview.Size * MinLines);
        return new EditBox
        {
            Box = new Bounds(preview.X, preview.Y, boxWidth, boxHeight),
            FontSize = MathF.Max(MinFontPixels / zoom, preview.Size),
            Padding = 0f,
            Wraps = preview.IsWrapped,
            Style = preview.Style,
            Angle = preview.Angle,
            Pivot = (width / 2 / boxWidth, height / 2 / boxHeight),
            TextColor = preview.Color,
            Background = null,
            Text = preview.Text,
        };
    }

    private static EditBox ForNote(NoteObject note, string text, float zoom) => new()
    {
        Box = note.Frame,
        FontSize = MathF.Max(MinFontPixels / zoom, note.FontSize),
        Padding = NoteObject.Padding,
        Wraps = true,
        Style = note.Style,
        Angle = note.Angle,
        Pivot = (0.5f, 0.5f),
        TextColor = _noteTextColor,
        Background = note.Color,
        Text = text,
    };
}
