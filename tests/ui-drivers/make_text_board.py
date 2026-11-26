import json, os, sys

# A board for the text and line handles: a magenta note at the board origin (the scripts find it to know where the board is on
# screen), one long line of text, a horizontal line and a vertical line.
out = sys.argv[1]
os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
objs = [
    {"type": "note", "x": 0, "y": 0, "w": 40, "h": 40, "color": "#ff00ff", "text": "", "size": 18},
    {"type": "text", "x": 100, "y": 100, "text": "The quick brown fox jumps over the lazy dog and keeps on running", "size": 22, "color": "#1b1b1b"},
    {"type": "shape", "kind": "line", "x1": 100, "y1": 500, "x2": 400, "y2": 500, "color": "#1971c2", "width": 4, "fill": False},
    {"type": "shape", "kind": "line", "x1": 600, "y1": 300, "x2": 600, "y2": 500, "color": "#2f9e44", "width": 4, "fill": False},
]
board = {"format": "local-whiteboard", "version": 1, "objs": objs, "assets": {},
         "view": {"tx": 120, "ty": 150, "s": 1.0}, "bg": "dots", "dark": False}
json.dump(board, open(out, "w", encoding="utf-8"), indent=1)
print("wrote", out)
