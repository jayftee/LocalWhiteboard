# 05: Add and move nodes

**What to build:** A multi-line that is the only thing selected can be reshaped.

- Alt+click on a segment, away from its nodes, adds a node there.
- Dragging a node moves that node alone; the two segments that meet there follow. The end nodes drag the same way.
- There is no selected node, segments have no handles, and no key acts on a node.
- On a multi-line that is not the only thing selected, Alt+click does nothing special. Alt changes nothing on straight
  lines or other objects.
- A multi-line holds at most 100 nodes between its ends. Adding one more is refused with a notice.

**Blocked by:** 04 (draw and keep a multi-line).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, stories 5–7 and 11; "Editing with the Select tool".

- [x] Alt+click on a segment adds a node; on a node, an end or an unselected multi-line it adds none.
- [x] Any node, ends included, can be dragged, and snaps to the grid when Snap to grid is on.
- [x] A new node snaps to the grid when Snap to grid is on.
- [x] Adding and dragging are each one undo step, and Escape cancels a drag.
- [x] The node limit is enforced by the board and the refusal shows a notice.
- [x] Added nodes survive saving, reopening and the autosave.
- [x] `docs/product-spec.md` has Alt+click in the keys table.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** `MultiLineObject` gains `SegmentAt`, `WithNodeAdded` and `WithNodeMoved`, and the board refuses a
node past the 100th (`BoardUsage.SurplusNodes`). A node drag and a line-end drag now share `PointDragGesture`. The quality
gate passes and the Release build is clean. Alt+click was **not** checked in the running app: the driver could not bring
the window to the front. Ticket 12 should cover it.

Choices the ticket did not settle:

- A node is added on the press, where the pointer is (or the nearest grid point), not moved onto the segment. When the
  grid point is an end of that segment, none is added.
- Alt+click with Shift or Ctrl also held adds nothing, which leaves Ctrl+Alt+click to ticket 06.
- A file with more than 100 nodes opens as it is. Its nodes can be dragged, and no more can be added.
- As for a line end, a drag that leaves the whole path 4 screen px long or less changes nothing.
