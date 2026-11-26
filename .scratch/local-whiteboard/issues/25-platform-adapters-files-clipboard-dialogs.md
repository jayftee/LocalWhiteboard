# 25: Platform adapters: files, clipboard, dialogs, notices and scheduling

**What to build:** WinUI implementations of the Editor's ports, wired into the window, so that every file and clipboard
feature works in the running app:

- **File pickers**: open and save for boards and PNGs, and multi-select for pictures. All of them use **one** picker API
  (the Windows App SDK one, which supports a suggested folder).
- **Clipboard**: objects (via the marker text), bitmaps, files and text; flushing a copied picture so it outlives the
  app.
- **Dialogs**: confirm, error, and the Save / Don't save / Cancel prompt on close. Each uses the window's theme. A second
  dialog while one is open is ignored without crashing.
- **Notices**: the notifier decides where a message goes: the status text, the banner (closes after 8 s), or an error
  dialog.
- **Scheduling**: a dispatcher-queue scheduler, used for the autosave debounce, the level-of-detail refine, and the
  banner timeout.
- **Closing**: the window's closing event goes through the document session's prompt, and the final autosave runs on
  close.

**Blocked by:** 20, 21, 24

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.6, 2.7 and 2.11.

- [x] Every port has exactly one WinUI implementation, in the App, and no Editor type references WinUI.
- [x] By hand, or with the UI drivers: open, save, save as, export, copy as picture, paste a picture, and the close
      prompt all work.
- [x] Choices the spec leaves open (such as the picture picker's folder) are listed in the closing comment.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 20:** the Editor ports to implement are `IClipboard`, `IImageDecoder`, `IPictureRenderer`
(ticket 23) and `IFileDialogs`, with `IExternalFile` for storage files.
- `IClipboard.ReadAsync` fills every form present:
  - `Picture` from `StandardDataFormats.Bitmap`;
  - `Files` from `StorageItems` (an empty list when there are none of them that are files, but not null);
  - `Text`.
- `SetPictureAsync` must `Flush`. `SetText` may throw; the session ignores that.
- `IImageDecoder` decodes and shrinks. It shrinks past `largestSide` to `max(1, (int)(side * k))`
  and re-encodes as PNG.
- The picker's filter is `PictureFiles.Extensions`.
- Severity mapping:
  - `Informational` → the status line;
  - `Warning` → the banner;
  - `Error` → an error dialog.

**2026-11-25, from ticket 21:** adapters are still to be written for these ports:
- `IDialogs` (`ConfirmAsync`, `AskBeforeClosingAsync`). Return `CloseAnswer.Cancel` when the dialog can't be shown, for
  example while another dialog is open.
- `IFileDialogs.PickBoardToOpenAsync(folder)` and `PickSaveFileAsync(SaveFileChoice)`.

**2026-11-25, from ticket 24:**
- **Replace `App/Adapters/NotYetAvailable`.** It implements `IClipboard`, `IFileDialogs` and `IDialogs` with safe
  answers: nothing picked, Cancel, an empty clipboard. It is wired in `MainWindow`'s constructor. The top-bar file
  buttons and the shortcuts already call the session, so they work once the real adapters are in.
- **Reuse what exists:**
  - `App/Adapters/DispatcherTimeProvider` is the dispatcher-queue scheduler, already passed as `EditorPorts.Clock`.
  - `App/Adapters/StorageFileAdapter` is the `IExternalFile` for storage files, used by the canvas drop.
- **Route notices.** `App/Adapters/BannerNotifier` sends every notice to the banner (closing after 8 s). Some
  Informational messages belong in the status text instead: "Restored your last session", "Exported ...", "New board".
  Decide the routing here. The status text is `MainWindow.Status`, and it also shows the
  pointer details (see ticket 30).
- **Wire the close prompt.** `MainWindow` runs `AutosaveBeforeExit()` and disposes the session on `Closed`, but has no
  `AppWindow.Closing` handler yet. Add one that follows ticket 21's comment on ticket 24.

**2026-11-25, done:**
- **Adapters**, in `App/Adapters`, one WinUI implementation per port:
  - `FilePickers : IFileDialogs` uses the Windows App SDK pickers throughout, and suggests a folder.
  - `SystemClipboard : IClipboard` handles text, bitmaps and files. A copied picture is flushed so it outlives the app,
    and its stream is kept until the next copy.
  - `Dialogs : IDialogs` covers confirm, the close prompt and the error dialog, in the window's theme. While one dialog
    is open, another request shows nothing and answers Cancel.
  - `WindowNotifier : INotifier`.
  - `ExternalFile : IExternalFile` covers dropped, pasted and picked files.
  - `DispatcherTimeProvider` is the clock (ticket 24).
  - `NotYetAvailable`, `BannerNotifier` and `StorageFileAdapter` from ticket 24 are gone.
- **Notices**, routed by severity as ticket 20 decided:
  - Informational goes to the status line.
  - Warning goes to the banner, which closes after 8 s on the session's UI-thread clock.
  - Error goes to a dialog. Before the window can show a dialog, the whole message goes to the status line instead.
- **Two Editor additions, with tests:**
  - `NoticeSeverity.Attention`: the nudge's "That is the edge of the workspace." goes to the banner with the info icon.
    Routing it as Informational would have put it in the status line, where it is easy to miss.
  - `ErrorNotice.From(message)` splits "what failed: why" into the dialog's title and message.
- **Closing:** `AppWindow.Closing` asks through `CanCloseWithoutAsking` and `AskBeforeClosingAsync`, and closes again once
  the answer allows it. `Closed` still writes the final autosave.
- **Checked for real**, with scratch scripts using `AppDriver.ps1`:
  - All 13 file checks pass:
    - copy as picture is 1364×819, as `Run-Export.ps1` expects;
    - export through the save picker writes the same size;
    - pasting the clipboard picture adds a picture;
    - save as, save and open each work;
    - the close prompt stays open on Cancel, and Save saves the change and closes.
  - The Image tool opens the picture picker, and cancelling it adds nothing.
  - Opening a broken file asks "Open another board?" first. Then it shows the error dialog "Could not open that file" with
    the reason, and the same title in the status line.
- **The picture picker** is the Windows App SDK one, like the others, and starts in the Pictures library. This is
  recorded in the spec's **Product Decisions**.
- **After the code review:**
  - "Could not open that file" belongs in the status line only for **open** failures, not for save or export failures.
    The Editor now sends that as its own Informational notice before the Error, from one `OpenFailed` helper, with tests.
  - The window no longer writes error titles to the status line.
  - `SystemClipboard.Flush` ignores every failure, because the picture is already on the clipboard.
  - Dropped and pasted files share `ExternalFile.AllOf`.
  - The severity docs say what each severity means. Where each is shown is decided only in `WindowNotifier`.
- **Known and left as they are:**
  - `ReadAsync` reads every form on the clipboard, as ticket 20 asked. If one form fails to read, the whole paste fails,
    rather than stopping at the first form found.
  - The single-dialog guard only covers dialogs shown through `Dialogs`. See the note on ticket 26.
  - The routing in `WindowNotifier` has no automated test, because the App has no test project. The scratch smoke scripts
    covered it by hand.
- **Needs the owner:** the picture picker starts in the Pictures library. The ticket only said it would suggest a folder,
  so confirm, or name another folder.

**2026-11-26, decided by the owner:** the picture picker starts in the Pictures library, as built. No change.

