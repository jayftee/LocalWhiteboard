# 24: WinUI shell: a working whiteboard window

**What to build:** The real window, with fixed pixel positions, so the UI-driver scripts line up with it.

- **The window**: 1280×800, with the app icon.
- **The layout**, split into user controls:
  - the top bar;
  - the left tool panel, including the shape kinds;
  - the right actions panel;
  - the bottom properties panel, built from the palettes and the shape list;
  - the canvas inside the cursor host;
  - the text edit box and the notice banner.
- **Input**:
  - canvas pointer, wheel, double-tap, drag-over and drop events are converted to editor input;
  - keys are routed at the root with `handledEventsToo`, but the slider and the edit box keep their own keys, except F1
    and Ctrl+B/I/U;
  - after a button press, focus goes back to the canvas.
- **Output**: the window applies the panel state, the cursor, redraw requests, notices, and the edit box's position,
  style and angle. All of it comes from the session.

After this ticket you can draw, select, transform, edit text, use the ruler and snap, and undo, in the running app. Files
and the clipboard come in ticket 25.

**Blocked by:** 18, 23

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.1 to 2.8; the `$UI` table in `tests/ui-drivers/AppDriver.ps1`.

- [x] The window's code-behind only translates input and applies state. It stays well under the 500-line class limit
      and makes no decisions (any decision found there moves to the Editor, with tests).
- [x] A capture at 1280×800 shows the buttons at the positions of the `$UI` table in `AppDriver.ps1`.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, decided by the owner: make the panels opaque.**

- **Why:** a `Panel` style built on WinUI's card colours doesn't work here. In dark mode these are almost invisible over the board:
  - the fill, `CardBackgroundFillColorDefault`, is white at 5% (at 70% in light);
  - the border, `CardStrokeColorDefault`, is black at 10%;
  - the dividers, `DividerStrokeColorDefault`, are white at 8%.

  So the dots and grid would run through the panels, and the buttons and dividers would lose their definition.
- **What to use**, as theme resources, so light and dark both follow `RequestedTheme`. This applies to every panel: the
  top bar and the left, right and bottom panels.
  - **Panel fill:** `SolidBackgroundFillColorTertiaryBrush` (#F9F9F9 in light, #282828 in dark).
  - **Panel border:** `SurfaceStrokeColorDefaultBrush` (grey at 40%, which shows on both boards).
  - **Dividers:** keep `DividerStrokeColorDefaultBrush` in light. In dark, use a stronger stroke so they stay visible on
    #282828. Check this in a capture.
- **What it doesn't touch:** positions, sizes, corner radius and padding. The UI-driver scripts depend on them; they
  don't read panel colours.
- **Record it** in the spec's Product Decisions.

**2026-11-25, from ticket 15:** wire the canvas's pointer-exited event to `EditorSession.PointerExited()`. It forgets
where the pointer was, so the cursor stops depending on what the pointer was over. Map `EditorSession.Cursor` to system
cursors, and apply it on `CursorChanged`.

**2026-11-25, from ticket 16:** the actions-panel buttons call `EditorSession.Commands`:
- Duplicate calls `Duplicate`.
- The four arrange buttons call `BringToFront`, `BringForward`, `SendBackward` and `SendToBack`.
- Turn left and Turn right call `RotateLeft` and `RotateRight`.
- Delete calls `Delete`.

Undo and Redo call `EditorSession.Undo()` and `Redo()`. Focus the canvas after each click.

`KeyDown` returns true for Escape, `]` and `[`, but the window should leave those three keys unhandled when
forwarding, so the rest of the window still sees them.

**2026-11-25, from ticket 18:** the edit box wiring is in ticket 18's closing comment. Set the text box's foreground and
background resources for every visual state; the box shows no underline (ticket 32).
Supply the Win2D measurer as `EditorPorts.TextMeasurer`.

**2026-11-25, from ticket 19:** the ruler toolbar button calls `EditorSession.ToggleRuler()`. Its checked state is
`PanelState.RulerChecked`. Focus the canvas after the click.

**2026-11-25, from ticket 21:** the window drives `EditorSession.Document`:
- On launch it calls `StartAsync(boardFromCommandLine)`.
- In `AppWindow.Closing`, when `CanCloseWithoutAsking()` is false, it cancels the close, awaits `AskBeforeClosingAsync()`,
  and calls `Close()` again if that returns true.
- In `Closed` it calls `AutosaveBeforeExit()`.
- It shows `PanelState.Title`, `DarkChecked` and `Background`.
- The background menu calls `SetBackground(name)`, and the dark toggle calls `ToggleDark()`.
- Export PNG calls `ExportPngAsync()`.
- The TimeProvider it passes must fire timers on the UI thread, because the autosave timer takes its snapshot there
  (ADR 0008).
- It passes `Worker = TaskScheduler.Default` and `Folders = DataFolders.ForThisUser()`.

**2026-11-25, done:**
- **Layout:**
  - `MainWindow` holds the canvas in `Input/CursorHost`, the edit box, the status text and the notice banner.
  - The four panels are user controls in `Panels/`: `TopBar`, `ToolPanel`, `ActionsPanel` and `PropertiesPanel`. Each
    has `Attach(...)` for its commands and `Apply(PanelState)`.
  - The styles are in `Styles.xaml`, merged into the application.
  - `MainWindow.xaml.cs` is 197 lines.
- **Opaque panels:** done as the owner decided. In dark mode the dividers are `#40FFFFFF` (`PanelDividerBrush`). The
  decision is recorded in the spec's new **Product Decisions** section.
- **Decisions moved into the Editor, with tests:**
  - `EditorSession.KeyDownMarksHandled(input)` runs the shortcut and says whether the window marks the key handled.
    `PassesKeyOn(input)` tells which shortcuts are left unhandled: the plain tool and toggle keys,
    Escape and the bare brackets, but not while editing. The key map binds them with `OnPressPassingOn`. The ticket 16
    comment named only Escape and the brackets; the tool letters, G and R are left unhandled too.
  - `EditBox.OnScreen(view)` returns a `ScreenEditBox` in pixels.
  - `EditorSession.FitToContent()` is the Fit button.
- **App classes:**
  - `Input/PointerInputs` and `Input/KeyInputs` translate input.
  - `Editing/EditBoxPresenter` drives the edit box. Its colours are set for every visual state, and it shows no
    underline.
  - `Adapters/DispatcherTimeProvider` is the UI-thread clock (ADR 0008).
  - `Adapters/BannerNotifier` shows notices.
  - `Adapters/StorageFileAdapter` wraps a dropped file.
  - `Adapters/NotYetAvailable` stands in for the clipboard, file pickers and dialogs until ticket 25.
- **Complexity:** the App has no tests, so every App method must stay at complexity 3 or below to pass the CRAP check.
  Mappings are dictionaries, including the bool-to-visibility lookup in `Panels/Shown`. CA2007 is off for the App, as
  for Rendering, because its awaits must resume on the UI thread.
- **Capture:**
  - Setup: the exe at 1280×800, with the `make_drive_board.py` board as the autosave of a private data folder, then `v`
    and Ctrl+A.
  - All 16 `$UI` points land on their buttons.
  - The dark-board capture shows the opaque panels and visible dividers.
- **Real-window smoke:** a scratch script that uses `AppDriver.ps1` and reads the autosave. All 11 checks pass:
  - the autosave is restored;
  - Bring to front, then Ctrl+Z;
  - the move cursor;
  - dragging a move;
  - the snap button;
  - double-click edit, typing and Escape;
  - the Bold button;
  - drawing with the pen;
  - R shows the ruler;
  - the Delete button.
- **Left for other tickets:**
  - **25:** the real clipboard, pickers, dialogs and notice routing; the close prompt. `Closed` already runs
    `AutosaveBeforeExit()`, so nothing is lost when closing.
  - **26:** the command-line board (`MainWindow(boardToOpen)` already takes it); F1 and the About button.
- **Flaky test:** the gate's Persistence timing test (`A_million_points_save_and_open_in_well_under_a_second...`) failed
  in 3 of 8 runs on this machine, at about 1.02 s against its 1 s limit. It is untouched by this ticket.
- **After the code review:**
  - The edit box is now positioned before its first layout and focus, so it never flashes at the corner.
  - A drop that fails to read its items shows "Drop failed: …".
  - Pointer capture is released on release.
  - The actions handlers are named Rotate, as the glossary asks.
  - `TopBar` builds its background table once.
  - Deferred on purpose, with notes on those tickets:
    - F1 is routed with About in ticket 26;
    - the `AppWindow.Closing` prompt comes with the dialogs in ticket 25.

