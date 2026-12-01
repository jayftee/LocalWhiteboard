# 02: Shift or Ctrl with the marquee or lasso adds to the selection

**What to build:** A marquee started with Shift or Ctrl held, on empty board with the Select tool, adds what it picks to
the selection instead of replacing it. The Lasso tool does the same with Shift or Ctrl. What is added goes after what was
already selected, backmost first; what was already selected keeps its place, so the reference does not change. The
marquee picks whatever is inside it or crosses it, with or without Shift and Ctrl.

**Blocked by:** 01 (ordered selection).

**Status:** done

**Reference:** `.scratch/group-and-align/spec.md`, stories 16 and 17.

- [x] Shift+marquee and Ctrl+marquee add to the selection; a plain marquee still replaces it.
- [x] Shift+lasso and Ctrl+lasso add to the selection; a plain lasso still replaces it.
- [x] Added objects follow the existing ones, backmost first, and the reference is unchanged.
- [x] Objects already selected and picked again keep their place.
- [x] `docs/product-spec.md` describes adding with the marquee and lasso.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-30, closing:** the marquee already added with Shift or Ctrl once ticket 01 made a Ctrl press on empty board
keep the selection; this ticket pins that down with tests (adding after the selection, keeping the place of what was
already selected, a plain marquee replacing).

The lasso needed more. Choosing the Lasso tool used to clear the selection, so a lasso had nothing to add to. Now:
- `ITool.ClearsSelection` is replaced by `ITool.Picks`, true for Select and Lasso. Switching to a tool that picks keeps
  the selection; switching to any other clears it.
- While a tool that picks is active, the panels show the selection and act on it: the properties panel's groups, the
  palettes, the width, the fill, the text buttons and the actions panel work under Lasso as under Select (the owner's
  choice, over keeping the selection inert under Lasso or dropping lasso adding). Handles and double-click editing stay
  Select-only, since a press under Lasso always draws a loop.
- The Lasso tool clears the selection at the press unless Shift or Ctrl is held (`PointerInput.AddsToSelection`), as the
  marquee does; the lasso gesture then adds what it picks, backmost first, and switches to Select only when it picked
  something.

Tests: `SelectToolTests` (marquee adding), `LassoToolTests` (adding, keeping places, replacing, a Ctrl lasso that picks
nothing), `SelectionUpkeepTests` (choosing Lasso keeps the selection), `PanelStateTests` and `PanelCommandsTests` (the
panels under Lasso), `SessionEventTests`. The quality gate passes.
