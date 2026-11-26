# 33: Decide whether the launcher cleans up old unpacked versions

**What to build:** Old app versions unpacked by the launcher no longer pile up in `%LOCALAPPDATA%\LocalWhiteboard\app\`,
if that's wanted. The current version, and any version still running, must never be removed.

**Blocked by:** 28

**Decision (owner, 2026-11-26):** nothing to change. The launcher already removes old versions, as the comment below
shows.

**Status:** wontfix

**Reference:** `docs/product-spec.md` section 5; `src/LocalWhiteboard.Launcher/Installer.cs`.

- [x] The decision is recorded in this ticket.
- [x] If it changes, the clean-up rule is tested in the launcher's pure parts, and a running version is never deleted.
  (Already the case: `InstallLayoutTests` and `InstallerTests`.)
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, from ticket 27:** the premise looks wrong. The launcher already cleans up:
- `Installer.RemoveOtherVersions` runs after the app starts. It deletes every other build's folder under `app\`, except
  one that a running `LocalWhiteboard.exe` was started from, or one it cannot read.
- On this machine, only one unpacked build was left, after several builds.
- The rule is tested: `InstallLayout.IsOtherVersion` and `IsInside`, and `InstallerTests` against a temporary folder.
- `docs/product-spec.md` section 5 is corrected.

This ticket may only need closing as `wontfix` (nothing to change). The status is left for the owner.

**2026-11-26: closed as `wontfix`, with no code change.** Checked again before closing:
- `Program.cs` calls `Installer.RemoveOtherVersions` after starting the app.
- `Installer` deletes only folders that `InstallLayout.IsOtherVersion` says belong to another build and that no running
  `LocalWhiteboard.exe` was started from (`IsInside`).
- The tests named above still pass.
