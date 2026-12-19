# The faceted shapes of Scripts/Art/Faceted.cs for the Blender sketches (same hash, same icosphere): FB is the shim's MB
# plus lumps, limbs, turned shapes, tiers, blades and petals. vegetation.py and animals.py exec this file.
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

    def lump(s, c, radii, col, seed, detail=1, rough=0.16, shd=0.09, color_at=None, box=0.0, paint=None, buried=None):
        c = Vector(c)
        if not hasattr(radii, '__len__'): radii = (radii, radii, radii)
        radii = Vector(radii); V_, T = ico(detail)
        rot = Matrix.Rotation(H(seed, 9001) * math.tau, 3, 'Y') @ Matrix.Rotation((H(seed, 9002) - 0.5) * 0.6, 3, 'X')
        p = []
        for i, u in enumerate(V_):
            d = (H(seed, i) * 2 - 1) * rough if i < 12 else (-0.3 * rough + (rough + 0.3 * rough) * H(seed, i))
            w = rot @ u
            if box > 0: w = w / (max(abs(w.x), abs(w.y), abs(w.z)) ** box)
            p.append(c + Vector((w.x * radii.x, w.y * radii.y, w.z * radii.z)) * (1 + d))
        for k in range(0, len(T), 3):
            p0, p1, p2 = p[T[k]], p[T[k + 1]], p[T[k + 2]]
            if buried and buried(p0) and buried(p1) and buried(p2): continue      # (a face no one sees: inside another, under the ground)
            fn = (p1 - p0).cross(p2 - p0)
            if fn.length < 1e-9: continue
            fn.normalize()
            if fn.dot((p0 + p1 + p2) / 3 - c) < 0: fn = -fn
            base = col
            if color_at: base = color_at(fn)
            if paint:
                q = (p0 + p1 + p2) / 3 - c; base = paint(Vector((q.x / radii.x, q.y / radii.y, q.z / radii.z)).normalized()) or base
            fc = shade(base, fn.y * shd + (H(seed, 5000 + k) - 0.5) * 0.05)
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

    def snow_tier(s, axis, y_top, r_top, y_base, r_base, snow, edge, sides=7, yaw=0.0, droop=0.25, seed=0, cover=0.6, lift=0.06):
        """Snow lying on a tier (called with the tier's own numbers): the tier's upper part again a little above it, down
        to about `cover` of the way to each tip, the creases between the boughs half filled."""
        axis = Vector(axis); half = math.pi / sides; T = []; C = []; M = []
        for i in range(sides):
            a = math.tau * i / sides + yaw
            d = Vector((math.cos(a), 0, math.sin(a))); dm = Vector((math.cos(a + half), 0, math.sin(a + half)))
            T.append(axis + d * r_top + UP * y_top)
            C.append(axis + d * r_base * (0.92 + 0.16 * H(seed, i)) + UP * (y_base - droop * (0.6 + 0.8 * H(seed, 50 + i))))
            M.append(axis + dm * r_base * 0.72 + UP * (y_base + 0.03))
        up = UP * lift
        Ts = [t + up for t in T]
        Cs = [T[i] + (C[i] - T[i]) * (cover * (0.8 + 0.4 * H(seed, 90 + i))) + up for i in range(sides)]
        Ms = []
        for i in range(sides):
            i1 = (i + 1) % sides; tm = (T[i] + T[i1]) * 0.5
            Ms.append((tm + (M[i] - tm) * (cover * 0.9) + up).lerp((Cs[i] + Cs[i1]) * 0.5, 0.5))
        for i in range(sides):
            i1 = (i + 1) % sides
            s.tri(Ts[i], Cs[i], Ms[i], snow, edge, edge); s.tri(Ts[i1], Ms[i], Cs[i1], snow, edge, edge)
            if r_top > 0: s.tri(Ts[i], Ms[i], Ts[i1], snow, edge, snow)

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

# ------------------------------------------------------------------ a scene of its own for the sketches
def sketch_scene(name='Vegetation', half=(40, 22, 14), ground=(0.25, 0.55, 0.16), ground_name='Grass'):
    sc = bpy.data.scenes.get(name) or bpy.data.scenes.new(name)
    for o in list(sc.collection.objects): bpy.data.objects.remove(o, do_unlink=True)
    sun = bpy.data.lights.new('VegSun', 'SUN'); sun.energy = 3.5; so = bpy.data.objects.new('VegSun', sun); sc.collection.objects.link(so)
    so.rotation_euler = (math.radians(50), 0, math.radians(-35))
    w = bpy.data.worlds.get('VegWorld') or bpy.data.worlds.new('VegWorld'); sc.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.75, 0.85, 1.0, 1); bg.inputs[1].default_value = 0.9
    me = bpy.data.meshes.new('VegGround'); me.from_pydata([(-half[0], -half[1], 0), (half[0], -half[1], 0), (half[0], half[2], 0), (-half[0], half[2], 0)], [], [(0, 1, 2, 3)])
    g = bpy.data.objects.new('VegGround', me); sc.collection.objects.link(g)
    m = bpy.data.materials.get(ground_name) or bpy.data.materials.new(ground_name); m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (*ground, 1); me.materials.append(m)
    try: bpy.context.window.scene = sc
    except Exception as e: print('scene switch:', e)
    return sc

