---
status: accepted
---

# The Domain owns its colour type

Every object on the board has a colour. Using `Windows.UI.Color` for it would tie the whole model to the Windows SDK and a
Windows target framework.

The Domain therefore has its own small RGB value type. Conversion to and from platform colours happens only in Rendering
and the App.

Colours are stored as opaque `#rrggbb`. How see-through an object is depends on its tool (a highlighter is see-through),
not on its colour, so the type has no alpha channel. The `"alpha"` key that the file holds for each stroke is
worked out from the stroke's tool. It is written so the file can be read on its own, and isn't part of the colour.
