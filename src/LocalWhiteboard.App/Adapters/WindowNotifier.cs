using LocalWhiteboard.App.Platform;
using LocalWhiteboard.Editor.Ports;
using Microsoft.UI.Xaml.Controls;

namespace LocalWhiteboard.App.Adapters;

/// <summary>
/// Shows each notice where it belongs: information in the status line, what needs attention and refusals in the banner under
/// the toolbar (which closes itself after 8 seconds), and failures in a dialog. Before the window can show a dialog, a failure
/// goes to the status line instead; once the window has closed, to the system's message box.
/// </summary>
internal sealed class WindowNotifier : INotifier, IDisposable
{
    private static readonly TimeSpan _bannerLifetime = TimeSpan.FromSeconds(8);

    private readonly TextBlock _status;
    private readonly InfoBar _banner;
    private readonly Dialogs _dialogs;
    private readonly ITimer _bannerCloser;
    private readonly Dictionary<NoticeSeverity, Action<string>> _showActions;

    /// <summary>Initializes a new instance of the <see cref="WindowNotifier"/> class.</summary>
    /// <param name="status">The status line.</param>
    /// <param name="banner">The banner.</param>
    /// <param name="dialogs">The window's dialogs, for failures.</param>
    /// <param name="clock">The clock whose timer closes the banner, on the window's thread.</param>
    public WindowNotifier(TextBlock status, InfoBar banner, Dialogs dialogs, TimeProvider clock)
    {
        _status = status;
        _banner = banner;
        _dialogs = dialogs;
        _bannerCloser = clock.CreateTimer(_ => _banner.IsOpen = false, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _showActions = new()
        {
            [NoticeSeverity.Informational] = message => _status.Text = message,
            [NoticeSeverity.Attention] = message => ShowBanner(message, InfoBarSeverity.Informational),
            [NoticeSeverity.Warning] = message => ShowBanner(message, InfoBarSeverity.Warning),
            [NoticeSeverity.Error] = ShowError,
        };
    }

    /// <inheritdoc/>
    public void Notify(string message, NoticeSeverity severity) => _showActions[severity](message);

    /// <summary>The window has closed: a failure from now on, such as the last autosave's, goes to the system's message box.</summary>
    public void WindowClosed() => _showActions[NoticeSeverity.Error] = ShowErrorBox;

    /// <summary>Stops the timer that closes the banner.</summary>
    public void Dispose() => _bannerCloser.Dispose();

    private static void ShowErrorBox(string message)
    {
        var notice = ErrorNotice.From(message);
        SystemMessageBox.ShowError(notice.Title, notice.Detail);
    }

    private void ShowBanner(string message, InfoBarSeverity severity)
    {
        _banner.Severity = severity;
        _banner.Message = message;
        _banner.IsOpen = true;
        _bannerCloser.Change(_bannerLifetime, Timeout.InfiniteTimeSpan);
    }

    private void ShowError(string message)
    {
        if (_dialogs.CanShow == false)
        {
            _status.Text = message;
            return;
        }

        _ = _dialogs.ShowErrorAsync(ErrorNotice.From(message));
    }
}
