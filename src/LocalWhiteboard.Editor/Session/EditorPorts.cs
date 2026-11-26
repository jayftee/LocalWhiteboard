using LocalWhiteboard.Domain.Text;
using LocalWhiteboard.Editor.Ports;
using LocalWhiteboard.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace LocalWhiteboard.Editor.Session;

/// <summary>Everything the session needs from outside the Editor, supplied by the App or by the tests.</summary>
public sealed record EditorPorts
{
    /// <summary>Gets the clock and timers (ADR 0008).</summary>
    public required TimeProvider Clock { get; init; }

    /// <summary>Gets the one channel for messages to the person.</summary>
    public required INotifier Notifier { get; init; }

    /// <summary>Gets what measures the new texts the session makes (ADR 0003).</summary>
    public required ITextMeasurer TextMeasurer { get; init; }

    /// <summary>Gets the system clipboard.</summary>
    public required IClipboard Clipboard { get; init; }

    /// <summary>Gets what decodes and shrinks pictures.</summary>
    public required IImageDecoder ImageDecoder { get; init; }

    /// <summary>Gets what draws objects onto a PNG picture.</summary>
    public required IPictureRenderer PictureRenderer { get; init; }

    /// <summary>Gets the system's file pickers.</summary>
    public required IFileDialogs FileDialogs { get; init; }

    /// <summary>Gets the questions asked before New, Open and closing.</summary>
    public required IDialogs Dialogs { get; init; }

    /// <summary>
    /// Gets where work that must not hold up the window runs: reading an opened board, and writing saves, exports and the
    /// autosave. The App gives <see cref="TaskScheduler.Default"/>; tests give one they run by hand.
    /// </summary>
    public required TaskScheduler Worker { get; init; }

    /// <summary>Gets where the autosave lives and where boards are suggested to go.</summary>
    public required DataFolders Folders { get; init; }

    /// <summary>Gets where the session writes its log (ADR 0010). Without one, nothing is logged.</summary>
    public ILoggerFactory Logs { get; init; } = NullLoggerFactory.Instance;
}
