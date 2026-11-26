namespace LocalWhiteboard.Persistence;

/// <summary>The settings saved with a board that change how it looks and behaves, not what is on it.</summary>
/// <param name="Background">The background pattern: <c>dots</c>, <c>grid</c>, <c>lines</c> or <c>none</c>.</param>
/// <param name="Dark">Whether the board is dark.</param>
/// <param name="Snap">Whether snap to grid is on.</param>
public sealed record BoardLook(string Background, bool Dark = false, bool Snap = false)
{
    /// <summary>The background of a new board, and of a file that does not say.</summary>
    public const string DefaultBackground = "dots";

    /// <summary>Gets the look of a new board: dots, light, snap off.</summary>
    public static BoardLook Default { get; } = new(DefaultBackground);
}
