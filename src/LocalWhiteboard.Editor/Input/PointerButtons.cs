namespace LocalWhiteboard.Editor.Input;

/// <summary>The mouse buttons held down during a pointer input.</summary>
[Flags]
public enum PointerButtons
{
    /// <summary>No button.</summary>
    None = 0,

    /// <summary>The left button.</summary>
    Left = 1,

    /// <summary>The middle button.</summary>
    Middle = 2,

    /// <summary>The right button.</summary>
    Right = 4,
}
