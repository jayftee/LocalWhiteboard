namespace LocalWhiteboard.Editor.Ports;

/// <summary>How much a notice matters to the person. The App decides how each is shown.</summary>
public enum NoticeSeverity
{
    /// <summary>For information only, such as a board saved or a session restored.</summary>
    Informational,

    /// <summary>Nothing went wrong, but the person should not miss it, such as reaching the workspace edge with the arrow keys.</summary>
    Attention,

    /// <summary>Something was refused, such as a change that would overfill the board.</summary>
    Warning,

    /// <summary>Something failed. It is worded as what failed, a colon, and why (see <see cref="ErrorNotice"/>).</summary>
    Error,
}
