---
status: accepted
---

# Reasons live in docs and test names, not in code comments

`cleancoders.json` limits comments to 3% of the code. Yet a drawing app gathers a lot of reasoning that would naturally go
into comments: measurements, framework quirks, and why a rule works the way it does.

The rule stays, and that knowledge moves elsewhere:
- design reasons go into ADRs;
- domain words go into the glossary;
- behaviour goes into test names, which read as the specification;
- what the app does, feature by feature, is in `docs/product-spec.md`.

A comment stays in code only when it explains a non-obvious framework workaround, or records why an analyzer warning is
suppressed (the Definition of Done asks for every suppression to carry its reason).

## Considered Options

- **Raise the comment limit and write the reasons as comments.** Not chosen: comments drift away from the code they
  describe, while a test name that stops being true fails the test.
  - A narrow fallback remains. If the Domain still breaks the 3% rule once the reasons have moved out, the threshold may
    be raised in `cleancoders.json`, with the reason recorded there.
