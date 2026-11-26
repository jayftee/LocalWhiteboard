namespace LocalWhiteboard.Editor.Cursor;

/// <summary>What the pointer is in the middle of, as far as the cursor is concerned.</summary>
public enum CursorDrag
{
    /// <summary>Nothing is being dragged.</summary>
    None,

    /// <summary>Panning the view.</summary>
    Pan,

    /// <summary>Moving the selection or the ruler.</summary>
    Move,

    /// <summary>Resizing the selection by a handle.</summary>
    Resize,

    /// <summary>Rotating the selection or the ruler.</summary>
    Rotate,

    /// <summary>Drawing, erasing, making a shape, lassoing or placing: the tool's own cursor stays.</summary>
    Tool,

    /// <summary>Dragging out a marquee.</summary>
    Marquee,
}
