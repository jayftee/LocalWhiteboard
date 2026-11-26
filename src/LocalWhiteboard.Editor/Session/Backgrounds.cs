using LocalWhiteboard.Persistence;

namespace LocalWhiteboard.Editor.Session;

/// <summary>The background patterns a board can have, by the names the file uses.</summary>
public static class Backgrounds
{
    /// <summary>Dots at every grid step.</summary>
    public const string Dots = BoardLook.DefaultBackground;

    /// <summary>Lines across and down at every grid step.</summary>
    public const string Grid = "grid";

    /// <summary>Lines across at every grid step.</summary>
    public const string Lines = "lines";

    /// <summary>No pattern.</summary>
    public const string None = "none";

    /// <summary>Gets every pattern, in the order the background menu lists them.</summary>
    public static IReadOnlyList<string> All { get; } = [Dots, Grid, Lines, None];

    /// <summary>The pattern a name stands for: dots for a name that is not a pattern.</summary>
    /// <param name="name">The name, or null.</param>
    /// <returns>One of <see cref="All"/>.</returns>
    public static string Named(string? name) => All.FirstOrDefault(background => background == name) ?? Dots;
}
