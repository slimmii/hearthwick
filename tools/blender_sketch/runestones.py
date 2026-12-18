# The rune stones (Scripts/Runestones/RuneMeshes.cs, the runes in Runestones/Model/Runes.cs): twenty-four standing stones
# scattered over the world, nine of them under the sea, each with a rune of its own carved in its face. A menhir is a tall slab, faceted, leaning a
# little, with a flat dressed face toward the one who reads it; the rune is cut into that face (a dark groove with a lit
# lower lip), and when it is traced it glows stroke by stroke. Lichen and moss on it, a few stones round its foot; in the
# snow a cap and a drift, under the sea barnacles and weed (on a reef coral heads and fans, in a kelp forest tall kelp, on
# the sandy flats half sunk in a drift of sand with shells, in the deep bare and dark); in a cave bare and darker.
# Game metres, y up, the face looks along -Z.
# It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/runestones.py -- out.png row|searow|stone|lit|snow|sea samples width height
# or, in a live Blender (the MCP), exec it with VIEW set: it builds the scene "Runestones" and renders nothing.
import sys, os, math
ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else None
if ARG: OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
else: VIEW = globals().get('VIEW', 'row')
S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ---------------------------------------------------------------- the runes (Model/Runes.cs: the same strokes, in order)
# A rune is strokes in its own units: x across (-1.2 .. 1.2), y up (0 .. 4); each stroke a polyline, cut in this order
# (the order it is traced in and lights up).
RUNES = [
    ('hearth',  'Kenna', [[(0, 0), (0, 4)], [(-1, 2.9), (0, 4), (1, 2.9)], [(-0.65, 0.95), (0.65, 0.95)]]),
    ('wind',    'Vael',  [[(-0.35, 0), (-0.35, 4)], [(-0.35, 4), (0.85, 3.35)], [(-0.35, 3.0), (0.85, 2.35)], [(-0.35, 2.0), (0.85, 1.35)]]),
    ('root',    'Rotha', [[(0, 4), (0, 1.5)], [(0, 1.5), (-1, 0)], [(0, 1.5), (0, 0)], [(0, 1.5), (1, 0)], [(0, 3.1), (0.75, 3.85)]]),
    ('stream',  'Strell', [[(-0.7, 4), (0.7, 3), (-0.7, 2), (0.7, 1), (-0.7, 0)]]),
    ('still',   'Myrr',  [[(0, 4), (0, 0)], [(0, 3.1), (-0.95, 2), (0, 0.9), (0.95, 2), (0, 3.1)]]),
    ('lookout', 'Skaun', [[(0, 0), (0, 2.4)], [(0, 2.4), (-1, 4)], [(0, 2.4), (1, 4)], [(-0.7, 1.0), (0.7, 1.0)]]),
    ('tide',    'Fjara', [[(-1, 3.2), (-0.5, 3.85), (0, 3.2), (0.5, 3.85), (1, 3.2)], [(-1, 1.75), (-0.5, 2.4), (0, 1.75), (0.5, 2.4), (1, 1.75)],
                         [(-1, 0.3), (-0.5, 0.95), (0, 0.3), (0.5, 0.95), (1, 0.3)]]),
    ('path',    'Gand',  [[(-0.75, 0), (-0.75, 1.55), (0.75, 2.45), (0.75, 4)], [(-0.75, 2.9), (-0.25, 3.35)], [(0.25, 0.65), (0.75, 1.1)]]),
    ('harvest', 'Arnu',  [[(0, 0), (0, 4)], [(-1, 1.0), (1, 3.0)], [(-1, 3.0), (1, 1.0)]]),
    ('rime',    'Hrima', [[(-1.1, 4), (1.1, 4)], [(-0.75, 4), (-0.75, 2.5)], [(0, 4), (0, 0.6)], [(0.75, 4), (0.75, 1.8)]]),
    ('pine',    'Fura',  [[(0, 0), (0, 4)], [(-0.9, 3.15), (0, 4), (0.9, 3.15)], [(-0.95, 2.05), (0, 2.95), (0.95, 2.05)], [(-1.0, 0.95), (0, 1.9), (1.0, 0.95)]]),
    ('rock',    'Berga', [[(0, 0), (0, 4)], [(0, 3.35), (0.85, 3.35)], [(-0.85, 2.5), (0, 2.5)], [(0, 1.65), (0.85, 1.65)], [(-0.85, 0.8), (0, 0.8)]]),
    ('peak',    'Tinda', [[(-1.1, 0), (0, 3), (1.1, 0)], [(0, 3), (0, 4)], [(0, 4), (0.8, 3.65), (0, 3.3)]]),
    ('ridge',   'Kamba', [[(0, 0), (0, 2.9)], [(-1.1, 2.9), (-0.55, 4), (0, 2.9), (0.55, 4), (1.1, 2.9)]]),
    ('hollow',  'Hola',  [[(-0.9, 0), (-0.9, 2.6), (0, 3.85), (0.9, 2.6), (0.9, 0)], [(0, 0.35), (0, 1.55)]]),
    ('deep',    'Dyp',   [[(-1, 3.25), (-0.5, 3.85), (0, 3.25), (0.5, 3.85), (1, 3.25)], [(0, 3.55), (0, 0)], [(-0.8, 0.9), (0, 0), (0.8, 0.9)]]),
    # (the runes of the sea)
    ('coral',   'Kora',  [[(0, 0), (0, 1.4)], [(0, 1.4), (-0.85, 2.4), (-0.85, 4)], [(0, 1.4), (0.85, 2.4), (0.85, 4)], [(-0.85, 3.0), (-0.3, 3.5)], [(0.85, 3.0), (0.3, 3.5)]]),
    ('kelp',    'Tara',  [[(0, 0), (0.3, 1), (-0.3, 2), (0.3, 3), (0, 4)], [(0.3, 1), (1, 1.6)], [(-0.3, 2), (-1, 2.6)], [(0.3, 3), (1, 3.6)]]),
    ('pearl',   'Perla', [[(0, 0), (0, 1.0)], [(-1.05, 2.7), (-0.75, 1.4), (0, 1.0), (0.75, 1.4), (1.05, 2.7)],
                         [(0, 1.9), (0.35, 2.05), (0.5, 2.4), (0.35, 2.75), (0, 2.9), (-0.35, 2.75), (-0.5, 2.4), (-0.35, 2.05), (0, 1.9)], [(-0.55, 3.55), (0, 4), (0.55, 3.55)]]),
    ('gorge',   'Gjel',  [[(-1.1, 4), (-0.4, 2.4), (-0.4, 0)], [(1.1, 4), (0.4, 2.4), (0.4, 0)], [(0, 3.5), (0, 0.6)]]),
    ('keel',    'Kjol',  [[(0, 0.4), (0, 4)], [(-1.1, 2.2), (-0.6, 1.2), (0.6, 1.2), (1.1, 2.2)], [(0, 3.7), (-0.85, 2.5), (0, 2.5)]]),
    ('bell',    'Klokka', [[(0, 4), (0, 3.7)], [(-1, 1), (-0.65, 1.5), (-0.55, 3.2), (0, 3.7), (0.55, 3.2), (0.65, 1.5), (1, 1)], [(-1, 1), (1, 1)], [(0, 1), (0, 0.3)]]),
    ('abyss',   'Ginn',  [[(-1.1, 4), (0, 1.4), (1.1, 4)], [(0, 1.4), (0, 0)]]),
    ('glow',    'Lysa',  [[(-0.9, 2.4), (-0.6, 3.5), (0, 3.9), (0.6, 3.5), (0.9, 2.4), (-0.9, 2.4)], [(-0.5, 2.4), (-0.7, 1.2), (-0.4, 0.2)], [(0, 2.4), (0, 0)], [(0.5, 2.4), (0.7, 1.2), (0.4, 0.2)]]),
]
# How each stone under the sea is dressed (RuneMeshes.SeaDress): by its rune
SEA = {'deep': 'bare', 'coral': 'reef', 'kelp': 'kelp', 'pearl': 'flats', 'gorge': 'plain', 'keel': 'plain', 'bell': 'plain', 'abyss': 'bare', 'glow': 'plain'}

# ---------------------------------------------------------------- colours (Runestones/RuneMeshes.cs)
StoneA, StoneB, StoneC = hexc('#9c9a93'), hexc('#8d918f'), hexc('#a39a8c')
Lichen, LichenO, Moss, MossD = hexc('#b9bf6a'), hexc('#d9a24a'), hexc('#6f9a4a'), hexc('#4f7a3c')
Groove, Lip = hexc('#3d3a36'), hexc('#d9d4c8')
SnowC, SnowS = hexc('#f2f6fa'), hexc('#d6e2ee')
Barnacle, Weed, SeaTint = hexc('#e8e0cc'), hexc('#4f8a4a'), hexc('#7f9c96')
Corals = (hexc('#e8846b'), hexc('#f0b45a'), hexc('#b77fc2'), hexc('#e86f8a'))
Fan, Kelp, KelpTip = hexc('#9a5fb0'), hexc('#5f5f26'), hexc('#8a8436')
Sand, SandS, Shell, Silt = hexc('#d8c89c'), hexc('#c4b386'), hexc('#efe6d6'), hexc('#56635f')
Glow = hexc('#ffd98a')

def h(seed, k): return H(seed, k)

def shape(seed):
    """The stone's numbers from its seed: height, half width at the foot, half depth, the lean, the slant of the top."""
    return dict(H=2.75 + 0.7 * h(seed, 1), W=0.5 + 0.12 * h(seed, 2), T=0.3 + 0.07 * h(seed, 3),
                lean=(h(seed, 4) - 0.5) * 0.12, tip=(h(seed, 5) - 0.5) * 0.08, slant=0.25 + 0.3 * h(seed, 6), side=1 if h(seed, 7) < 0.5 else -1, bend=(h(seed, 9) - 0.5) * 0.12)

def ring(sh, y, seed, i):
    """A ring of the stone at height y: eight points, the first two the face's (z = -T, flat), the rest round the back.
    Each ring is a little wider or narrower than the last and set a little aside (a bend), the back and sides rough."""
    t = max(0.0, y) / sh['H']
    w = sh['W'] * (1.0 - 0.3 * t + 0.08 * math.sin(t * 3.1)) * (1.0 + (h(seed, 90 + i) - 0.5) * 0.1); T = sh['T']
    back = T * (1.0 - 0.25 * t)
    off = sh['bend'] * math.sin(t * math.pi)
    pts = [(-w * 0.82, -T), (w * 0.82, -T), (w, -T * 0.42), (w * 0.94, back * 0.45), (w * 0.58, back), (-w * 0.58, back), (-w * 0.94, back * 0.45), (-w, -T * 0.42)]
    out = []
    for k, (x, z) in enumerate(pts):
        if k >= 2:    # (the back and the sides are rough; the face stays a plane)
            j = 1.0 + (h(seed, 100 + i * 8 + k) - 0.5) * 0.16
            x *= j; z = z * j if z > 0 else z
        out.append((x + off, z))
    return out

def face_frame(sh):
    """Where the rune sits on the face: its foot's height and metres per rune unit."""
    s = min(0.3, sh['W'] * 0.6 / 1.2)
    return 0.82 + (sh['H'] - 2.75) * 0.25, s

def menhir(b, seed, rune, look='green', lit=0.0):
    """One rune stone: its own frame (feet at y 0, the face looking along -Z), leaning and turned as its seed says."""
    sh = shape(seed); Hh = sh['H']
    dress = SEA.get(RUNES[rune][0], 'plain') if look == 'sea' else None
    base = [StoneA, StoneB, StoneC][int(h(seed, 8) * 3) % 3]
    if look == 'sea': base = mix(base, SeaTint, 0.45)
    if dress == 'bare': base = dark(base, 0.15)
    if look == 'cave': base = dark(base, 0.18)
    lean = Matrix.Rotation(sh['lean'], 4, 'Z') @ Matrix.Rotation(sh['tip'], 4, 'X')
    b.stack.append(b.xf @ lean)
    ys = [-0.4, 0.0, 0.5, 1.05, 1.6, 2.15, Hh - 0.55]
    rings = [[(x, y, z) for (x, z) in ring(sh, y, seed, i)] for i, y in enumerate(ys)]
    def colour(p, n, k):
        x, y, z = p; c = shade(base, (h(seed, 300 + k) - 0.5) * 0.1)
        if y < 0.45 and look in ('green', 'sea'):                              # the foot: moss (or weed, sand, silt) creeping up
            c = mix(c, Moss if look == 'green' else Sand if dress == 'flats' else Silt if dress == 'bare' else Weed, min(1.0, (0.45 - y) / 0.35) * (0.5 + 0.5 * h(seed, 400 + k)))
        elif look != 'cave' and h(seed, 500 + k) < 0.1 and z > -sh['T'] + 0.01:    # lichen on the sides and back
            c = mix(c, Lichen if h(seed, 501 + k) < 0.7 else LichenO, 0.65)
        if look == 'snow' and n.y > 0.45: c = SnowC
        return c
    k = 0
    for i in range(len(rings) - 1):
        A, B = rings[i], rings[i + 1]
        for j in range(8):
            j1 = (j + 1) % 8
            p0, p1, p2, p3 = Vector(A[j]), Vector(A[j1]), Vector(B[j1]), Vector(B[j])
            n = (p1 - p0).cross(p2 - p0)
            n = n.normalized() if n.length > 1e-9 else UP
            c = colour(((p0 + p2) / 2), -n if n.dot(((p0 + p2) / 2) - Vector((0, (p0.y + p2.y) / 2, 0))) < 0 else n, k)
            b.tri(p0, p2, p1, c); b.tri(p0, p3, p2, shade(c, (h(seed, 600 + k) - 0.5) * 0.06)); k += 1
    # the top: a ring drawn in and tipped (one shoulder higher than the other, a broken slant), and a boss over it
    top = rings[-1]; yt = ys[-1]; sd = sh['side']; sl = sh['slant']
    cap = []
    for j, (x, y, z) in enumerate(top):
        u = x / sh['W']                                       # -1 .. 1 across
        yy = Hh - 0.2 - sl * (0.5 - 0.5 * sd * u) * 0.9 + (h(seed, 720 + j) - 0.5) * 0.12
        cap.append(Vector((x * 0.62, yy, z * 0.7 + (0.0 if j < 2 else 0.0))))
    boss = Vector((sum(c.x for c in cap) / 8, max(c.y for c in cap) + 0.05, sum(c.z for c in cap) / 8))
    for j in range(8):
        j1 = (j + 1) % 8
        p0, p1 = Vector(top[j]), Vector(top[j1])
        c = SnowC if look == 'snow' else shade(base, 0.04 + (h(seed, 700 + j) - 0.5) * 0.08)
        b.tri(p0, cap[j], p1, c); b.tri(p1, cap[j], cap[j1], shade(c, -0.03))
        b.tri(cap[j], boss, cap[j1], SnowC if look == 'snow' else shade(base, 0.08 + (h(seed, 710 + j) - 0.5) * 0.06))
    # the rune, cut into the face
    y0, s = face_frame(sh); zf = -sh['T']
    hw = max(0.032, s * 0.12)
    total = sum(sum((Vector(st[q + 1]) - Vector(st[q])).length for q in range(len(st) - 1)) for _, _, sts in [RUNES[rune]] for st in sts)
    done = 0.0
    _, _, strokes = RUNES[rune]
    for st in strokes:
        pts = [Vector((x * s, y0 + y * s, zf - 0.004)) for (x, y) in st]
        for q in range(len(pts) - 1):
            a, c2 = pts[q], pts[q + 1]; d = (c2 - a).normalized(); n = Vector((-d.y, d.x, 0))
            lipside = n if n.dot(Vector((0.45, -0.9, 0))) > 0 else -n
            ln = (Vector(st[q + 1]) - Vector(st[q])).length
            on = lit > 0 and done + ln <= lit * total + 1e-6
            g = Glow if on else Groove
            b.quad(a - n * hw, c2 - n * hw, c2 + n * hw, a + n * hw, g)
            l0, l1 = a + lipside * hw + Vector((0, 0, 0.002)), c2 + lipside * hw + Vector((0, 0, 0.002))
            b.quad(l0, l1, l1 + lipside * 0.014, l0 + lipside * 0.014, Lip)
            done += ln
        for p in pts[1:-1]:     # round the joints (the ends stay square, as a chisel leaves them)
            ring8 = [p + Vector((math.cos(math.tau * m / 8) * hw, math.sin(math.tau * m / 8) * hw, 0)) for m in range(8)]
            col = Glow if lit > 0 else Groove
            for m in range(8): b.tri(p, ring8[(m + 1) % 8], ring8[m], col)
    b.stack.pop()
    # round its foot: a few stones, moss or a drift, barnacles
    for i in range(4 + int(h(seed, 20) * 3)):
        a = math.tau * h(seed, 21 + i); d = sh['W'] + 0.25 + 0.4 * h(seed, 31 + i); r = 0.1 + 0.12 * h(seed, 41 + i)
        if abs(math.sin(a)) > 0.8 and math.sin(a) < 0: a += 1.2       # (not where one stands to read it)
        c = dark(base, 0.05 + 0.1 * h(seed, 51 + i))
        b.lump((math.cos(a) * d, r * 0.45, math.sin(a) * d), (r, r * 0.6, r * 0.85), SnowC if look == 'snow' and h(seed, 61 + i) < 0.5 else c, seed * 31 + i, 0, 0.2, 0.1,
               (lambda fn, c=c: SnowC if fn.y > 0.5 else c) if look == 'snow' else None)
    if look == 'green':
        for i in range(5):
            a = math.tau * (i + h(seed, 71 + i)) / 5; d = sh['W'] * 0.9
            b.lump((math.cos(a) * d, 0.04, math.sin(a) * sh['T'] * 1.2), (0.22, 0.09, 0.16), shade(Moss, (h(seed, 81 + i) - 0.5) * 0.2), seed * 37 + i, 0, 0.25, 0.1)
    if look == 'snow':
        b.lump((0, 0.05, 0.05), (sh['W'] + 0.35, 0.22, sh['T'] + 0.3), SnowS, seed * 41, 1, 0.12, 0.08, lambda fn: SnowC if fn.y > 0.3 else SnowS)
        b.lump((0.0, Hh - sh['slant'] * 0.5 + 0.02, 0.0), (sh['W'] * 0.45, 0.1, sh['T'] * 0.75), SnowC, seed * 43, 0, 0.12, 0.05)
    if look == 'sea':
        barn = {'plain': 14, 'reef': 8, 'kelp': 10, 'flats': 6, 'bare': 6}[dress]
        for i in range(barn):
            yb = (0.25 if dress == 'flats' else 0.1) + (0.7 if dress == 'flats' else 1.6) * h(seed, 90 + i); xb = (h(seed, 110 + i) - 0.5) * sh['W'] * 1.4; zb = sh['T'] * (0.2 + 0.8 * h(seed, 130 + i))
            b.cyl((xb, yb, zb), (xb, yb, zb + 0.05), 0.04, 0.02, Barnacle, 6)
        for i in range(3 if dress in ('plain', 'kelp') else 0):
            a = math.tau * h(seed, 150 + i); bx, bz = math.cos(a) * (sh['W'] + 0.1), math.sin(a) * (sh['T'] + 0.15) + 0.1
            b.blade((bx, 0, bz), (bx + 0.1, 1.1 + 0.6 * h(seed, 160 + i), bz + 0.1), 0.06, Weed, 0.3, 4, light(Weed, 0.2))
        if dress == 'reef':
            # coral heads round its foot (not in front, where one floats to read it), and two fans at its back
            for i in range(5):
                a = math.tau * (i + 0.5 * h(seed, 170 + i)) / 5 + 0.9
                if math.sin(a) < -0.55: a += 1.3
                d = sh['W'] * (0.95 + 0.5 * h(seed, 175 + i)); r = 0.16 + 0.16 * h(seed, 180 + i)
                b.lump((math.cos(a) * d, r * 0.4, math.sin(a) * d * 0.9 + 0.08), (r, r * 0.75, r), Corals[(i + int(h(seed, 185) * 4)) % 4], seed * 47 + i, 1, 0.22, 0.12)
            for i in range(2):
                x = (-1 if i == 0 else 1) * sh['W'] * (0.45 + 0.3 * h(seed, 190 + i)); z = sh['T'] + 0.12
                b.blade((x, 0, z), (x * 1.25, 0.55 + 0.25 * h(seed, 192 + i), z + 0.05), 0.2, Fan, 0.12, 3, light(Fan, 0.25), 0.15)
        if dress == 'kelp':
            # tall kelp round its back and sides, over its top
            for i in range(4):
                a = math.pi * (0.1 + 0.8 * (i + h(seed, 200 + i) * 0.6) / 4); bx, bz = math.cos(a) * (sh['W'] + 0.25), math.sin(a) * (sh['T'] + 0.3) + 0.15
                b.blade((bx, 0, bz), (bx * 1.3, 2.4 + 1.2 * h(seed, 205 + i), bz + 0.9), 0.11, Kelp, 0.15, 6, KelpTip)
        if dress == 'flats':
            # half sunk in a drift of sand, shells lying about
            b.lump((0, 0.04, 0.04), (sh['W'] + 0.45, 0.2, sh['T'] + 0.38), SandS, seed * 41, 1, 0.12, 0.08, lambda fn: Sand if fn.y > 0.3 else SandS)
            for i in range(3):
                a = math.tau * h(seed, 210 + i)
                if math.sin(a) < -0.6: a += 1.4
                d = sh['W'] + 0.5 + 0.4 * h(seed, 213 + i)
                b.lump((math.cos(a) * d, 0.03, math.sin(a) * d), (0.08, 0.03, 0.065), Shell, seed * 53 + i, 0, 0.1, 0.1)

def figure(b, x, z, touch=False):
    """Someone of a player's size (a middling one: 1.7 m), reaching out to the face."""
    b.capsule((x, 0.35, z), (x, 1.1, z), 0.2, hexc('#7fb6e0'), 12); b.sphere((x, 1.5, z), 0.24, hexc('#f2c9a0'), 10, 14)
    if touch: b.capsule((x + 0.17, 1.3, z), (x + 0.22, 1.45, z + 0.62), 0.055, hexc('#f2c9a0'), 8)

def view(sc, at, eye, lens=50):
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((at[0], -at[2], at[1])), Vector((eye[0], -eye[2], eye[1])); co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()

def emissive(ob):
    """The glowing grooves: the Glow colour lights up (an emission on the colour attribute, only where it is Glow)."""
    m = bpy.data.materials.new('RuneLit'); m.use_nodes = True; nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'
    nt.links.new(at.outputs['Color'], bsdf.inputs['Base Color']); bsdf.inputs['Roughness'].default_value = 0.9
    sep = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(at.outputs['Color'], sep.inputs[0])
    # (the glow is the only colour with far more red than blue)
    mth = nt.nodes.new('ShaderNodeMath'); mth.operation = 'SUBTRACT'; nt.links.new(sep.outputs[0], mth.inputs[0]); nt.links.new(sep.outputs[2], mth.inputs[1])
    gt = nt.nodes.new('ShaderNodeMath'); gt.operation = 'GREATER_THAN'; gt.inputs[1].default_value = 0.45; nt.links.new(mth.outputs[0], gt.inputs[0])
    # (and much green: the corals are red too, but they do not glow)
    gg = nt.nodes.new('ShaderNodeMath'); gg.operation = 'GREATER_THAN'; gg.inputs[1].default_value = 0.6; nt.links.new(sep.outputs[1], gg.inputs[0])
    both = nt.nodes.new('ShaderNodeMath'); both.operation = 'MULTIPLY'; nt.links.new(gt.outputs[0], both.inputs[0]); nt.links.new(gg.outputs[0], both.inputs[1])
    st = nt.nodes.new('ShaderNodeMath'); st.operation = 'MULTIPLY'; st.inputs[1].default_value = 6.0; nt.links.new(both.outputs[0], st.inputs[0])
    nt.links.new(at.outputs['Color'], bsdf.inputs['Emission Color']); nt.links.new(st.outputs[0], bsdf.inputs['Emission Strength'])
    ob.data.materials.clear(); ob.data.materials.append(m)

def build():
    look = 'snow' if VIEW == 'snow' else 'sea' if VIEW in ('sea', 'searow') else 'green'
    sc = sketch_scene('Runestones', (40, 14, 14), (0.86, 0.9, 0.95) if look == 'snow' else (0.3, 0.42, 0.42) if look == 'sea' else (0.32, 0.52, 0.22), 'RuneGround' + look)
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.rotation_euler = (math.radians(55), 0, math.radians(200)); sun.data.energy = 3.4
    if VIEW == 'row':
        for k in range(16):
            b = FB(); menhir(b, 11 + k * 7, k, 'green', 1.0); x = 9.8 - (k % 8) * 2.8 + (0 if k < 8 else -1.4); z = 0.0 if k < 8 else 5.0
            ob = b.build('stone_' + RUNES[k][0], x, z, sc); emissive(ob)
            print(RUNES[k][0], b.tris, 'tris')
        view(sc, (0, 0.6, 2.5), (0, 11.0, -22.0), 34)
    elif VIEW == 'searow':
        # the stones under the sea, their runes lit: the deep one, then the eight of the sea's places
        for j, k in enumerate(range(15, len(RUNES))):
            b = FB(); menhir(b, 11 + k * 7, k, 'sea', 1.0); x = 8.4 - (j % 5) * 4.2; z = 0.0 if j < 5 else 6.0
            if j >= 5: x -= 2.1
            ob = b.build('stone_' + RUNES[k][0], x, z, sc); emissive(ob)
            print(RUNES[k][0], SEA[RUNES[k][0]], b.tris, 'tris')
        view(sc, (0, 1.2, 3.0), (0, 10.0, -20.0), 36) if globals().get('CLOSE') is None else view(sc, (CLOSE[0], 1.3, CLOSE[1]), (CLOSE[0] + 1.5, 2.2, CLOSE[1] - 5.5), 40)
    elif VIEW == 'lit':
        bg = next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.08, 0.1, 0.2, 1); bg.inputs[1].default_value = 0.4
        sun.data.energy = 0.3
        for k, (x, litv) in enumerate(((-1.8, 0.0), (1.8, 0.55))):
            b = FB(); menhir(b, 3 + k, 4 + k * 5, 'green', litv); ob = b.build('stone%d' % k, x, 0, sc); emissive(ob)
        f = FB(); figure(f, 1.8 - 0.25, -0.95, True); f.build('figure', 0, 0, sc)
        view(sc, (0, 1.5, 0), (1.8, 2.2, -7.5), 38)
    else:
        b = FB(); menhir(b, 5, 0 if look == 'green' else 9 if look == 'snow' else 15, look, 0.0); b.build('stone', 0, 0, sc); print('stone', b.tris, 'tris')
        f = FB(); figure(f, 1.15, -0.9); f.build('figure', 0, 0, sc)
        view(sc, (0, 1.4, 0), (2.4, 2.0, -5.5), 40)
    if ARG:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True
        sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.35
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
        sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)

build()
