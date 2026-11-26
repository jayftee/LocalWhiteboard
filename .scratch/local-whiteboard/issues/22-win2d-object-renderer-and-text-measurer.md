# 22: Win2D object renderer and the real text measurer

**What to build:** Drawing board objects with Win2D:

- **Rotated objects** are drawn in their own frame, with the drawing rotated about the frame's middle.
- **Strokes**:
  - smoothed quadratic paths, or round-capped segments of varying width for pressure strokes (light pressure thin, full
    pressure about 1.35×);
  - level of detail: under 0.4 px not drawn, under 2.5 px a dot, under 14 px two segments, all scaled by the detail
    factor;
  - the highlighter has flat caps.
- **Shapes**: fill at 22% opacity; the arrow head.
- **Text**: the layout is as wide as the block, so alignment works; underline.
- **Notes**: a three-layer shadow that falls straight down the screen even when the note is rotated; text clipped to the
  note.
- **Pictures**: a placeholder while the picture decodes; a picture that fails to decode stays a placeholder.
- **Dark board**: the default ink is drawn near-white. The stored colour doesn't change.
- **Caches**: paths are cached by point array; polygons and text layouts by object; bitmaps by asset. All caches are
  reset when the device is lost.
- **Text measuring**: the Win2D text measurer implements the Domain interface with the same format rules the renderer
  uses.

**Blocked by:** 05

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.2 and 2.8 (level of detail and dark board).

- [x] Pure helpers (the pressure width curve, the level-of-detail choice, the dark-ink mapping) are separated out and
      unit-tested.
- [x] A Win2D smoke test draws every object kind offscreen without errors. It is marked so the gate can run it, or skip
      it on a machine without a graphics device.
- [x] The Win2D measurer and the fake measurer agree on the rules that don't depend on the font: wrap width is used
      exactly, a minimum height applies, and an empty text measures as one space.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, closing:** done. The renderer is `Rendering/Objects/BoardRenderer`, with one painter per object kind, each
owning its cache. The measurer is `Rendering/Text/Win2DTextMeasurer`. Both use `TextFormats`, so text is measured and drawn
in the same format.

- **Level of detail follows the product spec, not this ticket's wording.** Only the dot (2.5 px) and sketch (14 px)
  thresholds are scaled by the detail. The 0.4 px "not drawn" threshold is not, as `docs/product-spec.md` 2.8 has it.
  The test `BeingTooSmallToSeeDoesNotDependOnTheDetail` records this.
- **The pure helpers** are `PressureWidth`, `DetailLevel`, `Ink` (dark-board mapping and colour conversion) and
  `NoteShadow`, unit-tested in the new `tests/LocalWhiteboard.Rendering.Tests`.
- **The smoke tests** carry `[Trait("Category", "Graphics")]`. `[GraphicsFact]` and `[GraphicsTheory]` skip them on a
  machine where no Win2D device can be created.
  - They draw every specimen at every level of detail, upright and rotated, on light and dark boards.
  - They read pixels back for dark ink, the 22% fill, rotation, the note shadow and clipping, pictures (placeholder,
    decoded, failed and not retried), and the cache reset.
  - Without `ResetCaches`, the device test fails with Win2D's "Objects used together must be created from the same
    factory instance".
- **Measurer agreement:** a theory runs the fake and the Win2D measurer on the same rules:
  - wrap width used exactly;
  - at least one line tall;
  - empty measures as one space;
  - bold is wider;
  - alignment and underline change nothing.

  Italic is not a shared rule, because italic Segoe UI is narrower than regular.
- **For the gate without a graphics device**, every Rendering method is kept at cyclomatic complexity 3 or below
  (TOOLSET.md). The gate passes on this machine with all 183 Rendering tests run.
- **Also changed:**
  - CA2007 is off for Rendering, and ADR 0009 now records that Rendering's decoding resumes on the UI thread;
  - the spec now mentions the Rendering test project;
  - `Ink.Default` is `Palettes.Main[0]`.
