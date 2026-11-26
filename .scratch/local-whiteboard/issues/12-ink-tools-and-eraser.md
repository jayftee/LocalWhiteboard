# 12: Ink tools (pen, pencil, highlighter) and the eraser

**What to build:**

- **Drawing ink** with the pen, pencil and highlighter:
  - The width is the slider value times the tool's multiplier. The pencil is 0.6× and the highlighter 3.5×.
  - The highlighter has its own colour (yellow at first); the other tools share one ink colour.
  - Pressure is recorded only for a real pen using the Pen tool.
  - Intermediate samples are taken in order, skipping steps shorter than 0.8 screen pixels.
  - Shift draws a straight line from the start point.
  - A stroke stops at 50,000 points, with a notice.
  - The stroke is added on release, as one undo step.
- **The eraser**: removes every object within 14 screen px of the pointer while dragging, committed as one undo step on
  release. Pressing with the pen's eraser end erases whatever tool is active.
- A stroke that the board refuses because it is full gives the limit notice.

**Blocked by:** 11

**Status:** done

**Reference:** `docs/product-spec.md` section 2.1.

- [x] Session tests cover every rule above, including the per-stroke cap and its notice, and the pen eraser end
      overriding the active tool.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 11:**
- Tools implement `LocalWhiteboard.Editor.Tools.ITool`; a press returns an `IGesture` that owns the drag state. Add each
  key to `Session/StandardKeys.cs`.
- `EditorSession.ToolFor` ignores the pen's eraser end for now (`if (input.IsEraser) return null;`). Make it return the
  eraser tool. The pan rules already come first.
- `ActiveTool` starts as `PanTool.Instance`; the app should start on the Pen.
- There is no `ToolSettings` yet; colours and width start here or in ticket 17.
- `PointerInput.Samples` are oldest first, ending with the current point. Notices go through `INotifier` with a
  `NoticeSeverity`.

**2026-11-25, closing:** done. There are 32 new session test cases in `tests/LocalWhiteboard.Editor.Tests/Session`
(`InkToolTests`, `EraserToolTests`, plus the new keys in `KeyMapTests`), and the quality gate passes (Editor at 98.7% of
lines and 93.2% of branches, highest CRAP 11).

- **Tools:** `InkTool.Pen`, `InkTool.Pencil` and `InkTool.Highlighter` (one class, its `Kind` is the `StrokeTool`) start
  a `DrawGesture`; `EraserTool.Instance` starts an `EraseGesture`. Keys P, N, L and E are in `StandardKeys`. All four
  use the Cross cursor.
- **The default tool is now the Pen.**
- **Routing:** `ToolFor` sends the pen's eraser end to the eraser. The pan rules still come first, so with the Pan tool,
  Space or the middle button the eraser end pans (pinned by `PanToolTests` and `PressRoutingTests`).
- **Settings:** a minimal `Editor/Properties/ToolSettings` (`EditorSession.Settings`) holds the ink colour (#1b1b1b), the
  highlighter colour (#ffe14d) and the width slider value (4), with `ColorFor(StrokeTool)`. Ticket 17 owns the rest.
- **Details pinned by tests:**
  - the colour, width and pressure mode are taken at the press;
  - every point stores the reported pressure, but only a real pen on the Pen tool makes a pressure-sensitive stroke;
  - the 0.8 px step is measured in board units as `0.8 / scale`, against the last point kept;
  - Shift replaces the points with the start point and the current one;
  - the release point is not added;
  - the cap notice is a `Warning`, repeated on every move once the stroke is full;
  - the eraser commits only when it removed something, so a miss adds no undo step.
- **Moves without samples:** a move with no samples is treated as one sample at its own position.
- **For rendering (tickets 22-23):** `IGesture` gained `LiveObject` (the stroke so far, rebuilt on each read) and
  `ShownObjects` (the eraser's working copy). The session exposes them as
  `EditorSession.LiveObject` and `EditorSession.ShownObjects`, which is the board's objects when no gesture overrides
  them.
- **The notifier:** `EditorSession.Notifier` is internal, for gestures.
- **Left for later:**
  - the ruler's claim on ink presses (ticket 19);
  - the eraser ring and hover (ticket 23).

