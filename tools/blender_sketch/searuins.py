# The sunken places (Scripts/SeaLife/SeaRuinMeshes.cs): a wrecked cog, the drowned town (a chapel with its glass still
# whole, roofless houses, a fountain with a mermaid queen, columns), a lighthouse that stands up out of the deep, and the
# crystal grotto. Walls are one grid of rubble (wall()): cells may be missing (a broken top, a hole), and an opening is an
# outline the grid's points are pulled onto. Game metres, y up, fronts at -Z.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/searuins.py').read()). Its own scene ("SeaRuins").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())
def D(a): return Vector((math.cos(a), 0, math.sin(a)))
T = Matrix.Translation
def RY(a): return Matrix.Rotation(a, 4, 'Y')
Stone = hexc('#9fb0ac'); Moss = hexc('#6fa07e'); Trim = hexc('#c9d2c8'); Wood = hexc('#7a5f45'); WoodL = hexc('#97795a'); Slate = hexc('#5d7186'); Bronze = hexc('#b98a44')
GLASS = [hexc(c) for c in ('#3fa9e0', '#f2c14e', '#e0604a', '#5fc48a', '#8a62c8', '#7fdcea')]

def quad(b, p0, p1, p2, p3, c): b.tri(p0, p1, p2, c); b.tri(p0, p2, p3, c)
def box(b, c, s, col, seed=0, j=0.0):
    """A block with its corners knocked about by j."""
    c = Vector(c); q = [c + Vector(((i & 1) - 0.5, (i >> 1 & 1) - 0.5, (i >> 2 & 1) - 0.5)) * 1.0 for i in range(8)]
    q = [c + Vector((((i & 1) - 0.5) * s[0] + (H(seed, i) - 0.5) * 2 * j, ((i >> 1 & 1) - 0.5) * s[1] + (H(seed, i + 8) - 0.5) * 2 * j, ((i >> 2 & 1) - 0.5) * s[2] + (H(seed, i + 16) - 0.5) * 2 * j)) for i in range(8)]
    for k, (a, e, f, g) in enumerate(((0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5))): quad(b, q[a], q[e], q[f], q[g], shade(col, (H(seed, 30 + k) - 0.5) * 0.1))

def arch(cx, sill, w, spring, top, n=5):
    """A pointed opening's outline, from its left foot round to its right foot."""
    h = w / 2; L = [(cx - h, sill), (cx - h, (sill + spring) / 2), (cx - h, spring)]
    for k in range(1, n + 1):
        a = k / n * math.pi / 3; L.append((cx + h - w * math.cos(a), spring + (top - spring) * math.sin(a) / math.sin(math.pi / 3)))
    return L + [(2 * cx - x, y) for x, y in reversed(L[:-1])]
def inside(o, x, y):
    r = False; n = len(o)
    for i in range(n):
        (x0, y0), (x1, y1) = o[i], o[(i + 1) % n]
        if (y0 > y) != (y1 > y) and x < (x1 - x0) * (y - y0) / (y1 - y0) + x0: r = not r
    return r
def snap(o, x, y):
    best = None
    for i in range(len(o)):
        (x0, y0), (x1, y1) = o[i], o[(i + 1) % len(o)]; dx = x1 - x0; dy = y1 - y0; t = max(0, min(1, ((x - x0) * dx + (y - y0) * dy) / max(1e-9, dx * dx + dy * dy)))
        px = x0 + dx * t; py = y0 + dy * t; d = (px - x) ** 2 + (py - y) ** 2
        if best is None or d < best[0]: best = (d, px, py)
    return best[1], best[2]

def wall(b, L, y0, y1, th, top, opens, seed, M=None, cu=0.75, cv=0.55, closed=False, col=Stone, gable=None):
    """A rubble wall along x (0..L), th thick, its broken top at top(x). M(x, y, s) puts a point of it in space (s is -1 the
    outside, +1 the inside); a closed one is a ring."""
    M = M or (lambda x, y, s: Vector((x, y, s * th / 2)))
    nu = max(1, round(L / cu)); nv = max(1, round((y1 - y0) / cv)); du = L / nu; dv = (y1 - y0) / nv
    hole = {}
    def there(i, j):
        if closed: i %= nu
        if not (0 <= i < nu and 0 <= j < nv): return False
        if (i, j) not in hole:
            x = (i + 0.5) * du; y = y0 + (j + 0.5) * dv
            hole[(i, j)] = y < top(x) and not any(inside(o, x, y) for o in opens)
        return hole[(i, j)]
    def at(i, j):
        x = i * du; y = y0 + j * dv; cells = [(i - 1, j - 1), (i, j - 1), (i - 1, j), (i, j)]; gone = [c for c in cells if not there(*c)]
        if 0 < len(gone) < 4:
            for o in opens:
                if any(inside(o, (c[0] + 0.5) * du, y0 + (c[1] + 0.5) * dv) for c in gone): return snap(o, x, y)
        ii = i % nu if closed else i
        return x + (H(seed, ii * 57 + j) - 0.5) * du * 0.35 * (0 if not closed and i in (0, nu) else 1), y + (H(seed + 1, ii * 57 + j) - 0.5) * dv * 0.3
    P = {}
    def pt(i, j, s):
        k = (i, j, s)
        if k not in P:
            x, y = at(i, j); P[k] = Vector(M(x, y, s)); ii = i % nu if closed else i
            d = (Vector(M(x, y, -1)) - Vector(M(x, y, 1))).normalized(); P[k] += d * -s * (H(seed + 2 + s, ii * 57 + j) - 0.5) * 0.12
        return P[k]
    for i in range(nu):
        for j in range(nv):
            if not there(i, j): continue
            f = H(seed + 5, i * 57 + j); y = y0 + j * dv; c = shade(col, (f - 0.5) * 0.2)
            if not there(i, j + 1) or H(seed + 6, i * 57 + j) > 0.86: c = mix(c, Moss, 0.6)
            for s in (-1, 1): quad(b, pt(i, j, s), pt(i + 1, j, s), pt(i + 1, j + 1, s), pt(i, j + 1, s), c if s < 0 else dark(c, 0.05))
            for (ni, nj, a, e) in ((i - 1, j, (i, j), (i, j + 1)), (i + 1, j, (i + 1, j), (i + 1, j + 1)), (i, j + 1, (i, j + 1), (i + 1, j + 1)), (i, j - 1, (i, j), (i + 1, j))):
                if not there(ni, nj) and nj >= 0: quad(b, pt(*a, -1), pt(*e, -1), pt(*e, 1), pt(*a, 1), mix(c, Moss, 0.5) if nj > j else dark(c, 0.1))

def frame(b, o, M, r=0.13, c=Trim, foot=True):
    """The dressed stones round an opening."""
    for s in (-1,): b.limb([M(x, y, s) for x, y in (o + [o[0]] if foot else o)], [r] * (len(o) + (1 if foot else 0)), c, 4, 900, c, c, None, 0.0)

def glass(b, o, M, seed, rows=7):
    """Stained glass in a pointed opening: panes in leads."""
    ys = [p[1] for p in o]; lo = min(ys); hi = max(ys); cx = sum(p[0] for p in o) / len(o)
    def half(y):
        xs = []
        for i in range(len(o)):
            (x0, y0), (x1, y1) = o[i], o[(i + 1) % len(o)]
            if (y0 > y) != (y1 > y): xs.append(abs((x1 - x0) * (y - y0) / (y1 - y0) + x0 - cx))
        return max(xs) if xs else 0
    for j in range(rows):
        a = lo + (hi - lo) * j / rows; e = lo + (hi - lo) * (j + 1) / rows; ha = half(a + 1e-3); he = half(e - 1e-3) if j < rows - 1 else 0
        for k in range(3):
            u0 = -1 + 2 * k / 3; u1 = -1 + 2 * (k + 1) / 3; c = GLASS[int(H(seed, j * 3 + (k if k < 2 else 0)) * 5.99)]
            if k == 1: c = GLASS[(j + seed) % 6]
            quad(b, M(cx + ha * u0, a, 0), M(cx + ha * u1, a, 0), M(cx + he * u1, e, 0), M(cx + he * u0, e, 0), c)
        b.limb([M(cx - ha, a, 0), M(cx + ha, a, 0)], [0.025, 0.025], dark(Slate, 0.4), 3, 901)
    for u in (-1 / 3, 1 / 3): b.limb([M(cx + half(lo + 1e-3) * u, lo, 0), M(cx + half(lo + (hi - lo) * 0.6) * u, lo + (hi - lo) * 0.6, 0), M(cx, hi, 0)], [0.025] * 3, dark(Slate, 0.4), 3, 902)

def jag(seed, base, amp, step=1.4):
    def f(x):
        u = x / step; i = math.floor(u); t = u - i; return base + amp * ((H(seed, i) * (1 - t) + H(seed, i + 1) * t) - 0.5) * 2
    return f

# ---------------------------------------------------------------- the chapel: 8.4 wide, 14 long, the door at -Z
CW, CL, CH, CT = 8.4, 14.0, 5.4, 0.6
def chapel(b, g):
    hw = CW / 2; hl = CL / 2; base = -3.0
    win = [arch(x, 1.5, 1.35, 3.1, 4.3) for x in (2.2, 5.4, 8.6, 11.8)]
    for s in (-1, 1):   # the long walls (s the side they stand on), the west one broken down at the back
        M = lambda x, y, k, s=s: Vector((s * (hw + (-k if s > 0 else -k) * CT / 2 * 1), y, -hl + x))
        M = lambda x, y, k, s=s: Vector((s * hw - s * k * CT / 2, y, -hl + x))
        top = (lambda x: CH + 0.1) if s > 0 else (lambda x: CH + 0.1 if x < 9.6 else CH - (x - 9.6) * 1.15 + H(400, int(x * 2)) * 0.8)
        wall(b, CL, base, CH, CT, top, win, 410 + s, M)
        for k, o in enumerate(win):
            if s < 0 and k == 3: continue
            frame(b, o, M); glass(g, o, M, 420 + k + 7 * s)
        for x in (0.2, 3.8, 7.0, 10.2, 13.8):   # buttresses
            if s < 0 and x > 10: continue
            box(b, (s * (hw + 0.6), 0.6, -hl + x), (0.75, 7.2, 0.6), shade(Stone, 0.04), 430 + int(x * 3), 0.05); box(b, (s * (hw + 0.45), 4.4, -hl + x), (0.45, 0.8, 0.5), Moss, 440 + int(x * 3), 0.06)
    ridge = 9.0; gab = lambda x: CH + (ridge - CH) * (1 - abs(x - hw) / hw)
    door = arch(hw, -0.02, 2.5, 2.1, 3.7); rose = [(hw + 1.05 * math.cos(math.tau * k / 14), 5.6 + 1.05 * math.sin(math.tau * k / 14)) for k in range(14)]
    Mf = lambda x, y, k: Vector((x - hw, y, -hl + k * CT / 2)); Mb = lambda x, y, k: Vector((x - hw, y, hl - k * CT / 2))
    wall(b, CW, base, ridge, CT, gab, [door, rose], 450, Mf); frame(b, door, Mf, 0.2, Trim, False); frame(b, rose, Mf, 0.14)
    for k in range(14):   # the rose window
        a0 = math.tau * k / 14; a1 = math.tau * (k + 1) / 14; P = lambda a, r: Mf(hw + math.cos(a) * r, 5.6 + math.sin(a) * r, 0)
        g.tri(P(a0, 0.35), P(a0, 1.0), P(a1, 1.0), GLASS[k % 6]); g.tri(P(a0, 0.35), P(a1, 1.0), P(a1, 0.35), GLASS[(k + 1) % 6]); g.tri(Mf(hw, 5.6, 0), P(a0, 0.35), P(a1, 0.35), GLASS[1])
    east = arch(hw, 1.6, 3.0, 4.4, 6.9)
    wall(b, CW, base, ridge, CT, gab, [east], 460, Mb); frame(b, east, Mb, 0.16); glass(g, east, Mb, 425, 9)
    # the bell cote over the front gable
    for x in (-0.95, 0.95): box(b, (x, 9.6, -hl), (0.45, 2.2, 0.62), Stone, 470 + int(x), 0.04)
    box(b, (0, 8.55, -hl), (2.5, 0.35, 0.8), Trim, 473, 0.03)
    quad(b, (-1.45, 10.65, -hl - 0.5), (0, 11.6, -hl - 0.5), (0, 11.6, -hl + 0.5), (-1.45, 10.65, -hl + 0.5), Slate); quad(b, (1.45, 10.65, -hl - 0.5), (0, 11.6, -hl - 0.5), (0, 11.6, -hl + 0.5), (1.45, 10.65, -hl + 0.5), dark(Slate, 0.08))
    for z in (-0.5, 0.5): b.tri((-1.45, 10.65, -hl + z), (1.45, 10.65, -hl + z), (0, 11.6, -hl + z), Trim)
    b.limb([(-0.95, 10.35, -hl), (0.95, 10.35, -hl)], [0.08, 0.08], Wood, 5, 475)
    # rafters, and what is left of the slates
    for k in range(8):
        z = -hl + 1.2 + k * 1.65
        for s in (-1, 1):
            if (k, s) in ((3, 1), (6, -1), (7, -1)): continue
            b.limb([(s * (hw + 0.1), CH - 0.1, z), (s * hw * 0.45, CH + (ridge - CH) * 0.58, z), (0, ridge - 0.1, z)], [0.12, 0.11, 0.1], Wood, 4, 480 + k * 2 + (s > 0), Wood, Wood)
    b.limb([(0, ridge - 0.05, -hl + 0.3), (0, ridge - 0.12, 0), (0, ridge - 0.4, 3.9)], [0.12, 0.12, 0.11], Wood, 4, 498, Wood, Wood)
    for s in (-1, 1):
        for i in range(8):
            for j in range(5):
                keep = (i < 3 or (i < 5 and s > 0 and j < 3)) and H(499 + s, i * 5 + j) > 0.14
                if not keep: continue
                z0 = -hl + 0.3 + i * 1.55; P = lambda t, z, u: Vector((s * (hw + 0.35) * (1 - t), CH - 0.25 + (ridge + 0.2 - CH + 0.25) * t + 0.06 * u, z))
                t0 = j / 5; t1 = (j + 1) / 5 + 0.03; c = shade(mix(Slate, Moss, 0.5 if H(500, i * 7 + j) > 0.7 else 0.0), (H(501, i * 5 + j + (s > 0) * 50) - 0.5) * 0.2)
                quad(b, P(t0, z0, 1.6), P(t0, z0 + 1.6, 1.6), P(t1, z0 + 1.6, 0.4), P(t1, z0, 0.4), c); quad(b, P(t0, z0, 0), P(t0, z0 + 1.6, 0), P(t1, z0 + 1.6, -0.6), P(t1, z0, -0.6), dark(c, 0.2)); quad(b, P(t0, z0, 1.6), P(t0, z0 + 1.6, 1.6), P(t0, z0 + 1.6, 0), P(t0, z0, 0), light(c, 0.1))
    # the floor, pews, the altar
    for i in range(6):
        for j in range(10): box(b, (-hw + 0.9 + i * 1.32, -0.12 + 0.05 * (H(510, i * 10 + j) - 0.5), -hl + 0.95 + j * 1.35), (1.27, 0.3, 1.3), shade(hexc('#b5bfae') if (i + j) % 2 else hexc('#8fa19c'), (H(511, i * 10 + j) - 0.5) * 0.1), 520 + i * 10 + j, 0.03)
    for r in range(5):
        for s in (-1, 1):
            if (r, s) == (3, -1): continue
            z = -3.6 + r * 1.5; tilt = 0.25 if (r, s) == (2, 1) else 0
            b.stack.append(b.xf @ T((s * 2.15, 0.0, z)) @ RY(tilt * 0.6) @ Matrix.Rotation(tilt, 4, 'Z'))
            box(b, (0, 0.45, 0), (2.4, 0.09, 0.42), WoodL, 590 + r, 0.015); box(b, (0, 0.78, 0.22), (2.4, 0.5, 0.08), Wood, 595 + r, 0.015)
            for x in (-1.15, 1.15): box(b, (x, 0.45, 0.04), (0.1, 0.9, 0.5), Wood, 600 + r, 0.015)
            b.stack.pop()
    box(b, (0, 0.12, hl - 1.8), (5.2, 0.28, 2.6), Trim, 610, 0.03); box(b, (0, 0.75, hl - 1.5), (2.3, 1.0, 0.95), Stone, 611, 0.03); box(b, (0, 1.3, hl - 1.5), (2.6, 0.14, 1.15), Trim, 612, 0.02)
def bell(b):
    """Hung from its crown at the origin."""
    b.turned((0, 0, 0), [(0.0, -0.12), (0.18, -0.14), (0.24, -0.3), (0.28, -0.62), (0.42, -0.86), (0.36, -0.85), (0.0, -0.5)], Bronze, 12, 620, lambda i: [Bronze, light(Bronze, 0.1), Bronze, mix(Bronze, Moss, 0.5), light(Bronze, 0.15), dark(Bronze, 0.4), dark(Bronze, 0.4)][i])
    b.limb([(0, 0.06, 0), (0, -0.16, 0)], [0.07, 0.07], Wood, 5, 621); b.limb([(0, -0.5, 0), (0, -0.9, 0)], [0.03, 0.03], dark(Bronze, 0.3), 4, 622); b.lump((0, -0.93, 0), 0.075, dark(Bronze, 0.25), 623, 1, 0.03)

# ---------------------------------------------------------------- a roofless house
def house(b, seed, w=6.0, l=7.0):
    hw = w / 2; hl = l / 2; base = -3.0
    door = [(hw - 0.65, -0.05), (hw - 0.65, 2.1), (hw + 0.65, 2.1), (hw + 0.65, -0.05)]
    W = lambda x: [(x - 0.5, 1.0), (x - 0.5, 2.1), (x + 0.5, 2.1), (x + 0.5, 1.0)]
    F = lambda x, y, k: Vector((x - hw, y, -hl + k * 0.22)); B = lambda x, y, k: Vector((x - hw, y, hl - k * 0.22))
    gab = lambda x: min(2.8 + (2.4) * (1 - abs(x - hw) / hw), jag(seed, 4.4, 1.0)(x))
    wall(b, w, base, 5.4, 0.45, lambda x: min(2.8, jag(seed + 3, 2.7, 0.9)(x)), [door, W(w - 1.1)], seed, F)
    wall(b, w, base, 5.4, 0.45, gab, [W(hw)], seed + 10, B)
    for s in (-1, 1): wall(b, l, base, 3.2, 0.45, jag(seed + 20 + s, 2.2, 1.0), [W(2.0), W(l - 1.9)], seed + 30 + s, lambda x, y, k, s=s: Vector((s * (hw - k * 0.22), y, -hl + x)))
    b.limb([F(hw - 0.95, 2.22, 0), F(hw + 0.95, 2.2, 0)], [0.17, 0.17], Wood, 4, seed + 40, WoodL, WoodL)
    for k in range(3): b.limb([(-hw, 2.6, -hl + 1.6 + k * 1.9), (0.2, 2.5 - 0.1 * k, -hl + 1.7 + k * 1.9), (hw if k != 1 else 0.6, 2.6 if k != 1 else 0.3, -hl + 1.6 + k * 1.9)], [0.13] * 3, Wood, 4, seed + 41 + k, WoodL, WoodL)
    box(b, (0, -0.25, 0), (w - 0.3, 0.4, l - 0.3), hexc('#9aa79a'), seed + 50, 0.04)
    box(b, (hw - 0.9, 1.0, hl - 0.7), (1.5, 2.6, 0.9), Stone, seed + 51, 0.07); box(b, (hw - 0.9, 3.6, hl - 0.55), (0.9, 3.0, 0.7), shade(Stone, -0.05), seed + 52, 0.08)   # the chimney
    for k in range(5): a = H(seed, 60 + k) * 6.28; box(b, (math.cos(a) * hw * 1.4, 0.1, math.sin(a) * hl * 1.35), (0.5, 0.4, 0.45), mix(Stone, Moss, H(seed, 70 + k) * 0.6), seed + 80 + k, 0.09)

# ---------------------------------------------------------------- the fountain with the mermaid queen
def fountain(b):
    m = hexc('#d5ddd2')
    b.turned((0, 0, 0), [(3.0, -1.6), (3.0, 0.5), (3.15, 0.62), (2.75, 0.62), (2.65, 0.1), (0.0, 0.1)], Stone, 12, 700, lambda i: [Stone, Stone, Trim, Trim, Stone, Moss][i], None, 0, 0.02)
    b.turned((0, 0, 0), [(0.95, 0.0), (0.75, 0.5), (0.6, 1.3), (0.85, 1.55), (0.0, 1.6)], Trim, 8, 701, None, None, 0, 0.03)
    b.lump((0, 1.75, 0.1), (0.75, 0.38, 0.6), Stone, 702, 1, 0.2)   # the rock she sits on
    b.limb([(0, 2.1, 0.1), (0.05, 2.12, -0.35), (0.3, 1.95, -0.68), (0.55, 1.55, -0.6), (0.72, 1.25, -0.2), (0.85, 1.3, 0.12)], [0.24, 0.26, 0.22, 0.16, 0.1, 0.055], m, 8, 703)   # the tail
    for s in (-1, 1): b.blade((0.83, 1.28, 0.06), (0.95 + s * 0.28, 1.62, 0.3 + s * 0.12), 0.22, light(m, 0.05), 0.15, 2)
    b.limb([(0, 2.05, 0.1), (0, 2.35, 0.1), (0, 2.6, 0.06), (0, 2.75, 0.05)], [0.23, 0.18, 0.21, 0.09], m, 8, 704)
    b.lump((0, 2.98, 0.03), (0.17, 0.2, 0.18), m, 705, 2, 0.02)
    b.limb([(0, 3.1, 0.12), (0.05, 2.85, 0.24), (0.12, 2.5, 0.3), (0.2, 2.15, 0.32)], [0.15, 0.2, 0.17, 0.04], shade(m, -0.06), 7, 706)   # her hair
    for k in range(7): a = math.pi * (1.1 + 0.8 * k / 6) ; p = Vector((math.cos(a) * 0.16, 3.12, 0.03 + math.sin(a) * 0.17)); b.limb([p, p + UP * (0.2 + 0.08 * (k == 3)) + Vector((math.cos(a), 0, math.sin(a))) * 0.05], [0.035, 0], Bronze, 4, 707 + k)   # her crown
    b.limb([(-0.2, 2.62, 0.06), (-0.4, 2.42, -0.1), (-0.3, 2.22, -0.36)], [0.075, 0.06, 0.045], m, 6, 715); b.limb([(0.2, 2.62, 0.06), (0.44, 2.75, -0.12), (0.5, 3.1, -0.25)], [0.075, 0.06, 0.045], m, 6, 716)
def fountain_crystal(g): g.turned((0.5, 3.12, -0.25), [(0.0, 0), (0.1, 0.12), (0.08, 0.28), (0.0, 0.42)], hexc('#8ff6ee'), 5, 717)

def column(b, seed, h):
    b.stack.append(b.xf); box(b, (0, -0.6, 0), (1.15, 1.6, 1.15), Trim, seed, 0.04)
    n = max(1, round(h / 0.9)); y = 0.2
    for k in range(n): r = 0.42 - 0.015 * k; b.turned((0.03 * (H(seed, k) - 0.5), y, 0.03 * (H(seed, k + 9) - 0.5)), [(0.0, 0), (r, 0.0), (r * 0.97, 0.88), (0.0, 0.88)], shade(Stone, (H(seed, k + 20) - 0.5) * 0.12), 9, seed + k, None, lambda j: 1 - 0.07 * (j % 2), 0); y += 0.9
    if H(seed, 40) > 0.4: box(b, (0, y + 0.15, 0), (1.1, 0.3, 1.1), Trim, seed + 30, 0.04)
    b.stack.pop()

# ---------------------------------------------------------------- the lighthouse: 20 m, hollow, a stair winding up the inside
LR, LH = 4.0, 19.0
def lighthouse(b, g):
    R = lambda y: LR - 0.055 * max(0, y); L = math.tau * LR
    M = lambda x, y, k: D(x / LR) * (R(y) - 0.4 * k) + UP * y
    opens = [arch(L * 0.75, -0.1, 2.4, 2.0, 3.4), arch(L * 0.1, 5.2, 1.5, 6.4, 7.5), arch(L * 0.45, 9.2, 1.5, 10.4, 11.5), arch(L * 0.8, 12.6, 1.5, 13.8, 14.9)]
    hole = [(L * 0.3 + 2.1 * math.cos(math.tau * k / 9) * (0.8 + 0.4 * H(730, k)), 3.6 + 2.0 * math.sin(math.tau * k / 9) * (0.8 + 0.4 * H(731, k))) for k in range(9)]
    top = lambda x: 18.2 + 2.2 * math.sin(x / LR + 0.8) + 1.1 * H(732, int(x / 1.2))
    wall(b, L, -4.0, 20.5, 0.8, top, opens + [hole], 740, M, 0.95, 0.7, True)
    for o in opens: frame(b, o, M, 0.17, Trim, o is not opens[0])
    for y in (8.4, 15.8): b.turned((0, y, 0), [(R(y) + 0.3, -0.2), (R(y) + 0.65, 0.0), (R(y) + 0.62, 0.2), (R(y) + 0.3, 0.3)], Trim, 22, 745 + int(y), None, None, 0, 0.02)
    n = 46
    for k in range(n):   # the stair: treads let into the wall, some gone
        y = 0.35 + k * 0.32; a = 4.9 + k * 0.23
        if H(746, k) < 0.16 or 20 < k < 24: continue
        b.stack.append(b.xf @ T((0, y, 0)) @ RY(-a)); box(b, (R(y) - 1.0, 0, 0), (1.35, 0.2, 0.72), shade(Trim, -0.08), 750 + k, 0.03); b.stack.pop()
    b.turned((0, 0, 0), [(0.0, -0.1), (3.7, -0.1), (3.7, -0.6)], hexc('#9aa79a'), 16, 799)
    b.turned((0, 0, 0), [(0.9, -0.1), (0.7, 0.4), (0.75, 1.0), (0, 1.0)], Trim, 8, 800)   # where the lamp came down
    g.turned((0, 1.0, 0), [(0.0, 0), (0.42, 0.12), (0.5, 0.5), (0.3, 0.9), (0.0, 1.05)], hexc('#ffe9a0'), 8, 801)
    for k in range(6): a = math.tau * k / 6; b.limb([D(a) * 0.5 + UP * 1.0, D(a) * 0.6 + UP * 1.5, D(a) * 0.36 + UP * 2.0, (0, 2.15, 0)], [0.04] * 4, Bronze, 4, 802 + k)

# ---------------------------------------------------------------- the wreck of a cog: 17 m, on her keel, heeled over in the game
def wreck(b, seed=0):
    N = 16; K = 7
    def hull(t, u, s, inn=0.0):
        """t 0 the stem .. 1 the stern, u 0 the keel .. 1 the rail."""
        z = -8.2 + 16.4 * t; w = 2.7 * (math.sin(math.pi * min(1, t * 1.15 + 0.02) ** 0.72) ** 0.6 if t < 0.8 else 0) if False else 2.7 * max(0.02, (1 - abs(2 * t - 1.06) ** 3.2 * (1.0 if t < 0.5 else 0.42))) ** 0.8
        prof = math.sin(min(1, u * 1.25) * math.pi / 2) ** 0.75; x = (w * (0.06 + 0.94 * prof) - inn) * (1 + 0.04 * u)
        sheer = 3.5 + 2.0 * (2 * t - 1) ** 2 * (1 if t < 0.5 else 1.15); y = 0.9 * max(0, 0.22 - t) * 4 * 0.6 + (sheer) * u ** 1.15
        return Vector((s * max(0.06, x), y, z - (0.9 * u if t < 0.08 else 0)))
    gone = lambda i, k, s: (s > 0 and 5 <= i <= 8 and 2 <= k <= 5 and not (i == 5 and k == 5)) or (s < 0 and 10 <= i <= 12 and k >= 4) or (s < 0 and 2 <= i <= 3 and 1 <= k <= 2) or H(seed + 820 + s, i * 9 + k) > 0.94
    for s in (-1, 1):
        for i in range(N):
            for k in range(K):
                if gone(i, k, s): continue
                e = 0.02; a = (i) / N; c = (i + 1) / N; u0 = k / K; u1 = (k + 1) / K + 0.012
                col = shade(mix(Wood, WoodL, H(830 + s, i // 3 * 9 + k)), (H(831, i * 9 + k) - 0.5) * 0.12)
                if H(832 + s, i * 9 + k) > 0.8: col = mix(col, Moss, 0.28)
                o = [hull(a, u0, s, -0.05), hull(c, u0, s, -0.05), hull(c, u1, s, 0.0), hull(a, u1, s, 0.0)]; q = [hull(a, u0, s, 0.1), hull(c, u0, s, 0.1), hull(c, u1, s, 0.1), hull(a, u1, s, 0.1)]
                quad(b, *o, col); quad(b, *q, dark(col, 0.18))
                for m, (gi, gk) in enumerate(((i, k - 1), (i + 1, k), (i, k + 1), (i - 1, k))):
                    if gone(gi, gk, s) or gk == K: quad(b, o[m], o[(m + 1) % 4], q[(m + 1) % 4], q[m], light(col, 0.1))
        for i in range(1, N): b.limb([hull(i / N, u, s, 0.16) for u in (0, 0.2, 0.45, 0.7, 1.03)], [0.1, 0.1, 0.09, 0.085, 0.07], dark(Wood, 0.12), 4, 840 + i, Wood, Wood)   # ribs
        b.limb([hull(i / 8, 1.02, s) for i in range(0, 5 if s < 0 else 9)], [0.11] * (5 if s < 0 else 9), WoodL, 4, 860, WoodL, WoodL)
    st = [Vector((0, hull(0, u, 1).y, hull(0, u, 1).z - 0.05)) for u in (1.14, 0.85, 0.55, 0.25, 0.0)]; b.limb(st + [(0, hull(0.1, 0, 1).y - 0.06, hull(0.1, 0, 1).z), (0, -0.05, -3), (0, 0, 8.2)], [0.16, 0.19, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2], Wood, 5, 861, WoodL, WoodL)
    b.limb([(0, 0, 8.2), (0, 5.6, 8.5)], [0.2, 0.17], Wood, 5, 862, None, WoodL)
    for k in range(8):   # the transom
        y = 0.5 + k * 0.6; h = abs(hull(1, min(1, y / 5.6), 1).x); box(b, (0, y, 8.2), (h * 2 + 0.1, 0.56, 0.12), shade(Wood, (H(863, k) - 0.5) * 0.16), 864 + k, 0.02)
    for i in range(22):   # the deck, half of it fallen in
        z = -6.6 + i * 0.62; t = (z + 8.2) / 16.4
        if 7 <= i <= 12 or H(870, i) > 0.86: continue
        h = abs(hull(t, 0.66, 1, 0.2).x); box(b, (0, hull(t, 0.66, 1).y, z), (2 * h, 0.1, 0.58), shade(WoodL, (H(871, i) - 0.5) * 0.14), 872 + i, 0.02)
    # the castle over the stern
    for x in (-2.0, 2.0):
        for z in (4.6, 7.9): b.limb([(x, 3.0, z), (x, 6.0, z)], [0.13, 0.12], Wood, 4, 895, WoodL, WoodL)
    for i in range(7): box(b, (0, 5.95, 4.6 + i * 0.58), (4.7, 0.1, 0.54), shade(WoodL, (H(896, i) - 0.5) * 0.14), 897 + i, 0.02)
    for s in (-1, 1):
        for i in range(5):
            if (s, i) == (-1, 1): continue
            box(b, (s * 2.3, 6.5, 4.75 + i * 0.85), (0.12, 1.0, 0.55), Wood, 905 + i, 0.02)
        box(b, (s * 2.3, 6.25, 6.4), (0.1, 0.2, 4.0), WoodL, 910, 0.02)
    for i in range(5): box(b, (-1.9 + i * 0.95, 6.5, 8.25), (0.55, 1.0, 0.12), Wood, 912 + i, 0.02)
    b.limb([(0, 0.3, -0.9), (0, 3.4, -0.9), (0.15, 7.0, -0.8)], [0.27, 0.26, 0.22], Wood, 7, 918, None, WoodL)   # the mast's stump
    b.limb([(0.2, 6.9, -0.6), (2.6, 4.1, -2.0), (6.4, -0.1, -4.3)], [0.22, 0.19, 0.14], Wood, 7, 919, WoodL, WoodL)   # ... and its top, over the side
    b.turned((6.0, 0.4, -4.1), [(0.45, -0.1), (0.75, 0.5), (0.68, 0.5), (0.4, 0.0), (0, 0)], WoodL, 9, 920)
def barrel(b): b.turned((0, 0, 0), [(0, 0), (0.3, 0), (0.38, 0.45), (0.3, 0.9), (0, 0.88)], Wood, 10, 930, lambda i: [WoodL, Wood, WoodL, Wood, WoodL][i])
def chest(b, g):
    box(b, (0, 0.28, 0), (1.1, 0.56, 0.7), Wood, 931, 0.015)
    b.stack.append(b.xf @ T((0, 0.56, 0.35)) @ Matrix.Rotation(-1.15, 4, 'X')); b.limb([(-0.55, 0, -0.35), (0.55, 0, -0.35)], [0.36, 0.36], WoodL, 8, 932, WoodL, WoodL); b.stack.pop()
    for x in (-0.45, 0.45): box(b, (x, 0.28, 0), (0.1, 0.6, 0.75), Bronze, 933, 0.01)
    for k in range(16): a = k * 2.4; r = 0.28 * math.sqrt(k / 16); g.turned((math.cos(a) * r * 1.5, 0.56 + 0.1 * (1 - k / 16), math.sin(a) * r), [(0, 0), (0.075, 0.0), (0.075, 0.03), (0, 0.03)], hexc('#f7cf52'), 6, 940 + k)

# ---------------------------------------------------------------- the crystal grotto: a dome of rock with three ways in
def crystal(g, base, axis, l, r, c, seed):
    axis = Vector(axis).normalized(); base = Vector(base); g.limb([base, base + axis * l * 0.72, base + axis * l], [r, r * 0.92, 0], c, 6, seed, None, None, None, 0.0)
def grotto(b, g, Rr=9.0):
    rock = hexc('#5f7688')
    for ring, (y, rad, n, sz) in enumerate(((0.5, 1.0, 15, 2.6), (4.0, 0.92, 13, 2.6), (7.2, 0.62, 9, 2.8), (9.0, 0.2, 4, 2.9))):
        for k in range(n):
            a = math.tau * (k + 0.5 * (ring % 2)) / n
            if ring < 2 and any(abs((a - o + math.pi) % math.tau - math.pi) < (0.34 if ring == 0 else 0.2) for o in (4.71, 0.6, 2.5)): continue
            p = D(a) * rad * Rr + UP * y; f = H(950, ring * 20 + k)
            b.lump(p, Vector((sz, sz * 0.95, sz)) * (0.85 + 0.3 * f), shade(rock, (f - 0.5) * 0.16), 951 + ring * 20 + k, 1, 0.22, 0.12, None, 0.25)
    cols = [hexc(c) for c in ('#7ff0e6', '#8fb8ff', '#c79bff', '#ffa8dc')]
    for k in range(22):
        a = k * 2.4 + 0.3; r = Rr * (0.5 + 0.24 * H(990, k)); tall = 1.1 + 2.2 * H(991, k); c = cols[k % 4]
        if any(abs((a - o + math.pi) % math.tau - math.pi) < 0.36 for o in (4.71, 0.6, 2.5)): continue
        p = D(a) * r - UP * 0.2
        for m in range(4): crystal(g, p + D(m * 1.7) * 0.22, UP + D(a) * 0.25 + D(m * 1.7 + k) * 0.5 * (m > 0), tall * (1 if m == 0 else 0.35 + 0.3 * H(992, k * 4 + m)), 0.3 if m == 0 else 0.16, shade(c, 0.1 * H(993, k + m)), 1000 + k * 4 + m)
    for k in range(9): a = k * 2.4; crystal(g, D(a) * Rr * 0.4 * H(994, k) + UP * 8.2, -UP + D(a) * 0.2, 1.2 + 1.6 * H(995, k), 0.24, cols[(k + 1) % 4], 1100 + k)
    b.turned((0, 0, 0), [(2.3, -0.6), (2.1, 0.25), (0.0, 0.35)], rock, 11, 996, None, None, 0, 0.1)
    for k in range(6): crystal(g, D(k * 1.05) * 0.5 + UP * 0.25, UP + D(k * 1.05) * 0.75, 1.9 + 0.5 * H(997, k), 0.3, cols[k % 2], 1120 + k)
    crystal(g, (0, 0.2, 0), UP, 4.0, 0.55, light(cols[0], 0.3), 1130)

def build():
    sc = sketch_scene('SeaRuins', (60, 40, 40), (0.62, 0.66, 0.52), 'DeepSand')
    def put(x, z, *f, yaw=0.0, mat=None):
        b = FB(); b.stack.append(RY(yaw) @ (mat or Matrix.Identity(4))); f[0](b, *f[1:]); b.build(f[0].__name__, x, z, sc); print(f[0].__name__, b.tris)
    both = lambda f: (lambda b, *a: f(b, b, *a)); 
    def ch(b): chapel(b, b); b.stack.append(b.xf @ T((0, 10.3, -7))); bell(b); b.stack.pop()
    put(0, 0, ch); put(-12, 2, house, 300); put(12, 3, house, 340, yaw=0.5); put(0, 14, lambda b: (fountain(b), fountain_crystal(b)))
    for k in range(4): put(-6 + 4 * k, 19, column, 360 + k * 50, 1.5 + 2.5 * H(361, k))
    put(26, 0, lambda b: lighthouse(b, b)); put(-30, 4, wreck, 0, mat=Matrix.Rotation(0.35, 4, 'Z')); put(-24, 12, barrel); put(-22, 12, lambda b: chest(b, b)); put(44, 2, lambda b: grotto(b, b))
    b = FB(); b.capsule((0, 0.35, 0), (0, 1.15, 0), 0.22, hexc('#7fb6e0'), 10); b.sphere((0, 1.5, 0), 0.24, hexc('#f2c9a0'), 8, 12); b.build('figure', 3.4, 12, sc)
build()
