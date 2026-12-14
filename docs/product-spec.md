# Local Whiteboard: product specification

What the app does, feature by feature. Design decisions are in [`adr/`](adr/), the domain's words in
[`GLOSSARY.md`](../GLOSSARY.md), and the tools and the quality gate in [`TOOLSET.md`](../TOOLSET.md).

---

## 1. What it is

**Local Whiteboard** is a single-window, offline, infinite-canvas whiteboard for Windows: freehand ink (pen, pencil,
highlighter) with pen pressure, shapes, free text, sticky notes and pictures, on a pannable, zoomable board. Everything
stays on the computer. Boards are saved as `.localwhiteboard` files (indented JSON with pictures embedded).

| | |
|---|---|
| Product / exe name | Local Whiteboard / `LocalWhiteboard.exe` |
| Author / company | jayftee |
| Version | 1.3.0 (`src/Directory.Build.props`); build date stamped by the build |
| Stack | .NET 10, WinUI 3 (Windows App SDK 2.7, unpackaged, self-contained), Win2D 1.4 for all board drawing |
| Target | `net10.0-windows10.0.19041.0`, min 10.0.17763, x64 only |
| Distribution | One `LocalWhiteboard.exe`: a small native launcher with the zipped app inside, unpacked on first run to `%LOCALAPPDATA%\LocalWhiteboard\app\<id>\` (see [section 5](#5-build-packaging-and-launcher)) |

## 2. Features

### 2.1 Tools

There are 11 tools. Exactly one is active, and its toolbar button is checked. The left panel holds the tools and the shape kinds, and is centred down the window, as the actions panel on the right is.

| Tool | Key | What a press/drag does |
|---|---|---|
| Select | V | Click picks the top-most object under the pointer. Shift+click or Ctrl+click adds it, or takes it out when it is already selected and the click does not move. A drag on an object moves the selection, even with Shift; with Ctrl it copies the selection instead (see 2.3); a drag on empty board draws a marquee that selects everything whose bounds it touches, or a multi-line whose path it touches, in place of the selection, or added to it with Shift or Ctrl. A double-click on a text or note edits it. |
| Lasso | Q | Draw a loop. On release, a stroke is selected if any of its points is inside the loop, and a multi-line if any of its path is; any other object is selected if its centre or a corner is inside. What it picks replaces the selection, or is added to it with Shift or Ctrl; choosing the tool keeps the selection, and the panels show it as they do with Select, without handles. If anything is picked, the tool switches to Select. |
| Pan (Hand) | H | Drag pans. Space (held), the middle button and the Hand tool all pan. |
| Pen | P | Freehand ink. With a real pen it records pressure (variable width); otherwise the width is constant and the line smoothed. |
| Pencil | N | Ink at 0.6× width, 85% opacity. |
| Highlighter | L | Ink at 3.5× width, 35% opacity, flat caps. Has its own colour (starts yellow) so it never hands a pale colour to the pen. |
| Eraser | E | Removes every object the eraser ring (14 screen px) touches, as one undo step per drag. The pen's eraser end erases whatever tool is active. |
| Shape | S | Drag from corner to corner (or end to end). Kinds: rectangle, ellipse, triangle, diamond, line, arrow, multi-line, multi-arrow. A multi-line or multi-arrow is drawn click by click, or as a single segment by one drag (see below). A line, arrow, multi-line or multi-arrow attaches to the anchors it is drawn onto (see 2.3). Shift: square or a 15° line; a line is not held when either end attaches. Shapes shorter than 4 screen px are dropped, and so is a line whose start is on an anchor when the pointer moved no farther than that. |
| Text | T | Click places a new text and opens the edit box; a click on an existing text or note edits it instead. |
| Note | M | Click places a 180×180 sticky note centred on the click and opens the edit box; a click on an existing text or note edits it instead. |
| Image | I | Click opens a file picker (multi-select); the pictures are placed at the click, each 30 units further down and right. |

**Drawing a multi-line or multi-arrow.** A click places the start, and each further click places a node. The last
segment follows the pointer, and nothing is on the board until the line is finished.

- A double-click places the last node and finishes the line, and so does Enter, at the last node placed. A click that
  snaps onto an anchor, other than the first, finishes the line there. The second click of a double-click adds no node,
  even where the two are up to 12 screen px apart. A double-click that pans or is on the ruler finishes nothing.
- Escape drops the whole line. Backspace takes back the last node placed; taking back the start drops the line.
- Changing tool or shape kind finishes the line with the nodes placed, as does anything else that saves the board or
  changes it: saving, exporting, copying as a picture, opening or starting a board, closing the window, undo and redo,
  pasting or dropping something onto the board, the pen's eraser end, and the snap, dark board and background settings.
- A first press that is dragged more than 4 screen px draws a single segment at once, as for a line.
- A click where the last one was, or on the last node, adds nothing. A multi-line holds at most 100 nodes between its
  ends; one more is refused with a notice. A line 4 screen px long or less is not kept.
- The finished line is one undo step, and is edited like any other.
- A pen or finger tap is a click, and a double-tap finishes. Panning and zooming leave the line under way.
- Starting a line clears the selection.
- Undo finishes the line and takes it back. With only the start placed, it drops the line and undoes nothing else.

Shift while drawing ink gives a straight line from the start point. A single stroke stops growing at 50,000 points, and a
banner says so.

### 2.2 Objects

Every object is **immutable**. An edit creates a new instance that keeps the same `Id`. Each object is stored in its own
upright **frame** plus an **angle** (radians, clockwise on screen), and turns about the middle of its frame.

| Kind | Stored data | Notes |
|---|---|---|
| Stroke | tool, colour, width, pressure flag, points `[x, y, pressure]` (in the stroke's own frame), angle | `WorldPoints()` gives the turned points. Hit test rejects by bounding box first (the fast path for erasing). |
| Shape | kind, two corners `(x1,y1)-(x2,y2)`, colour, width, fill, angle | A turned line or arrow is stored "straight" (horizontal through its middle, angle = direction). The arrow head is `max(14, 4×width)`. Fill is the colour at 22% opacity. |
| Multi-line, multi-arrow | kind, two ends `(x1,y1)` and `(x2,y2)`, the nodes between them, colour, width | A path of straight segments at any angle. Nodes are board positions and there is no angle (ADR 0012). Hit-testing and bounds follow the whole path. A multi-arrow's head, `max(14, 4×width)`, is at the second end, along the last segment that has a length. No fill. |
| Text | text, top-left, font size, colour, wrap width (0 = single unwrapped block), style, angle | Its size is **measured**: the frame comes from Win2D text layout. Its height can't be set by a handle. A side handle sets the wrap width; a corner scales the font. |
| Note | text, x, y, w, h, fill colour, font size, style, angle | Minimum 40×40, 12 units of padding, dark text, soft drop shadow, text clipped to the box. |
| Image | asset id (SHA-256 of the bytes), x, y, w, h, angle | Minimum 20×20. The bytes live in the board's asset store. |

Text style (`TextFormat`) applies to the whole object: bold, italic, underline, and alignment left, centre or right.

### 2.3 Selection and transforms

- **Selection box**: one object gets its own turned box; several get the upright box around all of them. A selected
  turned object is outlined with its own dashed turned box.
- **Eight resize handles** (corners and side midpoints, reach 11 screen px). Only handles that can do something are
  shown:
  - a side shorter than 24 screen px gets no middle handle;
  - text has no top or bottom handle;
  - a flat stroke shows only its two end handles;
  - a single point shows none.
- **End handles**: a line or arrow selected alone has, instead of the eight, a handle on each of its two ends, and no
  rotation handle. Dragging one moves that end to wherever the pointer is, and the other end stays.
  - With Snap to grid on, the dragged end goes to the grid.
  - With Shift, the direction from the other end is held to a multiple of 15°, as when drawing.
  - One drag is one undo step, and Escape cancels it. A move that would take the line past the workspace edge is
    ignored, as for a resize. An end let go 4 screen px or less from the other leaves the line as it was.
  - The dragged end snaps and attaches to anchors (see **Anchors**). Until the pointer has moved more than 4 screen px,
    an attached end stays on its anchor and a free end does not jump to one.
  - The pointer over an end handle, and during the drag, is the move cursor.
- **Node handles**: a multi-line selected alone has a handle on each of its nodes, and neither resize handles nor the
  rotation handle. Segments have no handles, there is no selected node, and no key acts on one.
  - Dragging a handle moves that node alone, an end included, and the two segments that meet there follow. Snap to grid,
    undo, Escape, the workspace edge and the shortest length kept work as for an end handle; the length is that of the
    whole path. The end nodes snap and attach to anchors as the ends of a straight line do; a node between them never
    attaches.
  - Alt+click on a segment, away from its nodes, adds a node there, on the grid when Snap to grid is on, as one undo
    step. None is added where that would put it on the end of its segment. A multi-line holds at most 100 nodes between its
    ends; one more is refused with a notice.
  - Ctrl+Alt+click on a node between the ends removes it and joins its two neighbours with one segment, as one undo
    step. The ends are never removed, and a node stays when the path left without it would be 4 screen px long or less.
    Ctrl+Alt+click elsewhere on that multi-line does nothing: the path is unchanged and the line stays selected. A drag
    that starts this way neither moves nor copies it.
  - With Shift, a dragged node between two segments goes to the nearer of the two places that make one segment horizontal
    and the other vertical; where its neighbours are level with or upright to each other there is no such place, and the
    node follows the pointer. A dragged end node holds its segment to a multiple of 15°. Shift holds nothing until the node is more than 4 screen px
    from where it was, so a slip during a Shift+click does not throw it. With Snap to grid on, the grid
    applies first, as for a line end.
  - On a multi-line that is not the only thing selected, neither click does anything of its own, and nor does Alt+click
    with Shift or Ctrl held as well.
- **Anchors**: spots that the start or end of a line, arrow, multi-line or multi-arrow attaches to.
  - A rectangle, ellipse, diamond, note, text and picture have one at the middle of each side of the frame, turned with
    the object. A triangle has its top corner, the middle of each slanted side and the middle of its base. Strokes,
    lines, arrows and groups have none; an object inside a group can be attached to.
  - While a start or end is being drawn or dragged and comes within 12 screen px of an anchor, it jumps onto it and the
    anchor is highlighted; farther than that lets go. Releasing while snapped attaches the end. The nearer anchor wins,
    and at equal distance the frontmost object's. An object's anchors are shown while the start or end is within that
    distance of its bounds.
  - It works with Snap to grid on or off, and wins over it. Both ends may attach to one object, on different anchors.
  - While drawing by a drag, Shift's 15° constraint applies only when neither end attaches. While drawing click by
    click, Shift holds each segment unless its far end is on an anchor. While dragging an end, it never pulls that end
    off an anchor.
  - Between the clicks of a multi-line, the anchors show while the pointer is within that distance of an object's bounds.
    Only the start and the end attach.
- **Following**: after any change to an object, every attached end is put back on its anchor, live during a gesture and
  as part of the same undo step.
  - The nodes between the ends stay, unless both ends move by the same offset, which moves the whole path. They stay
    too when moving them would take the path past the workspace edge.
  - Moving or nudging a line detaches each end whose object is not moving with it. Dragging an attached end, by its end
    or node handle, moves it to another anchor or, away from every anchor, detaches it.
  - When a line is copied with an object it is attached to, the copy of the line attaches to the copy
    of the object. Any other end of a copy is free.
  - What each command does to attached lines, in the same undo step:
    - Resize, of one object or several, and turn, by the round handle, the Turn buttons or the rotation shortcuts: the
      ends follow, live during a drag. A line resized or turned with the rest keeps its attached ends on their anchors.
    - Ctrl+Up points a line with one attached end right from that end, which stays on its anchor, and leaves a line
      attached at both ends as it is.
    - Align and Distribute do not move attached lines and do not count them as items; the lines follow their objects.
    - Delete, Cut and the eraser leave the lines of a removed object where they are, with that end free. A line removed
      along with its object is gone too.
    - Snap to grid never moves an attached end.
    - Arrange, Group, Ungroup and the properties panel move no end off its anchor: where a change of text or size moves
      an anchor, the end goes with it.
- **Resizing**:
  - One object resizes along its own sides at any angle, with the opposite shape handle (the opposite corner, or the
    middle of the opposite side) fixed. Dragging past it grows the box on the other side.
  - Pictures and text keep their proportions on a corner handle unless Shift is held. Other objects are free unless
    Shift is held.
  - Several objects, or a group, scale along the screen's axes and never shrink below 5% of their size.
  - A multi-line selected alone is not resized: its nodes are dragged. In a group or a selection of several, its nodes
    scale with the rest, and its line width stays.
- **Turning**: a round handle sits 28 screen px above the top edge and turns the selection about the box's centre.
  - A line, arrow or multi-line selected alone is not rotated: it has no round handle, the Turn buttons are greyed out,
    and the rotation shortcuts and Ctrl+Up do nothing. In a group or a selection of several it rotates with the rest.
  - With Shift, one object snaps to face a multiple of 15°; several objects turn by a multiple of 15° together.
  - The quarter-turn buttons in the actions panel turn ±90°.
  - Rotating a multi-line with other objects rotates its nodes; it has no angle of its own, and Ctrl+Up does nothing
    to it.
- **Moving**: drag, or the arrow keys (1 unit, or 10 with Shift). A run of arrow-key presses is merged into one undo
  step.
- **Workspace**: the board runs from −50,000 to +50,000 on both axes.
  - The pointer is clamped to it, and moves, turns, nudges and pastes stop at its edge, and so does a single object's
    resize. A resize of several objects has no edge check.
  - The view can't pan the window's centre past the edge.
  - Outside the edge is shaded, and the edge has a border.
- **Groups**: Ctrl+Shift+G, or the Group button, joins two or more selected objects or groups into one group, which
  becomes the selection; Ctrl+Shift+U, or the Ungroup button, takes each selected group apart by one level, leaving its
  members selected. Each is one undo step, and neither changes the stacking order, so an object outside a group can sit
  between its members. Groups can hold groups, and a group's members don't change until it is ungrouped. A click,
  Shift/Ctrl+click, marquee or lasso that reaches any member picks the whole group, which is outlined by its bounds.
  Moving, nudging, turning, resizing, arranging and the properties panel act on every member, as on several selected
  objects; a group has no angle of its own, so its box is always upright. The buttons are greyed out when they can't act.
  Delete, Cut and the eraser remove a whole group: the eraser touching any member erases everything in its outermost
  group. Duplicate, Copy and Paste, and Ctrl+drag make a new group, with new members, for every group they copy. A
  double-click on a text or note inside a group edits its words.
- **Align**: the Align menu in the actions panel lines the selection up by its left, centre, right, top, middle or bottom,
  by bounds (a turned object by its upright box as drawn, a line by its painted edge, a group by the box around all its
  members). With several objects or groups selected, every one but the reference moves to line up with the reference,
  which stays where it is; with one selected, it lines up with the box around everything else on the board, leaving out
  the lines attached to it. An attached line, or a group made only of attached lines, is not counted among the selected:
  it follows its objects instead. A group moves as a whole, its members all by the same amount. The menu is greyed out when there is nothing to line up with. Snap
  doesn't apply. Each align is one undo step, and is refused with a warning if anything would go past the workspace edge.
  With several selected, the reference is outlined solid and heavier than the others: an object by its own outline, a
  group by the box around its members.
- **Distribute**: the Distribute menu in the actions panel, horizontally or vertically, makes the gaps between the bounds
  of three or more selected objects or groups, counted as for Align, equal; a group counts as one and moves as a whole. The two ends stay:
  across, the one reaching furthest left and, of the others, the one reaching furthest right; down, top and bottom in the
  same way (a tie goes to the backmost for the first end and to the frontmost for the last). The rest keep the order of
  the middles of their bounds and move only along that direction. When they don't fit, neighbours overlap by equal
  amounts, without a warning. The pick order makes no difference and the stacking order doesn't change. Snap doesn't
  apply. Each distribute is one undo step, and is refused with a warning if anything would go past the workspace edge.
  The menu is greyed out with fewer than three of them.
- **Arrange**: bring to front, bring forward one step, send backward one step, send to back.
- **Copy by dragging**: Ctrl+drag on an object copies the selection, adding the object first if it isn't selected. The
  copies follow the pointer, snapped and stopped at the workspace edge as a move is, and the originals stay. On release
  the copies go in front and are selected, as one undo step; a full board refuses them with its notice. Whether a drag
  copies is decided at the press. A Ctrl+click that doesn't move copies nothing.
- **Duplicate** (Ctrl+D) and in-app **copy/paste**: copies are offset by 24 units each time. Ctrl+C puts a marker string
  on the system clipboard so Ctrl+V can tell in-app objects from outside content.
- **Delete**, **select all**, and **Escape** to clear the selection.
- **Pick order**: the selection keeps the order its objects were picked in. A marquee, lasso or select all picks
  backmost first, after what was already selected when Shift or Ctrl adds, and Shift+click and Ctrl+click add to the
  end. Shift+click or Ctrl+click on a selected object takes it out; a drag that starts with Shift or Ctrl held still
  moves the selection and takes nothing out. The first object is the **reference**; when it leaves the selection, the
  next one becomes the reference. An attached line, or a group made only of
  attached lines, is passed over, as Align does not count it.

### 2.4 Properties (bottom panel)

The bottom panel shows only the sections that apply to the current tool or selection. The selection counts while Select or
Lasso is the tool, so both show and change it in the same way:

| Section | Shown for | Effect |
|---|---|---|
| Colour (9 swatches) | ink tools, shape, text, or a selection that has a colour | Sets the ink colour (shared by pen, pencil, shape and text) or the highlighter's own colour. With Select or Lasso, it recolours the selection; notes and pictures are skipped. |
| Note colour (6 swatches) | Note tool, or a selection that includes a note | Sets the new-note colour, or recolours the selected notes. |
| Size slider (1–40) | ink, shape, text, or a sizable selection | Line width (times the tool's multiplier). For text, the font size is `8 + 2.5 × value`; for a note, `10 + 2 × value`. Dragging it on a selection is one undo step. |
| Fill | shape tool, or a selection that includes a shape that can be filled, which a multi-line cannot | Sets fill for new shapes, or for the selected shapes. |
| Text (B, I, U, align ×3) | Text or Note tool, a text being edited, or a selected text or note | Applies to the text being edited, else to every selected text and note. With the Text or Note tool it also becomes the style for new text. Ctrl+B, Ctrl+I and Ctrl+U work too. |

The right-hand **actions panel** shows only when something is selected. It has Duplicate, the four arrange buttons,
Turn left, Turn right, Group, Ungroup, the Align and Distribute menus and Delete.

### 2.5 Text editing

- **How editing starts**:
  - double-click with Select;
  - F2 with exactly one text or note selected;
  - a click with the Text or Note tool on an existing text or note (only if it is the top-most object there);
  - placing a new one.
- **The edit box** is a XAML `TextBox` laid over the canvas at the object's place, zoom and angle. While it's open, the
  object itself isn't drawn. The box shows bold, italic and alignment but **can't show underline**.
- **Outlines during an edit**: the text or note being edited has no selection outline, as the edit box frames it. Other
  selected objects keep theirs. A selected group that holds it is outlined around its other members and the words as typed
  so far.
- **Committing**: Escape, clicking elsewhere, switching tool, or any file action commits the edit as one undo step.
  - An empty new text is discarded; emptying an existing text deletes it.
  - A note is kept even when empty.
  - A style change with no typing still counts as a change.
- **Focus grace**: for 400 ms after an edit starts, losing focus re-focuses the box instead of committing. This works
  around the canvas taking focus back on the click that started the edit.

### 2.6 Pictures

- **Ways in**: the Image tool's file picker, dropping files on the canvas, and Ctrl+V with a bitmap or picture files.
- **Accepted files**: png, jpg, jpeg, bmp, gif, tif, tiff and webp.
- **On adding a picture**:
  - It is decoded with Win2D. If its longer side is over 2,400 px, it is shrunk and re-encoded as PNG.
  - It is placed at no more than 500 units on its longer side, centred on the target point. With snap on, its top-left
    is put on the grid. It is kept inside the workspace.
  - The new picture is selected and the tool switches to Select.
- **Duplicates**: identical bytes share one stored asset.
- **Removed pictures** are kept in memory so undo can bring them back. When a new picture needs the room, they are
  released, along with the history steps that showed them.

### 2.7 Clipboard

- **Ctrl+C / Ctrl+X / Ctrl+V** copy, cut and paste objects inside the app.
- **Ctrl+V** with outside content pastes:
  - a bitmap, as a picture;
  - picture files, as pictures;
  - plain text, as a new text at the view centre, made as the Text tool makes it: the size slider's text size, the
    style for new text and the ink colour. Its top-left snaps to the grid when snap is on.
- **Ctrl+Shift+C** (and a toolbar button) copies **as a picture**: the selection, or the whole board if nothing is
  selected.
  - The picture is a PNG with a 40-unit margin, drawn at 2× when that fits, at most 4,000 px on a side.
  - It is flushed to the clipboard, so it survives the app closing.

### 2.8 View and look

- **Mouse wheel** zooms around the pointer. Shift+wheel scrolls sideways, Alt+wheel scrolls up and down, and the
  horizontal wheel scrolls sideways.
- **Touch**: a two-finger pinch zooms and pans.
- **Zoom range** is 0.5% to 2,000%.
  - Toolbar: zoom out, zoom in, a percentage label (click to reset to 100%; Ctrl+0 does the same), and fit (fits all
    content with an 80 px margin, at most 400%).
- **Background**: dots, grid, lines or none, every 40 units (the snap grid). The pattern thins out by doubling when
  zoomed out.
- **Dark board**:
  - The board turns dark grey and the whole UI theme goes dark.
  - The default near-black ink is *drawn* near-white; the stored colour doesn't change.
- **Level of detail**:
  - Strokes under 0.4 px on screen aren't drawn, under 2.5 px they are a dot, and under 14 px two segments.
  - Crowded views (over 1,500 strokes in view) are drawn coarser while the view moves; over 6,000 they are always
    somewhat coarse. A full-detail redraw follows about 310 ms after the view stops.
- **Status line**: shows messages such as "Opened …", each until the next one replaces it.
- **Notice banner** (`InfoBar`) for refusals, such as a full board or the workspace edge. It closes after 8 s.

### 2.9 Ruler

A drawing aid, toggled by R or a toolbar button. It is never saved or exported.

- It is a 900×68-unit translucent bar with ticks every 10 units, taller every 50, and numbered every 100. It first
  appears at the view centre.
- **Interaction**:
  - drag its body to move it;
  - drag the round handle at its right end to turn it (Shift snaps to 15°);
  - start an ink stroke within the edge strip (10 px inside to 18 px outside a long edge) to get a straight line along
    that edge, limited to the ruler's length.
- A tap on the ruler that never moves is discarded.
- **Priority**: the ruler gets the first claim on any press, except while panning or erasing.

### 2.10 Snap to grid

Toggled by G or a toolbar button, and **saved with the board**.

- **What snaps**:
  - both ends of a shape while it is drawn (Shift's square or 15° constraint applies after snapping), and each node of
    a multi-line drawn click by click, except an end of a line or arrow that is on an anchor, which wins over the grid;
  - the top-left of a new text;
  - the corner of a new note;
  - the top-left of a placed picture;
  - moves, by the selection's frame edges (excluding line width);
  - a dragged end of a line or arrow (Shift's 15° constraint applies after snapping);
  - resizes, by the dragged handle: a corner both ways, a side across only, and never onto its own opposite shape handle.
- **What doesn't snap**: ink, the ruler, the eraser, the lasso, the marquee, turning, and resizing a turned object.

### 2.11 Files and sessions

- **New** (Ctrl+N), **Open** (Ctrl+O), **Save** (Ctrl+S) and **Save as** (Ctrl+Shift+S).
  - If the board has unsaved changes, New and Open ask "Discard and …" first.
  - The pickers start next to the current file, else in `Documents\My Whiteboards` (created on first save). The picture
    picker starts in the Pictures library.
- **Export PNG**: the whole board, at most 8,000 px on a side. It uses the same renderer as copy-as-picture.
- **Opening**:
  - Files over 400 MB, or over any board limit, are refused with an explanation.
  - Damaged objects are skipped and counted ("N damaged object(s) … were left out").
  - A board saved by a newer version of the app opens with a warning that saving it may lose content (section 4). So
    does a restored autosave from a newer version.
  - Reading and parsing run on a worker thread.
- **Saving** is atomic: it writes to `<file>.saving`, flushes to disk with write-through, then renames over the target.
  It runs on a worker thread from an immutable snapshot.
- **Autosave**:
  - Written 900 ms after the last change, including view, look and snap changes, on a serial background chain.
  - Saved to `%LOCALAPPDATA%\LocalWhiteboard\autosave.localwhiteboard`, or to the folder in `LOCAL_WHITEBOARD_DATA`.
  - It also records `sourceFile` and `unsaved`, so the next launch reopens the same file with the right dirty state.
  - A final autosave runs on close. It waits in line behind any write already running, so the two never collide. One
    not written within 10 s, or that fails, is reported in a message box.
- **Startup**:
  - A board file named on the command line opens it, after backing up the current autosave to
    `autosave-previous.localwhiteboard`.
  - Otherwise the last autosave is restored, if it has any objects or is from a newer version.
- **Close**: with unsaved work (dirty and not empty), it asks Save / Don't save / Cancel.
  - "Don't save" deletes the autosave and stops any further autosaving.
  - A cancelled Save As keeps the window open.
- **Title**: `• <name> — Local Whiteboard`. The dot means unsaved; the name is "Untitled" when there is no file.
- **Single instance per data folder**:
  - A named mutex marks the first copy, and a named pipe carries messages to it.
  - A second launch forwards its file path (or nothing) to the first copy and exits. The first copy restores and
    activates its window and opens the file.
  - Copies with different data folders are separate.
- **Shell identity**: the AppUserModelID is `jayftee.LocalWhiteboard`. When started through the launcher, the window's
  relaunch command points at the launcher exe, so a taskbar pin survives updates.

### 2.12 Board limits

| Limit | Value |
|---|---|
| Workspace | −50,000 … +50,000 on both axes |
| Pieces on the board | 50,000 |
| Pen points over all strokes | 4,000,000 |
| Points in one stroke | 50,000 |
| Nodes between a multi-line's ends | 100; a file with more opens as it is, and no more can be added |
| Pictures in total (on the board) | 128 MB encoded |
| One picture | 32 MB encoded |
| Largest file Open will read | 400 MB |
| Undo history | 200 steps |

A commit that would grow the board past a limit is refused with a message. Removing things is always allowed.

### 2.13 About box

F1 or a toolbar button opens it. It shows the icon, "Local Whiteboard", "Built by jayftee", a link to
`https://github.com/jayftee`, the version and build date, and a line saying boards stay on this computer. F1 works even
while typing.

### 2.14 Keyboard shortcuts

| Keys | Action | | Keys | Action |
|---|---|---|---|---|
| Ctrl+Z / Ctrl+Shift+Z, Ctrl+Y | Undo / Redo | | V Q H P N L E S T M I | Tools (see 2.1) |
| Ctrl+A | Select all (switches to Select) | | R | Ruler on/off |
| Ctrl+C / Ctrl+X / Ctrl+V | Copy / Cut / Paste | | G | Snap to grid on/off |
| Ctrl+Shift+C | Copy as picture | | Space (held) | Pan |
| Ctrl+D | Duplicate | | Delete, Backspace | Delete selection (Backspace takes back a node while a multi-line is being drawn) |
| Ctrl+B / I / U | Bold / Italic / Underline | | Escape (also with Ctrl) | Drop a multi-line being drawn; cancel a move, copy, resize, turn, marquee or lasso in progress, and clear selection; in the editor, commit and then clear the selection |
| Ctrl+S / Ctrl+Shift+S | Save / Save as | | F2 | Edit the selected text or note |
| Ctrl+O / Ctrl+N | Open / New | | Arrows (+Shift) | Nudge 1 (10) units |
| Ctrl+0 | Zoom to 100% | | `]` / `[` | Bring to front / Send to back |
| Ctrl+] / Ctrl+[ | Forward / Backward one step | | F1 | About (works everywhere) |
| Ctrl+Left / Ctrl+Right | Rotate a quarter turn left / right | | Ctrl+Shift+Left / Right | Rotate 15° left / right |
| Ctrl+Up | Set angle to 0° (a line or arrow among several points right; nothing for one alone, or for a multi-line) | | Ctrl+Down | Nothing |
| Shift+click, Ctrl+click | Add an object to the selection, or take it out | | Ctrl+drag | Copy the selection |
| Alt+click | Add a node to a multi-line selected alone | | Ctrl+Alt+click | Remove a node of a multi-line selected alone |
| Ctrl+Shift+G | Group | | Ctrl+Shift+U | Ungroup |
| Enter | Finish a multi-line being drawn | | | |

Shortcuts are ignored while a `Slider` or `TextBox` has focus, except F1 and Ctrl+B/I/U inside the editor.

## 3. Document model and invariants

- **`Board`** holds the undo history as a list of **snapshots**, each an immutable `IReadOnlyList<BoardObject>`.
  - Undo and redo move an index. A commit truncates the redo tail and appends.
  - The history holds at most 200 steps; the oldest is dropped.
  - Each snapshot carries a cached `BoardUsage` (object count, point count and nodes past the limit) for the limit checks.
- **Coalescing**: commits with the same key replace the current step instead of adding one. The keys in use are
  `"width"` (slider drag) and `"nudge"` (arrow keys). Undo and redo break a run.
- **Drags edit a working copy**: move, resize, turn and erase work on a private list that is shown while dragging and
  committed once on release, as one undo step.
- **Events**: `Changed` (after a commit, undo, redo, reset or picture release) and `LimitReached(message)`.
- **Assets**: a dictionary from SHA-256 hex to bytes. Only assets referenced by the current snapshot count toward the
  128 MB limit. Saving writes only the assets in use.
- **Ids are kept when a file is opened**, because groups name their members by id. An object whose id is missing,
  unreadable or already taken by an earlier object gets a new one.
- **Groups** are kept in each snapshot beside the objects, so undo and redo restore them. A group names its members
  (objects or groups) by id; it has no geometry, angle or place in the stacking order of its own (ADR 0011).
- **Coordinates** are 32-bit floats in world units. The view transform is `screen = world × scale + (tx, ty)`.

## 4. File format (`.localwhiteboard`)

UTF-8 JSON, indented with 4 spaces, with accents left unescaped. It is written as a stream (flushed every 64 KB) and read one
object at a time, so huge boards don't need a full DOM. Each pen point is written as `[x, y, p]` on its own line.

```jsonc
{
  "format": "local-whiteboard",          // required: anything else is refused
  "version": 1,                          // 2 when the board has a multi-line or an attached end; the file's layout, not the app's version; see "Newer versions" below
  "appUrl": "https://github.com/jayftee/LocalWhiteboard",  // where to get the app; written, never read
  "objs": [
    { "id": "…", "type": "stroke", "tool": "pen|pencil|highlighter", "color": "#rrggbb", "width": 4, "alpha": 1,
      "pressure": false, "angle": 30, "pts": [[x, y, p], …] },
    { "id": "…", "type": "shape", "kind": "rect|ellipse|triangle|diamond|line|arrow",
      "x1": 0, "y1": 0, "x2": 0, "y2": 0, "color": "#rrggbb", "width": 4, "fill": false, "angle": 0 },
    { "id": "…", "type": "shape", "kind": "multiline|multiarrow",
      "x1": 0, "y1": 0, "x2": 0, "y2": 0, "color": "#rrggbb", "width": 4, "fill": false,
      "from": { "id": "<object id>", "at": "top|right|bottom|left" }, "to": { "id": "…", "at": "…" },
      "pts": [[x, y], …] },
    { "id": "…", "type": "text", "x": 0, "y": 0, "text": "…", "size": 18, "color": "#rrggbb",
      "w": 300, "bold": true, "italic": true, "underline": true, "align": "center|right", "angle": 0 },
    { "id": "…", "type": "note", "x": 0, "y": 0, "w": 180, "h": 180, "color": "#rrggbb", "text": "…", "size": 18,
      "bold": true, "align": "right", "angle": 0 },
    { "id": "…", "type": "image", "aid": "<sha256 hex>", "x": 0, "y": 0, "w": 100, "h": 100, "angle": 0 }
  ],
  "groups": [                           // only when the board has groups
    { "id": "…", "members": ["<object or group id>", …] }
  ],
  "assets": { "<sha256 hex>": "data:image/png;base64,…" },
  "view": { "tx": 0, "ty": 0, "s": 1 },  // s is clamped to 0.05…20 on read
  "bg": "dots|grid|lines|none",
  "dark": false,
  "snap": true,                          // only when on
  "sourceFile": "C:\\…",                 // autosave only
  "unsaved": true,                       // autosave only
  "newerVersion": true                   // autosave only, and only when on; see "Newer versions" below
}
```

Optional keys are written only when they differ from the default:

| Key | Written when |
|---|---|
| `angle` | not 0 (degrees, rounded to 4 decimals) |
| `w` on text | the text is wrapped |
| `bold`, `italic`, `underline` | true |
| `align` | not left |
| `snap` | on |
| `pts` on a multi-line | it has nodes between its two ends |
| `from`, `to` on a line, arrow or multi-line | that end is attached |

Reading is lenient:

- unknown keys are skipped;
- a missing or unreadable optional value takes its default;
- NaN and infinity are written as 0;
- colours accept `#rgb`;
- an object that fails to parse is skipped and counted;
- an attachment that is damaged, or names an object that isn't on the board or has no anchors, is dropped, and the line
  is kept with that end free;
- in `groups`, a member that isn't on the board, or is already a member of an earlier group, is dropped, and a group
  left with fewer than two members, or inside itself, is dropped and counted as a skipped object is; so is a group whose
  entry is damaged, whose id is an object's, or whose id an earlier group already has. A group that is dropped claims no
  members, so a later group can still have them.

**Multi-lines.** `x1`, `y1`, `x2`, `y2` are the two ends and `pts` the nodes between them, all board positions, so there
is no `angle`. A multi-line whose `pts` are damaged is skipped and counted. Only a board with a multi-line or an attached
end is written as version 2; others stay version 1. Releases up to 1.2.0 leave multi-lines out, counting them as damaged,
and forget attachments, without a warning about the version, so saving there loses both.

**Newer versions.** The app understands version 2. A file whose `version` is a higher number opens with the same lenient
reading, and with a warning that saving it may lose content; without a `version`, or with one that is not a number, there
is no warning. Until the board is saved, the autosave of such a board keeps `newerVersion`, so it is warned about again
when it is restored.

The MIME type in a data URL is sniffed from magic bytes (JPEG, GIF, BMP, else PNG). It is ignored on read.

## 5. Build, packaging and launcher

- **Plain build**: `dotnet build src\LocalWhiteboard.App -c Release -p:Platform=x64`.
- **Single-file build**: `tools\build-single-exe.ps1` does four steps:
  1. Publish the app self-contained as a folder.
  2. Zip it and take an id from the zip's SHA-256.
  3. Build the **launcher** (`src\LocalWhiteboard.Launcher`) with the zip embedded, as native AOT, falling back to a
     trimmed self-contained single file.
  4. Copy the result to `artifacts\single-exe\LocalWhiteboard.exe`.
- **Portable build**: `tools\build-portable.ps1` publishes the app framework-dependent and zips it, for machines that
  have the .NET 10 runtime. It runs from its folder, without the launcher, so it registers no file type.
- **What the launcher does**: unpacks to `%LOCALAPPDATA%\LocalWhiteboard\app\<id>\` on first run, sets
  `LOCAL_WHITEBOARD_LAUNCHER`, and starts the app. It also registers the `.localwhiteboard` file type per user (ProgId
  `LocalWhiteboard.Board`, under HKCU), on each run and with `--register`; `--unregister` removes it. After starting
  the app, it deletes the unpacked folders of other builds, except any that a running copy was started from.
- **Icon**: `tools\make-icon.ps1` generates the app's icon files.
- **Environment switches**:
  - `LOCAL_WHITEBOARD_DATA` sets the data folder and single-instance scope (always set it for test copies);
  - `LOCAL_WHITEBOARD_DIAG=1` adds the debug and trace lines to the log, `diagnostics.txt` in the data folder, which
    always holds warnings and errors (ADR 0010). Every failure the app or the launcher carries on from is logged as a
    warning, and the launcher adds its own steps;
  - `LOCAL_WHITEBOARD_LAUNCHER` is set by the launcher.

## 6. Known limitations

1. **The lasso and marquee select by upright bounds**, so a turned object is a little easier to catch than it looks. A
   multi-line is the exception: its path is what counts.
2. **The underline isn't visible while editing**, a limitation of `TextBox`; `RichEditBox` would show it.

## 7. Backlog (not built)

- Remember window size and position, the last tool, the colours and the size. A custom colour picker.
- Ink-to-shape, templates, several boards, one window per board with its own autosave.
- A cap or least-recently-used eviction for the stroke geometry cache (a large part of the ~1 GB at the board limit).
- A progress indicator when opening big boards; show decimals below 1% zoom.
- Code signing, if the exe is shared (it triggers SmartScreen today).
