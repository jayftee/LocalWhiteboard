# 11: Editor session, the tool and gesture framework, and the Pan tool

**What to build:** The editor core's backbone and the seam all later Editor tickets are tested through.

- **The session façade** owns the board, the viewport, the selection set, the active tool and tool settings, and the
  current gesture. Every port is injected.
- **Input** comes in as platform-neutral pointer and key input: position, device (mouse, pen, touch), buttons, pressure,
  the pen's eraser flag, modifiers, and intermediate samples.
- **Tools and gestures**: each tool is an object, and a press returns a gesture that owns its own drag state. Move,
  release and cancel go to the active gesture.
- **Events**: the session raises redraw-needed, panel-state-changed, cursor-changed and notice events. Notices go through
  the one notifier port, with a severity.
- **Which tool a press goes to**: the middle button, a held Space and the Hand tool pan; the pen's eraser end erases; a
  right press is ignored; a second touch finger cancels the gesture and starts a pinch.
- **The key map**: keys and modifiers map to commands. This ticket wires the tool keys, Space, and Ctrl+0. Later tickets
  register more commands.
- **The Pan tool**: dragging pans.

**Blocked by:** 07, 10

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.1 and 2.14.

- [x] Session tests drive pointer and key input with fake ports, and check the view, the active tool and the events
      raised.
- [x] Adding a tool means adding one class and one key-map entry. No other file needs a new `switch` case.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 10:** the view is `LocalWhiteboard.Editor.Viewing.Viewport`.
- The session builds it with the same `TimeProvider` it uses elsewhere (ADR 0008).
- When the view changes, call `RefineTimer.ViewChanged(board.Objects.Count)` and redraw on `Due`. A `Viewport.Changed`
  must also:
  - re-place the text editor;
  - update the cursor;
  - schedule an autosave, because the view is saved with the board.
- Pan with Space or the Pan tool is `PanTo(startPan + pointer delta)`, measured from where the drag started.
- A pinch is `StartPinch` when a second touch lands. Then call `Move` on each move, and drop the pinch when fewer than two
  touches remain.

**2026-11-25, closing:** done. The code is in `LocalWhiteboard.Editor`, under `Session/`, `Tools/`, `Gestures/`,
`Input/`, `Ports/`, `Cursor/` and `Selection/`. There are 58 new tests in `tests/LocalWhiteboard.Editor.Tests/Session`,
and the quality gate passes (Editor at 99.4% of lines and 91.7% of branches, highest CRAP 11).

- **Shape of the API:**
  - `EditorSession(EditorPorts)` owns the `Board`, the `Viewport`, the `Selection` (`SelectionSet`, the id set), the
    `ActiveTool`, the gesture in progress and any pinch. `EditorPorts` has required `Clock` (`TimeProvider`) and
    `Notifier` (`INotifier`) for now; later tickets add their ports to it.
  - Input: `PointerPressed`/`Moved`/`Released`/`Canceled(PointerInput)`, `KeyDown`/`KeyUp(KeyInput)` (return whether
    the key was a shortcut), `Wheel(WheelInput)` and `Resize`. `PointerInput` carries the id, screen position, device,
    buttons, pressure, the eraser flag, modifiers and the intermediate samples (oldest first, ending with this one: the App
    reverses WinUI's newest-first list).
  - Commands so far: `SetTool(ITool)` and `ResetZoom()`.
  - Events: `RedrawNeeded`, `PanelStateChanged` (tool, selection, board or zoom changed; ticket 17 adds the computed
    state), `CursorChanged` (only on a real change, with `Cursor` as a `CursorKind`). Notices go through
    `INotifier.Notify(message, NoticeSeverity)`; a full board's refusal is a `Warning`.
  - `ITool` is `Cursor`, `ClearsSelection` and `Press(session, input)`, which returns an `IGesture` or null. `IGesture`
    is `Cursor`, `Move`, `Release` and `Cancel`. Each tool is a class with a static instance (`PanTool.Instance`).
  - `StandardKeys` is the one table of shortcuts: H, Space (down and up) and Ctrl+0. A tool adds its key there.
- **Routing:** a right press is ignored; middle, a held Space or the Pan tool pan
  (beating the eraser end); a mouse press without the left button is ignored; a second pointer is ignored; exactly two
  fingers cancel the gesture and start a pinch, which ends when fewer than two remain. Releasing any pointer ends the
  gesture. An ignored press asks for no redraw.
- **Key map:** only Ctrl and Shift tell chords apart (Alt is never read), and a Shift chord with no command of its own
  runs the unshifted one, so Shift+H and Ctrl+Shift+0 work. `KeyDown` returns true for every shortcut; the App decides
  what to do with the return value.
- **Left for later tickets, on purpose:**
  - the pen's eraser end is ignored until ticket 12 adds the eraser (see ticket 12);
  - tool settings arrive with tickets 12 and 17;
  - the default tool is Pan until ticket 12 adds the Pen;
  - the cursor is the gesture's, then a hand for Space, then the tool's; ticket 15 adds the cursor rules for the Select
    cases;
  - text-editor placement (18) and autosave on a view change (21) can subscribe to `Viewport.Changed`.
- **Vocabulary:** "canvas" means the screen control, as `Viewport` already used it, not the board. "Contacts" is an
  internal class for the pointers down.

