# Fishing sketches (game metres, y up, front -Z): the rod (straight, and bent by a fish on the line), the float, and the
# fish, each built from its species' few numbers (Scripts/Fishing/Model/FishSpecies.cs: how deep and wide, the tail's fork,
# the back fin, whiskers, colours, marks). Smooth and rounded like the animals. Ports to Scripts/Fishing/FishMeshes.cs.
# A fish is one metre long here (nose at z = -0.5, tail tips at +0.5) and scaled to the size it is shown at.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/fishing.py').read()). It builds its own scene ("Fishing").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Ink = hexc('#2a2320'); White = hexc('#fbf7ee')

def smooth(keys, n):
    """Catmull-Rom through rows of numbers: n + 1 rows."""
    out = []; m = len(keys)
    for k in range(n + 1):
        u = k / n * (m - 1); i = min(int(u), m - 2); t = u - i
        p0 = keys[max(i - 1, 0)]; p1 = keys[i]; p2 = keys[i + 1]; p3 = keys[min(i + 2, m - 1)]
        out.append(tuple(0.5 * (2 * p1[c] + (p2[c] - p0[c]) * t + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * t * t + (3 * p1[c] - p0[c] - 3 * p2[c] + p3[c]) * t ** 3) for c in range(len(p1))))
    return out

# ---------------------------------------------------------------- the rod
# The hand holds it at the origin; the pole runs up +Y from the butt (y = -RodButt) to the tip. A fish on the line bends
# it toward -Z (bend: radians at the tip).
RodLen = 1.75; RodButt = 0.14

def rod_spine(bend, n=10):
    pts = [(0.0, -RodButt, 0.0)]; y = -RodButt; z = 0.0
    for k in range(n):
        a = bend * ((k + 0.5) / n) ** 2
        y += math.cos(a) * RodLen / n; z -= math.sin(a) * RodLen / n
        pts.append((0.0, y, z))
    return pts

def rod(b, bend=0.0):
    wood = hexc('#b98a52'); grip = hexc('#6b4129'); cord = hexc('#e9d9b0')
    pts = rod_spine(bend); n = len(pts) - 1
    for k in range(n):
        ra = 0.03 - 0.019 * (k / n) ** 0.8; rb = 0.03 - 0.019 * ((k + 1) / n) ** 0.8
        b.cyl(pts[k], pts[k + 1], ra, rb, wood if k % 2 == 0 else light(wood, 0.06), 6, k == 0, k == n - 1)
    b.sphere((0, -RodButt - 0.005, 0), 0.042, dark(grip, 0.1), 5, 8)                    # a knob on the butt
    b.cyl((0, -0.1, 0), (0, 0.13, 0), 0.037, 0.034, grip, 8)                          # the grip, wound with cord
    for y in (-0.085, 0.115): b.cyl((0, y - 0.014, 0), (0, y + 0.014, 0), 0.041, 0.041, cord, 8)
    tip = pts[-1]
    b.sphere(tip, 0.02, cord, 4, 6)                                                   # the knot the line is tied with
    return tip

# ---------------------------------------------------------------- the float: red on top, white below, floating at y = 0
def bobber(b):
    red = hexc('#e0453a'); r = 0.075
    b.ellipsoid((0, 0, 0), (r * 0.985, r * 1.12, r * 0.985), White, 8, 12)
    b.ellipsoid((0, 0, 0), (r, r * 1.14, r), red, 5, 12, 0.02)
    b.cyl((0, r, 0), (0, r + 0.13, 0), 0.011, 0.008, White, 5, False, False)           # the stick one watches
    b.sphere((0, r + 0.14, 0), 0.024, red, 4, 8)
    b.cyl((0, -r * 1.1, 0), (0, -r * 1.1 - 0.03, 0), 0.008, 0.008, hexc('#4d4f57'), 5)  # the eye the line goes through

# ---------------------------------------------------------------- fish
# name: (deep, wide, fork, sail, whiskers, back, side, belly, fins, mark, marks, a size in cm)
FISH = {
    'minnow':      (0.20, 0.11, 0.50, 0.30, False, '#5d6b4a', '#b9c2a8', '#eef0e4', '#9aa58a', '#3d4a34', 'line', 7),
    'goldfish':    (0.40, 0.16, 0.65, 0.45, False, '#e8702a', '#f59a3c', '#fbd6a0', '#f7b267', '#333333', 'plain', 12),
    'carp':        (0.34, 0.15, 0.35, 0.35, True,  '#7a6a3a', '#c9a94e', '#f0e2b0', '#b0703a', '#333333', 'plain', 50),
    'perch':       (0.30, 0.12, 0.30, 0.55, False, '#5a7040', '#a8b85a', '#f1eecf', '#e0553a', '#2f3a2a', 'bars', 25),
    'pike':        (0.15, 0.10, 0.45, 0.30, False, '#4e6240', '#8fa068', '#e9e8cc', '#b9884a', '#dfe6b8', 'spots', 80),
    'catfish':     (0.20, 0.16, 0.10, 0.20, True,  '#3f4248', '#6a6d72', '#d9d6cc', '#55585e', '#333333', 'plain', 95),
    'trout':       (0.24, 0.12, 0.25, 0.35, False, '#7a5a34', '#c79a52', '#f3e6c2', '#d98a4a', '#a3342a', 'spots', 35),
    'grayling':    (0.24, 0.11, 0.50, 0.95, False, '#5b6478', '#a9b0c4', '#eef0f4', '#8a5a9a', '#3d4458', 'line', 35),
    'mackerel':    (0.20, 0.11, 0.85, 0.30, False, '#1f6a72', '#b8d8d0', '#f6faf6', '#5a8088', '#17383c', 'bars', 35),
    'wrasse':      (0.32, 0.13, 0.10, 0.40, False, '#2f8a6a', '#f08a3c', '#f6d27a', '#3a7fc0', '#2f5fa0', 'line', 30),
    'lanternfish': (0.26, 0.12, 0.50, 0.30, False, '#23304a', '#3a4a6a', '#7a8aaa', '#4a5a7a', '#c8f4ff', 'spots', 14),
    'char':        (0.23, 0.12, 0.35, 0.32, False, '#3f5a52', '#7c9a8a', '#e8683a', '#e0502c', '#f2e6d0', 'spots', 45),
}

# the body from nose (t = 0) to the root of the tail (t = 1): (t, how deep, how wide), as fractions of the fattest
BODY = [(0.00, 0.22, 0.30), (0.10, 0.64, 0.80), (0.25, 0.93, 1.00), (0.40, 1.00, 0.95), (0.60, 0.86, 0.72), (0.80, 0.52, 0.42), (0.93, 0.27, 0.20), (1.00, 0.21, 0.13)]
BodyLen = 0.78; Nose = -0.5
ROWS = 22; SEG = 16; Chub = 1.3      # (a fish is drawn a little fatter than its species says: it reads better)

def show_len(cm): return 0.32 + 0.0062 * cm        # how long a fish is shown (metres): small ones bigger than life

def fhash(i, j, k=0):
    h = (i * 374761393 + j * 668265263 + k * 2147483647) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
    return ((h ^ (h >> 16)) & 0xffff) / 65535.0

def fish(b, sp):
    deep, wide, fork, sail, whiskers, back, side, belly, fins, mark, marks, _ = sp
    back, side, belly, fins, mark = hexc(back), hexc(side), hexc(belly), hexc(fins), hexc(mark)
    rows = smooth(BODY, ROWS)
    zs = [Nose + BodyLen * r[0] for r in rows]; hd = [deep * 0.5 * r[1] for r in rows]; hw = [wide * 0.5 * Chub * r[2] for r in rows]
    def col(i, j):
        t = rows[i][0]; up = math.sin(math.tau * j / SEG)
        c = back if up > 0.75 else mix(back, side, 0.55) if up > 0.3 else side if up > -0.3 else mix(side, belly, 0.6) if up > -0.75 else belly
        flank = 0.15 < t < 0.93
        if marks == 'bars' and flank and up > -0.3 and (t * 6.5) % 1.0 < 0.42: c = mix(c, mark, 0.8)
        if marks == 'spots' and flank and up > -0.3 and fhash(i, j) < 0.2: c = mix(c, mark, 0.85)
        if marks == 'line' and t > 0.14 and 0.05 < up < 0.45: c = mix(c, mark, 0.75)
        return c
    b.sweep([(0, 0, z) for z in zs], hw, hd, side, SEG, 2.3, col)
    def at(t):                                             # (z, half depth, half width) anywhere along the body
        u = max(0.0, min(1.0, t)) * ROWS; i = min(int(u), ROWS - 1); f = u - i
        return zs[i] + (zs[i + 1] - zs[i]) * f, hd[i] + (hd[i + 1] - hd[i]) * f, hw[i] + (hw[i + 1] - hw[i]) * f
    tipc = dark(fins, 0.12)
    def fin(pts, cols):                                    # a flat fin: a fan from its first point
        for k in range(1, len(pts) - 1): b.tri(pts[0], pts[k], pts[k + 1], cols[0], cols[k], cols[k + 1])
    # the tail: a paddle (fork 0) .. deeply forked (1)
    zr = Nose + BodyLen - 0.02; h = max(deep * 0.5, 0.11); pd = hd[-1] * 0.9
    tip_z = 0.5 - 0.03 * (1 - fork); mid_z = 0.5 - 0.08 * fork; notch = 0.5 - 0.17 * fork
    fin([(0, 0, zr), (0, pd, zr), (0, h, tip_z), (0, h * 0.5, mid_z), (0, 0, notch), (0, -h * 0.5, mid_z), (0, -h, tip_z), (0, -pd, zr)],
        [fins, fins, tipc, tipc, tipc, tipc, tipc, fins])
    # the fin on its back (sail: how high), two under the belly, one at each side
    s = sail * deep
    z0, d0, _ = at(0.33); z1, d1, _ = at(0.66); z2, d2, _ = at(0.72)
    fin([(0, d0 - 0.012, z0), (0, d0 + s, z0 + 0.06), (0, d1 + s * 0.5, z1 - 0.01), (0, d2 - 0.012, z2)], [fins, tipc, tipc, fins])
    for t, ln in ((0.47, 0.085), (0.74, 0.07)):
        z, d, _ = at(t)
        fin([(0, -d + 0.012, z), (0, -d - ln * 0.6, z + ln * 0.75), (0, -d + 0.012, z + ln)], [fins, tipc, fins])
    z, d, w = at(0.27)
    for sx in (-1, 1):
        fin([(sx * w * 0.93, -d * 0.3, z), (sx * (w + 0.055), -d * 0.3 - 0.045, z + 0.1), (sx * w * 0.9, -d * 0.3 - 0.02, z + 0.085)], [fins, tipc, fins])
    # eyes, and whiskers for those that have them
    z, d, w = at(0.095); r = 0.027
    for sx in (-1, 1):
        b.sphere((sx * (w - r * 0.35), d * 0.3, z), r, White, 5, 8)
        b.sphere((sx * (w - r * 0.35 + r * 0.55), d * 0.3, z - r * 0.15), r * 0.62, Ink, 4, 8)
    if whiskers:
        for sx in (-1, 1):
            b.tube([(sx * 0.018, -hd[0] * 0.6, Nose + 0.012), (sx * 0.06, -deep * 0.2, Nose + 0.02), (sx * 0.085, -deep * 0.36, Nose + 0.07)], 0.006, dark(back, 0.2), 4)

def shadow(b, length, wide):
    """What one sees of a fish from the bank: a dark shape just under the surface (the game draws it with a shader)."""
    c = hexc('#1d4a5c'); rows = smooth(BODY, 10); y = 0.012
    for i in range(10):
        (t0, _, w0), (t1, _, w1) = rows[i], rows[i + 1]
        z0 = (Nose + BodyLen * t0) * length; z1 = (Nose + BodyLen * t1) * length
        w0 *= wide * 0.7 * length; w1 *= wide * 0.7 * length
        b.quad(V(-w0, y, z0), V(w0, y, z0), V(w1, y, z1), V(-w1, y, z1), c)
    zr = (Nose + BodyLen - 0.02) * length
    b.tri((0, y, zr), (-0.09 * length, y, 0.5 * length), (0.09 * length, y, 0.5 * length), c)

def figure(b):
    b.capsule((0, 0.3, 0), (0, 0.72, 0), 0.2, hexc('#7fb6e0'), 10)
    b.sphere((0, 0.95, 0), 0.22, hexc('#f2c9a0'), 8, 12)

def build():
    sc = sketch_scene('Fishing', (9, 4, 5), (0.18, 0.5, 0.62), 'Water')
    b = FB(); figure(b); b.build('figure', -7.5, 0, sc)
    b = FB(); rod(b, 0.0); b.build('rod', -6.6, 0, sc)
    b = FB(); rod(b, 0.9); b.build('rod_bent', -5.9, 0, sc)
    b = FB(); bobber(b); b.build('bobber', -5.2, -0.6, sc)
    b = FB(); bobber(b)
    ob = b.build('bobber_big', -5.2, 0.4, sc); ob.scale = (4, 4, 4); ob.location.z = 0.5
    # the fish, each at the size it is shown, turned side on
    x = -4.2
    for name, sp in FISH.items():
        ln = show_len(sp[-1])
        b = FB(); fish(b, sp)
        ob = b.build('fish_' + name, x + ln * 0.5, 0, sc)
        ob.scale = (ln, ln, ln); ob.rotation_euler = (0, 0, math.radians(90)); ob.location.z = 0.55
        b = FB(); shadow(b, ln, sp[1]); so = b.build('shadow_' + name, x + ln * 0.5, 1.6, sc); so.rotation_euler = (0, 0, math.radians(90))
        x += ln + 0.18
    # one seen from in front and above, to judge its roundness
    b = FB(); fish(b, FISH['perch'])
    ob = b.build('fish_perch_turned', -4.0, -2.2, sc); ob.scale = (0.8, 0.8, 0.8); ob.rotation_euler = (0, 0, math.radians(35)); ob.location.z = 0.4
    b = FB(); fish(b, FISH['catfish'])
    ob = b.build('fish_catfish_turned', -2.6, -2.2, sc); ob.scale = (0.8, 0.8, 0.8); ob.rotation_euler = (0, 0, math.radians(35)); ob.location.z = 0.4

build()
