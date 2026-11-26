# 29: Fix: the final autosave can be lost on exit

**What to build:** Closing the app never silently loses the last changes.

Today, if an autosave is still being written when the window closes, the exit waits at most 10 s, then writes anyway. The
earlier write can still hold the temporary file, so the exit write fails, and the failure is swallowed. The fix makes the
exit write reliable, for example by waiting for the earlier write to finish (with a clear upper limit), or by retrying
with a different temporary file. A failure that remains is reported, not swallowed.

**Blocked by:** 28

**Status:** done

**Reference:** `docs/product-spec.md` section 2.11; `DocumentSession.AutosaveBeforeExit`.

- [x] A test reproduces the lost write (a slow write still in progress when the app exits) and fails before the fix.
- [x] After the fix, the final autosave contains the last change in that test.
- [x] Meets the spec's Definition of Done.

## Comments

Done. The final autosave now goes on the worker after any autosave still being written, like every other autosave. The
two can no longer fight over the temporary file, and an older write can no longer overwrite the final one.
`AutosaveScheduler.WriteBeforeExit` waits at most 10 s. It measures that by reading the clock's timestamps, because the
App's timers fire on the window's thread, which is the one blocked waiting.

A final autosave that fails, or is not written within 10 s, is reported as an error: "Could not autosave your last
changes: …". By then the window has closed, so `WindowNotifier.WindowClosed` sends errors to the system message box
(`Platform/SystemMessageBox`).

Tests, in `ClosingTests`:
- `A_slow_write_still_running_after_the_10_s_wait_cannot_overwrite_the_final_autosave` failed before the fix: the
  autosave had 1 object, not 2.
- Three more cover the failures being reported: a write that is not done in time, a write that fails, and the 10 s limit
  holding while timers cannot fire.

The slow test of the old "write anyway" behaviour was removed. The spec's Product Decisions and ADR 0009 are updated. Build has 0 warnings, and the quality gate passes.
