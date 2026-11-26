# Spec: Local Whiteboard

**Status:** ready-for-agent

Background document: `docs/product-spec.md` (what the app does, feature by feature).

## Problem Statement

A whiteboard app is easy to start and hard to keep changeable.

- Tool behaviour, selection commands, view maths, text editing, the ruler, and the save and autosave policy all tend to
  end up in the main window, mixed in with button, pointer and key handlers.
- Code in the window can't be tested without the window, so every change has to be checked by hand or with
  pixel-position UI scripts.
- A domain model that uses Windows types can only be tested on Windows, with the Windows SDK.

## Solution

Build Local Whiteboard in this repository, so that its logic is testable from the start.

- **Layers**, with references pointing one way only:
  - three platform-free libraries: **Domain** (what a board is), **Persistence** (reading and writing boards) and
    **Editor** (everything the window would otherwise decide);
  - a **Rendering** library (Win2D);
  - a thin WinUI **App** shell.
- **Tests**: every platform-free behaviour is tested headlessly through public seams. Real-app behaviour is checked by
  UI-driver scripts.
- **Analyzers**: everything builds clean under this repo's four analyzers.
- **Quality gate**: coverage and CRAP thresholds, enforced by one script.

## User Stories

### Drawing and tools
1. As a board user, I want a pen whose line width follows my stylus pressure, so that my handwriting looks natural.
2. As a board user, I want pencil and highlighter tools with their own width and opacity, so that I can annotate without hiding what is underneath.
3. As a board user, I want the highlighter to keep its own colour separate from the pen's, so that switching tools never leaves me writing in pale yellow.
4. As a board user, I want Shift while inking to draw a straight line from where I started, so that I can underline neatly.
5. As a board user, I want a very long scribble to stop at a sensible length with an explanation, so that the app stays responsive.
6. As a board user, I want an eraser that removes whatever its ring touches, as one undo step per drag, so that I can undo a whole erase at once.
7. As a stylus user, I want the pen's eraser end to erase whatever tool is active, so that I never have to switch tools to erase.
8. As a board user, I want to draw rectangles, ellipses, triangles, diamonds, lines and arrows, with Shift for squares and 15° lines, so that diagrams look clean.
9. As a board user, I want accidental tiny shapes to be ignored, so that a stray click doesn't litter the board.
10. As a board user, I want to place text by clicking, and sticky notes centred on my click, so that I can label things quickly.
11. As a board user, I want to insert one or several pictures from a file picker at the place I clicked, so that I can bring screenshots onto the board.

### Selecting and changing things
12. As a board user, I want to click to select the top-most object and Shift-click to add or remove, so that I can build a selection.
13. As a board user, I want to drag a marquee on empty board to select everything it touches, so that I can select regions.
14. As a board user, I want a lasso that selects strokes by their points and other objects by centre or corner, so that I can pick irregular groups.
15. As a board user, I want to move the selection by dragging or with the arrow keys (Shift for bigger steps), with a run of key presses undone as one step, so that I can position precisely.
16. As a board user, I want eight resize handles that work along a rotated object's own sides, showing only the handles that can do something, so that resizing is predictable.
17. As a board user, I want pictures and text to keep their proportions on a corner handle unless I hold Shift, so that I don't distort them by accident.
18. As a board user, I want a side handle on text to change where it wraps instead of its font size, so that I can make a text column.
19. As a board user, I want a rotation handle with Shift snapping to 15°, quarter-rotation buttons and rotation shortcuts, so that I can rotate anything.
20. As a board user, I want duplicate, copy, cut and paste, with each paste offset from the last, so that copies never land exactly on top of each other.
21. As a board user, I want bring to front, bring forward, send backward and send to back, so that I can control what overlaps what.
22. As a board user, I want to recolour, re-size, fill and restyle the selection from the properties panel, with a slider drag counting as one undo step, so that I can adjust things after drawing them.
23. As a board user, I want the properties panel to show only the groups that apply to my tool or selection, so that the UI stays uncluttered.
24. As a board user, I want an actions panel that appears only when something is selected, so that the selection actions are at hand without taking space otherwise.
25. As a board user, I want undo and redo for up to 200 steps, so that I can experiment freely.

### Text
26. As a board user, I want to edit a text or note by double-clicking it, pressing F2, or clicking it with the Text or Note tool, so that editing is always one gesture away.
27. As a board user, I want the edit box to sit exactly over the object at its zoom and angle, so that I can see what I'm editing in place.
28. As a board user, I want bold, italic, underline and alignment for text and notes, from buttons or Ctrl+B/I/U, so that I can emphasise things.
29. As a board user, I want an emptied text to disappear and an empty new text to be discarded, so that invisible objects don't pile up.

### View
30. As a board user, I want wheel zoom around the pointer, Shift and Alt wheel scrolling, two-finger pinch, and Space-drag panning, so that moving around feels natural on any device.
31. As a board user, I want zoom in, zoom out, reset to 100% and fit-to-content, so that I can find my way back.
32. As a board user, I want a bounded workspace with a visible edge, so that I can never lose my work in the far distance.
33. As a board user, I want dots, grid, lines or plain backgrounds, and a dark board where black ink shows as white, so that the board suits me.
34. As a board user, I want boards with tens of thousands of strokes to pan smoothly, so that big boards stay usable.
35. As a board user, I want snap to grid for shapes, text, notes, pictures, moves and resizes, saved with the board, so that diagrams line up.
36. As a board user, I want a ruler I can move and rotate and draw straight lines along, so that I can draw ruled lines with a pen.
37. As a board user, I want the mouse cursor to show what a press will do (draw, move, resize in the right direction, rotate, pan), so that the board feels predictable.

### Files and sessions
38. As a board user, I want New, Open, Save and Save as for `.localwhiteboard` files, starting in `Documents\My Whiteboards`, so that my boards are kept in one place.
39. As a board user, I want a board I saved to open again exactly as I left it, so that nothing I made is lost.
40. As a board user, I want saving never to leave a half-written file, even if the power fails, so that a crash can't corrupt a board.
41. As a board user, I want my work autosaved and restored on the next launch, with the right file name and unsaved state, so that I never lose work.
42. As a board user, I want to be asked Save / Don't save / Cancel when closing with unsaved work, so that I can't throw work away by accident.
43. As a board user, I want damaged objects in a file skipped and counted instead of the whole board refusing to open, so that one bad byte doesn't cost me a board.
44. As a board user, I want boards over the size limits refused with a clear explanation, so that the app never hangs or crashes on a huge file.
45. As a board user, I want to export the board as PNG, and copy the selection or the whole board as a picture that survives closing the app, so that I can share my work.
46. As a board user, I want to paste or drop pictures, picture files and plain text onto the board, so that I can bring content in from anywhere.
47. As a board user, I want double-clicking a board file to open it in the app that's already running, so that two copies never fight over the autosave.
48. As a board user, I want one exe that I can copy anywhere, with a taskbar pin that keeps working after updates, so that installing is trivial.
49. As a board user, I want an About box with the version and build date, so that I can tell which build I have.

### Maintainer
50. As the maintainer, I want every non-UI behaviour covered by fast headless tests, so that I can change code without driving the app by hand.
51. As the maintainer, I want one command that builds, tests, and checks the coverage and CRAP thresholds, so that quality is checked the same way every time.
52. As the maintainer, I want each layer to depend only on the layers below it, so that WinUI and Win2D never leak into the logic.
53. As the maintainer, I want design reasons kept in ADRs, the glossary and test names, so that the code stays readable under the comment-ratio rule.
54. As the maintainer, I want UI-driver scripts that drive the real exe, so that I can check what only the real app can show.
55. As the maintainer, I want each behaviour change made as its own deliberate, tested ticket, so that changes stay traceable.

## Implementation Decisions

- **Solution and projects**: `LocalWhiteboard.Domain`, `LocalWhiteboard.Persistence` and `LocalWhiteboard.Editor`
  (plain `net10.0`); `LocalWhiteboard.Rendering` (Windows, Win2D); `LocalWhiteboard.App` (WinUI 3 exe, unpackaged,
  self-contained, x64); `LocalWhiteboard.Launcher`. There is one test project per platform-free library, plus one
  Windows test project for Rendering (ticket 22). There are also `LocalWhiteboard.Architecture.Tests` (the layering
  and logging rules), `LocalWhiteboard.Launcher.Tests`, and the `LocalWhiteboard.CrashWriter` helper process that the
  atomic-save tests kill mid-write.
- **Dependencies**: App → Rendering → Editor → Persistence → Domain. Editor depends on Domain and Persistence. Nothing
  below App uses WinUI types, and nothing below Rendering references Win2D or any Windows SDK type. Rendering references
  the Windows App SDK only because Win2D requires it (ADR 0001).
- **Colour**: the Domain has its own RGB value type. Conversion to and from platform colours happens only in Rendering and
  App.
- **Text measuring**: the Domain defines a text-measurer interface. Each text object is created with a measurer and keeps
  it, so copies made by its `With…` methods share it, and the object stays immutable and self-measuring. Win2D provides
  the real measurer; tests use a deterministic fake (a character is half the font size wide, bold +10%, italic +3%,
  wrapping by character count).
- **Model semantics.** Objects are immutable and keep their id across edits. Each is stored as frame + angle and rotates
  about the middle of its frame; a rotated line is stored straight. The history is a list of snapshots, with commit
  coalescing by key. Limits, the workspace and the asset store with release-on-demand work as in
  `docs/product-spec.md` section 3.
- **Argument limits**: constructors and methods that take more than 5 arguments (the `cleancoders.json` limit) take
  parameter records grouping related values instead, such as the two corners of a shape or the box of a note.
- **File format**: as in `docs/product-spec.md` section 4: streaming write, one-object-at-a-time read, lenient parsing,
  fixed keys and defaults. Writing and reading are separate modules.
- **Editor core**:
  - A single session façade owns the board, the viewport, the selection, the tool settings, the ruler, the text-edit
    session and the document session.
  - The window only sends it platform-neutral pointer and key input, and receives events: redraw needed, panel state
    changed, cursor changed, notice.
  - Each tool is an object, and a press returns a gesture object that owns its own drag state. A gesture edits a working
    copy and commits once, on completion.
  - A key map maps keys and modifiers to commands. Buttons call the same commands.
- **Panel state**: a computed record says which property groups and panels show, which buttons are checked, and the
  active colours. The window applies it without any decision logic of its own. There is no MVVM framework.
- **Ports**: the Editor defines interfaces for the clipboard, file dialogs, confirmation and error dialogs, image decoding
  and downscaling, picture rendering to PNG, timers and scheduling, and user notices. App and Rendering implement them.
  The Editor also logs through `ILogger`, whose loggers the App supplies, backed by Serilog (ADR 0010).
- **One notice channel**: the Editor reports user-facing messages through one notifier port, with a severity. The App
  decides whether a message becomes a status text, a banner or a dialog.
- **Data folders**: the autosave folder (including the `LOCAL_WHITEBOARD_DATA` override) and `My Whiteboards` live in
  Persistence, not on the window.
- **Comments**: the 3% comment-ratio rule stays. Design reasons go into ADRs and the glossary, and behaviour goes into
  test names. Code comments are kept only for non-obvious framework workarounds and for the reason
  an analyzer warning is suppressed (ADR 0005).
- **The launcher** lives in this repository, with the single-file build script.
- **Features first, decisions after**: the tickets up to the UI-driver run (28) build the features as specified. Each
  question about behaviour found along the way gets its own ticket after that run, decided by the owner.

## Product Decisions

Decisions about behaviour, each made by the owner in its own ticket:

- **Opaque panels** (ticket 24): the top bar and the left, right and bottom panels are opaque, so the board's pattern
  never runs through them on the dark board.
  - The panels use `SolidBackgroundFillColorTertiaryBrush` with a `SurfaceStrokeColorDefaultBrush` border.
  - The dividers are a stronger white at 25% on the dark board.
- **One picker API** (ticket 25): the picture, board and save pickers are all the Windows App SDK picker, and the picture
  picker starts in the Pictures library.
- **A reliable final autosave** (ticket 29): the autosave written as the window closes waits in line behind any autosave
  still being written, so the two never fight over the temporary file and the older one can never overwrite it. The exit
  waits at most 10 s. A final autosave that is not written within the 10 s, or fails, is reported in a message box, as
  the window has already closed.
- **A status line for messages only** (ticket 30): the status line shows the last message ("Opened …", "Saved …",
  "Exported …", "Copied …") until the next message replaces it. It shows no pointer or debug details, even with
  diagnostics on.
- **Pasted text like placed text** (ticket 31): text pasted from outside the app is made as the Text tool makes it. It takes
  the size slider's text size, the style for new text and the ink colour. Its top-left is the view centre, snapped to the
  grid when snap is on.
- **Rotation shortcuts** (ticket 34): Ctrl+Left and Ctrl+Right rotate the selection a quarter turn, as the Turn buttons do.
  Ctrl+Shift+Left and Ctrl+Shift+Right rotate it by 15°. Ctrl+Up sets each selected object's angle to 0° about its own
  middle, and points lines and arrows right. Each is one undo step and is refused at the workspace edge, as the Turn
  buttons are. The Turn buttons' tooltips name the keys.
- **A log for the whole app** (ticket 35): the app writes one `diagnostics.txt` in its data folder, holding one session.
  Warnings and errors are always written, including every failure shown as a notice. With `LOCAL_WHITEBOARD_DIAG=1` it
  also writes a startup line, the open, save, autosave and export timings, and the frame timing. The launcher empties the
  log when it starts the app, unless a copy is running (ADR 0010).
- **Every failure the app carries on from is logged** (ticket 36): each failure that is caught and dropped so as not to
  interrupt the person is written to the log as a warning, with its exception: an autosave not written, read, backed up
  or discarded, a clipboard held by another app, a picture not flushed or not decoded, a drop not read, the
  single-instance pipe, the taskbar identity, and falling back to Documents. The launcher adds its own steps at Debug and
  its failures at Warning or Error to the same file. Nothing changes for the person.

## Testing Decisions

- **A good test** exercises observable behaviour through a public seam and never reaches into private state or internal
  ordering. Test names state the behaviour, because they carry the reasons that would otherwise be comments.
- **Seams, from highest to lowest**:
  1. **The Editor session façade.** Editor behaviour is tested by driving the session with pointer and key input in world
     or screen coordinates, using fake ports and the fake text measurer, and checking the resulting board, selection,
     viewport, panel state, cursor and notices. This is the main seam.
  2. **Domain public API**: objects, the board, the transform and snap rules.
  3. **Persistence public API**: serialize and deserialize, atomic write, the autosave store.
  4. **Real app**: the UI-driver scripts (PowerShell plus Python), run against the built exe with a private data folder.
- **Kinds of tests**: generic "every object kind" specimen tests, limit boundary tests, a killed-process atomic-save
  test, and `Slow`-category tests at 4 million points and 128 MB.
- **Golden files**: reference boards, one per kind of object, are checked in as test data. They must open identically,
  and re-saving them must give the same JSON apart from object ids.
- **Quality gate**, enforced by one script and met by every ticket:
  - line coverage of at least 90% and branch coverage of at least 85% for each of Domain, Persistence and Editor;
  - no method in any project with a CRAP score above 15 (Crap4DotNet, Cobertura coverage from `dotnet-coverage`);
  - Rendering and App are excluded from the coverage threshold but not from the CRAP check.
- **Definition of Done for every ticket**:
  - the solution builds with no analyzer warnings, or each suppression is recorded with its reason;
  - all tests pass, and the quality gate passes;
  - new behaviour has tests at the highest seam available;
  - the ticket's checkboxes and status are updated, with a closing comment.

## Out of Scope

- The backlog in `docs/product-spec.md` section 7: remembered window settings, a custom colour picker, ink-to-shape,
  templates, multiple boards or windows, a geometry cache cap, an open progress bar, sub-1% zoom labels.
- Code signing.
- Redesigning the window's layout. Positions stay fixed, because the UI-driver scripts depend on them.

## Further Notes

- Tickets are in `issues/`, numbered in dependency order. The Domain, Persistence and Editor tickets each deliver a
  complete, tested capability. The Rendering and App tickets come after them because they can only be checked against
  the finished core.
- The decision tickets come after the UI-driver run (28), and are all decided and closed:
  - Ticket 29, a data-loss bug, is fixed.
  - Tickets 30 and 31 changed behaviour, as the owner decided. Tickets 32 and 33 are `wontfix`: the underline stays
    hidden while editing, and the launcher already removes old versions.
- Ticket 34 added the rotation shortcuts, and is done.
