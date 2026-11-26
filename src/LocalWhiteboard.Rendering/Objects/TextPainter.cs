using System.Runtime.CompilerServices;
using LocalWhiteboard.Domain.Objects;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Rendering.Drawing;
using LocalWhiteboard.Rendering.Text;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Windows.Foundation;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Objects;

/// <summary>Draws free text and notes. Text layouts are cached by object.</summary>
internal sealed class TextPainter
{
    private static readonly Color _noteTextColor = Color.FromArgb(255, 0x22, 0x22, 0x22);

    private ConditionalWeakTable<TextObject, CanvasTextLayout> _textLayouts = [];
    private ConditionalWeakTable<NoteObject, CanvasTextLayout> _noteLayouts = [];

    /// <summary>Forgets the cache, whose resources belong to a lost device.</summary>
    public void Reset()
    {
        _textLayouts = [];
        _noteLayouts = [];
    }

    /// <summary>Draws a free text in a layout as wide as its block, so its alignment shows.</summary>
    /// <param name="session">The session to draw with.</param>
    /// <param name="text">The text.</param>
    /// <param name="settings">The frame's settings.</param>
    public void DrawText(CanvasDrawingSession session, TextObject text, DrawSettings settings)
    {
        if (text.Text.Length == 0)
        {
            return;
        }

        var layout = _textLayouts.GetValue(text, key => TextLayout(session, key));
        session.DrawTextLayout(layout, text.X, text.Y, Ink.ToColor(settings.Shown(text.Color)));
    }

    /// <summary>Draws a note: its shadow straight down the screen, its fill, and its words clipped to it.</summary>
    /// <param name="session">The session to draw with.</param>
    /// <param name="note">The note.</param>
    public void DrawNote(CanvasDrawingSession session, NoteObject note)
    {
        var frame = note.Frame;
        var (downX, downY) = NoteShadow.Down(note.Angle);
        foreach (var (distance, alpha) in NoteShadow.Layers)
        {
            session.FillRectangle(frame.X + (downX * distance), frame.Y + (downY * distance), frame.Width, frame.Height, Color.FromArgb(alpha, 0, 0, 0));
        }

        session.FillRectangle(frame.X, frame.Y, frame.Width, frame.Height, Ink.ToColor(note.Color));
        if (note.Text.Length == 0)
        {
            return;
        }

        var layout = _noteLayouts.GetValue(note, key => NoteLayout(session, key));
        using (session.CreateLayer(1f, new Rect(frame.X, frame.Y, frame.Width, frame.Height)))
        {
            session.DrawTextLayout(layout, frame.X + NoteObject.Padding, frame.Y + NoteObject.Padding, _noteTextColor);
        }
    }

    private static CanvasTextLayout TextLayout(ICanvasResourceCreator resourceCreator, TextObject text)
    {
        var wrapping = text.IsWrapped ? CanvasWordWrapping.Wrap : CanvasWordWrapping.NoWrap;
        return Layout(resourceCreator, new TextLayoutRequest(text.Text, text.Size, text.Style, wrapping), text.IsWrapped ? text.WrapWidth : text.Frame.Width);
    }

    private static CanvasTextLayout NoteLayout(ICanvasResourceCreator resourceCreator, NoteObject note) =>
        Layout(resourceCreator, new TextLayoutRequest(note.Text, note.FontSize, note.Style, CanvasWordWrapping.Wrap), MathF.Max(1f, note.Frame.Width - (2 * NoteObject.Padding)));

    private static CanvasTextLayout Layout(ICanvasResourceCreator resourceCreator, TextLayoutRequest request, float width)
    {
        var layout = TextFormats.Layout(resourceCreator, request, width);
        layout.SetUnderline(0, request.Text.Length, request.Style.Underline);
        return layout;
    }
}
