# Local Whiteboard

An offline whiteboard: people draw, write, stick notes and place pictures on one large board, and keep it as a file on
their own computer.

## The board

**Board**:
The whole document a person works on: its objects, and the settings saved with them (background, dark board, snap, and the
view it was left at). One board is one file.
_Avoid_: Canvas, document, page

**Workspace**:
The bounded square of the board where objects may exist; nothing can be drawn, moved or pasted beyond its edge.
_Avoid_: World, infinite canvas

**Object**:
One thing on the board: a stroke, a shape, a line, a multi-line, a text, a note or a picture. Each keeps its identity through every
change made to it.
_Avoid_: Piece, item, element

**Snapshot**:
The complete list of objects, and the groups joining them, at one moment. The history is a sequence of snapshots, and undo and redo step between them.
_Avoid_: State, version

**Coalescing**:
Folding a run of small changes of the same kind (dragging the size slider, nudging with the arrow keys) into the step
already at the top of the history, so one undo reverts the whole run.
_Avoid_: Merging, batching

**Limit**:
A maximum the board refuses to grow past: how many objects, how many pen points, how many nodes on one multi-line, how
much picture data. Removing things is always allowed.
_Avoid_: Quota, cap

**Autosave**:
The copy of the board that is kept for the person, without being asked, a moment after every change, so it can be restored
at the next launch.
_Avoid_: Backup, recovery file

**Previous autosave**:
The one copy of the last session's autosave, taken before a file opened at startup replaces the autosave, so the board
that was there is not lost.
_Avoid_: Backup (for the autosave itself)

## Objects

**Stroke**:
Freehand ink drawn with the pen, pencil or highlighter: a line through the points the pointer passed.
_Avoid_: Path, scribble, drawing

**Shape**:
A rectangle, ellipse, triangle or diamond, defined by two opposite corners.
_Avoid_: Figure, primitive

**Line**:
A straight segment between two ends. An arrow is a line with a head at its second end. A line is not a shape, though the
Shape tool draws both.
_Avoid_: Segment, linear shape

**Multi-line**:
A path of one or more straight segments, at any angle, from its first end to its second through the nodes between. A
multi-arrow is a multi-line with a head at its second end, and what is said of multi-lines holds for it. A multi-line is
neither a line nor a shape, though the Shape tool draws all three.
_Avoid_: Polyline, connector

**Node**:
A place where two segments of a multi-line meet, or one of its two ends.
_Avoid_: Vertex, point, waypoint

**Text**:
Free-standing words on the board with no box drawn around them, either one unwrapped block or wrapped at a wrap width.
_Avoid_: Label, text box, caption

**Note**:
A coloured rectangle with words written inside it, clipped to its edges.
_Avoid_: Sticky, sticky note, post-it, card

**Picture**:
A screenshot, photo or other raster graphic placed on the board.
_Avoid_: Image, bitmap

**Group**:
Several objects or groups, or a mix of both, joined so they are picked and acted on as one. A group holds at least two
members, and a group can be a member of another group. Its members are fixed: to change them, ungroup and group again.
_Avoid_: Cluster, set, several selected objects

**Asset**:
The stored bytes of a picture, shared by every picture object that shows the same bytes.
_Avoid_: Blob, attachment, resource

**Wrap width**:
The width a text flows within, onto as many lines as it needs; a text without one is a single unwrapped block.
_Avoid_: Text width, column width

**Style**:
How the whole of a text or note is set: bold, italic, underline, and alignment.
_Avoid_: Format, formatting, font

## Geometry

**Frame**:
The smallest upright box around an object's geometry, before any rotation and without the width of its line.
_Avoid_: Box, rect, local bounds

**Angle**:
How far an object is rotated about the middle of its frame, clockwise on the screen.
_Avoid_: Heading, orientation

**Rotate**:
To change an object's angle, about the middle of its own frame or about a shared point.
_Avoid_: Turn, spin

**Reach**:
How far an object's drawing extends beyond its frame on every side: half its line width, plus an arrow's or multi-arrow's head.
_Avoid_: Padding, margin, inflation

**Bounds**:
The smallest upright box around an object as it appears on the board: its rotated frame, grown by its reach. A group's
bounds are the smallest upright box around the bounds of all its members.
_Avoid_: Bounding box, extent, MBR

**Snap**:
Putting what is placed, moved or resized on the board's grid: the grid the background pattern draws, which is still there
when no pattern is shown.
_Avoid_: Magnet

## Selecting and changing

**Selection**:
The objects and groups a person has picked to act on together, in the order they were picked. Everything a marquee,
lasso or select all picks at once comes in stacking order, backmost first.
_Avoid_: Highlight, focus

**Reference**:
The first object or group in the selection, which the others are aligned to. If it leaves the selection, the next one
becomes the reference. An attached line, or a group of nothing but attached lines, is never the reference.
_Avoid_: Anchor, primary, key object, first selected

**Selection box**:
The box drawn around the selection: an object's own rotated box when only one is selected, or the upright box around all
of them.
_Avoid_: Marquee (that is the box dragged out to select)

**Marquee**:
The box dragged out on empty board to select every object it touches.
_Avoid_: Rubber band, selection rectangle

**Lasso**:
A loop drawn freehand around objects to select them.
_Avoid_: Freeform selection

**Shape handle**:
A spot on the selection box that a drag acts on: one of the eight on its corners and the middles of its sides, which
resize, or the round one above it, which rotates. A line or arrow selected alone has instead one on each of its ends,
which moves that end, and a multi-line one on each of its nodes; neither has the round one.
_Avoid_: Grip, knob, control point

**Anchor**:
A spot on an object that the start or end of a line, arrow or multi-line snaps to and stays attached to: the middle of
each side of its frame, turned with the object, or for a triangle its top corner, the middle of each slanted side and the
middle of its base. Strokes, lines, arrows and groups have none. An end that is on one is attached; any other is free.
_Avoid_: Connection point, port, glue point

**Opposite shape handle**:
The point of the selection box that stays where it is while a shape handle is dragged: the opposite corner, or the middle
of the opposite side.
_Avoid_: Anchor, pivot, origin

**Pivot**:
The point a rotation goes around: the middle of the selection box, or of the object's own frame.
_Avoid_: Anchor, centre of rotation

**Nudge**:
Moving the selection a small, fixed distance with the arrow keys.
_Avoid_: Jog

**Align**:
Moving objects and groups so their left, centre, right, top, middle or bottom lines up, by their bounds. With several
selected, each lines up with the reference. With one selected, it lines up with the box around everything else on the
board but the lines attached to it. Attached lines are not moved, nor counted among the selected: they follow their
objects. Not to be confused with a text's alignment, which is part of its style.
_Avoid_: Snap, justify, line up

**Distribute**:
Moving objects and groups along one direction, horizontal or vertical, so the gaps between their bounds are equal. The
two at the ends stay where they are. It takes at least three, attached lines not counted.
_Avoid_: Space out, spread, align

## Working on the board

**Tool**:
What a press on the board does right now: select, lasso, pan, pen, pencil, highlighter, eraser, shape, text, note or
picture.
_Avoid_: Mode, brush

**Gesture**:
One press-drag-release on the board, from the moment it starts to the moment it is committed or cancelled. A multi-line
drawn click by click takes several, and is added to the board only when it is finished.
_Avoid_: Drag (on its own), interaction, operation

**Ruler**:
A straight bar laid over the board that strokes can be drawn along. It is not part of the board, is never saved, and never
appears in an export.
_Avoid_: Straightedge, guide

**View**:
Which part of the board the window shows, and how large: where it is panned to and how far it is zoomed.
_Avoid_: Camera, zoom level

**Pinch**:
Two fingers on a touch screen moving apart or together to zoom, and moving together to pan.
_Avoid_: Gesture (that is one press-drag-release), zoom gesture

**Level of detail**:
How finely the board is drawn: in full detail normally, with small strokes simplified when a crowded view is moving or a
very crowded one is shown, then in full detail again a moment after the view stops.
_Avoid_: LOD, quality

**Scene**:
Everything one frame of the canvas draws, taken from the editor at that moment: the view, the board look, the objects in
view and their level of detail, the object being made, the ruler, the selection and its handles, the lasso, the marquee
and the eraser ring. The renderer only reads it.
_Avoid_: Snapshot (that is the list of objects in the history), frame state

**Edit box**:
The text box laid over a text or note at its place, zoom and angle while its words are typed. The object itself is not
drawn while the box is open. A text is edited where it will be once committed, so a turned text keeps its top-left corner
as it grows, and the box turns about the middle of the words, which is where the text turns. Centred and right-aligned
words get a box that hugs them, so they sit where they will once the edit is over.
_Avoid_: Editor, text field

**Focus grace**:
The 400 ms after an edit starts during which the edit box losing focus is ignored and it takes focus back. The click that
started the edit hands focus back to the canvas when it is released, and that is not the person leaving the box.
_Avoid_: Debounce
