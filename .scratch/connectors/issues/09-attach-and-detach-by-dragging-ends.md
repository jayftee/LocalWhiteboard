# 09: Attach, move and detach ends by dragging them

**What to build:** A line already on the board can be re-linked. Dragging an end of a straight line or arrow, or an end
node of a multi-line, snaps to anchors as drawing does. Releasing on an anchor attaches the end there; releasing away
from every anchor detaches it. A node between the ends never attaches.

**Blocked by:** 03 (drag a line end anywhere), 05 (add and move nodes), 08 (draw onto an anchor and follow).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, stories 13 and 14; "Anchors" and "Editing with the Select tool".

- [ ] A free end can be attached, an attached end moved to another anchor, and an attached end detached.
- [ ] Anchors are shown and highlighted during the drag.
- [ ] Shift's 15° constraint does not pull an end off an anchor it has snapped to.
- [ ] Each drag is one undo step that restores the earlier attachment, and Escape cancels it.
- [ ] Alt+click and Ctrl+Alt+click behave at attached ends as at free ones.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
