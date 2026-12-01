# 09: UI-driver run for group and align

**What to build:** UI-driver scripts that check, in the built app, what the session tests can't: the keys reaching the
commands through the window, the Group, Ungroup and Align ▾ controls beside the stacking buttons and their greyed-out
states, Shift/Ctrl+click and Ctrl+drag with the real pointer, the reference outline on screen, and a grouped board
surviving save, close and reopen.

**Blocked by:** 01, 02, 03, 04, 05, 06, 07, 08.

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, Testing Decisions; the existing UI-driver scripts.

- [x] A script groups, ungroups and nests through Ctrl+Shift+G, Ctrl+Shift+U and the buttons.
- [x] A script builds a selection with Shift/Ctrl+click and Shift/Ctrl+marquee, and copies with Ctrl+drag.
- [x] A script runs all six aligns, with several items and with one, and checks the greyed-out state.
- [x] A grouped board is saved, reopened, and still grouped.
- [x] The full UI-driver run passes.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** `tests/ui-drivers/Run-Groups.ps1` drives the Release build on the drive board and checks, from
the autosave and the capture (28 checks, all passing):
- picking with Ctrl+click, Shift+click, a Ctrl marquee and a Shift marquee; Group and Ungroup greyed out when they can't
  act, Align enabled with two picked;
- Ctrl+Shift+G and the Group button, nesting, Ctrl+Shift+U and the Ungroup button one level at a time, the stacking order
  kept, a click on a member picking the group and a drag moving it whole, Ctrl+Shift+U leaving a text un-underlined;
- Ctrl+drag copying a group as a new group of new objects, the original staying put;
- all six aligns against the reference, picked in both orders, and with one object picked; the reference outlined more
  heavily on screen;
- a grouped board opened again (from a copy of its autosave) still grouped, a drag from a member moving the group.

The driver gained `Find-Named`, `Press-Named` and `Test-NamedEnabled`, which find a control by its accessible name
through UI Automation and click it with the real pointer, so the new buttons and the Align menu's items need no pixel
places.

The full run (`Run-All.ps1`) found that adding Group, Ungroup and Align to the right-hand panel, which is centred down the
window, moved every button in it about 55 px up: the scripts that press the arrange, Duplicate and quarter-turn buttons by
place (Actions, Cursors2, CopyPicture, Turning, Turning2, Handles) were pressing the wrong ones. The places in `$UI` were
measured again with `Find-Named`; Actions (10/10), Cursors2 (28/28) and CopyPicture (14/14) pass, and Turning, Turning2
and Handles, which print no totals, were checked against the expected values in their comments. Cursors (30/30),
EditEntry (13/13), Export (4/4), Snap (19/19), TextFormat (19/19) and TextWrap (30/30) passed, and Editing matched its
comment.

Not covered in the real app, and covered by the session tests instead: Align greyed out when a single object is alone on
the board, and saving through the Save command (the script reopens a copy of the autosave, since saving over the shared
test board would change it for the scripts that run after).
