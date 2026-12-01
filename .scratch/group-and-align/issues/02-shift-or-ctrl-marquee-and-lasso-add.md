# 02: Shift or Ctrl with the marquee or lasso adds to the selection

**What to build:** A marquee started with Shift or Ctrl held, on empty board with the Select tool, adds what it picks to
the selection instead of replacing it. The Lasso tool does the same with Shift or Ctrl. What is added goes after what was
already selected, backmost first; what was already selected keeps its place, so the reference does not change. The
marquee picks whatever is inside it or crosses it, with or without Shift and Ctrl.

**Blocked by:** 01 (ordered selection).

**Status:** ready-for-agent

**Reference:** `.scratch/group-and-align/spec.md`, stories 16 and 17.

- [ ] Shift+marquee and Ctrl+marquee add to the selection; a plain marquee still replaces it.
- [ ] Shift+lasso and Ctrl+lasso add to the selection; a plain lasso still replaces it.
- [ ] Added objects follow the existing ones, backmost first, and the reference is unchanged.
- [ ] Objects already selected and picked again keep their place.
- [ ] `docs/product-spec.md` describes adding with the marquee and lasso.
- [ ] Meets the spec's Definition of Done.

## Comments
