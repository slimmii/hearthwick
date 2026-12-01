# A Python mirror of Hearthwick's MeshBuilder (game coordinates: x east, y up, z south, front = -Z), so a prop
# sketched here ports to C# almost line by line. Blender position = (x, -z, y).
import bpy, math
from mathutils import Matrix, Vector

def hexc(h):
    h = h.lstrip('#'); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
def dark(c, f): return tuple(v * (1 - f) for v in c)
def light(c, f): return tuple(v + (1 - v) * f for v in c)
def lin(v): return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
def V(x, y, z): return Vector((x, y, z))

class P:
    WoodDark = hexc('#6b4129'); Wood = hexc('#9a6640'); WoodLight = hexc('#c8915e'); Stone = hexc('#a7a59f')
    StoneDark = hexc('#76736e'); Iron = hexc('#4d4f57'); Gold = hexc('#f2c14e'); Glass = hexc('#ffe7a3')
    Ink = hexc('#2a2320'); White = hexc('#fbf7ee'); DarkIron = hexc('#3e4049'); Rope = hexc('#b08a5a')
    Water = hexc('#5cc0cf'); WaterDeep = hexc('#3b97b3'); Roof = hexc('#d9553f'); Teal = hexc('#3fa7b8')
    Apple = hexc('#e0453a'); Leaf = hexc('#5fae4b')

class MB:
    def __init__(s):
        s.v = []; s.f = []; s.c = []; s.stack = [Matrix.Identity(4)]
    @property
    def xf(s): return s.stack[-1]
    def push(s, offset=(0, 0, 0), yaw=0.0, axis=None, deg=0.0):
        m = Matrix.Translation(Vector(offset))
        if axis is not None: m = m @ Matrix.Rotation(math.radians(deg), 4, Vector(axis))
        elif yaw: m = m @ Matrix.Rotation(math.radians(yaw), 4, 'Y')
        s.stack.append(s.xf @ m); return s
    def pop(s): s.stack.pop()
    def __enter__(s): return s
    def __exit__(s, *a): s.pop()

    def _emit(s, verts, faces, col, weld):
        if weld:
            key = {}; remap = []; out = []
            for p in verts:
                k = (round(p.x, 5), round(p.y, 5), round(p.z, 5))
                if k not in key: key[k] = len(out); out.append(p)
                remap.append(key[k])
            faces = [tuple(remap[i] for i in f) for f in faces]; verts = out
        base = len(s.v)
        for k, p in enumerate(verts):
            q = s.xf @ p; s.v.append((q.x, -q.z, q.y)); s.c.append(col[k] if isinstance(col, list) else col)
        for f in faces:
            g = tuple(dict.fromkeys(base + i for i in f))
            if len(g) >= 3: s.f.append(g)

    def quad(s, p0, p1, p2, p3, col): s._emit([p0, p1, p2, p3], [(0, 1, 2, 3)], col, False)
    def box(s, c, size, col):
        c = Vector(c); h = Vector(size) * 0.5
        for ax in range(3):
            for sg in (-1, 1):
                u = (ax + 1) % 3; w = (ax + 2) % 3; ps = []
                for su, sw in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    p = Vector((0, 0, 0)); p[ax] = sg * h[ax]; p[u] = su * h[u]; p[w] = sw * h[w]; ps.append(c + p)
                s.quad(*ps, col)
    def beam(s, a, b, w, h, col):
        a = Vector(a); b = Vector(b); z = (b - a); ln = z.length; z.normalize()
        up = Vector((0, 0, -1)) if abs(z.y) > 0.95 else Vector((0, 1, 0))
        x = up.cross(z).normalized(); y = z.cross(x)
        m = Matrix.Translation((a + b) * 0.5) @ Matrix((x, y, z)).transposed().to_4x4()
        s.stack.append(s.xf @ m); s.box((0, 0, 0), (w, h, ln), col); s.pop()
    def round_box(s, c, size, r, col, seg=3):
        c = Vector(c); h = Vector(size) * 0.5; r = min(r, min(h) * 0.999)
        if r < 0.002: return s.box(c, size, col)
        inner = h - Vector((r, r, r))
        def axis(ie):
            return [-ie - r * math.cos(math.pi * 0.5 * i / seg) for i in range(seg + 1)] + [ie + r * math.sin(math.pi * 0.5 * i / seg) for i in range(seg + 1)]
        ax = [axis(inner[0]), axis(inner[1]), axis(inner[2])]
        verts = []; faces = []
        for f in range(6):
            k = f // 2; sg = 1 if f % 2 == 0 else -1; i0 = (k + 1) % 3; i1 = (k + 2) % 3; A = ax[i0]; B = ax[i1]; base = len(verts)
            for a in A:
                for b_ in B:
                    q = Vector((0, 0, 0)); q[k] = sg * h[k]; q[i0] = a; q[i1] = b_
                    cl = Vector((max(-inner.x, min(inner.x, q.x)), max(-inner.y, min(inner.y, q.y)), max(-inner.z, min(inner.z, q.z))))
                    d = q - cl
                    n = d.normalized() if d.length_squared > 1e-10 else Vector([sg if j == k else 0 for j in range(3)])
                    verts.append(c + cl + n * r)
            nb = len(B)
            for a in range(len(A) - 1):
                for b_ in range(nb - 1):
                    v0 = base + a * nb + b_; faces.append((v0, v0 + 1, v0 + nb + 1, v0 + nb))
        s._emit(verts, faces, col, True)
    def ellipsoid(s, c, radii, col, lat=10, lon=16, cut=-1.0):
        c = Vector(c); tm = math.acos(max(-1, min(1, cut))); verts = []; faces = []
        for i in range(lat + 1):
            t = tm * i / lat
            for j in range(lon):
                p = math.tau * j / lon
                verts.append(c + Vector((math.sin(t) * math.cos(p) * radii[0], math.cos(t) * radii[1], math.sin(t) * math.sin(p) * radii[2])))
        for i in range(lat):
            for j in range(lon):
                v0 = i * lon + j; v1 = i * lon + (j + 1) % lon; faces.append((v0, v1, v1 + lon, v0 + lon))
        s._emit(verts, faces, col, True)
        if cut > -1: s._emit(verts[lat * lon:], [tuple(range(lon))], col, False)
    def sphere(s, c, r, col, lat=10, lon=16): s.ellipsoid(c, (r, r, r), col, lat, lon)
    def cyl(s, a, b, ra, rb, col, seg=12, capA=True, capB=True):
        a = Vector(a); b = Vector(b); z = (b - a).normalized()
        x = (Vector((1, 0, 0)) if abs(z.y) > 0.95 else Vector((0, 1, 0))).cross(z).normalized(); y = z.cross(x)
        ra_ = max(ra, 1e-6); rb_ = max(rb, 1e-6)
        ring = [x * math.cos(math.tau * j / seg) + y * math.sin(math.tau * j / seg) for j in range(seg)]
        verts = [a + d * ra_ for d in ring] + [b + d * rb_ for d in ring]
        s._emit(verts, [(j, (j + 1) % seg, seg + (j + 1) % seg, seg + j) for j in range(seg)], col, True)
        if capA and ra > 0: s._emit(verts[:seg], [tuple(range(seg))], col, False)
        if capB and rb > 0: s._emit(verts[seg:], [tuple(range(seg))], col, False)
    def capsule(s, a, b, r, col, seg=12):
        s.cyl(a, b, r, r, col, seg, False, False); s.sphere(a, r, col, max(4, seg // 2), seg); s.sphere(b, r, col, max(4, seg // 2), seg)
    def tube(s, path, r, col, seg=6, caps=True):
        path = [Vector(p) for p in path]; verts = []; faces = []; n = len(path)
        for i in range(n):
            t = (path[1] - path[0] if i == 0 else path[i] - path[i - 1] if i == n - 1 else path[i + 1] - path[i - 1]).normalized()
            x = (Vector((1, 0, 0)) if abs(t.y) > 0.95 else Vector((0, 1, 0))).cross(t).normalized(); y = t.cross(x)
            for j in range(seg): verts.append(path[i] + (x * math.cos(math.tau * j / seg) + y * math.sin(math.tau * j / seg)) * r)
        for i in range(n - 1):
            for j in range(seg):
                v0 = i * seg + j; v1 = i * seg + (j + 1) % seg; faces.append((v0, v1, v1 + seg, v0 + seg))
        s._emit(verts, faces, col, True)
        if caps: s.sphere(path[0], r, col, 4, seg); s.sphere(path[-1], r, col, 4, seg)
    def lathe(s, centre, profile, col, seg=24, sz=1.0):
        centre = Vector(centre); verts = []; faces = []; R = len(profile)
        for (r, y) in profile:
            for j in range(seg):
                a = math.tau * j / seg; verts.append(centre + Vector((r * math.sin(a), y, -r * math.cos(a) * sz)))
        for i in range(R - 1):
            for j in range(seg):
                v0 = i * seg + j; v1 = i * seg + (j + 1) % seg; faces.append((v0, v1, v1 + seg, v0 + seg))
        s._emit(verts, faces, col, True)
    def sweep(s, path, w, d, col, seg=10, n=2.0, color_at=None):
        """MeshBuilder.Sweep: a superellipse section (half width w[i], half depth d[i], exponent n) along a path, with
        round caps on open ends. color_at(i, j) colours path point i, section point j."""
        path = [Vector(p) for p in path]; m = len(path); sp = lambda v, e: math.copysign(abs(v) ** e, v)
        tan = [(path[1] - path[0] if i == 0 else path[-1] - path[-2] if i == m - 1 else path[i + 1] - path[i - 1]).normalized() for i in range(m)]
        prev = Vector((0, 0, -1)) if abs(tan[0].y) > 0.9 else Vector((0, 1, 0)); side = []; up = []
        for i in range(m):
            sd = tan[i].cross(prev)
            if sd.length < 1e-5: sd = tan[i].cross(Vector((1, 0, 0)))
            sd.normalize(); side.append(sd); up.append(sd.cross(tan[i]).normalized()); prev = up[-1]
        rings = []
        if w[0] > 1e-5 or d[0] > 1e-5:
            ln = min(w[0], d[0])
            for k in range(4, 0, -1):
                be = math.pi * 0.5 * k / 4; rings.append((path[0] - tan[0] * ln * math.sin(be), 0, w[0] * math.cos(be), d[0] * math.cos(be)))
        for i in range(m): rings.append((path[i], i, w[i], d[i]))
        if w[-1] > 1e-5 or d[-1] > 1e-5:
            ln = min(w[-1], d[-1])
            for k in range(1, 5):
                be = math.pi * 0.5 * k / 4; rings.append((path[-1] + tan[-1] * ln * math.sin(be), m - 1, w[-1] * math.cos(be), d[-1] * math.cos(be)))
        verts = []; cols = []; faces = []
        for (c, i, ww, dd) in rings:
            for j in range(seg):
                a = math.tau * j / seg
                verts.append(c + side[i] * ww * sp(math.cos(a), 2 / n) + up[i] * dd * sp(math.sin(a), 2 / n)); cols.append(color_at(i, j) if color_at else col)
        for r in range(len(rings) - 1):
            for j in range(seg):
                v0 = r * seg + j; v1 = r * seg + (j + 1) % seg; faces.append((v0, v1, v1 + seg, v0 + seg))
        s._emit(verts, faces, cols, False)
    def extrude(s, poly, depth, col):
        n = len(poly); f = [V(p[0], p[1], -depth / 2) for p in poly]; k = [V(p[0], p[1], depth / 2) for p in poly]
        s._emit(f, [tuple(range(n))], col, False); s._emit(k, [tuple(range(n))], col, False)
        for i in range(n): s.quad(f[i], f[(i + 1) % n], k[(i + 1) % n], k[i], col)
    def frustum4(s, c0, hx0, hz0, c1, hx1, hz1, col):
        c0 = Vector(c0); c1 = Vector(c1); hx1 = max(hx1, 0.001); hz1 = max(hz1, 0.001)
        B = lambda sx, sz: c0 + V(sx * hx0, 0, sz * hz0); T = lambda sx, sz: c1 + V(sx * hx1, 0, sz * hz1)
        cs = ((-1, -1), (1, -1), (1, 1), (-1, 1))
        for i in range(4):
            a = cs[i]; b = cs[(i + 1) % 4]; s.quad(B(*a), B(*b), T(*b), T(*a), col)
        s.quad(*[B(*c) for c in cs], col); s.quad(*[T(*c) for c in cs], col)
    def ring(s, c, r, tr, col, seg=16, tseg=6):
        c = Vector(c); s.tube([c + V(math.cos(math.tau * i / seg) * r, 0, math.sin(math.tau * i / seg) * r) for i in range(seg + 1)], tr, col, tseg, False)

    def build(s, name, at_x):
        import bmesh
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f)
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = True
        ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        for i, c in enumerate(s.c): ca.data[i].color = (lin(c[0]), lin(c[1]), lin(c[2]), 1)
        ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); ob.location.x = at_x
        mat = bpy.data.materials.get('Toon')
        if mat is None:
            mat = bpy.data.materials.new('Toon'); mat.use_nodes = True; nt = mat.node_tree
            bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
            at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'
            nt.links.new(at.outputs['Color'], bsdf.inputs['Base Color']); bsdf.inputs['Roughness'].default_value = 0.9
        me.materials.append(mat)
        print(name, len(s.v), 'verts')
        return ob

def reset_scene():
    for o in list(bpy.data.objects):
        if o.type in ('MESH',) : bpy.data.objects.remove(o, do_unlink=True)
    for l in [o for o in bpy.data.objects if o.type == 'LIGHT']:
        l.data.type = 'SUN'; l.data.energy = 3.5; l.rotation_euler = (math.radians(50), 0, math.radians(-35))
    w = bpy.context.scene.world or bpy.data.worlds.new('World'); bpy.context.scene.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.75, 0.85, 1.0, 1); bg.inputs[1].default_value = 0.9
    me = bpy.data.meshes.new('Ground'); me.from_pydata([(-30, -8, 0), (30, -8, 0), (30, 8, 0), (-30, 8, 0)], [], [(0, 1, 2, 3)])
    g = bpy.data.objects.new('Ground', me); bpy.context.scene.collection.objects.link(g)
    m = bpy.data.materials.get('Grass') or bpy.data.materials.new('Grass'); m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (0.25, 0.55, 0.16, 1); me.materials.append(m)
