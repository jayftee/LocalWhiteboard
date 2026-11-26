# 14: Selecting (click, Shift, marquee, lasso) and moving the selection

**What to build:**

- **Selecting with the Select tool**:
  - A click picks the top-most object (hit tolerance 6 screen px).
  - Shift adds or removes the object.
  - A click on empty board clears the selection, unless Shift is held.
  - A drag on empty board draws a marquee, which selects everything whose bounds it touches. It is ignored if it is 2
    units or smaller.
- **The lasso**: a stroke is picked if any of its world points is inside the loop; other objects are picked by their
  centre or a corner. If anything is picked, the tool switches to Select.
- **Moving the selection by dragging**:
  - With snap on, the top-left of the frames goes to the grid.
  - The move stops at the workspace edge.
  - The move is committed as one undo step, or not at all if nothing moved.
- **Tool switching**: changing to a tool other than Select clears the selection.
- **Out-of-date ids**: ids that are no longer on the board are dropped after every board change.

**Blocked by:** 11

**Status:** done

**Reference:** `docs/product-spec.md` section 2.3.

- [x] Session tests cover every rule above, including snapped moves and stopping at the workspace edge.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 13:** snap state is `EditorSession.SnapToGrid` (toggled by `ToggleSnap()` and the G key).
Read it there when snapping moves.

**2026-11-25, closing:** `SelectTool` (key V, arrow cursor, keeps the selection) and `LassoTool` (key Q, cross cursor,
clears it) are new. A Select press hit-tests the top-most object at 6 screen px:
- on a hit, Shift adds the object, or removes it with no move; otherwise an unselected object replaces the selection.
  The press then starts a `MoveGesture`.
- on a miss, the selection is cleared unless Shift is held, and a `MarqueeGesture` starts.

The move works on a copy of the board (`ShownObjects`) and commits once on release, only if it moved. With snap on, the
top-left of the rotated frames (no line width) goes to the grid through `GridSnap.Move`. The move is clamped so the
selection's drawn bounds (`Board.BoundsOf`, line width included) stop at the workspace edge.

The marquee adds every object whose `Bounds` strictly intersect it, unless it is 2 units or smaller both ways. Its
release always raises `PanelStateChanged`, even when it selects nothing. The lasso skips points 2 screen px or
closer, needs at least 3, picks strokes by `WorldPoints` and other objects by the middle or a corner of their `Bounds`,
and calls `SetTool(Select)` when it picks anything.

Tool switching and dropping stale ids were already in the session (`ClearsSelection`, `Selection.KeepOnly` on
`Board.Changed`); this ticket adds their tests. New: `SelectionSet.Remove`, the internal
`EditorSession.SelectionChanged()` (panels, cursor, redraw), and the read-only `EditorSession.Marquee` and
`LassoLoop` for ticket 23. Tests: `SelectToolTests`, `MoveSelectionTests`, `MarqueeTests`, `LassoToolTests` and
`SelectionUpkeepTests`, using the new shared `SessionHarness.Click`/`Drag` and `Boxes.Filled`. The quality gate passes.
