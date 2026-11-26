# 07: Transform and snap rules: handles, selection box, resizing, rotating, edit target and grid snap

**What to build:** The pure rules the editor uses for selections:

- **Handles**: the eight handles and where each sits on the box.
- **Selection box**:
  - one object gets its own rotated box; a group gets the upright box around it;
  - which handles are visible depends on the zoom and on what the objects can do;
  - handle and rotation-handle hit tests are measured in screen pixels.
- **Resizing**: of one object and of a group.
- **Rotating**:
  - the delta, and Shift snapping to 15° by heading;
  - rotating a group about the box centre;
  - the workspace check.
- **Edit target**: which text or note a click would edit.
- **Grid snap**: snapping points, moves and handle points (with the guard against snapping onto the anchor), and the
  frame bounds used for snapping.

**Blocked by:** 05

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.3 and 2.10.

- [x] Tests cover the handles, the selection box, resizing, rotating, the edit target and grid snap.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 04:** the object-level handle cases are already tested in
`tests/LocalWhiteboard.Domain.Tests/Objects/SideHandleResizeTests.cs`. These are the cases that call `Resized` with a
`KeptDimension` on a rectangle or stroke, and the `CanChange…` and `HasNo…` flags for strokes, rectangles and lines.
Don't test them twice. The cases that use `SelectionBox`, `HandleResize` or `Handle` are still
yours, and so are the note, picture and text rows of the flags theory.

**2026-11-25, closing:** done. The rules are in `LocalWhiteboard.Domain.Transform` and `LocalWhiteboard.Domain.Snapping`.
Tests are in `tests/LocalWhiteboard.Domain.Tests/Transform` and `Snapping`; the quality gate passes.

- **Names:**
  - `HandleLayout`, not `Handles`, because CA1716 rejects `Handles` as a VB keyword;
  - `SelectionRotation`, with `Direction`, because the glossary avoids "turn" and "heading";
  - `Middle` for an object's and for `SelectionBox`'s centre.
- **Parameter records:**
  - points are `(X, Y)` tuples;
  - `SelectionBox` takes `Middle`, `Size`, `Angle` and a `[Flags] SideLimits` instead of four bools;
  - `proportional: bool` is the `Proportion` enum (`Free`/`Kept`), because CC0041 forbids bool parameters.
- **Tests shaped by CC0041** (no bool parameters):
  - `EightHandlesTests.Each_handle_sits_where_it_should…` takes one `KeptDimension` instead of three bools, and works out
    the opposite fractions as `1 - fraction` instead of taking them as data.
  - `GridSnapTests.A_handle_snaps_only_along…` takes the expected point instead of two "snaps" bools.
  - `HiddenHandlesTests.Each_kind_says…`: its note, picture and text rows are two theories, one for each expected answer,
    as ticket 04 did with the other rows.
- **Added:**
  - `HandleLayout.Kept`, which maps a handle to the `KeptDimension` that `BoardObject.Resized` takes;
  - a test for `SelectionBox.HitRotateHandle` on its own, as well as through the cursor rules.
- The "the setting in the file" cases of `GridSnapTests` are left to ticket 08, with a comment there.
- The rotating cases of `RotationTests` were already written in ticket 04 (`Objects/RotationTests`).
