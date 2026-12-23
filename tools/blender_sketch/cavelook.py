# What the caves are dressed with (game metres, y up): dripstone of every kind, melted-looking and ringed like candle wax:
# stalagmites, stalactites with a drop at the tip, columns where the two have met, curtains hanging in folds, flowstone running
# down the walls in pipes and terraces (it follows the rock it lies on), basins of still water behind rims of stone, glow-worms
# on the ceiling. In a stand-in for a cave's room (a dome with lumpy, layered walls over a flat floor). Ports to
# Scripts/Caves/DripstoneMeshes.cs (same names, same numbers). Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/cavelook.py -- OUT.png VIEW SAMPLES W H   (VIEW: room, kinds, wall, pool)
import bpy, sys, math, random
from mathutils import Vector, Matrix
def hexc(h): h = h.lstrip('#'); return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))
def mix(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b))
def shade(c, k): return tuple(min(1, v + (1 - v) * k) if k > 0 else v * (1 + k) for v in c)
def lin(v): return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
def sm(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def V(x, y, z): return Vector((x, y, z))
def H3(x, y, z, s):
    h = (x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; return ((h ^ (h >> 16)) & 0xffffff) / 0xffffff
def value3(x, y, z, s):
    x0, y0, z0 = math.floor(x), math.floor(y), math.floor(z); f = lambda t: t * t * (3 - 2 * t); fx, fy, fz = f(x - x0), f(y - y0), f(z - z0); r = 0
    for i in (0, 1):
        for j in (0, 1):
            for k in (0, 1): r += H3(x0 + i, y0 + j, z0 + k, s) * (fx if i else 1 - fx) * (fy if j else 1 - fy) * (fz if k else 1 - fz)
    return r

class Mesh:
    def __init__(s): s.v = []; s.f = []; s.c = []
    def grid(s, g, col, wrap=False):
        base = len(s.v); R, C = len(g), len(g[0])
        for i in range(R):
            for j in range(C): p = g[i][j]; s.v.append((p.x, -p.z, p.y)); s.c.append(col(i, j))
        for i in range(R - 1):
            for j in range(C if wrap else C - 1): j1 = (j + 1) % C; s.f.append((base + i * C + j, base + i * C + j1, base + (i + 1) * C + j1, base + (i + 1) * C + j))
    def tris(s): return sum(len(f) - 2 for f in s.f)
    def build(s, name, mat, smooth=True, outward=True):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
        for i, c in enumerate(s.c): a.data[i].color = (lin(c[0]), lin(c[1]), lin(c[2]), 1)
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); me.materials.append(mat)
        for p in me.polygons: p.use_smooth = smooth
        print(name, s.tris(), 'triangles'); return o

# ---- the dripstone (a tint is (light, mid, dark))
IVORY = (hexc('#f3e6cd'), hexc('#d9bf98'), hexc('#a67f5c')); ICE = (hexc('#e6f3f6'), hexc('#b4d3dc'), hexc('#7598ab')); ROSE = (hexc('#f5dfd2'), hexc('#dcae99'), hexc('#a26f63'))
def layers(h, n, rnd):
    """The heights of the layers' lips, root to tip: n of them, uneven."""
    w = [0.7 + 0.6 * rnd.random() for _ in range(n)]; t = sum(w); o = [0.0]
    for v in w: o.append(o[-1] + v / t * h)
    return o
# a layer's rows: (how far up it, how much of its lip it has): tucked in under the lip, the lip, its belly, where the next one's lip hangs over it
ROWS = ((0.0, -0.55), (0.10, 0.75), (0.24, 1.0), (0.62, 0.25))
def spire(b, foot, h, r, tint, seed, seg=16, down=False, fat=None):
    """A stalagmite standing at foot (down: a stalactite hanging from it), h long, r thick at its root: layers of melted stone, each
    lapping over the one before with a scalloped lip, a round tip. fat: 0 a cone .. 1 a candle."""
    rnd = random.Random(seed); ph = rnd.random() * 6.28; fat = rnd.random() if fat is None else fat; n = max(2, min(9, round(h / (0.24 + 0.32 * r) * (0.62 if down else 1)))); ys = layers(h, n, rnd); lob = 4 + rnd.randrange(3); lean = (rnd.random() - 0.5) * 0.16 * h, (rnd.random() - 0.5) * 0.16 * h
    def body(t):
        if down: return 0.62 * (1 - t) ** 2.4 + 0.38 * (1 - t) ** 0.75
        return (0.3 + 0.2 * fat) * (1 - max(0, (t - 0.8) / 0.2) ** 2.6) ** 0.5 + (0.7 - 0.2 * fat) * (1 - t) ** (1.0 + 0.9 * fat)
    g = []; info = []
    for k in range(n):
        jit = 0.93 + 0.14 * rnd.random(); sp = rnd.random() * 6.28; hk = ys[k + 1] - ys[k]
        for q, (f, lip) in enumerate(ROWS):
            row = []
            for j in range(seg):
                a = math.tau * j / seg; drip = (0.5 + 0.5 * math.sin(a * lob + sp)) ** 1.5 * (1 - f) * 0.42 * hk * (0 if k == 0 and not down else 1)      # the lip runs down in drops
                y = ys[k] + f * hk + (drip if down else -drip); t = min(1, max(0, y / h)); ov = (0.085 if not down else 0.06) * lip * (1 - 0.3 * t)
                rr = r * body(t) * (jit + ov * 1.5) + r * (0.55 if not down else 0.35) * math.exp(-max(0, y) / (0.09 + 0.28 * r)); rr *= 1 + 0.05 * math.sin(a * 2 + ph + y) + 0.03 * math.sin(a * lob + sp)
                yy = y if down else max(y, -0.06); c = V(lean[0] * t * t, 0, lean[1] * t * t) if not down else V(0, 0, 0); row.append(foot + c + V(math.sin(a) * rr, -yy if down else yy, -math.cos(a) * rr))
            g.append(row); info.append((ys[k] / h, f, k))
    tip = foot + (V(0, -h, 0) if down else V(lean[0], h, lean[1])); 
    if not down: g.append([tip + V(math.sin(math.tau * j / seg) * r * 0.2, -0.03 * h, -math.cos(math.tau * j / seg) * r * 0.2) for j in range(seg)]); info.append((0.97, 0.6, n))
    g.append([tip] * seg); info.append((1, 0.6, n)); L, M, D = tint
    def col(i, j):
        t, f, k = info[i]; a = math.tau * j / seg; c = mix(M, L, 0.3 + 0.4 * t + 0.5 * H3(k, 3, 7, seed)); c = mix(c, D, 0.8 if f == 0 else 0.0); c = mix(c, L, 0.55 if 0 < f < 0.3 else 0)
        c = mix(c, D, 0.3 * (0.5 + 0.5 * math.sin(a * 3 + ph * 3)) * (1 - t)); return mix(c, mix(D, (0.36, 0.35, 0.38), 0.6), 0.75 * math.exp(-t * h / 0.14))
    b.grid(g, col, True)
def column(b, foot, top, r, tint, seed, seg=27):
    """Where the two have met: fat at both ends, a waist, pipes down its sides, a few lips where it grew in steps."""
    rnd = random.Random(seed); h = top - foot.y; ph = rnd.random() * 6.28; fl = seg // 3; waist = 0.45 + 0.12 * rnd.random(); n = max(3, round(h / 0.75)); ys = layers(h, n, rnd); g = []; info = []
    for k in range(n):
        hk = ys[k + 1] - ys[k]; jit = 0.95 + 0.1 * rnd.random()
        for f, lip in ROWS:
            row = []
            for j in range(seg):
                a = math.tau * j / seg; pipe = abs(math.sin(a * fl / 2 + 0.25 * math.sin(k + ph))) ** 0.6; y = ys[k] + f * hk - pipe * 0.3 * hk * (1 - f) * (k > 0); t = min(1, max(0, y / h)); w = 0.45 + 0.55 * abs((t - waist) / (waist if t < waist else 1 - waist)) ** 1.8
                rr = r * (w * (0.8 + 0.27 * pipe) * jit + 0.075 * lip) + r * 0.55 * (math.exp(-max(0, y) / 0.2) + math.exp(-(h - y) / 0.35)); rr *= 1 + 0.07 * math.sin(a * 2 + ph + y * 0.7)
                row.append(foot + V(math.sin(t * 4 + ph) * 0.1 * r, y, math.cos(t * 3 + ph) * 0.1 * r) + V(math.sin(a) * rr, 0, -math.cos(a) * rr))
            g.append(row); info.append((ys[k] / h, f, k))
    g.append([foot + V(math.sin(math.tau * j / seg) * r * 1.55, h, -math.cos(math.tau * j / seg) * r * 1.55) for j in range(seg)]); info.append((1, 0.6, n)); L, M, D = tint
    def col(i, j):
        t, f, k = info[i]; a = math.tau * j / seg; pipe = abs(math.sin(a * fl / 2 + 0.25 * math.sin(k + ph))); c = mix(M, L, 0.35 + 0.5 * H3(k, 3, 7, seed)); c = mix(D, c, 0.35 + 0.65 * pipe ** 0.7); c = mix(c, D, 0.7 if f == 0 else 0); c = mix(c, L, 0.4 if 0 < f < 0.3 else 0)
        return mix(c, mix(D, (0.36, 0.35, 0.38), 0.6), 0.7 * math.exp(-t * h / 0.16))
    b.grid(g, col, True)
def curtain(b, pts, L, tint, seed, m=8):
    """A curtain of stone along pts (on the ceiling): folds that open downwards, its bands of colour along the hem."""
    n = len(pts); ph = seed * 1.7; T = tint
    for side in (1, -1):
        g = []
        for i in range(m + 1):
            v = i / m; row = []
            for j in range(n):
                s = j / (n - 1); ln = L * (0.25 + 0.75 * math.sin(math.pi * min(1, s * 1.05 + 0.03)) ** 0.7) * (0.82 + 0.18 * math.sin(s * 17 + ph)); d = (pts[min(n - 1, j + 1)] - pts[max(0, j - 1)]).normalized(); nn = V(-d.z, 0, d.x)
                row.append(pts[j] + V(0, 0.12 - (ln + 0.12) * v, 0) + nn * (math.sin(s * 19 + ph) * 0.17 * v ** 0.8 + side * 0.045 * (1 - 0.75 * v)))
            g.append(row)
        b.grid(g if side > 0 else [list(reversed(r)) for r in g], lambda i, j: mix(mix(T[1], T[0], 0.6), T[2], 0.75 if i in (m - 1, m - 3) else 0.12 * (j % 2)))
def flow(b, hit, a0, wide, y0, y1, tint, seed, n=24, thick=0.5):
    """Flowstone on a wall: hit(angle, y) is the rock there and the way into the room; the stone swells out of it in pipes, each
    terrace's lip hanging over the next in drops, wider and thicker going down, and runs out into the rock at its edges."""
    rnd = random.Random(seed); ph = rnd.random() * 6.28; pipes = 3 + rnd.randrange(2); T = max(3, round((y1 - y0) / 0.75)); ys = layers(y1 - y0, T, rnd); g = []; info = []
    for k in range(T - 1, -1, -1):
        hk = ys[k + 1] - ys[k]; push = 0.12 * rnd.random()
        for f, lip in reversed(ROWS):
            row = []; inf = []
            for j in range(n + 1):
                u = j / n * 2 - 1; v = 1 - (ys[k] + f * hk) / (y1 - y0); pipe = abs(math.sin(u * pipes * 1.57 + ph)) ** 0.6; y = y0 + ys[k] + f * hk - pipe * 0.35 * hk * (1 - f) * (k > 0); p, d = hit(a0 + u * wide * (0.6 + 0.55 * v), max(0.02, y)); edge = max(0, 1 - abs(u) ** 2.4)
                th = thick * edge * (0.25 + 0.4 * pipe + 0.55 * v * v + push + 0.24 * lip) * sm(0, 0.12, v) - 0.3 * (1 - edge) - 0.2 * (1 - sm(0, 0.08, v)); q = p + d * th; q.y = max(-0.04, y); row.append(q); inf.append((f, pipe, edge))
            g.append(row); info.append(inf)
    L, M, D = tint
    def col(i, j): f, pipe, e = info[i][j]; c = mix(M, L, 0.35 + 0.4 * pipe); c = mix(c, D, 0.75 if f == 0 else 0.55 * (1 - pipe) ** 2); c = mix(c, L, 0.5 if 0 < f < 0.3 else 0); return mix((0.40, 0.40, 0.44), c, sm(0.0, 0.3, e))
    b.grid(g, col)
def basin(b, water, at, r, h, tint, seed, seg=30):
    """Still water behind a rim of stone, its edge in scallops, ridges down its outside."""
    rnd = random.Random(seed); ph = rnd.random() * 6.28; lob = lambda a: 1 + 0.13 * math.sin(a * 2 + ph) + 0.07 * math.sin(a * 5 + ph * 2) + 0.03 * math.sin(a * 11 + ph)
    prof = [(1.0 + 0.35 * h / r + 0.1, -0.06), (1.0 + 0.22 * h / r, h * 0.35), (1.03 + 0.05 * h / r, h * 0.8), (1.0, h), (0.95, h * 0.98), (0.9, h * 0.75), (0.8, h * 0.45)]
    b.grid([[at + V(math.sin(a) * r * k * lob(a) * (1 + 0.02 * math.sin(a * 23) * (i < 3)), y, -math.cos(a) * r * k * lob(a)) for a in (math.tau * j / seg for j in range(seg))] for i, (k, y) in enumerate(prof)], lambda i, j: [mix(tint[2], tint[1], 0.3), mix(tint[1], tint[2], 0.35 * (j % 2)), tint[1], tint[0], tint[0], mix(tint[1], hexc('#4fb9b4'), 0.5), hexc('#2f8f97')][i], True)
    water.grid([[at + V(math.sin(a) * r * 0.96 * k * lob(a), h * 0.86, -math.cos(a) * r * 0.96 * k * lob(a)) for a in (math.tau * j / seg for j in range(seg))] for k in (0, 0.5, 0.85, 1)], lambda i, j: [hexc('#1f7f92'), hexc('#2b95a2'), hexc('#58bdbb'), hexc('#a4ded3')][i], True)

# ---- the stand-in for a room
RU, RV, HT = 8.2, 6.6, 6.2
def air(x, y, z):
    py = y - HT * 0.25; ry = HT * 0.75; k0 = math.sqrt((x / RU) ** 2 + (py / ry) ** 2 + (z / RV) ** 2); d = (k0 - 1) * 5.6; lump = (value3(x / 2.7, y / 2.2, z / 2.7, 3) - 0.5) * 1.1 + (value3(x / 1.05, y / 1.05, z / 1.05, 4) - 0.5) * 0.36
    q = y / 1.15 + value3(x / 4, 0, z / 4, 9) * 2; f = q - math.floor(q); return d + lump * sm(0.2, 1.7, y) + 0.32 * (sm(0, 0.75, f) - sm(0.8, 1, f) - 0.4) * sm(0.5, 1.8, y)
def hit(a, y):
    d = V(math.cos(a), 0, math.sin(a)); t = 1.0
    while t < 14 and air(d.x * t, y, d.z * t) < 0: t += 0.12
    return d * t + V(0, y, 0), -d
def ceil(x, z):
    y = 1.0
    while y < 9 and air(x, y, z) < 0: y += 0.08
    return y
def mats():
    def m(name, bump, rough, trans=0, emit=None):
        mt = bpy.data.materials.new(name); mt.use_nodes = True; nt = mt.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; nt.links.new(at.outputs['Color'], p.inputs['Base Color']); p.inputs['Roughness'].default_value = rough
        if emit: nt.links.new(at.outputs['Color'], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = emit
        if bump: n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 1.6; n.inputs['Detail'].default_value = 5; g = nt.nodes.new('ShaderNodeNewGeometry'); nt.links.new(g.outputs['Position'], n.inputs['Vector']); bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = bump; bp.inputs['Distance'].default_value = 0.25; nt.links.new(n.outputs[0], bp.inputs['Height']); nt.links.new(bp.outputs[0], p.inputs['Normal'])
        return mt
    return m('Rock', 0.55, 0.6), m('Drip', 0.08, 0.38), m('Water', 0.0, 0.05), m('Glow', 0, 0.5, emit=9)
def room(rock):
    A, B = hexc('#8c8f9b'), hexc('#5f6373'); W = hexc('#8f8078'); m = Mesh(); N, R = 96, 44; g = []
    for i in range(R + 1):
        y = 0.02 + 6.6 * (i / R); row = []
        for j in range(N): p, d = hit(math.tau * j / N, y) if air(0, y, 0) < 0 else (V(0, ceil(0, 0), 0), None); row.append(p)
        g.append(row)
    m.grid(g, lambda i, j: mix(mix(A, B, value3(g[i][j].x / 3, g[i][j].y / 0.5, g[i][j].z / 3, 5)), W, 0.5 * value3(g[i][j].x / 5, g[i][j].y / 5, g[i][j].z / 5, 6)), True); m.build('Walls', rock, False)
    c = Mesh(); K = 60; g = [[V(x, ceil(x, z) if air(x, 1.0, z) < 0 else 1, z) for x in (-RU + 2 * RU * i / K for i in range(K + 1))] for z in (-RV + 2 * RV * j / K for j in range(K + 1))]
    c.grid(g, lambda i, j: mix(A, B, value3(g[i][j].x / 2, 1, g[i][j].z / 2, 5))); c.build('Ceiling', rock, False)
    f = Mesh(); g = [[V(x, 0.12 * value3(x / 1.4, 0, z / 1.4, 8), z) for x in (-9 + 18 * i / K for i in range(K + 1))] for z in (-9 + 18 * j / K for j in range(K + 1))]; f.grid(g, lambda i, j: mix(hexc('#8d857c'), hexc('#5f6070'), value3(g[i][j].x, 2, g[i][j].z, 5))); f.build('Floor', rock, False)

ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
sc = bpy.context.scene; rock, drip, wat, glo = mats(); rnd = random.Random(5); D, Wt, G = Mesh(), Mesh(), Mesh()
def light(at, col, e, size=0.25): l = bpy.data.lights.new('L', 'POINT'); l.energy = e; l.color = tuple(lin(v) for v in hexc(col)); l.shadow_soft_size = size; o = bpy.data.objects.new('L', l); o.location = (at[0], -at[2], at[1]); sc.collection.objects.link(o)
def group(x, z, h, r, tint, seed, n=4):
    """A big stalagmite with its children round it, and what it dripped from over it."""
    q = random.Random(seed); spire(D, V(x, -0.03, z), h, r, tint, seed); top = ceil(x, z); spire(D, V(x, top + 0.15, z), (top - h) * 0.55, r * 0.75, tint, seed + 1, down=True)
    for k in range(n):
        a = k * 2.4 + q.random(); d = r * 1.5 + 0.25 + 0.5 * q.random(); s = 0.25 + 0.4 * q.random(); X, Z = x + math.cos(a) * d, z + math.sin(a) * d; spire(D, V(X, -0.03, Z), h * s, r * (0.35 + 0.4 * s), tint, seed + 10 + k, 10); t2 = ceil(X, Z); spire(D, V(X, t2 + 0.15, Z), (t2 - 1.5) * (0.12 + 0.3 * q.random()), r * (0.3 + 0.3 * s), tint, seed + 30 + k, 10, True)
if VIEW == 'kinds':
    f = Mesh(); f.grid([[V(-9, 0, -6), V(9, 0, -6)], [V(-9, 0, 6), V(9, 0, 6)]], lambda i, j: hexc('#77757c')); f.build('Floor', rock)
    x = -5.6
    for h, r in ((0.45, 0.13), (1.1, 0.3), (1.9, 0.42), (2.7, 0.6)): spire(D, V(x, 0, 0), h, r, IVORY, int(h * 10)); x += r * 2 + 0.75
    for h, r in ((1.2, 0.2), (2.1, 0.36)): spire(D, V(x, 3.4, 0), h, r, ICE, int(h * 10), down=True); x += 1.1
    column(D, V(x + 0.3, 0, 0), 3.4, 0.55, ROSE, 4); curtain(D, [V(x + 1.6 + 0.14 * i, 3.4, 0.25 * math.sin(i * 0.4)) for i in range(17)], 1.7, IVORY, 3); basin(D, Wt, V(-3.4, 0, 2.6), 0.9, 0.32, IVORY, 3); basin(D, Wt, V(-1.7, 0, 3.1), 0.65, 0.18, IVORY, 4)
else:
    room(rock); T = IVORY
    group(-3.6, -2.4, 2.5, 0.52, T, 11, 5); group(3.9, -2.9, 1.7, 0.4, T, 23, 4); group(5.0, 1.2, 1.2, 0.33, T, 37, 3); column(D, V(-5.4, -0.05, 0.4), ceil(-5.4, 0.4) + 0.2, 0.6, T, 5); column(D, V(1.0, -0.05, -4.9), ceil(1.0, -4.9) + 0.2, 0.42, T, 8)
    flow(D, hit, -2.05, 0.30, 0.0, 4.2, T, 2); flow(D, hit, -0.75, 0.24, 0.0, 3.6, T, 6); flow(D, hit, -2.9, 0.22, 0.0, 3.9, T, 9)
    for k, (x0, z0, dx, dz) in enumerate(((-1.6, -3.4, 0.16, 0.05), (2.0, -2.2, 0.12, -0.13))): P = [V(x0 + dx * i, 0, z0 + dz * i + 0.12 * math.sin(i * 0.6)) for i in range(17)]; curtain(D, [V(p.x, ceil(p.x, p.z), p.z) for p in P], 1.5, T, k + 2)
    for k in range(70):
        a = rnd.random() * 6.28; f = math.sqrt(rnd.random()) * 0.9; x, z = math.cos(a) * RU * f, math.sin(a) * RV * f; t = ceil(x, z); ln = (t - 2.4) * (0.08 + 0.4 * rnd.random() ** 2)
        if ln > 0.1: spire(D, V(x, t + 0.12, z), ln, 0.05 + ln * 0.13, T, 100 + k, 8, True)
    for k in range(26):
        a = rnd.random() * 6.28; f = 0.72 + 0.2 * rnd.random(); spire(D, V(math.cos(a) * RU * f, -0.02, math.sin(a) * RV * f), 0.15 + 0.5 * rnd.random() ** 2, 0.1 + 0.08 * rnd.random(), T, 200 + k, 8)
    basin(D, Wt, V(2.2, 0, -3.9), 0.95, 0.42, T, 3); basin(D, Wt, V(1.0, 0, -3.3), 0.75, 0.24, T, 4); basin(D, Wt, V(2.7, 0, -2.6), 0.6, 0.14, T, 5)
    for k in range(120):
        a = rnd.gauss(-1.2, 0.5); f = rnd.random() * 0.75; x, z = math.cos(a) * RU * f, math.sin(a) * RV * f; t = ceil(x, z) - 0.05; r = 0.022; G.grid([[V(x + math.sin(q) * r * k2, t + y * r, z + math.cos(q) * r * k2) for q in (0, 1.57, 3.14, 4.71)] for k2, y in ((0, 1), (1, 0), (0, -1))], lambda i, j: hexc('#7df0e0'), True)
    light((0.8, 1.6, 1.6), '#ffd59a', 260); light((3.2, 0.7, -4.6), '#6fd8ff', 190); light((-2.2, 0.7, -4.6), '#7cf2d6', 90)
for m, n, mt in ((D, 'Dripstone', drip), (Wt, 'Water', wat), (G, 'Worms', glo)):
    if m.v: m.build(n, mt)
if VIEW == 'kinds': light((-2, 5, 6), '#fff0dd', 1200, 1); light((6, 4, 3), '#9fd0ff', 500, 1)
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (0.05, 0.075, 0.14, 1) if VIEW != 'kinds' else (0.25, 0.3, 0.38, 1)
cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
at, frm, ln = {'room': ((0, 2.0, -4), (0.4, 2.0, 6.2), 24), 'kinds': ((-0.3, 1.6, 0), (-0.3, 2.6, 11.5), 30), 'wall': ((-3.4, 2.2, -5), (0.2, 1.7, 0.5), 28), 'pool': ((1.9, 0.5, -3.6), (1.2, 1.9, 0.4), 30)}[VIEW]
B = lambda p: Vector((p[0], -p[2], p[1])); co.location = B(frm); co.rotation_euler = (B(at) - B(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True)
