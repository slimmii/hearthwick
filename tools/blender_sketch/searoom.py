# The sea room: the one room built on the seabed, made of what is down there and nothing of the land's. Outside, walls of
# pale coral stone in courses, barnacles and a starfish on them, a frieze of little scallops where the timbers were,
# twisted shell columns at the corners and a foot of sea rocks; round portholes rimmed in mother-of-pearl with warm sea
# glass; the door an arch under a scallop fan with a curtain of kelp. Inside, walls of mother-of-pearl, a floor of shell
# mosaic, and its own furniture: a clam bed, a pearl lamp, a coral shelf, a clam chest, a rock table, sponge poufs, a
# sand-dollar rug, a shell mirror and a jellyfish lantern. The roof stays the roof of shells (seahouse.py).
# Ports to Scripts/Building/BuildingMesher.Sea.cs (walls, openings) and Scripts/Building/PropMeshes.Sea.cs (furniture).
# It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/searoom.py -- out.png outside|inside|props samples width height
import sys, math, os, random
ARG = sys.argv[sys.argv.index('--')+1:]
OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
R = os.path.dirname(os.path.abspath(__file__)) + '/'
def load(n):
    ns = {'__file__': R + n, '__name__': n}
    src = open(R + n).read().rstrip()
    assert src.endswith('build()'); exec(compile(src[:-7], n, 'exec'), ns); return ns
G = load('seagarden.py')
globals().update({k: G[k] for k in ('FB', 'bpy', 'Vector', 'Matrix', 'UP', 'H', 'shade', 'mix', 'light', 'dark', 'hexc', 'D', 'sketch_scene', 'V')})
tau = math.tau
def sm(t): t = max(0, min(1, t)); return t*t*(3-2*t)
def part(n, cut):
    ns = {'__file__': R + n}; src = open(R + n).read(); exec(compile(src[:src.index(cut)], n, 'exec'), ns); return ns
HO = part('house.py', "if not globals().get('SNOW_ONLY')")
sc = sketch_scene('SeaRoom', (1, 1, 1), (0.75, 0.68, 0.5), 'SeaSand')
for o in list(sc.objects): bpy.data.objects.remove(o, do_unlink=True)
hx = hexc
T, WallT, Foundation, StoryH = HO['T'], HO['WallT'], HO['Foundation'], HO['StoryH']
frame, edge_box = HO['frame'], HO['edge_box']

# ---------------------------------------------------------------- colours
StoneCols = [hx('#f1d2c2'), hx('#e8bfb0'), hx('#f5e1d3'), hx('#dcc9dd'), hx('#eab3a2'), hx('#d3e3da')]
Mortar = hx('#8ea7a2')                # the joints between the stones (the wall's core)
Band = hx('#e39a86')                  # the frieze where the land's timbers run
Rock = hx('#7f9e9c'); RockD = hx('#5f807f')
Nacre = [hx('#f6c9dd'), hx('#bfe9e3'), hx('#d6c6f4'), hx('#fbe6d0')]
Pearl = hx('#fffaf2'); SeaGlass = hx('#ffdf95'); Kelp = hx('#4f9a5a'); KelpTip = hx('#9cc65a')
ShellOut = [hx('#c9a3e6'), hx('#f7b5a6'), hx('#ffe6cf')]
Sponge = hx('#f2c94c'); SpongeHole = hx('#b9862a'); Coral = hx('#f0755c'); CoralPale = hx('#f7a48f')

def nacre(y, s):
    """Mother-of-pearl: soft bands of pink, aqua, lilac and cream that wave across the wall."""
    t = 0.5 + 0.5 * math.sin(y * 2.1 + s * 0.8 + 0.9 * math.sin(s * 1.6 + y * 0.7))
    u = 0.5 + 0.5 * math.sin(y * 1.3 - s * 1.1 + 2.0)
    return mix(mix(Nacre[0], Nacre[1], t), mix(Nacre[2], Nacre[3], t), u)

# ---------------------------------------------------------------- a smooth surface (shells), two-sided with a rim
def surf(b, F, nu, nv, col, back=None, th=0.03, rim=True):
    """F(u, v) a point; col(u, v) the face's colour, back(u, v) the other side's (th behind along the normal)."""
    P = [[F(i / nu, j / nv) for i in range(nu + 1)] for j in range(nv + 1)]
    def nrm(i, j):
        a = P[j][min(nu, i + 1)] - P[j][max(0, i - 1)]; c = P[min(nv, j + 1)][i] - P[max(0, j - 1)][i]; n = a.cross(c)
        return n.normalized() if n.length > 1e-9 else Vector((0, 1, 0))
    N = [[nrm(i, j) for i in range(nu + 1)] for j in range(nv + 1)]
    Q = [[P[j][i] - N[j][i] * th for i in range(nu + 1)] for j in range(nv + 1)]
    idx = lambda i, j: j * (nu + 1) + i
    faces = [(idx(i, j), idx(i + 1, j), idx(i + 1, j + 1), idx(i, j + 1)) for j in range(nv) for i in range(nu)]
    cf = col if callable(col) else (lambda u, v: col)
    b._emit([p for r in P for p in r], faces, [cf(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)], False)
    if back is None: return
    cb = back if callable(back) else (lambda u, v: back)
    b._emit([p for r in Q for p in r], [tuple(reversed(f)) for f in faces], [cb(i / nu, j / nv) for j in range(nv + 1) for i in range(nu + 1)], False)
    if rim:
        border = [(i, 0) for i in range(nu)] + [(nu, j) for j in range(nv)] + [(i, nv) for i in range(nu, 0, -1)] + [(0, j) for j in range(nv, 0, -1)]
        for k in range(len(border)):
            (i0, j0), (i1, j1) = border[k], border[(k + 1) % len(border)]
            c = cf(i0 / nu, j0 / nv); b._emit([P[j0][i0], P[j1][i1], Q[j1][i1], Q[j0][i0]], [(0, 1, 2, 3)], dark(c, 0.08), False)

def scallop(b, R_, col, inner, ribs=11, spread=2.5, cup=0.16, th=0.035, nu=44, nv=10):
    """A scallop shell standing up: its hinge at the origin, fanning up along +y, its outside bulging toward -z."""
    def F(u, v):
        a = (u - 0.5) * spread; w = math.cos(u * ribs * tau); r = R_ * (0.1 + 0.9 * v) * (1 + 0.035 * w * v ** 3)
        return Vector((math.sin(a) * r, math.cos(a) * r, -cup * R_ * math.sin(math.pi * min(1, v * 0.9)) * math.cos(a * 0.6) - 0.05 * R_ * w * v))
    def C(u, v):
        w = 0.5 + 0.5 * math.cos(u * ribs * tau); c = mix(col, light(col, 0.45), w * 0.7)
        return dark(c, 0.12) if (v * 5) % 1 < 0.1 and v > 0.2 else c
    surf(b, F, nu, nv, C, (lambda u, v: nacre(v * 2, u * 3)) if inner is None else inner, th)
    b.lump((0, 0.02, -0.02), (R_ * 0.18, R_ * 0.1, R_ * 0.08), dark(col, 0.1), 3, 1, 0.1)

def bowl(b, c, rx, rz, h, n, col, inner, wave=0.05, th=0.05, nu=60, nv=10):
    """A clam's valve lying open side up: fluted, its rim in waves."""
    c = Vector(c)
    def F(u, v):
        a = u * tau; w = math.cos(a * n); s = math.sin(v * math.pi / 2)
        return c + Vector((math.sin(a) * rx * s * (1 + 0.05 * w * v), h * v ** 1.8 + wave * w * v ** 3, math.cos(a) * rz * s * (1 + 0.05 * w * v)))
    def C(u, v):
        w = 0.5 + 0.5 * math.cos(u * tau * n); return mix(col, light(col, 0.4), w * 0.75)
    surf(b, F, nu, nv, inner, C, th, rim=False)

# ---------------------------------------------------------------- the walls
WinR = 0.4; WinC = 1.45; ArchR = 0.5     # porthole radius and centre height over the floor; the door's arch
def plate_round(b, c, u, n, half, r_in, n0, n1, col, top_only=False, seg=28):
    """Fills a square hole (half side half) down to a round one (r_in) between n0 and n1 along n: what makes portholes
    and arches out of the grid's square openings."""
    pts = []
    for k in range(seg + 1):
        a = (math.pi if top_only else tau) * k / seg; d = u * math.cos(a) + UP * math.sin(a)
        k_ = half / max(abs(math.cos(a)), abs(math.sin(a)), 1e-6); pts.append((c + d * r_in, c + d * k_))
    for k in range(seg):
        (i0, o0), (i1, o1) = pts[k], pts[k + 1]
        for nn in (n0, n1): b._emit([i0 + n * nn, o0 + n * nn, o1 + n * nn, i1 + n * nn], [(0, 1, 2, 3)], col, False)
        b._emit([i0 + n * n0, i1 + n * n0, i1 + n * n1, i0 + n * n1], [(0, 1, 2, 3)], dark(col, 0.1), False)

def stones(b, e, side, s0, s1, ya, yb, seed):
    """The outside face: rounded sea stones of all sizes in rough courses, set in grey-green mortar (in the game: the
    wall's pattern). The courses and the stones run on along the whole wall, whatever tile they are in."""
    h = WallT / 2; o = h if side > 0 else -h - 0.07; g0 = (e[2] if e[0] else e[1]) * T
    k = 0; y = 0.0
    while y < yb:
        ch = 0.26 + 0.16 * H(k, 77); y0, y1 = max(ya, y), min(yb, y + ch)
        if y1 - y0 > 0.07:
            x = -0.5 * H(k, 3); i = 0
            while x < g0 + T:
                l = 0.28 + 0.34 * H(k * 17 + i, 5); a, d = max(s0, x - g0), min(s1, x + l - g0)
                if d - a > 0.08 and x + l > g0:
                    q = H(k * 13 + i, 9); ins = 0.03 + 0.025 * q; rr = min(0.11, (d - a) * 0.4, (y1 - y0) * 0.4)
                    p0, u, n = frame(e); out = n * side
                    c = p0 + u * ((a + d) / 2) + n * (h if side > 0 else -h) + UP * ((y0 + y1) / 2)
                    b.stack.append(b.xf @ Matrix.Translation(c) @ Matrix.Rotation(math.atan2(-out.x, -out.z), 4, 'Y'))
                    b.ellipsoid((0, 0, 0), ((d - a) / 2 * 1.12 - ins * 0.5, (y1 - y0) / 2 * 1.12 - ins * 0.5, 0.05 + 0.03 * q), StoneCols[int(H(k * 31 + i, 11) * 6)], 6, 14)
                    b.stack.pop()
                x += l; i += 1
        y += ch; k += 1

def barnacles(b, p, n, seed):
    for k in range(5):
        a = k * 2.4 + seed; q = p + Vector((math.cos(a), math.sin(a), 0)).cross(n).normalized() * 0.0 + Vector((math.cos(a) * 0.09 * (k > 0), math.sin(a) * 0.08 * (k > 0), 0))
        q = p + (Vector((n.z, 0, -n.x)) * math.cos(a) + UP * math.sin(a)) * (0.1 * (k > 0) + 0.02 * k)
        r = 0.05 + 0.025 * H(seed, k); b.cyl(q, q + n * 0.05, r, r * 0.5, hx('#e9e4d8'), 7); b.cyl(q + n * 0.05, q + n * 0.03, r * 0.45, 0.0, hx('#8a8073'), 7, False)

def starfish(b, p, n, col, s=0.2):
    x = Vector((n.z, 0, -n.x)); y = UP
    for k in range(5):
        a = tau * k / 5 + 0.3; d = x * math.cos(a) + y * math.sin(a)
        b.limb([p, p + d * s * 0.55 + n * 0.02, p + d * s], [0.05 * s * 5 / 1.0 * 0.35, 0.035 * s * 5 * 0.35, 0.005], col, 5, k)
    b.sphere(p + n * 0.01, s * 0.22, light(col, 0.1), 4, 8)

def sea_wall_edge(b, e, side, level, op, timber, wall, brace_flip):
    h = WallT / 2; y0 = Foundation if level == 0 else HO['floor_y'](level); y1 = HO['floor_y'](level + 1)
    pieces = []
    if op is None: pieces.append((0, T, y0, y1))
    else:
        w = HO['DoorW'] if op == 'door' else 2 * WinR + 0.12; a = (T - w) / 2; d = T - a
        pieces += [(0, a, y0, y1), (d, T, y0, y1)]
        if op == 'door': pieces.append((a, d, y0 + HO['DoorH'], y1))
        else: pieces += [(a, d, y0, y0 + WinC - w / 2), (a, d, y0 + WinC + w / 2, y1)]
    seed = int(e[1] * 7 + e[2] * 13 + level * 5 + (3 if e[0] else 0))
    p0, u, n = frame(e)
    for (s0, s1, ya, yb) in pieces:
        edge_box(b, e, s0, s1, ya, yb, -h, h, Mortar)
        stones(b, e, side, s0, s1, ya, yb, seed)
        # the inside face: mother-of-pearl
        ni = -h - 0.005 if side > 0 else h + 0.005
        P_ = lambda s, y: p0 + u * s + n * ni + UP * y
        cs = [nacre(y, (p0 + u * s).x + (p0 + u * s).z) for s, y in ((s0, ya), (s1, ya), (s1, yb), (s0, yb))]
        b._emit([P_(s0, ya), P_(s1, ya), P_(s1, yb), P_(s0, yb)], [(0, 1, 2, 3)], cs, False)
    # the frieze: a band of coral stone at the top with a little scallop in the middle of each tile
    o0, o1 = (h, h + 0.07) if side > 0 else (-h - 0.07, -h)
    edge_box(b, e, -0.02, T + 0.02, y1 - 0.2, y1, o0, o1, Band, 0.05)
    out = n * side
    b.stack.append(b.xf @ Matrix.Translation(p0 + u * (T / 2) + out * (h + 0.07) + UP * (y1 - 0.24)) @ Matrix.Rotation(math.atan2(-out.x, -out.z), 4, 'Y') @ Matrix.Scale(1, 4))
    scallop(b, 0.3, ShellOut[seed % 3], None, 9, 2.4, 0.2, 0.025, 24, 5); b.stack.pop()
    # what has settled on it
    if op is None and H(seed, 8) < 0.6:
        q = p0 + u * (0.3 + 0.9 * H(seed, 9)) + out * (h + 0.06) + UP * (y0 + 0.5 + 1.6 * H(seed, 10))
        b.stack.append(b.xf @ Matrix.Translation(q) @ Matrix.Rotation(math.atan2(-out.x, -out.z), 4, 'Y') @ Matrix.Rotation(H(seed, 11) * 2 - 1, 4, 'Z'))
        scallop(b, 0.16, ShellOut[(seed + 1) % 3], None, 9, 2.4, 0.2, 0.02, 20, 4); b.stack.pop()
    if op is None and H(seed, 1) < 0.5: barnacles(b, p0 + u * (0.3 + 0.9 * H(seed, 2)) + out * (h + 0.035) + UP * (y0 + 0.4 + 1.2 * H(seed, 3)), out, seed)
    if op is None and H(seed, 4) < 0.25: starfish(b, p0 + u * (0.4 + 0.7 * H(seed, 5)) + out * (h + 0.04) + UP * (y0 + 0.8 + 1.0 * H(seed, 6)), out, [hx('#f0755c'), hx('#9d76dc'), hx('#f2c14e')][seed % 3])
    if op: sea_opening(b, e, side, op, y0, y1, level)

def sea_opening(b, e, side, op, y0, y1, level):
    h = WallT / 2; p0, u, n = frame(e); out = n * side
    if op == 'door':
        a = (T - HO['DoorW']) / 2; d = T - a; top = y0 + HO['DoorH']; c = p0 + u * (T / 2) + UP * (top - ArchR)
        plate_round(b, c, u, n, ArchR, ArchR, -h, h, Mortar, True)
        # the rim: a fat roll of coral up the jambs and round the arch, a scallop fan over it, a rock for a step
        path = [p0 + u * a + UP * y0] + [c + (u * -math.cos(tau * k / 32) + UP * math.sin(tau * k / 32)) * (ArchR + 0.02) for k in range(17)] + [p0 + u * d + UP * y0]
        for sgn in (-1, 1): b.tube([q + n * sgn * (h + 0.02) for q in path], 0.09, CoralPale, 8)
        b.stack.append(b.xf @ Matrix.Translation(c + out * (h + 0.1) + UP * (ArchR - 0.12)) @ Matrix.Rotation(math.atan2(-out.x, -out.z), 4, 'Y'))
        scallop(b, 0.62, ShellOut[1], None, 13, 2.2, 0.2, 0.04); b.stack.pop()
        # a curtain of kelp hung in the wall's middle, parted where one swims through
        for k in range(12):
            s = a + 0.04 + (d - a - 0.08) * k / 11; t = (s - T / 2) / (d - a) * 2; yt = c.y + math.sqrt(max(0, ArchR ** 2 - (s - T / 2) ** 2)) - 0.03
            foot = p0 + u * s + UP * yt; tip = p0 + u * (s + t * 0.18) + UP * (y0 + 0.12 + 0.1 * H(k, 9)) + n * (0.03 * math.sin(k * 1.7))
            b.blade(foot, tip, 0.085, Kelp, 0.08 * (1 if k % 2 else -1), 4, KelpTip, 0.1)
        if level == 0:
            q = p0 + u * (T / 2) + out * (h + 0.35) + UP * 0.02; b.lump(q, (0.7, 0.14, 0.32), Rock, 8, 1, 0.12)
    else:
        c = p0 + u * (T / 2) + UP * (y0 + WinC); half = WinR + 0.06
        plate_round(b, c, u, n, half, WinR, -h, h, Mortar)
        # the rim: mother-of-pearl rings both sides, pearls round it like rivets
        for sgn in (-1, 1):
            q = c + n * sgn * (h + 0.03)
            ring = [q + (u * math.cos(tau * k / 28) + UP * math.sin(tau * k / 28)) * (WinR + 0.03) for k in range(29)]
            b.tube(ring, 0.07, hx('#efe2f4'), 8, False)
            if sgn == side:
                for k in range(8): b.sphere(q + (u * math.cos(tau * k / 8 + 0.4) + UP * math.sin(tau * k / 8 + 0.4)) * (WinR + 0.13) + out * 0.03, 0.045, Pearl, 4, 8)
        disc = [c + (u * math.cos(tau * k / 24) + UP * math.sin(tau * k / 24)) * WinR for k in range(24)]
        WGL._emit(disc, [tuple(range(24))], SeaGlass, False)
        # (a cross of coral over the glass, like the land's glazing bars)
        b.cyl(c - u * WinR, c + u * WinR, 0.025, 0.025, CoralPale, 6); b.cyl(c - UP * WinR, c + UP * WinR, 0.025, 0.025, CoralPale, 6)

def sea_plinth(b, e, side, s0, s1):
    """A foot of sea rocks: lumps along the wall."""
    p0, u, n = frame(e); out = n * side; h = WallT / 2
    edge_box(b, e, s0, s1, -0.25, 0.3, -h, h, RockD)
    k = 0; s = s0
    while s < s1 - 0.05:
        l = min(s1 - s, 0.42 + 0.25 * H(int(p0.x * 7 + p0.z * 3), k)); q = p0 + u * (s + l / 2) + out * (h + 0.02) + UP * 0.12
        b.lump(q, (l * 0.6, 0.24 + 0.06 * H(k, 2), 0.2), shade(Rock, (H(k, 7) - 0.5) * 0.15), int(q.x * 10 + q.z * 3) + k, 1, 0.14)
        s += l; k += 1
    for k in range(3):
        if H(int(p0.x * 5 + p0.z * 11), k + 20) < 0.55: continue
        q = p0 + u * (s0 + (s1 - s0) * H(int(p0.x * 3 + p0.z), k + 30)) + out * (h + 0.28) + UP * 0.0
        b.stack.append(b.xf @ Matrix.Translation(q) @ Matrix.Rotation(k * 2.0, 4, 'Y') @ Matrix.Scale(0.8, 4))
        if k == 1: G['anemone'](b, hx('#e88cc0'), hx('#fff0f6'))
        else: G['grass'](b, hx('#5fae5a'))
        b.stack.pop()

def sea_post(b, x, z, y0, y1, col):
    """A twisted shell column at a corner, a whorl at its foot and a little cap."""
    n = int((y1 - y0) / 0.12)
    prof = [(0.2 + 0.03 * math.sin(i * 0.9), y0 + (y1 - y0) * i / n) for i in range(n + 1)]
    b.turned(Vector((x, 0, z)), prof, hx('#f6e7da'), 10, 5, lambda i: mix(hx('#f6e7da'), hx('#d8c2ec'), 0.5 + 0.5 * math.sin(i * 0.5)),
             lambda j: 1.0 + (0.18 if j % 2 else 0.0), 0.25)
    b.lump(Vector((x, y1 - 0.08, z)), (0.27, 0.13, 0.27), Band, 4, 1, 0.08)

for k, v in (('wall_edge', sea_wall_edge), ('plinth', sea_plinth), ('corner_post', sea_post)): HO[k] = v
HO['StoneC'] = Rock

# the roof of shells (seahouse.py)
plain = HO['puff_sheet']; bump, RTh = HO['bump'], HO['RoofTh']
def scallops(b, P_, nu, nt, col):
    nrm = plain(b, P_, nu, nt, dark(col, 0.25)); rows = 9; rr = random.Random(3)
    pal = [col, hx('#f58f78'), hx('#f9a995'), hx('#fbc4ae'), hx('#f58f78')]
    for k in range(rows - 1, -1, -1):
        t0 = k / rows; wide = (P_(1, t0) - P_(0, t0)).length; n = max(1, round(wide / 0.62))
        for i in range(-1 if k % 2 else 0, n):
            u0 = (i + (0.5 if k % 2 else 0)) / n; u1 = u0 + 1 / n; c = pal[rr.randrange(5)]
            if u1 < 0.02 or u0 > 0.98: continue
            um = (u0 + u1) / 2; tt = min(1, t0 + 1.35 / rows)
            def Q(u, t, up): u = max(0, min(1, u)); t = max(0, min(1, t)); return P_(u, t) + nrm * (RTh + bump(t) + up)
            top = Q(um, tt, 0.02); m = 8; pts = []
            for j in range(m + 1):
                a = math.pi * j / m; pts.append(Q(um - math.cos(a) * (u1 - u0) * 0.52, t0 + (1 - math.sin(a)) * 0.5 / rows, 0.09 + (0.02 if j % 2 else 0)))
            pts = [Q(um - (u1 - u0) * 0.4, tt, 0.02)] + pts + [Q(um + (u1 - u0) * 0.4, tt, 0.02)]
            for j in range(len(pts) - 1):
                cc = light(c, 0.28) if j % 2 else c; b.tri(top, pts[j], pts[j+1], light(c, 0.05), cc, cc)
                b.tri(pts[j], pts[j+1], pts[j+1] - nrm * 0.09, dark(c, 0.2)); b.tri(pts[j], pts[j+1] - nrm * 0.09, pts[j] - nrm * 0.09, dark(c, 0.2))
    return nrm
HO['puff_sheet'] = scallops
HO['P'].Wood = hx('#b07a8a')        # (the roof's underside)

# ---------------------------------------------------------------- the furniture (each on the floor at the origin, its
# front toward -z, its back toward +z: against the wall)
def clam_bed(b):
    """Two tiles square: a giant clam open, its lower valve the bed with a sponge mattress, pearl pillows and a blanket
    of kelp, its upper valve stood up behind as the headboard."""
    bowl(b, (0, 0.06, 0), 1.3, 1.25, 0.5, 7, ShellOut[0], lambda u, v: nacre(v * 2, u * 4), 0.07)
    for k, (x, z) in enumerate(((-0.8, -0.8), (0.8, -0.8), (-0.8, 0.8), (0.8, 0.8))): b.lump((x, 0.06, z), (0.16, 0.1, 0.16), CoralPale, 40 + k, 1)
    b.lump((0, 0.5, 0.05), (1.02, 0.14, 1.0), Sponge, 11, 2, 0.05, 0.12)
    for k in range(14): a = k * 2.4; r = 0.85 * math.sqrt((k + 0.5) / 14); b.ellipsoid((math.cos(a) * r, 0.635, math.sin(a) * r * 0.9 + 0.05), (0.05, 0.012, 0.05), SpongeHole, 3, 8)
    for x in (-0.42, 0.42): b.lump((x, 0.7, 0.62), (0.34, 0.13, 0.2), Pearl, 21 + int(x * 10), 2, 0.04, 0.1)
    b.round_box((0, 0.64, -0.38), (1.9, 0.12, 1.05), 0.06, hx('#4fa38f'), 3)
    for k in range(5): b.round_box((-0.76 + k * 0.38, 0.705, -0.38), (0.07, 0.02, 1.0), 0.01, hx('#78c2a6'), 2)
    b.stack.append(b.xf @ Matrix.Translation((0, 0.42, 1.18)) @ Matrix.Rotation(math.radians(-14), 4, 'X') @ Matrix.Rotation(math.pi, 4, 'Y'))
    scallop(b, 1.55, ShellOut[0], None, 9, 2.2, 0.12, 0.06, 60, 12); b.stack.pop()

def pearl_lamp(b, gl):
    """A coral stalk holding up an open scallop with a glowing pearl in it."""
    b.lump((0, 0.08, 0), (0.24, 0.1, 0.24), RockD, 5, 1, 0.15)
    b.limb([(0, 0.1, 0), (0.06, 0.6, 0.02), (-0.04, 1.05, 0), (0, 1.32, 0)], [0.07, 0.055, 0.05, 0.045], Coral, 6, 2)
    b.limb([(0.04, 0.62, 0.01), (0.2, 0.82, 0), (0.24, 1.0, 0.02)], [0.04, 0.03, 0.02], Coral, 5, 3, None, CoralPale)
    b.limb([(-0.02, 0.85, 0), (-0.2, 1.0, 0.02), (-0.22, 1.12, 0)], [0.035, 0.026, 0.018], Coral, 5, 4, None, CoralPale)
    b.stack.append(b.xf @ Matrix.Translation((0, 1.3, 0.06)) @ Matrix.Rotation(math.radians(-55), 4, 'X'))
    scallop(b, 0.36, ShellOut[2], None, 11, 2.6, 0.3, 0.025, 30, 6); b.stack.pop()
    gl.sphere((0, 1.46, -0.04), 0.15, Pearl, 8, 12)

def coral_shelf(b):
    """Against a wall, tall: two branching coral uprights and three slabs of pale stone, with shells and sea glass on them."""
    for x, s in ((-0.55, 1), (0.55, 2)):
        b.limb([(x, 0, 0.18), (x + 0.04, 0.7, 0.2), (x - 0.03, 1.4, 0.18), (x, 2.0, 0.2)], [0.08, 0.07, 0.065, 0.05], hx('#e8806f'), 6, s, None, CoralPale)
        for k, y in enumerate((0.45, 1.1, 1.7)):
            sx = -1 if x > 0 else 1
            b.limb([(x, y, 0.2), (x - sx * 0.05, y + 0.18, 0.05), (x - sx * 0.1, y + 0.3, -0.05)], [0.04, 0.03, 0.02], hx('#e8806f'), 5, s * 10 + k, None, CoralPale)
    for k, y in enumerate((0.35, 0.95, 1.55)): b.lump((0, y, 0.05), (0.68, 0.055, 0.3), hx('#efe4d4'), 30 + k, 1, 0.05, 0.1, None, 0.7)
    b.cyl((-0.3, 0.41, 0.05), (-0.3, 0.72, 0.05), 0.08, 0.06, hx('#76c9b4'), 8); b.cyl((-0.3, 0.72, 0.05), (-0.3, 0.82, 0.05), 0.03, 0.03, hx('#76c9b4'), 6)
    b.cyl((-0.1, 0.41, 0.0), (-0.1, 0.6, 0.0), 0.07, 0.07, hx('#8fb6e8'), 8)
    for k in range(4): b.sphere((0.2 + 0.07 * k, 0.45, -0.05 + 0.04 * (k % 2)), 0.04, Pearl, 4, 8)
    b.stack.append(b.xf @ Matrix.Translation((0.2, 1.01, 0.1)) @ Matrix.Rotation(math.pi, 4, 'Y')); scallop(b, 0.22, ShellOut[1], None, 9, 2.4, 0.2, 0.02, 24, 5); b.stack.pop()
    b.stack.append(b.xf @ Matrix.Translation((-0.3, 1.01, 0.08)) @ Matrix.Rotation(math.pi, 4, 'Y')); scallop(b, 0.18, ShellOut[0], None, 9, 2.4, 0.2, 0.02, 24, 5); b.stack.pop()
    starfish(b, Vector((0.25, 1.64, 0.25)), Vector((0, 0, -1)), hx('#f0755c'), 0.16)
    b.lump((-0.25, 1.68, 0.05), (0.12, 0.08, 0.1), hx('#c97fd0'), 12, 1)

def clam_chest(b):
    """A closed clam on coral feet, a pearl for its clasp."""
    for x, z in ((-0.3, -0.15), (0.3, -0.15), (0, 0.22)): b.lump((x, 0.07, z), (0.09, 0.08, 0.09), CoralPale, int(x * 10 + z * 7) + 3, 1)
    for sgn in (1, -1):
        def F(u, v, sgn=sgn):
            a = u * tau; w = math.cos(a * 9); r = math.sin(v * math.pi / 2)
            return Vector((math.sin(a) * 0.52 * r * (1 + 0.04 * w * v), 0.36 + sgn * (0.24 * math.cos(v * math.pi / 2)) + 0.025 * w * v ** 3, math.cos(a) * 0.36 * r * (1 + 0.04 * w * v)))
        surf(b, F, 54, 8, lambda u, v: mix(ShellOut[0] if sgn > 0 else hx('#b58ed4'), light(ShellOut[0], 0.5), (0.5 + 0.5 * math.cos(u * tau * 9)) * 0.8), None)
    b.sphere((0, 0.38, -0.36), 0.06, Pearl, 6, 10)

def rock_table(b):
    """A slab of pale stone on a foot of brain coral, a scallop dish of pearls on it."""
    b.lump((0, 0.32, 0), (0.24, 0.34, 0.24), hx('#8fbf9c'), 17, 2, 0.06, 0.1, None, 0.0, lambda d: hx('#6a9e7a') if math.sin(d.x * 13 + 2.4 * math.sin(d.z * 6)) * math.sin(d.y * 11) > 0.25 else None)
    b.lump((0, 0.7, 0), (0.62, 0.07, 0.6), hx('#d9c7ae'), 18, 2, 0.06, 0.1, None, 0.6)
    b.stack.append(b.xf @ Matrix.Translation((0.05, 0.78, 0.12)) @ Matrix.Rotation(math.radians(-80), 4, 'X')); scallop(b, 0.22, ShellOut[2], None, 9, 2.6, 0.35, 0.02, 26, 6); b.stack.pop()
    for k in range(3): b.sphere((0.05 + 0.05 * math.cos(k * 2.1), 0.83, 0.02 + 0.05 * math.sin(k * 2.1)), 0.04, Pearl, 4, 8)

def sponge_pouf(b):
    """A barrel sponge, ridged, hollow at the top: a pouf to lean on."""
    prof = [(0.2, 0.0), (0.27, 0.06), (0.3, 0.2), (0.29, 0.36), (0.26, 0.44), (0.2, 0.46), (0.17, 0.4), (0.15, 0.3)]
    b.turned((0, 0, 0), prof, hx('#ef9a5b'), 16, 4, lambda i: [hx('#d9783e'), hx('#ef9a5b'), hx('#f4ad6c'), hx('#f4ad6c'), hx('#f7c08a'), hx('#f7c08a'), hx('#b8622c'), hx('#8f4a22')][i],
             lambda j: 1.0 + (0.09 if j % 2 else -0.03), 0.0, 0.02)
    b.cyl((0, 0.29, 0), (0, 0.31, 0), 0.16, 0.16, hx('#7a3c1c'), 12)

def sand_dollar_rug(b):
    """Flat on the floor: a big sand dollar, its petals in dots."""
    b.cyl((0, 0, 0), (0, 0.03, 0), 1.25, 1.22, hx('#f1d9bd'), 36); b.ring((0, 0.03, 0), 1.2, 0.04, hx('#d8c6a8'), 36, 6)
    for k in range(5):
        a = tau * k / 5 - math.pi / 2; d = Vector((math.cos(a), 0, math.sin(a))); sd = Vector((-d.z, 0, d.x))
        for j in range(9):
            t = j / 8; w = math.sin(t * math.pi) * 0.17
            for s in (-1, 1): b.ellipsoid(d * (0.18 + t * 0.62) + sd * s * w + UP * 0.034, (0.035, 0.008, 0.035), hx('#b89d7a'), 2, 6)
    b.ellipsoid((0, 0.034, 0), (0.08, 0.01, 0.08), hx('#b89d7a'), 2, 8)

def shell_mirror(b):
    """A mermaid's looking glass: a low stone dresser on coral legs, a big scallop frame stood on it round an oval mirror."""
    for x in (-0.5, 0.5): b.limb([(x, 0, 0.1), (x * 1.05, 0.25, 0.1), (x, 0.5, 0.1)], [0.06, 0.05, 0.06], Coral, 6, int(x * 10) + 7)
    b.lump((0, 0.56, 0.1), (0.66, 0.08, 0.28), hx('#eadfce'), 19, 2, 0.05, 0.1, None, 0.6)
    b.stack.append(b.xf @ Matrix.Translation((0, 0.6, 0.3)) @ Matrix.Rotation(math.pi, 4, 'Y')); scallop(b, 1.0, hx('#f7c6d4'), None, 11, 2.3, 0.08, 0.05, 50, 10); b.stack.pop()
    b.stack.append(b.xf @ Matrix.Translation((0, 1.12, 0.26))); b.ellipsoid((0, 0, 0), (0.33, 0.36, 0.02), hx('#d9f1f6'), 6, 24); b.stack.pop()
    for k in range(18): a = tau * k / 18; b.sphere((math.cos(a) * 0.36, 1.12 + math.sin(a) * 0.39, 0.22), 0.035, Pearl, 4, 8)
    b.lump((0.35, 0.68, -0.02), (0.08, 0.06, 0.06), hx('#c97fd0'), 14, 1); b.sphere((-0.38, 0.66, -0.02), 0.05, Pearl, 5, 8)

def jelly_lantern(b, gl):
    """A tall stand of twisted kelp stalk hung with a round glass, three glowing jellyfish in it."""
    b.lump((0, 0.06, 0), (0.22, 0.08, 0.22), RockD, 6, 1)
    b.limb([(0, 0.05, 0), (0.04, 0.8, 0), (-0.02, 1.5, 0), (0.05, 1.95, 0), (0.25, 2.1, 0), (0.42, 2.0, 0)], [0.05, 0.045, 0.04, 0.035, 0.03, 0.025], hx('#5d8f4a'), 6, 7)
    c = Vector((0.42, 1.62, 0)); b.limb([(0.42, 2.0, 0), (0.42, 1.92, 0)], [0.012, 0.012], hx('#3d5f34'), 4, 1)
    b.ring(c + UP * 0.3, 0.07, 0.02, hx('#c9a26a'), 10, 5)
    GLASS.sphere(c, 0.3, hx('#d8f6f4'), 12, 18)
    for k, (dx, dy, dz, col) in enumerate(((-0.08, 0.06, 0.02, hx('#ff9ad5')), (0.1, -0.04, -0.05, hx('#9ef0ff')), (0.0, -0.1, 0.1, hx('#d8a8ff')))):
        p = c + Vector((dx, dy, dz)); gl.ellipsoid(p, (0.07, 0.055, 0.07), col, 5, 10, -0.1)
        for j in range(4): a = tau * j / 4 + k; gl.limb([p + Vector((math.cos(a) * 0.04, -0.01, math.sin(a) * 0.04)), p + Vector((math.cos(a) * 0.05, -0.08, math.sin(a) * 0.05)), p + Vector((math.cos(a) * 0.03, -0.14, math.sin(a) * 0.03))], [0.008, 0.006, 0.003], col, 3, j)

PROPS = [('clam_bed', clam_bed, 2, 2), ('pearl_lamp', pearl_lamp, 1, 1), ('coral_shelf', coral_shelf, 1, 1), ('clam_chest', clam_chest, 1, 1),
         ('rock_table', rock_table, 1, 1), ('sponge_pouf', sponge_pouf, 1, 1), ('sand_dollar_rug', sand_dollar_rug, 2, 2),
         ('shell_mirror', shell_mirror, 1, 1), ('jelly_lantern', jelly_lantern, 1, 1)]
NEEDS_GLOW = {'pearl_lamp', 'jelly_lantern'}

B = FB(); GL = FB(); GLASS = FB(); GRD = FB(); WGL = FB()
def put(fn, p, yaw=0.0, glow=False):
    m = Matrix.Translation(Vector(p)) @ Matrix.Rotation(yaw, 4, 'Y')
    for bb in (B, GL): bb.stack.append(m)
    GLASS.stack.append(m)
    fn(B, GL) if glow else fn(B)
    for bb in (B, GL, GLASS): bb.stack.pop()

def mosaic(x0, z0, x1, z1, y):
    """The floor: sand with a mosaic of shell chips, a ring of them round the middle."""
    GRD.box(Vector(((x0 + x1) / 2, y - 0.04, (z0 + z1) / 2)), (x1 - x0, 0.08, z1 - z0), hx('#ead8b0'))
    rd = random.Random(4); cx, cz = (x0 + x1) / 2, (z0 + z1) / 2; cols = [hx('#fff0dc'), hx('#f7c3b4'), hx('#e8d2f0'), hx('#bfe6df'), hx('#f2d39a')]
    for k in range(int((x1 - x0) * (z1 - z0) * 3.5)):
        x, z = x0 + 0.08 + (x1 - x0 - 0.16) * rd.random(), z0 + 0.08 + (z1 - z0 - 0.16) * rd.random()
        r = math.hypot(x - cx, z - cz); ring = abs(r - 1.9) < 0.18 or abs(r - 1.45) < 0.08
        c = cols[1] if ring else cols[rd.randrange(5)]
        if not ring and rd.random() < 0.6: continue
        GRD.ellipsoid((x, y + 0.002, z), (0.07 if ring else 0.05, 0.006, 0.06 if ring else 0.045), c if ring or rd.random() < 0.55 else shade(hx('#ead8b0'), -0.06), 2, 6)

def env_ground(ext=40, skip=None):
    def gy(x, z): return 0.08 * math.sin(x * 0.7 + 1.3 * math.sin(z * 0.4)) * sm((math.hypot(x, z) - 8) / 4)
    NN = 90; xs = [math.copysign(abs(u) ** 1.7, u) * ext for u in [-1 + 2 * i / NN for i in range(NN + 1)]]
    for i in range(NN):
        for j in range(NN):
            P = [Vector((xs[i+a], gy(xs[i+a], xs[j+c]), xs[j+c])) for a, c in ((0,0),(1,0),(1,1),(0,1))]
            c = shade(hx('#ecd9ac'), (H(i, j) - 0.5) * 0.05); GRD.tri(P[0], P[1], P[2], c); GRD.tri(P[0], P[2], P[3], c)

def garden(n, r0, r1, keep):
    rd = random.Random(5); cr = [('#f2806b', '#ffd9c8'), ('#e88cc0', '#fff0f6'), ('#f2c14e', '#fff3c8'), ('#7f6bd8', '#d8cffa'), ('#5cc0b4', '#d4fff6')]
    for k in range(n):
        a_ = rd.random() * tau; r = r0 + (r1 - r0) * rd.random() ** 1.4; x, z = math.cos(a_) * r, math.sin(a_) * r
        if not keep(x, z): continue
        cc = [hx(c) for c in cr[rd.randrange(5)]]; w = rd.random(); s_ = 0.9 + rd.random() * 1.1; y_ = rd.random() * 6
        GRD.stack.append(Matrix.Translation((x, 0, z)) @ Matrix.Rotation(y_, 4, 'Y') @ Matrix.Scale(s_, 4))
        if w < .3: G['branch'](GRD, *cc)
        elif w < .45: G['fan'](GRD, *cc)
        elif w < .6: G['anemone'](GRD, *cc)
        elif w < .75: G['rock'](GRD, 7 + k)
        else: G['grass'](GRD, hx('#5fae5a'))
        GRD.stack.pop()

if VIEW == 'outside':
    # a house of two storeys, the door in front, portholes all round
    ops = {(0, False, 1, 0): 'window', (0, False, 2, 0): 'door', (0, False, 3, 0): 'window', (1, False, 1, 0): 'window', (1, False, 3, 0): 'window',
           (0, True, 0, 1): 'window', (1, True, 0, 2): 'window', (0, True, 5, 2): 'window', (1, True, 5, 1): 'window'}
    HO['house']('shell', 0, 5, 4, 2, 'gable', False, Mortar, {k: v for k, v in ops.items()}, sc=sc)
    bpy.data.objects['shell'].location.x -= 3.75; bpy.data.objects['shell'].location.y += 3
    env_ground(); garden(80, 8, 22, lambda x, z: not (z < -2 and abs(x) < 6))
    eye, at, lens = Vector((5.5, 3.2, -15.0)), Vector((0.3, 3.0, -2)), 36
elif VIEW == 'inside':
    # a room of five tiles by four with its front wall and roof away: the furniture as the furnisher would put it
    ops = {(0, False, 2, 4): 'window', (0, True, 0, 2): 'window', (0, True, 5, 1): 'door', (0, True, 5, 3): 'window'}
    HO['pitched_roof'] = lambda *a, **k: 0
    real = HO['wall_edge']
    HO['wall_edge'] = lambda b, e, side, *a: None if (not e[0] and e[2] == 0) else real(b, e, side, *a)
    plin = HO['plinth']; HO['plinth'] = lambda b, e, side, s0, s1: None if (not e[0] and e[2] == 0) else plin(b, e, side, s0, s1)
    HO['house']('shell', 0, 5, 4, 1, 'gable', False, Mortar, ops, sc=sc)
    bpy.data.objects['shell'].location.x -= 3.75; bpy.data.objects['shell'].location.y += 3
    ox, oz = -3.75, -3.0
    mosaic(ox, oz, ox + 7.5, oz + 6.0, Foundation + 0.01)
    f = Foundation + 0.01; tile = lambda i, j: (ox + (i + 0.5) * T, f, oz + (j + 0.5) * T)
    put(clam_bed, (ox + 1.5, f, oz + 6.0 - 1.5), 0)
    put(pearl_lamp, tile(2, 3.15), 0, True)
    put(shell_mirror, tile(4, 3.1), 0)
    put(coral_shelf, tile(0.1, 0.5), -math.pi / 2)
    put(clam_chest, tile(4.15, 2), math.pi / 2)
    put(sand_dollar_rug, (ox + 3.9, f, oz + 2.2))
    put(rock_table, (ox + 3.9, f, oz + 2.2))
    put(sponge_pouf, (ox + 3.0, f, oz + 1.6)); put(sponge_pouf, (ox + 4.8, f, oz + 2.7))
    put(jelly_lantern, tile(0.1, 3.1), math.pi * 0.75, True)
    env_ground()
    eye, at, lens = Vector((0.9, 6.4, -6.6)), Vector((0.0, 0.7, 0.4)), 26
else:
    xs = 0
    for i, (n_, fn, w, d) in enumerate(PROPS):
        x = 8.3 - [0, 2.7, 4.6, 6.5, 8.3, 9.8, 11.8, 14.6, 16.6][i]
        put(fn, (x, 0, 0), 0, n_ in NEEDS_GLOW)
    env_ground()
    eye, at, lens = Vector((0.0, 3.4, -11.0)), Vector((0.0, 0.8, 0)), 22

obs = [B.build('sea', 0, 0, sc), GRD.build('ground', 0, 0, sc)]
go = GL.build('glow', 0, 0, sc) if GL.v else None
wo = WGL.build('panes', 0, 0, sc) if WGL.v else None
if wo: wo.location = bpy.data.objects['shell'].location
gs = GLASS.build('glass', 0, 0, sc) if GLASS.v else None
# ---------------------------------------------------------------- water: fog by distance, a net of light on what faces up
FOG = (0.035, 0.30, 0.43, 1)
def fog(mat, emis=0.0, caus=True):
    nt = mat.node_tree; N = nt.nodes; L = nt.links; o = next(n for n in N if n.type == 'OUTPUT_MATERIAL'); src = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    at_ = next((n for n in N if n.type == 'ATTRIBUTE'), None)
    if emis: L.new(at_.outputs['Color'], src.inputs['Emission Color']); src.inputs['Emission Strength'].default_value = emis
    elif caus:
        geo = N.new('ShaderNodeNewGeometry'); vo = N.new('ShaderNodeTexVoronoi'); vo.feature = 'DISTANCE_TO_EDGE'; vo.inputs['Scale'].default_value = 0.75
        ns = N.new('ShaderNodeTexNoise'); ns.inputs['Scale'].default_value = 0.6; mx = N.new('ShaderNodeVectorMath'); mx.operation = 'ADD'; L.new(geo.outputs['Position'], ns.inputs['Vector']); L.new(geo.outputs['Position'], mx.inputs[0]); L.new(ns.outputs['Color'], mx.inputs[1]); L.new(mx.outputs[0], vo.inputs['Vector'])
        mr = N.new('ShaderNodeMapRange'); mr.inputs[1].default_value = 0.0; mr.inputs[2].default_value = 0.11; mr.inputs[3].default_value = 1; mr.inputs[4].default_value = 0; L.new(vo.outputs['Distance'], mr.inputs[0])
        sx = N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'], sx.inputs[0]); m1 = N.new('ShaderNodeMath'); m1.operation = 'MULTIPLY'; m1.use_clamp = True; L.new(sx.outputs['Z'], m1.inputs[0]); L.new(mr.outputs[0], m1.inputs[1])
        m2 = N.new('ShaderNodeMath'); m2.operation = 'MULTIPLY'; m2.inputs[1].default_value = 0.25; L.new(m1.outputs[0], m2.inputs[0]); L.new(at_.outputs['Color'], src.inputs['Emission Color']); L.new(m2.outputs[0], src.inputs['Emission Strength'])
    cd = N.new('ShaderNodeCameraData'); m = N.new('ShaderNodeMapRange'); m.inputs[1].default_value = 17; m.inputs[2].default_value = 58; m.inputs[3].default_value = 0; m.inputs[4].default_value = 1; L.new(cd.outputs['View Distance'], m.inputs[0])
    po = N.new('ShaderNodeMath'); po.operation = 'POWER'; po.inputs[1].default_value = 0.75; L.new(m.outputs[0], po.inputs[0])
    em = N.new('ShaderNodeEmission'); em.inputs[0].default_value = FOG; mi = N.new('ShaderNodeMixShader'); L.new(po.outputs[0], mi.inputs[0]); L.new(src.outputs[0], mi.inputs[1]); L.new(em.outputs[0], mi.inputs[2]); L.new(mi.outputs[0], o.inputs['Surface'])
base = bpy.data.materials['Toon']; bare = base.copy(); fog(base)
gm = bare.copy(); fog(gm, 1.6)
def setm(o, m): o.data.materials.clear(); o.data.materials.append(m)
if go: setm(go, gm)
if wo: setm(wo, gm)
if gs:
    glm = bpy.data.materials.new('Glass'); glm.use_nodes = True; bs = next(n for n in glm.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value = (0.8, 0.97, 0.98, 1); bs.inputs['Roughness'].default_value = 0.05; bs.inputs['Alpha'].default_value = 0.25; setm(gs, glm)
w = bpy.data.worlds.new('Sea'); sc.world = w; w.use_nodes = True; nt = w.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND'); bg.inputs[1].default_value = 1.15
ge = nt.nodes.new('ShaderNodeTexCoord'); sp = nt.nodes.new('ShaderNodeSeparateXYZ'); ra = nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(ge.outputs['Generated'], sp.inputs[0]); mrr = nt.nodes.new('ShaderNodeMapRange'); mrr.inputs[1].default_value = -1; nt.links.new(sp.outputs['Z'], mrr.inputs[0]); nt.links.new(mrr.outputs[0], ra.inputs[0]); nt.links.new(ra.outputs[0], bg.inputs[0])
ra.color_ramp.elements[0].position = 0.5; ra.color_ramp.elements[0].color = FOG; ra.color_ramp.elements[1].position = 0.85; ra.color_ramp.elements[1].color = (0.35, 0.85, 0.9, 1)
def lamp(kind, e, c, loc=(0, 0, 0), rot=(0, 0, 0), size=0.3):
    l = bpy.data.lights.new('l', kind); l.energy = e; l.color = c; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); p = Vector(loc); o.location = (p.x, -p.z, p.y); o.rotation_euler = rot
    if kind == 'POINT': l.shadow_soft_size = size
    else: l.angle = 0.12
    return o
lamp('SUN', 2.6 if VIEW == 'inside' else 4.0, (1.0, 0.95, 0.82), rot=(math.radians(40), 0, math.radians(24)))
if VIEW == 'inside':
    lamp('POINT', 25, (1.0, 0.85, 0.6), (-1.0, 1.6, 2.4), size=0.2); lamp('POINT', 15, (0.8, 0.7, 1.0), (-3.0, 1.8, -0.4), size=0.2)
cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(cam); sc.camera = cam
e = Vector((eye.x, -eye.z, eye.y)); t = Vector((at.x, -at.z, at.y)); cam.location = e; cam.rotation_euler = (t - e).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = lens
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.device = 'CPU'
sc.render.resolution_x, sc.render.resolution_y = W_, H_; sc.render.resolution_percentage = 100
for v in ('AgX', 'Standard'):
    try: sc.view_settings.view_transform = v
    except Exception: pass
sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
