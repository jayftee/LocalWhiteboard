using System.Globalization;
using System.Numerics;
using LocalWhiteboard.Editor.Ruling;
using LocalWhiteboard.Persistence;
using LocalWhiteboard.Rendering.Text;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Windows.UI;

namespace LocalWhiteboard.Rendering.Scenes;

/// <summary>
/// Draws the ruler: a rounded bar with ticks hanging from its top edge every 10 units, taller at 50 and 100, a number at each
/// 100, and the round rotation handle past its right end.
/// </summary>
internal sealed class RulerRenderer : IDisposable
{
    private const float HalfLength = Ruler.Length / 2;
    private const float Top = -Ruler.HalfThickness;
    private const float CornerRadius = 7f;
    private const int TickStep = 10;
    private const float SmallestZoomForSmallTicks = 0.45f;
    private const float SmallestZoomForNumbers = 0.35f;
    private const float HandleRadiusPixels = 9f;
    private static readonly Color _handleFill = Color.FromArgb(255, 37, 99, 235);
    private static readonly Color _handleRim = Color.FromArgb(255, 255, 255, 255);
    private static readonly Palette _onLight = new(Color.FromArgb(205, 255, 238, 176), Color.FromArgb(255, 196, 150, 40), Color.FromArgb(255, 90, 70, 20));
    private static readonly Palette _onDark = new(Color.FromArgb(205, 92, 84, 52), Color.FromArgb(255, 190, 170, 100), Color.FromArgb(255, 235, 225, 190));
    private static readonly Tick[] _allTicks = [.. Enumerable.Range(0, ((int)Ruler.Length / TickStep) + 1).Select(index => new Tick(index * TickStep))];
    private static readonly Tick[] _biggerTicks = [.. _allTicks.Where(tick => tick.IsBigger)];
    private static readonly Tick[] _numberedTicks = [.. _allTicks.Where(tick => tick.IsNumbered)];
    private readonly CanvasTextFormat _numberFormat = new() { FontFamily = TextFormats.FontFamily, FontSize = 11f };

    /// <summary>Draws the ruler where it lies.</summary>
    /// <param name="session">The session, transformed from the board to the screen.</param>
    /// <param name="pose">Where the ruler lies.</param>
    /// <param name="look">Whether the board is dark, which takes darker ruler colours.</param>
    /// <param name="zoom">The view's zoom.</param>
    public void Draw(CanvasDrawingSession session, RulerPose pose, BoardLook look, float zoom)
    {
        var saved = session.Transform;
        session.Transform = Matrix3x2.CreateRotation(pose.Angle) * Matrix3x2.CreateTranslation(pose.Middle.X, pose.Middle.Y) * saved;
        try
        {
            var palette = look.Dark ? _onDark : _onLight;
            DrawBar(session, palette, zoom);
            DrawTicks(session, palette, zoom);
            DrawNumbers(session, palette, zoom);
            DrawHandle(session, palette, zoom);
        }
        finally
        {
            session.Transform = saved;
        }
    }

    /// <summary>Lets go of the numbers' text format.</summary>
    public void Dispose() => _numberFormat.Dispose();

    private static void DrawBar(CanvasDrawingSession session, Palette palette, float zoom)
    {
        session.FillRoundedRectangle(-HalfLength, Top, Ruler.Length, 2 * Ruler.HalfThickness, CornerRadius, CornerRadius, palette.Fill);
        session.DrawRoundedRectangle(-HalfLength, Top, Ruler.Length, 2 * Ruler.HalfThickness, CornerRadius, CornerRadius, palette.Edge, 1.5f / zoom);
    }

    private static void DrawHandle(CanvasDrawingSession session, Palette palette, float zoom)
    {
        var middle = new Vector2(HalfLength + Ruler.HandleOffset, 0);
        var radius = HandleRadiusPixels / zoom;
        session.DrawLine(HalfLength, 0, middle.X - radius, 0, palette.Edge, 1.5f / zoom);
        session.FillCircle(middle, radius, _handleFill);
        session.DrawCircle(middle, radius, _handleRim, 2f / zoom);
    }

    private static void DrawTicks(CanvasDrawingSession session, Palette palette, float zoom)
    {
        foreach (var tick in zoom >= SmallestZoomForSmallTicks ? _allTicks : _biggerTicks)
        {
            session.DrawLine(tick.Across, Top, tick.Across, Top + tick.Length, palette.Ink, tick.Width / zoom);
        }
    }

    private void DrawNumbers(CanvasDrawingSession session, Palette palette, float zoom)
    {
        if (zoom < SmallestZoomForNumbers)
        {
            return;
        }

        foreach (var tick in _numberedTicks)
        {
            session.DrawText(tick.Number, tick.Across + 2.5f, Top + 19f, palette.Ink, _numberFormat);
        }
    }

    private sealed record Palette(Color Fill, Color Edge, Color Ink);

    /// <summary>One tick, every 10 units along the ruler: taller and thicker every 50 and 100, and numbered every 100 but the ends.</summary>
    private sealed record Tick(int Along)
    {
        public float Across => -HalfLength + Along;

        public bool IsBigger => Along % 50 == 0;

        public bool IsNumbered => Along % 100 == 0 && Along % (int)Ruler.Length != 0;

        public float Length => Along % 100 == 0 ? 18f : IsBigger ? 12f : 7f;

        public float Width => Along % 100 == 0 ? 1.4f : 1f;

        public string Number => Along.ToString(CultureInfo.InvariantCulture);
    }
}
