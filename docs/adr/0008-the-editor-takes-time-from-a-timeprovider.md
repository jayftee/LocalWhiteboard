---
status: accepted
---

# The Editor takes its clock and timers from a TimeProvider

**The decision.** The Editor does not define its own clock or timer port. It takes .NET's `TimeProvider` instead:
- `GetTimestamp` and `GetElapsedTime` say how long ago something happened, such as whether the view is still moving;
- `CreateTimer` waits, such as for the full-detail redraw after the view stops.

The spec lists "timers and scheduling" among the ports the Editor defines. This decision fills that place for timing.

**Why.**
- `TimeProvider` is part of the base library, so the Editor stays free of platform types.
- Its testing package, `FakeTimeProvider`, moves time by hand. The tests check the 250 ms and 310 ms edges without
  waiting.
- A port of our own would repeat the same two jobs, under new names.

## Consequences

- **The App supplies the TimeProvider.** `TimeProvider.System` fires its timers on a thread-pool thread, whereas the
  window's own `DispatcherQueueTimer` fires on the UI thread. The App must either:
  - give the Editor a `TimeProvider` whose `CreateTimer` runs on the dispatcher, or
  - send each timer event back to the UI thread itself.
- **A different scheduling need can still get its own port**, if `TimeProvider` doesn't cover it. An example is the
  autosave's serial chain of writes.
