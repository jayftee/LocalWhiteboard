namespace LocalWhiteboard.Editor.Properties;

/// <summary>What the panels now show.</summary>
/// <param name="state">The panel state.</param>
public sealed class PanelStateChangedEventArgs(PanelState state) : EventArgs
{
    /// <summary>Gets what the panels now show.</summary>
    public PanelState State { get; } = state;
}
