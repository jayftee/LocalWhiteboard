namespace LocalWhiteboard.Editor.Ports;

/// <summary>How the save picker starts.</summary>
/// <param name="Folder">The folder it opens in.</param>
/// <param name="SuggestedName">The file name it suggests, without the extension.</param>
/// <param name="Extension">The only extension it offers, such as <c>.png</c>.</param>
/// <param name="Description">What it calls files with that extension, such as "PNG picture".</param>
public sealed record SaveFileChoice(string Folder, string SuggestedName, string Extension, string Description);
