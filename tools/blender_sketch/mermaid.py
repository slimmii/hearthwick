# The mermaid's tail and what goes with it (Scripts/Characters/CharacterParts.Mermaid.cs): a smooth tapering tail from the
# waist down in place of the legs (one loft, its rows bent by a chain of bones in the game), four styles of fins (flowing,
# veil, dolphin, reef), four patterns (plain, fade, bands, koi), the tops (shells, scales, kelp) and the headpieces
# (coral crown, pearls, starfish). Rig units, y = 0 at the hips, the front along -Z.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/mermaid.py').read()). It builds its own scene ("Mermaid"), on sand.
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

def lerp(a, b, t): return a + (b - a) * t
def clamp(v, a=0.0, b=1.0): return max(a, min(b, v))
def smooth(t): t = clamp(t); return t * t * (3 - 2 * t)
def spow(v, e): return math.copysign(abs(v) ** e, v)
def bez(p0, p1, p2, p3, t): s = 1 - t; return p0 * s ** 3 + p1 * 3 * s * s * t + p2 * 3 * s * t * t + p3 * t ** 3

def grid(b, g, col, wrap=False):
    """MeshBuilder.Grid: g[row][col] points, col(i, j) their colours."""
    R = len(g); C = len(g[0]); verts = []; cols = []; faces = []
    for i in range(R):
        for j in range(C): verts.append(Vector(g[i][j])); cols.append(col(i, j))
    for i in range(R - 1):
        for j in range(C if wrap else C - 1):
            j1 = (j + 1) % C; faces.append((i * C + j, i * C + j1, (i + 1) * C + j1, (i + 1) * C + j))
    b._emit(verts, faces, cols, False)

# ------------------------------------------------------------------ the body it joins (TorsoShape.Body)
W, D = 0.17, 0.125
Torso = [(-0.085, W * .30, D * .36), (-0.07, W * .74, D * .78), (-0.035, W * .93, D * .95), (0.03, W * .95, D * .97), (0.12, W * .9, D * .93), (0.24, W * .95, D), (0.33, W * .96, D * .97), (0.385, W * .88, D * .86), (0.416, W * .62, D * .64), (0.434, W * .36, D * .42), (0.445, .058, .056)]
# the tail's half widths down its length (TailShape): a little hip, then a long even taper to the fluke's root
Tail = [(0.085, 0.160, 0.123), (0.0, 0.170, 0.131), (-0.10, 0.168, 0.137), (-0.25, 0.145, 0.124), (-0.42, 0.110, 0.099), (-0.60, 0.075, 0.070), (-0.76, 0.049, 0.045), (-0.88, 0.036, 0.028)]
def at(k, y):
    k = sorted(k)
    if y <= k[0][0]: return k[0][1], k[0][2]
    if y >= k[-1][0]: return k[-1][1], k[-1][2]
    i = max(n for n in range(len(k) - 1) if k[n][0] <= y); t = (y - k[i][0]) / (k[i + 1][0] - k[i][0])
    p = [k[max(0, i - 1)], k[i], k[i + 1], k[min(len(k) - 1, i + 2)]]
    def cr(n):
        a, b_, c, d = (q[n] for q in p)
        return 0.5 * (2 * b_ + (c - a) * t + (2 * a - 5 * b_ + 4 * c - d) * t * t + (3 * b_ - a - 3 * c + d) * t ** 3)
    return cr(1), cr(2)
def pt(k, y, a, off=0.0, n=2.3):
    rx, rz = at(k, y); return Vector(((rx + off) * spow(math.sin(a), 2 / n), y, -(rz + off) * spow(math.cos(a), 2 / n)))

# ------------------------------------------------------------------ the tail
def tail_col(pattern, main, accent, belly):
    def f(y, a):
        t = clamp((0.08 - y) / 0.96); c = main
        if pattern == 'fade': c = mix(main, accent, smooth((t - 0.25) / 0.65))
        elif pattern == 'bands':
            s = math.sin(t * 34 + 0.5 * math.cos(a * 2)); c = mix(main, accent, smooth((s - 0.25) / 0.3) * (0.35 + 0.65 * abs(math.cos((a - math.pi) * 0.5))))
        elif pattern == 'koi':
            best = 9
            for k in range(9):
                cy = 0.02 - 0.1 * k; ca = H(901, k) * math.tau; r = 0.055 + 0.06 * H(902, k)
                da = (a - ca + math.pi) % math.tau - math.pi; best = min(best, math.hypot((y - cy) * 1.0, da * 0.12) / r)
            c = mix(accent, main, smooth((best - 0.85) / 0.25))
        front = max(0.0, math.cos(a)) ** 2.5   # a paler belly
        return mix(c, belly, 0.45 * front * (1 - 0.5 * t))
    return f

def tail(b, col, trim):
    rows = 46; cols = 40; ys = [lerp(0.085, -0.88, i / rows) for i in range(rows + 1)]
    g = [[pt(Tail, y + (0.022 * math.cos(math.tau * j / cols * 8) * max(0, 1 - i / 3) if i < 3 else 0), math.tau * j / cols) for j in range(cols)] for i, y in enumerate(ys)]
    def c(i, j):
        base = col(ys[i], math.tau * j / cols)
        s = 0.5 + 0.5 * math.cos(j * math.pi + i * math.pi)   # (the game's scales are a pattern texture: here just a check)
        return mix(base, trim, 0.9) if i < 1 else shade(base, 0.05 * s - 0.05 * (1 - s))
    grid(b, g, c, True)

def fin(b, lead, trail, rays, fin_c, edge_c, ruff=0.02, scallop=0.0, rows=16, cols=22, z0=0.0, thick=0.0, back=0.0):
    """A fin: a sheet between its leading and its trailing edge (beziers), ray by ray, ruffled more toward its tip.
    u runs out from the root, v from the leading edge to the trailing one."""
    L = [Vector(p) for p in lead]; T = [Vector(p) for p in trail]
    def P(u, v):
        s = 1 - scallop * u * u * (0.5 - 0.5 * math.cos(math.tau * v * rays))
        a = bez(*L, u * s); c = bez(*T, u * s); p = a.lerp(c, v)
        n = Vector((0, 0, 1)); z = ruff * u * math.sin(v * rays * 1.7 + u * 4) + back * u * u
        bulge = thick * math.sin(math.pi * v) * (1 - u) ** 0.6
        return p + n * z, bulge
    for side in ((1, -1) if thick else (1,)):
        g = [[(lambda q: q[0] + Vector((0, 0, side * q[1])))(P(i / rows, j / cols)) for j in range(cols + 1)] for i in range(rows + 1)]
        def c(i, j):
            u = i / rows; v = j / cols; r = 0.5 + 0.5 * math.cos(math.tau * v * rays) if rays else 0
            return shade(mix(fin_c, edge_c, smooth((u - 0.35) / 0.65)), 0.10 * r - 0.10 * (1 - r)) if rays else mix(fin_c, edge_c, smooth((u - 0.5) / 0.5))
        grid(b, g, c)

def sides(f):
    for s in (-1, 1): f(lambda x, y, z=0.0: (s * x, y, z), s)

def flowing(b, f, e):
    sides(lambda p, s: fin(b, [p(0.0, -0.80), p(0.17, -0.82), p(0.36, -0.88), p(0.50, -1.10)], [p(0, -0.90), p(0.03, -1.05), p(0.20, -1.22), p(0.42, -1.20)], 6, f, e, 0.018, 0.06))
    sides(lambda p, s: fin(b, [p(0.145, -0.03, 0.02), p(0.24, -0.02, 0.05), p(0.31, -0.08, 0.10), p(0.33, -0.20, 0.14)], [p(0.145, -0.13, 0.02), p(0.17, -0.18, 0.05), p(0.2, -0.25, 0.09), p(0.25, -0.29, 0.12)], 4, f, e, 0.012, 0.12, 8, 12))

def veil(b, f, e):
    sides(lambda p, s: fin(b, [p(0.0, -0.78), p(0.20, -0.80), p(0.48, -0.95), p(0.46, -1.42)], [p(0, -0.90), p(-0.02, -1.10), p(0.02, -1.32), p(0.10, -1.50)], 7, f, e, 0.045, 0.10, 20, 30))
    sides(lambda p, s: fin(b, [p(0.0, -0.76, -0.02), p(0.12, -0.80, -0.05), p(0.26, -0.92, -0.07), p(0.25, -1.16, -0.06)], [p(0, -0.86, -0.02), p(0.0, -0.95, -0.05), p(0.02, -1.08, -0.07), p(0.05, -1.22, -0.06)], 5, light(f, 0.12), e, 0.03, 0.1, 12, 20))
    sides(lambda p, s: fin(b, [p(0.145, 0.0, 0.02), p(0.28, 0.0, 0.05), p(0.36, -0.12, 0.10), p(0.34, -0.40, 0.14)], [p(0.145, -0.12, 0.02), p(0.17, -0.2, 0.05), p(0.17, -0.34, 0.09), p(0.2, -0.46, 0.12)], 5, f, e, 0.025, 0.12, 12, 18))

def dolphin(b, f, e):
    sides(lambda p, s: fin(b, [p(0.0, -0.78), p(0.14, -0.82), p(0.32, -0.88), p(0.42, -1.04)], [p(0, -0.95), p(0.05, -0.93), p(0.24, -0.94), p(0.42, -1.04)], 0, f, e, 0.0, 0, 12, 12, thick=0.03))
    g = []   # a low fin down the back
    fin(b, [(0, -0.12, 0.12), (0, -0.16, 0.2), (0, -0.22, 0.25), (0, -0.33, 0.25)], [(0, -0.30, 0.10), (0, -0.30, 0.14), (0, -0.31, 0.19), (0, -0.33, 0.25)], 0, f, e, 0.0, 0, 8, 8)

def reef(b, f, e):
    def fan(c, r, a0, a1, n, zb=0.0, plane=None):
        rows, cols = 12, n * 4; c = Vector(c)
        def P(u, v):
            a = lerp(a0, a1, v); spike = abs(2 * ((v * n) % 1) - 1) ** 1.5; rr = r * u * (0.74 + 0.26 * spike) * (0.82 + 0.18 * math.cos((v - 0.5) * 2 * math.pi))
            d = Vector((math.sin(a), -math.cos(a), 0)); d = plane @ d if plane else d
            nrm = plane @ Vector((0, 0, 1)) if plane else Vector((0, 0, 1))
            return c + d * rr + nrm * (0.018 * u * (1 - 2 * spike) + zb * u * u)
        g = [[P(i / rows, j / cols) for j in range(cols + 1)] for i in range(rows + 1)]
        def col(i, j):
            s = abs(2 * ((j / cols * n) % 1) - 1); u = i / rows; band = 0.5 + 0.5 * math.sin(u * 16); return mix(shade(mix(f, e, smooth((u - 0.3) / 0.7)), 0.16 * s - 0.1), e, 0.35 * smooth((band - 0.6) / 0.3) * (1 - s))
        grid(b, g, col)
    fan((0, -0.80, 0), 0.44, -1.45, 1.45, 9)
    for s in (-1, 1): fan((s * 0.14, -0.06, 0.03), 0.22, s * 0.5, s * 2.0, 4, 0.0, Matrix.Rotation(-s * 0.5, 3, 'Y'))
    fan((0, -0.05, 0.12), 0.17, 0.3, 2.5, 5, 0.0, Matrix.Rotation(-math.pi / 2, 3, 'Y'))

Styles = {'flowing': flowing, 'veil': veil, 'dolphin': dolphin, 'reef': reef}

# ------------------------------------------------------------------ tops
def layer(b, y0, y1, a0, a1, off, col, rows=8, cols=14, edge=None):
    g = [[pt(Torso, lerp(y0, y1, i / rows), lerp(a0(i / rows), a1(i / rows), j / cols), off(i / rows, j / cols), 2.4) for j in range(cols + 1)] for i in range(rows + 1)]
    grid(b, g, col)

def top_shells(b, c, acc):
    for s in (-1, 1):   # two scallop shells, ribbed, on a band of cord
        ca = s * 0.5; rows, cols = 8, 18; foot = 0.2
        def P(i, j):
            u = i / rows; th = lerp(-1.15, 1.15, j / cols); rib = math.cos(th * 9); r = 0.125 * u * (1 + 0.04 * rib * u)
            y = foot + math.cos(th) * r; a = ca + math.sin(th) * r * 1.25 / 0.13
            return pt(Torso, y, a, 0.004 + 0.026 * math.sin(math.pi * min(1, u * 0.85 + 0.08)) + 0.004 * rib * u, 2.4)
        grid(b, [[P(i, j) for j in range(cols + 1)] for i in range(rows + 1)], lambda i, j: shade(mix(dark(c, .12), light(c, .25), i / rows), 0.08 * math.cos(lerp(-1.15, 1.15, j / cols) * 9)))
        b.tube([pt(Torso, 0.30, s * 0.42, 0.012), pt(Torso, 0.36, s * 0.5, 0.008), pt(Torso, 0.40, s * 0.95, 0.006), pt(Torso, 0.40, s * 1.9, 0.006), pt(Torso, 0.36, s * 2.4, 0.006), pt(Torso, 0.24, s * 2.8, 0.006)], 0.008, acc, 6)
    b.tube([pt(Torso, 0.235, math.tau * j / 40, 0.004) for j in range(41)], 0.009, acc, 6, False)
    b.sphere(pt(Torso, 0.235, 0, 0.018), 0.016, hexc('#fdf3ea'), 8, 12)

def top_scales(b, c, acc, col):
    rows, cols = 18, 40   # the tail's scales go on up to a heart-shaped neckline, edged
    top = lambda a: 0.335 + 0.03 * math.exp(-((abs((a + math.pi) % math.tau - math.pi) - 0.45) / 0.28) ** 2) - 0.02 * (1 - math.cos(a)) * 0.5
    g = [[pt(Torso, lerp(0.03, top(math.tau * j / cols), i / rows), math.tau * j / cols, 0.006, 2.4) for j in range(cols)] for i in range(rows + 1)]
    grid(b, g, lambda i, j: shade(col(0.02, math.tau * j / cols), 0.05 * (-1) ** (i + j)), True)
    b.tube([pt(Torso, top(math.tau * j / 60), math.tau * j / 60, 0.007) for j in range(61)], 0.008, acc, 6, False)

def top_kelp(b, c, acc):
    for k in range(11):   # leaves of kelp round the chest, over one another, under a plaited cord
        a = math.tau * k / 11; L = 0.15 + 0.03 * H(921, k); n = 8
        g = []
        for i in range(n + 1):
            t = i / n; w = 0.34 * math.sin(math.pi * clamp(0.18 + t * 0.82)) ** 0.8; y = 0.345 - L * t
            g.append([pt(Torso, y, a + w * (j / 4 * 2 - 1) + 0.1 * math.sin(t * 5 + k), 0.006 + 0.010 * t + 0.006 * (k % 2) - 0.004 * abs(j - 2) / 2, 2.4) for j in range(5)])
        cc = c if k % 2 else dark(c, 0.12); grid(b, g, lambda i, j: mix(cc, light(cc, 0.28), 0.8 if j == 2 else 0.25 * i / n))
    b.tube([pt(Torso, 0.345 + 0.004 * math.sin(j * 1.6), math.tau * j / 60, 0.012) for j in range(61)], 0.011, acc, 6, False)
    for s in (-1, 1): b.tube([pt(Torso, 0.345, s * 0.5, 0.012), pt(Torso, 0.40, s * 0.95, 0.006), pt(Torso, 0.40, s * 1.9, 0.006), pt(Torso, 0.345, s * 2.5, 0.012)], 0.008, acc, 6)

# ------------------------------------------------------------------ headpieces, round the head's centre
HW, HH, HD = 0.29, 0.27, 0.26
def ringp(y, a, off=0.0):
    k = math.sqrt(max(0, 1 - (y / HH) ** 2)) ; return Vector(((HW * k + off) * math.sin(a), y, -(HD * k + off) * math.cos(a)))
def head_coral(b, c, acc):
    b.tube([ringp(0.15, math.tau * j / 40, 0.028) for j in range(41)], 0.014, c, 6, False)
    for k in range(9):
        a = (k - 4) * 0.36; p = ringp(0.15, a, 0.028); h = 0.15 - 0.018 * abs(k - 4); o = Vector((p.x, 0, p.z)).normalized()
        q = p + UP * h + o * 0.035; b.limb([p, p.lerp(q, 0.5) + o * 0.006, q], [0.015, 0.013, 0.007], c, 6, 930 + k, light(c, .4), light(c, .4))
        sd = Vector((-o.z, 0, o.x)) * (1 if k % 2 else -1); m = p.lerp(q, 0.5)
        b.limb([m, m + sd * 0.03 + UP * 0.045], [0.011, 0.006], c, 6, 940 + k, light(c, .4), light(c, .4))
        if k % 2 == 0: b.sphere(ringp(0.15, a, 0.046), 0.014, hexc('#fdf3ea'), 6, 10)
def head_pearls(b, c, acc):
    for k in range(30):
        a = math.tau * k / 30; y = 0.17 - 0.035 * max(0, math.cos(a)) ** 4; b.sphere(ringp(y, a, 0.03), 0.0135 if k else 0.013, hexc('#fdf3ea'), 6, 10)
    b.sphere(ringp(0.105, 0, 0.032), 0.022, c, 8, 12)
def head_star(b, c, acc):
    p = ringp(0.10, 0.95, 0.045); o = Vector((p.x, 0.10, p.z)).normalized(); x = UP.cross(o).normalized(); y = o.cross(x)
    ce = p + o * 0.016; R_ = []
    for k in range(10):
        a = math.tau * k / 10 + 0.3; r = 0.075 if k % 2 == 0 else 0.034; R_.append(p + (x * math.sin(a) + y * math.cos(a)) * r)
    for k in range(10):
        m = R_[k]; n = R_[(k + 1) % 10]; b.tri(ce, m, n, light(c, 0.18), c, c); b.tri(p - o * 0.01, n, m, dark(c, .2))
    for k in range(0, 10, 2): b.sphere(ce.lerp(R_[k], 0.5) + o * 0.004, 0.006, light(c, 0.5), 4, 8)

# ------------------------------------------------------------------ a figure to wear it all
def figure(style, pattern, main, accent, finc, top, topc, head, headc, skin, hair):
    b = FB(); belly = light(mix(main, accent, 0.25), 0.5); col = tail_col(pattern, main, accent, belly); b.stack.append(Matrix.Translation((0, 1.32, 0)))
    rows = 26; cols = 40; ys = [lerp(-0.085, 0.445, i / rows) for i in range(rows + 1)]
    grid(b, [[pt(Torso, y, math.tau * j / cols, 0, 2.4) for j in range(cols)] for y in ys], lambda i, j: skin, True)
    tail(b, col, accent); Styles[style](b, finc, light(finc, 0.42))
    {'shells': lambda: top_shells(b, topc, accent), 'scales': lambda: top_scales(b, topc, accent, col), 'kelp': lambda: top_kelp(b, topc, hexc('#c9a56a'))}[top]()
    b.cyl((0, .4, 0), (0, .5, 0), 0.055, 0.055, skin, 14)
    for s in (-1, 1):
        a = Vector((s * 0.212, 0.35, 0)); e = a + Vector((s * 0.05, -0.115, 0)); h = e + Vector((s * 0.03, -0.105, -0.03)); b.capsule(a, e, 0.048, skin, 14); b.capsule(e, h, 0.042, skin, 14); b.sphere(h + Vector((s * .01, -.04, -.01)), 0.046, skin)
    b.stack.append(b.xf @ Matrix.Translation((0, 0.42 + HH + 0.016, 0)))
    b.ellipsoid((0, 0, 0), (HW, HH, HD), skin, 18, 28)
    b.ellipsoid((0, 0.03, 0.035), (HW + 0.02, HH + 0.012, HD + 0.015), hair, 16, 26)
    for s in (-1, 1): b.ellipsoid((s * 0.1, -0.02, -HD + 0.004), (0.025, 0.038, 0.012), hexc('#2a2320'), 8, 12)
    {'coral': head_coral, 'pearls': head_pearls, 'star': head_star}[head](b, headc, accent)
    return b

SKIN = [hexc(c) for c in ('#ffe0c7', '#d9a273', '#8f5b3a', '#efbf95')]
def build():
    sc = sketch_scene('Mermaid', (6, 3, 5), (0.75, 0.68, 0.5), 'SeaSand')
    sets = [('flowing', 'fade', '#2fa7a0', '#6a5fd0', '#4fc3c0', 'shells', '#c79be0', 'star', '#f2806b', 0, '#c4473a'),
            ('veil', 'koi', '#f7efe2', '#ee6b3b', '#f59a6a', 'scales', '#f4e6c8', 'pearls', '#f3a6b8', 1, '#2b211d'),
            ('dolphin', 'plain', '#5b86b8', '#cfe3ee', '#4a729f', 'kelp', '#4f8f4a', 'pearls', '#5cc0cf', 2, '#5b3a26'),
            ('reef', 'bands', '#e8b23a', '#7a3f9a', '#f2c14e', 'shells', '#f3a6b8', 'coral', '#f2806b', 3, '#4f6bd8')]
    for i, (st, pa, m, a, f, t, tc, h, hc, sk, ha) in enumerate(sets):
        figure(st, pa, hexc(m), hexc(a), hexc(f), t, hexc(tc), h, hexc(hc), SKIN[sk], hexc(ha)).build(st, -2.1 + i * 1.4, 0, sc)

build()
