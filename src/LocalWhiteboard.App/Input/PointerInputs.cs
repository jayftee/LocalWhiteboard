using LocalWhiteboard.Editor.Input;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;

namespace LocalWhiteboard.App.Input;

/// <summary>Turns the canvas's pointer events into the editor's platform-free input.</summary>
internal static class PointerInputs
{
    private static readonly Dictionary<PointerDeviceType, PointerDevice> _devices = new()
    {
        [PointerDeviceType.Mouse] = PointerDevice.Mouse,
        [PointerDeviceType.Pen] = PointerDevice.Pen,
        [PointerDeviceType.Touch] = PointerDevice.Touch,
        [PointerDeviceType.Touchpad] = PointerDevice.Mouse,
    };

    private static readonly Dictionary<VirtualKeyModifiers, Modifiers> _modifiers = new()
    {
        [VirtualKeyModifiers.Shift] = Modifiers.Shift,
        [VirtualKeyModifiers.Control] = Modifiers.Control,
        [VirtualKeyModifiers.Menu] = Modifiers.Alt,
    };

    private static readonly (Func<PointerPointProperties, bool> IsPressed, PointerButtons Button)[] _buttons =
    [
        (properties => properties.IsLeftButtonPressed, PointerButtons.Left),
        (properties => properties.IsMiddleButtonPressed, PointerButtons.Middle),
        (properties => properties.IsRightButtonPressed, PointerButtons.Right),
    ];

    /// <summary>A press, move, release or cancel on the canvas.</summary>
    /// <param name="args">The event.</param>
    /// <param name="canvas">The canvas, which positions are measured from.</param>
    /// <returns>The input.</returns>
    public static PointerInput From(PointerRoutedEventArgs args, UIElement canvas)
    {
        var point = args.GetCurrentPoint(canvas);
        var properties = point.Properties;
        return new PointerInput
        {
            Id = args.Pointer.PointerId,
            Position = At(point.Position),
            Device = _devices[args.Pointer.PointerDeviceType],
            Buttons = _buttons.Where(button => button.IsPressed(properties)).Aggregate(PointerButtons.None, (held, button) => held | button.Button),
            Pressure = properties.Pressure,
            IsEraser = properties.IsEraser,
            Modifiers = ModifiersOf(args.KeyModifiers),
            Samples = args.GetIntermediatePoints(canvas).Reverse().Select(sample => new PointerSample(At(sample.Position), sample.Properties.Pressure)).ToArray(),
        };
    }

    /// <summary>A turn of the mouse wheel over the canvas.</summary>
    /// <param name="args">The event.</param>
    /// <param name="canvas">The canvas, which positions are measured from.</param>
    /// <returns>The input.</returns>
    public static WheelInput WheelFrom(PointerRoutedEventArgs args, UIElement canvas)
    {
        var point = args.GetCurrentPoint(canvas);
        return new WheelInput(At(point.Position), point.Properties.MouseWheelDelta, point.Properties.IsHorizontalMouseWheel, ModifiersOf(args.KeyModifiers));
    }

    /// <summary>A point on the canvas, in screen units.</summary>
    /// <param name="position">The point.</param>
    /// <returns>The same point as the editor takes it.</returns>
    public static (float X, float Y) At(Point position) => ((float)position.X, (float)position.Y);

    private static Modifiers ModifiersOf(VirtualKeyModifiers modifiers) =>
        _modifiers.Where(pair => modifiers.HasFlag(pair.Key)).Aggregate(Modifiers.None, (held, pair) => held | pair.Value);
}
