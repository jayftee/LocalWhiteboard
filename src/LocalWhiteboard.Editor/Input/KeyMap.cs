namespace LocalWhiteboard.Editor.Input;

/// <summary>
/// The table from keys and modifiers to commands. Only Ctrl and Shift tell chords apart, and a chord with Shift that has no
/// command of its own runs the command bound without Shift.
/// </summary>
internal sealed class KeyMap
{
    private readonly Dictionary<KeyInput, Action> _pressCommands = [];
    private readonly HashSet<KeyInput> _passedOnChords = [];
    private readonly Dictionary<Key, Action> _releaseCommands = [];

    /// <summary>Binds a command to a key going down with the given modifiers.</summary>
    /// <param name="chord">The key and modifiers.</param>
    /// <param name="command">What to do.</param>
    /// <exception cref="ArgumentException">The chord already has a command.</exception>
    public void OnPress(KeyInput chord, Action command) => _pressCommands.Add(Chord(chord), command);

    /// <summary>Binds a command to a key going down, which the window then leaves unhandled.</summary>
    /// <param name="chord">The key and modifiers.</param>
    /// <param name="command">What to do.</param>
    /// <exception cref="ArgumentException">The chord already has a command.</exception>
    public void OnPressPassingOn(KeyInput chord, Action command)
    {
        OnPress(chord, command);
        _passedOnChords.Add(Chord(chord));
    }

    /// <summary>Binds a command to a key coming up, whatever the modifiers.</summary>
    /// <param name="key">The key.</param>
    /// <param name="command">What to do.</param>
    /// <exception cref="ArgumentException">The key already has a command.</exception>
    public void OnRelease(Key key, Action command) => _releaseCommands.Add(key, command);

    /// <summary>Runs the command for a key going down, if it has one.</summary>
    /// <param name="input">The key and modifiers.</param>
    /// <returns>True when a command ran.</returns>
    public bool Press(KeyInput input)
    {
        if (BoundChord(input) is { } chord)
        {
            _pressCommands[chord]();
            return true;
        }

        return false;
    }

    /// <summary>Whether the window passes a key on unhandled after its command runs.</summary>
    /// <param name="input">The key and modifiers.</param>
    /// <returns>True when the key's command was bound as passing it on.</returns>
    public bool PassesOn(KeyInput input) => BoundChord(input) is { } chord && _passedOnChords.Contains(chord);

    /// <summary>Runs the command for a key coming up, if it has one.</summary>
    /// <param name="input">The key.</param>
    /// <returns>True when a command ran.</returns>
    public bool Release(KeyInput input)
    {
        if (_releaseCommands.TryGetValue(input.Key, out var command))
        {
            command();
            return true;
        }

        return false;
    }

    private static KeyInput Chord(KeyInput input) => input with { Modifiers = input.Modifiers & (Modifiers.Control | Modifiers.Shift) };

    private KeyInput? BoundChord(KeyInput input)
    {
        var chord = Chord(input);
        var withoutShift = chord with { Modifiers = chord.Modifiers & ~Modifiers.Shift };
        return _pressCommands.ContainsKey(chord) ? chord : _pressCommands.ContainsKey(withoutShift) ? withoutShift : null;
    }
}
