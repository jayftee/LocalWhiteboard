---
status: accepted
---

# The window applies events and a computed panel state (no MVVM framework)

The editor session raises a few events: redraw needed, panel state changed, cursor changed, and notice. The panel state is
a single computed record. It says:
- which property groups and panels show;
- which buttons are checked;
- which colours are active.

The window only translates input for the session and applies what it receives. It makes no decisions of its own.

This keeps the glue small and explicit: one call derives everything shown in the panels.

## Considered Options

- **CommunityToolkit.Mvvm view models, bound with `x:Bind`.** Rejected for now. It means less glue code later, but adds
  a dependency and another layer of indirection, and the panel rules would be spread across many observable properties
  instead of living in one function that is easy to test.
