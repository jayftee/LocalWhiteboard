# 12: UI-driver run for connectors

**What to build:** A UI-driver run that checks connectors in the running app: draw two boxes, join them with a
multi-arrow on their anchors, add and drag nodes with Alt and Shift, remove one with Ctrl+Alt, move a box, duplicate the
diagram, save and reopen.

**Blocked by:** 06 (remove nodes and hold right angles), 09 (attach and detach by dragging ends), 10 (attachments through
every other change), 11 (copies stay joined).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, "Testing Decisions".

- [x] The script runs from start to end and checks the saved board file.
- [x] Alt+click and Ctrl+Alt+click work in the real window.
- [x] Anything found wrong is fixed or written up as a ticket.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** `tests/ui-drivers/Run-Connectors.ps1` drives the Release build on a board it makes itself and
checks 35 things, all as expected: the steps above, the anchor highlight while drawing, an end dragged off its anchor,
back and onto another one, the line following while a box is dragged, the marquee picking by path, a deleted box leaving
its line, and the saved and reopened board. Nothing was found wrong in the app. The quality gate passes.

The shape-kind buttons now have accessible names (their tooltips' text), so that the driver can press them.

Not checked in the running app, and covered by the session tests only: resizing, turning, nudging, aligning,
distributing and grouping with lines; Copy and Paste and Ctrl+drag; the eraser; colour and width; straight lines and
arrows attached to anchors. The other `Run-*.ps1` scripts were not run again.
