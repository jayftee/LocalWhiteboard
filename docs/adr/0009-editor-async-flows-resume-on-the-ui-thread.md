---
status: accepted
---

# The Editor's async flows resume on the UI thread, and their failures become notices

**The decision.** Pasting, adding pictures and copying as a picture wait on ports (the clipboard, the file pickers, the
image decoder, the picture renderer). After each wait the Editor carries on where it was called from, which is the UI
thread. Its awaits do not use `ConfigureAwait(false)`, so CA2007, which asks for it, is turned off for the Editor and the
tests in `.editorconfig`.

**Why.**
- The board, the selection, the view and the tool settings are single-threaded, like the window. A flow
  that resumed on a worker thread would change them from there.
- Only the ports' own work, such as decoding or drawing, needs to leave the UI thread, and the ports do that themselves.
- xUnit's own rule xUnit1030 forbids `ConfigureAwait(false)` in tests, which await the session the same way.

**Failures become notices.** These flows depend on things outside the app: another app holding the clipboard, a file
that has gone, bytes that are not a picture, a graphics device that is lost. Each failure is caught and told to the
person through the notifier port instead of ending the app. This is the one place where the
Editor catches every exception (CA1031), in `Session/NoticeOnFailure`.

## Consequences

- The App must call these flows on the UI thread, and its port adapters must not resume the Editor elsewhere.
- Work that must run off the UI thread, such as writing a saved board (ticket 21), runs inside a port or on an explicit
  worker, and hands back an immutable result.
- **The autosave is the one other catch-all**, in `Session/AutosaveScheduler`. Its failures are dropped without a notice,
  because the autosave is a safety net that must never interrupt the person (ticket 21). The exception is
  the last autosave, written as the window closes: its failure, or a write not done within 10 s, is reported, since
  nothing later can make up for it (ticket 29). That 10 s wait blocks the window's thread, so it reads the clock's
  timestamps instead of waiting for a timer, as the App's timers fire on that thread.
- **Rendering's picture decoding resumes on the UI thread too** (ticket 22). The renderer's caches are single-threaded,
  so `PicturePainter` awaits without `ConfigureAwait(false)`, and CA2007 is off for Rendering as well. Its decode is a
  third catch-all: a picture whose bytes fail to decode, whatever the decoder throws, stays a placeholder.
- **Every caught failure is logged** (ADR 0010, ticket 36). Each catch-all above, and every other place in the code that
  catches a failure and carries on, writes it to the log with its exception: as a warning when the person is not told, or
  is told with a lesser notice, and as an error when they are told with an error. The only catches that log nothing are
  the ones that are how the code works: the board file reader's leniency towards a damaged object or value (the open line
  counts the objects it left out), and `AtomicFile` cleaning up before it rethrows to a caller that logs. Two failures
  happen before there is a log to write to: the log itself not opening (the App's `AppLog`, the launcher's
  `LauncherLog`), and a running copy the launcher can't read while deciding whether to empty the log. The latter is
  logged when the launcher looks through the old versions, if there are any.
