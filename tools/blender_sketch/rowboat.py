# The rowboat a player rows (Scripts/Boats/BoatMeshes.cs): a little clinker-built boat, painted outside with a pale
# stripe under the gunwale and bare wood inside, a pointed bow with a stem post and a ring, a flat transom at the stern,
# floorboards, a rowing thwart amidships and a seat in the stern, two oarlocks, and the oars (built on their own: the
# game swings them). The mooring post with its rope stands on the bank. Game metres, y up, the bow toward -Z; the
# hull's bottom is at y = 0 (the game sinks it Boat.Draft into the water).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/rowboat.py').read()). It builds its own scene ("Rowboat").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ---- the hull's numbers (Boats/Model/Rowing.cs has the same)
HALF_LEN = 1.5; BEAM = 1.24; DEPTH = 0.5; SHEER = 0.13; ROCKER = 0.16; TRANSOM = 0.36; SKIN = 0.035
STATIONS = 16; RIBS = 7                       # sections along the hull, points from the keel up to the gunwale
SEAT_Z = 0.0; SEAT_Y = 0.3; STERN_Z = 1.0; LOCK_Z = 0.2
OAR = 1.9; GRIP = 0.12; BLADE = 0.46

WoodIn = hexc('#c8915e'); WoodFloor = hexc('#b07a4a'); Rail = hexc('#6b4129'); Iron = hexc('#4d4f57'); Rope = hexc('#b08a5a')
Stripe = hexc('#f4ead2'); Tar = hexc('#3a2a22')
PAINTS = [hexc('#4f6bd8'), hexc('#d9553f'), hexc('#3f9a6a'), hexc('#e8c25a')]

def top(t): return DEPTH + SHEER * t * t * (1.25 if t < 0 else 1.0)
def bottom(t): return ROCKER * t * t * (1.3 if t < 0 else 0.7)
def half(t):
    if t < 0: return BEAM * 0.5 * (1 - t * t) ** 0.62            # the bow closes to a point
    return BEAM * 0.5 * (1 - (1 - TRANSOM / (BEAM * 0.5)) * t ** 2.2)   # the stern stays open: the transom

def section(t, inset=0.0):
    """Points across the hull at t (-1 bow .. 1 stern), keel to gunwale, on the starboard (+x) side."""
    w = max(half(t) - inset, 0.0); y0 = bottom(t) + inset; y1 = top(t)
    pts = []
    for j in range(RIBS + 1):
        a = (math.pi / 2) * j / RIBS
        x = w * math.sin(a) ** 0.72; y = y1 - (y1 - y0) * math.cos(a) ** 0.85
        pts.append(Vector((x, y, t * HALF_LEN)))
    return pts

def mirror(p): return Vector((-p.x, p.y, p.z))

def hull(b, paint):
    # the shell outside: planks of paint, every other one a shade darker, the top plank the stripe
    out = [section(-1 + 2 * i / STATIONS) for i in range(STATIONS + 1)]
    inn = [section(-1 + 2 * i / STATIONS, SKIN) for i in range(STATIONS + 1)]
    for i in range(STATIONS):
        for j in range(RIBS):
            c = Stripe if j == RIBS - 1 else shade(paint, -0.08 if j % 2 else 0.0)
            if j == 0: c = shade(paint, -0.25)
            for m in (lambda p: p, mirror):
                b.quad(m(out[i][j]), m(out[i + 1][j]), m(out[i + 1][j + 1]), m(out[i][j + 1]), c)
                ci = shade(WoodIn, -0.06 if j % 2 else 0.0)
                b.quad(m(inn[i][j]), m(inn[i][j + 1]), m(inn[i + 1][j + 1]), m(inn[i + 1][j]), ci)
        # the gunwale's top: outer edge to inner edge
        for m in (lambda p: p, mirror):
            b.quad(m(out[i][RIBS]), m(inn[i][RIBS]), m(inn[i + 1][RIBS]), m(out[i + 1][RIBS]), Rail)
    # the transom: the stern's flat board, painted outside, bare inside (fans from the middle of its top)
    o = out[STATIONS]; n = inn[STATIONS]
    mid_o = Vector((0, top(1), HALF_LEN)); mid_n = Vector((0, top(1), HALF_LEN - SKIN))
    for j in range(RIBS):
        for m in (lambda p: p, mirror):
            b.quad(m(o[j]), m(o[j + 1]), mid_o, mid_o, shade(paint, -0.12))
            b.quad(m(n[j]) - Vector((0, 0, SKIN)), m(n[j + 1]) - Vector((0, 0, SKIN)), mid_n, mid_n, WoodIn)
    for m in (lambda p: p, mirror):
        b.quad(m(o[RIBS]), m(n[RIBS]) - Vector((0, 0, SKIN)), mid_n, mid_o, Rail)
    # a rail along the gunwale, the stem post up the bow, the keel strip under it all
    rail = [section(-1 + 2 * i / STATIONS)[RIBS] + Vector((0.012, 0.012, 0)) for i in range(STATIONS + 1)]
    b.tube(rail, 0.03, Rail, 5, True); b.tube([mirror(p) for p in rail], 0.03, Rail, 5, True)
    stem = [Vector((0, bottom(t), t * HALF_LEN - 0.02)) for t in (-0.7, -0.85, -0.95, -1.0)] + [Vector((0, top(-1) + 0.1, -HALF_LEN - 0.04))]
    b.tube(stem, 0.04, Rail, 6, True)
    keel = [Vector((0, bottom(-1 + 2 * i / 10) - 0.01, (-1 + 2 * i / 10) * HALF_LEN)) for i in range(1, 11)]
    b.tube(keel, 0.03, Tar, 5, True)
    b.ring((0, top(-1) - 0.02, -HALF_LEN + 0.02), 0.05, 0.012, Iron, 10, 5)

def inner_half(t, y):
    """How far out the inside of the hull is at t and height y (0 under the bottom)."""
    pts = section(t, SKIN)
    if y <= pts[0].y: return 0.0
    for a, c in zip(pts, pts[1:]):
        if c.y >= y: return a.x + (c.x - a.x) * (y - a.y) / max(c.y - a.y, 1e-6)
    return pts[-1].x

def slab(b, z0, z1, y, thick, col, gap=0.02):
    """A board across the hull from z0 to z1 at height y (its top), as wide as the hull lets it be at either end."""
    w0 = inner_half(z0 / HALF_LEN, y - thick) - gap; w1 = inner_half(z1 / HALF_LEN, y - thick) - gap
    P = lambda x, yy, z: Vector((x, yy, z))
    c = [P(-w0, y - thick, z0), P(w0, y - thick, z0), P(w1, y - thick, z1), P(-w1, y - thick, z1),
         P(-w0, y, z0), P(w0, y, z0), P(w1, y, z1), P(-w1, y, z1)]
    for f in ((4, 5, 6, 7), (0, 3, 2, 1), (0, 1, 5, 4), (2, 3, 7, 6), (1, 2, 6, 5), (3, 0, 4, 7)):
        b.quad(*[c[i] for i in f], col)

def plank_span(x, y, w):
    """Where along the hull a floorboard at x (w wide) fits at height y: (z0, z1)."""
    ok = [i for i in range(201) if inner_half(-1 + i / 100, y) >= abs(x) + w * 0.5 + 0.01]
    return ((-1 + ok[0] / 100) * HALF_LEN + 0.02, (-1 + ok[-1] / 100) * HALF_LEN - 0.02) if ok else None

def fittings(b):
    # floorboards, each as long as the hull is wide enough for it
    for k in range(-2, 3):
        x = k * 0.13; y = 0.1 + 0.004 * abs(k); span = plank_span(x, y - 0.025, 0.11)
        if span: b.box((x, y - 0.0125, (span[0] + span[1]) / 2), (0.11, 0.025, span[1] - span[0]), shade(WoodFloor, -0.05 if k % 2 else 0))
    # the rowing thwart, the stern seat (back to the transom), a little bow seat
    slab(b, SEAT_Z - 0.13, SEAT_Z + 0.13, SEAT_Y, 0.05, WoodIn)
    slab(b, STERN_Z - 0.14, HALF_LEN - SKIN, 0.34, 0.05, WoodIn)
    slab(b, -1.1, -0.88, 0.37, 0.05, WoodIn)
    # the oarlocks: a block on the gunwale and a fork of iron
    for sx in (-1, 1):
        t = LOCK_Z / HALF_LEN; x = sx * (half(t) + 0.01); y = top(t)
        b.box((x, y + 0.03, LOCK_Z), (0.08, 0.06, 0.16), Rail)
        b.cyl((x, y + 0.06, LOCK_Z), (x, y + 0.1, LOCK_Z), 0.012, 0.012, Iron, 6)
        b.tube([Vector((x, y + 0.16, LOCK_Z - 0.045)), Vector((x, y + 0.1, LOCK_Z - 0.04)), Vector((x, y + 0.085, LOCK_Z)),
                Vector((x, y + 0.1, LOCK_Z + 0.04)), Vector((x, y + 0.16, LOCK_Z + 0.045))], 0.011, Iron, 5, True)
    # a coil of rope in the bow, a bailer
    b.ring((0.0, 0.2, -1.0), 0.09, 0.025, Rope, 10, 4); b.ring((0.0, 0.23, -1.0), 0.07, 0.025, Rope, 10, 4)
    b.cyl((-0.22, 0.1, 0.62), (-0.22, 0.2, 0.62), 0.07, 0.085, hexc('#8a6a4a'), 10)

def oar(b):
    """An oar from its handle (the origin) out along +x to the blade's tip."""
    b.cyl((0, 0, 0), (GRIP, 0, 0), 0.024, 0.024, Rail, 8)
    b.cyl((GRIP, 0, 0), (OAR - BLADE, 0, 0), 0.028, 0.022, WoodIn, 8)
    b.cyl((0.42, 0, 0), (0.5, 0, 0), 0.034, 0.034, hexc('#e7dcc0'), 8)    # a leather sleeve where it lies in the lock
    # the blade: flat, rounded at the tip, painted at its end
    pts = []
    for i in range(9):
        u = i / 8; x = OAR - BLADE + u * BLADE; w = 0.025 + 0.055 * min(1, u * 2.2)
        if u > 0.82: w *= math.sqrt(max(0, 1 - ((u - 0.82) / 0.18) ** 2)) * 0.9 + 0.1
        pts.append((x, w))
    for i in range(8):
        (x0, w0), (x1, w1) = pts[i], pts[i + 1]; c = PAINTS[0] if i >= 5 else WoodIn
        for sy in (-1, 1):
            b.quad(Vector((x0, sy * 0.009, -w0)), Vector((x1, sy * 0.009, -w1)), Vector((x1, sy * 0.009, w1)), Vector((x0, sy * 0.009, w0)), c)
        for sz in (-1, 1):
            b.quad(Vector((x0, -0.009, sz * w0)), Vector((x1, -0.009, sz * w1)), Vector((x1, 0.009, sz * w1)), Vector((x0, 0.009, sz * w0)), c)

def post(b):
    """The mooring post on the bank, a rope wound round it."""
    b.cyl((0, -0.3, 0), (0, 0.85, 0), 0.09, 0.08, Rail, 8)
    b.cyl((0, 0.85, 0), (0, 0.9, 0), 0.08, 0.05, shade(Rail, -0.15), 8)
    for k in range(3): b.ring((0, 0.55 + k * 0.05, 0), 0.095, 0.02, Rope, 10, 4)

def figure(b):
    """A rower for scale (the game's chibi build: hips 0.4 up, a big head), facing the stern."""
    skin = hexc('#f2c9a0'); shirt = hexc('#7fb6e0'); legs = hexc('#6b5a8a')
    y = SEAT_Y
    b.capsule((0, y + 0.08, SEAT_Z), (0, y + 0.36, SEAT_Z + 0.02), 0.16, shirt, 10)
    b.sphere((0, y + 0.66, SEAT_Z + 0.04), 0.27, skin, 8, 12)
    for side in (-1, 1):
        b.capsule((side * 0.08, y + 0.05, SEAT_Z), (side * 0.08, y + 0.05, SEAT_Z + 0.18), 0.07, legs, 8)
        b.capsule((side * 0.08, y + 0.05, SEAT_Z + 0.18), (side * 0.08, 0.12, SEAT_Z + 0.25), 0.06, legs, 8)
        b.capsule((side * 0.2, y + 0.34, SEAT_Z), (side * 0.18, y + 0.3, SEAT_Z + 0.25), 0.045, shirt, 8)

def build():
    sc = sketch_scene('Rowboat', (8, 5, 5), ground=(0.24, 0.55, 0.62), ground_name='Water')
    for n, paint in enumerate(PAINTS):
        x = (n - 1.5) * 4.2
        b = FB(); hull(b, paint); fittings(b); o = b.build('boat%d' % n, x, 0, sc); o.location.z = 0.0
        for sx in (-1, 1):
            b = FB(); oar(b); o = b.build('oar%d_%d' % (n, sx), x, 0, sc)
            # swung out, the blade low over the water
            t = LOCK_Z / HALF_LEN
            o.rotation_euler = (0, math.radians(14 if sx > 0 else 166), 0)
            o.location = (x + sx * (half(t) - 0.42), -LOCK_Z, top(t) + 0.2)
        if n == 0:
            b = FB(); figure(b); b.build('rower', x, 0, sc)
    b = FB(); post(b); o = b.build('post', 5.5, -1.5, sc)

build()
