# 05: Add and move nodes

**What to build:** A multi-line that is the only thing selected can be reshaped.

- Alt+click on a segment, away from its nodes, adds a node there.
- Dragging a node moves that node alone; the two segments that meet there follow. The end nodes drag the same way.
- There is no selected node, segments have no handles, and no key acts on a node.
- On a multi-line that is not the only thing selected, Alt+click does nothing special. Alt changes nothing on straight
  lines or other objects.
- A multi-line holds at most 100 nodes between its ends. Adding one more is refused with a notice.

**Blocked by:** 04 (draw and keep a multi-line).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, stories 5–7 and 11; "Editing with the Select tool".

- [ ] Alt+click on a segment adds a node; on a node, an end or an unselected multi-line it adds none.
- [ ] Any node, ends included, can be dragged, and snaps to the grid when Snap to grid is on.
- [ ] A new node snaps to the grid when Snap to grid is on.
- [ ] Adding and dragging are each one undo step, and Escape cancels a drag.
- [ ] The node limit is enforced by the board and the refusal shows a notice.
- [ ] Added nodes survive saving, reopening and the autosave.
- [ ] `docs/product-spec.md` has Alt+click in the keys table.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
