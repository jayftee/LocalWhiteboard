# 11: Copies stay joined

**What to build:** Duplicate, Copy and Paste, and Ctrl+drag keep a copied diagram joined. When both a line and the object
at one of its ends are copied, the copy of the line attaches to the copy of the object. Otherwise that end of the copy is
free, and the originals are unchanged.

**Blocked by:** 08 (draw onto an anchor and follow).

**Status:** done

**Reference:** `.scratch/connectors/spec.md`, story 19; "The rest of the app".

- [x] Each of the three ways of copying joins the copies, for groups too.
- [x] A line copied without its object has that end free.
- [x] An object copied without its line gains no line.
- [x] Meets the Definition of Done of `.scratch/local-whiteboard/spec.md`.

## Comments

Done. Duplicate, Copy or Cut and Paste, and Ctrl+drag all make their copies the same way, and that step now attaches
each copied line to the copies of the objects it was attached to. An end whose object is not copied is free. Ctrl+drag
shows the copies joined while they are dragged.

Each way of copying is tested with loose objects and with a group. `docs/product-spec.md` is updated. The quality gate
passes.
