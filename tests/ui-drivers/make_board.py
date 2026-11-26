import os, base64, json, struct, sys, zlib

out = sys.argv[1]
os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)


def png(w, h):
    """A small picture whose orientation is obvious: a red square top-left, blue bottom-right, a gradient between."""
    rows = []
    for y in range(h):
        row = bytearray([0])
        for x in range(w):
            if x < 12 and y < 12:
                px = (220, 30, 30)
            elif x >= w - 12 and y >= h - 12:
                px = (30, 60, 220)
            else:
                px = (int(255 * x / w), int(200 * y / h), 120)
            row += bytes(px)
        rows.append(bytes(row))
    raw = b"".join(rows)

    def chunk(kind, data):
        body = kind + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw)) + chunk(b"IEND", b"")


objs = []
BLACK, RED, GREEN, BLUE = "#1b1b1b", "#e03131", "#2f9e44", "#1971c2"


def shape(kind, x1, y1, x2, y2, color, fill=False, angle=0):
    o = {"type": "shape", "kind": kind, "x1": x1, "y1": y1, "x2": x2, "y2": y2, "color": color, "width": 4, "fill": fill}
    if angle:
        o["angle"] = angle
    objs.append(o)


def label(text, x, y):
    objs.append({"type": "text", "x": x, "y": y, "text": text, "size": 16, "color": "#666666"})


# columns at x = 0, 220, 440, 660 : angle 0, 30, 90, -45.   rows 0..3
angles = [0, 30, 90, -45]
label("angle", -90, 0)
for i, a in enumerate(angles):
    label(str(a), i * 220 + 20, -40)

row = 0
label("rect", -90, row * 170 + 30)
for i, a in enumerate(angles):
    shape("rect", i * 220, row * 170, i * 220 + 120, row * 170 + 70, RED, True, a)

row = 1
label("ellipse", -90, row * 170 + 30)
for i, a in enumerate(angles):
    shape("ellipse", i * 220, row * 170, i * 220 + 120, row * 170 + 70, GREEN, True, a)

row = 2
label("triangle", -90, row * 170 + 30)
for i, a in enumerate(angles):
    shape("triangle", i * 220, row * 170, i * 220 + 120, row * 170 + 70, BLUE, False, a)

row = 3
label("arrow", -90, row * 170 + 30)
for i, a in enumerate(angles):
    shape("arrow", i * 220, row * 170 + 35, i * 220 + 120, row * 170 + 35, BLACK, False, a)

row = 4
label("line", -90, row * 170 + 30)
for i, a in enumerate(angles):
    shape("line", i * 220, row * 170 + 35, i * 220 + 120, row * 170 + 35, BLACK, False, a)

row = 5
label("note", -90, row * 170 + 30)
for i, a in enumerate(angles):
    n = {"type": "note", "x": i * 220, "y": row * 170, "w": 130, "h": 80, "color": "#ffe066", "text": "Hello there", "size": 18}
    if a:
        n["angle"] = a
    objs.append(n)

row = 6
label("picture", -90, row * 170 + 30)
for i, a in enumerate(angles):
    im = {"type": "image", "aid": "img1", "x": i * 220, "y": row * 170, "w": 128, "h": 80}
    if a:
        im["angle"] = a
    objs.append(im)

row = 7
label("stroke", -90, row * 170 + 30)
zig = [[0, 40, 0.5], [30, 0, 0.5], [60, 60, 0.5], [90, 10, 0.5], [120, 50, 0.5]]
for i, a in enumerate(angles):
    pts = [[x + i * 220, y + row * 170, p] for x, y, p in zig]
    s = {"type": "stroke", "tool": "pen", "color": RED, "width": 5, "alpha": 1, "pressure": False, "pts": pts}
    if a:
        s["angle"] = a
    objs.append(s)

board = {
    "format": "local-whiteboard", "version": 1, "objs": objs,
    "assets": {"img1": "data:image/png;base64," + base64.b64encode(png(128, 80)).decode()},
    "view": {"tx": 150, "ty": 70, "s": 0.62}, "bg": "dots", "dark": False,
}
with open(out, "w", encoding="utf-8") as f:
    json.dump(board, f, indent=1)
print("wrote", out, len(objs), "objects")
