# 06: Board document: history, coalescing, limits, workspace and assets

**What to build:** The board document:

- **History**: up to 200 snapshot steps, undo and redo, with the redo tail dropped on a new commit.
- **Coalescing**: commits with the same key are merged into one step.
- **Usage and limits**: the board's usage is tracked. Growth past the limits (pieces, points, pictures) is refused with a
  reason in plain words. Removing things is always allowed.
- **Workspace**: the check that something lies inside the workspace extent.
- **Assets**, in their own type so the board class stays small:
  - ids are content hashes, and identical pictures are stored once;
  - only pictures on the board count toward the limit;
  - when room is needed, removed pictures are released, along with the history steps that showed them.

**Blocked by:** 05

**Status:** done

**Reference:** `docs/product-spec.md` sections 2.12 and 3.

- [x] Each limit is accepted exactly at the boundary and refused one past it, with a message in plain words. A refused commit
      adds no history step and keeps redo.
- [x] The board raises `Changed` after every change and `LimitReached` on a refusal.
- [x] The tests pass, and the gate run includes the `Slow` category.
- [x] Meets the spec's Definition of Done.

## Comments

**2026-11-25, closing:**
- **Domain, `Document/`**:
  - `Board`: history, coalescing, limits, `Changed` and `LimitReached`, `Reset`, `ContentBounds`/`BoundsOf`, and the
    picture members (`Assets`, `AssetBytes`, `PictureBytesOnBoard`, `PictureRefusal`, `AddAsset`).
  - Two internal types keep `Board` small:
    - `History` holds the steps (each a snapshot with its `BoardUsage`), the 200-step cap and the coalesce key.
    - `AssetStore` holds the SHA-256 ids, the byte count, the refusal wording and the release.
  - Also `BoardLimits` (with `Describe`), `BoardUsage`, `Workspace`, and `LimitReachedEventArgs`.
- **Rules**:
  - The checks run in a fixed order: objects, then points; for a picture, the single-picture limit, then "already on the board", then the total.
  - A refused commit adds no step, keeps redo and does not break a coalescing run.
  - `Changed` is raised by a picture release only when history steps were dropped.
  - The messages are formatted in the current culture. The tests pin `en-US`
    with a new `UseCulture` attribute.
- **Shaped by the analyzers and the glossary**:
  - CA1003: the events are `EventHandler` and `EventHandler<LimitReachedEventArgs>` (with `.Message`), not `Action`
    and `Action<string>`.
  - Null arguments throw `ArgumentNullException`.
  - Test names say "objects" and "coalesce", not "pieces" and "merge". The user-facing message says "pieces", the
    plainer word for the person.
- **Tests**:
  - In `Document/`:
    - `BoardTests` and `WorkspaceTests`;
    - `BoardLimitsTests`, split into `BoardLimitsTests` (objects, points, wording) and `BoardPictureTests` (assets).
  - The `Slow` test is `A_picture_that_is_already_held_is_not_refused_when_the_pictures_are_at_the_limit`. The gate
    runs every test with no filter.
  - The refusal asserts now check the whole message.
  - Also pinned:
    - the first step is never coalesced into;
    - undo and redo break a run;
    - a refused commit keeps the run;
    - `Reset` forgets the history and the old assets;
    - the asset id is the SHA-256 hex;
    - a release that drops no step raises nothing;
    - pictures on the board are never released.
  - `Support/TestBoards` builds boards for the tests.
- **Gate**: passed. Domain coverage is 99.9% of lines and 97.8% of branches; the highest CRAP score is 11.
- **For later tickets**: `BoardLimits.MaxPointsPerStroke` and `MaxFileBytes` are only declared here. The
  ink tools (12) and Open (08/21) enforce them.
