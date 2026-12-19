# 03: Drag the end of a straight line or arrow anywhere

**What to build:** A straight line or arrow that is the only thing selected has its two end handles, as today. Dragging
one moves that end to wherever the pointer is, not only along the line. The other end stays where it is.

**Blocked by:** 01 (lines and arrows as their own kind of object).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, "Editing with the Select tool" and story 1.

- [x] Either end can be dragged in any direction; the other does not move.
- [x] The dragged end snaps to the grid when Snap to grid is on.
- [x] Shift holds the segment to a multiple of 15°, as drawing a line does.
- [x] One drag is one undo step, and Escape cancels it.
- [x] `docs/product-spec.md` describes the end handles.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** every straight line or arrow selected alone now has two handles, on its ends, plus the rotation
handle. That includes a diagonal one that was never rotated, which before showed the eight box handles. An end handle
shows the move cursor. A moved line is stored like a drawn one, as its two ends with no angle. The UI driver
`Run-TextWrap.ps1` is updated to
match, and passes against the Release build (32 of 32). The quality gate passes.
