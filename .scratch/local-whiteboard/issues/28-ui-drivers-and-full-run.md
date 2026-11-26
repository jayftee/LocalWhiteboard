# 28: UI-driver scripts and a full run against the app

**What to build:** Proof that the running app behaves as the spec says.

- The real-app driver scripts and their board generators live in `tests/ui-drivers`, and drive the App's Release build
  by default.
- Each script is run against the app with a private data folder. Every check passes, or the difference is explained.
- One script runs them all and saves a report per script.

**Blocked by:** 27

**Status:** done

**Reference:** `docs/product-spec.md`; `tests/ui-drivers/README.md` (the expected numbers for each script).

- [x] Every driver script runs from this repository, and the README is up to date.
- [x] Every check passes. Any difference from the spec is recorded in the closing comment, and either fixed or made into
      a ticket.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-26, closing:**
- **Where the scripts are:** `tests/ui-drivers`.
  - Every `Run-*.ps1` drives the App's Release x64 build, or the exe given with `-Exe`, and writes to `out\`, or the
    folder given with `-Out`.
  - The smoke scripts and `show_state.py` take the same output folder.
  - `Run-All.ps1` runs every `Run-*` script against one exe and saves a report per script.
  - The README and TOOLSET.md are updated.
- **The full run:** every `Run-*` script against the Release build.
  - 167 checks as expected, 0 wrong, and no script stopped.
  - `Capture-App.ps1` was run against the exe and works.
  - The smoke scripts were not run again here. They run the single-file launcher, which registers the file association.
    They passed against the single-file exe in ticket 27, and only gained `-Out` here.
- **The one real difference, fixed:** Escape while editing a text or note.
  - The spec says it commits the edit and then clears the selection, but the app kept the selection.
  - It now commits and then clears (`StandardKeys.BindWhileEditing`); the test is
    `Escape_commits_the_edit_and_then_clears_the_selection`, and the product spec's key table spells it out.
  - Shift+Escape does the same. Ctrl+Escape is taken by Windows for the Start menu, so the edit ends when the window
    loses focus.
- **Faults in the scripts themselves, fixed:**
  - **`Run-CopyPicture.ps1`:** two paths had a backspace and a bell character saved in place of `\b` and `\a`, so two
    clipboard checks wrote to invalid paths and could pass whatever the clipboard held.
  - **Export PNG and Copy as picture:** their toolbar positions were about 22 px out (449 and 493 against 427 and 471),
    so `Run-Export.ps1` and one `Run-CopyPicture.ps1` check clicked beside the buttons. Both positions are now in the
    `$UI` table.
  - **`Run-TextWrap.ps1`:** its text-box search region reached into the actions panel, whose icons share the handle
    blue, so it misread the box and later dragged outside the window. The region now stops at 1000 px.
  - **`AppDriver.ps1`:** a script that stopped in the middle of a drag left the mouse button down, which spoiled the
    next script. `Stop-App` now lets go of any button or key a script still holds.
- **Running them:** keep the mouse, the keyboard and other programs' windows (Teams) alone. The driver stops when another
  window comes in front, which happened in the first attempts.
- **Definition of Done:** the quality gate passes (highest CRAP 12.0; Editor coverage 98.5% of lines and 98.3% of
  branches).
