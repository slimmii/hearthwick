# The night of the water lilies: a great lily shut, half open and open (one petal bent by a curve between two shapes, as
# Shaders/lily.gdshader does it), the leaves on the water, and the elves who dance in them: the game's own figure (charlook.py)
# with pointed ears, a dress of petals, a cap that is a bud turned over, or a wreath, and four wings of a dragonfly.
# Ports to Scripts/Moonlight/LilyMeshes.cs, Shaders/lily.gdshader and Scripts/Characters/CharacterParts.Elf.cs.
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/lilyelves.py -- OUT.png VIEW SAMPLES W H
#   (VIEW: flowers, open, elf, back, face, grove)
import os
S0 = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S0 + 'charlook.py').read().split("\nif bpy.app.background:")[0])

# ------------------------------------------------------------------ the lily
PINK, ROSE, CREAM, IVORY = hexc('#f2a0bd'), hexc('#d9628f'), hexc('#fff3ea'), hexc('#fdf9f0')
SEPAL, SEPAL_IN = hexc('#5d8a48'), hexc('#dfe8c0')
# a whorl: petals, length, half width, where it starts (r0, y0), how its tip lies when open (a, b), its turn, the colours at foot and tip
WHORLS = [(5, 0.98, 0.20, 0.17, 0.03, 0.00, 0.06, 0.1, SEPAL_IN, SEPAL),
          (8, 1.00, 0.225, 0.15, 0.05, 0.03, 0.20, 0.0, CREAM, PINK),
          (8, 0.88, 0.20, 0.14, 0.07, 0.09, 0.33, 0.39, IVORY, light(PINK, 0.35)),
          (7, 0.68, 0.16, 0.13, 0.09, 0.15, 0.42, 0.2, IVORY, light(PINK, 0.6))]
FAT = (0.05, 0.0, -0.02, -0.04)          # how far each whorl of a shut bud lies outside the ones in it (times the length)
def bez(p, t): u = 1 - t; return tuple(u * u * u * p[0][k] + 3 * u * u * t * p[1][k] + 3 * u * t * t * p[2][k] + t * t * t * p[3][k] for k in (0, 1))
def petal_at(w, az, t, u, op):
    n, L, W, r0, y0, a, b_, _, _, _ = w
    f = FAT[WHORLS.index(w)]; shut = ((r0, y0), (r0 + (0.46 + f) * L, y0 + 0.22 * L), (r0 + (0.40 + f) * L, y0 + 0.80 * L), (0.015 + max(0, f), y0 + (1.02 - max(0, f)) * L))
    open_ = ((r0, y0), (r0 + 0.32 * L, y0 - 0.02 * L), (r0 + 0.72 * L, y0 + a * L), (r0 + 0.96 * L, y0 + b_ * L))
    P4 = [tuple(lerp(shut[i][k], open_[i][k], op) for k in (0, 1)) for i in range(4)]
    r, y = bez(P4, t)
    wd = W * (math.sin(math.pi * clamp(t * 0.93 + 0.07) ** 0.82) ** 0.75) * (1 + 0.25 * (1 - op) * math.sin(math.pi * t)); side = u * wd
    # shut it lies round the bud; open it is a boat: its edges stand up
    ang = side / max(r, 0.16); bend = lerp(1.0, 0.35, op)
    y += op * u * u * wd * 0.42; rr = r
    d = Vector((math.cos(az), 0, math.sin(az))); s = Vector((-d.z, 0, d.x)); th = ang * bend
    return d * (rr * math.cos(th)) + s * (rr * math.sin(th) + side * (1 - bend)) + Vector((0, y, 0))
def lily(b, size, op):
    for w in WHORLS:
        for k in range(w[0]):
            az = math.tau * (k + w[7] * 1.0) / w[0]; g = []
            for i in range(13): g.append([petal_at(w, az, i / 12, j / 3 - 1, op) * size for j in range(7)])
            def col(i, j, w=w):
                t = i / 12; vein = 0.05 * (1 if j in (1, 3, 5) else 0) * math.sin(math.pi * t); c = mix(w[8], w[9], clamp(t * 1.15 - 0.15) ** 1.3 + 0.12 * abs(j / 3 - 1)); return dark(c, vein)
            grid(b, g, col)
    if op > 0.2:
        k = clamp((op - 0.2) / 0.6)
        # the heart they dance on: a cushion, and the stamens leaning out round it
        b.lathe((0, 0.05 * size, 0), [(0.17 * size, 0), (0.20 * size, 0.05 * size), (0.18 * size, 0.09 * size), (0.0, 0.10 * size)], hexc('#e9b53c'), 24)
        for i in range(34): q = 0.17 * math.sqrt((i + 0.5) / 34); a = i * 2.4; b.sphere((math.cos(a) * q * size, 0.148 * size, math.sin(a) * q * size), 0.0135 * size, hexc('#f3cf63'), 4, 6)
        for ring_, (n, r, h) in enumerate(((26, 0.205, 0.075), (22, 0.19, 0.115))):
            for i in range(n):
                a = math.tau * (i + ring_ * 0.5) / n; d = Vector((math.cos(a), 0, math.sin(a))); p0 = d * r * size + Vector((0, 0.08 * size, 0)); p1 = p0 + (d * 0.055 * k + Vector((0, h * 0.75, 0))) * size; p2 = p0 + (d * (0.15 * k - 0.02) + Vector((0, h, 0))) * size
                b.tube([p0, p1, p2], 0.011 * size, hexc('#f5cf57'), 5); b.sphere(p2, 0.019 * size, hexc('#f7a93a'), 5, 7)
def leaf_pad(b, r, yaw, c):
    N = 34; g = []
    for i in range(6):
        t = i / 5; row = []
        for j in range(N + 1):
            a = lerp(0.16, math.tau - 0.16, j / N); q = r * t * (1 - (0.10 * max(0, 1 - abs(a - 0.16) / 0.3) + 0.10 * max(0, 1 - abs(math.tau - 0.16 - a) / 0.3)) * t) * (1 + 0.018 * math.sin(a * 9)); lip = 0.05 * r * max(0, (t - 0.8) / 0.2) ** 2
            row.append(Vector((math.cos(a + yaw) * q, 0.012 + lip + 0.01 * r * math.sin(a * 5) * t, math.sin(a + yaw) * q)))
        g.append(row)
    grid(b, g, lambda i, j: mix(light(c, 0.22), dark(c, 0.06), min(1, i / 3)) if i < 5 else mix(c, hexc('#b9574e'), 0.45))
    for k in range(9): a = yaw + lerp(0.35, math.tau - 0.35, k / 8); b.tube([(math.cos(a) * r * q, 0.017 + 0.004 * q, math.sin(a) * r * q) for q in (0.05, 0.45, 0.86)], 0.008 * r, light(c, 0.3), 4)

# ------------------------------------------------------------------ the elf
def petal_strip(b, pts, wd, nrm, col, cup=0.0):
    """A petal along pts (root to tip), nrm(i) the way it faces, its edges standing off by cup."""
    n = len(pts); g = []
    for i, p in enumerate(pts):
        t = i / (n - 1); tan = (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized(); nn = nrm(i); s = tan.cross(nn).normalized(); w = wd * max(0.03, math.sin(math.pi * clamp(0.16 + 0.84 * t)) ** 0.62 * (1 if t < 0.55 else 1))
        g.append([p + s * w * u + nn * (cup * u * u) for u in (-1, -0.6, 0, 0.6, 1)])
    grid(b, g, lambda i, j: col(i / (n - 1), j)); grid(b, [[q - nrm(i) * 0.004 for q in reversed(r)] for i, r in enumerate(g)], lambda i, j: dark(col(i / (n - 1), j), 0.12))
def petal_dress(b, main, tip, leaf):
    # two rings of petals for a skirt, the under one longer, each petal lying off the hips and flicking out at its tip
    for n, y0, y1, out, w, turn, cc in ((9, 0.10, -0.205, 0.115, 0.086, 0.5, dark(main, 0.08)), (9, 0.115, -0.13, 0.10, 0.082, 0.0, main)):
        for k in range(n):
            a = math.tau * (k + turn) / n; pts = []
            for i in range(9): t = i / 8; pts.append(tp(max(-0.08, lerp(y0, y1, t)), a, 0.012 + out * t ** 1.5 + 0.02 * max(0, t - 0.8) / 0.2) * 1.0); pts[-1].y = lerp(y0, y1, t) + 0.018 * max(0, t - 0.8) / 0.2
            petal_strip(b, pts, w, lambda i, a=a: Vector((math.sin(a), 0.25, -math.cos(a))).normalized(), lambda t, j, cc=cc: dark(mix(cc, tip, clamp(t * 1.25 - 0.3)), 0.07 if j == 2 else 0), -0.012)
    # the bodice: petals lying up over the chest, one over the other; a girdle of a twisted stem with a bud at the side; a collar of leaves
    for k in range(7):
        a = math.tau * (k + 0.5) / 7; pts = [tp(lerp(0.10, 0.37, i / 8), a, 0.007 + 0.007 * math.sin(math.pi * i / 8)) for i in range(9)]
        petal_strip(b, pts, 0.088, lambda i, a=a: Vector((math.sin(a), 0, -math.cos(a))), lambda t, j: dark(mix(main, tip, 0.65 * t), 0.06 if j == 2 else 0), -0.01)
    for ph in (0, math.pi): b.tube([tp(0.112 + 0.008 * math.sin(i * 0.9 + ph), math.tau * i / 60, 0.022 + 0.006 * math.cos(i * 0.9 + ph)) for i in range(61)], 0.0085, leaf if ph else dark(leaf, 0.2), 6, False)
    for k in range(10):
        a = math.tau * k / 10; p0 = tp(0.425, a, 0.004); p1 = tp(0.40, a, 0.035); p2 = tp(0.365, a, 0.052)
        petal_strip(b, [p0, (p0 + p1) / 2 + Vector((0, 0.005, 0)), p1, (p1 + p2) / 2, p2], 0.04, lambda i, a=a: Vector((math.sin(a), 0.6, -math.cos(a))).normalized(), lambda t, j: light(leaf, 0.16 * t) if j != 2 else light(leaf, 0.3), 0.004)
def elf_ear(b, s, skin):
    """Long, a leaf's shape, out and a little up and back."""
    p, n = at_dir((s, -0.02, 0.10)); out = Vector((s * 0.86, 0.42, 0.30)).normalized(); up = Vector((0, 1, 0)); up = (up - out * up.dot(out)).normalized(); fr = out.cross(up) * -s; fr = fr if fr.z < 0 else -fr
    L = 0.155; g = []; inner = []
    for i in range(13):
        t = i / 12; c = p - out * 0.02 + out * L * t + up * 0.022 * math.sin(math.pi * t * 0.9) * (1 - t) + up * 0.016 * t * t; h = 0.052 * (math.sin(math.pi * clamp(0.2 + 0.8 * t)) ** 0.8) + 0.002; d = 0.022 * (1 - t) ** 0.6 + 0.003
        g.append([c + up * math.cos(math.tau * j / 12) * h + fr * math.sin(math.tau * j / 12) * d for j in range(12)])
        inner.append([c + fr * (d * 0.93 + 0.001) + up * h * u for u in (-0.55, -0.2, 0.2, 0.55)] if 0.12 < t < 0.8 else None)
    grid(b, g, lambda i, j: mix(skin, hexc('#f08d86'), 0.35 * clamp(i / 12 - 0.35)), True); grid(b, [r for r in inner if r], lambda i, j: mix(dark(skin, 0.14), hexc('#e98a80'), 0.25))
def bud_cap(b, main, tip, leaf):
    # a lily's bud turned over: petals down round the head, each tip curling out, a green calyx on top and the stalk, curled
    base = lambda a, t: at_dir((math.sin(a) * math.sin(t), math.cos(t) * 1.0, -math.cos(a) * math.sin(t)))
    for lay, (n, end, off, turn, w) in enumerate(((7, 1.52, 0.05, 0.5, 0.15), (7, 1.32, 0.062, 0.0, 0.14))):
        for k in range(n):
            a = math.tau * (k + turn) / n; pts = []; ns = []
            fr = 0.30 * math.cos(a)      # shorter over the brow
            for i in range(11):
                t = i / 10; p, nn = base(a, lerp(0.05, end - fr, t)); lift = 0.075 * (1 - t) ** 2.2; pts.append(p + nn * (off + 0.022 * max(0, (t - 0.72) / 0.28) ** 2) + Vector((0, lift, 0.02 * (1 - t)))); ns.append(nn)
            petal_strip(b, pts, w, lambda i, ns=ns: ns[i], lambda t, j: dark(mix(main, tip, clamp(t * 1.3 - 0.3)), 0.06 if j == 2 else 0), -0.022)
    top = Vector((0, B + 0.125, 0.02))
    for k in range(5): a = math.tau * k / 5; d = Vector((math.sin(a), 0, -math.cos(a))); petal_strip(b, [top + Vector((0, 0.024, 0)), top + d * 0.035 + Vector((0, 0.018, 0)), top + d * 0.07 + Vector((0, -0.006, 0)), top + d * 0.10 + Vector((0, -0.036, 0)), top + d * 0.115 + Vector((0, -0.05, 0))], 0.03, lambda i, d=d: (d + Vector((0, 1.2, 0))).normalized(), lambda t, j: light(leaf, 0.12 * t))
    pts = [top + Vector((0, 0.01, 0))]
    for i in range(1, 15): t = i / 14; a = t * 4.4; pts.append(top + Vector((0.012 * math.sin(a), 0.02 + 0.105 * t ** 0.7 - 0.05 * max(0, t - 0.6), 0.075 * t * t + 0.032 * (1 - math.cos(a * 0.9)) * t)))
    b.tube_var(pts, [lerp(0.017, 0.008, i / 14) for i in range(15)], [lerp(0.017, 0.008, i / 14) for i in range(15)], leaf); b.sphere(pts[-1], 0.016, light(leaf, 0.25), 6, 8)
def slipper(b, c, side):
    """A shoe of a folded leaf, its toe curled up with a dewdrop on it."""
    g = []
    for i in range(15):
        t = i / 14; z = lerp(0.07, -0.15, t); w = 0.06 * math.sqrt(max(0.02, 1 - (2 * t - 0.95) ** 4)) * (1 - 0.35 * max(0, t - 0.6) / 0.4); h = lerp(0.085, 0.05, clamp(t * 1.6)); y = 0.0 if t < 0.8 else 0.05 * ((t - 0.8) / 0.2) ** 2
        g.append([Vector((math.cos(math.tau * j / 14) * w, y + h * 0.5 + math.sin(math.tau * j / 14) * h * 0.5, z)) for j in range(14)])
    grid(b, g, lambda i, j: light(c, 0.12) if j in (3, 4) else c, True)
    tip = [Vector((0, 0.07, -0.145)), Vector((0, 0.085, -0.178)), Vector((0, 0.115, -0.19)), Vector((0, 0.135, -0.172)), Vector((0, 0.128, -0.155))]; b.tube_var(tip, [0.024, 0.017, 0.012, 0.009, 0.006], [0.024, 0.017, 0.012, 0.009, 0.006], c)
    for k in range(6): a = math.tau * k / 6; d = Vector((math.cos(a), 0, math.sin(a))); petal_strip(b, [d * 0.05 + Vector((0, 0.075, 0)), d * 0.06 + Vector((0, 0.10, 0)), d * 0.078 + Vector((0, 0.122, 0)), d * 0.10 + Vector((0, 0.13, 0))], 0.034, lambda i, d=d: (d * -0.3 + Vector((0, 1, 0)) * 0.2 + d).normalized(), lambda t, j: light(c, 0.2 * t))
def wing_outline(L, W, belly): return [(L * t, W * (math.sin(math.pi * t ** belly) ** 0.7)) for t in [i / 16 for i in range(17)]]
def wings(b, col, edge):
    """Four wings of a dragonfly's kind, rounder: the upper pair up and out, the lower one down; clear, their edge and veins drawn."""
    for s in (-1, 1):
        for L, W0, W1, tilt, back, bel in ((0.62, 0.05, 0.155, 42, 0.02, 1.5), (0.43, 0.04, 0.125, -18, 0.035, 1.35)):
            t_ = math.radians(tilt); d = Vector((s * math.cos(t_) * 0.93, math.sin(t_), 0.36)).normalized(); up = Vector((-s * math.sin(t_), math.cos(t_), 0.0)); up = (up - d * up.dot(d)).normalized(); o = Vector((s * 0.03, 0.27, 0.125 + back))
            hi = [o + d * (L * i / 18) + up * W0 * math.sin(math.pi * (i / 18) ** 0.8) ** 0.8 for i in range(19)]; lo = [o + d * (L * i / 18) - up * W1 * math.sin(math.pi * clamp((i / 18)) ** bel) ** 0.75 for i in range(19)]
            g = [[hi[i].lerp(lo[i], v / 4) for v in range(5)] for i in range(19)]
            grid(b, g, lambda i, j: mix(col, edge, 0.5 * (i / 18) ** 2)); grid(b, [list(reversed(r)) for r in g], lambda i, j: mix(col, edge, 0.5 * (i / 18) ** 2))
            b.tube(hi + list(reversed(lo)), 0.0045, edge, 4, False)
            for v in (0.22, 0.45, 0.7): b.tube([hi[i].lerp(lo[i], v * min(1, 0.35 + i / 12)) for i in range(0, 18)], 0.0024, edge, 4)
            for i in (5, 8, 11, 14): b.tube([hi[i].lerp(lo[min(18, i + 1)], v / 4) for v in range(5)], 0.0018, edge, 4)

def elf(b, main, tip, hairc, iris, cap=True, arml=0.35, armr=0.35, with_wings=True, skin=hexc('#f6cba8')):
    leaf = hexc('#6f9e4c')
    with b.push((0, 0.42, 0)):
        torso(b, main, skin); petal_dress(b, main, tip, leaf); b.cyl((0, 0.39, 0), (0, 0.48, 0), 0.056, 0.054, skin, 14)
        if with_wings: wings(b, hexc('#d9f2ff'), hexc('#8fd0e6'))
        with b.push((0, 0.42 + 0.27 + 0.02, 0)):
            head(b, skin); hair_short(b, hairc)
            for s in (-1, 1):
                eye(b, s, iris, skin, hexc('#2a1a14')); stroke(b, [(s * (0.066 + 0.02 * i), 0.09 + 0.014 * math.sin(math.pi * i / 4)) for i in range(5)], lambda t: 0.008 * (1 - 0.45 * t), 0.006, dark(hairc, 0.3)); decal(b, (s * 0.17, -0.09), 0.044, 0.028, 0.0004, lambda r, a: mix(hexc('#f58a8c'), skin, r ** 1.5), 0.001); elf_ear(b, s, skin)
            p, n = front(0, -0.068); b.ellipsoid(p + n * 0.002, (0.022, 0.018, 0.017), mix(skin, hexc('#e8806a'), 0.2), 10, 14); stroke(b, [(lerp(-0.045, 0.045, i / 12), -0.12 - 0.028 * math.sin(math.pi * i / 12)) for i in range(13)], lambda t: 0.0058 * (0.6 + 0.4 * math.sin(math.pi * t)), 0.004, hexc('#8a3440'))
            if cap: bud_cap(b, main, tip, leaf)
            else:
                b.tube([at_dir((math.sin(math.tau * i / 40), 0.62 + 0.02 * math.sin(i * 1.9), -math.cos(math.tau * i / 40)))[0] * 1.15 for i in range(41)], 0.011, dark(leaf, 0.15), 6, False)
                for k in range(9):
                    a = math.tau * k / 9; p, n = at_dir((math.sin(a), 0.62, -math.cos(a))); p = p * 1.17; f = (n + Vector((0, 0.7, 0))).normalized(); sd = f.cross(Vector((0, 1, 0))).normalized(); u2 = sd.cross(f)
                    for q in range(6): c_, s_ = math.cos(math.tau * q / 6), math.sin(math.tau * q / 6); d = sd * c_ + u2 * s_; petal_strip(b, [p, p + d * 0.02 + f * 0.012, p + d * 0.042 + f * 0.018, p + d * 0.058 + f * 0.034], 0.017, lambda i: f, lambda t, j: mix(CREAM, (main, tip, PINK)[k % 3], 0.3 + 0.5 * t))
                    b.sphere(p + f * 0.014, 0.014, P.Gold, 6, 9)
        for s, arm in ((-1, armr), (1, arml)):
            with b.push((s * 0.178, 0.375, 0), axis=(0, 0, 1), deg=s * math.degrees(arm)):
                b.sphere((0, 0, 0), 0.052, skin, 10, 16); b.lathe((0, 0, 0), [(0.05, 0.0), (0.045, -0.08), (0.041, -0.12), (0.042, -0.16), (0.036, -0.22), (0.034, -0.24)], skin, 16)
                for k in range(6): a = math.tau * k / 6; d = Vector((math.cos(a), 0, math.sin(a))); petal_strip(b, [d * 0.02 + Vector((0, 0.062, 0)), d * 0.055 + Vector((0, 0.045, 0)), d * 0.074 + Vector((0, 0.0, 0)), d * 0.082 + Vector((0, -0.045, 0)), d * 0.098 + Vector((0, -0.075, 0))], 0.046, lambda i, d=d: (d + Vector((0, 0.4, 0))).normalized(), lambda t, j: mix(main, tip, t), -0.006)
                for k in range(5): a = math.tau * k / 5; d = Vector((math.cos(a), 0, math.sin(a))); petal_strip(b, [d * 0.037 + Vector((0, -0.215, 0)), d * 0.046 + Vector((0, -0.20, 0)), d * 0.058 + Vector((0, -0.178, 0))], 0.026, lambda i, d=d: d, lambda t, j: light(leaf, 0.2 * t))
                with b.push((0, -0.237, 0)): hand(b, skin, s)
    for s in (-1, 1):
        with b.push((s * 0.085, 0.0, 0)): b.lathe((0, 0, 0), [(0.045, 0.06), (0.05, 0.14), (0.056, 0.22), (0.064, 0.30), (0.07, 0.42)], skin, 16); slipper(b, leaf, s)

def scaled(b, at, k, yaw=0.0): b.stack.append(b.xf @ Matrix.Translation(Vector(at)) @ Matrix.Rotation(math.radians(yaw), 4, 'Y') @ Matrix.Scale(k, 4)); return b

LOOKS = [(hexc('#f4a9c4'), hexc('#fff1f4'), hexc('#e2b04a'), hexc('#5f9a5a')), (hexc('#b9a3e3'), hexc('#f3ecff'), hexc('#7a4326'), hexc('#7a63b8')), (hexc('#f7ead0'), hexc('#f2a0bd'), hexc('#c4562f'), hexc('#4f86a8')), (hexc('#9fd3d8'), hexc('#f0fbf6'), hexc('#efe6d6'), hexc('#3f8f8a'))]

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('LilyElves', (14, 14, 6), (0.30, 0.46, 0.52), 'Water')
    b = FB(); I = hexc
    if VIEW == 'flowers':
        for i, op in enumerate((0, 0.4, 1)):
            with b.push(((i - 1) * 2.3, 0, 0)): lily(b, 1.0, op); leaf_pad(b, 0.7, 0.6, I('#4f8a4a'))
        for k in range(7):
            with b.push(((k - 3) * 1.05, 0, -1.5 - 0.3 * (k % 2))): leaf_pad(b, 0.42 + 0.1 * (k % 3), k * 1.7, I('#5a9450') if k % 2 else I('#4a8248'))
    elif VIEW in ('open', 'grove'):
        with b.push((0, 0, 0)): lily(b, 1.3, 1)
        with scaled(b, (0, 0.19, 0), 0.6): elf(b, *LOOKS[2], cap=True, armr=2.4, arml=2.4)
        if VIEW == 'grove':
            for k in range(6):
                a = math.tau * (k + 0.5) / 6; q = (math.cos(a) * 3.5, 0, math.sin(a) * 3.5)
                with b.push(q, yaw=k * 40): lily(b, 1.0, 1)
                with scaled(b, (q[0], 0.145, q[2]), 0.54): elf(b, *LOOKS[k % 4], cap=k % 2 == 0, armr=1.6 + 0.3 * (k % 3), arml=0.8 + 0.4 * (k % 2))
            for k in range(26):
                a = k * 2.4; r = 1.9 + 0.16 * k * 0.9
                if min(((math.cos(a) * r - math.cos(math.tau * (m + .5) / 6) * 3.5) ** 2 + (math.sin(a) * r - math.sin(math.tau * (m + .5) / 6) * 3.5) ** 2) ** .5 for m in range(6)) > 0.7:
                    with b.push((math.cos(a) * r, 0, math.sin(a) * r)): leaf_pad(b, 0.35 + 0.25 * H1(k), k * 1.1, I('#4f8a4a'))
    else:
        elf(b, *LOOKS[0], cap=True, armr=0.45, arml=2.2)
        with b.push((1.15, 0, 0)): elf(b, *LOOKS[1], cap=False, armr=0.6, arml=0.5)
    b.build('Lilies', 0)
    for o in sc.collection.objects:
        if o.type == 'MESH' and o.name.startswith('Lilies'):
            for p in o.data.polygons: p.use_smooth = True
    print('triangles', sum(len(f) - 2 for f in b.f))
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'flowers': ((0, 0, 0.35), (0.6, 7.2, 2.6), 50), 'open': ((0, 0, 0.45), (1.2, 4.2, 1.9), 60), 'grove': ((0, 0, 0.3), (1.0, 11.5, 3.6), 45), 'elf': ((0.55, 0, 0.72), (0.9, 5.2, 1.3), 62), 'back': ((0.55, 0, 0.72), (-1.2, -5.0, 1.7), 62), 'face': ((0.1, 0, 1.15), (0.6, 2.6, 1.35), 70)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
