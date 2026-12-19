namespace LocalWhiteboard.Editor.Cursor;

/// <summary>With the Select tool and nothing being dragged: what of the selection the pointer is over.</summary>
[Flags]
public enum PointerOver
{
    /// <summary>Over none of the selection.</summary>
    None = 0,

    /// <summary>Over a selected object.</summary>
    Selection = 1,

    /// <summary>Over the round rotation handle.</summary>
    RotateHandle = 2,

    /// <summary>Over an end handle of a line or arrow, or a node handle of a multi-line.</summary>
    EndOrNodeHandle = 4,
}
