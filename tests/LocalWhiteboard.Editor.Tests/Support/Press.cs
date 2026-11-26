using LocalWhiteboard.Editor.Input;

namespace LocalWhiteboard.Editor.Tests.Support;

/// <summary>Builders for pointer input at a screen point.</summary>
internal static class Press
{
    public static PointerInput Mouse(float across, float down, PointerButtons buttons = PointerButtons.Left) =>
        new() { Id = 1, Position = (across, down), Device = PointerDevice.Mouse, Buttons = buttons };

    public static PointerInput Pen(float across, float down) =>
        new() { Id = 2, Position = (across, down), Device = PointerDevice.Pen, Pressure = 0.5f };

    public static PointerInput Touch(uint finger, float across, float down) =>
        new() { Id = 10 + finger, Position = (across, down), Device = PointerDevice.Touch };
}
