# The 3D cumulus of World/Clouds.cs (Clouds.Mesh.cs): a heap of soft puffs over a flat base, built as one mesh. Ports
# line by line to Clouds.CloudShape / Clouds.BuildCloud. Model units: the base at y = 0, the top at y = 1, about 2 long
# (x) and 1 deep (z); in the game a cloud is scaled to 65..120 m.
#   - the base: low domes scattered over an elliptical footprint (no rows), smaller toward its rim; everything under
#     y = 0 is squashed smoothly into a thin layer: a flat underside that rounds off into the sides
#   - the body: domes over the inner footprint, rising toward a core set off the middle (so the heap leans)
#   - the heads: one to three big domes round the core
#   - the cauliflower: two generations of puffs sunk into the upper side of the body and heads, poking out of them
# Per vertex the mesh keeps what the shader needs: the normal of the whole heap (the gradient of a soft union of the
# puffs: one volume, lit as one) and how deep in a crease between puffs it lies (ambient occlusion). Faces buried inside
# another puff are left out. The sketch colours the vertices with an unlit preview of the game's shading (sun from the
# front left), on an emission material, so the shapes read as they will in the sky.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/clouds.py').read()). It builds its own scene ("Clouds").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'shim.py').read())
import random

# ---------------------------------------------------------------- the shape: a list of puffs (centre, radii, kind)
BASE, BODY, HEAD, BUMP = 0, 1, 2, 3

def cloud_shape(rnd, tower=0.5):
    R = lambda a, b: rnd.uniform(a, b)
    ln, dep = R(1.6, 2.4), R(0.8, 1.15)
    puffs = []
    def ell(x, z): return math.sqrt((x / (ln * 0.5)) ** 2 + (z / (dep * 0.5)) ** 2)
    # the base: low domes scattered over the footprint, kept apart, smaller toward its rim (cut flat at y = 0)
    tries = 0
    while tries < 400 and sum(1 for p in puffs if p[2] == BASE) < int(ln * dep * 6):
        tries += 1
        x, z = R(-0.5, 0.5) * ln, R(-0.5, 0.5) * dep
        e = ell(x, z)
        if e > 0.9: continue
        if any((p[0] - Vector((x, 0, z))).length < 0.22 for p in puffs): continue
        r = R(0.24, 0.34) * (1 - 0.35 * e * e)
        puffs.append((Vector((x, r * 0.1, z)), Vector((r * 1.3, r * 0.85, r * 1.2)), BASE))
    # the body: domes over the inner footprint, higher toward the core
    core = Vector((R(-0.22, 0.22) * ln, 0, R(-0.12, 0.12) * dep))
    m = rnd.randint(6, 9)
    for k in range(m):
        a = rnd.uniform(0, math.tau); d = math.sqrt(rnd.random()) * 0.62
        x, z = math.cos(a) * d * ln * 0.5, math.sin(a) * d * dep * 0.5
        h = max(0.0, 1 - ((Vector((x, 0, z)) - core).length / (ln * 0.55)) ** 2)
        r = R(0.24, 0.34) * (0.65 + 0.45 * h)
        y = 0.1 + h * (0.2 + 0.3 * tower)
        puffs.append((Vector((x, y, z)), Vector((r * 1.15, r * 0.95, r * 1.05)), BODY))
    # the heads: one to three big domes round the core, the first the highest
    n = rnd.randint(1, 3)
    for k in range(n):
        r = R(0.32, 0.42) * (1.12 if k == 0 else 0.85) * (0.85 + 0.3 * tower)
        off = Vector((0, 0, 0)) if k == 0 else Vector(((1 if k == 1 else -1) * R(0.22, 0.34) * ln, 0, R(-0.1, 0.1) * dep))
        c = core + off
        puffs.append((Vector((c.x, r * 0.7 + 0.1 + 0.25 * tower * (1.0 if k == 0 else 0.6), c.z)), Vector((r * 1.12, r, r * 1.02)), HEAD))
    # the cauliflower: two generations of puffs sunk into the upper side of the body and heads (each sticks out of the
    # heap by about a fifth of its parent), the second smaller, also on the first
    def sprout(kinds, count, size, sink):
        parents = [p for p in puffs if p[2] in kinds]
        weights = [p[1].x ** 2 for p in parents]
        tries = 0
        while count > 0 and tries < 300:
            tries += 1
            c, rad, _ = rnd.choices(parents, weights)[0]
            a = rnd.uniform(0, math.tau); up = rnd.uniform(0.2, 0.95)
            d = Vector((math.cos(a) * math.sqrt(1 - up * up), up, math.sin(a) * math.sqrt(1 - up * up)))
            r = rad.y * R(*size)
            q = c + Vector((d.x * rad.x, d.y * rad.y, d.z * rad.z)) * sink
            # it must stick out of the heap, not sink into another puff
            tip = q + d * r
            if any(field_q(tip, p) < 0.95 for p in puffs): continue
            puffs.append((q, Vector((r * 1.08, r * 0.95, r)), BUMP)); count -= 1
    sprout((BODY, HEAD), rnd.randint(9, 13), (0.42, 0.58), 0.72)
    sprout((HEAD, BUMP), rnd.randint(12, 18), (0.36, 0.5), 0.78)
    top = max(p[0].y + p[1].y for p in puffs)
    return [(p[0] / top, p[1] / top, p[2]) for p in puffs]

def field_q(p, puff):
    """How far out of a puff a point is: |(p - c) / r| (1 on its surface)."""
    c, r, _ = puff; d = p - c
    return math.sqrt((d.x / r.x) ** 2 + (d.y / r.y) ** 2 + (d.z / r.z) ** 2)

# ---------------------------------------------------------------- the mesh: ellipsoids, buried faces left out
SOFT = 3.0   # the soft union's falloff (larger: the heap's normal follows each puff more closely)

def heap_normal(p, puffs):
    g = Vector((0, 0, 0))
    for c, r, _ in puffs:
        d = p - c; q2 = (d.x / r.x) ** 2 + (d.y / r.y) ** 2 + (d.z / r.z) ** 2
        w = math.exp(-SOFT * (q2 - 1))
        g += Vector((d.x / (r.x * r.x), d.y / (r.y * r.y), d.z / (r.z * r.z))) * w
    return g.normalized() if g.length > 1e-9 else Vector((0, 1, 0))

def crease(p, n, i, puffs):
    """0 in the open .. 1 deep in a crease: how much of the other puffs lies just outside this point."""
    s = p + n * 0.12; occ = 0.0
    for k, (c, r, _) in enumerate(puffs):
        if k == i: continue
        q = field_q(s, (c, r, 0))
        occ += 0.6 * max(0.0, 1.0 - (q - 0.9) / 0.9)
    return min(1.0, occ)

BASE_SQUASH, BASE_SOFT = 0.12, 0.06   # under the base the heap is squashed to this much, setting in over about this

def cloud_mesh(puffs, sun=Vector((-0.55, 0.6, -0.58)).normalized(), coarse=False):
    verts = []; faces = []; cols = []
    lit = hexc('#ffffff'); shade = hexc('#b8c4dc'); deep = hexc('#97a6c4')
    for i, (c, r, kind) in enumerate(puffs):
        lat, lon = (16, 26) if r.y > 0.3 else (12, 20) if r.x > 0.2 else (8, 13)
        if coarse: lat, lon = lat * 3 // 5, lon * 3 // 5
        base = len(verts); inside = []
        for a in range(lat + 1):
            t = math.pi * a / lat
            for b in range(lon):
                ph = math.tau * b / lon
                u = Vector((math.sin(t) * math.cos(ph), math.cos(t), math.sin(t) * math.sin(ph)))
                p = c + Vector((u.x * r.x, u.y * r.y, u.z * r.z))
                nb = Vector((u.x / r.x, u.y / r.y, u.z / r.z)).normalized()
                # which other puffs hold it (a face is left out only when one puff holds all its corners)
                inside.append({k for k, q in enumerate(puffs) if k != i and field_q(p, q) < 0.985})
                nh = heap_normal(p, puffs)
                # (in the pockets between puffs the heap's normal can point back into the cloud: the puff's own holds)
                nh = nb.lerp(nh, max(0.0, min(1.0, nb.dot(nh) / 0.3))).normalized()
                ao = crease(p, nb, i, puffs)
                if p.y < 0:
                    # under the base the whole heap is squashed flat, smoothly: a flat soft underside instead of a cut
                    e = math.exp(p.y / BASE_SOFT); slope = BASE_SQUASH + (1 - BASE_SQUASH) * e
                    p = Vector((p.x, BASE_SQUASH * p.y - (1 - BASE_SQUASH) * BASE_SOFT * (1 - e), p.z))
                    nb = Vector((nb.x, nb.y / slope, nb.z)).normalized(); nh = Vector((nh.x, nh.y / slope, nh.z)).normalized()
                n = (nb * 0.4 + nh * 0.6).normalized()
                l = max(0.0, min(1.0, ((n.dot(sun) * 0.5 + 0.5) * 0.6 + max(p.y, 0) * 0.5 + n.y * 0.15 - 0.12) / 0.68))
                l = l * l * (3 - 2 * l)
                col = tuple(shade[k] + (lit[k] - shade[k]) * l for k in range(3))
                col = tuple(col[k] + (deep[k] - col[k]) * ao * 0.55 for k in range(3))
                verts.append(p); cols.append(col)
        for a in range(lat):
            for b in range(lon):
                v0 = base + a * lon + b; v1 = base + a * lon + (b + 1) % lon; v2, v3 = v1 + lon, v0 + lon
                if not (inside[v0 - base] & inside[v1 - base] & inside[v2 - base] & inside[v3 - base]):
                    faces.append((v0, v1, v2, v3))
    return verts, faces, cols

def build_obj(name, verts, faces, cols, at, sc, scale=1.0):
    import bmesh
    me = bpy.data.meshes.new(name); me.from_pydata([(v.x, -v.z, v.y) for v in verts], [], faces)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    for i, c in enumerate(cols): ca.data[i].color = (lin(c[0]), lin(c[1]), lin(c[2]), 1)
    ob = bpy.data.objects.new(name, me); sc.collection.objects.link(ob); ob.location = at; ob.scale = (scale,) * 3
    mat = bpy.data.materials.get('CloudPreview')
    if mat is None:
        mat = bpy.data.materials.new('CloudPreview'); mat.use_nodes = True; nt = mat.node_tree
        for n_ in list(nt.nodes):
            if n_.type != 'OUTPUT_MATERIAL': nt.nodes.remove(n_)
        out = next(n_ for n_ in nt.nodes if n_.type == 'OUTPUT_MATERIAL')
        em = nt.nodes.new('ShaderNodeEmission'); at_ = nt.nodes.new('ShaderNodeAttribute'); at_.attribute_name = 'Col'
        nt.links.new(at_.outputs['Color'], em.inputs['Color']); nt.links.new(em.outputs[0], out.inputs['Surface'])
    me.materials.append(mat)
    return ob

def build():
    sc = bpy.data.scenes.get('Clouds') or bpy.data.scenes.new('Clouds')
    for o in list(sc.collection.objects): bpy.data.objects.remove(o, do_unlink=True)
    w = bpy.data.worlds.get('CloudSky') or bpy.data.worlds.new('CloudSky'); sc.world = w; w.use_nodes = True
    bg = next(n_ for n_ in w.node_tree.nodes if n_.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.32, 0.6, 0.95, 1); bg.inputs[1].default_value = 1.0
    try: bpy.context.window.scene = sc
    except Exception as e: print('scene switch:', e)
    rnd = random.Random(5150)
    for i in range(6):
        puffs = cloud_shape(rnd, tower=i / 5)
        v, f, c = cloud_mesh(puffs)
        build_obj(f'cloud_{i}', v, f, c, ((i % 3) * 3.0 - 3.0, (i // 3) * 2.0, 0), sc)
        print(f'cloud_{i}: {len(puffs)} puffs, {sum(len(x) - 2 for x in f)} tris')

build()
