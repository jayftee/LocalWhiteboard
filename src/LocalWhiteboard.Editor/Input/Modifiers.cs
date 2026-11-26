namespace LocalWhiteboard.Editor.Input;

/// <summary>The modifier keys held down during an input.</summary>
[Flags]
public enum Modifiers
{
    /// <summary>No modifier key.</summary>
    None = 0,

    /// <summary>Shift.</summary>
    Shift = 1,

    /// <summary>Control.</summary>
    Control = 2,

    /// <summary>Alt.</summary>
    Alt = 4,
}
