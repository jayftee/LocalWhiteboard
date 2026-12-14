# 13: Draw a multi-line or multi-arrow click by click

**What to build:** Clicking is the default way to draw a multi-line or multi-arrow. A click places the start, each
further click places a node, and the line grows until it is terminated. The finished line is the same object as any
other: selecting it later, its nodes are dragged, added and removed as today.

- While the line is being drawn, its last segment follows the pointer.
- Terminating the line adds it to the board as one undo step. Before that, nothing is on the board.
- Straight lines, straight arrows and the other shapes are drawn as today.

**Blocked by:** 05 (add and move nodes), 08 (draw onto an anchor and follow).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, "Drawing with the Shape tool" and "Anchors". This ticket changes the first:
it says a multi-line is drawn by one drag as a single segment.

## Decisions

- **Terminating:** a double-click places the last node and ends the line, and so does Enter, at the last node placed.
  A click that snaps onto an anchor, other than the first, also ends the line there.
- **Cancelling:** Escape drops the whole line. Backspace takes back the last node placed.
- **Changing tool** or shape kind terminates the line with the nodes placed, as does anything else that saves the board
  or changes it.
- **Drag:** a press that is dragged still draws a single segment at once, as today.
- **Shift** holds each segment to a multiple of 15° unless its far end is on an anchor.
- **Anchors:** only the start and the end attach. They are shown while the pointer is within reach, also between clicks.
- **Pen and touch:** a tap is a click, and a double-tap terminates.

## Acceptance

- [x] A multi-line and a multi-arrow are drawn with a click for the start and each node, and terminated as above.
- [x] The segment to the pointer is shown between clicks, with anchors highlighted.
- [x] The start and the end attach to anchors; the nodes between never do.
- [x] Snap to grid applies to free ends and nodes.
- [x] The line holds at most 100 nodes between its ends; one more is refused with a notice.
- [x] A line 4 screen px long or less is not kept.
- [x] One undo removes the whole line.
- [x] `docs/product-spec.md`, `GLOSSARY.md` where needed, and the connectors spec describe the new way of drawing.
- [x] `tests/ui-drivers/Run-Connectors.ps1` draws by clicking, and passes.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13:** built and tested through the editor session; the quality gate passes. A double-click that pans or is on
the ruler finishes nothing, and undo with only the start placed drops the line and undoes nothing else.

`Run-Connectors.ps1` passed 42 of 42 checks before those last two rules were added. On the final code it has not
completed: a screen capture overlay covered the window and the driver sent no input. Run it once more, then tick the last
two boxes and close.

Not checked on pen or touch hardware: a tap that moves more than 4 screen px counts as a drag.

**2026-12-13, closing:** the owner tried the app by hand and accepted it. `Run-Connectors.ps1` was not run again on the
final code, so its last full pass is the 42 of 42 above.

Later the same day every UI driver was run on the final code, `Run-Connectors.ps1` included: all 42 checks as expected.
