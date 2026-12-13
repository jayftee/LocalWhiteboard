# 39: Say in the board file where to get the app

**What to build:** A saved board carries `"appUrl": "https://github.com/jayftee/LocalWhiteboard"` after `version`, so
someone who finds the file without the app can see where to get it.

- It is written by every save, autosave included, and never read.
- The format version stays 1: a reader skips keys it doesn't know.

**Blocked by:** none.

**Status:** done

- [x] A test checks the key, its value and its place near the top of the file.
- [x] `docs/product-spec.md` shows the key.
- [x] The quality gate passes.

## Comments

**2026-12-13, closing:** `BoardFile.AppUrl`, written by `BoardFileWriter`.
