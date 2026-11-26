namespace LocalWhiteboard.Launcher;

/// <summary>A registry key and the text of its default value.</summary>
/// <param name="SubKey">The key, under the user's file classes.</param>
/// <param name="Value">The key's default value.</param>
internal sealed record RegistryDefault(string SubKey, string Value);
