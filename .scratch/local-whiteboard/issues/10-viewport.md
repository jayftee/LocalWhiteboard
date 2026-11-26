# 10: Viewport: zoom, pan, fit, clamping and level of detail

**What to build:** The editor's view of the board, with no UI types. It is given the canvas size instead of reading a
control.

- **Coordinates**: screen↔world conversion. World points are clamped to the workspace.
- **Zooming**: zoom about a screen point (0.5% to 2,000%), the wheel behaviour (zoom, Shift sideways, Alt up and down,
  the horizontal wheel), zoom in/out by 1.25×, and reset to 100% about the centre.
- **Fit to content**: an 80 px margin, at most 400%. An empty board resets the view.
- **Clamping**: the view can't move the window's centre past the workspace edge.
- **Pinch**: a two-finger pinch zooms and pans.
- **Level of detail**: the policy that picks how much detail to draw from how crowded the view is (1,500 and 6,000
  strokes) and whether it is moving (250 ms), plus the "refine after it stops" timing.

**Blocked by:** 06

**Status:** done

**Reference:** `docs/product-spec.md` section 2.8.

- [x] Each behaviour above has tests for its boundary values: the zoom limits, the workspace clamp, an empty board on
      fit, and the crowding thresholds.
- [x] The time source is injected, so the moving and settled detail levels are tested without real waiting.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, closing:** done. The code is in `LocalWhiteboard.Editor`, under `Viewing/` and `Input/`. There are 99 new
tests in `tests/LocalWhiteboard.Editor.Tests/Viewing`, and the quality gate passes (Editor at 100% of lines and 97.1% of
branches).

- **Shape of the API:**
  - `Viewport(TimeProvider)`:
    - takes the canvas size through `Resize`, which never moves the view;
    - has `ToBoard`/`ToScreen`, `ZoomAt`, `ZoomIn`/`ZoomOut`, `ResetZoom`, `Fit(Bounds?)`, `PanTo`, `Show(BoardView)` (for
      a loaded board) and `Wheel(WheelInput)`;
    - reports `View` (a `BoardView`, ready for saving), `ZoomPercent`, `Middle`, `VisibleArea`, `IsMoving` and a `Changed`
      event.
  - Every change clamps the view and then counts as movement, in that order. That includes a zoom already at its limit.
  - `Pinch` comes from `Viewport.StartPinch` and is moved with `Move`. Each move is measured from where the pinch
    started.
  - `LevelOfDetail` holds the thresholds and these members:
    - `WhileStill` and `WhileMoving`, two methods because a `bool` parameter would trip CC0041;
    - `Crowding` counts objects in view, giving 0 on a board of 1,500 objects or fewer;
    - `CanBeCoarse`, `MovingFor` (250 ms) and `RefineAfter` (310 ms).
  - `RefineTimer` restarts its 310 ms wait on each `ViewChanged(objectCount)` and raises `Due`.
  - `Input/Modifiers` and `Input/WheelInput` are new, and the other input tickets can reuse them.
- **Time:** the Editor takes `TimeProvider` as its clock and timer port (ADR 0008). The tests use `FakeTimeProvider`.
  The App must make `RefineTimer.Due` arrive on the UI thread.
- **Pinned by tests:**
  - the label shows 0.5% as "0%";
  - the crowding count is over all objects, not only strokes;
  - an empty board's fit resets to no pan at 100%, not to a centred view.
- **Naming:**
  - the folder is `Viewing/`, because a namespace can't share the `Viewport` class's name;
  - the zoom limits are constants on `Viewport` (`MinScale`, `MaxScale`), not a separate `ViewportLimits`;
  - `ToBoard`, not `ToWorld`, because the glossary avoids "World".
- **Test infrastructure:**
  - Editor.Tests references Domain.Tests for `TestBoards` and `Near`, through a new `InternalsVisibleTo`;
  - Editor.Tests adds `Microsoft.Extensions.TimeProvider.Testing`.
- **Glossary:** new entries for **Pinch** and **Level of detail**.
