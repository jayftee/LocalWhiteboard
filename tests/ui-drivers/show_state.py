import json, math, os, sys

# The snapshots are read from out\ next to this script, or from the folder given with --out=<folder>.
S = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
names = sys.argv[1:]
if names and names[0].startswith("--out="):
    S, names = names[0][len("--out="):], names[1:]


def rot(x, y, cx, cy, a):
    dx, dy = x - cx, y - cy
    return (cx + dx * math.cos(a) - dy * math.sin(a), cy + dx * math.sin(a) + dy * math.cos(a))


for name in names:
    d = json.load(open(f"{S}\\{name}.json", encoding="utf-8"))
    print(f"--- {name}  ({len(d['objs'])} objects)")
    for o in d["objs"]:
        t = o["type"]
        ang = o.get("angle", 0)
        if t == "shape":
            cx, cy = (o["x1"] + o["x2"]) / 2, (o["y1"] + o["y2"]) / 2
            a = math.radians(ang)
            tl = rot(min(o["x1"], o["x2"]), min(o["y1"], o["y2"]), cx, cy, a)
            br = rot(max(o["x1"], o["x2"]), max(o["y1"], o["y2"]), cx, cy, a)
            w, h = abs(o["x2"] - o["x1"]), abs(o["y2"] - o["y1"])
            print(f"  {o['kind']:8} angle {ang:9.4f}  frame {w:7.2f} x {h:7.2f}  centre ({cx:7.2f},{cy:7.2f})  top-left on board ({tl[0]:7.2f},{tl[1]:7.2f})  bottom-right ({br[0]:7.2f},{br[1]:7.2f})")
        elif t == "note":
            print(f"  note     angle {ang:9.4f}  at ({o['x']},{o['y']}) {o['w']}x{o['h']}")
        elif t == "text":
            print(f"  text     angle {ang:9.4f}  at ({o['x']:.2f},{o['y']:.2f})  '{o['text']}'")
