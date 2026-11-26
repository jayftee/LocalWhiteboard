# 32: Decide whether the underline shows while editing

**What to build:** An edit box that shows underline as it will look once the edit is committed, if that's wanted.

Today the edit box (`TextBox`) shows bold, italic and alignment but not underline, which appears only when the edit ends.
`RichEditBox` could show it, but it changes focus, key and text-change behaviour, which the edit-entry and formatting UI
drivers depend on.

**Blocked by:** 28

**Decision (owner, 2026-11-26):** keep it as it is. The edit box stays a `TextBox`, and underline shows only once the edit
ends.

**Status:** wontfix

**Reference:** `docs/product-spec.md` sections 2.5 and 6.

- [x] The decision is recorded in this ticket.
- [x] If it changes, `Run-EditEntry.ps1` and `Run-TextFormat.ps1` still pass, and the underline shows while editing. (Not
  applicable: no change.)
- [x] Meets the spec's Definition of Done.

## Comments

Closed with no code change. Two other options were weighed and turned down:
- **Switch to `RichEditBox`.** This would mean reworking `EditBoxPresenter`'s focus, key and text-change handling, and it
  puts the edit-entry and formatting UI drivers at risk.
- **Draw underline strokes on the canvas under the `TextBox`.** This carries no driver risk, but its line breaks might not
  match the `TextBox`'s own wrapping.

The underline button's tooltip already tells people that the box they type in can't show underline but the text on the
board does. Nothing changes, so the spec's Product Decisions need no entry; the product spec lists it as a known limitation.
