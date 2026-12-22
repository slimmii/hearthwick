# Furniture and village things made to look made (game metres, y up, fronts at -z): a bed with a carved head and a patchwork
# quilt, a painted wardrobe, a barrel of staves, a hay cart, a market stall under a sagging striped canopy, the well under
# its swept roof, a wrought iron lamp, the baker's oven, a hearth, the founder's statue. Ports to
# Scripts/Building/PropMeshes*.cs (the kit: PropMeshes.Kit.cs). Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/proplook.py -- OUT.png VIEW SAMPLES W H   (VIEW: home, village, stall, statue, hearth)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'cablelook.py').read().rsplit('if bpy.app.background:', 1)[0])
D = lambda a: V(math.cos(a), 0, math.sin(a))
WD, WL, WK = P.Wood, P.WoodLight, P.WoodDark
WHITE, GOLD, IRON = hexc('#f7f1e6'), hexc('#e3b54e'), hexc('#474a54'); STONE = hexc('#a9a196'); STRAW = hexc('#e2bd62'); LEAF, LEAFD = hexc('#6fae45'), hexc('#4c8a3a')
QUILT = [hexc('#4f6bd8'), hexc('#f2e5c4'), hexc('#d9553f'), hexc('#e8a33a'), hexc('#5fa38f')]

def grid(b, g, col, wrap=False, both=False):
    for i in range(len(g) - 1):
        C_ = len(g[0])
        for j in range(C_ if wrap else C_ - 1):
            j1 = (j + 1) % C_; c = col(i, j) if callable(col) else col; b.quad(g[i][j], g[i][j1], g[i + 1][j1], g[i + 1][j], c)
def plate(b, pts, z0, z1, col, rim=None):
    """A sawn board: its outline (x, y) between the depths z0 (front) and z1, fanned from its middle line (any outline whose rows are whole)."""
    F = [V(x, y, z0) for x, y in pts]; K = [V(x, y, z1) for x, y in pts]; n = len(pts)
    b._emit(F, [tuple(range(n))], col, False); b._emit(K, [tuple(range(n))], dark(col, 0.1), False)
    for i in range(n): b.quad(F[i], F[(i + 1) % n], K[(i + 1) % n], K[i], rim or dark(col, 0.08))
def rosette(b, c, u, n, r, col, heart=GOLD, k=6):
    """A carved flower on a face."""
    c = Vector(c); u = Vector(u); n = Vector(n); v = n.cross(u)
    for i in range(k):
        a = math.tau * i / k; d = u * math.cos(a) + v * math.sin(a); s = u * -math.sin(a) + v * math.cos(a)
        t = c + d * r + n * r * 0.08; m = c + d * r * 0.55 + n * r * 0.3; f = c + n * r * 0.1
        for q in (-1, 1): e = c + d * r * 0.62 + s * q * r * 0.34 + n * r * 0.02; b._emit([f, m, e], [(0, 1, 2)], shade(col, 0.05 * q), False); b._emit([m, t, e], [(0, 1, 2)], shade(col, 0.05 * q), False)
    b.sphere(tuple(c + n * r * 0.12), r * 0.24, heart, 4, 8)
def panel(b, c, u, n, w, h, frame_c, field, t=0.07, d=0.03):
    """A framed panel: stiles and rails round a field raised in its middle."""
    c = Vector(c); u = Vector(u); n = Vector(n); v = n.cross(u); v = v if v.y > 0 else -v
    frame(b, c, u, n, w, h, t, d, frame_c); w -= 2 * t; h -= 2 * t; q = min(w, h) * 0.16
    O = [c + u * x * w / 2 + v * y * h / 2 + n * 0.002 for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; I = [c + u * x * (w / 2 - q) + v * y * (h / 2 - q) + n * d * 0.75 for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for i in range(4): b.quad(O[i], O[(i + 1) % 4], I[(i + 1) % 4], I[i], shade(field, (-0.12, 0.04, 0.12, 0.04)[i]))
    b._emit(I, [(0, 1, 2, 3)], field, False)
def cushion(b, c, w, h, d, col, n=8, trim=None):
    """A stuffed cushion: plump in the middle, its corners drawn out."""
    c = Vector(c)
    for s in (1, -1):
        g = []
        for i in range(n + 1):
            row = []
            for j in range(n + 1):
                x, y = 2 * i / n - 1, 2 * j / n - 1; f = max(0, (1 - x ** 4) * (1 - y ** 4)) ** 0.5; px, pz = x * (1 - 0.1 * (1 - y * y) * abs(x) ** 3), y * (1 - 0.1 * (1 - x * x) * abs(y) ** 3)
                row.append(c + V(px * w / 2, s * f * h / 2, pz * d / 2))
            g.append(row)
        grid(b, g, col)
    if trim:
        ring = [(x, -1) for x in (-1, -.5, 0, .5)] + [(1, y) for y in (-1, -.5, 0, .5)] + [(x, 1) for x in (1, .5, 0, -.5)] + [(-1, y) for y in (1, .5, 0, -.5)]
        p = [c + V(x * (1 - 0.1 * (1 - y * y) * abs(x) ** 3) * w / 2, 0, y * (1 - 0.1 * (1 - x * x) * abs(y) ** 3) * d / 2) for x, y in ring]; b.sweep(p + [p[0]], [0.014] * 17, [0.014] * 17, trim, 5)
def turned(b, foot, h, r, col, seg=10, knob=None):
    post(b, foot, h, r, col, seg); f = Vector(foot)
    if knob: b.lathe(tuple(f + Y * h), [(r * .5, 0), (r * .55, r * .3), (r * 1.15, r * .9), (r * 1.1, r * 1.6), (r * .5, r * 2.3), (0, r * 2.6)], knob, seg)

# ------------------------------------------------------------------ the bed
def crest(b, w, y0, y1, z0, z1, col, rise=0.26, n=12):
    """A head board: straight from y0 to y1, over it an arch between two shoulders that end in scrolls."""
    f = lambda x: y1 + rise * (0.5 + 0.5 * math.cos(math.pi * min(1, abs(x) / 0.72))) - 0.05 * max(0, abs(x) - 0.72) / 0.28
    xs = [2 * i / n - 1 for i in range(n + 1)]
    for i in range(n):
        a, c = xs[i], xs[i + 1]
        for z in (z0, z1): b.quad(V(a * w / 2, y0, z), V(c * w / 2, y0, z), V(c * w / 2, f(c), z), V(a * w / 2, f(a), z), col)
    p = [V(x * w / 2, f(x) + 0.012, (z0 + z1) / 2) for x in xs]; b.sweep(p, [abs(z1 - z0) * 0.5 + 0.022] * (n + 1), [0.03] * (n + 1), light(col, 0.1), 8, 3)
    for s in (-1, 1): scroll(b, V(s * w * 0.4, y1 - 0.02, z0 - 0.012), X * s, Y, 0.075, 0.012, 1.7, -1.4, 0.014, light(col, 0.12))
def bed(b, w=2.2, pillows=2, wood=WD):
    back, front = 1.36, -1.32; dk = dark(wood, 0.25); zq = (front + back) / 2
    for s in (-1, 1):
        b.round_box((s * (w / 2 - 0.03), 0.3, zq), (0.09, 0.24, back - front - 0.1), 0.03, wood, 2)
        turned(b, (s * (w / 2 + 0.03), 0, back - 0.07), 1.18, 0.075, dk, 10, GOLD); turned(b, (s * (w / 2 + 0.03), 0, front + 0.06), 0.74, 0.07, dk, 10, GOLD)
        for k in range(3): panel(b, (s * (w / 2 + 0.016), 0.3, zq + (k - 1) * 0.8), (0, 0, 1), (s, 0, 0), 0.7, 0.17, light(wood, 0.08), dark(wood, 0.12), 0.03, 0.015)
    crest(b, w, 0.25, 0.92, back - 0.115, back - 0.03, wood); crest(b, w, 0.12, 0.56, front + 0.02, front + 0.1, wood, 0.13)
    for x in (-0.31, 0.31): panel(b, (x * w, 0.72, back - 0.117), (1, 0, 0), (0, 0, -1), w * 0.29, 0.34, light(wood, 0.1), dark(wood, 0.1), 0.035)
    panel(b, (0, 0.76, back - 0.117), (1, 0, 0), (0, 0, -1), w * 0.29, 0.42, light(wood, 0.1), hexc('#5fa38f'), 0.035); rosette(b, (0, 0.78, back - 0.15), (1, 0, 0), (0, 0, -1), 0.12, WHITE)
    panel(b, (0, 0.36, front + 0.018), (1, 0, 0), (0, 0, -1), w * 0.86, 0.26, light(wood, 0.1), hexc('#5fa38f'), 0.035)
    for x in (-0.5, 0, 0.5): rosette(b, (x * w * 0.55, 0.36, front - 0.012), (1, 0, 0), (0, 0, -1), 0.085, WHITE)
    b.round_box((0, 0.46, zq), (w - 0.1, 0.2, back - front - 0.24), 0.07, WHITE, 2)
    # the quilt: patches, plump between their seams, hanging over both sides in a wavy hem
    q0, q1 = front + 0.13, back - 0.72; hw = w / 2 + 0.035; NX_, NZ = 6, 6; sub = 3; xs = [(-1, -0.27), (-1, -0.1)] + [(2 * i / (NX_ * sub) - 1, 0) for i in range(NX_ * sub + 1)] + [(1, -0.1), (1, -0.27)]; g = []
    for k in range(NZ * sub + 1):
        z = lerp3(q0, q1, k / (NZ * sub)); row = []
        for i, (x, dy) in enumerate(xs):
            top = dy == 0; px = (x + 1) / 2 * NX_ % 1; pz = k / sub % 1; puff = 0.034 * (math.sin(math.pi * px) * math.sin(math.pi * pz)) ** 0.5 if top else 0
            edge = 0.05 * max(0, abs(x) - 0.86) / 0.14 if top else 0.05; wav = 0.022 * math.sin(k * 1.1 + (x > 0) * 2) * (dy / -0.27)
            row.append(V(x * (hw - (0.03 if top and abs(x) == 1 else 0)) + (0 if top else x * (0.012 + wav)), 0.575 + puff - edge + dy + (0.018 * math.sin(k * 1.6) if dy < -0.2 else 0), z))
        g.append(row)
    def qc(i, j):
        pz = i // sub; px = -1 if j < 2 else NX_ if j >= 2 + NX_ * sub else (j - 2) // sub
        if px in (-1, NX_): return shade(QUILT[0], -0.05 if j in (0, len(xs) - 2) else 0.0)
        c = QUILT[(pz * 2 + px * 3 + (pz * px) % 2) % 5]; return c
    grid(b, g, qc)
    b.sweep([V(-hw - 0.01, 0.4, q1 - 0.02), V(-hw + 0.02, 0.57, q1 - 0.02), V(0, 0.6, q1), V(hw - 0.02, 0.57, q1 - 0.02), V(hw + 0.01, 0.4, q1 - 0.02)], [0.13, 0.14, 0.14, 0.14, 0.13], [0.03, 0.035, 0.04, 0.035, 0.03], WHITE, 8, 3, )
    for i in range(pillows):
        x = 0 if pillows == 1 else (i * 2 - 1) * w * 0.24; pw = w - 0.3 if pillows == 1 else w * 0.46
        with b.push((x, 0.66, back - 0.36), axis=(1, 0, 0), deg=-20): cushion(b, (0, 0, 0), pw, 0.24, 0.52, WHITE, 8, hexc('#d9553f'))

# ------------------------------------------------------------------ the wardrobe
def wardrobe(b, wood=WD, door=hexc('#5fa38f')):
    d = 0.56; zc = 0.61 - d / 2; fz = zc - d / 2; dk = dark(wood, 0.25); li = light(wood, 0.1)
    for sx in (-1, 1):
        for sz in (-1, 1): b.lathe((sx * 0.53, 0, zc + sz * 0.2), [(0.03, 0), (0.065, 0.04), (0.06, 0.09), (0.035, 0.12)], dk, 9)
    b.round_box((0, 0.18, zc), (1.28, 0.13, d + 0.05), 0.04, dk, 2); b.box((0, 1.05, zc + 0.02), (1.14, 1.7, d - 0.04), wood)
    for sx in (-1, 1): b.round_box((sx * 0.575, 1.05, fz + 0.04), (0.085, 1.64, 0.1), 0.03, dk, 2); b.lathe((sx * 0.575, 0.27, fz - 0.01), [(0.035, 0), (0.035, 0.1), (0.02, 0.13), (0.026, 0.7), (0.02, 1.4), (0.035, 1.43), (0.035, 1.55)], li, 8)
    # a cornice in steps, over it a crest
    for y, e, h in ((1.93, 0.0, 0.08), (1.99, 0.05, 0.06), (2.04, 0.1, 0.05)): b.round_box((0, y, zc - e * 0.4), (1.22 + e * 1.6, h, d + 0.02 + e), 0.02, (dk, wood, dk)[int(e * 20)], 1)
    n = 14; f = lambda x: 2.06 + 0.2 * max(0, 1 - abs(x) ** 1.6) + 0.035 * math.cos(x * 9)
    for i in range(n):
        x0, x1 = 2 * i / n - 1, 2 * (i + 1) / n - 1
        for z in (fz + 0.03, fz + 0.09): b.quad(V(x0 * 0.56, 2.05, z), V(x1 * 0.56, 2.05, z), V(x1 * 0.56, f(x1), z), V(x0 * 0.56, f(x0), z), wood)
    b.sweep([V((2 * i / n - 1) * 0.56, f(2 * i / n - 1), fz + 0.06) for i in range(n + 1)], [0.045] * (n + 1), [0.018] * (n + 1), li, 6, 3); rosette(b, (0, 2.15, fz + 0.025), (1, 0, 0), (0, 0, -1), 0.075, WHITE)
    for sx in (-1, 1):
        x = sx * 0.268; panel(b, (x, 1.42, fz - 0.006), (1, 0, 0), (0, 0, -1), 0.52, 0.84, li, door, 0.07, 0.035); panel(b, (x, 0.63, fz - 0.006), (1, 0, 0), (0, 0, -1), 0.52, 0.72, li, door, 0.07, 0.035)
        # painted on: a bunch of flowers in a heart of leaves
        at = V(x, 1.3, fz - 0.036); leaf = lambda p, a, r, c: b._emit([p, p + V(math.cos(a - 0.5) * r * 0.6, math.sin(a - 0.5) * r * 0.6, -0.003), p + V(math.cos(a) * r, math.sin(a) * r, -0.004), p + V(math.cos(a + 0.5) * r * 0.6, math.sin(a + 0.5) * r * 0.6, -0.003)], [(0, 1, 2, 3)], c, False)
        for k, (dx, dy) in enumerate(((0, 0.24), (-0.07, 0.15), (0.07, 0.15), (0, 0.08))): b.sweep([at + V(0, -0.1, 0), at + V(dx * 0.6, dy * 0.5, 0), at + V(dx, dy, 0)], [0.006] * 3, [0.004] * 3, LEAFD, 4); rosette(b, at + V(dx, dy, 0), (1, 0, 0), (0, 0, -1), 0.045, (hexc('#d9553f'), WHITE, WHITE, hexc('#e8a33a'))[k])
        for k in range(4): leaf(at + V(0, -0.06 + 0.05 * k, 0), (0.5, 2.6)[k % 2], 0.08, LEAF)
        rosette(b, (x, 0.63, fz - 0.036), (1, 0, 0), (0, 0, -1), 0.07, WHITE)
        b.lathe((sx * 0.045, 0.98, fz - 0.05), [(0.0, 0.05), (0.026, 0.03), (0.026, -0.03), (0, -0.05)], GOLD, 8)
        for y in (1.72, 0.4): box3(b, V(sx * 0.44, y, fz - 0.045), X, -Z, 0.2, 0.035, 0.012, IRON); scroll(b, V(sx * 0.33, y, fz - 0.05), X * -sx, Y, 0.035, 0.008, -1.5, 1.2, 0.007, IRON, 10)

# ------------------------------------------------------------------ the barrel
def barrel_r(y): return 0.325 + 0.095 * math.sin(math.pi * max(0, min(1, (y - 0.02) / 0.94)))
def barrel(b, wood=WD, M=15, seed=1):
    ys = [0.0, 0.03, 0.2, 0.4, 0.6, 0.8, 0.96, 1.0]
    for j in range(M):
        a0, a1 = math.tau * j / M, math.tau * (j + 1) / M; c = shade(wood, (H(seed, j) - 0.5) * 0.22); top = 0.985 + 0.02 * H(seed + 1, j); g = []
        for y in ys:
            y = min(y, top); r = barrel_r(y) - (0.02 if y < 0.02 else 0); row = []
            for a, o in ((a0, -0.016), (a0 + 0.045, 0.0), (a1 - 0.045, 0.0), (a1, -0.016)): row.append(D(a) * (r + o) + Y * y)
            g.append(row)
        grid(b, g, c); r = barrel_r(top); e = [D(a0) * (r - 0.012), D(a1) * (r - 0.012), D(a1) * (r - 0.05), D(a0) * (r - 0.05)]; b.quad(*[p + Y * top for p in e], light(c, 0.12)); b.quad(e[2] + Y * top, e[3] + Y * top, e[3] + Y * 0.9, e[2] + Y * 0.9, dark(c, 0.3))
    for k in range(5): x = (k - 2) * 0.108; hw = math.sqrt(max(0.001, 0.275 ** 2 - x * x)); b.box((x, 0.915, 0), (0.1, 0.03, 2 * hw), shade(wood, 0.05 + 0.1 * H(seed + 4, k)))
    b.box((0, 0.94, 0), (0.44, 0.025, 0.09), dark(wood, 0.2))
    for y in (0.1, 0.27, 0.71, 0.89):
        b.lathe((0, 0, 0), [(barrel_r(y - .03) - .004, y - .03), (barrel_r(y - .026) + .013, y - .026), (barrel_r(y + .026) + .013, y + .026), (barrel_r(y + .03) - .004, y + .03)], IRON, 20)
        a = 0.7 + y * 3; rivet(b, D(a) * (barrel_r(y) + 0.012) + Y * y, D(a), 0.018, light(IRON, 0.25))
    b.cyl((0, 0.49, -0.41), (0, 0.49, -0.445), 0.05, 0.042, dark(wood, 0.3), 9)

# ------------------------------------------------------------------ the cart
def wheel(b, r, w, spokes, wood, tyre=IRON):
    """A cartwright's wheel round the local y axis: a rim of felloes, waisted spokes, a banded hub, a tyre."""
    M = spokes * 2; dk = dark(wood, 0.12)
    for k in range(spokes):
        a0, a1 = math.tau * k / spokes + 0.02, math.tau * (k + 1) / spokes - 0.02; c = shade(wood, (H(5, k) - 0.5) * 0.14); g = []
        for i in range(4): a = lerp3(a0, a1, i / 3); d = D(a); g.append([d * (r * 0.82) - Y * w * 0.36, d * (r * 0.97) - Y * w * 0.42, d * (r * 0.97) + Y * w * 0.42, d * (r * 0.82) + Y * w * 0.36])
        grid(b, g, c, True)
        a = math.tau * (k + 0.5) / spokes; d = D(a); b.sweep([d * r * 0.12, d * r * 0.3, d * r * 0.55, d * r * 0.86], [w * .2, w * .24, w * .15, w * .19], [w * .22, w * .26, w * .16, w * .2], light(wood, 0.08), 6)
    b.lathe((0, 0, 0), [(r * .95, -w * .5), (r, -w * .5), (r, w * .5), (r * .95, w * .5)], tyre, 24)
    b.lathe((0, 0, 0), [(0, -w * 1.1), (r * .1, -w * 1.1), (r * .13, -w * .85), (r * .19, -w * .4), (r * .19, w * .4), (r * .13, w * .85), (r * .1, w * 1.1), (0, w * 1.1)], dk, 12)
    for y in (-0.62, 0.62): b.lathe((0, y * w, 0), [(r * .16, -w * .13), (r * .19, -w * .12), (r * .19, w * .12), (r * .16, w * .13)], tyre, 12)
def sack(b, p, s, col, seed=0, open_=False):
    """A stuffed sack: it sags on the ground, creased up to the tie, its mouth a frill."""
    M = 14; prof = [(0.0, 0.0), (0.2, 0.005), (0.275, 0.07), (0.285, 0.2), (0.245, 0.36), (0.16, 0.47), (0.075, 0.535), (0.055, 0.56), (0.085, 0.6), (0.125, 0.65)]
    g = [[Vector(p) + (D(math.tau * j / M) * r * (1 + (0.05 if i > 4 else 0.02) * (1 if j % 2 else -1) + 0.05 * math.sin(j * 1.3 + i * 0.7 + seed)) + Y * y) * s for j in range(M)] for i, (r, y) in enumerate(prof)]
    grid(b, g, lambda i, j: shade(col, (0.05 if j % 2 else -0.05) - (0.1 if i == 0 else 0)), True); ring = [Vector(p) + (D(math.tau * j / 10) * 0.066 + Y * 0.548) * s for j in range(11)]; b.sweep(ring, [0.02 * s] * 11, [0.02 * s] * 11, hexc('#9a7340'), 5)
    b._emit([q - Y * 0.02 * s for q in g[-1]], [tuple(range(M))], dark(col, 0.35), False)
def pumpkin(b, p, s, col):
    M = 20; prof = [(0.0, 0.02), (0.12, 0.0), (0.22, 0.05), (0.26, 0.15), (0.22, 0.25), (0.12, 0.3), (0.03, 0.27)]
    grid(b, [[Vector(p) + (D(math.tau * j / M) * r * (0.9 if j % 2 else 1.03) + Y * (y + (0.012 if j % 2 == 0 else 0))) * s for j in range(M)] for r, y in prof], lambda i, j: shade(col, (-0.04, 0.04)[j % 2] + 0.05 * (i > 3)), True)
    b.sweep([Vector(p) + V(0, 0.26, 0) * s, Vector(p) + V(0.01, 0.34, 0) * s, Vector(p) + V(0.06, 0.4, 0.02) * s], [0.045 * s, 0.026 * s, 0.032 * s], [0.045 * s, 0.026 * s, 0.032 * s], hexc('#6b8a3a'), 6)
def cart(b, wood=WD):
    cx = 0.18; dk = dark(wood, 0.25); li = light(wood, 0.12); teal = hexc('#3f8f8a')
    for k in range(7): b.box((cx + (k - 3) * 0.225, 0.665, 0), (0.215, 0.06, 0.96), shade(li, (H(3, k) - 0.5) * 0.16))
    for s in (-1, 1):
        b.sweep([V(1.0, 0.58, s * 0.34), V(0.2, 0.58, s * 0.34), V(-0.55, 0.6, s * 0.36), V(-1.05, 0.7, s * 0.4), V(-1.42, 0.68, s * 0.42)], [0.045, 0.05, 0.05, 0.04, 0.034], [0.06, 0.065, 0.06, 0.045, 0.036], dk, 8, 3)
        # the side: a swept top rail over turned spindles, a painted board below
        top = lambda x: 1.08 + 0.13 * abs((x - cx) / 0.8) ** 2.2; b.round_box((cx, 0.76, s * 0.475), (1.62, 0.16, 0.05), 0.02, teal, 2); xs = [cx + (k / 8 * 2 - 1) * 0.84 for k in range(9)]; b.sweep([V(x, top(x), s * (0.5 + 0.06 * (top(x) - 0.7))) for x in xs], [0.03] * 9, [0.045] * 9, dk, 8, 3)
        for k in range(7): x = cx + (k - 3) * 0.25; h = top(x) - 0.82; b.lathe((x, 0.83, s * 0.49), [(.018, 0), (.026, .05 * h), (.016, .2 * h), (.03, .5 * h), (.016, .8 * h), (.02, h)], li, 7)
        for k in range(3): rosette(b, (cx + (k - 1) * 0.5, 0.76, s * 0.502), (1, 0, 0), (0, 0, s), 0.055, WHITE)
        for sx in (-1, 1): b.round_box((cx + sx * 0.8, 0.88, s * 0.49), (0.085, 0.56, 0.085), 0.025, dk, 2); b.sphere((cx + sx * 0.8, 1.2, s * 0.49), 0.055, GOLD, 6, 9)
        with b.push((cx + 0.12, 0.5, s * 0.64), axis=(1, 0, 0), deg=90): wheel(b, 0.5, 0.11, 10, wood)
        b.sweep([V(cx - 0.6, 0.62, s * 0.36), V(cx - 0.63, 0.3, s * 0.37), V(cx - 0.68, 0.0, s * 0.38)], [0.05, 0.04, 0.05], [0.05, 0.04, 0.05], dk, 7)
    for sx in (-1, 1): b.round_box((cx + sx * 0.8, 0.86, 0), (0.05, 0.36, 0.9), 0.02, wood, 2)
    b.cyl((cx + 0.12, 0.5, -0.66), (cx + 0.12, 0.5, 0.66), 0.035, 0.035, IRON, 8); b.cyl((-1.38, 0.68, -0.5), (-1.38, 0.68, 0.5), 0.035, 0.035, li, 8)
    sack(b, (cx - 0.42, 0.69, 0.1), 0.95, hexc('#d8c39a'), 1); sack(b, (cx - 0.1, 0.69, -0.2), 0.85, hexc('#cdb588'), 4)
    for (x, z, s, c) in ((0.35, 0.16, 1.05, '#f08a2a'), (0.72, -0.18, 0.95, '#e8772a'), (0.72, 0.26, 0.7, '#f2dcae'), (0.36, -0.26, 0.72, '#f0983a'), (0.55, 0.02, 0.7, '#e8772a')): pumpkin(b, (cx + x - 0.1, 0.69 + (0.24 if (x, z) == (0.55, 0.02) else 0), z), s, hexc(c))
    b.sweep([V(cx + 0.8, 1.14, -0.5), V(cx + 0.95, 1.3, -0.55), V(cx + 1.02, 1.2, -0.56)], [0.012] * 3, [0.012] * 3, IRON, 5); lantern(b, V(cx + 1.02, 1.36, -0.56))

# ------------------------------------------------------------------ the market stall
def crate(b, c, w, d, h, wood, tilt=0.0):
    b.stack.append(b.xf @ Matrix.Translation(c) @ Matrix.Rotation(tilt, 4, 'X'))
    b.box((0, 0.015, 0), (w - 0.02, 0.03, d - 0.02), dark(wood, 0.2))
    for k in range(2):
        y = 0.045 + k * h * 0.5
        for s in (-1, 1): b.box((0, y + 0.02, s * (d / 2 - 0.012)), (w, h * 0.42, 0.022), shade(wood, 0.06 * k)); b.box((s * (w / 2 - 0.012), y + 0.02, 0), (0.022, h * 0.42, d), shade(wood, -0.05 + 0.05 * k))
    for sx in (-1, 1):
        for sz in (-1, 1): b.box((sx * (w / 2 - 0.035), h * 0.52, sz * (d / 2 - 0.035)), (0.05, h * 1.02, 0.05), dark(wood, 0.15))
    b.stack.pop()
def apple(b, p, r, col, seed):
    M = 9; prof = [(0.0, -0.78), (0.5, -0.92), (0.92, -0.3), (1.0, 0.2), (0.7, 0.78), (0.28, 0.82), (0.0, 0.58)]
    grid(b, [[Vector(p) + (D(math.tau * j / M + seed) * x + Y * y) * r for j in range(M)] for x, y in prof], lambda i, j: mix(col, hexc('#f2c14e'), 0.35 * H(seed, j) * (i > 2)), True); b.cyl(Vector(p) + Y * r * 0.55, Vector(p) + V(r * 0.25, r * 1.25, 0), r * 0.09, r * 0.07, hexc('#5c4326'), 4)
def cabbage(b, p, r, col, seed):
    b.lump(tuple(Vector(p)), (r * 0.72, r * 0.68, r * 0.72), light(col, 0.25), seed, 1, 0.06)
    for k in range(9):
        a = k * 2.4 + seed; o = D(a); up = 0.35 + 0.5 * (k / 9); s = o.cross(Y); q = Vector(p) + o * r * 0.55 - Y * r * 0.3; m = q + o * r * 0.42 + Y * r * up * 0.8; t = q + o * r * (0.25 - 0.3 * k / 9 + 0.3) + Y * r * up * 1.55; w = r * 0.62
        g = [[q - s * w * 0.3, q, q + s * w * 0.3], [m - s * w * 0.9, m + o * r * 0.1, m + s * w * 0.9], [t - s * w * 0.55 + Y * 0.02, t, t + s * w * 0.55 - Y * 0.01]]; grid(b, g, lambda i, j, k=k: shade(col, 0.07 * (i - 0.5) + 0.02 * (k % 3)))
def stall(b, c1=hexc('#d9553f'), c2=WHITE, wood=WD):
    dk = dark(wood, 0.25); li = light(wood, 0.12); hw = 1.32
    # counter: a boarded front hung with a skirt of cloth, a thick top
    b.round_box((0, 0.93, -0.2), (2.74, 0.075, 0.84), 0.03, li, 2); b.box((0, 0.5, 0.1), (2.5, 0.05, 0.4), dk)
    for sx in (-1, 1):
        for z in (-0.52, 0.12): turned(b, (sx * 1.2, 0, z), 0.9, 0.06, wood, 9)
    M = 44; hem = lambda i: 0.3 + 0.03 * math.cos(i * math.tau / 5.5); g = [[V((i / M * 2 - 1) * 1.33, y0 if y0 > 0.5 else hem(i), -0.6 - f * (0.5 + 0.5 * math.sin(i * math.tau / 4))) for i in range(M + 1)] for y0, f in ((0.9, 0.0), (0.7, 0.03), (0.0, 0.07))]
    grid(b, g, lambda i, j: shade(c1 if (j // 4) % 2 == 0 else c2, -0.07 * (j % 4 in (1, 2))))
    valance(b, (-1.36, 0.9, -0.63), (1.36, 0.9, -0.63), (0, 0, -1), 0.13, 0.17, GOLD, light(GOLD, 0.15))
    # four posts; the canopy sags between its ridge and its eaves, striped, scalloped
    for sx in (-1, 1):
        turned(b, (sx * hw, 0, -0.62), 2.12, 0.07, dk, 9); turned(b, (sx * hw, 0, 0.6), 2.12, 0.07, dk, 9)
        for z, s in ((-0.62, 1), (0.6, -1)): arch(b, (sx * hw, 1.55, z), (0, 0, s), 0.42, 0.5, 0.05, 0.06, dk)
        arch(b, (sx * hw, 1.55, -0.62), (-sx, 0, 0), 0.4, 0.5, 0.05, 0.06, dk)
    for z in (-0.62, 0.6): b.round_box((0, 2.1, z), (2.9, 0.08, 0.08), 0.02, dk, 2)
    n = 10; ridge = 2.78
    for s in (-1, 1):
        for i in range(n):
            x0, x1 = (i / n * 2 - 1) * 1.52, ((i + 1) / n * 2 - 1) * 1.52; c = c1 if i % 2 == 0 else c2
            for k in range(6):
                f = lambda t: V(0, ridge - (ridge - 2.08) * (t ** 0.82) - 0.05 * math.sin(math.pi * t), s * 0.86 * t); w = lambda t, x: V(x, 0, 0) - Y * 0.035 * math.sin(math.pi * t)
                a, e = f(k / 6), f((k + 1) / 6); m = 0.022 * math.sin(math.pi * (k + 0.5) / 6)
                for o, q in ((0, c), (-0.018, dark(c, 0.25))): xm = (x0 + x1) / 2; b.quad(a + X * x0 + Y * o, a + X * xm + Y * (o + 0.02), e + X * xm + Y * (o + 0.02), e + X * x0 + Y * o, q); b.quad(a + X * xm + Y * (o + 0.02), a + X * x1 + Y * o, e + X * x1 + Y * o, e + X * xm + Y * (o + 0.02), q)
        valance(b, (-1.52, 2.1, s * 0.865), (1.52, 2.1, s * 0.865), (0, 0, s), 0.2, 0.304, c1, c2)
    b.sweep([V(-1.62, ridge + 0.01, 0), V(1.62, ridge + 0.01, 0)], [0.035] * 2, [0.035] * 2, dk, 8)
    for sx in (-1, 1):
        b.lathe((sx * 1.6, ridge, 0), [(0.04, -0.05), (0.075, 0.02), (0.04, 0.09), (0.025, 0.15), (0.045, 0.2), (0, 0.3)], GOLD, 9)
        pn = [V(sx * 1.5, 2.1, -0.8), V(sx * 1.5, 2.7, 0)]
        for k in range(7): u = k / 6; valance(b, V(sx * 1.52, 0, 0), V(sx * 1.52, 0, 0.001), (sx, 0, 0), 0.0, 1, c1, c1) if False else None
        b._emit([V(sx * 1.515, 2.1, -0.84), V(sx * 1.515, 2.1, 0.84), V(sx * 1.515, 2.42, 0.4), V(sx * 1.515, ridge - 0.02, 0), V(sx * 1.515, 2.42, -0.4)], [(0, 1, 2, 3, 4)], c2, False)
    # what it sells: crates tipped to the street, heaped; strings of onions, a ham, a lantern from the beam
    for x, kind in ((-0.88, 0), (0.0, 1), (0.88, 2)):
        crate(b, (x, 0.99, -0.2), 0.74, 0.56, 0.17, li, 0.22); b.stack.append(b.xf @ Matrix.Translation((x, 0.99, -0.2)) @ Matrix.Rotation(0.22, 4, 'X'))
        if kind == 0:
            for i in range(6):
                for k in range(4): apple(b, ((i - 2.5) * 0.115 + 0.02 * (k % 2), 0.17 + 0.03 * H(i, k), (k - 1.5) * 0.12), 0.064, hexc('#d8402f'), i * 7 + k)
            for i in range(4):
                for k in range(2): apple(b, ((i - 1.5) * 0.12, 0.26, (k - 0.5) * 0.13), 0.064, hexc('#d8402f'), i * 5 + k + 60)
        elif kind == 1:
            for i in range(3):
                for k in range(2): cabbage(b, ((i - 1) * 0.225, 0.2, (k - 0.5) * 0.24), 0.125, hexc('#7fb04a'), i * 3 + k)
        else:
            for i in range(9): a = (i - 4) * 0.075; b.sweep([V(a, 0.15 + 0.03 * (i % 2), -0.2), V(a, 0.19 + 0.03 * (i % 2), -0.05), V(a, 0.19 + 0.03 * (i % 2), 0.12)], [0.008, 0.026, 0.036], [0.008, 0.026, 0.036], hexc('#f0852f'), 7); [b.sweep([V(a, 0.19, 0.12), V(a + 0.03 * q, 0.25, 0.2), V(a + 0.06 * q, 0.24, 0.29)], [0.008, 0.02, 0.003], [0.004, 0.006, 0.002], shade(LEAF, 0.05 * q), 4) for q in (-1, 0, 1)]
        b.stack.pop()
    for sx, x in ((-1, -0.95), (1, 0.55)):
        p = V(x, 2.06, -0.62); b.cyl(p, p - Y * 0.62, 0.01, 0.01, hexc('#b08a5a'), 4)
        for k in range(9): a = k * 2.3; b.lump(tuple(p - Y * (0.16 + k * 0.055) + D(a) * 0.05), (0.048, 0.052, 0.048), (hexc('#d99a4a'), hexc('#c77f3a'), hexc('#e8dcc0'))[k % 3], k, 1, 0.04)
        for k in range(3): b.sweep([p - Y * 0.14, p - Y * 0.05 + D(k * 2.1) * 0.04, p + Y * 0.0 + D(k * 2.1) * 0.07], [0.01, 0.012, 0.002], [0.006, 0.006, 0.002], hexc('#b9a05a'), 4)
    lantern(b, V(-0.1, 2.06, -0.62)); b.cyl((1.0, 2.06, -0.62), (1.0, 1.86, -0.62), 0.008, 0.008, hexc('#b08a5a'), 4); b.lathe((1.0, 1.5, -0.62), [(0, 0), (0.09, 0.03), (0.12, 0.1), (0.1, 0.2), (0.045, 0.3), (0.03, 0.36), (0.04, 0.38), (0, 0.39)], hexc('#b5503c'), 12, )

# ------------------------------------------------------------------ the well
def ring_stones(b, r, y0, y1, k, d, seed, cols=Greys, moss=0.35):
    for i in range(k):
        a0, a1 = math.tau * (i + 0.5 * (seed % 2)) / k + 0.02, math.tau * (i + 1 + 0.5 * (seed % 2)) / k - 0.02; c = shade(cols[int(H(seed, i) * 5) % 5], (H(seed + 1, i) - 0.5) * 0.14); c = mix(c, MossD, 0.45) if H(seed + 2, i) < moss else c; o = r + 0.03 * H(seed + 3, i); ch = 0.035; g = []
        for a, i_ in ((a0, 1), (a0 + 0.06, 0), (a1 - 0.06, 0), (a1, 1)):
            q = o - ch * i_; g.append([D(a) * (r - d) + Y * y0, D(a) * (q - ch) + Y * y0, D(a) * q + Y * (y0 + ch), D(a) * q + Y * (y1 - ch), D(a) * (q - ch) + Y * y1, D(a) * (r - d) + Y * y1])
        grid(b, g, c)
def flower(b, p, h, col, seed=0, r=0.06):
    p = Vector(p); t = p + V(0.04 * math.sin(seed), h, 0.04 * math.cos(seed * 2)); b.sweep([p, p.lerp(t, 0.5) + V(0.01, 0, 0.01), t], [0.008, 0.007, 0.006], [0.008, 0.007, 0.006], LEAFD, 4); rosette(b, t, (1, 0, 0), V(0.2 * math.sin(seed * 3), 1, -0.5).normalized(), r, col, hexc('#f2c14e'), 6)
    for s in (-1, 1): o = D(seed + s * 1.4); b.sweep([p + Y * h * 0.1, p + Y * h * 0.45 + o * 0.05, p + Y * h * 0.5 + o * 0.12], [0.006, 0.022, 0.002], [0.004, 0.005, 0.002], shade(LEAF, 0.05 * s), 4)
def well(b, roof=hexc('#d9553f')):
    b.lathe((0, 0, 0), [(0, 0.05), (0.84, 0.05), (0.88, 0.02), (0.88, 0)], dark(STONE, 0.25), 20)
    for k in range(13): a0, a1 = math.tau * k / 13 + 0.02, math.tau * (k + 1) / 13 - 0.02; r1 = 0.85 + 0.06 * H(4, k); b._emit([D(a0) * 0.6 + Y * 0.075, D(a1) * 0.6 + Y * 0.075, D(a1) * r1 + Y * 0.06, D(a0) * r1 + Y * 0.06], [(0, 1, 2, 3)], shade(STONE, (H(6, k) - 0.5) * 0.2), False)
    for r in range(3): ring_stones(b, 0.66 - 0.015 * r, 0.05 + r * 0.19, 0.24 + r * 0.19, 11, 0.24, 11 + r)
    ring_stones(b, 0.7, 0.63, 0.75, 9, 0.32, 20, [light(STONE, 0.2)] * 5, 0.15); b.lathe((0, 0, 0), [(0.39, 0.72), (0.39, 0.3)], hexc('#4a4640'), 18); b.lathe((0, 0, 0), [(0, 0.36), (0.4, 0.36)], hexc('#3b97b3'), 18)
    for sx in (-1, 1):
        b.round_box((sx * 0.57, 1.32, 0), (0.15, 1.2, 0.15), 0.04, WK, 2); b.round_box((sx * 0.57, 0.82, 0), (0.22, 0.16, 0.22), 0.04, dark(WK, 0.2), 2)
        for sz in (-1, 1): arch(b, (sx * 0.57, 1.42, sz * 0.06), (0, 0, sz), 0.42, 0.42, 0.07, 0.07, WD)
        b.round_box((sx * 0.57, 1.88, 0), (0.12, 0.1, 1.16), 0.03, WK, 2)
        for k in range(3): plate_x = sx * 0.6
        b._emit([V(sx * 0.57, 1.9, -0.52), V(sx * 0.57, 1.9, 0.52), V(sx * 0.57, 2.16, 0.24), V(sx * 0.57, 2.5, 0)] + [V(sx * 0.57, 2.16, -0.24)], [(0, 1, 2, 3, 4)], WL, False)
        rosette(b, (sx * 0.6, 2.1, 0), (0, 0, 1), (sx, 0, 0), 0.1, WHITE); horns(b, V(sx * 0.98, 2.68, 0), 0.24, WK) if False else None
    b.stack.append(b.xf @ Matrix.Rotation(math.pi / 2, 4, 'Y')); swept(b, 0.72, 1.86, 0.78, -0.94, 0.94, 'rooftiles', roof, 5, 0.4, WL, 0.05)
    for s in (-1, 1): b.lathe((0, 2.68, s * 0.98), [(0.03, -0.1), (0.06, 0.0), (0.035, 0.07), (0.05, 0.12), (0, 0.26)], GOLD, 9)
    b.stack.pop()
    b.cyl((-0.68, 1.44, 0), (0.7, 1.44, 0), 0.045, 0.045, WK, 8); b.lathe((0, 0, 0), [(0, 0)] * 2, WD, 3)
    with b.push((0, 1.44, 0), axis=(0, 0, 1), deg=-90): b.lathe((0, 0, 0), [(0.06, -0.3), (0.15, -0.3), (0.15, -0.26), (0.09, -0.25), (0.09, 0.25), (0.15, 0.26), (0.15, 0.3), (0.06, 0.3)], WD, 12)
    for k in range(9): b.sweep([V(-0.2 + k * 0.05, 1.44, 0) + V(0.0, math.sin(a) * 0.105, math.cos(a) * 0.105) for a in [math.tau * q / 10 for q in range(11)]], [0.022] * 11, [0.022] * 11, shade(hexc('#c39a62'), 0.08 * (k % 2)), 4)
    b.sweep([V(0.7, 1.44, 0), V(0.76, 1.44, 0), V(0.78, 1.36, -0.05), V(0.78, 1.24, -0.13), V(0.82, 1.22, -0.14), V(0.96, 1.22, -0.14)], [0.022] * 6, [0.022] * 6, IRON, 7); b.cyl((0.83, 1.22, -0.14), (0.99, 1.22, -0.14), 0.035, 0.035, WL, 8)
    b.cyl((0.02, 1.34, -0.1), (0.02, 1.12, -0.1), 0.016, 0.016, hexc('#c39a62'), 5); bucket(b, V(0.02, 0.8, -0.1), 0.15, 0.24)
    for k in range(7): a = 2.2 + k * 0.42 + 0.2 * H(8, k); flower(b, D(a) * (0.93 + 0.1 * H(9, k)), 0.2 + 0.14 * H(10, k), (hexc('#f2f0ea'), hexc('#e86a8a'), hexc('#f2c14e'), hexc('#7d8fe0'))[k % 4], k)
def bucket(b, p, r, h, wood=WD, water=True):
    M = 10
    for j in range(M): a0, a1 = math.tau * j / M + 0.02, math.tau * (j + 1) / M - 0.02; c = shade(wood, (H(3, j) - 0.5) * 0.2); g = [[p + D(a) * q + Y * y for a in (a0, a1)] for q, y in ((r * .78, 0), (r, h), (r * .88, h), (r * .8, h * .5))]; grid(b, g, c)
    b.lathe(tuple(p), [(0, 0.01), (r * .78, 0.0)], dark(wood, 0.3), 10); b.lathe(tuple(p), [(0, h * .82), (r * .92, h * .82)], hexc('#5cc0cf'), 12)
    for y in (0.2, 0.72): q = r * (.78 + .22 * y); b.lathe(tuple(p + Y * h * y), [(q, -.02), (q + .012, -.018), (q + .012, .018), (q, .02)], IRON, 14)
    b.sweep([p + V(-r, h * .95, 0), p + V(-r * .8, h * 1.35, 0), p + V(0, h * 1.6, 0), p + V(r * .8, h * 1.35, 0), p + V(r, h * .95, 0)], [0.011] * 5, [0.011] * 5, IRON, 5)

# ------------------------------------------------------------------ the lamp post
def lamp(b, iron=IRON):
    for y, w, h, c in ((0.07, 0.62, 0.14, dark(STONE, 0.1)), (0.21, 0.46, 0.16, STONE)): b.lathe((0, y - h / 2, 0), [(w * .5, 0), (w * .54, 0.02), (w * .54, h - .03), (w * .5, h), (0, h)], c, 8)
    b.lathe((0, 0, 0), [(.17, .28), (.17, .33), (.12, .37), (.15, .44), (.13, .52), (.075, .62), (.07, .7), (.105, .74), (.105, .78), (.065, .82), (.06, 1.0), (.045, 1.88), (.075, 1.92), (.075, 1.97), (.04, 2.02), (.04, 2.12)], iron, 12, )
    for k in range(6): a = math.tau * k / 6; b.sweep([D(a) * .1 + Y * .62, D(a) * .15 + Y * .5, D(a) * .21 + Y * .36, D(a) * .24 + Y * .3], [.014, .018, .018, .012], [.014, .018, .018, .012], light(iron, .1), 5)
    b.lathe((0, .74, 0), [(.1, 0), (.12, .01), (.12, .04), (.1, .05)], GOLD, 12)
    # two scrolled arms, a basket of flowers from each
    for s in (-1, 1):
        pipe(b, [(0, 1.42, 0), (s * .12, 1.62, 0), (s * .3, 1.74, 0), (s * .47, 1.7, 0), (s * .5, 1.6, 0)], .018, iron, 12, 6); scroll(b, V(s * .17, 1.72, 0), X * s, Y, .085, .015, 3.4, -1.3, .013, iron); scroll(b, V(s * .12, 1.5, 0), X * s, Y, .05, .01, 1.6, 1.2, .01, iron)
        c = V(s * .5, 1.3, 0); b.lathe(tuple(c), [(0, -.1), (.08, -.07), (.13, .0), (.14, .05)], hexc('#8a6238'), 10)
        for k in range(3): b.cyl(c + D(k * 2.1) * .13 + Y * .04, c + Y * .3, .005, .005, iron, 4)
        for k in range(16): a = k * 2.4; r = .04 + .12 * (k / 16) ** .5; q = c + D(a) * r * 1.1 + Y * (.12 - .1 * (k / 16)); b.lump(tuple(q), (.05, .042, .05), (LEAF, LEAFD)[k % 2], k, 0, .1); rosette(b, q + D(a) * .03 + Y * .03, (1, 0, 0), (D(a) * .6 + Y).normalized(), .036, (hexc('#e86a8a'), WHITE, hexc('#c94a6a'))[k % 3], hexc('#f2c14e'), 5) if k % 3 != 1 else None
        for k in range(4): a = k * 1.6 + s; b.sweep([c + D(a) * .13 + Y * .05, c + D(a) * .19 - Y * .06, c + D(a) * .18 - Y * .2], [.02, .022, .004], [.008, .009, .003], LEAF, 5)
    # the lantern: six glass sides that widen upward under a crown
    q = V(0, 2.12, 0); b.lathe(tuple(q), [(.05, 0), (.13, .02), (.14, .05), (.11, .06)], iron, 6); b.lathe(tuple(q), [(.105, .06), (.17, .4)], P.Glass, 6)
    for k in range(6): d = D(math.tau * k / 6); b.beam(q + d * .108 + Y * .05, q + d * .175 + Y * .41, .018, .018, iron)
    b.lathe(tuple(q), [(.17, .4), (.23, .4), (.235, .43), (.16, .5), (.1, .6), (.075, .62), (.08, .66), (.03, .7), (.045, .75), (0, .86)], iron, 6)
    for k in range(6): d = D(math.tau * k / 6); b.sweep([q + d * .215 + Y * .42, q + d * .26 + Y * .45, q + d * .25 + Y * .5], [.014, .012, .005], [.014, .012, .005], GOLD, 5)

# ------------------------------------------------------------------ the oven and the hearth
def loaf(b, p, yaw, s=1.0, long_=False):
    b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Rotation(yaw, 4, 'Y')); L = 0.2 if long_ else 0.15; c = hexc('#d08a3e'); n = 9; g = []
    for i in range(n):
        t = i / (n - 1) * 2 - 1; r = max(0.0, 1 - abs(t) ** 3) ** 0.5; row = []
        for j in range(8): a = math.pi * j / 7; cut = 0.88 if i % 2 and 1 < j < 6 and 0 < i < n - 1 else 1.0; row.append(V(t * L, math.sin(a) * 0.1 * r * cut, math.cos(a) * 0.085 * r) * s)
        g.append(row)
    grid(b, g, lambda i, j: mix(c, hexc('#f0cf8e'), 0.6 if (i % 2 == 0) and 2 <= j <= 4 else 0) if 0 < j < 6 else dark(c, 0.12)); b.stack.pop()
def arch_stones(b, r, d, n, y0, z0, z1, seed, cols=Greys, sx=1.0, key=1.15):
    """Voussoirs round an opening: from the springing at y0 over the top, the key stone proud of them."""
    for k in range(n):
        a0, a1 = math.pi * k / n + 0.012, math.pi * (k + 1) / n - 0.012; kk = key if k == n // 2 else 1; c = shade(cols[int(H(seed, k) * 5) % 5], 0.08 * H(seed + 1, k)); f = lambda a, q, z: V(math.cos(a) * q * sx, y0 + math.sin(a) * q, z); zz = z0 - 0.02 * H(seed + 2, k) - (0.02 if kk > 1 else 0); r1 = (r + d) * (1 + (kk - 1) * 0.5)
        A, B_ = [f(a0, r, zz), f(a1, r, zz), f(a1, r1, zz), f(a0, r1, zz)], [f(a0, r, z1), f(a1, r, z1), f(a1, r1, z1), f(a0, r1, z1)]; b._emit(A, [(0, 1, 2, 3)], c, False)
        for i in range(4): b.quad(A[i], A[(i + 1) % 4], B_[(i + 1) % 4], B_[i], dark(c, 0.1))
def logs(b, spots, z0, z1, r=0.085):
    for k, (x, y) in enumerate(spots):
        q = r * (0.85 + 0.3 * H(2, k)); c = shade(hexc('#7a5236'), (H(3, k) - 0.5) * 0.2); b.cyl((x, y, z0 - 0.03 * H(5, k)), (x, y, z1), q, q, c, 9); b.cyl((x, y, z0 - 0.03 * H(5, k)), (x, y, z0 - 0.034 - 0.03 * H(5, k)), q * 0.86, q * 0.84, WL, 9); b.cyl((x, y, z0 - 0.03 * H(5, k)), (x, y, z0 - 0.037 - 0.03 * H(5, k)), q * 0.4, q * 0.38, dark(WL, 0.2), 7)
def oven(b, clay=hexc('#d98a5a')):
    at = lambda n_, z, half: (lambda s: (V(s - half, 0, z), X, -Z)) if n_ == 0 else None
    b.box((0, 0.4, 0.02), (2.2, 0.8, 1.1), hexc('#6d675f')); rows = [0, 0.26, 0.5, 0.74]
    stone_run(b, lambda s: (V(-1.13 + s, 0, -0.55), X, -Z), 0, 0.6, rows, 3, 0.05); stone_run(b, lambda s: (V(0.53 + s, 0, -0.55), X, -Z), 0, 0.6, rows, 4, 0.05); stone_run(b, lambda s: (V(-1.12, 0, 0.55 - s), -Z, -X), 0, 1.1, rows, 5, 0.05); stone_run(b, lambda s: (V(1.12, 0, -0.55 + s), Z, X), 0, 1.1, rows, 6, 0.05)
    b.box((0, 0.3, -0.52), (1.06, 0.6, 0.07), hexc('#2a1d18')); arch_stones(b, 0.42, 0.15, 7, 0.24, -0.61, -0.4, 7, sx=1.12); logs(b, [(-0.32, 0.1), (-0.12, 0.09), (0.1, 0.1), (0.3, 0.1), (-0.22, 0.26), (0.0, 0.26), (0.21, 0.26), (-0.1, 0.42), (0.11, 0.42)], -0.55, -0.35)
    for k in range(6): b.round_box((-0.96 + k * 0.384, 0.8, 0), (0.376, 0.1, 1.26), 0.03, shade(STONE, 0.12 + (H(9, k) - 0.5) * 0.12), 1)
    # the dome: limewashed clay, brick where it wore off, an arch of bricks round its mouth
    b.blob((0, 0.85, 0.08), lambda d: 1.0, clay, 8, 12) if False else None; M, N = 22, 9; g = []
    for i in range(N + 1):
        el = math.pi / 2 * i / N; row = []
        for j in range(M): a = math.tau * j / M; k = 1 + 0.02 * math.sin(j * 1.9 + i); row.append(V(math.cos(a) * math.cos(el) ** 0.8 * 0.92 * k, 0.85 + math.sin(el) * 0.78 * k, 0.09 + math.sin(a) * math.cos(el) ** 0.8 * 0.54 * k))
        g.append(row)
    grid(b, g, lambda i, j: shade(clay, 0.1 * (vnoise2(i * 0.5, j * 0.35, 3) - 0.5)), True)
    b.box((0, 1.02, -0.36), (0.66, 0.36, 0.3), hexc('#2a1d18')) ; arch_stones(b, 0.3, 0.13, 9, 0.98, -0.57, -0.2, 12, BrickC, key=1.25)
    for sx in (-1, 1):
        for k in range(2): b.round_box((sx * 0.365, 0.885 + k * 0.07, -0.38), (0.13, 0.062, 0.36), 0.012, BrickC[k + 1], 1)
    b.lathe((0, 0.86, -0.51), [(0, 0.0), (0.28, 0.0)], hexc('#ff8a2a'), 12)
    for k in range(5): x = (k - 2) * 0.1; b.sweep([V(x, 0.87, -0.5), V(x + 0.02, 0.95 + 0.05 * (k % 2), -0.5), V(x - 0.01, 1.03 + 0.1 * (k % 2), -0.5)], [0.05, 0.04, 0.003], [0.03, 0.025, 0.003], (hexc('#ff8a2a'), hexc('#ffd75e'))[k % 2], 6)
    for (x, y, z, r) in ((-0.55, 1.25, -0.28, 0.13), (0.62, 1.2, -0.25, 0.1)):
        for k in range(5): b.round_box((x + (k % 2) * 0.13 - 0.06, y + (k // 2) * 0.06 - 0.06, z - 0.02 - 0.03 * (k // 2 == 1)), (0.12, 0.052, 0.05), 0.01, BrickC[k % 4], 1)
    for r in range(5): ring = 0.17 - 0.012 * r; [b.stack.append(b.xf @ Matrix.Translation((0.34, 1.5 + r * 0.11, 0.24)) @ Matrix.Rotation(r * 0.4, 4, 'Y')), [b.round_box((sx * ring * 0.55 * (r % 2 == k % 2), 0, sz * ring * 0.55 * (r % 2 != k % 2)), (0.16, 0.1, 0.16), 0.015, BrickC[(r + k) % 4], 1) for k, (sx, sz) in enumerate(((-1, -1), (1, 1), (1, 1), (-1, -1)))], b.stack.pop()]
    b.lathe((0.34, 2.03, 0.24), [(0.1, 0), (0.15, 0.02), (0.13, 0.06), (0.1, 0.24), (0.13, 0.28), (0.1, 0.29)], hexc('#c96f45'), 10)
    loaf(b, (-0.84, 0.86, -0.4), 0.3); loaf(b, (-0.86, 0.86, -0.18), -0.2); loaf(b, (-0.84, 0.95, -0.3), 0.1); loaf(b, (0.86, 0.86, -0.36), 1.2, 1, True); loaf(b, (0.72, 0.86, -0.42), 1.0, 1, True)
    b.beam((1.2, 0.0, -0.5), (1.12, 1.8, -0.1), 0.04, 0.04, WL); b.round_box((1.105, 1.95, -0.06), (0.28, 0.4, 0.03), 0.1, WL, 2)
def hearth(b):
    zb = 0.61; fz = zb - 0.66; soot = hexc('#2a1d18')
    b.box((0, 0.6, zb - 0.02), (1.3, 1.2, 0.04), soot); rows = [0.12, 0.36, 0.58, 0.8, 1.02, 1.24]
    for sx in (-1, 1): b.box((sx * 0.84, 0.66, zb - 0.33), (0.5, 1.08, 0.62), hexc('#6d675f')); stone_run(b, lambda s, sx=sx: (V(sx * 0.84 - 0.27 + s, 0, fz + 0.01), X, -Z), 0, 0.54, rows, 30 + sx, 0.05); stone_run(b, lambda s, sx=sx: (V(sx * 1.09, 0, (zb if sx < 0 else fz) + s * (-1 if sx < 0 else 1)), -Z if sx < 0 else Z, X * sx), 0, 0.64, rows, 34 + sx, 0.04)
    arch_stones(b, 0.58, 0.24, 9, 0.62, fz - 0.045, zb, 41, key=1.2); b.box((0, 1.34, zb - 0.3), (2.1, 0.2, 0.58), hexc('#6d675f'))
    # its stone breast draws in over the mantel
    g = [[V(x * w, y, z) for x, z in ((-1, zb), (-1, z0), (1, z0), (1, zb))] for w, y, z0 in ((1.0, 1.62, fz + 0.1), (0.8, 1.95, fz + 0.2), (0.64, 2.3, fz + 0.26), (0.6, 2.7, fz + 0.28))]; grid(b, g, lambda i, j: hexc('#efe3cc'))
    for sx in (-1, 1): quoins(b, V(sx * 0.6, 0, fz + 0.28), sx, -1, 2.3, 2.68, 5 + sx)
    # mantel: a beam on carved brackets
    b.round_box((0, 1.52, fz + 0.12), (2.5, 0.17, 0.5), 0.05, WD, 2); b.round_box((0, 1.625, fz + 0.1), (2.6, 0.05, 0.56), 0.02, light(WD, 0.1), 2)
    for sx in (-1, 1): b.sweep([V(sx * 0.95, 1.12, fz - 0.02), V(sx * 0.95, 1.2, fz - 0.08), V(sx * 0.95, 1.34, fz - 0.09), V(sx * 0.95, 1.46, fz - 0.17)], [0.08] * 4, [0.03, 0.05, 0.05, 0.06], WD, 8, 3); scroll(b, V(sx * 0.95 - 0.085, 1.3, fz - 0.07), -Z, Y, 0.06, 0.01, 0, 1.4, 0.012, light(WD, 0.15))
    for k in range(5): rosette(b, ((k - 2) * 0.36, 1.52, fz - 0.135), (1, 0, 0), (0, 0, -1), 0.06, hexc('#e9d3a6'))
    shield(b, V(0, 2.05, fz + 0.19), X, V(0, 0.3, -1).normalized(), 0.42, hexc('#3f74b0'))
    stone_run(b, lambda s: (V(-1.25 + s, 0, fz - 0.5), X, -Z), 0, 2.5, [0, 0.13], 50, 0.03); [b.round_box((-1.04 + k * 0.417, 0.075, fz - 0.05), (0.405, 0.13, 0.9), 0.03, shade(STONE, 0.05 + (H(52, k) - 0.5) * 0.15), 1) for k in range(6)]
    # the fire on its dogs, a pot on the crane, logs beside it, candles
    for s in (-1, 1): pipe(b, [(s * 0.3, 0.14, fz - 0.12), (s * 0.3, 0.3, fz - 0.1), (s * 0.3, 0.44, fz - 0.14)], 0.02, IRON, 6, 6); b.sphere((s * 0.3, 0.47, fz - 0.15), 0.04, GOLD, 6, 8); b.beam((s * 0.3, 0.24, fz - 0.1), (s * 0.3, 0.22, zb - 0.1), 0.03, 0.03, IRON)
    for k, (z, y) in enumerate(((fz + 0.1, 0.3), (fz + 0.26, 0.3), (fz + 0.18, 0.43))): b.cyl((-0.42, y, z), (0.42, y + 0.02, z + 0.04), 0.075, 0.07, shade(hexc('#5c3c28'), 0.1 * (k - 1)), 9)
    for k in range(9): x = (k - 4) * 0.085; h = (0.24, 0.42, 0.3)[k % 3] * (1.2 - abs(x)); b.sweep([V(x, 0.36, fz + 0.12), V(x + 0.03, 0.36 + h * 0.4, fz + 0.12), V(x - 0.02, 0.36 + h * 0.75, fz + 0.14), V(x + 0.01, 0.36 + h, fz + 0.14)], [0.05, 0.06, 0.035, 0.003], [0.04, 0.045, 0.03, 0.003], (hexc('#ff7a22'), hexc('#ffd75e'), hexc('#ff9a34'))[k % 3], 6)
    pipe(b, [(0.52, 0.5, zb - 0.1), (0.52, 1.1, zb - 0.15), (0.3, 1.12, fz + 0.3), (0.0, 1.1, fz + 0.15)], 0.018, IRON, 8, 6); b.cyl((0, 1.1, fz + 0.15), (0, 0.98, fz + 0.15), 0.01, 0.01, IRON, 5); b.lathe((0, 0.74, fz + 0.15), [(0, 0), (0.1, 0.01), (0.15, 0.07), (0.15, 0.13), (0.115, 0.19), (0.135, 0.205), (0.12, 0.2), (0.0, 0.18)], IRON, 12); pipe(b, [(-0.13, 0.94, fz + 0.15), (-0.08, 1.0, fz + 0.15), (0.08, 1.0, fz + 0.15), (0.13, 0.94, fz + 0.15)], 0.01, IRON, 6, 5)
    for x, h in ((-1.05, 0.2), (-0.93, 0.13), (1.02, 0.17)): b.lathe((x, 1.65, fz + 0.05), [(0.055, 0), (0.06, 0.015), (0.02, 0.03), (0.02, 0.05), (0.035, 0.06)], GOLD, 9); b.lathe((x, 1.71, fz + 0.05), [(0.024, 0), (0.026, h * 0.8), (0.02, h), (0, h)], WHITE, 8); b.lathe((x, 1.71 + h, fz + 0.05), [(0, 0), (0.016, 0.025), (0.0, 0.075)], hexc('#ffd75e'), 6)

# ------------------------------------------------------------------ the founder
def statue(b, st=hexc('#b9bfb4'), base=STONE):
    dk = dark(st, 0.14); li = light(st, 0.08)
    for y, r, h in ((0, 0.74, 0.12), (0.12, 0.64, 0.12), (0.24, 0.55, 0.1)): b.lathe((0, y, 0), [(r, 0), (r + 0.02, 0.02), (r + 0.02, h - 0.03), (r - 0.01, h), (0, h)], shade(base, -0.08 + y * 0.4), 8)
    b.lathe((0, 0, 0), [(0.5, 0.34), (0.47, 0.4), (0.43, 0.43), (0.42, 0.95), (0.46, 0.98), (0.52, 1.03), (0.52, 1.09), (0, 1.09)], shade(base, 0.06), 8)
    for k in range(8): a = math.tau * (k + 0.5) / 8; d = D(a); panel(b, d * 0.392 + Y * 0.69, d.cross(Y), d, 0.27, 0.4, shade(base, 0.14), shade(base, -0.06), 0.03, 0.02); rosette(b, d * 0.41 + Y * 0.7, d.cross(Y), d, 0.075, shade(base, 0.2), shade(base, 0.05), 6) if k != 6 else shield(b, d * 0.41 + Y * 0.69, d.cross(Y), d, 0.26, GOLD, GOLD)
    y = 1.09
    # a traveller in a tunic to her knees and tall boots, a cloak blown to one side behind her, a hood thrown back, a staff
    # in one hand, a lantern held high in the other
    M = 24; prof = [(0.275, 0.36, 0.0), (0.255, 0.42, 0.0), (0.21, 0.56, 0.01), (0.165, 0.68, 0.01), (0.185, 0.8, 0.02), (0.205, 0.89, 0.02), (0.17, 0.97, 0.03), (0.085, 1.03, 0.02)]; g = []
    for i, (r, h, z) in enumerate(prof):
        g.append([V(math.cos(math.tau * j / M) * r * (1 + 0.07 * math.cos(j * math.tau / 3) * max(0, 1 - i / 3)), y + h + (0.02 * math.cos(j * math.tau / 3) if i == 0 else 0), z + math.sin(math.tau * j / M) * r * 0.72 * (1 + 0.07 * math.cos(j * math.tau / 3) * max(0, 1 - i / 3))) for j in range(M)])
    grid(b, g, lambda i, j: shade(st, 0.04 if (j + 1) % 3 else -0.06), True); b.lathe((0, y + 0.37, 0), [(0, 0), (0.25, 0)], dark(st, 0.4), 16, )
    for s in (-1, 1):
        q = lambda x, h, z: V(s * x, y + h, z); b.sweep([q(.1, .44, .0), q(.105, .27, -.005), q(.11, .25, -.005)], [.085, .075, .07], [.085, .075, .07], st, 9); b.sweep([q(.11, .28, -.005), q(.11, .24, -.005), q(.112, .12, .0), q(.115, .04, .0)], [.095, .088, .07, .075], [.095, .088, .072, .08], dk, 9); b.sweep([q(.115, .045, .04), q(.12, .045, -.06), q(.125, .04, -.15)], [.07, .068, .045], [.045, .045, .035], dk, 9)
    K = 16; rows = [(0.0, 0.16, 0.98), (0.25, 0.235, 0.86), (0.5, 0.27, 0.62), (0.75, 0.32, 0.34), (1.0, 0.38, 0.05)]; g = []
    for t, r, h in rows:
        row = []
        for j in range(K + 1): a = lerp3(-0.2, math.pi + 0.2, j / K); f = 1 + 0.12 * t * math.cos(j * math.tau / 4); row.append(V(math.cos(a) * r * f + 0.1 * t * t, y + h + 0.03 * t * math.sin(j * 1.3), 0.03 + math.sin(a) * r * 0.85 * f + 0.05 * t))
        g.append(row)
    grid(b, g, lambda i, j: shade(dk, 0.1 if j % 4 < 2 else -0.04))
    b.lathe((0, y + 0.66, 0.01), [(0.172, -0.025), (0.182, -0.02), (0.182, 0.02), (0.172, 0.025)], dk, 20, 0.74); b.box((0, y + 0.66, -0.128), (0.07, 0.07, 0.025), li)
    # her head, a braid over one shoulder, the hood behind her neck
    c = V(0, y + 1.24, -0.02); R_, N = 10, 16; g = []
    for i in range(R_ + 1):
        t = math.pi * i / R_; row = []
        for j in range(N): a = math.tau * j / N; x, h, z = math.sin(t) * math.sin(a), math.cos(t), -math.sin(t) * math.cos(a); jaw = 1 - 0.2 * max(0, -h - 0.1); row.append(c + V(x * 0.175 * jaw, h * 0.2, z * 0.175 * (0.5 + 0.5 * jaw)))
        g.append(row)
    grid(b, g, st, True); b.sweep([c + V(0, 0.02, -0.165), c + V(0, -0.03, -0.198), c + V(0, -0.045, -0.17)], [0.012, 0.024, 0.014], [0.012, 0.02, 0.01], li, 6); b.sweep([c + V(-0.05, -0.09, -0.155), c + V(0, -0.103, -0.168), c + V(0.05, -0.09, -0.155)], [0.008, 0.012, 0.008], [0.006, 0.01, 0.006], dk, 5)
    for s in (-1, 1): b.sweep([c + V(s * 0.035, 0.0, -0.168), c + V(s * 0.068, 0.008, -0.163), c + V(s * 0.1, -0.004, -0.14)], [0.006, 0.014, 0.005], [0.005, 0.01, 0.004], dk, 5); b.sweep([c + V(s * 0.03, 0.045, -0.168), c + V(s * 0.07, 0.06, -0.162), c + V(s * 0.11, 0.043, -0.138)], [0.007] * 3, [0.007] * 3, dk, 5)
    for k in range(11): a = -0.1 + 3.34 * k / 10; o = V(math.cos(a), 0, math.sin(a)); b.sweep([c + V(0, 0.2, -0.06), c + o * 0.13 + V(0, 0.17, 0), c + o * 0.195 + V(0, 0.04, 0), c + o * 0.17 + V(0, -0.13, 0.02), c + o * 0.1 + V(0, -0.2, 0.05)], [0.03, 0.05, 0.055, 0.045, 0.02], [0.018, 0.028, 0.03, 0.028, 0.015], shade(dk, 0.09 * (k % 2)), 6)
    br = [c + V(0.12, -0.15, 0.05), c + V(0.17, -0.27, -0.04), c + V(0.17, -0.42, -0.13), c + V(0.14, -0.58, -0.165)]
    for k in range(7): u = k / 7 * 3; i = min(int(u), 2); q = br[i].lerp(br[i + 1], u - i); b.lump(tuple(q), (0.05 - 0.003 * k, 0.042, 0.042), shade(dk, 0.08 * (k % 2)), k, 1, 0.05)
    b.sweep([c + V(-0.2, -0.2, -0.05), c + V(-0.19, -0.19, 0.1), c + V(0, -0.2, 0.19), c + V(0.19, -0.19, 0.1), c + V(0.2, -0.2, -0.05)], [0.03, 0.06, 0.075, 0.06, 0.03], [0.03, 0.05, 0.06, 0.05, 0.03], li, 8)
    arm = lambda s, e, h: (b.sweep([V(*s), Vector(s).lerp(Vector(e), .5), V(*e), Vector(e).lerp(Vector(h), .5), V(*h)], [.075, .07, .062, .06, .075], [.075, .07, .062, .06, .075], st, 9), b.sphere(tuple(Vector(h) + (Vector(h) - Vector(e)).normalized() * .05), .048, li, 7, 9))
    arm((-0.19, y + 0.88, 0.02), (-0.34, y + 0.64, -0.06), (-0.36, y + 0.72, -0.26)); arm((0.19, y + 0.88, 0.02), (0.37, y + 0.95, -0.1), (0.42, y + 1.2, -0.2))
    b.sweep([V(-0.37, y, -0.3), V(-0.365, y + 0.6, -0.305), V(-0.37, y + 1.2, -0.29), V(-0.35, y + 1.36, -0.29), V(-0.29, y + 1.42, -0.29), V(-0.25, y + 1.36, -0.29), V(-0.29, y + 1.31, -0.29)], [.026, .022, .024, .022, .02, .017, .008], [.026, .022, .024, .022, .02, .017, .008], dk, 7)
    L = V(0.43, y + 1.29, -0.22); pipe(b, [tuple(L + V(-0.05, 0.02, 0)), tuple(L + V(0, 0.09, 0)), tuple(L + V(0.05, 0.02, 0))], 0.01, GOLD, 6, 5); q = L - Y * 0.24; b.lathe(tuple(q), [(0.02, 0.27), (0.03, 0.25), (0.085, 0.2), (0.09, 0.185), (0.07, 0.18)], GOLD, 8); b.lathe(tuple(q), [(0.062, 0.18), (0.068, 0.04)], P.Glass, 8); b.lathe(tuple(q), [(0.08, 0.04), (0.085, 0.02), (0.05, 0.0), (0, 0.0)], GOLD, 8)
    # her dog, sitting at her feet
    dg = V(0.3, y, -0.2); b.sweep([dg + V(0, 0.09, 0.1), dg + V(0, 0.18, 0.05), dg + V(0, 0.3, -0.02), dg + V(0, 0.38, -0.05)], [.08, .1, .085, .06], [.09, .1, .08, .06], st, 9); b.sphere(tuple(dg + V(0, 0.45, -0.08)), 0.075, st, 8, 10); b.sweep([dg + V(0, 0.44, -0.12), dg + V(0, 0.425, -0.19), dg + V(0, 0.42, -0.21)], [.045, .032, .02], [.038, .028, .018], li, 7)
    for s in (-1, 1): b.sweep([dg + V(s * .05, .5, -.06), dg + V(s * .085, .49, -.05), dg + V(s * .095, .4, -.06)], [.02, .035, .012], [.012, .016, .008], dk, 6); b.sweep([dg + V(s * .05, .25, -.07), dg + V(s * .05, .12, -.1), dg + V(s * .05, .02, -.13)], [.034, .028, .034], [.034, .028, .026], st, 7); b.sphere(tuple(dg + V(s * .07, .07, .06)), .07, st, 6, 8)
    for k in range(10): a = k * 0.63 + 0.2; flower(b, D(a) * (0.72 + 0.12 * H(9, k)), 0.16 + 0.12 * H(10, k), (WHITE, hexc('#e86a8a'), hexc('#f2c14e'), hexc('#7d8fe0'))[k % 4], k) if k % 5 else None

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('PropLook', (14, 14, 9), (0.55, 0.52, 0.45), 'Grass')
    SETS = {'home': ((bed, -1.7, 0), (wardrobe, 0.85, 0), (barrel, 2.2, 0.2)), 'village': ((cart, -2.6, 0), (well, 0, 0.3), (lamp, 1.7, 0)), 'stall': ((stall, 0, 0),), 'statue': ((statue, 0, 0),), 'hearth': ((hearth, -1.6, 0), (oven, 1.5, 0))}
    for fn, x, z in SETS[VIEW]:
        b = FB(); b.stack.append(b.xf @ Matrix.Translation((x, 0, z))); fn(b); b.stack.pop(); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    # (Blender: x, -z, y)
    at, frm, ln = {'home': ((0, 0, 0.85), (2.4, 6.6, 3.6), 42), 'village': ((-0.4, 0, 1.15), (1.6, 7.4, 3.0), 40), 'stall': ((0, 0, 1.35), (2.4, 5.2, 2.5), 40), 'statue': ((0, 0, 1.3), (1.4, 4.4, 2.3), 45), 'hearth': ((0, 0, 1.1), (0.6, 7.4, 2.9), 42)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
