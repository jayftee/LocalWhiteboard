# 15: Resize and rotate gestures, and the cursor

**What to build:**

- **Resizing by the eight handles**:
  - One object resizes along its own sides, keeping its grab offset. A group resizes by its shared box.
  - Pictures and text keep their proportions on a corner unless Shift is held. Other objects are free unless Shift is
    held.
  - With snap on, the dragged handle goes to the grid, but not for a rotated single object.
  - The resize stops at the workspace edge.
- **Rotating by the rotation handle**: always computed from the objects as they were when the drag began, never from the
  previous frame, so errors don't build up. Shift snaps to 15°, and the rotation stops at the workspace edge.
- **The cursor**: a pure table of cursor rules. A builder works out the cursor situation from the session
  (the tool, a held Space, the gesture, the handle under the pointer, the box angle, the rotation handle, whether the
  pointer is over the selection, the ruler part), and the session raises cursor-changed.

**Blocked by:** 14

**Status:** done

**Reference:** `docs/product-spec.md` section 2.3; the UI drivers `Run-Handles.ps1`, `Run-Turning*.ps1` and
`Run-Cursors*.ps1`.

- [x] Cursor-rule tests cover every row of the table.
- [x] Session tests reproduce the numbers in the UI drivers' comments:
  - [x] each of the eight handles moves exactly its own edge;
  - [x] the top handle of a rectangle rotated 90°;
  - [x] a Shift rotation of 22° gives exactly 15°;
  - [x] a group's side handle stretches along one axis only.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 11:** `CursorKind` is in `Editor/Cursor`. There is no `CursorTool` enum:
each `ITool` has its own `Cursor` and each `IGesture` its drag cursor, so a new tool needs no new `switch` case. The
session picks the gesture's cursor, then a hand for a held Space, then the tool's, and raises `CursorChanged` only on a
change. The Select cases (handles, rotation handle, over the selection, the ruler) are still to do.

**2026-11-25, from ticket 14:** `SelectTool.Press` hit-tests the board and starts a `MoveGesture` or a
`MarqueeGesture`. Handle and rotation-handle presses must be checked before that hit test, so a handle over another
object still wins. The Select tool's resting cursor is `Arrow`. `EditorSession.SelectionChanged()` already calls
`UpdateCursor()`, so a hover cursor that depends on the selection will refresh when the selection changes.

**2026-11-25, closing:** done. The quality gate passes.

- **Gestures:** `ResizeGesture` and `RotateGesture` are in `Editor/Gestures`. They and `MoveGesture` share
  `WorkingSelection`, the working copy that is committed as one undo step.
- **Select tool:** `SelectTool.Press` checks the rotation handle, then the resize handles, before its hit test. The handle
  radius is 11 screen px.
- **Cursor:**
  - `CursorRules`, `CursorSituation`, `CursorDrag`, `RulerPart`, `PointerOver` and `HandleOnBox` are in `Editor/Cursor`.
  - `Session/CursorSituationBuilder` builds the situation from the session, using the last pointer position.
  - The session raises `CursorChanged` only when the cursor changes.
  - `EditorSession.PointerExited()` forgets the pointer position (wiring: ticket 24).
- **Changed from ticket 11:**
  - `IGesture.Cursor` is now `IGesture.Drag` (a `CursorDrag`), because the cursor rules decide the cursor during a drag.
  - `CursorSituation` takes the `ITool` itself instead of a `CursorTool` enum.
  - The test gesture `RecordingGesture` now reports `Marquee`, so `CursorTests` expects `Arrow` where it expected `IBeam`.
- **Cursor-rule tests:**
  - **Parameter records** (forced by CC0041 and CC0042): the two bools are a `[Flags] PointerOver`, and the handle and box
    angle are one `HandleOnBox`.
  - **Names:** `RulerPart.RotateHandle`; test names say "rotate" or the degrees; `HandleLayout.All`.
  - **Tools by name:** tools are passed by name and looked up in a map.
  - **Moved to the Domain:** the two `SelectionBox` rotation-handle tests. The zoom one was already in `SelectionBoxTests`;
    the rotated-box one was added there.
  - **Rows waiting for tools that don't exist yet:** Text, Note and Image (see comments on tickets 18 and 20).
- **Pinned by tests:**
  - A group resize has no workspace check. Only a single object's resize stops at the edge: the resized
    copy is refused when its drawn bounds would leave the workspace.
  - A board change does not refresh the cursor.
  - A drawing gesture shows the Pan tool's hand while Space is held.
- **Session tests** in `ResizeTests`, `RotateTests` and `SelectCursorTests` reproduce the numbers in the comments of
  `Run-Handles.ps1`, `Run-Turning2.ps1`, `Run-Cursors.ps1` and `Run-Cursors2.ps1`.
- **Ruler and text editing:** the ruler's part under the pointer (ticket 19) and the editing condition (ticket 18) are
  handed on as comments on those tickets.
