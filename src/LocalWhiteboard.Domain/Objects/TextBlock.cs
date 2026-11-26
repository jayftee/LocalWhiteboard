namespace LocalWhiteboard.Domain.Objects;

/// <summary>A text's words, where its top-left corner is before rotating, and the width it wraps at.</summary>
/// <param name="Text">The words.</param>
/// <param name="X">The left edge of its frame.</param>
/// <param name="Y">The top edge of its frame.</param>
/// <param name="WrapWidth">The width it wraps at, or 0 for one unwrapped block.</param>
public readonly record struct TextBlock(string Text, float X, float Y, float WrapWidth = 0f);
