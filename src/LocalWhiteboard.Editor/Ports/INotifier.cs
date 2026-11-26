namespace LocalWhiteboard.Editor.Ports;

/// <summary>The one channel for messages to the person. The App decides how each is shown.</summary>
public interface INotifier
{
    /// <summary>Tells the person something.</summary>
    /// <param name="message">What to say, in plain words.</param>
    /// <param name="severity">How much it matters.</param>
    void Notify(string message, NoticeSeverity severity);
}
