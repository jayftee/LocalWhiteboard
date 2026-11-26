# 04: Board objects: the base object, strokes and shapes

**What to build:** The immutable object model for ink and shapes:

- **The base object**: an id kept across edits, frame + angle, reach, bounds, outline, hit testing, transforming,
  rotating about a pivot, resizing by anchor and pointer (with keep-width and keep-height), the flatness rules,
  recolouring, changing the line width, and fill.
- **Strokes**: the tool styles, the pressure flag, world points, and hit testing that rejects by bounding box first.
- **Shapes**: the six kinds, the arrow head, the straight storage of rotated lines, and polygon vertices.

**Blocked by:** 03

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.2 and 3; ADR 0007.

- [x] Constructors that need more than 5 values take parameter records instead, for example the corners of a shape or
      the appearance of a stroke.
- [x] Tests cover:
  - [x] hit testing, filled and unfilled, upright and rotated;
  - [x] transforms;
  - [x] rotating about a pivot and about the object's own centre;
  - [x] resize anchors, including flat lines staying flat;
  - [x] recolouring and changing the width keep the id.
- [x] Recolouring, re-widthing or rotating a stroke about its own middle reuses the same point array. The renderer's cache
      relies on this.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25: done.**

- **Domain/Objects**:
  - `BoardObject`: id, `Frame`, `Angle`, `Reach`, `Bounds`, `Outline`, `Middle`, `PrimaryColor`, `HitTest`,
    `Transformed`, `Rotated`, `Resized`, the flatness rules (`HasNoWidth`, `HasNoHeight`, `CanChangeWidth`,
    `CanChangeHeight`), and `WithColor`, `WithStrokeWidth`, `WithFill` and `WithoutFill`.
  - `StrokeObject` with the `StrokeAppearance` record (tool, colour, width, pressure flag).
  - `ShapeObject` with the `ShapeCorners` record (X1, Y1, X2, Y2) and the `ShapeAppearance` record (colour, width,
    fill).
  - `KeptDimension`.
  - `Styles/`: `StrokeTool`, `ShapeKind` and `StrokeStyle`.
- **Formulas**: every formula works in `float`, in a fixed order. A spec review checked each one against the spec.
- **Shaped by the analyzers and the glossary**:
  - **Points as (X, Y) pairs**, as in ticket 03:
    - `HitTest(point, tolerance)`;
    - `Rotated(pivot, radians)`;
    - `Resized(anchor, handle, kept)`.
  - **No bool parameters (CC0041)**:
    - `keepWidth`/`keepHeight` became `KeptDimension` (`None`, `Width`, `Height`);
    - `WithFill(bool)` became `WithFill()` and `WithoutFill()`;
    - each bool-result theory is split into a hit theory and a miss theory.
  - **Glossary words**:
    - `RotationCenter` → `Middle`; `Pivot` is the glossary's word for the point passed in;
    - the protected `Inflation` → public virtual `Reach`;
    - the shape's `Box` merged into `Frame`;
    - "turn" → "rotate" in test names.
  - **Read-only lists**: `Points`, `WorldPoints()`, `Vertices()` and `Outline` return read-only lists. `Points` and an
    upright stroke's `WorldPoints()` are still the stored array itself, so `Assert.Same` holds and the renderer can
    key its cache on them.
  - **Colours**: `Rgb` replaces `Windows.UI.Color`.
- **Tests**:
  - `StrokeObjectTests` and `ShapeObjectTests`, and the stroke and shape parts of `ResizeTests` and
    `RotationTests` (the generic tests run over the stroke, flat stroke, rectangle, ellipse, triangle, diamond, line and
    arrow specimens).
  - The two size-slider tests left over from ticket 03 are in `StrokeStyleTests`.
  - The side handles and the flatness flags are in `SideHandleResizeTests`.
  - Also:
    - `InexactResizeTests` uses a test object whose frame only takes whole tens. It covers how `Resized` keeps the
      anchor when an object cannot take the exact size, the path text will use, without waiting for ticket 05.
    - a zero-length line rotated, a backwards-drawn rotated shape moved, an upright stroke's world points, and
      the parameter records.
- **Left for ticket 05**:
  - the note, picture and text specimens;
  - the `TextStyle`/`WithTextStyle` half of `A_stroke_has_no_text_no_fill_and_ignores_them`;
  - the text and note cases of `ResizeTests` and `RotationTests`.
- **Quality gate**: passes. There are 396 Domain tests, Domain coverage is 99.8% of lines and 97.6% of branches, and
  the highest CRAP score is 11.0 (`BoardObject.Resized`).
- **Review** (two parallel reviewers, standards and spec):
  - Fixed:
    - the re-anchor condition in `Resized` is written so a NaN size keeps the anchor;
    - the shape's `Box` is merged into `Frame`, and "box" wording that meant frame is changed in docs and test names;
    - `reach` → `hitDistance` in shape hit testing;
    - plural names for the point arrays;
    - `HitTest` uses `Frame.Middle`.
  - Kept on purpose:
    - the pass-through properties (`X1`…`Y2`, `Color`, `Width`, `Fill`, `Tool`, `PressureSensitive`), which the file
      writer and renderer read;
    - the name `Width`;
    - the name `StrokeStyle`, although the glossary's Style means text style;
    - the small repeats among test helpers.
