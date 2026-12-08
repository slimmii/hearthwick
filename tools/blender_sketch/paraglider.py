# The glider (Scripts/Paragliding/GliderMeshes.cs): a medieval hang glider. A canvas sail, billowing up and tattered at
# its trailing edge, on wooden poles lashed together with rope (a keel, two leading edges, a crossbar), a triangle of
# poles hanging under it with a bar the pilot holds and two little wooden wheels to land on, thin cords bracing it all,
# and the leather straps the pilot hangs in. Godot frame: x right, y up, -z forward (the way one flies); the origin is at
# the pilot's chest (the rig's ChestY over the feet). The harness is its own mesh (it goes with the pilot's hips).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/paraglider.py').read()). It builds its own scene ("Paraglider").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ---- the frame's numbers (GliderMeshes.cs has the same)
KEEL_Y = 1.3                                   # how high the keel runs over the pilot's chest
NOSE = Vector((0, KEEL_Y + 0.02, -1.35)); TAIL = Vector((0, KEEL_Y, 1.1))
TIP = Vector((2.2, KEEL_Y + 0.14, 0.55))       # the right tip (the left is mirrored)
CROSS = 0.48                                   # where along the leading edges the crossbar meets them
APEX_Z = -0.32                                 # where the triangle hangs from the keel
BAR_Y = -0.04; BAR_Z = -0.24; BAR_X = 0.3       # the bar the pilot holds: its height, how far in front, half its width
BILLOW = 0.16                                  # how far the sail bulges up between the poles
POLE = 0.045; THIN = 0.032; WHEEL = 0.1

Wood = hexc('#b5653b'); WoodDark = hexc('#8a4526'); Rope = hexc('#dccfa6'); RopeDark = hexc('#9c8a62')
Cord = hexc('#8e8a86'); WheelC = hexc('#d9a46a'); WheelDark = hexc('#a8703f')
Leather = hexc('#6e4529'); LeatherDark = hexc('#4f3020'); Brass = hexc('#e2b33c')
# the sail's canvas and its dyed band, per pilot
PALETTES = [
    (hexc('#efe3c8'), hexc('#c8473a')),   # cream, madder red
    (hexc('#efe3c8'), hexc('#3d6fa8')),   # cream, woad blue
    (hexc('#e9d9a8'), hexc('#5c8a3f')),   # ochre, green
    (hexc('#f1e8d6'), hexc('#7a4f9a')),   # linen, purple
    (hexc('#e7cfa0'), hexc('#b8742e')),   # straw, rust
]

def M(p): return Vector((-p.x, p.y, p.z))      # mirrored to the left

def lerp(a, b, t): return a + (b - a) * t

def lashing(b, a, d, at, r):
    """Rope wound round a pole (from a to d) at t = at: a fat band and two dark turns."""
    a = Vector(a); d = Vector(d); ax = (d - a).normalized(); c = lerp(a, d, at)
    b.cyl(c - ax * 0.045, c + ax * 0.045, r + 0.013, r + 0.013, Rope, 8)
    for k in (-1, 1): b.cyl(c + ax * (k * 0.03 - 0.005), c + ax * (k * 0.03 + 0.005), r + 0.017, r + 0.017, RopeDark, 8)

def pole(b, a, d, r, ties=(), col=Wood):
    b.cyl(Vector(a), Vector(d), r, r * 0.92, col, 7)
    for t in ties: lashing(b, a, d, t, r)

def sail_point(s, u):
    """The sail at s (-1 left tip .. 1 right tip) and u (0 the leading edge .. 1 the trailing edge)."""
    tip = TIP if s >= 0 else M(TIP)
    a = abs(s)
    le = lerp(NOSE, tip, a)
    # the trailing edge curves in from the tip to the keel's tail (a little hollow between)
    te = lerp(TAIL, tip, a) + Vector((0, 0, -0.32 * math.sin(math.pi * a) ))
    p = lerp(le, te, u)
    p.y += BILLOW * math.sin(math.pi * u) * (1 - a * a) ** 0.7 * (0.35 + 0.65 * math.sin(math.pi * min(1, a * 1.6 + 0.2)))
    return p

def sail(b, pal):
    canvas, band = pal
    NS, NU = 16, 6
    def col(i, j, top):
        c = band if 1 <= j <= 1 and True else canvas
        c = shade(c, (H(i * 7 + j, 31) - 0.5) * 0.08 - (0.0 if top else 0.18))
        return c
    for i in range(NS):
        s0 = -1 + 2 * i / NS; s1 = -1 + 2 * (i + 1) / NS
        for j in range(NU):
            u0 = j / NU; u1 = (j + 1) / NU
            p00, p10, p01, p11 = sail_point(s0, u0), sail_point(s1, u0), sail_point(s0, u1), sail_point(s1, u1)
            for top in (True, False):
                off = Vector((0, 0.003 if top else -0.003, 0)); c = col(i, j, top)
                if top: b.tri(p00 + off, p01 + off, p11 + off, c); b.tri(p00 + off, p11 + off, p10 + off, c)
                else: b.tri(p00 + off, p11 + off, p01 + off, c); b.tri(p00 + off, p10 + off, p11 + off, c)
    # a patch sewn on, darker
    for s, u in ((0.42, 0.45), (-0.62, 0.35)):
        q = [sail_point(s + ds, u + du) + Vector((0, 0.006, 0)) for ds, du in ((-0.07, -0.12), (0.07, -0.12), (0.07, 0.12), (-0.07, 0.12))]
        c = shade(canvas, -0.16)
        b.tri(q[0], q[1], q[2], c); b.tri(q[0], q[2], q[3], c)
    # tatters along the trailing edge: ragged teeth hanging back
    n = 30
    for k in range(n):
        s0 = -1 + 2 * k / n; s1 = -1 + 2 * (k + 1) / n
        a, d = sail_point(s0, 1.0), sail_point(s1, 1.0)
        mid = (a + d) * 0.5
        ln = 0.04 + 0.09 * H(k, 77)
        tip = mid + Vector((0, -0.02, ln))
        c = shade(canvas, -0.06 - 0.1 * H(k, 78))
        b.tri(a, tip, d, c); b.tri(a, d, tip, shade(c, -0.15))

def frame(b):
    tip_r, tip_l = TIP, M(TIP)
    # the keel and the two leading edges, lashed at the nose, along them and at the tips
    pole(b, NOSE + Vector((0, -0.03, -0.06)), TAIL + Vector((0, -0.03, 0.08)), POLE, ties=(0.05, 0.4, 0.95))
    for tip in (tip_r, tip_l):
        pole(b, NOSE + Vector((0, 0, -0.04)), tip + (tip - NOSE).normalized() * 0.12, POLE, ties=(0.04, 0.27, 0.72, 0.93))
    # the crossbar, under the sail, from one leading edge to the other over the keel
    cr, cl = lerp(NOSE, tip_r, CROSS) + Vector((0, -0.05, 0)), lerp(NOSE, tip_l, CROSS) + Vector((0, -0.05, 0))
    pole(b, cl + (cl - cr).normalized() * 0.06, cr + (cr - cl).normalized() * 0.06, POLE * 0.9, ties=(0.03, 0.5, 0.97))
    # the triangle under it: two poles down from the keel to the bar, the bar dipping a little in the middle, wheels
    apex = Vector((0, KEEL_Y - 0.06, APEX_Z))
    br, bl = Vector((BAR_X, BAR_Y, BAR_Z)), Vector((-BAR_X, BAR_Y, BAR_Z))
    for c in (br, bl): pole(b, apex, c, THIN, ties=(0.06, 0.94))
    mid_r, mid_l = Vector((0.1, BAR_Y - 0.06, BAR_Z)), Vector((-0.1, BAR_Y - 0.06, BAR_Z))
    pole(b, bl, mid_l, THIN, col=WoodDark); pole(b, mid_l, mid_r, THIN, col=WoodDark); pole(b, mid_r, br, THIN, col=WoodDark)
    for c in (br, bl):
        sx = 1 if c.x > 0 else -1
        w = c + Vector((sx * 0.045, 0, 0))
        b.cyl(w - Vector((0.02, 0, 0)), w + Vector((0.02, 0, 0)), WHEEL, WHEEL, WheelC, 10)
        b.cyl(w - Vector((0.024, 0, 0)), w + Vector((0.024, 0, 0)), WHEEL * 0.45, WHEEL * 0.45, WheelDark, 8)
    # the cords: from the bar's corners to the nose, the tail and the leading edges; and the hang strap down to the pilot
    for c in (br, bl):
        for to in (NOSE + Vector((0, -0.05, -0.02)), TAIL + Vector((0, -0.04, 0.04)), lerp(NOSE, tip_r if c.x > 0 else tip_l, 0.78) + Vector((0, -0.03, 0))):
            b.beam(c, to, 0.007, 0.007, Cord)
    b.beam(Vector((0, KEEL_Y - 0.05, 0.02)), Vector((0, 0.22, 0.17)), 0.03, 0.01, Leather)

def harness(b):
    """Leather straps the pilot hangs in: a belt, two straps over the shoulders to a ring behind the neck (origin: the chest)."""
    b.round_box((0, -0.3, 0.0), (0.37, 0.07, 0.28), 0.03, Leather)
    b.box((0, -0.3, -0.142), (0.06, 0.05, 0.012), Brass)
    for side in (-1, 1):
        b.beam(Vector((side * 0.11, -0.27, -0.13)), Vector((side * 0.12, 0.08, -0.1)), 0.035, 0.012, Leather)
        b.beam(Vector((side * 0.12, 0.08, -0.1)), Vector((side * 0.07, 0.14, 0.06)), 0.035, 0.012, Leather)
        b.beam(Vector((side * 0.07, 0.14, 0.06)), Vector((0, 0.2, 0.15)), 0.03, 0.012, LeatherDark)
        b.beam(Vector((side * 0.11, -0.27, 0.13)), Vector((side * 0.06, 0.12, 0.12)), 0.03, 0.012, LeatherDark)
    b.ring((0, 0.21, 0.16), 0.03, 0.007, Brass, 10, 5)

def figure(b):
    """A pilot for scale, hanging upright, hands on the bar (the rig's glide pose, roughly)."""
    skin = hexc('#f2c9a0'); shirt = hexc('#7fb6e0'); legs = hexc('#6b5a8a')
    b.capsule((0, -0.33, 0.02), (0, 0.06, 0.02), 0.16, shirt, 10)
    b.sphere((0, 0.32, 0.0), 0.22, skin, 8, 12)
    for side in (-1, 1):
        b.capsule((side * 0.08, -0.4, 0.02), (side * 0.08, -0.62, 0.0), 0.06, legs, 8)
        b.capsule((side * 0.08, -0.62, 0.0), (side * 0.08, -0.74, 0.06), 0.05, legs, 8)
        b.capsule((side * 0.17, 0.04, 0.0), (side * 0.24, 0.0, -0.12), 0.04, shirt, 8)
        b.capsule((side * 0.24, 0.0, -0.12), (side * BAR_X, BAR_Y, BAR_Z), 0.035, skin, 8)

def build():
    sc = sketch_scene('Paraglider', (9, 6, 6), ground=(0.3, 0.55, 0.22))
    for n, pal in enumerate(PALETTES[:3]):
        x = (n - 1) * 5.5
        b = FB(); sail(b, pal); frame(b); o = b.build('glider%d' % n, x, 0, sc); o.location.z = 1.6
        b = FB(); harness(b); o = b.build('harness%d' % n, x, 0, sc); o.location.z = 1.6
        b = FB(); figure(b); o = b.build('pilot%d' % n, x, 0, sc); o.location.z = 1.6

build()
