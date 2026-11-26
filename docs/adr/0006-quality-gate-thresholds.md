---
status: accepted
---

# Quality gate: 90% lines, 85% branches, CRAP 15

Every ticket must pass `tools/quality-gate.ps1`. These thresholds were chosen over the looser option of 80% lines and
CRAP 30, which was offered and not taken, because the point of the layering is to make the logic testable.

What the gate runs, and how, is described in `TOOLSET.md`. This record keeps only the decision and its consequences.

## Consequences

- **Rendering and App aren't held to the coverage threshold**, because they need a window or a graphics device.
- **They are held to the CRAP threshold.** An untested method scores complexity² + complexity, so any untested method
  must stay at complexity 3 or below. This keeps UI code too simple to hide decisions.
