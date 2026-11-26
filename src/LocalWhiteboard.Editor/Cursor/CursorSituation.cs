using LocalWhiteboard.Editor.Tools;

namespace LocalWhiteboard.Editor.Cursor;

/// <summary>Everything that decides the cursor.</summary>
/// <param name="Tool">The tool in effect: the Pan tool while Space is held.</param>
/// <param name="Drag">What is being dragged right now.</param>
/// <param name="Handle">The resize handle being dragged, or the one under the pointer, on its box.</param>
/// <param name="Over">With the Select tool and nothing being dragged: what of the selection the pointer is over.</param>
/// <param name="Ruler">Which part of the ruler the pointer is over (None when the ruler is off or the tool does not use it).</param>
public readonly record struct CursorSituation(
    ITool Tool,
    CursorDrag Drag = CursorDrag.None,
    HandleOnBox? Handle = null,
    PointerOver Over = PointerOver.None,
    RulerPart Ruler = RulerPart.None);
