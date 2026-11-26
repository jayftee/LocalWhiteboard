namespace LocalWhiteboard.Editor.Ruling;

/// <summary>What part of the ruler a press hits.</summary>
internal enum RulerHit
{
    /// <summary>None of it: the press goes to the tool.</summary>
    None,

    /// <summary>The body, which a press moves.</summary>
    Body,

    /// <summary>The rotation handle, which a press rotates the ruler with.</summary>
    Handle,

    /// <summary>The strip along a long edge, where ink draws a straight line.</summary>
    Edge,
}
