# The sea's creatures (Scripts/SeaLife/SeaCreatureMeshes.cs): a turtle, a ray, a whale, a jellyfish, an octopus, a seahorse.
# The fish of the shoals are Fishing/FishMeshes.cs's. Game metres, y up, facing -Z; moving parts are built round their joint.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/seacreatures.py').read()). Its own scene ("SeaCreatures").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())
def D(a): return Vector((math.cos(a), 0, math.sin(a)))
Ink = hexc('#2a2320'); White = hexc('#fbf7ee')
def eye(b, p, r, side):
    b.sphere(p, r, Ink, 6, 8); b.sphere(Vector(p) + Vector((side * r * 0.55, r * 0.45, -r * 0.45)), r * 0.36, White, 5, 6)

# ---------------------------------------------------------------- turtle (shell about 1 m)
TSkin = hexc('#7fae6a'); TShell = hexc('#8a6a3e'); TPlate = hexc('#b98a4a'); TBelly = hexc('#efe0b0')
def turtle_body(b):
    b.lump((0, 0.05, 0), (0.44, 0.2, 0.56), TShell, 201, 2, 0.03, 0.1, None, 0.0, lambda d: (TPlate if math.sin(d.x * 5.2 + 0.4) * math.cos(d.z * 5.6) > -0.12 else None) if d.y > 0.12 else TBelly if d.y < -0.25 else TShell)
    b.stack.append(b.xf @ Matrix.Diagonal((0.86, 1, 1.08, 1))); b.turned((0, 0, 0), [(0.4, -0.05), (0.53, 0.0), (0.56, 0.02), (0.4, 0.12)], dark(TShell, 0.12), 14, 202); b.stack.pop()
    b.limb([(0, 0.04, -0.5), (0, 0.07, -0.66), (0, 0.1, -0.78)], [0.12, 0.1, 0.1], TSkin, 8, 203)
    b.lump((0, 0.11, -0.84), (0.125, 0.115, 0.15), TSkin, 204, 2, 0.03, 0.05, None, 0.0, lambda d: light(TSkin, 0.14) if d.y > 0.5 else None)
    b.lump((0, 0.08, -0.95), (0.07, 0.05, 0.06), light(TSkin, 0.2), 205, 1, 0.05)
    for s in (-1, 1): eye(b, (s * 0.095, 0.15, -0.9), 0.034, s)
    b.limb([(0, 0.0, 0.55), (0, 0.0, 0.72)], [0.06, 0.0], TSkin, 5, 206)
def turtle_flipper(b, s, front):
    """From its joint at the origin, out to the side."""
    L = 0.62 if front else 0.3; W = 0.13 if front else 0.11
    pts = [(0, 0), (0.25, 0.02), (0.6, 0.14), (1, 0.42)] if front else [(0, 0), (0.4, 0.1), (0.8, 0.3), (1, 0.5)]
    w = [0.7, 1.0, 0.85, 0.1]
    top = []; bot = []
    for (x, z), k in zip(pts, w):
        c = Vector((s * x * L, 0, z * L)); top.append((c + Vector((0, 0, -W * k)), c + UP * 0.035 * k, c + Vector((0, 0, W * k)), c - UP * 0.03 * k))
    for i in range(3):
        A = top[i]; B = top[i + 1]
        for j in range(4):
            c = TSkin if j < 2 else light(TSkin, 0.22); c = shade(c, (H(210 + i, j) - 0.5) * 0.12)
            b.tri(A[j], A[(j + 1) % 4], B[(j + 1) % 4], c); b.tri(A[j], B[(j + 1) % 4], B[j], c)

# ---------------------------------------------------------------- ray (2.4 m across)
RBack = hexc('#4a6a9a'); RBelly = hexc('#eef2f4')
def ray_half(b, s):
    """One side of a manta, from the middle out to its wingtip: rows along z, cut into strips by x."""
    n = 6
    def P(i, j):
        t = i / n; x = t * 1.2
        lead = -0.62 + 0.52 * t ** 1.5; trail = 0.52 - 0.42 * t ** 0.8 + 0.25 * t ** 4
        z = lead + (trail - lead) * j / 4
        th = 0.13 * (1 - t) ** 0.8 * math.sin(math.pi * min(1, max(0, (j / 4) * 0.9 + 0.08))) + 0.006
        return Vector((s * x, 0, z)), th
    for i in range(n):
        for j in range(4):
            for up in (1, -1):
                q = [(P(a, c)[0] + UP * up * P(a, c)[1]) for a, c in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
                col = (RBack if not (1 <= i <= 2 and j in (1,)) else light(RBack, 0.3)) if up > 0 else RBelly
                col = shade(col, (H(220 + i, j) - 0.5) * 0.1); b.tri(q[0], q[1], q[2], col); b.tri(q[0], q[2], q[3], col)
def ray_body(b):
    for s in (-1, 1):
        ray_half(b, s)
        b.limb([(s * 0.16, 0, -0.56), (s * 0.2, 0.0, -0.74), (s * 0.15, -0.03, -0.86)], [0.06, 0.05, 0], RBack, 5, 230)
        eye(b, (s * 0.24, 0.06, -0.5), 0.032, s)
    b.limb([(0, 0.02, 0.48), (0, 0.03, 0.9), (0, 0.0, 1.5), (0, 0.04, 2.0)], [0.06, 0.028, 0.014, 0.004], RBack, 5, 231)
    b.blade((0, 0.05, 0.42), (0, 0.2, 0.62), 0.07, RBack)

# ---------------------------------------------------------------- whale (about 11 m)
WBack = hexc('#4f7396'); WBelly = hexc('#e9eef0'); WGroove = hexc('#c3ced6')
WKeys = [(-5.2, 0.55, 0.5, -0.12), (-4.7, 1.15, 0.95, -0.08), (-3.6, 1.5, 1.3, 0), (-2.0, 1.62, 1.48, 0.02), (-0.4, 1.5, 1.42, 0.04), (1.2, 1.15, 1.15, 0.1), (2.6, 0.72, 0.78, 0.18), (3.7, 0.4, 0.46, 0.24), (4.4, 0.24, 0.22, 0.26)]
def whale_body(b, z0=-9, z1=9):
    n = 14; rings = []
    for z, w, h, y in WKeys:
        rings.append([Vector((math.sin(math.tau * j / n) * w, y - math.cos(math.tau * j / n) * h * (0.86 if math.cos(math.tau * j / n) > 0 else 1), z)) for j in range(n)])
    def col(i, j):
        low = min(j, n - 1 - j)   # 0 the belly .. 6 the back
        if low <= 1: return WGroove if j % 2 and i < 4 else WBelly
        if low == 2 and i < 5: return mix(WBelly, WBack, 0.35)
        return WBack
    for i in range(len(rings) - 1):
        for j in range(n):
            j1 = (j + 1) % n; c = shade(col(i, j), (H(240 + i, j) - 0.5) * 0.07 + 0.05 * (min(j, n - 1 - j) / 6 - 0.5))
            b.tri(rings[i][j], rings[i][j1], rings[i + 1][j1], c); b.tri(rings[i][j], rings[i + 1][j1], rings[i + 1][j], c)
    nose = Vector((0, -0.1, -5.5))
    for j in range(n): b.tri(nose, rings[0][j], rings[0][(j + 1) % n], col(0, j))
    for s in (-1, 1):   # the mouth's line, the eye, barnacles
        b.limb([(s * 0.3, -0.12, -5.34), (s * 1.05, -0.2, -4.72), (s * 1.42, -0.3, -3.7), (s * 1.5, -0.12, -3.25)], [0.035] * 4, dark(WBack, 0.3), 4, 250)
        b.lump((s * 1.49, 0.06, -3.15), (0.07, 0.15, 0.17), light(WBack, 0.18), 251, 1, 0.04); eye(b, (s * 1.56, 0.06, -3.2), 0.085, s)
        for k in range(5): b.lump((s * (0.5 + 0.5 * H(252, k)), 1.0 + 0.1 * H(253, k), -4.2 + 0.6 * k), 0.05 + 0.05 * H(254, k), hexc('#d9d2c0'), 255 + k, 0, 0.2)
    [b.tri((x, 1.2, 0.6), (0, 1.78, 1.75), (0, 1.0, 1.9), WBack) for x in (-0.16, 0.16)]; b.tri((-0.16, 1.2, 0.6), (0.16, 1.2, 0.6), (0, 1.78, 1.75), light(WBack, 0.1))   # the little fin on its back
def whale_fin(b, s):
    b.limb([(0, 0, 0), (s * 0.7, -0.12, 0.25), (s * 1.5, -0.2, 0.8), (s * 2.0, -0.2, 1.3)], [0.3, 0.36, 0.24, 0], WBack, 6, 261)
def whale_fluke(b):
    b.lump((0, 0, 0.05), (0.3, 0.25, 0.5), WBack, 262, 1, 0.04)
    for s in (-1, 1):
        o = [(0, 0.12), (0.9, 0.35), (1.75, 1.05), (1.15, 0.95), (0.4, 0.85), (0, 0.6)]; m = Vector((s * 0.7, 0, 0.6))
        for k in range(6):
            p = o[k]; q = o[(k + 1) % 6]
            for up in (1, -1): b.tri(m + UP * up * 0.1, (s * p[0], 0, p[1]), (s * q[0], 0, q[1]), shade(WBack if up > 0 else WBelly, (H(263, k) - 0.5) * 0.1))

# ---------------------------------------------------------------- jellyfish (bell 0.5 m; see-through in the game)
def jelly(b, c=hexc('#e6a8e8')):
    rows = [(0.0, 0.26), (0.13, 0.24), (0.22, 0.16), (0.26, 0.04), (0.24, -0.02), (0.18, 0.02), (0.0, 0.12)]
    b.turned((0, 0, 0), rows, c, 12, 270, lambda i: [light(c, 0.35), light(c, 0.22), c, dark(c, 0.06), light(c, 0.3), c, light(c, 0.3)][i], lambda j: 1 + 0.05 * (j % 2))
    for k in range(4):   # the frilly arms
        a = math.tau * k / 4; b.limb([D(a) * 0.05 + UP * 0.1, D(a) * 0.07 - UP * 0.15, D(a + 0.6) * 0.06 - UP * 0.36, D(a + 1.2) * 0.08 - UP * 0.6], [0.035, 0.045, 0.03, 0.005], light(c, 0.3), 4, 271 + k)
    for k in range(10):
        a = math.tau * k / 10; l = 0.7 + 0.4 * H(272, k); b.limb([D(a) * 0.235, D(a) * 0.25 - UP * l * 0.4, D(a + 0.2) * 0.22 - UP * l], [0.009, 0.007, 0.002], light(c, 0.15), 3, 275 + k)

# ---------------------------------------------------------------- octopus (sitting, about 0.8 m high)
OSkin = hexc('#e07a5a'); OPale = hexc('#f7c9b0')
def octo_head(b):
    b.lump((0, 0.52, 0.1), (0.27, 0.36, 0.31), OSkin, 280, 2, 0.04, 0.1, None, 0.0, lambda d: light(OSkin, 0.18) if H(281, int((d.x + 2) * 5) * 31 + int((d.y + 2) * 5) * 7 + int((d.z + 2) * 5)) > 0.8 else None)
    b.lump((0, 0.22, -0.03), (0.21, 0.17, 0.21), OSkin, 282, 1, 0.04)
    for s in (-1, 1):
        b.lump((s * 0.15, 0.36, -0.17), (0.085, 0.09, 0.08), light(OSkin, 0.08), 283, 1, 0.03); b.sphere((s * 0.165, 0.37, -0.215), 0.052, White, 7, 10)
        b.sphere((s * 0.17, 0.37, -0.25), 0.03, Ink, 6, 8)
def octo_arm(b, a, seed, up=False):
    d = D(a); side = D(a + math.pi / 2); k = 0.75 + 0.5 * H(seed, 1); w = (H(seed, 2) - 0.5) * 0.5
    p = [d * 0.1 + UP * 0.16, d * 0.28 + UP * 0.12, d * 0.5 * k + side * w * 0.4 + UP * 0.05, d * 0.75 * k + side * w * 0.9 + UP * 0.05, d * 0.9 * k + side * w * 1.5 + UP * 0.11, d * 0.84 * k + side * w * 1.9 + UP * 0.2]
    r = [0.11, 0.095, 0.075, 0.055, 0.035, 0]
    b.limb(p, r, OSkin, 6, seed)
    for i in range(1, 5):
        for s in (-1, 1): b.lump(p[i] + side * s * r[i] * 0.8 - UP * r[i] * 0.35, r[i] * 0.34, OPale, seed + i, 0, 0.0)

# ---------------------------------------------------------------- seahorse (0.35 m)
def seahorse(b, c=hexc('#f2c14e')):
    body = [(0, 0.05, 0.02), (0, 0.11, 0.05), (0, 0.17, 0.03), (0, 0.24, -0.01), (0, 0.3, 0.02), (0, 0.335, 0.0)]
    b.limb(body, [0.025, 0.042, 0.052, 0.04, 0.026, 0.028], c, 7, 290)
    tail = [Vector((0, 0.05 - 0.05 * t + 0.0, 0.02)) + Vector((0, math.sin(-t * 4.6) * 0.045 * (1 - 0.35 * t), (1 - math.cos(t * 4.6)) * -0.04)) for t in [i / 7 for i in range(8)]]
    b.limb(tail, [0.025 - 0.0032 * i for i in range(8)], c, 5, 291)
    b.lump((0, 0.35, -0.02), (0.033, 0.036, 0.045), c, 292, 1, 0.04); b.limb([(0, 0.345, -0.05), (0, 0.33, -0.115)], [0.016, 0.014], light(c, 0.12), 6, 293, None, light(c, 0.3))
    for s in (-1, 1): eye(b, (s * 0.03, 0.36, -0.035), 0.011, s)
    for k in range(4): b.limb([(0, 0.375 - 0.018 * k, 0.0 + 0.014 * k), (0, 0.4 - 0.02 * k, 0.018 + 0.016 * k)], [0.01, 0.001], light(c, 0.25), 4, 294 + k)
    b.blade((0, 0.2, 0.05), (0, 0.23, 0.13), 0.035, light(c, 0.3)); 
    for k in range(4): b.limb([(0, 0.11 + 0.035 * k, -0.005 - 0.004 * k), (0, 0.112 + 0.035 * k, -0.02 - 0.006 * k)], [0.012, 0.006], light(c, 0.2), 4, 297 + k)

def build():
    sc = sketch_scene('SeaCreatures', (14, 9, 14), (0.3, 0.6, 0.66), 'SeaBlue')
    def at(b, *m): b.stack.append(b.xf @ m[0]) if len(m) else None
    T = Matrix.Translation; tot = {}
    b = FB(); b.stack.append(T((0, 0.5, 0))); turtle_body(b)
    for s in (-1, 1):
        for f, p in ((True, (s * 0.36, 0.02, -0.36)), (False, (s * 0.3, 0, 0.42))): b.stack.append(b.xf @ T(p)); turtle_flipper(b, s, f); b.stack.pop()
    b.build('turtle', -3.4, 1.5, sc); print('turtle', b.tris)
    b = FB(); b.stack.append(T((0, 0.9, 0))); ray_body(b); b.build('ray', -0.6, 0.6, sc); print('ray', b.tris)
    b = FB(); jelly(b); b.stack; b.build('jelly', 2.0, 1.8, sc).location.z = 1.2; print('jelly', b.tris)
    b = FB(); octo_head(b)
    for k in range(8): octo_arm(b, math.tau * k / 8 + 0.2, 300 + k * 7)
    b.build('octopus', 3.9, 1.6, sc); print('octopus', b.tris)
    b = FB(); b.stack.append(Matrix.Scale(3, 4)); seahorse(b); b.build('seahorse_x3', 5.8, 1.8, sc); print('seahorse', b.tris)
    b = FB(); b.stack.append(T((0, 2.4, 0))); whale_body(b)
    for s in (-1, 1): b.stack.append(b.xf @ T((s * 1.3, -0.65, -2.0))); whale_fin(b, s); b.stack.pop()
    b.stack.append(b.xf @ T((0, 0.26, 4.3))); whale_fluke(b); b.stack.pop()
    ob = b.build('whale', 0, -5.5, sc); ob.rotation_euler = (0, 0, math.radians(-70)); print('whale', b.tris)
    b = FB(); b.capsule((0, 0.35, 0), (0, 1.15, 0), 0.22, hexc('#7fb6e0'), 10); b.sphere((0, 1.5, 0), 0.24, hexc('#f2c9a0'), 8, 12); b.build('figure', -5.2, 1.6, sc)
build()
