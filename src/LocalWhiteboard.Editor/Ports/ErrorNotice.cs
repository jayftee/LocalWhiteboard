namespace LocalWhiteboard.Editor.Ports;

/// <summary>
/// An <see cref="NoticeSeverity.Error"/> notice as a dialog shows it. The session words every error as what failed, a colon,
/// and why: what failed is the dialog's title, and why is its message.
/// </summary>
/// <param name="Title">What failed.</param>
/// <param name="Detail">Why, or empty when the notice gives no reason.</param>
public readonly record struct ErrorNotice(string Title, string Detail)
{
    private const string Separator = ": ";

    /// <summary>Splits an error notice at its first colon.</summary>
    /// <param name="message">The notice.</param>
    /// <returns>The title and the detail.</returns>
    public static ErrorNotice From(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var colon = message.IndexOf(Separator, StringComparison.Ordinal);
        return colon < 0 ? new ErrorNotice(message, string.Empty) : new ErrorNotice(message[..colon], message[(colon + Separator.Length)..]);
    }
}
