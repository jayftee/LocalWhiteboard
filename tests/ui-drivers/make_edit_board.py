import os, json, sys

# A board for checking the edit box on turned objects: a magenta note at the board origin (the script finds it to know
# where the board is on screen), a note turned 20 degrees, and a text turned -30 degrees.
out = sys.argv[1]
os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
objs = [
    {"type": "note", "x": 0, "y": 0, "w": 40, "h": 40, "color": "#ff00ff", "text": "", "size": 18},
    {"type": "note", "x": 100, "y": 100, "w": 220, "h": 120, "color": "#ffe066", "text": "hello", "size": 20, "angle": 20},
    {"type": "text", "x": 100, "y": 330, "text": "turned text", "size": 26, "color": "#1b1b1b", "angle": -30},
    {"type": "text", "x": 420, "y": 330, "text": "upright text", "size": 26, "color": "#1b1b1b"},
]
board = {"format": "local-whiteboard", "version": 1, "objs": objs, "assets": {},
         "view": {"tx": 120, "ty": 150, "s": 1.0}, "bg": "dots", "dark": False}
json.dump(board, open(out, "w", encoding="utf-8"), indent=1)
print("wrote", out)
