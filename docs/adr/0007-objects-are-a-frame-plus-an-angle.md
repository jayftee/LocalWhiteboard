---
status: accepted
---

# Every object is an upright frame plus an angle

**The model.** Every object is stored as:
- the geometry of its upright **frame** (the smallest upright box around it, before rotating);
- an **angle**.

It is drawn, hit-tested and resized as if that frame were rotated about its own middle.

**Why.** Rotating an object then changes only the angle (and moves the middle when it rotates about another point). So it
loses nothing, for every kind of object. The alternatives were worse:
- rotating by rewriting the points works for strokes but not for notes, pictures or text;
- a general transform matrix for each object makes resizing along the object's own sides, and the file format, much
  harder.

## Consequences

- **Stored geometry isn't board positions.** Once an object is rotated, a stroke's points and a shape's corners are no
  longer positions on the board. Code must ask the object for its world points or its ends.
- **Lines are stored straight.** A rotated line or arrow is stored horizontal through its middle, with the angle carrying
  its direction, so its frame stays as thin as the line itself.
- **The file stores the angle in degrees,** rounded to 4 decimals, and only when it isn't 0.
