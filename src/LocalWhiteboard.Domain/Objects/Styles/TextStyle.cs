namespace LocalWhiteboard.Domain.Objects.Styles;

/// <summary>How the whole of a text or note is set. The default is plain and left-aligned.</summary>
/// <param name="Bold">Whether the letters are bold.</param>
/// <param name="Italic">Whether the letters are italic.</param>
/// <param name="Underline">Whether the lines are underlined.</param>
/// <param name="Align">Where each line sits in the block.</param>
public readonly record struct TextStyle(bool Bold = false, bool Italic = false, bool Underline = false, TextAlign Align = TextAlign.Left);
