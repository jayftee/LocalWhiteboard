# 03: Drag the end of a straight line or arrow anywhere

**What to build:** A straight line or arrow that is the only thing selected has its two end handles, as today. Dragging
one moves that end to wherever the pointer is, not only along the line. The other end stays where it is.

**Blocked by:** 01 (lines and arrows as their own kind of object).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, "Editing with the Select tool" and story 1.

- [ ] Either end can be dragged in any direction; the other does not move.
- [ ] The dragged end snaps to the grid when Snap to grid is on.
- [ ] Shift holds the segment to a multiple of 15°, as drawing a line does.
- [ ] One drag is one undo step, and Escape cancels it.
- [ ] `docs/product-spec.md` describes the end handles.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
