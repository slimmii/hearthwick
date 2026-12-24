# The halls of Emberhold: the dwarves' city inside the mountain, behind the gate. A design sketch, nothing in Scripts/ mirrors
# it yet. A cavern two hundred paces long whose walls step back in terraces; every home is carved into a terrace's face and has
# the next terrace's street for its roof. A plot here is a stretch of rock FACE, dragged out along the street and into the rock
# (the same 1.5 m tiles); what is marked is hewn out, then dressed, then furnished. Bays nobody has carved yet are bare rock with
# survey posts before them. Emberhold's own stone, bronze, runes and forge light (dwarfhold.py), the kit of proplook.py, the
# people of dwarffolk.py.
# Game metres, y up; the city: x across, z into the mountain (the gate at z = 0). A face's own frame: it looks along -z.
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/dwarfhalls.py -- OUT.png VIEW SAMPLES W H
#   VIEW: city, street, terrace, plaza (the city) | carve | home, hall. Several of one scene, comma separated: OUT_<view>.png
import sys, os, math, random, time
S = os.path.dirname(os.path.abspath(__file__)) + '/'
T0 = time.time(); ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); VS = VIEW.split(',')
def borrow(name, cut, **kw):
    """Another sketch's shapes, in a namespace of their own (without what it renders)."""
    ns = {'__file__': S + name, '__name__': name, **kw}; exec(compile(open(S + name).read().rsplit(cut, 1)[0], name, 'exec'), ns); return ns
PR = borrow('proplook.py', 'if bpy.app.background:'); FO = borrow('dwarffolk.py', 'if bpy.app.background and'); HO = borrow('dwarfhold.py', '\nbuild()')
exec(open(S + 'faceted.py').read())
wall, frus, plain, gem, merlons, corbels, rune, flame = (HO[k] for k in ('wall', 'frus', 'plain', 'gem', 'merlons', 'corbels', 'rune', 'flame')); RUNES = list(HO['RUNES'])
plate, barrel, crate, sack, bucket = (PR[k] for k in ('plate', 'barrel', 'crate', 'sack', 'bucket')); dwarf, LOOKS = FO['dwarf'], FO['LOOKS']; curve = FO['curve']
Ash, AshD, AshL, Rock, RockD, RockL, Deep, Joint = (HO[k] for k in ('Ash', 'AshD', 'AshL', 'Rock', 'RockD', 'RockL', 'Deep', 'Joint')); Bronze, BronzeD, BronzeL, Verd, Gold, Iron = (HO[k] for k in ('Bronze', 'BronzeD', 'BronzeL', 'Verd', 'Gold', 'Iron'))
Lit, Coal, Fire, FireC = (HO[k] for k in ('Lit', 'Coal', 'Fire', 'FireC')); Molt, MoltL = hexc('#ff7a1c'), hexc('#ffc04a'); Cry, CryL, Shroom, Mark = hexc('#4fd6d0'), hexc('#a6f4ea'), hexc('#7fe3b0'), hexc('#5fe0ff')
GLOW = {Lit: 2.6, Coal: 3.0, Fire: 5.0, FireC: 6.5, Molt: 3.6, MoltL: 5.0, Cry: 2.4, CryL: 3.6, Shroom: 1.6, Mark: 4.0}
Wood, WoodD, WoodL = P.Wood, P.WoodDark, P.WoodLight; Red, Teal_, Ochre, Plum, Green, Cream = hexc('#a83a30'), hexc('#2f6f78'), hexc('#d59a3a'), hexc('#5b3f78'), hexc('#4c6b45'), hexc('#eadfc4'); FurC, FurL = hexc('#8a6a4c'), hexc('#cdb28c')

# ------------------------------------------------------------------ the scene, its one material
sc = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def new_toon(fog_len, fog_col):
    """Vertex colours, what is lit shines (the colour's alpha says how much), and far things sink into the hall's haze."""
    m = bpy.data.materials.new('Hall'); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'
    nt.links.new(at.outputs['Color'], p.inputs['Base Color']); nt.links.new(at.outputs['Color'], p.inputs['Emission Color']); g = nt.nodes.new('ShaderNodeAttribute'); g.attribute_name = 'Glow'; nt.links.new(g.outputs['Fac'], p.inputs['Emission Strength']); p.inputs['Roughness'].default_value = 0.72
    n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 5; n.inputs['Detail'].default_value = 4; ge = nt.nodes.new('ShaderNodeNewGeometry'); nt.links.new(ge.outputs['Position'], n.inputs['Vector']); bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = 0.16; bp.inputs['Distance'].default_value = 0.08; nt.links.new(n.outputs[0], bp.inputs['Height']); nt.links.new(bp.outputs[0], p.inputs['Normal'])
    if fog_len:
        cd = nt.nodes.new('ShaderNodeCameraData'); mt = nt.nodes.new('ShaderNodeMath'); mt.operation = 'DIVIDE'; mt.inputs[1].default_value = -fog_len; ex = nt.nodes.new('ShaderNodeMath'); ex.operation = 'EXPONENT'; iv = nt.nodes.new('ShaderNodeMath'); iv.operation = 'SUBTRACT'; iv.inputs[0].default_value = 1.0
        lp = nt.nodes.new('ShaderNodeLightPath'); mu = nt.nodes.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = (*[lin(v) for v in fog_col], 1); mx = nt.nodes.new('ShaderNodeMixShader')
        nt.links.new(cd.outputs['View Distance'], mt.inputs[0]); nt.links.new(mt.outputs[0], ex.inputs[0]); nt.links.new(ex.outputs[0], iv.inputs[1]); nt.links.new(iv.outputs[0], mu.inputs[0]); nt.links.new(lp.outputs['Is Camera Ray'], mu.inputs[1]); nt.links.new(mu.outputs[0], mx.inputs[0]); nt.links.new(p.outputs[0], mx.inputs[1]); nt.links.new(em.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs['Surface'])
    return m
MAT = None; TOTAL = [0]
def put(name, b, at=(0, 0, 0), yaw=0.0, smooth=False):
    """A builder's shapes as an object; smooth: rounded things (people), else only what the builder rounded."""
    import array
    me = bpy.data.meshes.new(name); me.from_pydata(b.v, [], b.f)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    flat = getattr(b, 'flat', set()); me.polygons.foreach_set('use_smooth', [i not in flat for i in range(len(me.polygons))])
    L_ = {}; col = array.array('f'); glo = array.array('f')
    for c in b.c:
        if c not in L_: L_[c] = (lin(c[0]), lin(c[1]), lin(c[2]), 1.0)
        col.extend(L_[c]); glo.append(GLOW.get(c, 0.0))
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', col); me.attributes.new('Glow', 'FLOAT', 'POINT').data.foreach_set('value', glo); me.materials.append(MAT)
    TOTAL[0] += sum(len(f) - 2 for f in b.f); return inst(name, me, at, yaw)
def inst(name, me, at, yaw=0.0, k=1.0):
    o = bpy.data.objects.new(name, me); o.location = (at[0], -at[2], at[1]); o.rotation_euler = (0, 0, math.radians(yaw)); o.scale = (k, k, k); sc.collection.objects.link(o); return o
def lamp(x, y, z, e, col='#ffb05c', size=0.25):
    l = bpy.data.lights.new('L', 'POINT'); l.energy = e; l.color = tuple(lin(v) for v in hexc(col)); l.shadow_soft_size = size; o = bpy.data.objects.new('L', l); o.location = (x, -z, y); sc.collection.objects.link(o); return o
def area(at, to, col, e, size):
    l = bpy.data.lights.new('A', 'AREA'); l.energy = e; l.color = tuple(lin(v) for v in hexc(col)); l.size = size; o = bpy.data.objects.new('A', l); a, t = Vector((at[0], -at[2], at[1])), Vector((to[0], -to[2], to[1])); o.location = a; o.rotation_euler = (t - a).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
def hv(i, j=0): return H(int(i) + 7, int(j) + 3)
def noise(x, y, z, s=0):
    x0, y0, z0 = math.floor(x), math.floor(y), math.floor(z); f = lambda t: t * t * (3 - 2 * t); fx, fy, fz = f(x - x0), f(y - y0), f(z - z0); r = 0
    for i in (0, 1):
        for j in (0, 1):
            for k in (0, 1): r += H(x0 + i + (z0 + k) * 131 + s * 977, y0 + j + 57 * s) * (fx if i else 1 - fx) * (fy if j else 1 - fy) * (fz if k else 1 - fz)
    return r

# ------------------------------------------------------------------ shapes the dwarves love: cut corners
def cut(w, h, c, y=0.0): return [(-w / 2, y), (-w / 2, y + h - c), (-w / 2 + c, y + h), (w / 2 - c, y + h), (w / 2, y + h - c), (w / 2, y)]
def octo(w, h, c, y=0.0): return [(-w / 2 + c, y), (-w / 2, y + c), (-w / 2, y + h - c), (-w / 2 + c, y + h), (w / 2 - c, y + h), (w / 2, y + h - c), (w / 2, y + c), (w / 2 - c, y)]
def frame(b, inn, out, z0, z1, col, close=False, seed=0, joint=True):
    """A moulding of blocks between two outlines, its front at z0, its back at z1."""
    n = len(inn)
    for i in range(n if close else n - 1):
        j = (i + 1) % n; a, c, d, e = inn[i], inn[j], out[j], out[i]; ln = math.hypot(c[0] - a[0], c[1] - a[1]); m = max(1, round(ln / 0.55)) if joint else 1
        for k in range(m):
            L2 = lambda p, q, t: (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t); g = 0.012 / max(ln, 0.1) if joint else 0; t0, t1 = k / m + g, (k + 1) / m - g; q = [L2(a, c, t0), L2(a, c, t1), L2(e, d, t1), L2(e, d, t0)]; cc = shade(col, (hv(seed + i * 7, k) - 0.5) * 0.18)
            b.quad(*[V(*p, z0) for p in q], cc)
            for u in range(4): p0, p1 = q[u], q[(u + 1) % 4]; b.quad(V(*p0, z0), V(*p1, z0), V(*p1, z1), V(*p0, z1), dark(cc, 0.12))
def ground(b, f, x0, x1, z0, z1, cell, col):
    nx, nz = max(1, round((x1 - x0) / cell)), max(1, round((z1 - z0) / cell)); X_ = [x0 + (x1 - x0) * i / nx for i in range(nx + 1)]; Z_ = [z0 + (z1 - z0) * i / nz for i in range(nz + 1)]
    for i in range(nx):
        for j in range(nz): b.quad(V(X_[i], f(X_[i], Z_[j]), Z_[j]), V(X_[i + 1], f(X_[i + 1], Z_[j]), Z_[j]), V(X_[i + 1], f(X_[i + 1], Z_[j + 1]), Z_[j + 1]), V(X_[i], f(X_[i], Z_[j + 1]), Z_[j + 1]), col(i, j) if callable(col) else col)
def flags(b, x0, x1, z0, z1, y, size, col, seed, gap=0.03, thick=0.05):
    """Paving: slabs in courses, no two of a tone."""
    r = 0; z = z0
    while z < z1 - 0.05:
        d = min(size * (0.8 + 0.4 * hv(seed, r)), z1 - z); x = x0 - size * hv(seed + 1, r)
        while x < x1:
            w = size * (0.9 + 0.7 * hv(seed + r * 13, int(x * 3))); a, e = max(x, x0), min(x + w, x1)
            if e - a > 0.08: h = hv(seed + r, int(x * 5)); c = shade(col, (h - 0.5) * 0.2); t = thick * (0.6 + 0.6 * h); g = gap; b.quad(V(a + g, y + t, z + g), V(e - g, y + t, z + g), V(e - g, y + t, z + d - g), V(a + g, y + t, z + d - g), c); b.quad(V(a + g, y + t, z + g), V(e - g, y + t, z + g), V(e, y, z), V(a, y, z), dark(c, 0.2)); b.quad(V(a + g, y + t, z + g), V(a + g, y + t, z + d - g), V(a, y, z + d), V(a, y, z), dark(c, 0.12)); b.quad(V(e - g, y + t, z + g), V(e - g, y + t, z + d - g), V(e, y, z + d), V(e, y, z), dark(c, 0.12)); b.quad(V(a + g, y + t, z + d - g), V(e - g, y + t, z + d - g), V(e, y, z + d), V(a, y, z + d), dark(c, 0.1))
            x += w
        z += d
RK, RKD, RKL = hexc('#6f635f'), hexc('#4b4449'), hexc('#93827a')
def rough(b, x0, x1, y0, y1, seed, amp=0.7, cell=0.75, hole=None, back=0.0, edge=False, tone=0.0):
    """Bare rock looking along -z: beds worn back under hard ledges, broken faces; hole(x, y): left out."""
    nx, ny = max(2, round((x1 - x0) / cell)), max(2, round((y1 - y0) / cell)); g = []
    for j in range(ny + 1):
        row = []
        for i in range(nx + 1):
            x, y = x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny; bed = (y / 1.7 + noise(x / 5, 0, seed, 3) * 1.6) % 1.0; d = amp * (0.75 * (noise(x / 2.4, y / 2.0, seed, 1) - 0.35) + 0.42 * (noise(x / 0.9, y / 0.7, seed, 2) - 0.5) + 0.4 * (bed ** 2 if bed < 0.85 else (1 - bed) / 0.15 * 0.72))
            jx = (hv(seed + i, j) - 0.5) * cell * 0.45 if 0 < i < nx else 0; jy = (hv(seed + j, i + 50) - 0.5) * cell * 0.4 if 0 < j < ny else 0
            if edge and (i in (0, nx) or j in (0, ny)): d = 0
            row.append(V(x + jx, y + jy, back - d))
        g.append(row)
    for j in range(ny):
        for i in range(nx):
            q = (g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]); m = sum(q, Vector()) / 4
            if hole and hole(m.x, m.y): continue
            t = noise(m.x / 3, m.y / 0.8, seed, 5); c = mix(mix(RKD, RK, min(1, 0.35 + t)), RKL, max(0, noise(m.x / 6, m.y / 2.5, seed, 6) - 0.45) * 1.2); c = shade(c, tone)
            for tri in ((q[0], q[1], q[2]), (q[0], q[2], q[3])) if (i + j) % 2 else ((q[0], q[1], q[3]), (q[1], q[2], q[3])): b.tri(*tri, shade(c, (hv(seed + i * 3, j * 7 + (tri[1] is q[1])) - 0.5) * 0.12))
def rubble(b, x, z, r, h, seed, n=16, y=0.0):
    for k in range(n): a = hv(seed, k) * 6.28; d = r * math.sqrt(hv(seed + 1, k)); s = (0.1 + 0.2 * hv(seed + 2, k)) * (1.25 - 0.5 * d / r); b.lump((x + math.cos(a) * d, y + h * (1 - d / r) * (0.4 + 0.6 * hv(seed + 3, k)) + s * 0.35, z + math.sin(a) * d), (s * 1.2, s * 0.85, s), shade(RK, (hv(seed + 4, k) - 0.4) * 0.3), seed * 31 + k, 1, 0.2, box=0.4)

def wall(b, p0, p1, p2, p3, col, seed, course=0.6, block=1.1, joints=True, behind=None):
    """Cut stone: blocks in courses, half over each other, a joint round every one, no two of a tone, a few proud of the rest."""
    p0, p1, p2, p3 = map(Vector, (p0, p1, p2, p3)); behind = Vector(behind) if behind is not None else (p0 + p2) / 2 + V(0, 0, 9); up = ((p3 - p0).length + (p2 - p1).length) / 2; wide = ((p1 - p0).length + (p2 - p3).length) / 2
    n = (p1 - p0).cross(p3 - p0).normalized(); n = -n if n.dot((p0 + p2) / 2 - behind) < 0 else n; rows = max(1, round(up / course)); m = max(1, round(wide / block)); at = lambda u, v: (p0 + (p1 - p0) * u) * (1 - v) + (p3 + (p2 - p3) * u) * v; b.quad(p0, p1, p2, p3, mix(Joint, col, 0.12)); gx, gy = 0.012 / max(wide, 0.1), 0.012 / max(up, 0.1)
    for r in range(rows):
        cuts = [0.0] + [(k + (0.5 if r % 2 else 0.0) + 0.24 * (hv(seed + r, k) - 0.5)) / m for k in range(0 if r % 2 else 1, m)] + [1.0]
        for k in range(len(cuts) - 1):
            h = hv(seed + r * 57, k); c = mix(shade(col, (h - 0.5) * 0.26), (hexc('#8a6f5c'), hexc('#7d7f88'))[k % 2], 0.16 * hv(seed + r, k + 40)); o = n * (0.014 + 0.02 * hv(seed + r * 31, k)); a, e, d, f = cuts[k] + gx, cuts[k + 1] - gx, r / rows + gy, (r + 1) / rows - gy; q = [at(a, d) + o, at(e, d) + o, at(e, f) + o, at(a, f) + o]; b.quad(*q, c)
            for i in range(4): j = (i + 1) % 4; b.quad(q[i], q[j], q[j] - o, q[i] - o, dark(c, 0.3) if i == 0 else light(c, 0.1) if i == 2 else dark(c, 0.15))
def rune(b, c, r, k, col=None, w=0.24):
    """A rune on a face that looks along -z: flat strokes, r half its height."""
    c = Vector(c); t = w * r * 0.62
    for st in HO['RUNES'][k]:
        for p, q in zip(st, st[1:]):
            p, q = V(-p[0], p[1] - 2, 0) * (r / 2), V(-q[0], q[1] - 2, 0) * (r / 2); d = (q - p).normalized(); s = V(-d.y, d.x, 0) * t; e = d * t * 0.8; z = V(0, 0, -0.05); Q = [c + p - e - s, c + q + e - s, c + q + e + s, c + p - e + s]; b.quad(*[v + z for v in Q], col or Lit); [b.quad(Q[i], Q[(i + 1) % 4], Q[(i + 1) % 4] + z, Q[i] + z, col or Lit) for i in range(4)]
HO['wall'] = wall                          # (its frustums are laid of the same blocks)

# ------------------------------------------------------------------ light and small things
def crystal(b, c, h, r, seed, col=Cry, n=5):
    c = Vector(c)
    for k in range(n):
        a = math.tau * k / n + hv(seed, k); t = 0.0 if k == 0 else 0.35 + 0.25 * hv(seed, k + 9); d = Vector((math.cos(a) * t, 1, math.sin(a) * t)).normalized(); ln = h * (1 if k == 0 else 0.45 + 0.35 * hv(seed + 1, k)); rr = r * (1 if k == 0 else 0.6); u = d.orthogonal().normalized(); v = d.cross(u); o = c + Vector((math.cos(a), 0, math.sin(a))) * r * (0 if k == 0 else 0.8)
        R0 = [o + (u * math.cos(math.tau * i / 6) + v * math.sin(math.tau * i / 6)) * rr * 0.8 for i in range(6)]; R1 = [p + d * ln * 0.72 + (p - o) * 0.25 for p in R0]; tip = o + d * ln
        for i in range(6): j = (i + 1) % 6; b.quad(R0[i], R0[j], R1[j], R1[i], CryL if (i + k) % 3 == 0 and col == Cry else col); b.tri(R1[i], R1[j], tip, CryL if col == Cry else col)
def lantern(b, x, y, z, s=1.0, hang=0.0):
    """A bronze cage round a light, cut-cornered; hang: how long its chain."""
    b.turned((x, y, z), [(0.02 * s, -0.16 * s), (0.13 * s, -0.13 * s), (0.15 * s, -0.09 * s)], BronzeD, 6); b.turned((x, y, z), [(0.115 * s, -0.09 * s), (0.125 * s, 0.05 * s), (0.105 * s, 0.13 * s)], Lit, 6); b.turned((x, y, z), [(0.17 * s, 0.13 * s), (0.15 * s, 0.17 * s), (0.05 * s, 0.25 * s), (0.02 * s, 0.3 * s)], Bronze, 6)
    for k in range(6): a = math.tau * k / 6; b.beam((x + math.cos(a) * 0.137 * s, y - 0.09 * s, z + math.sin(a) * 0.137 * s), (x + math.cos(a) * 0.137 * s, y + 0.14 * s, z + math.sin(a) * 0.137 * s), 0.022 * s, 0.022 * s, BronzeL)
    if hang: b.cyl((x, y + 0.28 * s, z), (x, y + 0.28 * s + hang, z), 0.012 * s, 0.012 * s, Iron, 5)
def bracket(b, x, y, z, s=1.0):
    """A lantern on an arm out of a face looking along -z."""
    b.box((x, y + 0.42 * s, z), (0.12 * s, 0.4 * s, 0.06), BronzeD); b.beam((x, y + 0.5 * s, z), (x, y + 0.5 * s, z - 0.42 * s), 0.05 * s, 0.05 * s, Bronze); b.beam((x, y + 0.28 * s, z), (x, y + 0.48 * s, z - 0.3 * s), 0.035 * s, 0.035 * s, Bronze); lantern(b, x, y + 0.12 * s, z - 0.4 * s, s)
def post(b, x=0, z=0, y=0.0):
    """A street lamp: a stone foot with a rune, a bronze shaft with collars, a cage."""
    with b.push((x, y, z)):
        b.turned((0, 0, 0), [(0.36, 0), (0.36, 0.16), (0.26, 0.24), (0.22, 0.72), (0.28, 0.78), (0.28, 0.9), (0.12, 0.98)], Ash, 8, 3, twist=0)
        b.turned((0, 0.95, 0), [(0.075, 0), (0.06, 0.3), (0.095, 0.34), (0.095, 0.4), (0.055, 0.45), (0.05, 1.35), (0.11, 1.42), (0.13, 1.5), (0.05, 1.56)], Bronze, 8, 4); lantern(b, 0, 2.7, 0, 1.9)
def brazier(b, x, y, z, s=1.0, seed=1):
    b.turned((x, y, z), [(0.42 * s, 0), (0.42 * s, 0.14 * s), (0.2 * s, 0.24 * s), (0.17 * s, 0.6 * s), (0.3 * s, 0.7 * s)], Ash, 8, seed); b.turned((x, y, z), [(0.26 * s, 0.7 * s), (0.56 * s, 0.92 * s), (0.6 * s, 1.06 * s), (0.5 * s, 1.06 * s), (0.3 * s, 0.95 * s), (0.0, 0.92 * s)], Bronze, 8, seed + 1); flame(b, x, y + 0.93 * s, z, 0.62 * s, seed)
def shrooms(b, x, y, z, s, seed, n=5, glow=True):
    for k in range(n):
        a = hv(seed, k) * 6.28; d = 0.3 * s * math.sqrt(hv(seed + 1, k)); h = s * (0.25 + 0.5 * hv(seed + 2, k)); r = s * (0.1 + 0.12 * hv(seed + 3, k)); X_, Z_ = x + math.cos(a) * d, z + math.sin(a) * d; b.turned((X_, y, Z_), [(r * 0.35, 0), (r * 0.25, h * 0.8)], Cream, 6, k); b.turned((X_, y + h * 0.72, Z_), [(r * 0.3, 0.0), (r * 0.95, -0.02 * s), (r * 1.05, 0.03 * s), (r * 0.7, r * 0.6), (0.0, r * 0.85)], hexc('#b5544a') if k % 3 else hexc('#d59a3a'), 9, k); b.turned((X_, y + h * 0.7, Z_), [(r * 0.3, 0.0), (r * 0.85, -0.012 * s)], Shroom if glow else Cream, 9, k)
def moss(b, x, y, z, rx, rz, seed, col=hexc('#6d8a4a')): b.lump((x, y, z), (rx, 0.12, rz), col, seed, 1, 0.25)
def pot(b, x, y, z, seed, s=1.0): b.turned((x, y, z), [(0.3 * s, 0), (0.42 * s, 0.1 * s), (0.4 * s, 0.38 * s), (0.45 * s, 0.42 * s), (0.45 * s, 0.5 * s), (0.36 * s, 0.5 * s), (0.34 * s, 0.42 * s), (0, 0.42 * s)], Ash, 8, seed); shrooms(b, x, y + 0.4 * s, z, 0.8 * s, seed, 6)
def flag(b, x, y, z, w, h, c1, c2, k, seed=0):
    """A banner down a face: two tails, a border, a rune or a hammer on it."""
    n = 8; b.cyl((x - w / 2 - 0.1, y, z - 0.05), (x + w / 2 + 0.1, y, z - 0.05), 0.035, 0.035, Bronze, 6)
    for s in (-1, 1): b.sphere((x + s * (w / 2 + 0.13), y, z - 0.05), 0.06, Gold, 5, 7)
    for i in range(n):
        for j in range(5):
            u0, u1 = j / 5 - 0.5, (j + 1) / 5 - 0.5; v0, v1 = i / n, (i + 1) / n; F_ = lambda u, v: V(x + u * w, y - v * h * (1 - 0.0) - (0.16 * w * (1 - abs(u) * 2) * -1 if v == 1 else 0), z - 0.05 - 0.05 * math.sin(v * 5 + u * 4 + seed) * v); b.quad(F_(u0, v0), F_(u1, v0), F_(u1, v1), F_(u0, v1), c2 if j in (0, 4) or i == 0 else shade(c1, 0.06 * math.sin(i * 1.3 + j)))
    if k == 'hammer': b.box((x, y - h * 0.47, z - 0.13), (w * 0.09, h * 0.36, 0.03), c2); b.box((x, y - h * 0.33, z - 0.14), (w * 0.44, h * 0.12, 0.04), c2)
    else: rune(b, (x, y - h * 0.46, z - 0.07), w * 0.36, k, c2, 0.24)
def rail(b, x0, x1, y, z, seed=0, gap=None):
    """A balustrade along x: a kerb, squat turned posts, a broad top."""
    n = max(1, round((x1 - x0) / 0.62)); b.box(((x0 + x1) / 2, y + 0.09, z), (x1 - x0, 0.18, 0.34), AshD); b.box(((x0 + x1) / 2, y + 0.93, z), (x1 - x0, 0.16, 0.38), Ash); b.box(((x0 + x1) / 2, y + 1.03, z), (x1 - x0, 0.06, 0.3), AshL)
    for i in range(n): x = x0 + (i + 0.5) * (x1 - x0) / n; b.turned((x, y + 0.18, z), [(0.13, 0), (0.09, 0.1), (0.15, 0.34), (0.09, 0.58), (0.13, 0.68)], shade(Ash, (hv(seed, i) - 0.5) * 0.16), 4, 0, twist=0)
def pier(b, x, y, z, s=1.0, lit=False):
    b.turned((x, y, z), [(0.42 * s, 0), (0.42 * s, 0.2 * s), (0.32 * s, 0.26 * s), (0.3 * s, 1.2 * s), (0.42 * s, 1.28 * s), (0.42 * s, 1.44 * s), (0, 1.6 * s)], Ash, 4, 5, twist=0)
def cart(b, load=True, seed=0):
    """A mine cart on four little wheels, ore and crystal in it."""
    lo, hi = [V(-0.42, 0.34, -0.62), V(0.42, 0.34, -0.62), V(0.42, 0.34, 0.62), V(-0.42, 0.34, 0.62)], [V(-0.56, 0.95, -0.8), V(0.56, 0.95, -0.8), V(0.56, 0.95, 0.8), V(-0.56, 0.95, 0.8)]
    for i in range(4):
        j = (i + 1) % 4; b.quad(lo[i], lo[j], hi[j], hi[i], shade(Wood, -0.1 * (i % 2))); b.beam(lo[i], hi[i], 0.09, 0.09, Iron); b.beam(hi[i], hi[j], 0.1, 0.09, Iron); m = lambda t: (lo[i].lerp(hi[i], t), lo[j].lerp(hi[j], t)); b.beam(*m(0.4), 0.07, 0.03, BronzeD)
    b.quad(*lo, WoodD)
    for s in (-1, 1):
        for z in (-0.42, 0.42): b.cyl((s * 0.36, 0.2, z), (s * 0.46, 0.2, z), 0.2, 0.2, Iron, 12); b.cyl((s * 0.46, 0.2, z), (s * 0.5, 0.2, z), 0.07, 0.05, Gold, 8)
    if load:
        for k in range(16): b.lump(((hv(seed, k) - 0.5) * 0.85, 0.86 + 0.24 * hv(seed + 1, k), (hv(seed + 2, k) - 0.5) * 1.3), 0.17 + 0.06 * hv(seed + 3, k), shade(RKD, 0.12 * hv(seed + 4, k)) if k % 4 else Gold, seed + k, 1, 0.2, box=0.3)
        crystal(b, (0.1, 1.0, 0.1), 0.5, 0.09, seed)
def rails(b, a, c, sleepers=True):
    a, c = Vector(a), Vector(c); d = (c - a).normalized(); s = Vector((d.z, 0, -d.x)); n = int((c - a).length / 0.55)
    for q in (-1, 1): b.beam(a + s * 0.41 * q + V(0, 0.1, 0), c + s * 0.41 * q + V(0, 0.1, 0), 0.06, 0.1, Iron)
    for i in range(n): p = a + d * (i + 0.5) * 0.55; b.beam(p - s * 0.62 + V(0, 0.03, 0), p + s * 0.62 + V(0, 0.03, 0), 0.17, 0.07, shade(WoodD, (hv(i) - 0.5) * 0.2))
def chandelier(b, x, y, z, r, chain, seed=0, n=8):
    """An iron and bronze ring on chains, a flame on every arm."""
    b.lathe((x, y, z), [(r, -0.06 * r), (r * 1.06, -0.05 * r), (r * 1.06, 0.05 * r), (r, 0.06 * r), (r * 0.95, 0.05 * r), (r * 0.95, -0.05 * r), (r, -0.06 * r)], Bronze, 16); b.lathe((x, y, z), [(r * 0.45, -0.05 * r), (r * 0.5, 0), (r * 0.45, 0.05 * r), (r * 0.4, 0), (r * 0.45, -0.05 * r)], BronzeD, 12)
    for k in range(n):
        a = math.tau * k / n; d = V(math.cos(a), 0, math.sin(a)); c = V(x, y, z); b.beam(c + d * r * 0.45, c + d * r, 0.05 * r, 0.05 * r, BronzeD); b.turned(tuple(c + d * r * 1.02), [(0.03 * r, -0.12 * r), (0.11 * r, 0.03 * r), (0.12 * r, 0.09 * r), (0.0, 0.07 * r)], BronzeL, 7, k); q = c + d * r * 1.02 + V(0, 0.08 * r, 0); b.lump(tuple(q + V(0, 0.09 * r, 0)), (0.05 * r, 0.12 * r, 0.05 * r), FireC, k, 1, 0.1)
        if k % 2 == 0: b.beam(c + d * r * 0.98, c + V(0, r * 1.15, 0), 0.025 * r, 0.025 * r, Iron)
    b.cyl((x, y + r * 1.1, z), (x, y + chain, z), 0.03 * r, 0.03 * r, Iron, 6)

# ------------------------------------------------------------------ doors, windows, the faces of the homes
def leaf(b, w, h, c, z, seed, col=WoodD):
    """A door of planks under straps of bronze, its middle a boss and a ring."""
    plate(b, cut(w, h, c), z - 0.06, z + 0.02, col); n = max(3, round(w / 0.22))
    for i in range(1, n): x = -w / 2 + w * i / n; b.box((x, (h - (c if abs(x) > w / 2 - c else 0)) / 2, z - 0.065), (0.02, h - (c if abs(x) > w / 2 - c else 0) - 0.05, 0.015), dark(col, 0.45))
    for y in (0.22 * h, 0.72 * h):
        b.box((0, y, z - 0.085), (w * 0.94, 0.13 * h / 2, 0.04), BronzeD); 
        for i in range(5): b.sphere((-w * 0.4 + w * 0.2 * i, y, z - 0.11), 0.024 * h / 2, Gold, 4, 6)
    b.box((0, h / 2, z - 0.08), (0.05, h * 0.98, 0.03), BronzeD); gem(b, (0, h * 0.47, z - 0.08), 0.17 * w, 0.13 * h, 0.09, BronzeL); b.ring((w * 0.24, h * 0.44, z - 0.12), 0.0, 0.0, Gold) if False else None
def door(b, x, y, z, w, h, seed, f=0.28, col=WoodD, light_=True, steps=True):
    """A doorway in a face at z: a broad cut-cornered frame of blocks, a keystone with a rune, a leaf, two steps before it."""
    c = w * 0.27
    with b.push((x, y, z)):
        frame(b, cut(w, h, c), cut(w + 2 * f, h + f, c + f * 0.55), -0.32, 0.05, AshL, seed=seed); frame(b, cut(w - 0.12, h - 0.06, c - 0.02), cut(w, h, c), -0.22, 0.05, Bronze, joint=False); plate(b, cut(w, h, c), -0.06, 0.05, Deep); leaf(b, w - 0.1, h - 0.05, c, -0.08, seed, col)
        frus(b, (-0.19, 0.19, -0.36, 0.0, h - 0.02), (-0.3, 0.3, -0.4, 0.0, h + f + 0.16), Ash, seed, joints=False); rune(b, (0, h + f * 0.55 + 0.06, -0.4), 0.16, RUNES[seed % len(RUNES)], Lit, 0.2)
        if steps:
            for k in range(2): b.box((0, -y * 0 + 0.07 - 0.0 - 0.14 * k * 0 + (0.0 if k == 0 else -0.0), -0.45 - 0.3 * k), (w + 0.9 + 0.5 * k, 0.16 - 0.07 * k, 0.6 if k == 0 else 0.4), shade(AshD, 0.08 * k))
def window(b, x, y, z, w, h, seed, f=0.15, col=Ash, sill=True):
    """A lit window: a cut-cornered frame, bronze bars in a lozenge."""
    c = w * 0.28
    with b.push((x, y, z)):
        frame(b, octo(w, h, c), octo(w + 2 * f, h + 2 * f, c + f * 0.6, -f), -0.22, 0.05, AshL if col == Ash else col, True, seed, False); plate(b, octo(w, h, c), -0.1, 0.05, Lit); t = 0.035 + 0.02 * w
        for p, q in (((-w / 2, h / 2), (0, h)), ((0, h), (w / 2, h / 2)), ((w / 2, h / 2), (0, 0)), ((0, 0), (-w / 2, h / 2)), ((0, 0), (0, h))): b.beam((p[0], p[1], -0.12), (q[0], q[1], -0.12), t, t, BronzeD)
        if sill: b.box((0, -f - 0.05, -0.17), (w + 2 * f + 0.2, 0.11, 0.34), AshD)
def pilaster(b, x, y, z, w, h, seed, runes=False, col=Ash):
    b.box((x, y + 0.18, z - 0.2), (w * 1.3, 0.36, 0.5), AshD); frus(b, (x - w / 2, x + w / 2, z - 0.36, z + 0.1, y + 0.36), (x - w * 0.42, x + w * 0.42, z - 0.28, z + 0.1, y + h - 0.45), col, seed, course=0.62, block=2); plain(b, (x - w * 0.42, x + w * 0.42, z - 0.28, z, y + h - 0.45), (x - w * 0.68, x + w * 0.68, z - 0.52, z, y + h - 0.16), AshL); b.box((x, y + h - 0.08, z - 0.26), (w * 1.45, 0.16, 0.62), Ash)
    if runes:
        for k in range(3): rune(b, (x, y + h * (0.3 + 0.18 * k), z - 0.33), w * 0.2, RUNES[(seed + k) % len(RUNES)], Gold, 0.2)
    else: gem(b, (x, y + h * 0.55, z - 0.3), w * 0.26, w * 0.5, 0.1, BronzeL)
def frieze(b, x0, x1, y, z, seed, h=0.42, glow=False):
    """A band with runes cut in it between two mouldings."""
    b.box(((x0 + x1) / 2, y + h / 2, z - 0.06), (x1 - x0, h, 0.2), AshD)
    for q in (0, 1): b.box(((x0 + x1) / 2, y + q * h, z - 0.12), (x1 - x0 + 0.1, 0.09, 0.3), AshL)
    n = max(1, round((x1 - x0) / 0.62))
    for i in range(n): rune(b, (x0 + (i + 0.5) * (x1 - x0) / n, y + h / 2, z - 0.165), h * 0.33, RUNES[(seed * 5 + i * 3) % len(RUNES)], Lit if glow else Gold)
def smith_mark(b, x, y, z, s, kind):
    """A trade's sign cut out of bronze, on an octagon of stone."""
    plate(b, [(x + p[0], p[1]) for p in octo(1.5 * s, 1.5 * s, 0.44 * s, y - 0.75 * s)], z - 0.16, z, AshD); frame(b, [(x + p[0], p[1]) for p in octo(1.3 * s, 1.3 * s, 0.38 * s, y - 0.65 * s)], [(x + p[0], p[1]) for p in octo(1.5 * s, 1.5 * s, 0.44 * s, y - 0.75 * s)], z - 0.24, z, Bronze, True, 0, False); z -= 0.2; B_ = lambda c, w: b.box((x + c[0] * s, y + c[1] * s, z), (w[0] * s, w[1] * s, 0.1), Gold)
    if kind == 'anvil': B_((0.03, 0.14), (0.8, 0.2)); B_((0, -0.06), (0.3, 0.22)); B_((0, -0.26), (0.62, 0.16))
    elif kind == 'mug': B_((-0.05, -0.02), (0.44, 0.6)); B_((0.27, 0.12), (0.2, 0.08)); B_((0.27, -0.14), (0.2, 0.08)); B_((0.33, 0), (0.08, 0.32)); b.box((x - 0.05 * s, y + 0.33 * s, z - 0.02), (0.54 * s, 0.14 * s, 0.12), P.White)
    elif kind == 'gem': gem(b, (x, y, z), 0.34 * s, 0.42 * s, 0.2 * s, Cry)
    elif kind == 'loaf': b.ellipsoid((x, y, z), (0.42 * s, 0.24 * s, 0.1), hexc('#d99a52'), 7, 12); [b.beam((x + (k - 1) * 0.2 * s - 0.05 * s, y - 0.1 * s, z - 0.1), (x + (k - 1) * 0.2 * s + 0.05 * s, y + 0.1 * s, z - 0.1), 0.04 * s, 0.04, Cream) for k in range(3)]
    else: B_((0, -0.06), (0.12, 0.72)); B_((0, 0.24), (0.6, 0.24))
BW, BH = 12.0, 8.0          # a bay of the wall: eight tiles long, a terrace high
def home(b, seed, kind='house', w=9.6):
    """A home's face, hewn out of a bay of rock and dressed: courses of stone, pilasters, a frieze, a door, lit windows."""
    z = 0.75; h = 7.0; hw = w / 2; tint = (Ash, hexc('#8d8583'), hexc('#a08a72'), hexc('#857a78'))[seed % 4]; c1, c2 = ((Red, Gold), (Teal_, Cream), (Plum, Gold), (Green, Gold), (Ochre, hexc('#5a2f28')))[seed % 5]
    rough(b, -BW / 2, BW / 2, 0, BH, seed, 0.75, 0.8, lambda x, y: abs(x) < hw - 0.05 and y < h + 0.05, 0.2)
    for s in (-1, 1): b.quad(V(s * hw, 0, z), V(s * hw, 0, -0.4), V(s * hw, h, -0.4), V(s * hw, h, z), RKD)
    b.quad(V(-hw, h, z), V(hw, h, z), V(hw, h, -0.4), V(-hw, h, -0.4), RKD); wall(b, V(-hw, 0, z), V(hw, 0, z), V(hw, h, z), V(-hw, h, z), tint, seed * 11, 0.58, 1.15, behind=V(0, 3, 9)); b.box((0, 0.22, z - 0.1), (w, 0.44, 0.4), AshD)
    for s in (-1, 1): pilaster(b, s * (hw - 0.42), 0, z, 0.72, h - 0.5, seed + s, seed % 2 == 0)
    b.box((0, h - 0.28, z - 0.42), (w + 0.1, 0.42, 1.0), Ash); b.box((0, h - 0.02, z - 0.5), (w + 0.5, 0.14, 1.25), AshL); corbels(b, -hw + 0.9, hw - 0.9, h - 0.48, z - 0.05, seed, 0.26, 0.36, 0.42, AshL)
    if kind == 'house':
        dx = (-1.9, 0, 1.9)[seed % 3]; door(b, dx, 0.12, z, 1.35, 2.35, seed, col=(WoodD, hexc('#5a3226'), hexc('#2f4a4c'))[seed % 3]); frieze(b, -hw + 0.9, hw - 0.9, 3.42, z, seed)
        for x in [v for v in (-2.9, -1.2, 1.2, 2.9) if abs(v - dx) > 1.5]: window(b, x, 1.2, z, 0.95, 1.3, seed + int(x))
        for x in (-2.6, 0, 2.6): window(b, x, 4.5, z, 1.0, 1.35, seed + 9 + int(x))
        for s in (-1, 1): bracket(b, dx + s * 1.3, 1.9, z - 0.05)
        if seed % 2: flag(b, -1.3, 6.3, z - 0.1, 0.9, 2.1, c1, c2, RUNES[seed % len(RUNES)], seed); flag(b, 1.3, 6.3, z - 0.1, 0.9, 2.1, c1, c2, 'hammer', seed + 1)
        for x in (-hw + 1.5, hw - 1.5): pot(b, x, 0, z - 0.8, seed + int(x), 0.8) if abs(x - dx) > 1.6 else None
    elif kind == 'hall':              # a great house: a balcony on corbels over a double door, tall windows, a gable with the hammer
        door(b, 0, 0.12, z, 2.1, 2.9, seed, 0.4); b.box((0, 3.78, z - 0.75), (5.4, 0.24, 1.5), Ash); corbels(b, -2.5, 2.5, 3.66, z - 0.1, seed, 0.34, 0.6, 1.0, AshL); rail(b, -2.7, 2.7, 3.9, z - 1.32, seed)
        for x in (-3.15, 3.15): window(b, x, 1.0, z, 1.05, 1.9, seed); window(b, x, 4.35, z, 1.05, 1.6, seed); flag(b, x * 0.0 + math.copysign(1.75, x), 3.6, z - 0.12, 0.0, 0.0, c1, c2, 'hammer') if False else None
        door(b, 0, 3.9, z, 1.1, 1.85, seed + 3, 0.2, steps=False); [window(b, s * 1.65, 4.6, z, 0.75, 1.2, seed) for s in (-1, 1)]; [brazier(b, s * 2.1, 0, z - 0.95, 1.0, seed) for s in (-1, 1)]
        for s in (-1, 1): flag(b, s * 1.35, 3.55 - 0.0, z - 1.53, 0.8, 1.35, c1, c2, 'hammer', seed)
    elif kind == 'forge':             # an open mouth with the fire in it, a bronze flue up the face
        r, o = cut(4.2, 3.7, 1.15), cut(5.2, 4.25, 1.45); frame(b, r, o, z - 0.34, z + 0.1, AshL, seed=seed); plate(b, r, z - 0.1, z + 0.02, hexc('#4a2114')); b.box((0.2, 0.55, z - 0.35), (2.6, 1.1, 0.7), RockL); b.box((0.2, 1.12, z - 0.35), (2.3, 0.1, 0.5), Coal); [flame(b, x, 1.12, z - 0.35, 0.95, seed + int(x * 3)) for x in (-0.6, 0.15, 0.9)]
        plain(b, (-1.7, 1.7, z - 0.75, z, 3.2), (-0.7, 0.7, z - 0.6, z, 4.5), Bronze); [b.turned((0, 4.4 + 0.86 * k, z - 0.35), [(0.46, 0), (0.46, 0.76), (0.55, 0.78), (0.55, 0.86)], shade(Bronze, 0.06 * (k % 2)), 8, k, twist=0) for k in range(3)]
        smith_mark(b, -3.05, 5.2, z, 1.05, 'anvil'); smith_mark(b, 3.05, 5.2, z, 1.05, 'hammer'); door(b, 3.35, 0.12, z, 1.0, 2.1, seed, 0.2); window(b, -3.35, 1.2, z, 0.85, 1.3, seed)
        with b.push((-1.9, 0, z - 2.0), yaw=20): anvil(b)
    elif kind == 'tavern':            # great round windows, a sign, barrels, a lean-to of cloth
        door(b, 0, 0.12, z, 1.6, 2.5, seed, 0.32, hexc('#5a3226')); frieze(b, -hw + 0.9, hw - 0.9, 3.42, z, seed, glow=True)
        for s in (-1, 1): window(b, s * 2.75, 0.95, z, 1.75, 1.75, seed, 0.22); window(b, s * 2.6, 4.45, z, 1.2, 1.4, seed); bracket(b, s * 1.45, 2.0, z - 0.05)
        smith_mark(b, 0, 5.15, z, 1.25, 'mug')
        for s in (-1, 1):
            with b.push((s * 3.9, 0, z - 0.9)): barrel(b)
        with b.push((-2.6, 0, z - 1.35)): bench(b, 1.9)
    elif kind == 'shop':              # three counters under striped cloth
        frieze(b, -hw + 0.9, hw - 0.9, 3.72, z, seed); smith_mark(b, 0, 5.3, z, 1.1, 'loaf' if seed % 2 else 'gem')
        for s in (-1, 1): window(b, s * 2.6, 4.7, z, 1.1, 1.3, seed)
        for x in (-2.75, 0, 2.75):
            r = cut(2.1, 2.75, 0.6); frame(b, r, cut(2.55, 3.0, 0.75), z - 0.2, z + 0.05, AshL, seed=seed); 
            if x: 
                with b.push((x, 0, 0)):
                    frame(b, r, cut(2.55, 3.0, 0.75), z - 0.2, z + 0.05, AshL, seed=seed); plate(b, r, z - 0.1, z + 0.05, Lit); b.box((0, 0.5, z - 0.5), (2.2, 1.0, 0.8), Wood); b.box((0, 1.03, z - 0.55), (2.4, 0.09, 1.0), WoodL); gem(b, (0, 0.5, z - 0.9), 0.5, 0.36, 0.08, BronzeL)
                    for k in range(8):
                        q = -1.25 + 2.5 * k / 8; c = c1 if k % 2 else Cream; b.quad(V(q, 2.75, z - 0.1), V(q + 0.3125, 2.75, z - 0.1), V(q + 0.3125, 2.2, z - 1.35), V(q, 2.2, z - 1.35), c); b.quad(V(q, 2.2, z - 1.35), V(q + 0.3125, 2.2, z - 1.35), V(q + 0.27, 1.98, z - 1.37), V(q + 0.04, 1.98, z - 1.37), dark(c, 0.06))
                    for k in range(9): b.lump((-0.95 + 0.24 * k, 1.2, z - 0.6 + 0.2 * (k % 2)), 0.13, (hexc('#d99a52'), Red, Ochre, Cry, Gold)[(k + seed) % 5], k, 1, 0.1)
        door(b, 0, 0.12, z, 1.35, 2.3, seed, 0.26)
def free(b, seed, tiles=8, marked=False):
    """A bay nobody has carved: bare rock, a vein in it, survey posts at its ends with a cord between, a stone that says it is free."""
    rough(b, -BW / 2, BW / 2, 0, BH, seed, 1.15, 0.75, None, 0.45)
    for k in range(5):                    # what one finds in it: crystals and flecks of gold in the beds
        x, y = -4.6 + 9.2 * (k + 0.5) / 5 + hv(seed, k) - 0.5, 2.6 + 4.0 * hv(seed + 1, k); b.stack.append(b.xf @ Matrix.Translation((x, y, -0.15)) @ Matrix.Rotation(-math.pi / 2 + 0.5 * (hv(seed, k + 9) - 0.5), 4, 'X')); crystal(b, (0, 0, 0), 0.55 + 0.6 * hv(seed + 2, k), 0.12, seed + k) if k % 2 == seed % 2 else None; b.stack.pop()
        for q in range(7): b.lump((x + 1.5 * (hv(seed + k, q) - 0.5), y + 0.5 * (hv(seed + k, q + 20) - 0.5) - 0.4, -0.38), (0.13, 0.075, 0.12), Gold, seed + k * 9 + q, 1, 0.3) if k % 2 != seed % 2 else None
    survey(b, -5.1, 5.1, -1.25, tiles)
def survey(b, x0, x1, z, tiles=8):
    """Bronze-capped posts, a cord with little flags, a tablet with a pick on it: this rock is free to carve."""
    for x in (x0, x1): b.turned((x, 0, z), [(0.2, 0), (0.17, 0.14), (0.09, 0.2), (0.075, 1.25), (0.13, 1.3), (0.13, 1.42), (0.0, 1.62)], WoodD, 6, 1, row_color=lambda i: WoodD if i < 4 else Gold)
    n = tiles * 2; L_ = [V(x0 + (x1 - x0) * i / n, 1.2 - 0.22 * math.sin(math.pi * i / n), z) for i in range(n + 1)]; b.tube(L_, 0.018, Cream, 5, False)
    for i in range(1, n): q = L_[i]; b.tri(q + V(-0.11, 0, 0), q + V(0.11, 0, 0), q + V(0, -0.27, 0), Red if i % 2 else Gold)
    with b.push(((x0 + x1) / 2, 0, z - 0.45)): frus(b, (-0.42, 0.42, -0.14, 0.14, 0), (-0.36, 0.36, -0.1, 0.1, 0.98), AshL, 3, joints=False); plain(b, (-0.36, 0.36, -0.1, 0.1, 0.98), (-0.16, 0.16, -0.08, 0.08, 1.2), AshL); b.beam((-0.2, 0.32, -0.15), (0.16, 0.86, -0.15), 0.05, 0.05, Gold); b.tube([V(-0.06, 0.92, -0.15), V(0.13, 0.86, -0.15), V(0.26, 0.68, -0.15)], 0.032, Gold, 5)

# ------------------------------------------------------------------ furniture (fronts at -z, feet at y = 0)
def bench(b, l=1.6): b.round_box((0, 0.44, 0), (l, 0.12, 0.46), 0.03, WoodL, 2); [frus(b, (s * l * 0.36 - 0.09, s * l * 0.36 + 0.09, -0.2, 0.2, 0), (s * l * 0.36 - 0.13, s * l * 0.36 + 0.13, -0.22, 0.22, 0.38), Wood, 1, joints=False) for s in (-1, 1)]; [gem(b, (s * l * 0.36, 0.2, -0.21), 0.07, 0.12, 0.03, Gold) for s in (-1, 1)]
def table(b, l=2.6, w=1.15):
    b.round_box((0, 0.8, 0), (l, 0.14, w), 0.04, WoodL, 2); [b.box((0, 0.875, z), (l * 0.94, 0.012, 0.035), Gold) for z in (-w * 0.4, w * 0.4)]
    for s in (-1, 1): plate_ = [(p[0], p[1]) for p in octo(w * 0.62, 0.72, 0.2)]; b.stack.append(b.xf @ Matrix.Translation((s * l * 0.36, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Y')); plate(b, plate_, -0.1, 0.1, Wood); gem(b, (0, 0.38, -0.1), 0.14, 0.2, 0.05, BronzeL); gem(b, (0, 0.38, 0.1), 0.14, 0.2, -0.05, BronzeL); b.stack.pop()
    b.beam((-l * 0.36, 0.22, 0), (l * 0.36, 0.22, 0), 0.12, 0.16, WoodD)
def feast(b, l, seed=0):
    for k in range(int(l / 0.55)):
        x = -l * 0.42 + 0.55 * k; s = 1 if k % 2 else -1; q = k % 4
        if q in (0, 2): b.lathe((x, 0.87, s * 0.3), [(0, 0), (0.07, 0), (0.075, 0.03), (0.06, 0.17), (0.07, 0.19), (0.055, 0.19), (0.05, 0.16), (0, 0.16)], WoodL, 10); b.lathe((x, 0.87, s * 0.3), [(0.074, 0.05), (0.078, 0.06), (0.072, 0.075)], Gold, 10); b.sphere((x, 1.05, s * 0.3), 0.052, P.White, 5, 8)
        else: b.lathe((x, 0.87, s * 0.28), [(0, 0.01), (0.15, 0.01), (0.19, 0.035), (0.17, 0.04), (0, 0.025)], BronzeL, 14); b.lump((x, 0.95, s * 0.28), (0.11, 0.07, 0.08), hexc('#d99a52') if q == 1 else hexc('#a5532f'), k, 1, 0.1)
    b.lathe((0.1, 0.87, 0), [(0.1, 0), (0.11, 0.02), (0.03, 0.05), (0.03, 0.18), (0.09, 0.22), (0.1, 0.24), (0, 0.24)], Gold, 10); [b.cyl((0.1 + dx, 1.1, 0), (0.1 + dx, 1.26, 0), 0.02, 0.02, Cream, 7) for dx in (-0.055, 0.055, 0)]; [b.lump((0.1 + dx, 1.31, 0), (0.02, 0.05, 0.02), FireC, k, 1, 0) for k, dx in enumerate((-0.055, 0.055, 0))]
def chair(b, col=Red):
    """A dwarf's chair: a broad seat, a high back with cut corners and a rune, fur on it."""
    b.round_box((0, 0.42, 0), (0.72, 0.12, 0.62), 0.03, Wood, 2); [frus(b, (sx * 0.27 - 0.06, sx * 0.27 + 0.06, sz * 0.22 - 0.06, sz * 0.22 + 0.06, 0), (sx * 0.27 - 0.075, sx * 0.27 + 0.075, sz * 0.22 - 0.07, sz * 0.22 + 0.07, 0.38), WoodD, 1, joints=False) for sx in (-1, 1) for sz in (-1, 1)]
    plate(b, cut(0.76, 0.98, 0.2, 0.44), 0.22, 0.32, Wood); frame(b, cut(0.6, 0.82, 0.15, 0.48), cut(0.76, 0.98, 0.2, 0.44), 0.18, 0.3, WoodL, joint=False); rune(b, (0, 0.98, 0.21), 0.2, RUNES[3], Gold, 0.18); b.round_box((0, 0.51, -0.02), (0.56, 0.09, 0.5), 0.04, col, 2)
    for s in (-1, 1): b.box((s * 0.35, 0.72, -0.02), (0.1, 0.08, 0.52), WoodL); b.box((s * 0.35, 0.58, -0.22), (0.08, 0.24, 0.08), Wood); b.sphere((s * 0.35, 0.73, -0.29), 0.06, Gold, 6, 8)
def bigbed(b, q1=Red, q2=Gold, w=2.1):
    """A bed for two: posts of stone, a headboard like a gate, a quilt in lozenges, a fur over its foot."""
    for sx in (-1, 1):
        for z, h in ((0.98, 1.55), (-0.98, 0.85)): pier(b, sx * (w / 2 + 0.05), 0, z, 0.42 * h / 0.85 if False else 0.5 * h / 0.9) if False else b.turned((sx * (w / 2 + 0.05), 0, z), [(0.19, 0), (0.19, 0.12), (0.14, 0.18), (0.13, h - 0.2), (0.19, h - 0.14), (0.19, h - 0.04), (0.0, h + 0.12)], Ash, 4, 5, twist=0, row_color=lambda i: Ash if i < 4 else BronzeL)
    b.box((0, 0.3, 0), (w, 0.3, 1.95), Wood); plate(b, cut(w, 1.45, 0.42), 0.92, 1.05, Wood); frame(b, cut(w - 0.3, 1.25, 0.34), cut(w, 1.45, 0.42), 0.86, 1.0, WoodL, joint=False); smith_mark(b, 0, 1.0, 0.95, 0.42, 'hammer'); b.round_box((0, 0.53, 0.0), (w * 0.95, 0.26, 1.88), 0.09, Cream, 3)
    for s in (-1, 1): b.round_box((s * w * 0.24, 0.73, 0.62), (w * 0.4, 0.2, 0.42), 0.09, P.White, 3)
    n, m = 8, 7; F_ = lambda i, j: V((i / n - 0.5) * (w + 0.12), 0.7 + 0.03 * math.sin(i * 1.9) * math.sin(j * 1.4) - (0.24 if i in (0, n) else 0) - (0.22 if j == 0 else 0), -1.0 + 1.42 * j / m)
    for i in range(n):
        for j in range(m): b.quad(F_(i, j), F_(i + 1, j), F_(i + 1, j + 1), F_(i, j + 1), (q1, q2, dark(q1, 0.2), Cream)[(i + j) % 2 + 2 * ((i - j) % 4 == 0)])
    fur(b, 0, 0.78, -0.62, w * 0.98, 0.72, FurC)
def fur(b, x, y, z, w, d, col, seed=1):
    for j in range(4):
        for i in range(int(w / 0.13)): b.lump((x - w / 2 + 0.13 * i + 0.05, y + 0.02 * hv(seed + i, j), z - d / 2 + d * (j + 0.5) / 4), (0.11, 0.055, d / 5.2), shade(col, (hv(seed + j, i) - 0.5) * 0.25), seed + i * 5 + j, 1, 0.3)
def kegs(b, n=3):
    """Great barrels on their sides in a rack, a tap and a rune on each; a second row on the first."""
    def keg(x, y, r, l, k):
        b.stack.append(b.xf @ Matrix.Translation((x, y, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X')); b.lathe((0, 0, 0), [(0, l / 2 - 0.05), (r * 0.8, l / 2 - 0.05), (r * 0.82, l / 2), (r * 0.9, l / 2), (r, l * 0.15), (r, -l * 0.15), (r * 0.9, -l / 2), (r * 0.82, -l / 2), (r * 0.8, -l / 2 + 0.05), (0, -l / 2 + 0.05)], shade(Wood, 0.12 * (hv(k) - 0.5)), 18); [b.lathe((0, 0, 0), [(r * q, y0 - 0.04), (r * q + 0.02, y0 - 0.035), (r * q + 0.02, y0 + 0.035), (r * q, y0 + 0.04)], Bronze, 18) for y0, q in ((l * 0.4, 0.94), (l * 0.18, 1.0), (-l * 0.18, 1.0), (-l * 0.4, 0.94))]; b.stack.pop()
        rune(b, (x, y + r * 0.22, -l / 2 + 0.05), r * 0.3, RUNES[(k * 5) % len(RUNES)], Gold, 0.18); b.cyl((x, y - r * 0.5, -l / 2 + 0.05), (x, y - r * 0.5, -l / 2 - 0.12), 0.035, 0.03, Gold, 7); b.cyl((x, y - r * 0.5, -l / 2 - 0.09), (x, y - r * 0.5 - 0.1, -l / 2 - 0.09), 0.022, 0.022, Gold, 6); b.box((x, y - r * 0.5 + 0.06, -l / 2 - 0.05), (0.1, 0.03, 0.03), Gold)
    r = 0.5; [keg((i - (n - 1) / 2) * 1.08, 0.72, r, 1.1, i) for i in range(n)]; [keg((i - (n - 2) / 2) * 1.08, 1.6, r * 0.94, 1.0, i + 5) for i in range(n - 1)]
    for z in (-0.35, 0.35): b.beam((-n * 0.56, 0.14, z), (n * 0.56, 0.14, z), 0.16, 0.2, WoodD)
def anvil(b):
    b.turned((0, 0, 0), [(0.36, 0), (0.33, 0.1), (0.33, 0.42), (0.35, 0.46)], Wood, 9, 2, row_color=lambda i: WoodD); b.ring((0, 0.34, 0), 0.335, 0.025, Iron, 12); plain(b, (-0.24, 0.24, -0.16, 0.16, 0.46), (-0.13, 0.13, -0.1, 0.1, 0.62), Iron); plain(b, (-0.13, 0.13, -0.1, 0.1, 0.62), (-0.32, 0.3, -0.15, 0.15, 0.74), Iron); b.box((-0.01, 0.8, 0), (0.62, 0.13, 0.31), light(Iron, 0.15)); b.cyl((0.28, 0.8, 0), (0.62, 0.84, 0), 0.12, 0.02, light(Iron, 0.12), 9); b.box((-0.12, 0.885, 0.02), (0.36, 0.035, 0.07), Coal)
def forge(b):
    """The smith's fire: a block of dressed stone with coals in it, a bronze hood, bellows at its side."""
    frus(b, (-0.95, 0.95, -0.55, 0.55, 0), (-0.88, 0.88, -0.5, 0.55, 0.82), Ash, 5, course=0.28, block=0.6); b.box((0, 0.86, 0), (1.95, 0.1, 1.15), AshL); b.box((0, 0.92, 0.02), (1.3, 0.06, 0.72), Coal); [b.lump(((hv(k) - 0.5) * 1.1, 0.96, (hv(k, 5) - 0.5) * 0.6), 0.1, Coal if k % 3 else hexc('#3a2a26'), k, 1, 0.2) for k in range(18)]; [flame(b, x, 0.95, 0.05, 0.42, k) for k, x in enumerate((-0.3, 0.1, 0.4))]
    plain(b, (-0.9, 0.9, -0.42, 0.6, 1.72), (-0.34, 0.34, 0.05, 0.6, 2.45), Bronze); b.box((0, 1.7, 0.09), (1.9, 0.13, 1.12), BronzeL); [b.sphere((-0.8 + 0.2 * k, 1.7, -0.48), 0.03, Gold, 4, 6) for k in range(9)]; b.box((0, 2.7, 0.32), (0.6, 0.6, 0.55), BronzeD)
    for s in (-1, 1): b.beam((s * 0.86, 0.9, 0.5), (s * 0.86, 1.7, 0.5), 0.1, 0.1, Iron)
    with b.push((-1.4, 0, 0), yaw=0): b.box((0, 0.35, 0), (0.12, 0.7, 0.6), WoodD); b.lathe((0, 0.82, 0), [(0, -0.14), (0.34, -0.14), (0.36, -0.1), (0.3, -0.06), (0.36, -0.02), (0.3, 0.03), (0.34, 0.08), (0.3, 0.12), (0, 0.13)], LEA_, 14); b.box((0, 0.97, 0), (0.7, 0.04, 0.7), WoodL); b.cyl((0.3, 0.8, 0), (0.6, 0.86, 0), 0.07, 0.04, Bronze, 8)
LEA_ = hexc('#7a4b2c')
def chest(b, w=1.1):
    pr = [(-w / 2, 0), (-w / 2, 0.42), (w / 2, 0.42), (w / 2, 0)]; b.box((0, 0.24, 0), (w, 0.42, 0.62), Wood); b.stack.append(b.xf @ Matrix.Rotation(math.pi / 2, 4, 'Y')); plate(b, [(-0.33, 0.45), (-0.33, 0.58), (-0.17, 0.74), (0.17, 0.74), (0.33, 0.58), (0.33, 0.45)], -w / 2 - 0.02, w / 2 + 0.02, WoodL); b.stack.pop()
    for x in (-w * 0.38, 0, w * 0.38): b.box((x, 0.24, -0.32), (0.09, 0.44, 0.03), Bronze); b.beam((x, 0.45, -0.345), (x, 0.58, -0.345), 0.09, 0.03, Bronze); b.beam((x, 0.58, -0.345), (x, 0.75, -0.18), 0.09, 0.03, Bronze); b.box((x, 0.752, 0), (0.09, 0.025, 0.36), Bronze)
    b.box((0, 0.44, -0.35), (0.2, 0.2, 0.06), Gold); [b.box((x, 0.05, 0), (0.12, 0.1, 0.66), BronzeD) for x in (-w * 0.44, w * 0.44)]
def shelf(b, w=1.5, seed=0, what='books'):
    """A niche of shelves: cut-cornered boards, crocks, books, ingots."""
    plate(b, cut(w, 2.05, 0.3), 0.14, 0.2, WoodD); frame(b, cut(w - 0.16, 1.95, 0.26), cut(w, 2.05, 0.3), -0.16, 0.18, Wood, joint=False)
    for k in range(4):
        y = 0.1 + 0.5 * k; b.box((0, y, 0.0), (w - 0.14, 0.06, 0.32), WoodL); x = -w / 2 + 0.2
        while x < w / 2 - 0.2 and k < 4:
            h = hv(seed + k, int(x * 20)); lim = 0.36 if k < 3 else 0.2
            if what == 'books': ww = 0.05 + 0.05 * h; b.box((x, y + 0.03 + lim * (0.35 + 0.25 * h), -0.02), (ww, lim * (0.7 + 0.5 * h), 0.2), (Red, Teal_, Ochre, Plum, Green)[int(h * 97) % 5]); x += ww + 0.012
            elif what == 'ingots': [b.box((x + 0.02 * (q % 2), y + 0.07 + 0.075 * q, 0), (0.17, 0.065, 0.24 - 0.05 * q), (Gold, light(Iron, 0.4), BronzeL)[int(h * 31) % 3]) for q in range(3)]; x += 0.27
            else: b.lathe((x, y + 0.03, 0), [(0, 0), (0.06, 0), (0.09, 0.08), (0.08, 0.17), (0.05, 0.21), (0.06, 0.24), (0, 0.24)], (hexc('#b5643c'), Cream, Teal_, Ochre)[int(h * 53) % 4], 10); x += 0.24
def rack(b):
    """Axes and a shield on the wall."""
    b.box((0, 1.5, 0.12), (1.7, 0.12, 0.1), WoodD); b.box((0, 0.7, 0.12), (1.7, 0.12, 0.1), WoodD)
    for s in (-1, 1):
        x = s * 0.6; b.cyl((x, 0.35, 0), (x, 1.95, 0), 0.028, 0.028, WoodL, 8); b.sphere((x, 1.97, 0), 0.045, Gold, 5, 8); A_ = [(0.0, 1.62), (0.12, 1.66), (0.32, 1.86), (0.36, 1.6), (0.3, 1.34), (0.12, 1.5), (0.0, 1.5)]; [plate(b, [(x + q * p[0], p[1]) for p in A_], -0.025, 0.025, light(Iron, 0.4)) for q in (-1, 1)]
    b.stack.append(b.xf @ Matrix.Translation((0, 1.15, 0.02)) @ Matrix.Rotation(-math.pi / 2, 4, 'X')); b.lathe((0, 0, 0), [(0.42, 0), (0.44, 0.03), (0.38, 0.06), (0.12, 0.1), (0.12, 0.13), (0, 0.17)], Red, 16); b.lathe((0, 0, 0), [(0.4, 0.045), (0.45, 0.05), (0.45, 0.0)], Gold, 16); b.lathe((0, 0, 0), [(0.13, 0.1), (0.13, 0.14), (0, 0.19)], Gold, 12); b.stack.pop()
def rug(b, w, d, c1=Red, c2=Gold, c3=Cream):
    """Woven in steps and lozenges, a fringe at both ends."""
    n, m = max(6, round(w / 0.16)), max(6, round(d / 0.16)); n += n % 2; m += m % 2
    def col(i, j):
        e = min(i, n - 1 - i, j, m - 1 - j)
        if e == 0: return dark(c1, 0.25)
        if e == 1: return c2 if (i + j) % 2 else c1
        u, v = abs(i - (n - 1) / 2), abs(j - (m - 1) / 2); q = int(u + v) % 6; return (c1, c1, c2, c3, dark(c1, 0.35), dark(c1, 0.35))[q]
    ground(b, lambda x, z: 0.075, -w / 2, w / 2, -d / 2, d / 2, w / n, col); L_ = [(-w / 2 + w * k / 22, s) for k in range(23) for s in (-1, 1)]; [b.beam((x, 0.07, s * d / 2), (x, 0.07, s * (d / 2 + 0.1)), 0.03, 0.02, c3) for x, s in L_]
def hearth(b, H0=2.8):
    """The heart of a home: a fire in a cut-cornered mouth, two squat pillars, a hood of bronze going up into the rock."""
    frame(b, cut(1.5, 1.25, 0.4), cut(2.3, 1.7, 0.62), -0.28, 0.3, AshL, seed=4); plate(b, cut(1.5, 1.25, 0.4), 0.2, 0.3, hexc('#2a1d18')); [pilaster(b, s * 1.3, 0, 0.25, 0.42, 1.95, 3 + s) for s in (-1, 1)]; b.box((0, 1.98, -0.12), (3.3, 0.18, 0.85), Ash); b.box((0, 2.1, -0.14), (3.5, 0.07, 0.95), AshL)
    frieze(b, -0.95, 0.95, 1.66, -0.16, 4, 0.24, True); plain(b, (-1.1, 1.1, -0.4, 0.3, 2.13), (-0.55, 0.55, -0.12, 0.3, H0), Bronze); gem(b, (0, 2.42, -0.27), 0.22, 0.2, 0.08, Gold); b.box((0, 0.05, -0.45), (2.6, 0.1, 0.8), AshD)
    for k in range(4): b.cyl((-0.45, 0.16 + 0.13 * (k // 2), -0.05 + 0.16 * (k % 2)), (0.45, 0.18 + 0.13 * (k // 2), -0.02 + 0.16 * (k % 2)), 0.075, 0.07, WoodD, 8)
    [flame(b, x, 0.26, 0.04, s, k) for k, (x, s) in enumerate(((-0.24, 0.5), (0.05, 0.72), (0.3, 0.45)))]
def crystal_lamp(b, y=0.0): b.turned((0, y, 0), [(0.2, 0), (0.2, 0.08), (0.08, 0.16), (0.06, 0.8), (0.12, 0.86), (0.2, 0.98), (0.2, 1.04), (0, 1.0)], Bronze, 7, 2); crystal(b, (0, y + 0.98, 0), 0.42, 0.08, 4)
def stool(b): b.turned((0, 0, 0), [(0.22, 0), (0.17, 0.12), (0.16, 0.3), (0.24, 0.38), (0.24, 0.46), (0, 0.46)], Wood, 8, 1); b.lathe((0, 0.46, 0), [(0.2, 0), (0.2, 0.05), (0.14, 0.08), (0, 0.085)], Red, 12)
def stove(b):
    """A kitchen range: an oven under an arch, two pots, a flue."""
    frus(b, (-0.85, 0.85, -0.42, 0.42, 0), (-0.8, 0.8, -0.4, 0.42, 0.88), Ash, 8, course=0.3, block=0.5); b.box((0, 0.93, 0), (1.8, 0.1, 0.92), light(Iron, 0.1)); frame(b, cut(0.6, 0.45, 0.14, 0.18), cut(0.8, 0.56, 0.2, 0.16), -0.47, -0.38, Bronze, joint=False); plate(b, cut(0.6, 0.45, 0.14, 0.18), -0.42, -0.38, Coal); [b.lathe((x, 0.98, -0.02), [(0, 0), (0.15, 0), (0.2, 0.08), (0.2, 0.22), (0.17, 0.25), (0.15, 0.24), (0.14, 0.2), (0, 0.2)], c, 12) for x, c in ((-0.42, BronzeL), (0.3, Iron))]; b.lathe((-0.42, 1.18, -0.02), [(0.15, 0), (0, 0.02)], hexc('#d0713a'), 10); b.box((0.62, 1.9, 0.25), (0.26, 1.9, 0.26), BronzeD)
def hams(b, w=1.2):
    b.beam((-w / 2, 2.35, 0), (w / 2, 2.35, 0), 0.06, 0.06, Iron)
    for k in range(4): x = -w / 2 + w * (k + 0.5) / 4; b.cyl((x, 2.35, 0), (x, 2.12, 0), 0.01, 0.01, Cream, 4); b.ellipsoid((x, 1.95, 0), (0.09, 0.2, 0.09), hexc('#a5532f') if k % 2 else hexc('#c98a4a'), 7, 10)

def low(f):
    """What one sits on or at, at a dwarf's height."""
    def g(b, *a, **k): b.stack.append(b.xf @ Matrix.Diagonal((1, 0.76, 1, 1))); f(b, *a, **k); b.stack.pop()
    return g
table, feast, bench, chair, stool = map(low, (table, feast, bench, chair, stool))

# ------------------------------------------------------------------ people
FOLK = {}
def folk(name, at, yaw=0, key=None, k=1.0, **kw):
    """One of the dwarves, looking along -z at yaw 0; the same pose is built once."""
    key = key or name
    if key not in FOLK: b = FO['FB'](); dwarf(b, LOOKS[name], **kw); FOLK[key] = put(key, b, at, yaw, True).data; FOLK_LAST = None; return
    inst(key, FOLK[key], at, yaw, k)
A0 = dict(arms=((0, 20, 14, None), (0, 20, 14, None))); AW = dict(arms=((24, 22, 12, None), (-22, 22, 12, None)), stride=20); AH = dict(arms=((-8, 26, 16, None), (38, 70, 16, lambda b, s: FO['hammer'](b, s, 0.5)))); AP = dict(arms=((40, 60, 12, None), (62, 40, 14, FO['pick']))); AM = dict(arms=((6, 78, 14, FO['tankard']), (-4, 22, 15, None)))
def shoot(views, expo=0.0):
    cam = bpy.data.cameras.new('Cam'); cam.clip_end = 2000; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co; B_ = lambda p: Vector((p[0], -p[2], p[1]))
    sc.render.engine = 'CYCLES'; FO['gpu'](sc); sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.cycles.sample_clamp_indirect = 4; sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = expo; sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
    print('built', TOTAL[0], 'triangles in %.1f s' % (time.time() - T0))
    for v in VS:
        at, frm, ln = views[v][:3]; co.location = B_(frm); co.rotation_euler = (B_(at) - B_(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln; sc.render.filepath = OUT if len(VS) == 1 else OUT.replace('.png', '_%s.png' % v); bpy.ops.render.render(write_still=True); print(v, '%.1f s' % (time.time() - T0))
def world(col, e): w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (*[lin(v) for v in hexc(col)], 1); bg.inputs[1].default_value = e

exec(open(S + 'dwarfhalls_scenes.py').read())
