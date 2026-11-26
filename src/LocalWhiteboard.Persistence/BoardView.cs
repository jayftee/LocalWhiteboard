namespace LocalWhiteboard.Persistence;

/// <summary>The view a board was saved with: where it was panned to, and how far it was zoomed.</summary>
/// <param name="PanX">The horizontal pan, in screen units.</param>
/// <param name="PanY">The vertical pan, in screen units.</param>
/// <param name="Scale">The zoom, where 1 is 100%.</param>
public readonly record struct BoardView(float PanX, float PanY, float Scale)
{
    /// <summary>The smallest zoom a file can open at.</summary>
    public const float MinScale = 0.05f;

    /// <summary>The largest zoom a file can open at.</summary>
    public const float MaxScale = 20f;

    /// <summary>Gets the view of a new board: no pan, at 100%.</summary>
    public static BoardView Default => new(0f, 0f, 1f);
}
