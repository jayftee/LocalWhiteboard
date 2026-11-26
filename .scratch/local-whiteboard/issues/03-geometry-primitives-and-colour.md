# 03: Geometry primitives and colour

**What to build:** The geometry the Domain is built on, and the Domain's own colour type:

- points; bounds with intersect and union; the move-and-scale transform;
- the geometry maths: rotating about a point, distance to a segment, point in polygon, angle normalisation, the corners
  and bounds of a rotated box, and the bounds of a set of points;
- the RGB colour type, which parses `#rrggbb` and `#rgb` and formats colours.

**Blocked by:** 01

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.2 and 4 (colours in the file).

- [x] The geometry maths is tested case by case: rotation, distances, polygons, bounds and the transform.
- [x] Angle normalisation keeps angles in (−π, π], turns non-finite values into 0, and tiny values into exactly 0,
      so a full rotation comes back to 0.
- [x] The colour type parses `#rrggbb` and `#rgb`, rejects any other length, and formats as lower-case `#rrggbb`.
- [x] There are no Windows types in the Domain.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25: done.**

- **Domain/Geometry**:
  - `PenPoint` is the pen point: X, Y and Pressure. The user chose the name over `Point2` because it carries
    pressure, not just a position.
  - `Bounds`: `Right`, `Bottom`, `Middle`, `Intersects`, `Union`.
  - `Affine`: `Translate`/`Scale`, `MapX`/`MapY`, and `ScaleX`/`ScaleY`, which later object tickets read. Its
    stretch point is named the anchor.
  - `GeometryMath`: `Hypot`, `DistanceToSegment`, `PointInPolygon`, `Rotate`, `NormalizeAngle`, `FrameCorners`,
    `RotatedFrameBounds`, `BoundsOfPoints`.
- **Domain/Color**: `Rgb`.
  - `Parse` accepts `#rrggbb` and `#rgb`, upper or lower case, with optional surrounding spaces and an optional hash. Any other length, or a digit that isn't hex, throws `FormatException`.
  - `ToString` writes lower-case `#rrggbb`.
  - Digits are read with `Convert.ToByte(…, 16)`.
- **Formulas**: every formula works in `float`, in a fixed order, so results are the same on every run.
- **Tests**: `GeometryTests` covers every function. The analyzers shaped them:
  - **Points as (X, Y) pairs.** One-letter parameters are banned and methods may take at most 5 arguments, so the maths
    takes points as pairs (`Rotate((x, y), pivot, radians)`, `DistanceToSegment(point, start, end)`). Box functions
    take a `Bounds`.
  - **Two theories, not one.** Bool parameters are banned, so the `Intersects` theory became two, keeping all six
    cases in both directions.
  - **Glossary words.** Names say rotate, not turn, and frame, not box. So the function is
    `RotatedFrameBounds`, not `TurnedBoxBounds`.
  - **No case comments.** The `InlineData` lines carry no comments (ADR 0005).
- **Also tested**:
  - a full rotation, and tiny angles, give exactly 0;
  - the rotated frame's bounds: none upright, matching its rotated corners, and a quarter rotation;
  - `Bounds.Middle`;
  - `Affine` scale factors;
  - every `Rgb` case.
- **Left for ticket 04**: the size-slider tests (`StrokeStyle`).
- **No Windows types**: the Domain targets plain `net10.0`, and the existing architecture tests enforce that.
- **Quality gate**: it passes. There are 65 Domain tests, Domain coverage is 100% of lines and branches, and the
  highest CRAP score is 6.0.
- **Review** (two parallel reviewers, standards and spec). 
  - Fixed:
    - a singular collection name (`polygon` → `corners`);
    - "origin" → anchor in `Affine`;
    - box → frame and turn → rotation;
    - the middle of a box computed twice (now `Bounds.Middle`);
    - the `Rgb` error message now quotes the caller's text;
    - `byte.Parse` → `Convert.ToByte`.
  - Kept on purpose:
    - the maths stays in `GeometryMath`, rather than on `Bounds`;
    - no separate position type; tuples are used;
    - the name `Hypot`;
    - `BoundsOfPoints` with no points returns a meaningless box;
    - one `Affine` test checks a move and a resize together.
