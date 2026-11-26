# 30: Decide and fix what the status line shows

**What to build:** A status line that is useful to a board user.

Today every pointer move overwrites the status line with debug details (pointer device, pressure, tilt, object count), so
messages like "Opened …" and "Saved …" vanish almost at once. Options:

- show the pointer details only when diagnostics are on;
- keep messages visible for a few seconds;
- show something else entirely (zoom, object count).

**Blocked by:** 28

**Decision (owner, 2026-11-26):** messages only. The status line shows the last message until the next one replaces it.
The pointer details are removed entirely, including when diagnostics are on. Messages do not fade, and there is no zoom or
object-count readout.

**Status:** done

**Reference:** `docs/product-spec.md` section 2.8; `MainWindow.ShowStatus`.

- [x] The decision is recorded in this ticket.
- [x] The behaviour is implemented and tested through the session and the notifier.
- [x] The UI drivers that read the status line are updated if needed.
- [x] Meets the spec's Definition of Done.

## Comments

Done. `MainWindow.ShowStatus` is gone. It wrote the pointer device, pressure, tilt and object count to the status line on
every pointer press and move, bypassing the notifier. Now only `WindowNotifier` writes to the status line: informational
notices, plus failures that arrive before the window can show a dialog. Each stays until the next message. That second
case also changes: a failure shown before dialogs are ready used to vanish on the next pointer move, and now it stays.

Test, in `NewAndOpenTests`: `The_opened_message_stays_the_last_notice_while_the_person_draws_and_moves_the_pointer`. It
passed before the fix, because the overwrite was in the window, which has no in-process tests. So it guards the session
side, meaning pointer input never sends a notice. It is not proof of the window fix.

The UI-driver scripts do not read the status line, so none needed changing. The spec's Product Decisions have the
entry. The quality gate passes.
