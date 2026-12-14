using LocalWhiteboard.Editor.Input;
using Microsoft.UI.Input;
using Windows.System;
using Windows.UI.Core;

namespace LocalWhiteboard.App.Input;

/// <summary>Turns WinUI keys into the editor's keys, with the modifiers held at the moment.</summary>
internal static class KeyInputs
{
    private const int LetterCount = 26;
    private const int DigitCount = 10;
    private const VirtualKey OpenBracket = (VirtualKey)219;
    private const VirtualKey CloseBracket = (VirtualKey)221;

    private static readonly Dictionary<VirtualKey, Key> _keys = Build();

    /// <summary>A key going down or coming up.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The key as the editor takes it, with Shift, Ctrl and Alt as they are now.</returns>
    public static KeyInput From(VirtualKey key) => new(_keys.GetValueOrDefault(key, Key.Other), HeldModifiers());

    private static Modifiers HeldModifiers() =>
        Held(VirtualKey.Shift, Modifiers.Shift) | Held(VirtualKey.Control, Modifiers.Control) | Held(VirtualKey.Menu, Modifiers.Alt);

    private static Modifiers Held(VirtualKey key, Modifiers modifier) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down) ? modifier : Modifiers.None;

    private static Dictionary<VirtualKey, Key> Build()
    {
        var keys = new Dictionary<VirtualKey, Key>
        {
            [VirtualKey.Space] = Key.Space,
            [VirtualKey.Delete] = Key.Delete,
            [VirtualKey.Back] = Key.Backspace,
            [VirtualKey.Escape] = Key.Escape,
            [VirtualKey.Enter] = Key.Enter,
            [VirtualKey.F2] = Key.F2,
            [VirtualKey.Left] = Key.Left,
            [VirtualKey.Up] = Key.Up,
            [VirtualKey.Right] = Key.Right,
            [VirtualKey.Down] = Key.Down,
            [OpenBracket] = Key.OpenBracket,
            [CloseBracket] = Key.CloseBracket,
        };
        foreach (var offset in Enumerable.Range(0, LetterCount))
        {
            keys[VirtualKey.A + offset] = Key.A + offset;
        }

        foreach (var offset in Enumerable.Range(0, DigitCount))
        {
            keys[VirtualKey.Number0 + offset] = Key.Number0 + offset;
        }

        return keys;
    }
}
