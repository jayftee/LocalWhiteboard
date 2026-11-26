namespace LocalWhiteboard.Editor.Ports;

/// <summary>How the person answered the question asked before the window closes on unsaved work.</summary>
public enum CloseAnswer
{
    /// <summary>Cancel, or the question could not be shown: the window stays open.</summary>
    Cancel,

    /// <summary>Save the board, then close.</summary>
    Save,

    /// <summary>Close without saving, and forget the autosave.</summary>
    DontSave,
}
