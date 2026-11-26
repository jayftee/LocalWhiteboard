# 05: Board objects: text (with an injected measurer), notes and pictures

**What to build:** The remaining object kinds:

- **Notes**: a minimum size, padding and text style.
- **Pictures**: an asset id and a minimum size.
- **Free text**:
  - font size, wrap width, style, and a measured frame;
  - a side handle makes it reflow; a corner handle scales the font;
  - a rotated text keeps its top-left corner in place when it is reworded or restyled.

Text measures itself through the Domain's text-measurer interface. The tests use a deterministic fake with simple fixed
rules. The shared "every object kind" specimens run the generic tests over all kinds.

**Blocked by:** 04

**Status:** done

**Reference:** `docs/product-spec.md` section 2.2; ADR 0003.

- [x] The text-measurer interface is in the Domain. The tests use a fake measurer: a character is half the font size
      wide, bold is 10% wider, italic 3% wider, and wrapping counts characters.
- [x] A text keeps its measurer through every copy made by a `With…` method or a transform.
- [x] The generic specimen tests run for stroke, shape, line, arrow, note, picture and text.
- [x] Text, wrap, style, note and picture tests pass.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 04:**
- `tests/LocalWhiteboard.Domain.Tests/Support/Specimens.cs` has the stroke and shape specimens.
  - Add note, picture and text makers there, with matching `OnObject` and `SurelyOn` cases.
  - Make `FreelySizedKinds` leave out the text kinds.
- Still to test:
  - the `TextStyle`/`WithTextStyle` asserts of `A_stroke_has_no_text_no_fill_and_ignores_them`;
  - the note, picture and text cases of `ResizeTests` and `RotationTests`.
- `BoardObject.Resized` already keeps the anchor for objects that cannot take the exact size
  (`InexactResizeTests`), so text only has to implement `Reframed`.

**2026-11-25, closing:**
- **Domain**:
  - `Text/ITextMeasurer`: `Measure(text, fontSize, wrapWidth, style)` returns `(Width, Height)`.
  - `Objects/TextObject`, made from the `TextBlock` record (words, top-left corner, wrap width), the `TextAppearance`
    record (colour, size, style), and a measurer. Every copy keeps the measurer.
  - `Objects/NoteObject`, made from words, a frame and the `NoteAppearance` record (colour, font size 18 by default,
    style).
  - `Objects/PictureObject`, made from an asset id and a frame.
  - `BoxMath` holds the shared hit test and transform, plus `Around`.
  - `Styles/TextStyle` and `Styles/TextAlign`.
  - `BoardObject` gains `TextStyle` and `WithTextStyle`.
- **Formulas**: every formula works in `float`, in a fixed order (`Transformed`, `Reframed`, the
  corner-keeping rebuild, wrap-width normalisation, the minimum font size of 6, the minimum wrap width of 24, the minimum
  sizes of 40 and 20, `Padding`). A spec review checked each one against the spec.
- **Shaped by the analyzers and the glossary**:
  - `PictureObject` and `TextStyle`, not image and format (the glossary says to avoid "Image" and "Format").
  - Notes and pictures expose `Frame` instead of `X`/`Y`/`W`/`H`. Text keeps its `X`, `Y`, `Size`, `Color`, `Style`
    and `WrapWidth` pass-throughs.
  - "Box" that meant frame became "frame" in docs and test names. The tests are `NoteAndPictureTests`.
    `BoxMath` keeps its name.
  - Null checks on the words, the asset id and the measurer, as `StrokeObject` has.
- **Tests**:
  - `FakeTextMeasurer` follows the fixed rules above. It takes an optional character width, which only the
    measurer-kept tests use.
  - `Specimens` has the note, picture, text, wrapped text, styled text, styled wrapped text and styled note makers.
    `FreelySizedKinds` leaves out the text kinds.
  - Written:
    - `TextObjectTests`, `TextWrapTests` and `TextStyleTests`, without file-format cases, which are noted on
      ticket 08;
    - `NoteAndPictureTests`;
    - the note, picture and text cases of `ResizeTests` and `RotationTests`;
    - the text half of `A_stroke_has_no_text_no_fill_and_ignores_them`.
  - The side-handle and corner-handle tests can't use `HandleResize`, which is ticket 07's. They go through `Resized`
    with a test helper, `HandleDrag`. It drags a handle with the opposite handle as the anchor, and
    has no grab offset or proportional projection.
  - The bool-result hit theory is split into a hit theory and a miss theory, as in ticket 04.
  - New tests:
    - every copy is sized and placed by the text's own measurer;
    - a top or bottom handle scales the font by the dragged height.
- **Quality gate**: passes. There are 716 Domain tests, Domain coverage is 99.8% of lines and 97.6% of branches, and
  the highest CRAP score is 11.0.
- **Review** (two parallel reviewers, standards and spec):
  - Fixed:
    - the "box" wording;
    - the repeated "middle minus half the measured size" in `TextObject`, now `Centred`;
    - the local names `old` and `wrap`;
    - the measurer test, which now checks placement as well as size and covers a top or bottom resize.
  - Kept on purpose:
    - the names `Padding`, `Size` against the note's `FontSize`, `Style` next to the `TextStyle` override,
      `WithStrokeWidth` setting a font size, 0 meaning unwrapped, and `AssetId` as a string;
    - the small `Placed`/`Reframed` repeat between note and picture.
