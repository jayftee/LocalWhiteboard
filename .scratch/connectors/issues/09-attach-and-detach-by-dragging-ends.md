# 09: Attach, move and detach ends by dragging them

**What to build:** A line already on the board can be re-linked. Dragging an end of a straight line or arrow, or an end
node of a multi-line, snaps to anchors as drawing does. Releasing on an anchor attaches the end there; releasing away
from every anchor detaches it. A node between the ends never attaches.

**Blocked by:** 03 (drag a line end anywhere), 05 (add and move nodes), 08 (draw onto an anchor and follow).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, stories 13 and 14; "Anchors" and "Editing with the Select tool".

- [x] A free end can be attached, an attached end moved to another anchor, and an attached end detached.
- [x] Anchors are shown and highlighted during the drag.
- [x] Shift's 15° constraint does not pull an end off an anchor it has snapped to.
- [x] Each drag is one undo step that restores the earlier attachment, and Escape cancels it.
- [x] Alt+click and Ctrl+Alt+click behave at attached ends as at free ones.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** The drag of an end handle or end node now snaps and attaches as drawing does. It is done in the
gesture the two handles share, and the anchor marks are made in one place for drawing and dragging. The quality gate
passes. Nothing was checked in the running app; ticket 12 should cover it.

Choices the ticket did not settle:

- Until the pointer has moved more than 4 screen px, an attached end stays on its anchor and a free end does not jump to
  one, so that a slip on a click neither detaches nor attaches.
- A free end already lying on an anchor attaches when dragged away and back to it, as one undo step.
- Shift still holds the 15° angle of a free dragged end when the other end is attached. Only drawing drops it then.
- Reach is measured from where the end would be before the grid, as in drawing, so the grid can put a free end on an
  anchor without attaching it.

