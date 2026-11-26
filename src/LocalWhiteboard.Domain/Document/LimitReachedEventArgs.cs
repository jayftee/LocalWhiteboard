namespace LocalWhiteboard.Domain.Document;

/// <summary>Why a change was refused because the board is full.</summary>
/// <param name="message">Why, in plain words, for the person.</param>
public sealed class LimitReachedEventArgs(string message) : EventArgs
{
    /// <summary>Gets why, in plain words, for the person.</summary>
    public string Message { get; } = message;
}
