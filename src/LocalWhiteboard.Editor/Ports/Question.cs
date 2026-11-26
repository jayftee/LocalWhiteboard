namespace LocalWhiteboard.Editor.Ports;

/// <summary>What a dialog asks the person.</summary>
/// <param name="Title">The dialog's title.</param>
/// <param name="Message">The words under the title.</param>
public sealed record Question(string Title, string Message);
