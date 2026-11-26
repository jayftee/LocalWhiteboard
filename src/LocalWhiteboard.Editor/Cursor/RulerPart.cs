namespace LocalWhiteboard.Editor.Cursor;

/// <summary>Which part of the ruler the pointer is over.</summary>
public enum RulerPart
{
    /// <summary>Not over the ruler, or the ruler is off.</summary>
    None,

    /// <summary>Over the ruler itself, which a press moves.</summary>
    Body,

    /// <summary>Over the ruler's rotation handle.</summary>
    RotateHandle,
}
