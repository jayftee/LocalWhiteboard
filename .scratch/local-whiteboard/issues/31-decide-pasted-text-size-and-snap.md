# 31: Decide whether pasted text follows the size slider and snap

**What to build:** Pasted text that behaves like placed text, if that's what's wanted.

Today, text pasted from outside the app is always 22 units and ignores both the size slider and snap to grid, while text
placed with the Text tool uses both.

**Blocked by:** 28

**Decision (owner, 2026-11-26):** pasted text matches placed text. It takes the size slider's text size, the style for new
text and the ink colour. Its top-left is the view centre, snapped to the grid when snap is on.

**Status:** done

**Reference:** `docs/product-spec.md` section 2.7; `ClipboardCommands.PasteText`.

- [x] The decision is recorded in this ticket.
- [x] If it changes, session tests cover the new size and the snapping of pasted text.
- [x] Meets the spec's Definition of Done.

## Comments

Done. Paste no longer builds its own text. `ClipboardCommands.PasteText` now calls `TextTool.NewText`, the factory the Text
tool places with (now `internal` and taking the words), so pasted and placed text can't drift apart. `PastedTextSize`
is gone. The decision also covers the style for new text, which paste ignored too but the ticket didn't mention.

Tests, in `PasteOutsideContentTests`:
- `Other_text_becomes_a_text_like_a_placed_one_with_its_corner_at_the_view_centre_and_is_selected` replaces the 22-unit
  test, with the slider at 10 and bold set while the Text tool was active.
- `With_snap_on_text_pasted_at_a_view_centre_of_417_309_has_its_top_left_on_the_40_unit_grid_at_400_320`.

Left as they were, because placed text does the same and the ticket didn't ask:
- Pasted text is not clamped to the workspace (pasted pictures are).
- A paste doesn't commit an open text edit first.

No UI-driver script depends on the pasted size. The spec's Product Decisions have the entry. The quality gate passes.
