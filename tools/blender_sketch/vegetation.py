# Vegetation sketches (game metres, y up): the chunky, faceted trees, bushes, ground cover, rocks and crops. FB mirrors
# Scripts/Art/Faceted.cs (same hash, same icosphere), so each plant here ports to NatureMeshes almost line by line.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/vegetation.py').read()). It builds its own scene ("Vegetation")
# and leaves the others alone.
import math, random
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
src = open(S + 'shim.py').read()
exec(src)
import bpy, bmesh
from mathutils import Vector, Matrix

UP = Vector((0, 1, 0))
def H(a, b):
    h = (a * 374761393 + b * 668265263) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF
    h ^= h >> 16
    return (h & 0xFFFFFF) / float(0x1000000)
def shade(c, s): return light(c, s) if s >= 0 else dark(c, -s)
def mix(a, b, t): return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))

_icos = {}
def ico(detail):
    if detail in _icos: return _icos[detail]
    t = (1 + math.sqrt(5)) / 2
    v = [Vector(p).normalized() for p in [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]]
    f = [0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1]
    for _ in range(detail):
        mid = {}
        def M(a, b):
            k = (a, b) if a < b else (b, a)
            if k not in mid: v.append(((v[a] + v[b]) * 0.5).normalized()); mid[k] = len(v) - 1
            return mid[k]
        nf = []
        for i in range(0, len(f), 3):
            a, b, c = f[i], f[i + 1], f[i + 2]; ab = M(a, b); bc = M(b, c); ca = M(c, a)
            nf += [a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca]
        f = nf
    _icos[detail] = (v, f); return _icos[detail]

class FB(MB):
    """MB plus the faceted shapes of Faceted.cs. Faceted faces have their own vertices and stay flat shaded."""
    def __init__(s):
        super().__init__(); s.flat = set(); s.tris = 0
    def face(s, ps, cols):
        base = len(s.v)
        for p, c in zip(ps, cols):
            q = s.xf @ Vector(p); s.v.append((q.x, -q.z, q.y)); s.c.append(c)
        s.flat.add(len(s.f)); s.f.append(tuple(range(base, base + len(ps)))); s.tris += 1
    def tri(s, p0, p1, p2, c0, c1=None, c2=None):
        if (Vector(p1) - Vector(p0)).cross(Vector(p2) - Vector(p0)).length < 1e-9: return
        s.face([p0, p1, p2], [c0, c1 or c0, c2 or c0])

    def lump(s, c, radii, col, seed, detail=1, rough=0.16, shd=0.09, color_at=None):
        c = Vector(c)
        if not hasattr(radii, '__len__'): radii = (radii, radii, radii)
        radii = Vector(radii); V_, T = ico(detail)
        rot = Matrix.Rotation(H(seed, 9001) * math.tau, 3, 'Y') @ Matrix.Rotation((H(seed, 9002) - 0.5) * 0.6, 3, 'X')
        p = []
        for i, u in enumerate(V_):
            d = (H(seed, i) * 2 - 1) * rough if i < 12 else (-0.3 * rough + (rough + 0.3 * rough) * H(seed, i))
            w = rot @ u; p.append(c + Vector((w.x * radii.x, w.y * radii.y, w.z * radii.z)) * (1 + d))
        for k in range(0, len(T), 3):
            p0, p1, p2 = p[T[k]], p[T[k + 1]], p[T[k + 2]]
            fn = (p1 - p0).cross(p2 - p0)
            if fn.length < 1e-9: continue
            fn.normalize()
            if fn.dot((p0 + p1 + p2) / 3 - c) < 0: fn = -fn
            fc = shade(color_at(fn) if color_at else col, fn.y * shd + (H(seed, 5000 + k) - 0.5) * 0.05)
            s.tri(p0, p1, p2, fc)

    def limb(s, path, r, col, sides=6, seed=0, capA=None, capB=None, cap_core=None, twist=0.35):
        path = [Vector(p) for p in path]; m = len(path); ring = []; x = None
        for i in range(m):
            t = (path[1] - path[0] if i == 0 else path[i] - path[i - 1] if i == m - 1 else path[i + 1] - path[i - 1]).normalized()
            if i == 0: x = (Vector((1, 0, 0)) if abs(t.y) > 0.9 else UP).cross(t).normalized()
            else:
                x = x - t * x.dot(t)
                x = x.normalized() if x.length_squared > 1e-8 else (Vector((1, 0, 0)) if abs(t.y) > 0.9 else UP).cross(t).normalized()
            y = t.cross(x)
            ring.append([path[i] + (x * math.cos(math.tau * j / sides + i * twist) + y * math.sin(math.tau * j / sides + i * twist)) * r[i] for j in range(sides)])
        for i in range(m - 1):
            for j in range(sides):
                j1 = (j + 1) % sides; fc = shade(col, (H(seed, i * 31 + j) - 0.5) * 0.07)
                s.tri(ring[i][j], ring[i][j1], ring[i + 1][j1], fc); s.tri(ring[i][j], ring[i + 1][j1], ring[i + 1][j], fc)
        def cap(i, cc):
            if r[i] <= 0: return
            for j in range(sides): s.tri(path[i], ring[i][j], ring[i][(j + 1) % sides], cap_core or cc, cc, cc)
        if capA: cap(0, capA)
        if capB: cap(m - 1, capB)

    def turned(s, centre, profile, col, sides=7, seed=0, row_color=None, ripple=None, twist=0.0, wobble=0.0):
        centre = Vector(centre); R = len(profile); g = []
        for i, (r, y) in enumerate(profile):
            row = []
            for j in range(sides):
                a = math.tau * j / sides + i * twist
                rr = r * (ripple(j) if ripple else 1) * (1 + wobble * (H(seed, 700 + i * 37 + j) * 2 - 1))
                row.append(centre + Vector((math.cos(a) * rr, y, math.sin(a) * rr)))
            g.append(row)
        for i in range(R - 1):
            c0 = row_color(i) if row_color else col; c1 = row_color(i + 1) if row_color else col
            for j in range(sides):
                j1 = (j + 1) % sides; sh = (H(seed, i * 31 + j) - 0.5) * 0.06; f0 = shade(c0, sh); f1 = shade(c1, sh)
                s.tri(g[i][j], g[i][j1], g[i + 1][j1], f0, f0, f1); s.tri(g[i][j], g[i + 1][j1], g[i + 1][j], f0, f1, f1)

    def tier(s, axis, y_top, r_top, y_base, r_base, top, low, sides=7, yaw=0.0, droop=0.25, seed=0, underside=True):
        axis = Vector(axis); T = []; C = []; M = []; half = math.pi / sides
        for i in range(sides):
            a = math.tau * i / sides + yaw
            d = Vector((math.cos(a), 0, math.sin(a))); dm = Vector((math.cos(a + half), 0, math.sin(a + half)))
            T.append(axis + d * r_top + UP * y_top)
            C.append(axis + d * r_base * (0.92 + 0.16 * H(seed, i)) + UP * (y_base - droop * (0.6 + 0.8 * H(seed, 50 + i))))
            M.append(axis + dm * r_base * 0.72 + UP * (y_base + 0.03))
        crease = dark(mix(top, low, 0.85), 0.05); dk = dark(low, 0.2); up = axis + UP * (y_base + (y_top - y_base) * 0.22)
        for i in range(sides):
            i1 = (i + 1) % sides
            s.tri(T[i], C[i], M[i], top, low, crease); s.tri(T[i1], M[i], C[i1], top, crease, low)
            if r_top > 0: s.tri(T[i], M[i], T[i1], top, crease, top)
            if underside: s.tri(up, C[i], M[i], dk); s.tri(up, M[i], C[i1], dk)

    def blade(s, foot, tip, w, col, bow=0.2, segs=2, tip_col=None, keel=0.4):
        foot = Vector(foot); tip = Vector(tip); dr = tip - foot; ln = dr.length
        if ln < 1e-5: return
        d = dr / ln; face = UP - d * d.y
        if face.length_squared < 1e-4: face = Vector((0, 0, 1))
        face.normalize(); side = d.cross(face).normalized(); tc = tip_col or light(col, 0.1)
        L = []; R_ = []; K = []; cs = []
        for k in range(segs + 1):
            t = k / segs; ctr = foot + dr * t + face * (4 * t * (1 - t) * bow * ln); ww = 0 if k == segs else w * (1 - 0.35 * t)
            L.append(ctr - side * ww); R_.append(ctr + side * ww); K.append(ctr - face * ww * keel); cs.append(mix(col, tc, t))
        for k in range(segs):
            c0, c1 = cs[k], cs[k + 1]; d0 = dark(c0, 0.1); d1 = dark(c1, 0.1)
            s.tri(L[k], R_[k], R_[k + 1], c0, c0, c1); s.tri(L[k], R_[k + 1], L[k + 1], c0, c1, c1)
            s.tri(L[k], K[k], K[k + 1], d0, d0, d1); s.tri(L[k], K[k + 1], L[k + 1], d0, d1, d1)
            s.tri(R_[k], K[k], K[k + 1], d0, d0, d1); s.tri(R_[k], K[k + 1], R_[k + 1], d0, d1, d1)

    def petals(s, c, r, n, col, heart=None, cup=0.3, yaw=0.0, width=0.8):
        c = Vector(c); half = math.pi / n * width
        D = lambda a: Vector((math.cos(a), 0, math.sin(a)))
        for i in range(n):
            a = math.tau * i / n + yaw
            inner = c + D(a) * r * 0.12; left = c + D(a - half) * r * 0.62 + UP * cup * r * 0.45; right = c + D(a + half) * r * 0.62 + UP * cup * r * 0.45
            tip = c + D(a) * r + UP * cup * r
            s.tri(inner, left, tip, col); s.tri(inner, tip, right, dark(col, 0.07))
        if heart:
            apex = c + UP * r * 0.34
            for j in range(5):
                s.tri(apex, c + D(math.tau * j / 5 + yaw) * r * 0.27 + UP * r * 0.03, c + D(math.tau * (j + 1) / 5 + yaw) * r * 0.27 + UP * r * 0.03, heart)

    def build(s, name, at_x, at_z=0.0, scene=None):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        for i, p in enumerate(me.polygons): p.use_smooth = i not in s.flat
        ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        for i, c in enumerate(s.c): ca.data[i].color = (lin(c[0]), lin(c[1]), lin(c[2]), 1)
        ob = bpy.data.objects.new(name, me); (scene or bpy.context.scene).collection.objects.link(ob); ob.location = (at_x, -at_z, 0)
        mat = bpy.data.materials.get('Toon')
        if mat is None:
            mat = bpy.data.materials.new('Toon'); mat.use_nodes = True; nt = mat.node_tree
            bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
            at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'
            nt.links.new(at.outputs['Color'], bsdf.inputs['Base Color']); bsdf.inputs['Roughness'].default_value = 0.9
        me.materials.append(mat)
        return ob

# ------------------------------------------------------------------ palette (NatureMeshes)
Bark = hexc('#8a5a3a'); BarkDark = hexc('#6b4129'); WoodCut = hexc('#e2b77e'); WoodRing = hexc('#c8915e')
Moss = hexc('#7fb05a'); Leaf = hexc('#5fae4b'); LeafDark = hexc('#3f8a3a'); Stone = hexc('#a7a59f')
Birch = hexc('#f1ede2'); BirchMark = hexc('#3a3236'); Gold = hexc('#f2c14e'); White = hexc('#fbf7ee')
Wheat = hexc('#e8c46a'); Cabbage = hexc('#9ccc65'); CabbageDark = hexc('#6fa64a'); Pumpkin = hexc('#f08a2a')
Lavender = hexc('#9a7fd6'); LavenderLeaf = hexc('#8fae86'); Cattail = hexc('#7a4a2e'); Reed = hexc('#7fae58'); LilyPad = hexc('#5aa844')
Red = hexc('#e8483a')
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

def fir(b, leaf, far=False):
    """The conifer: four tiers of creased, drooping boughs."""
    b.limb([(0, -0.3, 0), (0, 1.3, 0)], [0.3, 0.2], P.WoodDark, 4 if far else 6, 14)
    tiers = [(2.7, 0.5, 1.0, 1.75), (3.75, 0.4, 2.2, 1.42), (4.8, 0.28, 3.4, 1.08), (6.0, 0.0, 4.5, 0.74)]
    for i, (yt, rt, yb, rb) in enumerate(tiers):
        b.tier((0, 0, 0), yt, rt, yb, rb, leaf(0.9 + 0.033 * i), leaf(0.66 + 0.05 * i), 7, i * 0.45, 0.3 - i * 0.04, 30 + i, not far)

def pine_tall(b, leaf, far=False):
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
        b.tier((0, 0, 0), yt, rt, yb, rb, leaf(v + 0.06), leaf(v - 0.08), 6, yaw, 0.32, 60 + i, not far)

# ------------------------------------------------------------------ shrubs
def bush(b, col, seed, dots=None):
    rnd = random.Random(seed); clumps = []; n = 6
    for i in range(n):
        a = math.tau * i / n + rnd.uniform(-0.2, 0.2); d = rnd.uniform(0.38, 0.48); r = rnd.uniform(0.32, 0.4)
        clumps.append((Vector((math.cos(a) * d, r * 0.72, math.sin(a) * d)), (r, r * 0.92, r)))
    for i in range(3):
        a = math.tau * i / 3 + rnd.uniform(0.2, 0.7); d = rnd.uniform(0.14, 0.2); r = rnd.uniform(0.27, 0.33)
        clumps.append((Vector((math.cos(a) * d, 0.52 + rnd.uniform(-0.03, 0.04), math.sin(a) * d)), (r, r * 0.88, r)))
    for i, (c, r) in enumerate(clumps):
        cc = light(col, 0.03 + 0.03 * (i - n)) if i >= n else dark(col, 0.07) if i % 2 == 0 else dark(col, 0.01)
        b.lump(c, r, cc, seed * 50 + i, 1, 0.2)
        if dots:
            for k in range(2):
                a = rnd.uniform(0, math.tau); el = rnd.uniform(0.1, 1.1)
                dr = Vector((math.cos(a) * math.cos(el), math.sin(el), math.sin(a) * math.cos(el)))
                b.lump(c + Vector((dr.x * r[0], dr.y * r[1], dr.z * r[2])) * 1.0, 0.065, light(dots, rnd.uniform(-0.05, 0.1)), seed * 9 + i * 2 + k, 0, 0.05)

def tall_bush(b, col):
    b.limb([(0, 0, 0), (0.02, 0.55, 0)], [0.1, 0.07], Bark, 5, 1)
    b.lump((0, 0.72, 0), (0.6, 0.5, 0.58), col, 71, 1, 0.2); b.lump((0.06, 1.3, 0.02), (0.44, 0.45, 0.42), light(col, 0.07), 72, 1, 0.2)
    b.lump((0.36, 0.52, -0.2), (0.36, 0.3, 0.34), dark(col, 0.06), 73, 1, 0.2); b.lump((-0.3, 0.95, 0.18), (0.32, 0.3, 0.3), dark(col, 0.02), 74, 1, 0.2)

def sapling(b, col):
    b.limb([(0, 0, 0), (0.04, 0.6, 0), (-0.02, 1.1, 0.02)], [0.06, 0.045, 0.03], Bark, 5, 2)
    b.limb([(0.02, 0.6, 0), (0.25, 0.9, 0.1)], [0.03, 0.02], Bark, 4, 3)
    b.lump((0, 1.28, 0), (0.42, 0.4, 0.4), col, 81, 1, 0.2); b.lump((0.3, 1.0, 0.12), 0.26, dark(col, 0.06), 82, 1, 0.2); b.lump((-0.2, 1.02, -0.12), 0.25, light(col, 0.06), 83, 1, 0.2)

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

def reeds(b, seed, cattails=True):
    rnd = random.Random(seed)
    for i in range(11):
        a = rnd.uniform(0, math.tau); d = rnd.uniform(0, 0.35); p = Vector((math.cos(a) * d, -0.1, math.sin(a) * d)); h = rnd.uniform(0.9, 1.5); ln = rnd.uniform(0.1, 0.45)
        col = light(Reed, rnd.uniform(0, 0.08)) if i % 2 else dark(Reed, rnd.uniform(0, 0.08))
        b.blade(p, p + Vector((math.cos(a) * ln, h, math.sin(a) * ln)), rnd.uniform(0.04, 0.055), dark(col, 0.08), rnd.uniform(0.08, 0.22), 2, light(col, 0.15))
    if cattails:
        for i in range(4):
            a = rnd.uniform(0, math.tau); d = rnd.uniform(0, 0.25); p = Vector((math.cos(a) * d, -0.1, math.sin(a) * d))
            top = p + Vector((rnd.uniform(-0.05, 0.05), rnd.uniform(1.2, 1.6), rnd.uniform(-0.05, 0.05)))
            b.limb([p, top], [0.016, 0.01], dark(Reed, 0.15), 3, i)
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

def fallen_log(b, seed):
    rnd = random.Random(seed); ln = 3.0; r = 0.3
    b.limb([(-ln / 2, r * 0.8, 0), (-0.4, r * 0.86, 0.04), (0.6, r * 0.8, -0.03), (ln / 2, r * 0.82, 0)], [r, r * 0.97, r * 0.92, r * 0.86], Bark, 7, seed, WoodCut, WoodCut, WoodRing, 0.0)
    b.limb([(0.4, r * 1.3, 0.05), (0.62, r * 2.3, -0.12), (0.72, r * 3.0, -0.3)], [0.08, 0.06, 0.0], Bark, 5, seed + 1)
    for i in range(3): b.lump((rnd.uniform(-1.1, 1.1), r * 1.62, rnd.uniform(-0.08, 0.08)), (rnd.uniform(0.24, 0.4), 0.08, 0.2), light(Moss, rnd.uniform(0, 0.08)), seed * 7 + i, 0, 0.2)
    for i in range(3): mushroom_one(b, (rnd.uniform(-1.2, 1.2), 0, r + 0.06), 0.11, 0.075, hexc('#c98b4a') if i == 1 else Red, seed + i, False)

def stump(b, seed):
    rnd = random.Random(seed); h = rnd.uniform(0.35, 0.55)
    cols = [Bark, Bark, Bark, WoodCut, WoodRing]
    b.turned((0, 0, 0), [(0.46, -0.05), (0.38, 0.14), (0.34, h), (0.34, h), (0.0, h + 0.01)], Bark, 8, seed, row_color=lambda i: cols[i], wobble=0.06)
    for i in range(4):
        a = i * math.tau / 4 + rnd.uniform(-0.3, 0.3); d = Vector((math.cos(a), 0, math.sin(a)))
        b.limb([d * 0.22 + UP * 0.24, d * 0.48 + UP * 0.08, d * 0.72 + UP * -0.06], [0.13, 0.09, 0.02], dark(Bark, 0.05), 5, seed + i)
    if rnd.random() < 0.6: b.lump((0.12, h + 0.02, -0.05), (0.15, 0.05, 0.13), Moss, seed + 9, 0, 0.2)
    if rnd.random() < 0.5: mushroom_one(b, (0.36, 0, 0.3), 0.1, 0.07, Red, seed, False)

def rock(b, seed, moss=False):
    rnd = random.Random(seed); st = light(Stone, rnd.uniform(0, 0.04)) if seed % 2 else dark(Stone, rnd.uniform(0, 0.06))
    ca = (lambda fn: light(Moss, 0.04) if fn.y > 0.62 else st) if moss else None
    b.lump((0, 0.28, 0), (0.78, 0.55, 0.64), st, seed * 13, 1, 0.26, 0.12, ca)
    b.lump((0.56, 0.16, 0.36), (0.42, 0.32, 0.38), dark(st, 0.08), seed * 13 + 1, 0, 0.24, 0.12, ca)
    if seed % 2 == 0: b.lump((-0.5, 0.1, -0.34), (0.3, 0.22, 0.28), light(st, 0.05), seed * 13 + 2, 0, 0.24, 0.12)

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
    rnd = random.Random(seed); s = rnd.uniform(0.85, 1.2); pc = light(Pumpkin, rnd.uniform(0, 0.06))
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

# ------------------------------------------------------------------ the scene
def veg_scene():
    sc = bpy.data.scenes.get('Vegetation') or bpy.data.scenes.new('Vegetation')
    for o in list(sc.collection.objects): bpy.data.objects.remove(o, do_unlink=True)
    sun = bpy.data.lights.new('VegSun', 'SUN'); sun.energy = 3.5; so = bpy.data.objects.new('VegSun', sun); sc.collection.objects.link(so)
    so.rotation_euler = (math.radians(50), 0, math.radians(-35))
    w = bpy.data.worlds.get('VegWorld') or bpy.data.worlds.new('VegWorld'); sc.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.75, 0.85, 1.0, 1); bg.inputs[1].default_value = 0.9
    me = bpy.data.meshes.new('VegGround'); me.from_pydata([(-40, -22, 0), (40, -22, 0), (40, 14, 0), (-40, 14, 0)], [], [(0, 1, 2, 3)])
    g = bpy.data.objects.new('VegGround', me); sc.collection.objects.link(g)
    m = bpy.data.materials.get('Grass') or bpy.data.materials.new('Grass'); m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (0.25, 0.55, 0.16, 1); me.materials.append(m)
    try: bpy.context.window.scene = sc
    except Exception as e: print('scene switch:', e)
    return sc

G = hexc('#69b84f'); G2 = hexc('#84cb5d'); PINE = hexc('#479a57'); BIRCHL = hexc('#b4d468'); BUSH = hexc('#5c9d4f'); GR = hexc('#78c255')
ROWS = [
    # the trees (row z = 0), their far versions behind them
    [('oak', lambda b: oak(b, tint(G))), ('oak_blossom', lambda b: oak(b, tint(hexc('#f6bccf')))), ('oak_autumn', lambda b: oak(b, tint(hexc('#ee9f4a')))),
     ('apple', lambda b: oak(b, tint(hexc('#62b34c')), False, Red)), ('poplar', lambda b: poplar(b, tint(G2))), ('umbrella', lambda b: umbrella(b, tint(hexc('#4c9a45')))),
     ('birch', lambda b: birch(b, tint(BIRCHL))), ('fir', lambda b: fir(b, tint(PINE))), ('pine_tall', lambda b: pine_tall(b, tint(hexc('#4f9a52'))))],
    [('oak_far', lambda b: oak(b, tint(G), True)), ('poplar_far', lambda b: poplar(b, tint(G2), True)), ('umbrella_far', lambda b: umbrella(b, tint(hexc('#4c9a45')), True)),
     ('birch_far', lambda b: birch(b, tint(BIRCHL), True)), ('fir_far', lambda b: fir(b, tint(PINE), True)), ('pine_tall_far', lambda b: pine_tall(b, tint(hexc('#4f9a52')), True))],
    [('bush', lambda b: bush(b, BUSH, 1)), ('bush_berry', lambda b: bush(b, hexc('#4b8c49'), 3, hexc('#d9334a'))), ('bush_flower', lambda b: bush(b, hexc('#68a653'), 5, hexc('#f3a6b8'))),
     ('tall_bush', lambda b: tall_bush(b, BUSH)), ('sapling', lambda b: sapling(b, hexc('#70a857'))), ('hedge', lambda b: hedge_run(b, Leaf, 1)),
     ('rock_a', lambda b: rock(b, 1)), ('rock_b', lambda b: rock(b, 2)), ('rock_moss', lambda b: rock(b, 3, True)), ('log', lambda b: fallen_log(b, 1)), ('stump', lambda b: stump(b, 1))],
    [('grass', lambda b: grass_patch(b, 9, GR)), ('grass_tall', lambda b: tall_grass(b, 1, hexc('#9ccb62'))), ('fern', lambda b: fern(b, 1, hexc('#5cae52'))),
     ('clover', lambda b: clover(b, 1)), ('flowers', lambda b: flower_patch(b, hexc('#f3a6b8'), 3)), ('wild_round', lambda b: wildflowers(b, 0, 7, White)),
     ('wild_spike', lambda b: wildflowers(b, 1, 8, Lavender)), ('wild_cup', lambda b: wildflowers(b, 2, 9, hexc('#e8483a'))), ('mushroom', mushrooms),
     ('reeds', lambda b: reeds(b, 2)), ('lilypads', lambda b: lily_pads(b, 1))],
    [('wheat', lambda b: wheat(b, 1, Wheat)), ('cabbage', lambda b: cabbage(b, 1)), ('pumpkin', lambda b: pumpkin(b, 1)), ('lavender', lambda b: lavender(b, 1)),
     ('beans', lambda b: beans(b, 1)), ('lettuce', lambda b: lettuce(b, 1))],
]
SPACING = [5.5, 5.5, 3.0, 2.2, 1.8]; ROWZ = [0, -9, 6, 10, 13]     # game z (south is towards the camera)

def build_all(only=None):
    sc = veg_scene(); out = []
    for r, row in enumerate(ROWS):
        x = -SPACING[r] * (len(row) - 1) / 2
        for name, fn in row:
            if only is None or name in only:
                b = FB(); fn(b); b.build(name, x, ROWZ[r], sc); out.append(f'{name} {b.tris + sum(1 for i in range(len(b.f)) if i not in b.flat) * 2}t')
            x += SPACING[r]
    print(', '.join(out))

build_all()
