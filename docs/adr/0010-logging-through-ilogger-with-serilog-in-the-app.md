---
status: accepted
---

# The code logs through `ILogger`, and only the App and the launcher write the log, with Serilog

**The decision.** The Editor, Persistence and Rendering log through `ILogger` from
`Microsoft.Extensions.Logging.Abstractions`, a platform-free package; the Editor receives its loggers as the optional
`EditorPorts.Logs`. The App plugs Serilog in behind it and writes one file, `diagnostics.txt`, in the data folder. The
launcher, which stands alone, writes to the same file with Serilog directly. The Domain does not log. The architecture
tests enforce these rules.

**Why.**
- Some failures are dropped on purpose so that they never interrupt the person: autosave writes, the clipboard, the
  single-instance pipe, the shell identity (ADR 0009). Without a log nobody can ever see them.
- A log written by the window alone could hold frame timing and each board opened, but not what the lower layers drop. A
  log for the whole code base needs a seam the platform-free layers can use without knowing where the lines go.
- Serilog behind the abstractions keeps the layers below the App free of any logging library, as ADR 0001 keeps them free
  of Windows. Tests give a recording logger, or none.

**Levels.** Each level means the same everywhere, so failures are told apart from debug and trace detail:

| Level | Used for | Written |
|---|---|---|
| Trace (Serilog's Verbose) | Frame timing, summed up once a second | only with `LOCAL_WHITEBOARD_DIAG=1` |
| Debug | Timings and counts: open, save, autosave and export | only with `LOCAL_WHITEBOARD_DIAG=1` |
| Information | The startup line: the build, the data folder, whether the launcher started it | only with `LOCAL_WHITEBOARD_DIAG=1` |
| Warning | A failure the app recovered from, or showed only as a lesser notice | always |
| Error | A failure the person was told about as an error, or one that lost data | always |

**One file, one session.** The launcher empties the log when it starts the app, unless a copy of the app is running, which
may still be writing to it. An app started without the launcher empties it when it is the first copy for its data folder.
Every copy adds to the file with shared writes, so a second launch never loses the running copy's lines. Failing to open
or write the log never reaches the person and never stops the app.

## Consequences

- Log lines are `[LoggerMessage]` methods (`Session/EditorLog`, `Platform/AppLogLines`), as CA1848 asks; their arguments
  are worked out before the call, so CA1873 has nothing to flag.
- Every failure `NoticeOnFailure` turns into a notice is logged too, with its exception: as an error when the notice is
  one, and as a warning otherwise.
- `LOCAL_WHITEBOARD_DIAG=1` no longer means only frame timing: it lowers the log to Trace. The frame summaries are worked
  out by `Rendering/Scenes/FrameSummary`, which is tested; the App only adds the memory figures.
- Every failure caught and dropped elsewhere is logged too, as a warning (ticket 36; ADR 0009 lists them).
- **The launcher** (ticket 36) logs its steps at Debug, the failures it carries on from at Warning, and the one that stops
  the app from starting at Error. It configures Serilog in code (`LauncherLog`), with the App's line format, level switch
  and shared writes, and builds under native AOT without trimming warnings. It references no layer, so it works out the
  data folder itself; a test pins that it finds the same one as `DataFolders`. It opens the log only after emptying it,
  and then logs whether it emptied it.
