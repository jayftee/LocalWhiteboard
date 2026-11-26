namespace LocalWhiteboard.Editor.Editing;

/// <summary>The edit box opened, moved or closed.</summary>
/// <param name="box">Where the box goes now, or null when it closed.</param>
/// <param name="opened">Whether it has just opened, so the window puts the words in it and gives it focus.</param>
public sealed class EditBoxChangedEventArgs(EditBox? box, bool opened) : EventArgs
{
    /// <summary>Gets where the box goes now, or null when it closed.</summary>
    public EditBox? Box { get; } = box;

    /// <summary>Gets a value indicating whether the box has just opened, so the window puts the words in it and gives it focus.</summary>
    public bool Opened { get; } = opened;
}
