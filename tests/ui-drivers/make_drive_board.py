import os, json, sys

out = sys.argv[1]
os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
objs = [
    # a magenta note at the board origin: the one pixel colour that tells the script where the board is on screen
    {"type": "note", "x": 0, "y": 0, "w": 40, "h": 40, "color": "#ff00ff", "text": "", "size": 18},
    {"type": "shape", "kind": "rect", "x1": 100, "y1": 100, "x2": 300, "y2": 200, "color": "#e03131", "width": 4, "fill": True},
    {"type": "shape", "kind": "ellipse", "x1": 450, "y1": 100, "x2": 600, "y2": 180, "color": "#2f9e44", "width": 4, "fill": True},
    {"type": "text", "x": 100, "y": 300, "text": "plain text", "size": 22, "color": "#1b1b1b"},
]
board = {"format": "local-whiteboard", "version": 1, "objs": objs, "assets": {},
         "view": {"tx": 120, "ty": 150, "s": 1.0}, "bg": "dots", "dark": False}
json.dump(board, open(out, "w", encoding="utf-8"), indent=1)
print("wrote", out)
