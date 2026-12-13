# 06: Remove nodes and hold right angles

**What to build:** The rest of node editing on a multi-line that is the only thing selected.

- Ctrl+Alt+click on a node between the ends removes it and joins its two neighbours with one segment. The ends are never
  removed. Ctrl+Alt+click elsewhere on that multi-line does nothing: the path is unchanged and the line stays selected.
- Shift while dragging a node between two segments puts it at the nearer of the two places that make one segment
  horizontal and the other vertical. Shift while dragging an end node holds its segment to a multiple of 15°.

**Blocked by:** 05 (add and move nodes).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, stories 8–11; "Editing with the Select tool" and "Testing Decisions".

- [x] Ctrl+Alt+click on a node between the ends removes it, as one undo step.
- [x] Ctrl+Alt+click on an end, a segment or an unselected multi-line removes nothing.
- [x] Shift+drag holds right angles on a middle node and 15° on an end node.
- [x] A staircase of three steps is built in one session test, using Alt+click and Shift+drags.
- [x] Shift+click, Ctrl+click and Ctrl+drag keep their meanings.
- [x] `docs/product-spec.md` has Ctrl+Alt+click in the keys table.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** `MultiLineObject` gains `WithNodeRemoved`, `SelectTool` takes Ctrl+Alt+click before the node
handles, and `NodeGesture` holds right angles or 15° with Shift. The quality gate passes. Ctrl+Alt+click and the Shift
drags were not checked in the running app; ticket 12 should cover them.

Choices the ticket did not settle:

- A node is removed on the press, as one is added. A drag that starts with Ctrl+Alt on the multi-line does nothing, so
  it neither copies nor moves it.
- A node stays when the path left without it would be 4 screen px long or less, as with a closed loop of one node.
- When the two neighbours of a dragged node are level with or upright to each other, the only right-angle places are on
  the neighbours themselves, so Shift holds nothing and the node follows the pointer.
- Ctrl+Alt+click with Shift also held is not a removal.
