# The board in the README's screenshots: notes, a flowchart, a bar chart and some ink. Positions are written as pixels of a
# 1280 x 800 capture at 92% zoom (the window's content starts at 8, 31) and turned into board units here.
#   python make_demo_board.py <file> [--dark]     --dark: the dark board with a grid, at 80% zoom
import json, math, sys, zlib, struct, hashlib, base64

S = 0.92
def wx(x): return round((x - 8) / S, 1)
def wy(y): return round((y - 31) / S, 1)
def wl(v): return round(v / S, 1)

def chart():
    W, H = 600, 500
    k = W / 276
    px = bytearray(b'\xf8\xf9\xfa' * (W * H))
    def fill(x0, y0, x1, y1, c):
        x0, x1 = round((x0 - 183) * k), round((x1 - 183) * k)
        y0, y1 = round((y0 - 461) * k), round((y1 - 461) * k)
        for y in range(y0, y1):
            px[(y * W + x0) * 3:(y * W + x1) * 3] = bytes.fromhex(c) * (x1 - x0)
    for y in (485, 523, 561, 599, 638):
        fill(193, y, 450, y + 1, 'e3e6e9')
    for x, top, c in ((206, 634, '1971c2'), (244, 607, '1971c2'), (283, 584, '1971c2'), (321, 561, '1971c2'), (359, 515, '2f9e44'), (398, 477, '2f9e44')):
        fill(x, top, x + 26, 676, c)
    fill(193, 676, 450, 678, 'adb5bd')
    raw = b''.join(b'\0' + bytes(px[y * W * 3:(y + 1) * W * 3]) for y in range(H))
    def chunk(t, b): return struct.pack('>I', len(b)) + t + b + struct.pack('>I', zlib.crc32(t + b))
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', W, H, 8, 2, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b'')

def text(x, y, t, size, color, **more):
    return dict(type='text', x=wx(x), y=wy(y), text=t, size=size, color=color, **more)
def shape(kind, x1, y1, x2, y2, color, fill=False, width=3):
    return dict(type='shape', kind=kind, x1=wx(x1), y1=wy(y1), x2=wx(x2), y2=wy(y2), color=color, width=width, fill=fill)
def note(x, y, color, t):
    return dict(type='note', x=wx(x), y=wy(y), w=180, h=170, color=color, text=t, size=18)
def stroke(tool, color, width, pts, alpha=1):
    return dict(type='stroke', tool=tool, color=color, width=width, alpha=alpha, pressure=False, pts=[[wx(x), wy(y), 0.5] for x, y in pts])

png = chart()
aid = hashlib.sha256(png).hexdigest()
ring = [(831 + (108 + 4 * math.sin(a * 2.3)) * math.cos(a), 581 + (47 + 3 * math.cos(a * 1.7)) * math.sin(a)) for a in [i * 2 * math.pi / 60 - 2.4 for i in range(64)]]
wave = [(x, 229 + 3 * math.sin((x - 183) / 32)) for x in range(186, 590, 8)]
ink = '#1b1b1b'
objs = [
    stroke('highlighter', '#ffd43b', 10, wave, 0.35),
    text(182, 180, 'Product launch plan', 38, ink, bold=True),
    note(183, 268, '#fff1a8', 'Goals\n\n\u2022 Ship v1 by June\n\u2022 1,000 beta users\n\u2022 Works offline'),
    note(367, 268, '#ffc9de', 'Risks\n\n\u2022 Pen latency\n\u2022 Very big boards\n\u2022 Printing'),
    note(551, 268, '#c9f5c3', 'Ideas\n\n\u2022 Templates\n\u2022 Ink to shape\n\u2022 Laser pointer'),
    stroke('pen', '#2f9e44', 5, [(308, 380), (318, 392), (328, 403), (342, 377), (356, 351)]),
    shape('rect', 753, 268, 910, 332, '#1971c2', True),
    shape('diamond', 762, 383, 900, 483, '#f08c00', True),
    shape('ellipse', 753, 549, 910, 613, '#2f9e44', True),
    shape('arrow', 831, 332, 831, 383, ink),
    shape('arrow', 831, 483, 831, 549, ink),
    shape('line', 900, 433, 993, 433, ink),
    shape('line', 993, 433, 993, 300, ink),
    shape('arrow', 993, 300, 910, 300, ink),
    text(795, 288, 'Design', 24, '#1971c2', bold=True),
    text(797, 423, 'Review', 22, '#f08c00', bold=True),
    text(797, 569, 'Ship it', 24, '#2f9e44', bold=True),
    text(908, 406, 'changes', 18, '#555555', italic=True),
    stroke('pen', '#e03131', 4, ring),
    dict(type='image', aid=aid, x=wx(183), y=wy(461), w=300, h=250),
    text(181, 697, 'Beta sign-ups per week', 18, '#555555', italic=True),
    dict(type='note', x=round(wx(611) - 85, 1), y=round(wy(548.5) - 75, 1), w=170, h=150, color='#bde0ff',
         text='Launch party\nFriday 4 pm\nbring snacks!', size=18, align='center', angle=-6),
    shape('triangle', 1038, 562, 1113, 627, '#7048e8'),
    text(1013, 637, 'v2 ideas', 18, '#7048e8'),
]
dark = '--dark' in sys.argv
board = {'format': 'local-whiteboard', 'version': 1, 'appUrl': 'https://github.com/jayftee/LocalWhiteboard', 'objs': objs,
         'assets': {aid: 'data:image/png;base64,' + base64.b64encode(png).decode()},
         'view': {'tx': 78, 'ty': -16, 's': 0.8} if dark else {'tx': 0, 'ty': 0, 's': S},
         'bg': 'grid' if dark else 'dots', 'dark': dark}
json.dump(board, open(sys.argv[1], 'w', encoding='utf-8'), indent=1)
