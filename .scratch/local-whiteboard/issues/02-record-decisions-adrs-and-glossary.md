# 02: Record the design decisions as ADRs and start the glossary

**What to build:** Short ADRs for the decisions already taken, and a glossary of the domain words the code will use
consistently. Later tickets then have somewhere to record the reasons that the comment-ratio rule keeps out of the code.

**Blocked by:** None (can start immediately)

**Status:** done

**Reference:** the spec's Implementation Decisions.

- [x] An ADR for each of these decisions:
  - [x] the layering and the dependency rule;
  - [x] the Domain's own RGB colour type;
  - [x] the injected text measurer;
  - [x] events plus a computed panel state, with no MVVM framework;
  - [x] moving the reasons from comments into ADRs and test names, under the 3% rule;
  - [x] the quality-gate thresholds;
  - [x] the frame + angle object model.
- [x] `GLOSSARY.md` defines at least: Board, Workspace, Object (piece), Frame, Angle, Reach, Bounds, Turn (defined as **Rotate**, see the closing comment), Handle,
      Anchor, Selection box, Gesture, Tool, Asset, Snapshot, Coalescing, Autosave, Ruler, Note, Wrap width.
- [x] Follows the `/domain-modeling` conventions.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25: done.**

- **Seven ADRs** in `docs/adr/` (0001–0007), one for each decision listed above, in the `/domain-modeling` format: a
  short body, `status` in frontmatter, and "Considered Options" and "Consequences" only where they add something.
- **`GLOSSARY.md`** at the root (single context) defines every listed term, plus Limit, Stroke, Shape, Text, Picture,
  Style, Snap, Selection, Marquee, Lasso, Pivot, Nudge and View. It contains no implementation details.
- **Term decisions**, by the user's answers:
  - **Picture**, not image (the file format's `"image"` key is unchanged);
  - **Object**, not piece;
  - **Rotate**, not turn. The glossary defines Rotate and lists Turn under _Avoid_. So "turn" was reworded to "rotate" in
    the spec and in tickets 03–33. UI labels ("Turn left", "Turn right") and the UI-driver script names (`Run-Turning*.ps1`)
    were kept. Places where "turn" didn't mean rotating were reworded by hand (for example "a key map
    maps keys to commands").
- **Spec aligned with the ADRs**:
  - Rendering's reference to the Windows App SDK is now stated as required by Win2D (ADR 0001);
  - comments that record why a warning is suppressed are allowed (ADR 0005).
- **Review** (two parallel reviewers, standards and spec). Fixed:
  - a note was defined as a square (it's a rectangle);
  - an implementation detail in the glossary;
  - definitions that used words their own entry says to avoid;
  - an undefined "Pivot";
  - Board missing its saved view, and Snap tied to the background being shown;
  - ADR status written in the body instead of frontmatter;
  - ADR 0005 leaving out the fallback the spec allows;
  - ADR 0006 repeating `TOOLSET.md` and citing "80%/CRAP 30" without a source (it was the option the user declined);
  - ADR 0002 not explaining the file's per-stroke `"alpha"` key.

  Kept on purpose: Snapshot, Coalescing, Gesture and Limit sound generic, but this ticket asks for them by name.
- **Quality gate**: passes (documentation only; no code changed).
