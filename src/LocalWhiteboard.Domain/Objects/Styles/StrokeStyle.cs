namespace LocalWhiteboard.Domain.Objects.Styles;

/// <summary>How the size slider becomes a line width for each ink tool, how opaque each tool is, and the text sizes the slider gives.</summary>
public static class StrokeStyle
{
    /// <summary>What the size slider is multiplied by to give the tool's line width.</summary>
    /// <param name="tool">The ink tool.</param>
    /// <returns>The multiplier.</returns>
    public static float Multiplier(StrokeTool tool) => tool switch
    {
        StrokeTool.Pencil => 0.6f,
        StrokeTool.Highlighter => 3.5f,
        _ => 1f,
    };

    /// <summary>How opaque the tool's ink is, from 0 to 1.</summary>
    /// <param name="tool">The ink tool.</param>
    /// <returns>The opacity.</returns>
    public static float Alpha(StrokeTool tool) => tool switch
    {
        StrokeTool.Pencil => 0.85f,
        StrokeTool.Highlighter => 0.35f,
        _ => 1f,
    };

    /// <summary>The text size the size slider gives.</summary>
    /// <param name="slider">The size slider's value.</param>
    /// <returns>The text size.</returns>
    public static float TextSize(float slider) => 8f + (slider * 2.5f);

    /// <summary>The note font size the size slider gives.</summary>
    /// <param name="slider">The size slider's value.</param>
    /// <returns>The font size.</returns>
    public static float NoteFontSize(float slider) => 10f + (slider * 2f);
}
