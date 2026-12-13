# Nerissa's shack on the beach (Scripts/Shack/ShackMeshes.cs): a deck of driftwood on stilts with a porch toward the sea
# (-Z), three walls of weathered planks with portholes, and an old boat turned over for a roof. Inside a mirror in a
# scallop shell, a tub of sea water, a shelf of jars and shells, a hammock; outside a lantern, a net with its corks, a
# string of shells under the eaves and a carved fishtail for a sign. Metres, y = 0 the ground under the middle, the deck
# at DECK. Run in Blender: exec(open('<repo>/tools/blender_sketch/shack.py').read()). Its own scene ("Shack"), on sand.
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Drift = [hexc(c) for c in ('#b9a78d', '#a8957b', '#c7b79d', '#9c8a72')]; DriftDark = hexc('#7d6c58')
Hull = [hexc(c) for c in ('#3f8f95', '#4a9ba0', '#37838b')]; HullRim = hexc('#f1e6cf'); Keel = hexc('#6b4129'); Barn = hexc('#8f6f4e')
Rope = hexc('#c9ab78'); Brass = hexc('#e0ad3e'); Cork = hexc('#c98b5a'); Net = hexc('#8d8a6d'); Glass = hexc('#bfe4ea'); Pearl = hexc('#fdf3ea')
Shells = [hexc(c) for c in ('#f7d9c4', '#f2b8a0', '#f6ece0', '#e8a6a0', '#d9c6e8')]; Water = hexc('#4fb6c4'); Canvas = hexc('#f1e6cf'); Iron = hexc('#4d4f57')
W, DP, PORCH, DECK, WALL = 4.8, 3.6, 1.7, 0.55, 2.15   # the room's width and depth, the porch, the deck over the ground, the walls

def plank(b, a, c, w, t, seed):
    b.beam(a, c, w, t, shade(Drift[int(H(seed, 1) * 4)], (H(seed, 2) - 0.5) * 0.12))

def deck(b):
    z0, z1 = -DP / 2 - PORCH, DP / 2; n = 18
    for k in range(n):   # boards across, their ends uneven
        z = lerp_(z0, z1, (k + 0.5) / n); e = 0.12 * H(11, k); f = 0.12 * H(12, k)
        plank(b, (-W / 2 - 0.12 - e, DECK - 0.035, z), (W / 2 + 0.12 + f, DECK - 0.035, z), (z1 - z0) / n - 0.018, 0.07, 100 + k)
    for x in (-W / 2 + 0.2, 0, W / 2 - 0.2): b.beam((x, DECK - 0.15, z0 + 0.05), (x, DECK - 0.15, z1 - 0.05), 0.14, 0.16, DriftDark)
    for i, x in enumerate((-W / 2 + 0.2, 0, W / 2 - 0.2)):
        for j, z in enumerate((z0 + 0.25, -DP / 2, 0.3, z1 - 0.25)):
            s = i * 7 + j; b.limb([(x + 0.06 * (H(s, 1) - .5), -1.3, z), (x, -0.2, z + 0.05 * (H(s, 2) - .5)), (x, DECK - 0.1, z)], [0.12, 0.11, 0.1], DriftDark, 7, 200 + s)
    for k in range(3):   # steps down to the sand
        y = DECK - 0.2 * (k + 1) + 0.0; z = z0 - 0.16 - 0.3 * k
        plank(b, (-0.75, y, z), (0.75, y, z), 0.3, 0.07, 130 + k)
    for x in (-0.66, 0.66): b.beam((x, DECK - 0.12, z0), (x, -0.35, z0 - 1.15), 0.08, 0.16, DriftDark)

def lerp_(a, b, t): return a + (b - a) * t

def wall(b, a, c, seed, hole=None):
    """Upright planks from a to c (on the deck), uneven at the top under the hull; a porthole left out at hole (along, up, r)."""
    a = Vector(a); c = Vector(c); d = c - a; L = d.length; d.normalize(); n = max(3, round(L / 0.24)); w = L / n
    for k in range(n):
        s = (k + 0.5) * w; p = a + d * s; top = WALL + 0.16 + 0.1 * H(seed, k); parts = [(0, top)]
        if hole:
            dx = abs(s - hole[0])
            if dx < hole[2] + w * 0.3:
                h = math.sqrt(max(0, hole[2] ** 2 - max(0, dx - w * 0.2) ** 2)); parts = [(0, hole[1] - h), (hole[1] + h, top)]
        for (y0, y1) in parts:
            b.stack.append(b.xf @ Matrix.Translation(p + UP * (DECK + (y0 + y1) / 2)) @ Matrix.Rotation(math.atan2(-d.z, d.x), 4, 'Y'))
            b.box((0, 0, 0), (w - 0.006, y1 - y0, 0.06), shade(Drift[int(H(seed, 50 + k) * 4)], (H(seed, 90 + k) - 0.5) * 0.12)); b.stack.pop()
    nrm = Vector((d.z, 0, -d.x))
    for y in (0.35, 1.75): b.beam(a + UP * (DECK + y) + nrm * 0.05, c + UP * (DECK + y) + nrm * 0.05, 0.11, 0.05, DriftDark)
    if hole:
        p = a + d * hole[0] + UP * (DECK + hole[1])
        b.tube([p + (d * math.cos(math.tau * i / 16) + UP * math.sin(math.tau * i / 16)) * (hole[2] + 0.01) for i in range(17)], 0.05, Brass, 6, False)
        b.beam(p - d * hole[2], p + d * hole[2], 0.03, 0.03, Brass); b.beam(p - UP * hole[2], p + UP * hole[2], 0.03, 0.03, Brass)

def walls(b):
    x, z0, z1 = W / 2, -DP / 2, DP / 2
    wall(b, (-x, 0, z1), (x, 0, z1), 300)
    wall(b, (-x, 0, z0), (-x, 0, z1), 320, (1.75, 1.2, 0.3)); wall(b, (x, 0, z1), (x, 0, z0), 340, (1.85, 1.2, 0.3))
    for s in (-1, 1):   # driftwood posts at the porch's corners and the room's, a branch left on
        for (z, r, k) in ((-DP / 2 - PORCH + 0.2, 0.1, 0), (-DP / 2, 0.11, 1)):
            q = 400 + s * 5 + k; p = Vector((s * (W / 2 - 0.02), DECK - 0.05, z)); t = p + Vector((0.1 * (H(q, 1) - .5), WALL + 0.12, 0.06 * (H(q, 2) - .5)))
            m = p.lerp(t, 0.5) + Vector((0.12 * (H(q, 3) - .5), 0, 0.1 * (H(q, 4) - .5))); b.limb([p, m, t], [r, r * 0.85, r * 0.9], Drift[k], 7, q)
            b.limb([p.lerp(t, 0.74), p.lerp(t, 0.86) + Vector((-s * 0.3, 0.05, 0)), p.lerp(t, 0.98) + Vector((-s * 0.5, 0.08, 0))], [0.05, 0.042, 0.03], Drift[k], 6, q + 1)

# the hull, keel up: u along it (-1 stern .. 1 bow), v from one gunwale over the keel to the other (-1..1)
HL, HB, HH_ = 3.55, 3.05, 1.35; HZ = -PORCH / 2 + 0.1
def hull(u, v, off=0.0):
    f = 1 - 0.9 * max(0, (u - 0.1) / 0.9) ** 2.6 if u > 0.1 else 1 - 0.22 * ((0.1 - u) / 1.1) ** 2
    a = v * math.pi / 2; y = (HH_ + off) * abs(math.cos(a)) ** 0.75 * (0.9 + 0.1 * f); z = (HB * f + off) * math.copysign(abs(math.sin(a)) ** 0.85, v)
    sheer = -0.16 * max(0, u) ** 2 * (1 - math.cos(a)) * 0  # (the rim lies level on the posts)
    return Vector((u * HL + 0.35 * max(0, u) ** 3 * (1 - abs(v)) * 0.6, DECK + WALL + 0.06 + y + sheer, HZ + z))
def roof(b):
    U, V_ = 14, 14
    for i in range(U):
        for j in range(V_):
            u0, u1 = i / U * 2 - 1, (i + 1) / U * 2 - 1; v0, v1 = j / V_ * 2 - 1, (j + 1) / V_ * 2 - 1
            row = min(j, V_ - 1 - j); c = HullRim if row == 0 else shade(Hull[row % 3], (H(500, i // 2 * 31 + j) - 0.5) * 0.12)
            lap = 0.035 if True else 0
            p = [hull(u0, v0, lap if v0 < 0 else 0), hull(u1, v0, lap if v0 < 0 else 0), hull(u1, v1, 0 if v1 <= 0 else lap), hull(u0, v1, 0 if v1 <= 0 else lap)]
            b.tri(p[0], p[1], p[2], c); b.tri(p[0], p[2], p[3], c)
            q = [hull(u, v, -0.07) for (u, v) in ((u0, v0), (u1, v0), (u1, v1), (u0, v1))]; ic = dark(Barn, 0.1 + 0.1 * H(501, i * 31 + j)); b.tri(q[0], q[2], q[1], ic); b.tri(q[0], q[3], q[2], ic)
    for k in range(V_):   # the transom: the flat stern
        v0, v1 = k / V_ * 2 - 1, (k + 1) / V_ * 2 - 1; m = Vector((-HL, DECK + WALL + 0.06, HZ)); b.tri(hull(-1, v0, 0.02), hull(-1, v1, 0.02), m, shade(Hull[0], (H(502, k) - .5) * .1))
    for s in (-1, 1): b.tube([hull(-1 + 2 * i / 14, s * 0.995, 0.02) + UP * 0.02 for i in range(15)], 0.07, Keel, 6)
    ks = [hull(-1 + 2 * i / 14, 0, 0.05) for i in range(15)]; b.limb(ks, [0.085] * 14 + [0.06], Keel, 5, 510)
    for u in (-0.6, -0.2, 0.2, 0.55): b.tube([hull(u, -0.98 + 1.96 * i / 10, -0.1) for i in range(11)], 0.045, Keel, 5)   # ribs inside
    for (u, v) in ((-0.35, -0.45), (0.3, -0.62)): # patches
        for du in (0,):
            p = hull(u, v, 0.05); q = hull(u + 0.13, v, 0.05); r = hull(u + 0.13, v + 0.12, 0.06); t = hull(u, v + 0.12, 0.06); b.tri(p, q, r, Drift[2]); b.tri(p, r, t, Drift[2])
    for k in range(7):   # barnacles
        b.lump(hull(-0.8 + 0.22 * k + 0.1 * H(520, k), -0.3 - 0.4 * H(521, k), 0.03), 0.05 + 0.03 * H(522, k), HullRim, 530 + k, 0, 0.2)

def scallop(b, c, r, col, rx=0.0, rz=0.0, ribs=7, thick=0.12):
    """A fan shell standing at c (its hinge), ribbed, facing -Z."""
    m = Matrix.Translation(Vector(c)) @ Matrix.Rotation(rz, 4, 'Z') @ Matrix.Rotation(rx, 4, 'X'); b.stack.append(b.xf @ m); n = ribs * 2; rows = 4
    def P(i, j):
        t = i / rows; a = lerp_(-1.25, 1.25, j / n); rib = 1 if j % 2 else -1; q = r * t * (1 + 0.05 * rib * t); return Vector((math.sin(a) * q, math.cos(a) * q, -r * thick * math.sin(math.pi * min(1, t * 0.8 + 0.1)) - 0.02 * r * rib * t))
    for i in range(rows):
        for j in range(n):
            cc = shade(mix(dark(col, 0.1), light(col, 0.2), i / rows), 0.06 * (1 if j % 2 else -1)); b.tri(P(i, j), P(i, j + 1), P(i + 1, j + 1), cc); b.tri(P(i, j), P(i + 1, j + 1), P(i + 1, j), cc)
    b.limb([(-0.22 * r, 0.02 * r, 0), (0.22 * r, 0.02 * r, 0)], [0.07 * r, 0.07 * r], dark(col, .12), 5, 540, col, col); b.stack.pop()

def mirror(b):   # against the back wall, on a driftwood dresser
    z = DP / 2 - 0.1; y = DECK
    b.round_box((0, y + 0.72, z - 0.22), (1.5, 0.08, 0.46), 0.03, Drift[2]); b.limb([(-0.6, y, z - 0.3), (-0.64, y + 0.7, z - 0.28)], [0.06, 0.05], Drift[1], 6, 551); b.limb([(0.6, y, z - 0.3), (0.63, y + 0.7, z - 0.28)], [0.06, 0.05], Drift[1], 6, 552)
    b.box((0, y + 0.5, z - 0.2), (1.2, 0.3, 0.36), Drift[0]); b.sphere((-0.28, y + 0.5, z - 0.4), 0.03, Brass); b.sphere((0.28, y + 0.5, z - 0.4), 0.03, Brass)
    scallop(b, (0, y + 0.82, z - 0.05), 0.92, Shells[1], 0.0, 0, 9, 0.06)
    b.ellipsoid((0, y + 1.28, z - 0.13), (0.3, 0.38, 0.03), Glass, 12, 24); b.tube([(0.31 * math.cos(math.tau * i / 28), y + 1.28 + 0.39 * math.sin(math.tau * i / 28), z - 0.145) for i in range(29)], 0.028, Pearl, 6, False)
    scallop(b, (-0.55, y + 0.77, z - 0.3), 0.14, Shells[4], 0.5); b.sphere((-0.4, y + 0.79, z - 0.33), 0.03, Pearl); b.sphere((0.42, y + 0.79, z - 0.3), 0.035, Pearl)
    b.cyl((0.58, y + 0.76, z - 0.22), (0.58, y + 0.92, z - 0.22), 0.05, 0.06, Glass, 10); b.limb([(0.58, y + 0.9, z - .22), (0.62, y + 1.1, z - .22), (0.56, y + 1.22, z - .24)], [0.014, 0.012, 0.004], hexc('#f2806b'), 5, 553)

def tub(b, c):
    c = Vector(c); R = 0.62; b.lathe(c, [(R * 0.86, 0), (R * 0.98, 0.25), (R, 0.52), (R - 0.06, 0.52), (R - 0.09, 0.3)], Barn, 20)
    for y in (0.12, 0.4): b.ring(c + UP * y, R * (0.95 if y < .2 else 1.0) + 0.012, 0.022, Iron, 22)
    b.cyl(c + UP * 0.40, c + UP * 0.42, R - 0.07, R - 0.07, Water, 22); b.tube([c + Vector((0.3 * math.cos(math.tau * i / 14), 0.43, 0.3 * math.sin(math.tau * i / 14))) for i in range(15)], 0.012, light(Water, .5), 5, False)
    b.round_box(c + Vector((R + 0.12, 0.28, 0.1)), (0.34, 0.06, 0.3), 0.02, Drift[2]); [b.limb([c + Vector((R + x, 0, z)), c + Vector((R + x, 0.27, z))], [0.03, 0.03], Drift[1], 5, 560) for x in (0.0, 0.24) for z in (0.0, 0.2)]
    b.round_box(c + Vector((R + 0.12, 0.34, 0.1)), (0.26, 0.05, 0.2), 0.02, Shells[4])   # a folded towel

def shelf(b, x, z):   # along the right wall: jars, shells, a starfish
    y = DECK
    for h in (0.95, 1.45):
        b.round_box((x, y + h, z), (0.28, 0.05, 1.2), 0.02, Drift[2])
        for k in range(5):
            q = int(h * 100) + k; p = Vector((x - 0.01, y + h + 0.025, z - 0.48 + 0.24 * k))
            if H(q, 1) < 0.45: b.cyl(p, p + UP * (0.13 + 0.08 * H(q, 2)), 0.055, 0.05, mix(Glass, Shells[int(H(q, 3) * 5)], 0.5), 10); b.cyl(p + UP * (0.13 + 0.08 * H(q, 2)), p + UP * (0.16 + 0.08 * H(q, 2)), 0.05, 0.045, Cork, 8)
            elif H(q, 1) < 0.8: b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Rotation(math.pi / 2, 4, 'Y')); scallop(b, (0, 0.01, 0), 0.11, Shells[int(H(q, 4) * 5)], 0.15); b.stack.pop()
            else: b.lump(p + UP * 0.06, 0.06, Shells[2], q, 1, 0.1)

def hammock(b):
    y = DECK; a = Vector((-W / 2 + 0.1, y + 1.35, 0.1)); c = Vector((-0.95, y + 1.35, DP / 2 - 0.1)); d = c - a; side = Vector((-d.z, 0, d.x)).normalized(); n = 12; g = []
    for i in range(n + 1):
        t = i / n; p = a + d * t - UP * (0.62 * 4 * t * (1 - t)); w = 0.42 * math.sin(math.pi * t) ** 0.6 + 0.02; g.append([p + side * w * s + UP * 0.16 * abs(s) ** 2 * math.sin(math.pi * t) for s in (-1, -.5, 0, .5, 1)])
    for i in range(n):
        for j in range(4):
            cc = Canvas if (i // 2) % 2 else Shells[3]; b.tri(g[i][j], g[i][j + 1], g[i + 1][j + 1], cc); b.tri(g[i][j], g[i + 1][j + 1], g[i + 1][j], cc)
    b.lump(g[10][2] + UP * 0.1, (0.2, 0.09, 0.16), Shells[4], 571, 1, 0.08)

def outside(b):
    f = -DP / 2 - PORCH + 0.2; y = DECK + WALL
    for k in range(16):   # shells and corks on strings along the eaves
        t = (k + 0.5) / 16; x = lerp_(-W / 2 + 0.15, W / 2 - 0.15, t); sag = 0.22 * 4 * ((t * 3) % 1) * (1 - (t * 3) % 1); top = Vector((x, y - 0.02 - sag, f - 0.1)); h = 0.1 + 0.16 * H(580, k)
        b.tube([top, top - UP * h], 0.006, Rope, 4)
        if k % 3 == 2: b.lump(top - UP * (h + 0.03), 0.045, Cork, 581 + k, 0, 0.1)
        else: scallop(b, top - UP * (h + 0.1), 0.1, Shells[k % 5], 0, 0.3 * (H(582, k) - .5), 4)
    b.tube([Vector((lerp_(-W / 2, W / 2, i / 36), y - 0.02 - 0.22 * 4 * ((i / 12) % 1) * (1 - (i / 12) % 1), f - 0.1)) for i in range(37)], 0.014, Rope, 5)
    # a lantern on the right post
    p = Vector((W / 2 - 0.45, y - 0.55, f)); b.tube([p + UP * 0.45, p + UP * 0.2], 0.01, Iron, 4); b.turned(p, [(0.02, 0.2), (0.1, 0.14), (0.1, 0.12)], Iron, 6, 590); b.turned(p, [(0.08, 0.12), (0.08, -0.08)], hexc('#ffe7a3'), 6, 591); b.turned(p, [(0.1, -0.08), (0.1, -0.11), (0.02, -0.13)], Iron, 6, 592)
    # the sign: a fishtail cut from a board, hung from the left branch
    q = Vector((-W / 2 + 0.62, y - 0.62, f - 0.05)); pts = [(0, 0.3), (0.07, 0.12), (0.05, -0.06), (0.12, -0.16), (0.26, -0.2), (0.3, -0.34), (0.12, -0.34), (0, -0.25), (-0.12, -0.34), (-0.3, -0.34), (-0.26, -0.2), (-0.12, -0.16), (-0.05, -0.06), (-0.07, 0.12)]
    b.stack.append(b.xf @ Matrix.Translation(q)); cc = (0, -0.08)
    for i in range(len(pts)):
        a_, c_ = pts[i], pts[(i + 1) % len(pts)]
        for z, col in ((-0.03, Hull[1]), (0.03, Hull[2])): b.tri((cc[0], cc[1], z), (*a_, z), (*c_, z), col)
        b.tri((*a_, -0.03), (*c_, -0.03), (*c_, 0.03), HullRim); b.tri((*a_, -0.03), (*c_, 0.03), (*a_, 0.03), HullRim)
    b.tube([(0, 0.3, 0), (0, 0.5, 0)], 0.01, Rope, 4); b.stack.pop()
    # a net over the side wall with its corks, and a coil of rope, a crab pot, a bucket on the porch
    for i in range(8):
        t = i / 7; b.tube([Vector((-W / 2 - 0.1 - 0.03 * math.sin(j * 2 + i), DECK + lerp_(1.95, 0.5 + 0.25 * math.sin(t * 5), j / 6), lerp_(-1.5, 0.0, t) + 0.1 * (j % 2))) for j in range(7)], 0.01, Net, 4)
    for j in range(5): b.tube([Vector((-W / 2 - 0.11, DECK + lerp_(1.95, 0.7, j / 5) - 0.08 * math.sin(math.pi * i / 7), lerp_(-1.5, 0.05, i / 7))) for i in range(8)], 0.01, Net, 4)
    for i in range(6): b.lump((-W / 2 - 0.14, DECK + 1.97, -1.45 + 0.28 * i), (0.05, 0.05, 0.08), [Cork, HullRim][i % 2], 600 + i, 0, 0.1)
    for k in range(4): b.ring((W / 2 - 0.5, DECK + 0.04 + 0.055 * k, -DP / 2 - 1.0), 0.22 - 0.02 * k, 0.035, Rope, 14)
    for (x, r) in ((0.95, -0.2), (1.3, 0.3)): b.stack.append(b.xf @ Matrix.Translation((x, 0.0, DP / 2 + 0.18)) @ Matrix.Rotation(r, 4, 'Z')); b.limb([(0, -0.1, 0), (0, 2.0, 0)], [0.03, 0.03], Drift[2], 6, 610); b.round_box((0, 2.2, 0), (0.2, 0.55, 0.04), 0.02, Hull[1]); b.stack.pop()

def rug(b):
    for k, (r, c) in enumerate(((0.95, Hull[1]), (0.78, HullRim), (0.6, Shells[1]), (0.36, HullRim))): b.cyl((0.35, DECK, -0.35), (0.35, DECK + 0.012 + 0.006 * k, -0.35), r, r, c, 22)

TUB = (-1.5, DECK, -1.0)
def build():
    sc = sketch_scene('Shack', (14, 10, 10), (0.75, 0.68, 0.5), 'SeaSand'); b = FB()
    deck(b); walls(b); roof(b); b.build('shell', 0, 0, sc); b = FB(); mirror(b); tub(b, TUB); shelf(b, W / 2 - 0.2, 0.55); hammock(b); rug(b); outside(b); b.build('things', 0, 0, sc)
    b = FB(); b.capsule((0.9, DECK + 0.3, -1.4), (0.9, DECK + 0.75, -1.4), 0.2, hexc('#7fb6e0'), 10); b.sphere((0.9, DECK + 1.12, -1.4), 0.28, hexc('#f2c9a0'), 8, 12); b.build('figure', 0, 0, sc)
build()
