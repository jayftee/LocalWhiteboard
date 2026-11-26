namespace LocalWhiteboard.Editor.Input;

/// <summary>A key going down or coming up, with the modifier keys held at the time.</summary>
/// <param name="Key">The key.</param>
/// <param name="Modifiers">The modifier keys held down.</param>
public readonly record struct KeyInput(Key Key, Modifiers Modifiers = Modifiers.None);
