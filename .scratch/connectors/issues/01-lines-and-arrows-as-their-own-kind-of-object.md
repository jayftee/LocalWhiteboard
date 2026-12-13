# 01: Make lines and arrows their own kind of object

**What to build:** A refactoring that makes room for multi-lines, with no change in what a person sees or does.

- What is particular to lines and arrows (ends, direction, staying thin, head, hit-testing) moves out of the general shape
  code, so that a path of several segments has somewhere to go.
- The point that stays put during a resize is called the **opposite shape handle** in the code, the glossary and the
  product spec. A handle on a selection box is a **shape handle**. This leaves "anchor" free for its meaning in the spec.

**Blocked by:** None (can start immediately).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, "Terms" and "Docs"; ADR 0007.

- [x] All existing tests pass with no change to what they assert.
- [x] Line and arrow behaviour lives in one place, apart from the closed shapes.
- [x] `GLOSSARY.md` has "Shape handle", and no longer defines "Anchor" as the point that stays put.
- [x] `docs/product-spec.md` says "opposite shape handle" where it said "anchor".
- [x] Board files written before and after are identical.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

**2026-12-13, closing:** the Domain's shapes are now three types. `SpanObject` (abstract) holds what every shape shares:
its kind, two points, appearance, angle, moving and recolouring. `ShapeObject` is the closed shapes and `LineObject` the
lines and arrows, with their ends, arrow head, hit-testing, rotating, standing upright and stretching. Each refuses the
other's kinds, and `SpanObject.Of` makes the right one from a kind. `IsLinear` is gone: ask whether the object is a
`LineObject`. Line drawing moved from `ShapePainter` to `LinePainter`.

The resize "anchor" is the opposite shape handle in code, test names, the glossary and the product spec, and "Handle" is
"Shape handle" in the glossary. The code's `Handle` type keeps its name.

Tests: asserted values are unchanged. Tests that named `ShapeObject` for a line now name `LineObject` or `SpanObject`,
the two `IsLinear` tests became `SpanObjectTests`, and the line tests moved to `LineObjectTests`. The golden and
round-trip board file tests pass unchanged. The quality gate passes.
