import json, os, sys

# A board for the text formatting checks: a magenta note at the board origin (the scripts find it to know where the board is on
# screen), a three-line text, a note with some words, and a short plain text.
out = sys.argv[1]
os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
objs = [
    {"type": "note", "x": 0, "y": 0, "w": 40, "h": 40, "color": "#ff00ff", "text": "", "size": 18},
    {"type": "text", "x": 100, "y": 100, "text": "First line\nSecond longer line\nThird", "size": 22, "color": "#1b1b1b"},
    {"type": "note", "x": 100, "y": 300, "w": 260, "h": 130, "color": "#ffe066", "text": "A note with some words in it that wrap", "size": 20},
    {"type": "text", "x": 500, "y": 100, "text": "Plain", "size": 22, "color": "#1b1b1b"},
]
board = {"format": "local-whiteboard", "version": 1, "objs": objs, "assets": {},
         "view": {"tx": 120, "ty": 150, "s": 1.0}, "bg": "dots", "dark": False}
json.dump(board, open(out, "w", encoding="utf-8"), indent=1)
print("wrote", out)
