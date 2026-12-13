# 12: UI-driver run for connectors

**What to build:** A UI-driver run that checks connectors in the running app: draw two boxes, join them with a
multi-arrow on their anchors, add and drag nodes with Alt and Shift, remove one with Ctrl+Alt, move a box, duplicate the
diagram, save and reopen.

**Blocked by:** 06 (remove nodes and hold right angles), 09 (attach and detach by dragging ends), 10 (attachments through
every other change), 11 (copies stay joined).

**Status:** ready-for-agent

**Reference:** `.scratch/connectors/spec.md`, "Testing Decisions".

- [ ] The script runs from start to end and checks the saved board file.
- [ ] Alt+click and Ctrl+Alt+click work in the real window.
- [ ] Anything found wrong is fixed or written up as a ticket.
- [ ] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.
