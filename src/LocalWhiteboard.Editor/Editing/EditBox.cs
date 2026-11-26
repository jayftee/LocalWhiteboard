using LocalWhiteboard.Domain.Color;
using LocalWhiteboard.Domain.Geometry;
using LocalWhiteboard.Domain.Objects.Styles;
using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Editing;

/// <summary>
/// Where the edit box goes and how it looks, in board units, so that the window only maps it through the view and positions
/// its <c>TextBox</c> control there. Its margins of so many screen pixels are already worked in for the zoom of the moment.
/// </summary>
public sealed record EditBox
{
    /// <summary>Gets the box on the board before it is turned.</summary>
    public required Bounds Box { get; init; }

    /// <summary>Gets the font size, in board units.</summary>
    public required float FontSize { get; init; }

    /// <summary>Gets how far the words are kept from the box's edges, in board units.</summary>
    public required float Padding { get; init; }

    /// <summary>Gets a value indicating whether the words wrap at the box's width.</summary>
    public required bool Wraps { get; init; }

    /// <summary>Gets how the words are set. The box shows bold, italic and the alignment.</summary>
    public required TextStyle Style { get; init; }

    /// <summary>Gets how far the box is turned, in radians.</summary>
    public required float Angle { get; init; }

    /// <summary>Gets the point the box turns about, as fractions of its width and height.</summary>
    public required (float X, float Y) Pivot { get; init; }

    /// <summary>Gets the colour of the words.</summary>
    public required Rgb TextColor { get; init; }

    /// <summary>Gets the colour behind the words, or null for none.</summary>
    public required Rgb? Background { get; init; }

    /// <summary>Gets the words in the box.</summary>
    public required string Text { get; init; }

    /// <summary>The box on the screen, mapped through the view.</summary>
    /// <param name="view">The view of the board.</param>
    /// <returns>The box in screen pixels.</returns>
    public ScreenEditBox OnScreen(BoardView view) => new(
        new Bounds((Box.X * view.Scale) + view.PanX, (Box.Y * view.Scale) + view.PanY, Box.Width * view.Scale, Box.Height * view.Scale),
        FontSize * view.Scale,
        Padding * view.Scale);
}
