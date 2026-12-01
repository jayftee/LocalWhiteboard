# 09: UI-driver run for group and align

**What to build:** UI-driver scripts that check, in the built app, what the session tests can't: the keys reaching the
commands through the window, the Group, Ungroup and Align ▾ controls beside the stacking buttons and their greyed-out
states, Shift/Ctrl+click and Ctrl+drag with the real pointer, the reference outline on screen, and a grouped board
surviving save, close and reopen.

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08.

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, Testing Decisions; the existing UI-driver scripts.

- [ ] A script groups, ungroups and nests through Ctrl+Shift+G, Ctrl+Shift+U and the buttons.
- [ ] A script builds a selection with Shift/Ctrl+click and Shift/Ctrl+marquee, and copies with Ctrl+drag.
- [ ] A script runs all six aligns, with several items and with one, and checks the greyed-out state.
- [ ] A grouped board is saved, reopened, and still grouped.
- [ ] The full UI-driver run passes.
- [ ] Meets the spec's Definition of Done.

## Comments
