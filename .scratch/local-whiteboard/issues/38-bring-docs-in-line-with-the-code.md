# 38: Bring the spec and the product spec in line with the code

**What to build:** The documentation changes found by the audit of 2026-11-26, which compared the spec, the tickets and
the code. Documentation only: no code changes.

**`docs/product-spec.md`:** it describes the app as it behaves now.
- §2.7: pasted text follows the size slider, the style for new text and snap (ticket 31).
- §2.8: the status line shows messages only (ticket 30).
- §2.11: the final autosave waits in line and reports a failure (ticket 29); the picture picker starts in the Pictures
  library (ticket 25).
- §2.3: correct "moves, rotations, resizes, nudges and pastes stop at its edge". Only a single object's resize stops at
  the edge; a group resize doesn't (ticket 15).

**`.scratch/local-whiteboard/spec.md`:**
- Further Notes: tickets 29–34 are decided and done, and the notes still say 29 is ready-for-agent and 30–33 are
  needs-triage.
- Implementation Decisions: the project list also names `LocalWhiteboard.Architecture.Tests`,
  `LocalWhiteboard.Launcher.Tests` and the `LocalWhiteboard.CrashWriter` test helper.

**Tickets:**
- Ticket 34's closing comment names the renamed test correctly:
  `NudgeCommandTests.Ctrl_Down_does_not_nudge_as_Ctrl_with_an_arrow_never_nudges`.

**Blocked by:** None (can start immediately)

**Status:** done

- [x] Each item above is done.
- [x] No other line of `docs/product-spec.md` contradicts the spec's Product Decisions.
- [x] Meets the spec's Definition of Done (documentation only: the gate need not run).

## Comments

**2026-11-26, closing:** done. Documentation only, so the gate was not run.
- **`docs/product-spec.md`:**
  - **2.3:** the workspace line is corrected. Only a single object's resize stops at the edge, not a group's (ticket 15).
  - **2.7:** pasted text is made as placed text is (ticket 31).
  - **2.8:** the status line shows messages only (ticket 30).
  - **2.11:** the final autosave and the picture picker's start folder are described as built (tickets 29 and 25).
- **Also checked, against every entry of the spec's Product Decisions:**
  - **Section 5:** the switch note names ticket 36's warnings and the launcher's steps.
  - **The underline while editing** is listed as a known limitation (ticket 32, `wontfix`).
  - **Opaque panels (ticket 24):** no line describes the panels' colours, so nothing needed changing.
  - **Rotation shortcuts (ticket 34)** were already in the key table.
- **Spec:**
  - The project list names `LocalWhiteboard.Architecture.Tests`, `LocalWhiteboard.Launcher.Tests` and the
    `LocalWhiteboard.CrashWriter` helper.
  - Further Notes say tickets 29–34 are decided and closed.
- **Ticket 34:** its closing comment now gives the renamed test,
  `NudgeCommandTests.Ctrl_Down_does_not_nudge_as_Ctrl_with_an_arrow_never_nudges`.
- **Review** (standards and spec, in parallel). Fixed:
  - the 2.3 correction first named the wrong words;
  - the section 5 note left out the launcher's steps and its Error lines;
  - the spec listed ticket 34, a new behaviour, among the decision tickets.

  Kept: the correction in ticket 34's closing comment is made in place, as this ticket asks, with a note saying so,
  rather than as a new comment.
