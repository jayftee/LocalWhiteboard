namespace LocalWhiteboard.Editor.Input;

/// <summary>One pointer press, move, release or cancel on the canvas, free of any platform type.</summary>
public sealed record PointerInput
{
    /// <summary>Gets the pointer's id: the same for every input from one finger, pen or mouse while it is down.</summary>
    public required uint Id { get; init; }

    /// <summary>Gets where the pointer is, in screen units.</summary>
    public required (float X, float Y) Position { get; init; }

    /// <summary>Gets what kind of device the pointer is.</summary>
    public required PointerDevice Device { get; init; }

    /// <summary>Gets the mouse buttons held down.</summary>
    public PointerButtons Buttons { get; init; }

    /// <summary>Gets how hard the pen presses, from 0 to 1. Other devices report 0.5.</summary>
    public float Pressure { get; init; } = 0.5f;

    /// <summary>Gets a value indicating whether it is the eraser end of a pen.</summary>
    public bool IsEraser { get; init; }

    /// <summary>Gets the modifier keys held down.</summary>
    public Modifiers Modifiers { get; init; }

    /// <summary>Gets a value indicating whether Shift or Ctrl is held, which makes a pick add to the selection.</summary>
    public bool AddsToSelection => Modifiers.HasFlag(Modifiers.Shift) || Modifiers.HasFlag(Modifiers.Control);

    /// <summary>Gets every digitizer reading since the last input, oldest first, ending with this one.</summary>
    public IReadOnlyList<PointerSample> Samples { get; init; } = [];
}
