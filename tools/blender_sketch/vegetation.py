# Vegetation sketches (game metres, y up): the chunky, faceted trees, bushes, ground cover, rocks and crops. Each plant
# here ports to NatureMeshes almost line by line (FB mirrors Scripts/Art/Faceted.cs).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/vegetation.py').read()). It builds its own scenes ("Vegetation",
# and "North" on white ground for what grows in the snowy north) and leaves the others alone.
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ------------------------------------------------------------------ palette (NatureMeshes)
Bark = hexc('#8a5a3a'); BarkDark = hexc('#6b4129'); WoodCut = hexc('#e2b77e'); WoodRing = hexc('#c8915e')
Moss = hexc('#7fb05a'); Leaf = hexc('#5fae4b'); LeafDark = hexc('#3f8a3a'); Stone = hexc('#a7a59f')
Birch = hexc('#f1ede2'); BirchMark = hexc('#3a3236'); Gold = hexc('#f2c14e'); White = hexc('#fbf7ee')
Wheat = hexc('#e8c46a'); Cabbage = hexc('#9ccc65'); CabbageDark = hexc('#6fa64a'); Pumpkin = hexc('#6fa03c')
Lavender = hexc('#9a7fd6'); LavenderLeaf = hexc('#8fae86'); Cattail = hexc('#7a4a2e'); Reed = hexc('#7fae58'); LilyPad = hexc('#5aa844')
Red = hexc('#e8483a')
Snow = hexc('#f4f7fa'); SnowEdge = hexc('#dbe6f2'); BarkCold = hexc('#5d4636'); ReedDry = hexc('#c9b98a')
def tint(t): return lambda v: tuple(t[i] * v for i in range(3))      # the per-instance tint times the mesh's grey

# ------------------------------------------------------------------ trees
def roots(b, r0, n, seed, col):
    for i in range(n):
        a = math.tau * i / n + H(seed, 300 + i) * 0.8; d = Vector((math.cos(a), 0, math.sin(a)))
        b.limb([d * r0 * 0.35 + UP * 0.5, d * (r0 + 0.2) + UP * 0.14, d * (r0 + 0.55) + UP * -0.14], [r0 * 0.42, r0 * 0.3, 0.03], col, 5, seed + i)

def crown(b, lumps, leaf, seed, far, rough=0.17):
    for i, (c, r, v) in enumerate(lumps): b.lump(c, r, leaf(v), seed * 100 + i, 0 if far else 1, rough)

def oak(b, leaf, far=False, fruit=None):
    """The broad tree of the lowlands: a kinked trunk with roots, two boughs, a crown of six clouds."""
    bark = P.Wood
    b.limb([(0, -0.3, 0), (0.04, 0.7, 0.02), (-0.08, 1.6, -0.02), (0.02, 2.5, 0.03), (0.05, 3.3, 0)], [0.36, 0.27, 0.23, 0.19, 0.1], bark, 4 if far else 7, 1)
    if not far:
        roots(b, 0.3, 4, 11, dark(bark, 0.05))
        b.limb([(-0.06, 1.7, 0), (0.7, 2.35, 0.25), (1.15, 2.8, 0.42)], [0.12, 0.085, 0.05], bark, 5, 2)
        b.limb([(0, 1.9, 0), (-0.6, 2.5, -0.2), (-1.05, 2.95, -0.32)], [0.11, 0.08, 0.05], bark, 5, 3)
    lumps = [((0, 3.75, 0), (1.7, 1.15, 1.6), 0.88), ((1.2, 3.05, 0.45), (1.15, 0.82, 1.05), 0.78), ((-1.15, 3.15, -0.35), (1.2, 0.85, 1.1), 0.84),
             ((0.15, 4.65, -0.15), (1.1, 0.78, 1.0), 1.0), ((-0.25, 3.2, 1.15), (1.0, 0.72, 0.9), 0.8), ((0.3, 3.3, -1.2), (0.95, 0.7, 0.9), 0.92)]
    crown(b, lumps, leaf, 21, far)
    if fruit:
        rnd = random.Random(6)
        for i in range(5 if far else 11):
            c, r, _ = lumps[rnd.randrange(len(lumps))]; a = rnd.uniform(0, math.tau); el = rnd.uniform(-0.5, 0.5)
            p = Vector(c) + Vector((math.cos(a) * math.cos(el) * r[0], math.sin(el) * r[1], math.sin(a) * math.cos(el) * r[2])) * 1.02
            b.lump(p, 0.2 if far else 0.15, fruit, 400 + i, 0, 0.05)

def poplar(b, leaf, far=False):
    """A tall column of stacked clouds on a short trunk."""
    bark = dark(P.Wood, 0.06)
    b.limb([(0, -0.3, 0), (0.03, 0.8, 0), (0, 1.9, 0.02)], [0.27, 0.2, 0.15], bark, 4 if far else 6, 5)
    if not far: roots(b, 0.22, 3, 12, dark(bark, 0.05))
    ws = [0.85, 1.08, 1.12, 1.02, 0.9, 0.76, 0.6, 0.42]; lumps = []
    for i, w in enumerate(ws):
        a = i * 2.4; d = 0.26 * w
        lumps.append(((math.cos(a) * d, 1.75 + i * 0.6, math.sin(a) * d), (w * 0.82, 0.6, w * 0.82), 0.8 + 0.2 * i / 7))
    crown(b, lumps, leaf, 22, far, 0.15)

def umbrella(b, leaf, far=False):
    """A leaning trunk that forks into three boughs, each carrying a wide flat cloud."""
    bark = P.Wood
    b.limb([(0, -0.3, 0), (0.16, 0.9, 0), (0.05, 1.9, 0.05)], [0.33, 0.23, 0.18], bark, 4 if far else 7, 6)
    forks = [[(0.05, 1.9, 0.05), (0.6, 2.7, 0.2), (0.9, 3.5, 0.25)], [(0.05, 1.9, 0.05), (-0.55, 2.55, -0.2), (-1.0, 3.05, -0.3)], [(0.05, 1.9, 0.05), (0.0, 3.0, -0.12), (-0.08, 4.2, -0.05)]]
    for i, f in enumerate(forks): b.limb(f, [0.15, 0.1, 0.06], bark, 4 if far else 5, 7 + i)
    if not far: roots(b, 0.27, 4, 13, dark(bark, 0.05))
    lumps = [((0.9, 3.75, 0.25), (1.55, 0.62, 1.35), 0.9), ((-1.0, 3.25, -0.3), (1.35, 0.56, 1.2), 0.8), ((-0.1, 4.55, -0.05), (1.45, 0.64, 1.3), 1.0),
             ((0.2, 2.95, 1.0), (0.9, 0.45, 0.85), 0.78), ((-0.3, 3.95, 0.95), (0.8, 0.42, 0.75), 0.92)]
    crown(b, lumps, leaf, 23, far, 0.2)

def birch(b, leaf, far=False):
    """A slim white trunk with dark bands and small, airy clouds up its length."""
    path = [(0, -0.3, 0), (0.05, 1.2, 0), (-0.04, 2.6, 0.03), (0.06, 3.9, 0), (0.03, 4.9, 0)]; rs = [0.19, 0.15, 0.12, 0.08, 0.04]
    b.limb(path, rs, Birch, 4 if far else 6, 8)
    if not far:
        rnd = random.Random(1)
        for i in range(8):
            y = 0.3 + i * 0.42 + rnd.uniform(-0.1, 0.1); a = rnd.uniform(0, math.tau); r = 0.185 - y * 0.027
            with b.push((0.03 * math.sin(y), y, 0), yaw=math.degrees(a)): b.box((0, 0, r), (rnd.uniform(0.1, 0.18), 0.045, 0.03), BirchMark)
        b.limb([(0, 2.5, 0), (0.45, 3.2, 0.12), (0.7, 3.6, 0.2)], [0.06, 0.045, 0.03], Birch, 4, 9)
        b.limb([(0, 2.9, 0), (-0.4, 3.5, -0.15), (-0.65, 3.85, -0.25)], [0.055, 0.04, 0.03], Birch, 4, 10)
    lumps = [((0.05, 4.7, 0), (0.85, 0.95, 0.8), 1.0), ((0.72, 3.75, 0.2), (0.72, 0.62, 0.68), 0.86), ((-0.68, 4.0, -0.25), (0.7, 0.65, 0.68), 0.92),
             ((0.1, 3.35, -0.65), (0.62, 0.52, 0.6), 0.8), ((-0.2, 3.1, 0.62), (0.6, 0.5, 0.58), 0.84)]
    crown(b, lumps, leaf, 24, far, 0.18)

def snowy(b, far, snow, yt, rt, yb, rb, top, low, sides, yaw, droop, seed, cover=0.62):
    """One tier of a conifer, under snow in the north: near, the snow lies on it as a layer of its own; far, the tier
    just runs from white at the trunk to green at its tips."""
    if snow and far: b.tier((0, 0, 0), yt, rt, yb, rb, Snow, low, sides, yaw, droop, seed, False)
    else:
        b.tier((0, 0, 0), yt, rt, yb, rb, top, low, sides, yaw, droop, seed, not far)
        if snow: b.snow_tier((0, 0, 0), yt, rt, yb, rb, Snow, SnowEdge, sides, yaw, droop, seed, cover)

def fir(b, leaf, far=False, snow=False):
    """The conifer: four tiers of creased, drooping boughs."""
    b.limb([(0, -0.3, 0), (0, 1.3, 0)], [0.3, 0.2], P.WoodDark, 4 if far else 6, 14)
    tiers = [(2.7, 0.5, 1.0, 1.75), (3.75, 0.4, 2.2, 1.42), (4.8, 0.28, 3.4, 1.08), (6.0, 0.0, 4.5, 0.74)]
    for i, (yt, rt, yb, rb) in enumerate(tiers):
        snowy(b, far, snow, yt, rt, yb, rb, leaf(0.9 + 0.033 * i), leaf(0.66 + 0.05 * i), 7, i * 0.45, 0.3 - i * 0.04, 30 + i)

def spruce(b, leaf, far=False, snow=True):
    """The spruce of the north: a slim spire of six tiers, their boughs hanging low under the snow."""
    b.limb([(0, -0.3, 0), (0.02, 1.2, 0)], [0.26, 0.17], BarkCold, 4 if far else 6, 16)
    tiers = [(2.6, 0.38, 0.9, 1.3), (3.7, 0.32, 2.0, 1.12), (4.8, 0.26, 3.1, 0.94), (5.9, 0.2, 4.2, 0.76), (7.0, 0.12, 5.3, 0.58), (8.3, 0.0, 6.4, 0.42)]
    for i, (yt, rt, yb, rb) in enumerate(tiers):
        snowy(b, far, snow, yt, rt, yb, rb, leaf(0.86 + 0.028 * i), leaf(0.62 + 0.04 * i), 6, i * 0.55, 0.42 - i * 0.04, 110 + i, 0.66)

def pine_tall(b, leaf, far=False, snow=False):
    """A tall bare trunk with snapped stubs, its boughs only near the top."""
    bark = hexc('#a5694a')
    b.limb([(0, -0.3, 0), (0.05, 2.5, 0.02), (-0.04, 5.2, 0), (0.02, 7.6, 0.02), (0, 8.9, 0)], [0.27, 0.2, 0.15, 0.09, 0.0], bark, 4 if far else 6, 15)
    if not far:
        rnd = random.Random(4)
        for i in range(5):
            y = 1.6 + i * 0.85; a = rnd.uniform(0, math.tau); d = Vector((math.cos(a), 0, math.sin(a)))
            b.limb([d * 0.12 + UP * y, d * rnd.uniform(0.5, 0.8) + UP * (y + rnd.uniform(0.1, 0.3))], [0.05, 0.0], bark, 4, 40 + i)
    tufts = [(5.3, 0.14, 4.6, 0.95, 0.5, 0.74), (6.5, 0.12, 5.7, 1.15, 0.0, 0.8), (7.6, 0.1, 6.8, 0.95, 0.9, 0.86), (8.9, 0.0, 7.8, 0.62, 0.3, 0.92)]
    for i, (yt, rt, yb, rb, yaw, v) in enumerate(tufts):
        snowy(b, far, snow, yt, rt, yb, rb, leaf(v + 0.06), leaf(v - 0.08), 6, yaw, 0.32, 60 + i, 0.7)

def bare_tree(b, far=False, snow=True):
    """A leafless tree in winter: a dark, kinked trunk, five crooked boughs with twigs, snow lying on them."""
    bark = BarkCold
    b.limb([(0, -0.3, 0), (0.05, 0.9, 0.02), (-0.07, 1.9, -0.03), (0.03, 2.9, 0.02), (0.0, 3.5, 0.0)], [0.34, 0.26, 0.21, 0.16, 0.1], bark, 4 if far else 7, 17)
    if not far: roots(b, 0.28, 4, 18, dark(bark, 0.05))
    boughs = [((-0.05, 2.0, 0), (0.95, 2.75, 0.3), (1.5, 3.7, 0.45)), ((0, 2.3, 0), (-0.85, 3.0, -0.4), (-1.3, 4.0, -0.75)), ((0.02, 2.8, 0), (0.3, 3.7, -0.9), (0.55, 4.7, -1.35)),
              ((0, 3.0, 0), (-0.45, 3.9, 0.85), (-0.6, 4.9, 1.3)), ((0, 3.4, 0), (0.12, 4.5, 0.1), (-0.05, 5.6, 0.05))]
    rnd = random.Random(7)
    for i, pts in enumerate(boughs):
        p0, p1, p2 = [Vector(p) for p in pts]
        b.limb([p0, p1, p2], [0.12, 0.08, 0.03], bark, 3 if far else 5, 20 + i)
        if far: continue
        # two twigs off each bough
        for k in range(2):
            t = 0.45 + 0.4 * k; at = p1.lerp(p2, t); a = rnd.uniform(0, math.tau)
            out = Vector((math.cos(a), 0, math.sin(a))) * rnd.uniform(0.35, 0.6) + UP * rnd.uniform(0.35, 0.7)
            b.limb([at, at + out], [0.04, 0.0], bark, 3, 40 + i * 2 + k)
        if snow:
            b.lump(p1 + UP * 0.1, (0.3, 0.09, 0.2), Snow, 300 + i, 0, 0.18)
            b.lump(p1.lerp(p2, 0.55) + UP * 0.07, (0.2, 0.07, 0.15), Snow, 320 + i, 0, 0.18)
    if snow and not far: b.lump((0.0, 2.05, 0.0), (0.3, 0.1, 0.28), Snow, 340, 0, 0.18)

# ------------------------------------------------------------------ distant trees
def tree_distant(b, shape, leaf, snow=False):
    """The third, distant version of a tree (past the far one): a few dozen faces in the far tree's outline. A broad
    crown is one lump round all its clouds, a conifer two tiers round all of its, on a trunk of three sides; the bare
    tree its trunk and five straight boughs."""
    b.stack.append(b.xf @ Matrix.Scale(0.97, 4))
    def crown_(x0, x1, y0, y1, z0, z1, v, seed):
        b.lump(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), ((x1 - x0) * 0.49, (y1 - y0) * 0.49, (z1 - z0) * 0.49), leaf(v), seed, 0, 0.1)
    def spire(top, mid, r_mid, bottom, r_bottom, v_top, v_low, sides=5):
        hi = Snow if snow else leaf(v_top)
        b.tier((0, 0, 0), top, 0, mid, r_mid, hi, leaf(v_low + 0.05), sides, 0, 0.15, 70, False)
        b.tier((0, 0, 0), mid + (top - mid) * 0.35, r_mid * 0.4, bottom, r_bottom, hi, leaf(v_low), sides, 0.5, 0.25, 71, False)
    if shape == 'oak':
        b.limb([(0, -0.3, 0), (0.03, 3.0, 0)], [0.32, 0.16], P.Wood, 3, 1); crown_(-2.35, 2.35, 2.2, 5.43, -2.1, 2.05, 0.87, 21)
    elif shape == 'poplar':
        b.limb([(0, -0.3, 0), (0, 1.9, 0)], [0.25, 0.15], dark(P.Wood, 0.06), 3, 5); crown_(-1.15, 1.15, 1.15, 6.55, -1.15, 1.15, 0.9, 22)
    elif shape == 'umbrella':
        b.limb([(0, -0.3, 0), (0.1, 2.6, 0.05)], [0.3, 0.15], P.Wood, 3, 6); crown_(-2.4, 2.45, 2.5, 5.2, -1.55, 1.95, 0.88, 23)
    elif shape == 'birch':
        b.limb([(0, -0.3, 0), (0.03, 3.6, 0)], [0.17, 0.08], Birch, 3, 8); crown_(-1.4, 1.45, 2.6, 5.65, -1.25, 1.2, 0.9, 24)
    elif shape == 'fir':
        spire(6.0, 3.4, 1.3, 0.75, 1.75, 0.98, 0.7)
    elif shape == 'spruce':
        b.limb([(0, -0.3, 0), (0, 1.0, 0)], [0.24, 0.17], BarkCold, 3, 16); spire(8.3, 3.6, 0.95, 0.55, 1.32, 0.97, 0.66)
    elif shape == 'bare':
        b.limb([(0, -0.3, 0), (0.05, 1.9, 0), (0, 3.5, 0)], [0.32, 0.2, 0.1], BarkCold, 3, 17)
        for p0, p2 in [((-0.05, 2.0, 0), (1.5, 3.7, 0.45)), ((0, 2.3, 0), (-1.3, 4.0, -0.75)), ((0.02, 2.8, 0), (0.55, 4.7, -1.35)), ((0, 3.0, 0), (-0.6, 4.9, 1.3)), ((0, 3.4, 0), (-0.05, 5.6, 0.05))]:
            b.limb([p0, p2], [0.11, 0.04], mix(BarkCold, Snow, 0.25) if snow else BarkCold, 3, 20)
    else:   # the tall pine: its long bare trunk, the tufts at the top
        b.limb([(0, -0.3, 0), (0, 8.0, 0)], [0.26, 0.08], hexc('#a5694a'), 3, 15); spire(8.9, 6.6, 0.9, 4.35, 1.12, 0.98, 0.72)
    b.pop()

# ------------------------------------------------------------------ shrubs
def far_buried(lumps, self):
    """For a shrub's far version: a point under the ground or inside another of its clumps (shrunk a little)."""
    def f(p):
        if p.y < 0.03: return True
        for j, (c, r) in enumerate(lumps):
            if j != self and ((p.x - c[0]) / (r[0] * 0.8)) ** 2 + ((p.y - c[1]) / (r[1] * 0.8)) ** 2 + ((p.z - c[2]) / (r[2] * 0.8)) ** 2 < 1: return True
        return False
    return f

def bush(b, col, seed, dots=None, snow=False, far=False):
    """far: the low-detail version that is always drawn, as the far trees are: the same clumps with 20 faces each (so it
    lies inside the near one), less the faces hidden in the other clumps or under the ground; the berries or the
    blossom are a face of every other clump in their colour."""
    rnd = random.Random(seed); clumps = []; n = 6
    for i in range(n):
        a = math.tau * i / n + rnd.uniform(-0.2, 0.2); d = rnd.uniform(0.38, 0.48); r = rnd.uniform(0.32, 0.4)
        clumps.append((Vector((math.cos(a) * d, r * 0.72, math.sin(a) * d)), (r, r * 0.92, r)))
    for i in range(3):
        a = math.tau * i / 3 + rnd.uniform(0.2, 0.7); d = rnd.uniform(0.14, 0.2); r = rnd.uniform(0.27, 0.33)
        clumps.append((Vector((math.cos(a) * d, 0.52 + rnd.uniform(-0.03, 0.04), math.sin(a) * d)), (r, r * 0.88, r)))
    for i, (c, r) in enumerate(clumps):
        cc = light(col, 0.03 + 0.03 * (i - n)) if i >= n else dark(col, 0.07) if i % 2 == 0 else dark(col, 0.01)
        if snow and i >= n: cc = Snow       # the tufts on top are snow
        ds = []
        if dots:
            for k in range(2):
                a = rnd.uniform(0, math.tau); el = rnd.uniform(0.1, 1.1)
                ds.append((Vector((math.cos(a) * math.cos(el), math.sin(el), math.sin(a) * math.cos(el))), light(dots, rnd.uniform(-0.05, 0.1))))
        if not far:
            b.lump(c, r, cc, seed * 50 + i, 1, 0.2)
            for k, (dr, dc) in enumerate(ds): b.lump(c + Vector((dr.x * r[0], dr.y * r[1], dr.z * r[2])), 0.065, dc, seed * 9 + i * 2 + k, 0, 0.05)
            continue
        dotted = (lambda fn, d=ds[0], base=cc: d[1] if fn.dot(d[0]) > 0.86 else base) if ds and i % 2 == 0 else None
        b.lump(c, r, cc, seed * 50 + i, 0, 0.2, color_at=dotted, buried=far_buried(clumps, i))

def far_lumps(b, lumps, seed0, far):
    """A shrub's clumps (seeds from seed0 on): near with 80 faces each, far with 20 less the buried ones."""
    for i, (c, r, col) in enumerate(lumps):
        if far: b.lump(c, r, col, seed0 + i, 0, 0.2, buried=far_buried([(l[0], l[1]) for l in lumps], i))
        else: b.lump(c, r, col, seed0 + i, 1, 0.2)

def tall_bush(b, col, far=False):
    b.limb([(0, 0, 0), (0.02, 0.55, 0)], [0.1, 0.07], Bark, 4 if far else 5, 1)
    far_lumps(b, [((0, 0.72, 0), (0.6, 0.5, 0.58), col), ((0.06, 1.3, 0.02), (0.44, 0.45, 0.42), light(col, 0.07)),
                  ((0.36, 0.52, -0.2), (0.36, 0.3, 0.34), dark(col, 0.06)), ((-0.3, 0.95, 0.18), (0.32, 0.3, 0.3), dark(col, 0.02))], 71, far)

def sapling(b, col, far=False):
    b.limb([(0, 0, 0), (0.04, 0.6, 0), (-0.02, 1.1, 0.02)], [0.06, 0.045, 0.03], Bark, 3 if far else 5, 2)
    if not far: b.limb([(0.02, 0.6, 0), (0.25, 0.9, 0.1)], [0.03, 0.02], Bark, 4, 3)
    far_lumps(b, [((0, 1.28, 0), (0.42, 0.4, 0.4), col), ((0.3, 1.0, 0.12), (0.26, 0.26, 0.26), dark(col, 0.06)), ((-0.2, 1.02, -0.12), (0.25, 0.25, 0.25), light(col, 0.06))], 81, far)

# ------------------------------------------------------------------ ground cover
def grass_patch(b, seed, c, tufts=6, r=0.85, h=0.4):
    rnd = random.Random(seed)
    for t in range(tufts):
        a0 = rnd.uniform(0, math.tau); d0 = 0 if t == 0 else rnd.uniform(0.3, 1) * r
        cen = Vector((math.cos(a0) * d0, 0, math.sin(a0) * d0)); col = light(c, rnd.uniform(0.0, 0.08)) if rnd.random() < 0.5 else dark(c, rnd.uniform(0, 0.06))
        n = rnd.randint(4, 5)
        for i in range(n):
            a = i * math.tau / n + rnd.uniform(-0.3, 0.3); hh = h * rnd.uniform(0.7, 1.25); lean = rnd.uniform(0.1, 0.2)
            p = cen + Vector((math.cos(a) * 0.05, -0.02, math.sin(a) * 0.05))
            b.blade(p, p + Vector((math.cos(a) * lean, hh, math.sin(a) * lean)), rnd.uniform(0.05, 0.07), dark(col, 0.08), 0.0, 1, light(col, 0.1))

def tall_grass(b, seed, c):
    rnd = random.Random(seed)
    for i in range(10):
        a = rnd.uniform(0, math.tau); d = rnd.uniform(0, 0.25); p = Vector((math.cos(a) * d, -0.02, math.sin(a) * d)); h = rnd.uniform(0.5, 0.9); ln = rnd.uniform(0.12, 0.32)
        col = light(c, rnd.uniform(0, 0.1)) if i % 2 else dark(c, rnd.uniform(0, 0.06))
        b.blade(p, p + Vector((math.cos(a) * ln, h, math.sin(a) * ln)), rnd.uniform(0.05, 0.07), dark(col, 0.08), 0.12, 2, light(col, 0.12))
    for i in range(3):
        a = rnd.uniform(0, math.tau); p = Vector((math.cos(a) * 0.1, 0, math.sin(a) * 0.1)); top = p + Vector((math.cos(a) * 0.12, rnd.uniform(0.85, 1.05), math.sin(a) * 0.12))
        b.limb([p, top], [0.014, 0.01], dark(c, 0.1), 3, i)
        b.turned(top, [(0, -0.02), (0.04, 0.05), (0, 0.2)], hexc('#b8c46a'), 4, i)

def fern(b, seed, c):
    rnd = random.Random(seed); n = 8
    for i in range(n):
        a = i * math.tau / n + rnd.uniform(-0.25, 0.25); ln = rnd.uniform(0.55, 0.8); col = light(c, rnd.uniform(0, 0.06)) if i % 2 else dark(c, rnd.uniform(0, 0.08))
        b.blade((0, 0.03, 0), (math.cos(a) * ln, rnd.uniform(0.12, 0.3), math.sin(a) * ln), 0.13, dark(col, 0.06), 0.42, 3, light(col, 0.12), 0.25)
    b.lump((0, 0.05, 0), 0.08, dark(c, 0.2), 5, 0)

def flower_stem(b, p, top, i):
    b.limb([p, top], [0.024, 0.016], LeafDark, 3, i)

def wildflowers(b, shape, seed, head):
    rnd = random.Random(seed * 31 + shape); n = {1: 10, 2: 11}.get(shape, 9)
    for i in range(n):
        a = rnd.uniform(0, math.tau); r = math.sqrt(rnd.random()) * 0.75; p = Vector((math.cos(a) * r, -0.02, math.sin(a) * r))
        h = rnd.uniform(0.45, 0.7) if shape == 1 else rnd.uniform(0.28, 0.45) if shape == 2 else rnd.uniform(0.32, 0.52)
        top = p + Vector((rnd.uniform(-0.05, 0.05), h, rnd.uniform(-0.05, 0.05))); flower_stem(b, p, top, i)
        hc = light(head, rnd.uniform(0, 0.08)) if i % 2 else dark(head, rnd.uniform(0, 0.06))
        if shape == 0: b.petals(top, 0.17, 6, hc, Gold, 0.25, rnd.uniform(0, 1))
        elif shape == 1: b.turned(top, [(0, -0.05), (0.07, 0.04), (0.05, 0.15), (0, 0.32)], hc, 4, i, twist=0.5)
        else:
            b.turned(top, [(0, -0.01), (0.075, 0.04), (0.095, 0.13), (0.055, 0.17)], hc, 5, i)     # a tulip's cup
            b.petals(top + UP * 0.13, 0.045, 5, dark(Gold, 0.2), None, 0.2)
        if i % 2 == 0: b.blade(p + UP * 0.02, p + Vector((math.cos(a + 1) * 0.14, h * 0.45, math.sin(a + 1) * 0.14)), 0.035, Leaf, 0.15, 1)

def flower_patch(b, c, seed):
    rnd = random.Random(seed)
    for i in range(7):
        a = rnd.uniform(0, math.tau); r = rnd.random() * 0.7; p = Vector((math.cos(a) * r, 0, math.sin(a) * r)); h = 0.22 + rnd.random() * 0.2
        flower_stem(b, p, p + UP * h, i); b.petals(p + UP * h, 0.15, 5, c, Gold, 0.4, rnd.uniform(0, 1), 0.95)
        b.blade(p + UP * 0.02, p + Vector((math.cos(a) * 0.12, h * 0.5, math.sin(a) * 0.12)), 0.04, Leaf, 0.15, 1)

def clover(b, seed):
    rnd = random.Random(seed); g = hexc('#4f9e48')
    for i in range(11):
        a = rnd.uniform(0, math.tau); r = math.sqrt(rnd.random()) * 0.5
        b.petals((math.cos(a) * r, rnd.uniform(0.03, 0.08), math.sin(a) * r), 0.09, 3, light(g, rnd.uniform(0, 0.1)), None, 0.1, rnd.uniform(0, 2), 1.25)
    for i in range(4):
        a = rnd.uniform(0, math.tau); r = rnd.uniform(0, 0.4); p = Vector((math.cos(a) * r, 0, math.sin(a) * r))
        b.limb([p, p + UP * 0.14], [0.01, 0.01], LeafDark, 3, i); b.lump(p + UP * 0.17, 0.04, White if i % 2 == 0 else hexc('#f3a6b8'), 90 + i, 0, 0.1)

def reeds(b, seed, cattails=True, reed=Reed):
    rnd = random.Random(seed)
    for i in range(11):
        a = rnd.uniform(0, math.tau); d = rnd.uniform(0, 0.35); p = Vector((math.cos(a) * d, -0.1, math.sin(a) * d)); h = rnd.uniform(0.9, 1.5); ln = rnd.uniform(0.1, 0.45)
        col = light(reed, rnd.uniform(0, 0.08)) if i % 2 else dark(reed, rnd.uniform(0, 0.08))
        b.blade(p, p + Vector((math.cos(a) * ln, h, math.sin(a) * ln)), rnd.uniform(0.04, 0.055), dark(col, 0.08), rnd.uniform(0.08, 0.22), 2, light(col, 0.15))
    if cattails:
        for i in range(4):
            a = rnd.uniform(0, math.tau); d = rnd.uniform(0, 0.25); p = Vector((math.cos(a) * d, -0.1, math.sin(a) * d))
            top = p + Vector((rnd.uniform(-0.05, 0.05), rnd.uniform(1.2, 1.6), rnd.uniform(-0.05, 0.05)))
            b.limb([p, top], [0.016, 0.01], dark(reed, 0.15), 3, i)
            b.turned(top, [(0, -0.26), (0.05, -0.22), (0.05, -0.03), (0.012, 0.0), (0, 0.1)], Cattail, 5, i)

def lily_pads(b, seed):
    rnd = random.Random(seed); n = rnd.randint(3, 5); flower = rnd.random() < 0.55
    for i in range(n):
        a = rnd.uniform(0, math.tau); d = 0 if i == 0 else rnd.uniform(0.5, 1.1); p = Vector((math.cos(a) * d, 0.02, math.sin(a) * d)); r = rnd.uniform(0.22, 0.4)
        col = light(LilyPad, rnd.uniform(0, 0.08)) if i % 2 else dark(LilyPad, rnd.uniform(0, 0.06)); na = rnd.uniform(0, math.tau); k = 9
        for j in range(k - 1):       # a nine-sided pad, one wedge missing: the notch
            a0 = na + math.tau * (j + 0.5) / k; a1 = na + math.tau * (j + 1.5) / k
            b.tri(p, p + Vector((math.cos(a0) * r, 0, math.sin(a0) * r)), p + Vector((math.cos(a1) * r, 0, math.sin(a1) * r)), dark(col, 0.1), light(col, 0.03 * (j % 2)), light(col, 0.03 * (j % 2)))
    if flower:
        pink = hexc('#f6b6cc') if rnd.random() < 0.5 else White
        b.petals((0, 0.03, 0), 0.15, 6, pink, None, 0.45, 0.0, 0.9); b.petals((0, 0.05, 0), 0.1, 5, light(pink, 0.3), Gold, 0.9, 0.5, 0.9)

# ------------------------------------------------------------------ dead wood, stones, mushrooms
def mushroom_one(b, p, h, r, cap, seed, spots=True):
    p = Vector(p)
    b.turned(p, [(r * 0.42, 0), (r * 0.3, h * 0.6), (r * 0.34, h)], White, 5, seed)
    b.turned(p + UP * h, [(r * 0.34, -0.01), (r, 0.0), (r * 0.9, r * 0.32), (r * 0.5, r * 0.62), (0, r * 0.74)], cap, 7, seed, row_color=lambda i: light(cap, 0.25) if i == 0 else cap, wobble=0.08)
    if spots:
        for k in range(3):
            a = H(seed, 20 + k) * math.tau; b.lump(p + Vector((math.cos(a) * r * 0.55, h + r * 0.5, math.sin(a) * r * 0.55)), r * 0.16, White, seed + k, 0, 0.1)

def mushrooms(b):
    mushroom_one(b, (0, 0, 0), 0.2, 0.17, Red, 1); mushroom_one(b, (0.26, 0, 0.1), 0.12, 0.11, Red, 2); mushroom_one(b, (-0.2, 0, 0.15), 0.09, 0.09, hexc('#c98b4a'), 3, False)

def fallen_log(b, seed, snow=False):
    rnd = random.Random(seed); ln = 3.0; r = 0.3
    b.limb([(-ln / 2, r * 0.8, 0), (-0.4, r * 0.86, 0.04), (0.6, r * 0.8, -0.03), (ln / 2, r * 0.82, 0)], [r, r * 0.97, r * 0.92, r * 0.86], Bark, 7, seed, WoodCut, WoodCut, WoodRing, 0.0)
    b.limb([(0.4, r * 1.3, 0.05), (0.62, r * 2.3, -0.12), (0.72, r * 3.0, -0.3)], [0.08, 0.06, 0.0], Bark, 5, seed + 1)
    if snow:     # a long cushion of snow along its back
        for i in range(4): b.lump((-1.05 + i * 0.7 + rnd.uniform(-0.1, 0.1), r * 1.7, rnd.uniform(-0.04, 0.04)), (rnd.uniform(0.42, 0.52), 0.13, 0.25), Snow, seed * 7 + i, 0, 0.16)
        return
    for i in range(3): b.lump((rnd.uniform(-1.1, 1.1), r * 1.62, rnd.uniform(-0.08, 0.08)), (rnd.uniform(0.24, 0.4), 0.08, 0.2), light(Moss, rnd.uniform(0, 0.08)), seed * 7 + i, 0, 0.2)
    for i in range(3): mushroom_one(b, (rnd.uniform(-1.2, 1.2), 0, r + 0.06), 0.11, 0.075, hexc('#c98b4a') if i == 1 else Red, seed + i, False)

def stump(b, seed, snow=False):
    rnd = random.Random(seed); h = rnd.uniform(0.35, 0.55)
    cols = [Bark, Bark, Bark, WoodCut, WoodRing]
    b.turned((0, 0, 0), [(0.46, -0.05), (0.38, 0.14), (0.34, h), (0.34, h), (0.0, h + 0.01)], Bark, 8, seed, row_color=lambda i: cols[i], wobble=0.06)
    for i in range(4):
        a = i * math.tau / 4 + rnd.uniform(-0.3, 0.3); d = Vector((math.cos(a), 0, math.sin(a)))
        b.limb([d * 0.22 + UP * 0.24, d * 0.48 + UP * 0.08, d * 0.72 + UP * -0.06], [0.13, 0.09, 0.02], dark(Bark, 0.05), 5, seed + i)
    if snow: b.lump((0, h + 0.07, 0), (0.37, 0.14, 0.36), Snow, seed + 9, 0, 0.14); return     # a cap of snow
    if rnd.random() < 0.6: b.lump((0.12, h + 0.02, -0.05), (0.15, 0.05, 0.13), Moss, seed + 9, 0, 0.2)
    if rnd.random() < 0.5: mushroom_one(b, (0.36, 0, 0.3), 0.1, 0.07, Red, seed, False)

def rock(b, seed, moss=False, snow=False):
    rnd = random.Random(seed); st = light(Stone, rnd.uniform(0, 0.04)) if seed % 2 else dark(Stone, rnd.uniform(0, 0.06))
    ca = (lambda fn: light(Moss, 0.04) if fn.y > 0.62 else st) if moss else (lambda fn: Snow if fn.y > 0.45 else st) if snow else None
    b.lump((0, 0.28, 0), (0.78, 0.55, 0.64), st, seed * 13, 1, 0.26, 0.12, ca)
    b.lump((0.56, 0.16, 0.36), (0.42, 0.32, 0.38), dark(st, 0.08), seed * 13 + 1, 0, 0.24, 0.12, ca)
    if seed % 2 == 0: b.lump((-0.5, 0.1, -0.34), (0.3, 0.22, 0.28), light(st, 0.05), seed * 13 + 2, 0, 0.24, 0.12, ca if snow else None)

def snow_drift(b, seed):
    """A low drift of snow: a few flat cushions run together."""
    rnd = random.Random(seed)
    b.lump((0, 0.02, 0), (rnd.uniform(0.85, 1.05), 0.3, rnd.uniform(0.65, 0.8)), Snow, seed * 11, 1, 0.14, 0.05)
    b.lump((0.7, 0.0, 0.3), (0.6, 0.2, 0.5), Snow, seed * 11 + 1, 0, 0.14, 0.05)
    b.lump((-0.6, 0.0, -0.3), (0.5, 0.17, 0.45), Snow, seed * 11 + 2, 0, 0.14, 0.05)

# ------------------------------------------------------------------ crops
def wheat(b, seed, c):
    rnd = random.Random(seed)
    for i in range(9):
        a = rnd.uniform(0, math.tau); d = math.sqrt(rnd.random()) * 0.42; p = Vector((math.cos(a) * d, -0.03, math.sin(a) * d))
        top = p + Vector((rnd.uniform(-0.06, 0.06), rnd.uniform(0.8, 1.0), rnd.uniform(-0.06, 0.06)))
        b.limb([p, top], [0.018, 0.012], dark(c, 0.12), 3, i)
        b.turned(top, [(0, -0.03), (0.05, 0.04), (0.035, 0.14), (0, 0.24)], light(c, rnd.uniform(0, 0.08)), 4, i, twist=0.6)
    for i in range(4):
        a = rnd.uniform(0, math.tau); p = Vector((math.cos(a) * 0.1, -0.02, math.sin(a) * 0.1))
        b.blade(p, p + Vector((math.cos(a) * 0.28, 0.45, math.sin(a) * 0.28)), 0.04, dark(c, 0.2), 0.15, 1)

def cabbage(b, seed):
    rnd = random.Random(seed)
    b.petals((0, 0.03, 0), 0.34, 5, CabbageDark, None, 0.35, rnd.uniform(0, 1), 1.15)
    b.petals((0, 0.06, 0), 0.26, 5, light(CabbageDark, 0.08), None, 0.7, rnd.uniform(0, 1) + 0.6, 1.1)
    b.lump((0, 0.17, 0), (0.17, 0.15, 0.17), Cabbage, seed, 1, 0.12); b.lump((0, 0.27, 0), (0.09, 0.06, 0.09), light(Cabbage, 0.12), seed + 1, 0, 0.1)

def pumpkin(b, seed):
    # (still green, and smaller than the ripe ones one picks: trade.py)
    rnd = random.Random(seed); s = rnd.uniform(0.85, 1.2) * 0.8; pc = light(Pumpkin, rnd.uniform(0, 0.06))
    prof = [(0.0, 0.0), (0.16 * s, 0.01 * s), (0.26 * s, 0.1 * s), (0.27 * s, 0.2 * s), (0.2 * s, 0.3 * s), (0.05 * s, 0.33 * s), (0, 0.31 * s)]
    b.turned((0, 0, 0), prof, pc, 10, seed, ripple=lambda j: 1.0 if j % 2 == 0 else 0.86, row_color=lambda i: dark(pc, 0.1) if i < 2 else pc)
    b.limb([(0, 0.3 * s, 0), (0.02, 0.38 * s, 0.01), (0.07, 0.43 * s, 0.03)], [0.04, 0.03, 0.022], hexc('#6b8a3a'), 5, seed)
    for i in range(3):
        a = i * 2.1 + rnd.uniform(-0.4, 0.4); d = Vector((math.cos(a), 0, math.sin(a)))
        b.blade(d * 0.2 + UP * 0.02, d * 0.58 + UP * 0.05, 0.15, light(LeafDark, rnd.uniform(0, 0.1)), 0.3, 2, None, 0.2)

def lavender(b, seed):
    rnd = random.Random(seed)
    b.lump((0, 0.12, 0), (0.32, 0.2, 0.32), LavenderLeaf, seed, 0, 0.15)
    for i in range(14):
        a = rnd.uniform(0, math.tau); d = rnd.uniform(0, 0.26); p = Vector((math.cos(a) * d, 0.2, math.sin(a) * d)); top = p + Vector((math.cos(a) * 0.1, rnd.uniform(0.25, 0.4), math.sin(a) * 0.1))
        b.limb([p, top], [0.012, 0.008], dark(LavenderLeaf, 0.1), 3, i)
        b.turned(top, [(0, -0.03), (0.035, 0.02), (0.028, 0.08), (0, 0.16)], light(Lavender, rnd.uniform(0, 0.1)), 4, i, twist=0.6)

def beans(b, seed):
    rnd = random.Random(seed); top = Vector((0, 1.75, 0))
    for i in range(3):
        a = i * math.tau / 3 + 0.3; foot = Vector((math.cos(a) * 0.38, -0.05, math.sin(a) * 0.38))
        b.limb([foot, top + Vector((math.cos(a) * -0.06, 0.12, math.sin(a) * -0.06))], [0.027, 0.02], P.WoodLight, 4, i)
        for k in range(6):
            t = (k + rnd.uniform(0.1, 0.8)) / 6.5; p = foot.lerp(top, t) + Vector((rnd.uniform(-0.06, 0.06), 0, rnd.uniform(-0.06, 0.06)))
            b.lump(p, rnd.uniform(0.1, 0.14), light(Leaf, rnd.uniform(0, 0.1)) if k % 2 else dark(Leaf, rnd.uniform(0, 0.06)), seed * 20 + i * 6 + k, 0, 0.22)
            if k % 2 == 1: b.limb([p + Vector((0.08, -0.02, 0)), p + Vector((0.09, -0.18, 0.01))], [0.016, 0.006], hexc('#7fb04a'), 3, k)
    b.turned(top, [(0.05, 0.0), (0.05, 0.05)], P.Rope, 5, 1)

def lettuce(b, seed):
    rnd = random.Random(seed)
    for i in range(3):
        p = Vector(((i - 1) * 0.32 + rnd.uniform(-0.04, 0.04), 0.02, rnd.uniform(-0.04, 0.04))); c = hexc('#b5e06a')
        b.petals(p, 0.16, 6, dark(c, 0.06), None, 0.5, rnd.uniform(0, 1), 1.1); b.petals(p + UP * 0.03, 0.11, 5, c, None, 1.0, rnd.uniform(0, 1), 1.1)
        b.lump(p + UP * 0.09, (0.06, 0.05, 0.06), hexc('#d4ef8a'), seed + i, 0, 0.1)

def hedge_run(b, g, seed):
    rnd = random.Random(seed)
    for i, x in enumerate((-0.5, 0.0, 0.5)):
        h = rnd.uniform(0.55, 0.65)
        b.lump((x + rnd.uniform(-0.04, 0.04), h - 0.07, rnd.uniform(-0.03, 0.03)), (rnd.uniform(0.44, 0.5), h, rnd.uniform(0.37, 0.43)), shade(g, rnd.uniform(-0.04, 0.04)), seed * 10 + i, 1, 0.14)
    for i in range(4): b.lump((rnd.uniform(-0.62, 0.62), rnd.uniform(0.95, 1.1), rnd.uniform(-0.14, 0.14)), rnd.uniform(0.18, 0.25), light(g, rnd.uniform(0.05, 0.13)), seed * 10 + 3 + i, 0, 0.2)
    for sz in (-1, 1):
        for i in range(2): b.lump((rnd.uniform(-0.6, 0.6), rnd.uniform(0.3, 0.72), sz * rnd.uniform(0.25, 0.32)), rnd.uniform(0.17, 0.23), dark(g, rnd.uniform(0.02, 0.09)), seed * 10 + 7 + i + (2 if sz > 0 else 0), 0, 0.2)

G = hexc('#69b84f'); G2 = hexc('#84cb5d'); PINE = hexc('#479a57'); BIRCHL = hexc('#b4d468'); BUSH = hexc('#5c9d4f'); GR = hexc('#78c255')
ROWS = [
    # the trees (row z = 0), their far versions behind them
    [('oak', lambda b: oak(b, tint(G))), ('oak_blossom', lambda b: oak(b, tint(hexc('#f6bccf')))), ('oak_autumn', lambda b: oak(b, tint(hexc('#ee9f4a')))),
     ('apple', lambda b: oak(b, tint(hexc('#62b34c')), False, Red)), ('poplar', lambda b: poplar(b, tint(G2))), ('umbrella', lambda b: umbrella(b, tint(hexc('#4c9a45')))),
     ('birch', lambda b: birch(b, tint(BIRCHL))), ('fir', lambda b: fir(b, tint(PINE))), ('pine_tall', lambda b: pine_tall(b, tint(hexc('#4f9a52'))))],
    [('oak_far', lambda b: oak(b, tint(G), True)), ('poplar_far', lambda b: poplar(b, tint(G2), True)), ('umbrella_far', lambda b: umbrella(b, tint(hexc('#4c9a45')), True)),
     ('birch_far', lambda b: birch(b, tint(BIRCHL), True)), ('fir_far', lambda b: fir(b, tint(PINE), True)), ('pine_tall_far', lambda b: pine_tall(b, tint(hexc('#4f9a52')), True))],
    [('oak_dist', lambda b: tree_distant(b, 'oak', tint(G))), ('poplar_dist', lambda b: tree_distant(b, 'poplar', tint(G2))), ('umbrella_dist', lambda b: tree_distant(b, 'umbrella', tint(hexc('#4c9a45')))),
     ('birch_dist', lambda b: tree_distant(b, 'birch', tint(BIRCHL))), ('fir_dist', lambda b: tree_distant(b, 'fir', tint(PINE))), ('pine_tall_dist', lambda b: tree_distant(b, 'pine', tint(hexc('#4f9a52'))))],
    [('bush', lambda b: bush(b, BUSH, 1)), ('bush_berry', lambda b: bush(b, hexc('#4b8c49'), 3, hexc('#d9334a'))), ('bush_flower', lambda b: bush(b, hexc('#68a653'), 5, hexc('#f3a6b8'))),
     ('tall_bush', lambda b: tall_bush(b, BUSH)), ('sapling', lambda b: sapling(b, hexc('#70a857'))), ('hedge', lambda b: hedge_run(b, Leaf, 1)),
     ('rock_a', lambda b: rock(b, 1)), ('rock_b', lambda b: rock(b, 2)), ('rock_moss', lambda b: rock(b, 3, True)), ('log', lambda b: fallen_log(b, 1)), ('stump', lambda b: stump(b, 1))],
    [('bush_far', lambda b: bush(b, BUSH, 1, far=True)), ('bush_berry_far', lambda b: bush(b, hexc('#4b8c49'), 3, hexc('#d9334a'), far=True)),
     ('bush_flower_far', lambda b: bush(b, hexc('#68a653'), 5, hexc('#f3a6b8'), far=True)), ('tall_bush_far', lambda b: tall_bush(b, BUSH, True)), ('sapling_far', lambda b: sapling(b, hexc('#70a857'), True))],
    [('grass', lambda b: grass_patch(b, 9, GR)), ('grass_tall', lambda b: tall_grass(b, 1, hexc('#9ccb62'))), ('fern', lambda b: fern(b, 1, hexc('#5cae52'))),
     ('clover', lambda b: clover(b, 1)), ('flowers', lambda b: flower_patch(b, hexc('#f3a6b8'), 3)), ('wild_round', lambda b: wildflowers(b, 0, 7, White)),
     ('wild_spike', lambda b: wildflowers(b, 1, 8, Lavender)), ('wild_cup', lambda b: wildflowers(b, 2, 9, hexc('#e8483a'))), ('mushroom', mushrooms),
     ('reeds', lambda b: reeds(b, 2)), ('lilypads', lambda b: lily_pads(b, 1))],
    [('wheat', lambda b: wheat(b, 1, Wheat)), ('cabbage', lambda b: cabbage(b, 1)), ('pumpkin', lambda b: pumpkin(b, 1)), ('lavender', lambda b: lavender(b, 1)),
     ('beans', lambda b: beans(b, 1)), ('lettuce', lambda b: lettuce(b, 1))],
]
SPACING = [5.5, 5.5, 5.5, 3.0, 3.0, 2.2, 1.8]; ROWZ = [0, -9, -18, 6, 9, 12, 15]     # game z (south is towards the camera)

# the snowy north (a scene of its own, "North", on white ground): the trees, their far and distant versions behind them, the small things in front
SPRUCE = hexc('#3f8a5c'); PINEN = hexc('#3a8050'); FROST = hexc('#e6eff6'); BUSHN = hexc('#3f7f4d'); DRY = hexc('#d8d2a8')
NORTH = [
    [('spruce', lambda b: spruce(b, tint(SPRUCE))), ('spruce_b', lambda b: spruce(b, tint(hexc('#4a9463')))), ('fir_snow', lambda b: fir(b, tint(PINEN), False, True)),
     ('pine_snow', lambda b: pine_tall(b, tint(hexc('#448a52')), False, True)), ('birch_frost', lambda b: birch(b, tint(FROST))),
     ('birch_gold', lambda b: birch(b, tint(hexc('#e8c95a')))), ('tree_bare', lambda b: bare_tree(b))],
    [('spruce_far', lambda b: spruce(b, tint(SPRUCE), True)), ('fir_snow_far', lambda b: fir(b, tint(PINEN), True, True)), ('pine_snow_far', lambda b: pine_tall(b, tint(hexc('#448a52')), True, True)),
     ('birch_frost_far', lambda b: birch(b, tint(FROST), True)), ('tree_bare_far', lambda b: bare_tree(b, True))],
    [('spruce_dist', lambda b: tree_distant(b, 'spruce', tint(SPRUCE), True)), ('fir_snow_dist', lambda b: tree_distant(b, 'fir', tint(PINEN), True)),
     ('pine_snow_dist', lambda b: tree_distant(b, 'pine', tint(hexc('#448a52')), True)), ('birch_frost_dist', lambda b: tree_distant(b, 'birch', tint(FROST))),
     ('tree_bare_dist', lambda b: tree_distant(b, 'bare', None, True))],
    [('bush_snow', lambda b: bush(b, BUSHN, 1, None, True)), ('bush_holly', lambda b: bush(b, hexc('#35743f'), 3, hexc('#d9334a'), True)), ('rock_snow_a', lambda b: rock(b, 1, False, True)),
     ('rock_snow_b', lambda b: rock(b, 2, False, True)), ('log_snow', lambda b: fallen_log(b, 1, True)), ('stump_snow', lambda b: stump(b, 1, True)), ('snow_drift', lambda b: snow_drift(b, 1)),
     ('grass_dry', lambda b: grass_patch(b, 9, DRY)), ('grass_tall_dry', lambda b: tall_grass(b, 1, hexc('#cfc79a'))), ('reeds_dry', lambda b: reeds(b, 2, True, ReedDry))],
    [('bush_snow_far', lambda b: bush(b, BUSHN, 1, None, True, True)), ('bush_holly_far', lambda b: bush(b, hexc('#35743f'), 3, hexc('#d9334a'), True, True))],
]
NORTH_SPACING = [5.5, 5.5, 5.5, 3.0, 3.0]; NORTH_Z = [0, -9, -18, 6, 9]

def build_north(only=None):
    sc = sketch_scene('North', (26, 16, 12), (0.86, 0.9, 0.95), 'SnowGround'); out = []
    for r, row in enumerate(NORTH):
        x = -NORTH_SPACING[r] * (len(row) - 1) / 2
        for name, fn in row:
            if only is None or name in only:
                b = FB(); fn(b); b.build(name, x, NORTH_Z[r], sc); out.append(f'{name} {b.tris + sum(1 for i in range(len(b.f)) if i not in b.flat) * 2}t')
            x += NORTH_SPACING[r]
    print(', '.join(out))

def build_all(only=None):
    sc = sketch_scene('Vegetation'); out = []
    for r, row in enumerate(ROWS):
        x = -SPACING[r] * (len(row) - 1) / 2
        for name, fn in row:
            if only is None or name in only:
                b = FB(); fn(b); b.build(name, x, ROWZ[r], sc); out.append(f'{name} {b.tris + sum(1 for i in range(len(b.f)) if i not in b.flat) * 2}t')
            x += SPACING[r]
    print(', '.join(out))

# exec with NORTH_ONLY = True set beforehand to build only the northern scene
if not globals().get('NORTH_ONLY'): build_all()
build_north()
