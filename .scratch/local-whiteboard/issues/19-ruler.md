# 19: Ruler

**What to build:** The ruler as editor state.

- **On and off**: R or the toolbar button. It first appears at the view centre, upright.
- **Its parts**: the rotation handle, the body, and the edge strip where ink starts a straight line (10 screen px inside to
  18 outside a long edge). Distances are measured in screen pixels.
- **Interaction**:
  - dragging the body moves the ruler;
  - dragging the handle rotates it, and Shift snaps to 15°;
  - ink started in the edge strip draws a straight line along that edge, limited to the ruler's length;
  - a tap on the ruler that never moves is discarded.
- **Priority**: the ruler gets the first claim on a press, except with the Hand tool and the eraser.
- **Saving**: the ruler is never saved or exported.
- **The cursor**: the ruler's part under the pointer feeds the cursor situation.

**Blocked by:** 12, 15

**Status:** done

**Reference:** `docs/product-spec.md` section 2.9; the UI driver `Run-Cursors2.ps1` (the ruler checks).

- [x] Session tests cover every rule above, at more than one zoom level.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 15:** the cursor rules already handle the ruler:

- `Cursor/RulerPart` has `Body` and `RotateHandle`.
- `CursorRules.Choose` gives the ruler the first say after the Pan tool, and its tests pass.
- `Session/CursorSituationBuilder` always passes `RulerPart.None`.

What's left for this ticket:

- Work out the part under the pointer in the builder. Use `None` for the Pan tool and the
  eraser.
- Give the ruler's move and rotate gestures `CursorDrag.Move` and `CursorDrag.Rotate`.

**2026-11-25, closing:** the ruler is `Ruler` (Editor/Ruling), reached as `EditorSession.Ruler`.

- **State**: `IsOn`, `Middle` and `Angle`, plus `HandleMiddle` and the constants `Length` (900), `HalfThickness` (34) and
  `HandleOffset` (20) for the renderer. It is not part of the board, so nothing saves or exports it.
- **Toggling**: `EditorSession.ToggleRuler()`, bound to R, for the toolbar button too. The first time, it is placed upright
  at the view centre; after that it comes back where it was. `PanelState.RulerChecked` checks the button.
- **Presses**: `PointerPressed` offers each press to `Ruler.Claim` before the tool. The Hand tool, Space, the middle
  button and the eraser (the tool or the pen's eraser end) are never claimed, as `ToolFor` has turned them into the Pan
  and Eraser tools by then. The claim checks the handle first (13 px), then the edge strip for ink tools only (10 px
  inside to 18 px outside, and 4 px past an end), then the body.
- **Gestures**:
  - `RulerMoveGesture` drags the body, with `CursorDrag.Move`.
  - `RulerRotateGesture` rotates it to face the pointer, with Shift snapping to 15° through `SelectionRotation.Snapped`,
    and `CursorDrag.Rotate`.
  - `RuledStrokeGesture` draws the straight line along the nearer edge, clamped to the ruler's length. It ignores pen
    pressure, and drops a line of 2 screen px or less.
- **Cursor**: `CursorSituationBuilder` asks `Ruler.PartAt` for the part under the pointer.
  The edge strip counts as none of it, so ink keeps its own cursor there.

Pinned by tests:
- Cancelling a ruler drag (a second finger, or the system taking the pointer) leaves the ruler where it was dragged to.
- Turning the ruler off with R in the middle of a drag lets the drag finish.

Tests: `tests/LocalWhiteboard.Editor.Tests/Ruling/RulerTests.cs`, with every rule that depends on screen pixels checked at
zoom 1 and 2. The quality gate passes.
