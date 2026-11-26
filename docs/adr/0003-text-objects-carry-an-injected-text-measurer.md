---
status: accepted
---

# Text objects carry an injected text measurer

The frame of a text comes from real font metrics: how wide its letters are, and where its lines wrap. Those metrics come
from Win2D, which the Domain must not depend on (ADR 0001).

The Domain therefore defines a text-measurer interface. Each text object is created with a measurer and keeps it,
so every copy it makes (reworded, restyled, moved, rotated) shares the same measurer. Text stays immutable and
self-measuring, without depending on Win2D.

## Considered Options

- **Store the measured size on the object, and re-measure in a factory.** This gives simpler objects, but every place
  that changes a text would have to remember to re-measure it.
- **An ambient static measurer, set at startup.** This is the least code, but it is a hidden global, and
  tests running in parallel would interfere with each other.

## Consequences

- The tests use a deterministic fake measurer with simple fixed rules: a character is half the font size wide, bold
  is 10% wider, italic 3% wider, and wrapping counts characters.
- So the frames in the tests aren't real pixel sizes. Real sizes are checked only by the UI-driver scripts.
