namespace LocalWhiteboard.Editor.Input;

/// <summary>One turn of the mouse wheel over the canvas.</summary>
/// <param name="Position">Where the pointer is, in screen units.</param>
/// <param name="Delta">How far the wheel turned: 120 for one notch, positive away from the person.</param>
/// <param name="IsHorizontal">Whether it is the horizontal wheel.</param>
/// <param name="Modifiers">The modifier keys held down.</param>
public readonly record struct WheelInput((float X, float Y) Position, int Delta, bool IsHorizontal, Modifiers Modifiers);
