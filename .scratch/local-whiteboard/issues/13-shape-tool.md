# 13: Shape tool

**What to build:** Drawing rectangles, ellipses, triangles, diamonds, lines and arrows by dragging.

- The kind, fill, colour and width come from the tool settings.
- With snap on, both ends go to the grid.
- Shift makes a square, or a line at a 15° step. The constraint is applied after snapping.
- A shape shorter than 4 screen pixels is dropped.
- While dragging, a preview shape is shown. It is committed as one undo step on release.

**Blocked by:** 11

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.1 and 2.10.

- [x] Session tests cover every kind, snap, Shift for squares and lines, the snap-then-constrain order, and dropping a
      tiny shape.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, closing:** `ShapeTool` (key S, cross cursor, clears the selection) starts a `ShapeGesture`. Its preview
is the session's `LiveObject`, and on release it is added with one `Board.Add`, so it is one undo step. The kind, fill,
colour and width come from `ToolSettings` (`ShapeKind`, `ShapeFill`, `InkColor`, `Width`, the raw slider value). Both ends snap. Shift then squares the shape, or turns a line or arrow to the nearest 15° step
(`SelectionRotation.Snapped`), keeping its length. So a Shift line's end may leave the grid. A shape whose corner-to-corner
length is not over 4 screen px is dropped (strictly `> 4`), and so is a press without a move. The release position is
ignored: the last preview is committed.

The session had no snap setting, so this ticket added `EditorSession.SnapToGrid` and `ToggleSnap()` (the G key, which
raises `PanelStateChanged` and a redraw). A `SetSnap(bool)` was rejected by CleanCoders CC0041. Saving snap with the
board and marking the board dirty are left to ticket 21. Tests: `ShapeToolTests` (34) and two new cases in `KeyMapTests`.
The quality gate passes.
