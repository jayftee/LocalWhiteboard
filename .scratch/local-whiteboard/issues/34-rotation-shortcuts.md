# 34: Rotation shortcuts: Ctrl+arrows for quarter turns, 15° steps and setting the angle to 0°

**What to build:** Keyboard shortcuts for rotating the selection, which until now only had buttons.

| Keys | Command | Behaviour |
|---|---|---|
| Ctrl+Left | Rotate left | A quarter turn anticlockwise about the middle of the selection box (the existing `RotateLeft`, the Turn left button). |
| Ctrl+Right | Rotate right | A quarter turn clockwise about the middle of the selection box (the existing `RotateRight`, the Turn right button). |
| Ctrl+Shift+Left | Rotate 15° left | Rotates the selection by 15° anticlockwise about the middle of the selection box. |
| Ctrl+Shift+Right | Rotate 15° right | Rotates the selection by 15° clockwise about the middle of the selection box. |
| Ctrl+Up | Set angle to 0° | Each selected object stands upright about the middle of its own frame. |

Rules for every command:
- Each is one undo step.
- With nothing selected, nothing happens.
- A rotation that would put anything past the workspace edge is refused. The notice is the Turn buttons' warning: "That
  would put something past the edge of the workspace."

The 15° steps rotate *by* 15°. They do not snap to the next multiple of 15°, which is what Shift does on the rotation
handle.

**Set angle to 0°:**
- **Most objects:** pictures, text, notes, rectangles, ellipses and ink get angle 0, each about the middle of its own
  frame. A mixed selection works the same way.
- **Lines and arrows** are judged by their direction, as Shift-snapping on the rotation handle already does
  (`SelectionRotation.Direction`). They end up pointing right, horizontal through their middle. A slanted line that was
  never rotated is stored with angle 0 and slanted corners, so it must still go horizontal. A line that already points
  left goes to pointing right.
- **Already upright:** when nothing would change, there is no commit and no undo step.

**Keys that are not bound:**
- **Ctrl+Shift+Up:** through the key map's Shift fallback, it does the same as Ctrl+Up. That is wanted.
- **Ctrl+Down and Ctrl+Shift+Down** stay unbound.

**Tooltips:** every button that has a shortcut shows it in its tooltip, in the form "Name (keys)". The app already
does this for every button with a shortcut, except Turn left and Turn right, which had none. Their tooltips gain
"(Ctrl+Left)" and "(Ctrl+Right)", and mention Ctrl+Shift for 15° steps and Ctrl+Up for 0°. Buttons with no shortcut
keep their tooltips as they are: Zoom in, Zoom out, Fit, Export PNG, the alignment buttons, Board background and Dark
board.

**Spec updates:**
- Remove "a quarter-rotation shortcut" from the spec's Out of Scope list.
- Add the new keys to the key table in `docs/product-spec.md` section 2.14.
- Record the change in the spec's Product Decisions.

**Blocked by:** 16, 24, 28. It comes after the full UI-driver run, so that run checks the app as first specified.

**Status:** done

**Reference:** the Turn left and Turn right tooltips in `Panels/ActionsPanel.xaml`; `StandardKeys`, where Ctrl+arrows do
nothing yet; `docs/product-spec.md` sections 2.3 and 2.14.

- [x] Session tests cover:
  - each key through the key map, and each new command called directly;
  - lines and arrows going horizontal, whether they were rotated or never rotated;
  - a mixed selection;
  - the refusal at the workspace edge and its notice;
  - no undo step when already upright;
  - Ctrl+Down doing nothing.
- [x] The Turn left and Turn right tooltips show their shortcuts, and no button with a shortcut is missing it.
- [x] The spec's Out of Scope list, the key table and the Product Decisions are updated.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from the discussion after ticket 16:** the user chose the keys and the line behaviour. Lines and arrows
point right, horizontally, rather than being skipped. The command is named "Set angle to 0°" rather than "reset", because
the board does not remember how an object was first drawn. The glossary's word is Rotate, so the methods could be named
something like `RotateLeft`, `RotateRight`, `RotateStepLeft`, `RotateStepRight` and `SetAngleToZero`.

**2026-11-26: done.**
- **Domain:** `BoardObject.Upright()` sets the angle to 0 about the frame's middle. `ShapeObject` overrides it for lines
  and arrows: it rebuilds them horizontal through their middle, pointing right, with both ends at exactly the same Y. So
  their direction afterwards is exactly 0, and a second Ctrl+Up finds nothing to change.
- **Editor:** `SelectionCommands` gains `RotateStepLeft`, `RotateStepRight` (by `SelectionRotation.SnapStep`) and
  `SetAngleToZero`. `SetAngleToZero` changes only the objects whose `SelectionRotation.Direction` isn't 0, so an upright
  selection commits nothing. `StandardKeys.BindRotations` binds the five keys. They are not bound while editing, so
  Ctrl+arrows still move by word inside the edit box.
- **App:** the Turn left and Turn right tooltips name their keys. Every other button with a shortcut already showed it.
- **Tests:**
  - `UprightTests` (Domain) covers every framed kind, a line never rotated, a rotated arrow, a line pointing left, and
    an exact 0 direction afterwards.
  - `RotationShortcutTests` (session) covers every key through the key map and the commands called directly. It also
    covers a mixed selection (a box, a slanted line never rotated, a rotated arrow), Ctrl+Shift+Up, no undo step when
    upright or on a second press, the edge refusal and its notice, nothing selected, and Ctrl+Down with and without
    Shift.
  - `NudgeCommandTests.Ctrl_with_an_arrow_is_not_a_shortcut` pinned "Ctrl+Left does nothing". It now uses
    Ctrl+Down, the arrow that stays unbound, and is renamed
    `NudgeCommandTests.Ctrl_Down_does_not_nudge_as_Ctrl_with_an_arrow_never_nudges`. (Corrected by ticket 38: this
    line first gave only the old name.)
- **Docs:** the spec's Out of Scope line is gone, and the Product Decisions have the entry. `docs/product-spec.md` 2.14
  has the keys, and the backlog item is gone.

The quality gate passes. The UI-driver scripts neither press Ctrl+arrows nor read these tooltips, so none needed
changing.
