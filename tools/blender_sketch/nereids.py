# Pearlspire, the palace of the nereids, the sea folk, in the sea's south-east (Scripts/Nereids/PalaceMeshes*.cs mirror it
# part for part; the island, wards, towers, walls, temples, avenue and court are what WorldLayout.Palace.cs and
# Model/PalacePlan.cs lay out). Not scary and not childish: a graceful classical palace of white marble and
# mother-of-pearl, aquamarine domes with gold ribs, towers that end in spiral shells, built round a great trident of marble
# and gold seen from afar, its sea-glass and the great pearl before its crest shining at night, and marble statues of
# nereids (half women, half fish, calm, dignified). It execs nagahold.py (the old fortress there) for its helpers.
#   - the gate: an arch of nacre between columns under a scallop shell, doors of mother-of-pearl;
#   - the court: a mosaic star of the sea in the paving, pearl lamps, balustrades;
#   - the guardians: two nereids on the bastions, a conch at the lips (heralds), a trident upright beside them;
#   - the avenue: nereids on plinths, pearls that shine in their hands;
#   - the wards' walls: arcades with balustrades; the towers: fluted drums, a gallery of columns, a dome, a shell spire;
#   - the temples: columns all round, a tiled roof, a shell in each pediment;
#   - the sea gate over the avenue: an arch of marble one rows under, borne on the heads of two colossal nereids;
#   - the keep round the trident's shaft on the high ward, two colossal queens beside it, a hand on the shaft, pouring the sea out of
#     a shell;
#   - the sea grown over it, as over stone that has stood in it for ages: moss on all that faces up, thickest along the
#     rims, weed hanging from them, algae in runs down the walls, the stone the darker and greener the deeper; a coral or
#     an anemone here and there among the moss. The gold and the nacre show through. The statues are carved
#     (nereidstatue.py), the moss grown on them as on the rest.
# Renders headless like nagahold.py (same views, same ground and plan files):
#   blender -b --factory-startup --python tools/blender_sketch/nereids.py -- out.png VIEW samples width height GROUND PLAN
import os
S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
NAGA_LIB = True
exec(open(S + 'nagahold.py').read())

# (a row's colour list may be one short of the profile: the last row takes the one before)
_turned = FB.turned
def _safe_turned(self, centre, profile, col, sides=7, seed=0, row_color=None, *a, **kw):
    def rc(i):
        while i >= 0:
            try: return row_color(i)
            except IndexError: i -= 1
        return col
    return _turned(self, centre, profile, col, sides, seed, rc if row_color else None, *a, **kw)
FB.turned = _safe_turned
NIGHT = os.environ.get('NEREID_NIGHT', '0') == '1'      # NEREID_NIGHT=1: the same view by night, under a moon

# ---------------------------------------------------------------- colours
Marble, MarbleL, MarbleD, MarbleK = hexc('#e9e1d3'), hexc('#f8f4ec'), hexc('#cbbdab'), hexc('#a39282')
Nacre, NacreB, NacreP = hexc('#e6d9ec'), hexc('#cfe5ec'), hexc('#f3d6dc')        # mother-of-pearl: lavender, blue, pink sheens
Gold, GoldD, GoldL = hexc('#dcb553'), hexc('#a98838'), hexc('#f2d88a')
Aqua, AquaL, AquaD = hexc('#4fb5b3'), hexc('#7fd3cc'), hexc('#38908f')          # the domes' and roofs' glazed tiles
Coral, CoralL = hexc('#e9897d'), hexc('#f6b3a3')
Pale, PaleD = hexc('#efe6d2'), hexc('#d9ccb2')
Lit, Pearl, Fire, FireC = hexc('#ffe6ad'), hexc('#fdf8f0'), hexc('#ffd590'), hexc('#fff3d6')
Eye, Glim = hexc('#ffe9b8'), hexc('#ffa9d4')
Tide = hexc('#4fe0d0')                                                          # the trident's sea-glass inlays: lit at night
Bead = hexc('#f6f0f2')                                                          # a pearl that does not shine
GLOWS = (Lit, Pearl, Fire, FireC, Glim, Eye, Tide)
# (what nagahold's helpers use: the court's paving, the steps, the battered blocks)
Stone, StoneD, StoneL, StoneK = Marble, MarbleD, MarbleL, MarbleK
Wet, Deep = hexc('#b9ab95'), hexc('#8a7a68')
MossL, Moss, MossD, MossK, MossDry = hexc('#9fbf55'), hexc('#6f9a42'), hexc('#4b7234'), hexc('#365c3a'), hexc('#58703a')
Weed, Film = hexc('#3f6c4c'), hexc('#5f7f86')
CORALS = (hexc('#ee8a8a'), hexc('#f4a66a'), hexc('#b996dc'), hexc('#f2d27a'), hexc('#e77a9a'), hexc('#7ec8c0'))

# ---------------------------------------------------------------- building blocks
def column(b, x, z, y0, y1, r, seed, col=None):
    """A fluted column of marble on a moulded base, a capital with a gold band and an abacus over it."""
    b.turned((x, 0, z), [(r * 1.4, y0), (r * 1.4, y0 + 0.3 * r), (r * 1.15, y0 + 0.5 * r), (r, y0 + 0.75 * r), (r * 0.86, y1 - 0.75 * r), (r * 1.0, y1 - 0.6 * r),
                         (r * 1.3, y1 - 0.25 * r), (r * 1.4, y1)], col or Marble, 12, seed,
             lambda i: (MarbleD, MarbleL, Marble, col or Marble, Gold, MarbleL, MarbleL)[i], lambda j: 1.0 if j % 2 else 0.9)
    b.box((x, y1 + 0.14 * r, z), (2.9 * r, 0.28 * r, 2.9 * r), MarbleL)

def window(b, w, h, frame=0.2, light=None):
    """A window with a round head, its foot at the origin, looking along -Z: a gold frame, the light in it, a mullion."""
    def outline(ww, hh, y):
        r = ww * 0.5; pts = [V(-r, y, 0), V(r, y, 0)]
        for k in range(9): a = math.pi * k / 8; pts.append(V(r * math.cos(a), y + hh - r + r * math.sin(a), 0))
        return pts + [V(-r, y, 0)]
    for (W, Hh, y, z, c) in ((w + 2 * frame, h + 2 * frame, -frame, -0.06, Gold), (w, h, 0, -0.12, light or Lit)):
        P = [p + V(0, 0, z) for p in outline(W, Hh, y)]; ctr = V(0, y + Hh * 0.45, z)
        for k in range(len(P) - 1): b.tri(ctr, P[k], P[k + 1], c)
    if w > 0.8: b.box((0, (h - w * 0.5) * 0.5, -0.16), (0.08 * w, h - w * 0.5, 0.06), Gold)

def scallop(b, c, R, n=11, depth=None, spread=100.0, cols=(Nacre, NacreP), cup=0.0, rim=None):
    """A scallop shell standing in the XY plane about its hinge c, opening upward and looking along -Z: n rounded ribs
    fanning over spread degrees either side of up, the whole of it bulging toward the viewer, growth lines across the ribs,
    a gently scalloped rim, ears at the hinge."""
    c = V(*c); depth = R * 0.06 if depth is None else depth; rows, sub = 10, 6; A = math.radians(spread); bulge = R * 0.14 + cup * R
    def at(i, k, j):
        a = -A + 2 * A * (i + k / sub) / n; t = j / rows; rib = 0.5 + 0.5 * math.cos(math.tau * (k / sub - 0.5)) if False else math.sin(math.pi * k / sub)
        rr = R * (0.08 + 0.92 * t) * (1.0 + 0.03 * rib * t)
        return c + V(math.sin(a) * rr, math.cos(a) * rr, -depth * rib * (0.3 + 0.7 * t) - bulge * math.sin(math.pi * min(1.0, t * 0.85)) * math.cos(a * 0.6))
    for i in range(n):
        base = cols[i % len(cols)]
        for j in range(rows):
            band = 0.035 if (j // 2) % 2 else -0.02
            for k in range(sub):
                rib = math.sin(math.pi * (k + 0.5) / sub); col = shade(mix(dark(base, 0.08), light(base, 0.25), j / rows), band + 0.07 * (rib - 0.6))
                b.quad(at(i, k, j), at(i, k + 1, j), at(i, k + 1, j + 1), at(i, k, j + 1), col)
        if rim: b.sphere(tuple(at(i, sub // 2, rows) + V(0, 0, -0.02)), R * 0.03, rim, 4, 6)
    for s_ in (-1, 1):                                                                 # the ears
        p = [c + V(s_ * R * 0.05, -R * 0.02, -0.02), c + V(s_ * R * 0.26, -R * 0.02, -0.02), c + V(s_ * R * 0.22, R * 0.14, -0.04), c + V(s_ * R * 0.06, R * 0.12, -0.04)]
        b.quad(*p, cols[0])
        for q in range(3): b.quad(p[0].lerp(p[1], q / 3) + V(0, 0, -0.01), p[0].lerp(p[1], (q + 1) / 3) + V(0, 0, -0.01), p[3].lerp(p[2], (q + 1) / 3) + V(0, 0, -0.05), p[3].lerp(p[2], q / 3) + V(0, 0, -0.05), shade(cols[0], -0.05 * (q % 2)))

def conch(b, x, z, y0, r0, h, seed, whorls=6):
    """A spire like a tower shell: whorls narrowing upward, each bulging, a gold thread winding up the seams, a pearl on top."""
    ys = [y0 + h * (1 - 0.82 ** k) / (1 - 0.82 ** whorls) for k in range(whorls + 1)]; rs = [r0 * (1 - 0.9 * k / whorls) ** 1.1 for k in range(whorls + 1)]
    for k in range(whorls):
        hk = ys[k + 1] - ys[k]
        b.turned((x, 0, z), [(rs[k] * 0.9, ys[k]), (rs[k] * 1.06, ys[k] + hk * 0.3), (rs[k] * 1.0, ys[k] + hk * 0.7), (rs[k + 1] * 0.9, ys[k + 1])], Nacre, 14, seed + k,
                 lambda i: (NacreP, Nacre, MarbleL)[i], twist=0.12)
    pts = []
    for i in range(whorls * 12 + 1):
        t = i / 12; k = min(whorls - 1, int(t)); f = t - k; y = ys[k] + (ys[k + 1] - ys[k]) * f; r = (rs[k] + (rs[k + 1] - rs[k]) * f) * 0.92
        a = math.tau * t + seed; pts.append((x + math.cos(a) * r, y, z + math.sin(a) * r))
    b.tube(pts, max(0.04, r0 * 0.035), Gold, 5)
    b.sphere((x, ys[-1] + r0 * 0.12, z), max(0.25, r0 * 0.16), Pearl, 6, 10)

def dome(b, x, z, y, r, seed, h=0.9, ribs=12):
    """A dome of glazed tiles, gold ribs over it, a little lantern and a pearl on top."""
    prof = [(r * math.cos(math.radians(a)), y + r * h * math.sin(math.radians(a))) for a in range(0, 91, 10)]
    b.turned((x, 0, z), prof, Aqua, 24, seed, lambda i: (AquaD, Aqua, AquaL, Aqua, AquaL, Aqua, AquaL, Aqua, AquaL)[i % 9])
    for k in range(ribs):
        a = math.tau * k / ribs; b.tube([(x + math.cos(a) * px * 1.015, py, z + math.sin(a) * px * 1.015) for px, py in prof], max(0.05, r * 0.025), Gold, 4)
    return y + r * h

def balustrade(b, x0, x1, y, z, seed, h=1.0):
    """A row of turned balusters between a plinth and a rail, along x."""
    L = x1 - x0; n = max(2, round(L / 0.55))
    b.box(((x0 + x1) / 2, y + 0.08, z), (L, 0.16, 0.42), MarbleD); b.box(((x0 + x1) / 2, y + h - 0.08, z), (L, 0.16, 0.42), MarbleL)
    for i in range(n):
        xx = x0 + (i + 0.5) * L / n
        b.turned((xx, 0, z), [(0.1, y + 0.16), (0.16, y + 0.4 * h), (0.08, y + 0.62 * h), (0.11, y + h - 0.16)], Marble, 6, seed + i)

def pearl_lamp(b, x, y, z, s, seed):
    """A lamp: a fluted stand, an open clam on it, a great pearl that shines in it."""
    b.turned((x, 0, z), [(0.5 * s, y), (0.42 * s, y + 0.2 * s), (0.2 * s, y + 0.35 * s), (0.16 * s, y + 1.4 * s), (0.3 * s, y + 1.55 * s)], Marble, 10, seed,
             lambda i: (MarbleD, MarbleL, Marble, Gold)[i], lambda j: 1.0 if j % 2 else 0.88)
    b.turned((x, 0, z), [(0.3 * s, y + 1.55 * s), (0.62 * s, y + 1.72 * s), (0.7 * s, y + 1.82 * s), (0.0, y + 1.7 * s)], Nacre, 12, seed + 1, lambda i: (NacreP, Nacre, Gold)[i])
    with b.push((x, y + 1.78 * s, z + 0.25 * s), axis=(1, 0, 0), deg=-25): scallop(b, (0, 0, 0), 0.85 * s, 9, cols=(NacreP, Nacre))
    b.sphere((x, y + 2.02 * s, z), 0.32 * s, Pearl, 6, 10)

# ---------------------------------------------------------------- a nereid, carved in marble
# Her body is the game's own mermaid (mermaid.py: TorsoShape.Body and TailShape, the veil fluke), with a statue's head
# (smaller than a player's, classical), her tail curled under her on the rock.
MER = {'__file__': S + 'mermaid.py'}
exec(open(S + 'mermaid.py').read().rsplit('\nbuild()', 1)[0], MER)

def _bez_chain(ctrl, n):
    """Points along a Catmull-Rom curve through ctrl, about evenly spaced, n of them."""
    P_ = [Vector(c) for c in ctrl]; dense = []
    for i in range(len(P_) - 1):
        a0, b0, c0, d0 = P_[max(0, i - 1)], P_[i], P_[i + 1], P_[min(len(P_) - 1, i + 2)]
        for k in range(40):
            t = k / 40; dense.append(((b0 * 2) + (c0 - a0) * t + (a0 * 2 - b0 * 5 + c0 * 4 - d0) * t * t + (b0 * 3 - a0 - c0 * 3 + d0) * t ** 3) * 0.5)
    dense.append(P_[-1]); L = [0.0]
    for i in range(1, len(dense)): L.append(L[-1] + (dense[i] - dense[i - 1]).length)
    out = []; j = 0
    for k in range(n):
        u = L[-1] * k / (n - 1)
        while j < len(dense) - 2 and L[j + 1] < u: j += 1
        f = (u - L[j]) / max(1e-9, L[j + 1] - L[j]); out.append(dense[j].lerp(dense[j + 1], min(1.0, f)))
    return out

SPINE = [(0, 0.085, 0), (0, -0.2, 0.02), (0.06, -0.42, -0.06), (0.26, -0.55, -0.24), (0.52, -0.53, -0.3), (0.72, -0.4, -0.18), (0.84, -0.2, -0.02)]
def nereid(b, s, m, pose, seed, plinth=True, curl=1):
    """A nereid, s metres a unit (rig units: a player is some 1.7 tall), seated on her curled tail over the origin,
    looking along -Z; m = 1 or -1 mirrors her. pose: 'conch' (a conch at her lips, a trident upright in her other hand),
    'lamp' (a pearl in a shell held up over her head), 'welcome' (her arms open). Her lowest point is about -0.6."""
    b.stack.append(b.xf @ Matrix.Translation((0, 0.62 * s, 0)) @ Matrix.Diagonal((m * s, s, s, 1.0)))
    T, Tail, Torso = MER['pt'], MER['Tail'], MER['Torso']
    # the torso, the game's own shape, a top of two shells
    rows, cols = 26, 40; ys = [-0.085 + 0.53 * i / rows for i in range(rows + 1)]
    MER['grid'](b, [[T(Torso, y, math.tau * j / cols, 0, 2.4) for j in range(cols)] for y in ys], lambda i, j: Marble, True)
    MER['top_shells'](b, Nacre, Gold)
    # the tail, along its spine, its sections the game's
    n = 48; sp = _bez_chain([(curl * x, y, z) for x, y, z in SPINE], n + 1); X, F = V(1, 0, 0), V(0, 0, -1); g = []; frames = []
    for i in range(n + 1):
        t = (sp[min(n, i + 1)] - sp[max(0, i - 1)]).normalized()
        X = (X - t * X.dot(t)).normalized(); F = t.cross(X).normalized() * (1 if t.cross(X).dot(F) >= 0 else -1); F = (F - t * F.dot(t)).normalized()
        frames.append((sp[i], t, X, F)); y = 0.085 - 0.965 * i / n; rx, rz = MER['at'](Tail, y); row = []
        for j in range(cols):
            a_ = math.tau * j / cols; row.append(sp[i] + X * (rx * MER['spow'](math.sin(a_), 2 / 2.3)) + F * (rz * MER['spow'](math.cos(a_), 2 / 2.3)))
        g.append(row)
    def tc(i, j):
        sc_ = 0.5 + 0.5 * math.cos(j * math.pi + i * math.pi)
        return Gold if i < 1 else shade(mix(Marble, NacreB, 0.35 * (i / n)), 0.035 * sc_ - 0.035 * (1 - sc_))
    MER['grid'](b, g, tc, True)
    # the fluke at its end, the hip fins (in the straight tail's frame, where the tail is still straight)
    e, t, X_, F_ = frames[-1]
    M = Matrix(((X_.x, -t.x, -F_.x, 0), (X_.y, -t.y, -F_.y, 0), (X_.z, -t.z, -F_.z, 0), (0, 0, 0, 1)))
    M.translation = e - t * 0.88 if False else e + (-t) * 0.88
    M.translation = e - (M.to_3x3() @ V(0, -0.88, 0))
    b.stack.append(b.xf @ M)
    MER['sides'](lambda p, sd: MER['fin'](b, [p(0.0, -0.80), p(0.17, -0.82), p(0.36, -0.88), p(0.50, -1.10)], [p(0, -0.90), p(0.03, -1.05), p(0.20, -1.22), p(0.42, -1.20)], 6, MarbleL, NacreP, 0.018, 0.06, 16, 22, thick=0.012))
    b.stack.pop()
    MER['sides'](lambda p, sd: MER['fin'](b, [p(0.145, 0.0, 0.02), p(0.28, 0.0, 0.05), p(0.36, -0.12, 0.10), p(0.34, -0.40, 0.14)], [p(0.145, -0.12, 0.02), p(0.17, -0.2, 0.05), p(0.17, -0.34, 0.09), p(0.2, -0.46, 0.12)], 5, MarbleL, Nacre, 0.025, 0.12, 12, 18, thick=0.008))
    # the neck, the head of a statue: an oval face, a straight nose, the hair drawn back into a knot, long tresses
    b.cyl((0, 0.4, 0), (0, 0.52, -0.01), 0.048, 0.044, Marble, 14)
    hc = V(0, 0.615, -0.01)
    b.ellipsoid(tuple(hc), (0.088, 0.118, 0.1), MarbleL, 14, 20)
    b.ellipsoid(tuple(hc + V(0, -0.075, -0.045)), (0.055, 0.05, 0.05), MarbleL, 8, 12)                         # the chin and jaw
    b.ellipsoid(tuple(hc + V(0, -0.005, -0.098)), (0.014, 0.035, 0.018), MarbleL, 5, 8)                        # the nose
    for sd in (-1, 1): b.ellipsoid(tuple(hc + V(sd * 0.035, 0.02, -0.085)), (0.022, 0.009, 0.01), MarbleD, 4, 8)   # the lids, lowered
    b.ellipsoid(tuple(hc + V(0, 0.03, 0.015)), (0.097, 0.11, 0.105), Marble, 12, 18)                            # the hair over the crown
    b.ellipsoid(tuple(hc + V(0, 0.05, 0.11)), (0.06, 0.055, 0.05), Marble, 8, 12)                               # the knot
    for sd in (-1, 0, 1):
        x0 = sd * 0.05
        b.limb([hc + V(x0, 0.03, 0.1), hc + V(x0 * 1.3, -0.1, 0.13), hc + V(x0 * 1.6 + 0.015 * sd, -0.25, 0.12), hc + V(x0 * 1.9, -0.42, 0.1 - 0.01 * abs(sd)), hc + V(x0 * 2.2 + 0.02, -0.55, 0.09)],
               [0.04, 0.045, 0.04, 0.03, 0.008], Marble, 7, seed + 60 + sd)
    for k in range(13):
        a_ = -1.25 + 2.5 * k / 12; b.sphere(tuple(hc + V(math.sin(a_) * 0.1, 0.085 - 0.03 * abs(a_) ** 2 * 0.3, -math.cos(a_) * 0.105)), 0.011 if k != 6 else 0.02, Gold if k != 6 else Pearl, 5, 8)
    # the arms and what they hold
    def arm(sh, el, hd):
        sh, el, hd = V(*sh), V(*el), V(*hd)
        b.capsule(sh, el, 0.046, Marble, 12); b.capsule(el, hd, 0.038, Marble, 12)
        d = (hd - el).normalized(); b.ellipsoid(tuple(hd + d * 0.05), (0.03, 0.045, 0.03), Marble, 6, 10)
    if pose == 'conch':
        arm((0.2, 0.36, 0), (0.3, 0.26, -0.18), (0.08, 0.5, -0.22))
        b.limb([V(0.05, 0.56, -0.15), V(0.12, 0.6, -0.3), V(0.22, 0.66, -0.46)], [0.014, 0.035, 0.06], NacreP, 12, seed + 31)
        b.ellipsoid((0.23, 0.665, -0.47), (0.065, 0.065, 0.02), Nacre, 8, 12)
        arm((-0.2, 0.36, 0), (-0.34, 0.16, -0.06), (-0.4, 0.28, -0.14))
        tx, tz = -0.42, -0.16
        b.cyl((tx, -0.6, tz), (tx, 1.25, tz), 0.018, 0.018, Gold, 8)
        b.cyl((tx - 0.1, 1.22, tz), (tx + 0.1, 1.22, tz), 0.02, 0.02, Gold, 8)
        for k in (-1, 0, 1): b.limb([V(tx + 0.1 * k, 1.22, tz), V(tx + 0.105 * k, 1.36 + (0.06 if k == 0 else 0), tz), V(tx + 0.09 * k, 1.42 + (0.06 if k == 0 else 0), tz)], [0.016, 0.012, 0.002], Gold, 6, seed + 34 + k)
    elif pose == 'lamp':
        arm((0.2, 0.36, 0), (0.33, 0.6, -0.04), (0.1, 0.86, -0.06)); arm((-0.2, 0.36, 0), (-0.33, 0.6, -0.04), (-0.1, 0.86, -0.06))
        c = V(0, 0.93, -0.06); b.turned(tuple(c), [(0.03, 0), (0.12, 0.04), (0.135, 0.07), (0, 0.05)], Nacre, 16, seed + 35, lambda i: (NacreP, Nacre, Gold)[i])
        with b.push(tuple(c + V(0, 0.05, 0.07)), axis=(1, 0, 0), deg=-18): scallop(b, (0, 0, 0), 0.2, 11, cols=(Nacre, MarbleL))
        b.sphere(tuple(c + V(0, 0.12, 0)), 0.085, Pearl, 10, 14)
    else:
        arm((0.2, 0.36, 0), (0.36, 0.2, -0.12), (0.55, 0.3, -0.3)); arm((-0.2, 0.36, 0), (-0.36, 0.2, -0.12), (-0.55, 0.3, -0.3))
    # the rock she sits on
    b.lump((0.32, -0.6, -0.12), (0.62, 0.16, 0.48), MarbleD, seed + 70, 1, 0.12, 0.06)
    b.stack.pop()
    if plinth:
        b.turned((0, 0, 0), [(0.95 * s, -0.1 * s), (0.9 * s, 0.05 * s), (0.98 * s, 0.1 * s), (0.0, 0.1 * s)], Marble, 18, seed + 50, lambda i: (MarbleD, Gold, MarbleL)[i])

def avenue_statue(b, m, seed):
    """A nereid on a plinth on the reef along the avenue, a pearl that shines in her hands (COBRA_H tall)."""
    b.box((0, 0.35, 0), (5.0, 0.9, 5.0), MarbleD); b.box((0, 1.0, 0), (4.4, 0.5, 4.4), Marble); b.box((0, 1.35, 0), (4.6, 0.25, 4.6), MarbleL)
    with b.push((0, 1.5, 0)): statue(b, 7.0, m, 'lamp', 3 + seed % 2, True, 1, moss=1.0)

# ---------------------------------------------------------------- the carved statues (nereidstatue.py, in a namespace of its own)
_NS = dict(globals()); exec(open(S + 'nereidstatue.py').read(), _NS); statue = _NS['statue']

# ---------------------------------------------------------------- the towers
def nereid_tower(b, r, foot, base, top, seed, tiers=5, sides=16, pearl_r=0.0, windows=3, lean=1.0):
    """A tower of the palace (NagaTower) about its axis: a battered plinth, a fluted drum with round-headed windows, a
    gallery of columns round a drum of nacre, a dome with gold ribs, a spire like a tower shell."""
    rip = lambda j: 1.0 if j % 2 else 0.96
    b.turned((0, 0, 0), [(r * 1.3, foot), (r * 1.14, base + 0.8), (r * 1.22, base + 1.0), (r * 1.22, base + 1.6), (r, base + 1.9)], Marble, sides, seed, lambda i: (MarbleD, MarbleL, Gold, MarbleL)[i])
    span = top - base; sh = base + 1.9 + span * 0.42
    b.turned((0, 0, 0), [(r, base + 1.9), (r * 0.95, sh)], Marble, 24, seed + 1, None, rip)
    b.turned((0, 0, 0), [(r * 0.98, (base + sh) / 2), (r * 1.0, (base + sh) / 2 + 0.3), (r * 0.98, (base + sh) / 2 + 0.6)], Gold, 24, seed + 2)
    nw = 8; k = 0; y = base + 3.0; wh = min(4.0, r * 0.7)
    while y + wh < sh - 0.8 and k < windows + 2:
        for j in range(nw):
            if (j + k) % 2: continue
            a = math.tau * (j + 0.25) / nw
            with b.push((math.cos(a) * r * 0.965, y, math.sin(a) * r * 0.965), yaw=yaw_out(math.cos(a), math.sin(a))): window(b, wh * 0.42, wh, 0.06 * r)
        y += wh * 1.5; k += 1
    b.turned((0, 0, 0), [(r * 0.95, sh), (r * 1.16, sh + 0.35), (r * 1.18, sh + 0.75), (r * 0.9, sh + 0.75)], MarbleL, 24, seed + 3, lambda i: (MarbleL, Gold, MarbleL)[i])
    gh = max(3.0, min(span * 0.16, r * 1.1)); gt = sh + 0.75 + gh; ncol = max(8, round(math.tau * r / 2.4))
    for j in range(ncol):
        a = math.tau * (j + 0.5) / ncol; column(b, math.cos(a) * r * 0.97, math.sin(a) * r * 0.97, sh + 0.75, gt - 0.3, max(0.22, r * 0.055), seed + 10 + j)
    b.turned((0, 0, 0), [(r * 0.62, sh + 0.75), (r * 0.62, gt)], NacreB, 16, seed + 4)
    for j in range(6):
        a = math.tau * j / 6
        with b.push((math.cos(a) * r * 0.625, sh + 1.2, math.sin(a) * r * 0.625), yaw=yaw_out(math.cos(a), math.sin(a))): window(b, gh * 0.22, gh * 0.62, 0.05 * r)
    b.turned((0, 0, 0), [(r * 1.08, gt - 0.3), (r * 1.12, gt + 0.2), (r * 1.12, gt + 0.55), (r * 0.82, gt + 0.55)], MarbleL, 24, seed + 5, lambda i: (MarbleL, Gold, MarbleL)[i])
    dt = dome(b, 0, 0, gt + 0.55, r * 0.82, seed + 6, 0.85)
    if top - dt > 2.0: conch(b, 0, 0, dt - 0.3, r * 0.3, top - dt + 0.3, seed + 7, max(4, min(8, tiers + 1)))
    else: b.sphere((0, dt + 0.4, 0), r * 0.1, Pearl, 6, 10)

# ---------------------------------------------------------------- the wards' walls: arcades and balustrades
def arcade_wall(b, L, foot, y, high, seed):
    """A stretch of a ward's wall, its face looking along -Z from x 0 to L, from its foot to the ward's level y: a battered
    plinth, a blind arcade of round arches on pilasters under a cornice, rows of windows where the wall is high, a
    balustrade along the walk."""
    w = y + 0.05; h = y - foot; bat = min(1.2, h * 0.07)
    b.quad(V(0, foot, -bat), V(L, foot, -bat), V(L, foot + h * 0.25, -bat * 0.5), V(0, foot + h * 0.25, -bat * 0.5), MarbleD)
    b.quad(V(0, foot + h * 0.25, -bat * 0.5), V(L, foot + h * 0.25, -bat * 0.5), V(L, w, 0), V(0, w, 0), Marble)
    b.quad(V(0, w, 0), V(L, w, 0), V(L, w, SKIRT), V(0, w, SKIRT), Pale)
    for x in (0.06, L - 0.06): b.quad(V(x, foot, -bat), V(x, w, 0), V(x, w, SKIRT), V(x, foot, SKIRT), Marble)
    b.box((L / 2, y - 0.15, -0.25), (L, 0.5, 0.75), MarbleL); b.box((L / 2, y - 0.5, -0.2), (L, 0.18, 0.5), Gold)
    if h > 3.0:
        m = max(1, round(L / 3.4)); bw = L / m; ah = min(5.0, h * 0.55); top = y - 0.65; rr = bw * 0.5 - 0.35
        for i in range(m + 1): b.box((i * bw, top - ah / 2, -0.15), (0.5, ah, 0.5), MarbleL)
        for i in range(m):
            cx = (i + 0.5) * bw; cy = top - rr - 0.15; lo = top - ah
            b.quad(V(cx - rr, lo, -0.03), V(cx + rr, lo, -0.03), V(cx + rr, cy, -0.03), V(cx - rr, cy, -0.03), NacreB if i % 2 else Nacre)
            for k in range(10):
                a0, a1 = math.pi * k / 10, math.pi * (k + 1) / 10
                b.tri(V(cx, cy, -0.03), V(cx + math.cos(a0) * rr, cy + math.sin(a0) * rr, -0.03), V(cx + math.cos(a1) * rr, cy + math.sin(a1) * rr, -0.03), NacreB if i % 2 else Nacre)
                q = lambda a, rad: V(cx + math.cos(a) * rad, cy + math.sin(a) * rad, -0.3)
                b.quad(q(a0, rr), q(a1, rr), q(a1, rr + 0.35), q(a0, rr + 0.35), Gold if k in (4, 5) else MarbleL)
            if rr > 0.9: scallop(b, (cx, lo + 0.15, -0.08), min(rr * 0.8, ah * 0.4), 9, cols=(MarbleL, Marble))
    if y - high > 6.0:
        row = y - 6.4
        while row > high + 1.2:
            for x in (L * 0.25, L * 0.75):
                with b.push((x, row, -0.4)): window(b, 1.1, 3.0)
            row -= 6.0
    balustrade(b, 0, L, w, 0.2, seed)

# ---------------------------------------------------------------- the temples
def temple(b, hl, hd, wall, roof, seed):
    """A temple on a ward about its middle, its floor at y 0, its front looking along -Z: steps all round, columns all
    round a cella of nacre with windows, an entablature with a gold frieze, a roof of glazed tiles with a scallop in
    each pediment, pearls on its corners."""
    b.box((0, -0.5, 0), (2 * hl + 1.6, 1.0, 2 * hd + 1.6), MarbleD); b.box((0, 0.1, 0), (2 * hl + 0.8, 0.4, 2 * hd + 0.8), Marble); b.box((0, 0.4, 0), (2 * hl, 0.2, 2 * hd), MarbleL)
    b.box((0, 0.5 + wall / 2, 0), (2 * hl - 3.0, wall, 2 * hd - 3.0), NacreB)
    nb = max(2, round((2 * hl - 3.0) / 2.6))
    for i in range(nb):
        x = -hl + 1.5 + (i + 0.5) * (2 * hl - 3.0) / nb
        for s in (-1, 1):
            with b.push((x, 1.6, s * (hd - 1.52)), yaw=0 if s < 0 else 180): window(b, 0.9, wall - 2.2, 0.12)
    ex, ez = hl - 0.55, hd - 0.55; nx, nz = max(2, round(2 * ex / 2.5)), max(1, round(2 * ez / 2.5))
    for i in range(nx + 1):
        for s in (-1, 1): column(b, -ex + 2 * ex * i / nx, s * ez, 0.5, 0.5 + wall - 0.2, 0.34, seed + i * 2 + (s > 0))
    for j in range(1, nz):
        for s in (-1, 1): column(b, s * ex, -ez + 2 * ez * j / nz, 0.5, 0.5 + wall - 0.2, 0.34, seed + 40 + j * 2 + (s > 0))
    et = 0.5 + wall + 0.1
    b.box((0, et + 0.3, 0), (2 * hl, 0.6, 2 * hd), MarbleL); b.box((0, et + 0.75, 0), (2 * hl + 0.1, 0.3, 2 * hd + 0.1), Gold); b.box((0, et + 1.05, 0), (2 * hl + 0.5, 0.3, 2 * hd + 0.5), MarbleL)
    y0, rh = et + 1.2, roof * 0.55; nr = 6
    for s in (-1, 1):
        for k in range(nr):
            t0, t1 = k / nr, (k + 1) / nr
            z0, z1 = s * (hd + 0.25) * (1 - t0), s * (hd + 0.25) * (1 - t1)
            b.quad(V(-hl - 0.25, y0 + rh * t0, z0), V(hl + 0.25, y0 + rh * t0, z0), V(hl + 0.25, y0 + rh * t1, z1), V(-hl - 0.25, y0 + rh * t1, z1), (Aqua, AquaL, AquaD)[k % 3])
    b.tube([(-hl - 0.25, y0 + rh + 0.05, 0), (hl + 0.25, y0 + rh + 0.05, 0)], 0.16, Gold, 6)
    for s in (-1, 1):
        x = s * (hl + 0.26); b.tri(V(x, y0, hd + 0.25), V(x, y0, -hd - 0.25), V(x, y0 + rh, 0), MarbleL)
        with b.push((x + s * 0.02, y0 + 0.1, 0), yaw=yaw_out(s, 0)): scallop(b, (0, 0, 0), rh * 0.78, 11, spread=78, cols=(Nacre, NacreP))
        for zz in (-hd - 0.25, hd + 0.25): b.sphere((x, y0 + 0.25, zz), 0.3, Pearl, 5, 8)
        b.sphere((x, y0 + rh + 0.4, 0), 0.38, Pearl, 5, 8)

# ---------------------------------------------------------------- the gatehouse
def nacre_door(b):
    """The gate, shut: two leaves of mother-of-pearl in panels, gold straps and studs, a gold sun of the sea where they
    meet, a ring to knock with hanging from a scallop on each leaf."""
    z = DoorZ; pts = arch_pts(R2, Spring)
    for k in range(len(pts) - 1): b.tri(V(0, Spring * 0.6, z), V(*pts[k], z), V(*pts[k + 1], z), Nacre)
    b.tri(V(0, Spring * 0.6, z), V(-R2, 0, z), V(R2, 0, z), Nacre)
    top = Spring + 1.27 * R2
    b.box((0, top / 2, z - 0.02), (0.14, top, 0.12), GoldD)
    for s in (-1, 1):
        cx = s * R2 / 2
        for row in range(5):
            for j in range(2):
                b.box((s * (0.55 + j * 1.55 + 0.7), 0.9 + row * 1.85, z - 0.06), (1.3, 1.55, 0.1), (NacreB, NacreP, Nacre)[(row + j) % 3])
        for y in (0.3, 4.0, 7.8): b.box((cx, y, z - 0.12), (R2 - 0.1, 0.22, 0.2), Gold)
        with b.push((s * 1.1, 2.5, z - 0.3)): scallop(b, (0, 0, 0), 0.5, 9, cols=(Gold, GoldD))
        ring = [V(s * 1.1 + 0.28 * math.sin(math.tau * j / 12), 2.5 - 0.3 - 0.28 * math.cos(math.tau * j / 12), z - 0.36) for j in range(13)]
        b.tube(ring, 0.05, Gold, 5, False)
    y = 9.2
    b.cyl((0, y, z - 0.05), (0, y, z - 0.25), 1.2, 1.2, Gold, 20)
    for k in range(16):
        a = math.tau * k / 16; L = 2.0 if k % 2 else 1.55
        b.tri(V(math.cos(a - 0.12) * 1.1, y + math.sin(a - 0.12) * 1.1, z - 0.2), V(math.cos(a + 0.12) * 1.1, y + math.sin(a + 0.12) * 1.1, z - 0.2), V(math.cos(a) * L, y + math.sin(a) * L, z - 0.2), Gold)
    b.sphere((0, y, z - 0.35), 0.55, Pearl, 6, 10)

def palace_gate(b):
    for s in (-1, 1):
        taper(b, s * (HW + 0.9 + R0) / 2, (HW + 0.9 - R0) / 2, (HW + 0.6 - R0) / 2, -1.9, -1.6, 10, -2.0, 1.0, MarbleD, MarbleL)
        taper(b, s * (HW + 5.6) / 2, (HW - 5.6) / 2 + 0.1, (HW - 5.6) / 2, 0.0, 0.0, 10, -2.0, BodyH, Marble)
    arch_wall(b, R0, Spring, 5.6, BodyH, 0.0, Marble)
    arch_strip(b, R0, 0.0, R0, 0.7, Spring, lambda k: MarbleL)
    arch_strip(b, R0, 0.7, R1, 0.7, Spring, lambda k: Gold if k % 4 == 0 else (Nacre if k % 2 else NacreB))
    arch_strip(b, R1, 0.7, R1, 1.4, Spring, lambda k: MarbleL)
    arch_strip(b, R1, 1.4, R2, 1.4, Spring, lambda k: Gold if k % 2 else GoldD)
    arch_strip(b, R2, 1.4, R2, DoorZ + 0.1, Spring, lambda k: MarbleD)
    b.box((0, BodyH + 0.6, 4.5), (2 * HW + 1.0, 1.2, 9.6), MarbleL)
    for s in (-1, 1): b.box((s * (HW + 0.6), (-2.0 + LOW_WARD - GROUND_Y) / 2, 4.6), (1.2, LOW_WARD - GROUND_Y + 2.0, 10.8), Marble)
    # two pairs of columns before the front, an entablature on them, a balustrade on top
    for s in (-1, 1):
        for x in (6.7, 10.9): column(b, s * x, -1.3, 0.0, BodyH - 1.9, 0.78, 860 + int(x) + s)
        with b.push((s * 8.8, 4.0, -0.05)): window(b, 1.5, 6.5, 0.25)
        with b.push((s * 8.8, 12.0, -0.08)): scallop(b, (0, 0, 0), 1.6, 11, cols=(Nacre, NacreP), rim=Bead)
    b.box((0, BodyH - 1.1, -1.3), (2 * HW + 1.4, 1.2, 2.2), MarbleL); b.box((0, BodyH - 0.35, -1.3), (2 * HW + 1.6, 0.3, 2.3), Gold)
    balustrade(b, -HW - 0.6, -R0 - 1.0, BodyH + 1.2, -0.9, 870); balustrade(b, R0 + 1.0, HW + 0.6, BodyH + 1.2, -0.9, 880)
    # the great scallop over the arch, a pearl at its hinge, two nereids lying along the cornice either side of it
    scallop(b, (0, BodyH - 0.4, 0.4), 10.5, 15, spread=96, cols=(MarbleL, Nacre), rim=Bead)
    b.sphere((0, BodyH + 0.6, -1.4), 1.1, Pearl, 8, 12)
    nacre_door(b)

def palace_court(b):
    """Paving before the gate, a star of the sea laid in it, low walls with balustrades along the quay, pearl lamps."""
    for j in range(8):
        z = -0.9 - j * 1.85; n = 11 if j % 2 else 10
        for i in range(n):
            x = (i - (n - 1) / 2) * 2.4; k = j * 20 + i; t = 0.12 + 0.015 * H(6, k)
            b.box((x, GROUND_Y + PAVING - t / 2, z), (2.3, t, 1.75), shade(mix(Pale, PaleD, H(8, k) * 0.4), (H(9, k) - 0.5) * 0.06))
    b.box((0, GROUND_Y + PAVING - 0.06, 1.0), (2 * R0 - 0.1, 0.12, 2.6), PaleD)
    cz, y = -7.2, GROUND_Y + PAVING + 0.01; c = V(0, y, cz)
    for k in range(16):
        a = math.tau * k / 16; L = 4.6 if k % 2 == 0 else 3.0; wd = 0.62 if k % 2 == 0 else 0.45
        d, n = V(math.cos(a), 0, math.sin(a)), V(-math.sin(a), 0, math.cos(a))
        b.tri(c + d * 0.9 + n * wd, c + d * 0.9 - n * wd, c + d * L, (Aqua if k % 4 == 0 else Gold) if k % 2 == 0 else AquaL)
    for k in range(40):
        a0, a1 = math.tau * k / 40, math.tau * (k + 1) / 40
        for (r0, r1, col) in ((4.9, 5.3, Coral if k % 2 else CoralL), (0.0, 0.9, Nacre)):
            b.quad(c + V(math.cos(a0) * r0, 0.001, math.sin(a0) * r0), c + V(math.cos(a1) * r0, 0.001, math.sin(a1) * r0), c + V(math.cos(a1) * r1, 0.001, math.sin(a1) * r1), c + V(math.cos(a0) * r1, 0.001, math.sin(a0) * r1), col)
    for s in (-1, 1):
        x0, x1 = STAIR_HALF + 1.3, COURT_HALF
        b.box((s * (x0 + x1) / 2, GROUND_Y + 0.3, -COURT_DEEP + 0.1), (x1 - x0, 0.6, 0.8), MarbleD)
        balustrade(b, min(s * x0, s * x1), max(s * x0, s * x1), GROUND_Y + 0.6, -COURT_DEEP + 0.1, 90 + s)
        pearl_lamp(b, s * 10.6, GROUND_Y, -11.0, 1.6, 51 + s); pearl_lamp(b, s * 10.9, GROUND_Y, -3.6, 1.3, 41 + s)

def palace_steps(b):
    z, y = -COURT_DEEP - 1.5, GROUND_Y
    b.box((0, GROUND_Y + PAVING - 0.3, -COURT_DEEP - 1.12), (2 * STAIR_HALF, 0.6, 0.76), Pale)
    rise = 0.3; tread = rise / STAIR_SLOPE; k = 0
    while y > APRON + 0.01:
        b.box((0, y - 0.5 + PAVING, z - tread / 2), (2 * STAIR_HALF, 1.0, tread), shade(Pale, (H(3, k) - 0.5) * 0.05)); z -= tread; y = max(APRON, y - rise); k += 1
    zq = -COURT_DEEP - 1.5; at = lambda zz: max(APRON, GROUND_Y - (zq - zz) * STAIR_SLOPE)
    for s in (-1, 1):
        x = s * (STAIR_HALF + 0.5)
        b.limb([(x, at(zz) + 1.0, zz) for zz in (zq + 0.3, zq - 2.0, STAIR_FOOT + 0.5, STAIR_FOOT - 1.0)], [0.22] * 4, MarbleL, 6, 30 + s, twist=0.0)
        for zz in [zq - 0.4 - i * 1.0 for i in range(int((zq - STAIR_FOOT) / 1.0))]: b.cyl((x, at(zz) + 0.05, zz), (x, at(zz) + 0.95, zz), 0.12, 0.1, Marble, 6)
        pearl_lamp(b, x, GROUND_Y, zq + 0.3, 1.2, 60 + s); pearl_lamp(b, x, APRON, STAIR_FOOT - 1.2, 1.2, 62 + s)

# ---------------------------------------------------------------- the sea gate
QUEEN_X, QUEEN_Z, QUEEN_S, QUEEN_FOOT = 21.3, 46.0, 44.0, -7.0             # the trident's bearers, on the high ward either side of the keep
def pour(sc, s):
    """The water a bearer pours from her shell into the sea: a sheet breaking up into strands as it falls, white at its foot."""
    P0 = _NS['POUR']; b = FB(); x0, y0, z0 = s * (QUEEN_X + P0[0] * QUEEN_S), QUEEN_FOOT + (0.62 + P0[1]) * QUEEN_S, QUEEN_Z + P0[2] * QUEEN_S
    out = V(s * 0.5, 0, -0.86).normalized(); side = V(-out.z, 0, out.x); T_ = math.sqrt(2 * y0 / 9.8)
    for k in range(9):
        o = (k - 4) * 0.95; g = []
        for i in range(15):
            t = T_ * i / 14; w = 0.62 * (1 - 0.35 * i / 14); p = V(x0, y0, z0) + out * (2.6 * t + 0.25 * math.sin(k * 2.1)) + side * (o * (1 + 0.1 * i / 14)) - V(0, 4.9 * t * t, 0)
            g.append((p - side * w, p + side * w))
        for (a0, a1), (b0, b1) in zip(g, g[1:]): b.quad(a0, a1, b1, b0, hexc('#e8f6f8'))
    for k in range(26):
        a = k * 2.4; r = 5.5 * math.sqrt(H(k, 5)); b.lump((x0 + out.x * 2.6 * T_ + math.cos(a) * r, 0.1, z0 + out.z * 2.6 * T_ + math.sin(a) * r), (1.3, 0.8, 1.3), hexc('#f2fbfc'), k, 1, 0.3, 0.0)
    b.build('pour%d' % s, 0, 0, sc)

COL_X, COL_Z, COL_S, COL_HIPS, COL_DEEP = 24.0, -50.0, 28.0, 2.0, -66.0   # the colossi: where, how large, their hips over the sea
COL_TOP = COL_HIPS + 0.77 * COL_S                                         # the crown of her head, which bears the arch
def sea_gate(b):
    """The sea gate over the avenue: two colossal nereids in long gowns, each on a pier up from the deep, the sea about their
    knees, a shining pearl in their hands; on their heads, as caryatids do, they bear an arch of marble one rows under:
    voussoirs between mouldings, a gilt band, a row of pearls, a scallop at its crown with a great pearl."""
    foot = COL_HIPS - 0.52 * COL_S
    for sd in (-1, 1):
        with b.push((sd * COL_X, 0, COL_Z)):
            prof = [(12.0, COL_DEEP), (10.0, COL_DEEP + 12), (9.2, foot - 26), (7.4, foot - 24), (7.4, foot - 23), (6.6, foot - 22), (6.3, foot - 4.5), (7.4, foot - 3.2), (7.4, foot - 2.2), (8.2, foot - 1.6), (8.2, foot), (0.0, foot + 0.4)]
            b.turned((0, 0, 0), prof, Marble, 24, 80 + sd, lambda i: (MarbleK, MarbleK, MarbleD, MarbleL, MarbleD, Marble, MarbleL, Gold, MarbleL, Marble, MarbleD)[i])
            for k in range(12):
                a = k * math.tau / 12; b.cyl((math.cos(a) * 6.45, foot - 22, math.sin(a) * 6.45), (math.cos(a) * 6.2, foot - 4.5, math.sin(a) * 6.2), 0.75, 0.7, MarbleL, 7)
            with b.push((0, COL_HIPS - 0.62 * COL_S, 0)): statue(b, COL_S, sd, 'gate', 6, False, 1, moss=1.0)
            y = COL_TOP                                                   # the capital on her head: a cushion of leaves, a slab, the arch's foot
            b.turned((0, y - 0.6, 0), [(2.3, 0), (2.5, 0.5), (3.4, 1.5), (3.6, 1.9), (0, 1.9)], MarbleL, 20, 70 + sd, lambda i: (Gold, Marble, MarbleL, MarbleL)[i])
            for k in range(14):
                a = (k + 0.5) * math.tau / 14; b.lump((math.cos(a) * 3.0, y + 0.45, math.sin(a) * 3.0), (0.55, 0.85, 0.55), Marble, 40 + k, 1, 0.05, 0.0)
            b.box((0, y + 1.7, 0), (7.6, 0.8, 7.2), MarbleL); b.box((0, y + 2.3, 0), (6.8, 0.5, 6.4), Gold); b.box((0, y + 3.3, 0), (6.6, 1.6, 6.2), Marble); b.box((0, y + 4.3, 0), (7.4, 0.5, 7.0), MarbleL)
            with b.push((0, y + 3.3, -3.2), axis=(1, 0, 0), deg=0): scallop(b, (0, -0.9, 0), 1.5, 9, spread=95, cols=(Nacre, NacreP))
    n = 36; rise = 9.5; y0 = COL_TOP + 4.5; pts = [V(-COL_X + 2 * COL_X * i / n, y0 + 1.6 + rise * math.sin(math.pi * i / n) ** 0.8, COL_Z) for i in range(n + 1)]
    def sec(i, w, lo, hi):
        """The arch's section at i: w half its depth along the way, from lo to hi along the radius."""
        p = pts[i]; t = (pts[min(i + 1, n)] - pts[max(i - 1, 0)]).normalized(); q = V(-t.y, t.x, 0); q = q if q.y > 0 else -q; z = V(0, 0, w)
        return [p + q * hi - z, p + q * hi + z, p + q * lo + z, p + q * lo - z]
    def band(w, lo, hi, col, every=1, skip=0.0):
        for i in range(n):
            A, B = sec(i, w, lo, hi), sec(i + 1, w, lo, hi); c = col(i) if callable(col) else col
            if skip:                                                      # (a joint between two blocks)
                m = [a + (e - a) * skip for a, e in zip(A, B)]; B = [e + (a - e) * skip for a, e in zip(A, B)]; A = m
                for S_ in (A, B): b.quad(S_[0], S_[1], S_[2], S_[3], MarbleD)
            for k in range(4): b.quad(A[k], A[(k + 1) % 4], B[(k + 1) % 4], B[k], shade(c, -0.05 if k == 2 else 0.0))
    band(2.5, -2.0, 1.6, MarbleD); band(2.95, -1.7, 0.5, lambda i: shade(Marble, 0.05 * (H(7, i) - 0.5)) if i % 2 else MarbleL, skip=0.035)
    band(3.15, 0.55, 0.85, Gold); band(3.3, 0.9, 1.5, Marble); band(3.75, 1.5, 2.05, MarbleL); band(2.75, -2.25, -1.75, MarbleL)
    for i in range(1, n):
        A = sec(i, 3.35, 1.2, 1.2)
        for k in (0, 1): b.sphere(tuple(A[k]), 0.24, Bead, 5, 8)
        if i % 4 == 2 and abs(i - n / 2) > 2:
            q = sec(i, 0, -0.6, -0.6)[0]
            for z in (-3.0, 3.0): b.sphere((q.x, q.y, q.z + z), 0.62, Nacre, 6, 10)
        if i % 3 == 0 and abs(i - n / 2) > 3:                             # a crest of shells along its back
            q = sec(i, 0, 2.0, 2.0)[0]; a = math.degrees(math.atan2(pts[i + 1].y - pts[i - 1].y, pts[i + 1].x - pts[i - 1].x))
            with b.push(tuple(q), axis=(0, 0, 1), deg=a): scallop(b, (0, 0, 0), 1.25, 9, spread=95, cols=(MarbleL, Marble))
    t = pts[n // 2]
    b.turned(tuple(t + V(0, 1.9, 0)), [(3.4, 0), (3.0, 0.5), (2.2, 0.8), (2.4, 1.5), (0, 1.5)], MarbleL, 14, 71, lambda i: (MarbleL, Gold, Marble, MarbleL)[i])
    with b.push(tuple(t + V(0, 2.9, 0.3))): scallop(b, (0, 0, 0), 5.4, 15, spread=95, cols=(Nacre, NacreP), rim=Bead)
    b.sphere(tuple(t + V(0, 5.2, -1.2)), 1.5, Pearl, 10, 14)

# ---------------------------------------------------------------- the great trident, the keep built round its shaft
TRIDENT_COLLAR, TRIDENT_BAR = 70.0, 77.0         # where the shaft ends in a collar; the crossbar's middle (metres over the sea)
SHAFT_R, BAR_HALF = 3.6, 21.0                    # the shaft's radius; half the crossbar's span
def spearhead(b, L, w, t, seed):
    """A blade about the middle of its foot, pointing up, its faces looking along -Z and +Z: a leaf with a midrib and two
    small barbs at its foot."""
    out = [V(-w * 0.3, 0, 0), V(-w, L * 0.3, 0), V(-w * 0.55, L * 0.66, 0), V(0, L, 0), V(w * 0.55, L * 0.66, 0), V(w, L * 0.3, 0), V(w * 0.3, 0, 0)]
    for zz in (-t, t):
        apex = V(0, L * 0.32, zz)
        for k in range(len(out) - 1): b.tri(apex, out[k], out[k + 1], GoldL if (k in (2, 3)) == (zz < 0) else Gold)
        b.tri(apex, out[-1], out[0], GoldD)
        lift = V(0, 0, 0.06 if zz > 0 else -0.06)                     # an inlay of sea-glass tracing the blade
        for k in range(len(out) - 1):
            P = lambda j, f: apex + (out[k + j] - apex) * f + lift
            b.quad(P(0, 0.56), P(1, 0.56), P(1, 0.71), P(0, 0.71), Tide)
        b.sphere(tuple(apex + lift * 2), w * 0.16, Tide, 5, 8)
    for sg in (-1, 1):
        b.tri(V(sg * w * 0.3, 0, -t * 0.4), V(sg * w * 0.95, -L * 0.2, 0), V(sg * w * 0.62, L * 0.18, 0), GoldD)
        b.tri(V(sg * w * 0.3, 0, t * 0.4), V(sg * w * 0.62, L * 0.18, 0), V(sg * w * 0.95, -L * 0.2, 0), GoldD)

def great_trident(b):
    """The trident the palace is built round, some 125 m to its middle tip: a fluted marble shaft ringed and wound with
    gold, a collar, a crescent crossbar, three prongs with leaf blades, a scallop crest on either face with the great
    pearl before it."""
    R = SHAFT_R
    b.turned((0, 0, 0), [(R * 1.1, -8.0), (R, -6.0), (R * 0.94, TRIDENT_COLLAR)], Marble, 24, 990, None, lambda j: 1.0 if j % 2 else 0.9)
    for y in range(48, int(TRIDENT_COLLAR) - 2, 7):
        b.turned((0, 0, 0), [(R * 0.95, y), (R * 1.12, y + 0.35), (R * 1.12, y + 1.3), (R * 0.95, y + 1.65)], Gold, 24, 991 + y, lambda i: (GoldD, GoldL, GoldD)[i])
    b.tube([(math.cos(a) * R * 1.0, 46 + 24 * a / (2 * math.tau), math.sin(a) * R * 1.0) for a in [2 * math.tau * k / 80 for k in range(81)]], 0.42, Tide, 6)
    C = TRIDENT_COLLAR
    b.turned((0, 0, 0), [(R * 0.94, C), (R * 1.45, C + 2.2), (R * 1.25, C + 4.0), (R * 1.55, C + 5.6), (R * 0.9, TRIDENT_BAR + 1.0)], Gold, 24, 995, lambda i: (GoldD, GoldL, Gold, GoldL)[i])
    bar = [(BAR_HALF * u, TRIDENT_BAR + 9.0 * u * u, 0) for u in [k / 10 - 1 for k in range(21)]]
    rad = [1.6 + 0.9 * (1 - abs(p[0]) / BAR_HALF) ** 1.5 for p in bar]
    b.limb(bar, rad, Gold, 12, 996, twist=0.0)
    for sz in (-1, 1): b.tube([(x, y, sz * (r * 0.97)) for (x, y, _), r in zip(bar, rad)], 0.4, Tide, 6)   # the crescent's line of light
    b.turned((0, 0, 0), [(R * 1.32, C + 3.3), (R * 1.42, C + 3.8), (R * 1.32, C + 4.3)], Tide, 24, 994)                   # a ring of it in the collar
    for sg in (-1, 1):
        x = sg * BAR_HALF; y0 = TRIDENT_BAR + 9.0
        b.turned((x, 0, 0), [(1.7, y0 - 0.8), (2.4, y0 + 0.8), (1.6, y0 + 2.2)], GoldL, 14, 997 + sg, lambda i: (Gold, GoldL)[i])
        b.limb([(x, y0 + 1.0, 0), (x + sg * 0.9, 96, 0), (x + sg * 0.6, 104, 0), (x - sg * 0.2, 108.5, 0)], [1.5, 1.4, 1.3, 1.2], Gold, 10, 998 + sg, twist=0.0)
        b.turned((x - sg * 0.2, 0, 0), [(1.25, 107.2), (1.6, 107.7), (1.25, 108.2)], Tide, 12, 1005 + sg)
        with b.push((x - sg * 0.2, 108.0, 0), axis=(0, 0, 1), deg=sg * 4): spearhead(b, 13.0, 3.3, 1.0, 1000 + sg)
    b.limb([(0, TRIDENT_BAR, 0), (0, 96, 0), (0, 106, 0), (0, 112.5, 0)], [2.1, 1.8, 1.65, 1.5], Gold, 12, 1002, twist=0.0)
    b.turned((0, 0, 0), [(1.55, 111.0), (1.95, 111.6), (1.55, 112.2)], Tide, 12, 1007)
    with b.push((0, 112.0, 0)): spearhead(b, 16.0, 4.1, 1.25, 1003)
    for face in (0, 180):
        with b.push((0, 0, 0), yaw=face):
            scallop(b, (0, TRIDENT_BAR - 3.0, -2.6), 12.0, 15, spread=82, cols=(Nacre, NacreP, NacreB))
            b.sphere((0, TRIDENT_BAR + 4.4, -5.0), 4.2, Pearl, 10, 16)
            b.turned((0, 0, -5.0), [(2.2, TRIDENT_BAR - 0.4), (3.3, TRIDENT_BAR + 1.0), (2.6, TRIDENT_BAR + 1.8), (0, TRIDENT_BAR + 1.7)], Gold, 16, 1004 + face, lambda i: (GoldD, GoldL, Gold)[i])

def trident_keep(b):
    """The keep about the trident's shaft: two fluted drums with windows, each under a gallery of columns, a third
    gallery round the shaft itself, a ring roof of glazed tiles; the shaft goes on up out of it."""
    rip = lambda j: 1.0 if j % 2 else 0.96
    b.turned((0, 0, 0), [(12.0, HIGH_WARD - 2), (10.6, HIGH_WARD + 0.8), (11.1, HIGH_WARD + 1.0), (11.1, HIGH_WARD + 1.8), (9.2, HIGH_WARD + 2.1)], Marble, 32, 300, lambda i: (MarbleD, MarbleL, Gold, MarbleL)[i])
    tiers = [(9.2, HIGH_WARD + 2.1, 16.0, 22.5, 7.0), (7.0, 23.3, 32.0, 38.5, 5.6)]       # (radius, drum from, drum to, gallery to, the next drum's)
    for n, (r, y0, y1, g1, inner) in enumerate(tiers):
        b.turned((0, 0, 0), [(r, y0), (r * 0.98, y1)], Marble, 32, 301 + n, None, rip)
        k, y = 0, y0 + 1.6
        while y + 4.2 < y1 - 0.6:
            for j in range(12):
                if (j + k) % 2: continue
                a = math.tau * (j + 0.25) / 12
                with b.push((math.cos(a) * r * 0.985, y, math.sin(a) * r * 0.985), yaw=yaw_out(math.cos(a), math.sin(a))): window(b, 1.6, 4.0, 0.35)
            y += 5.8; k += 1
        b.turned((0, 0, 0), [(r * 0.98, y1), (r * 1.12, y1 + 0.4), (r * 1.14, y1 + 0.9), (r * 0.9, y1 + 0.9)], MarbleL, 32, 303 + n, lambda i: (MarbleL, Gold, MarbleL)[i])
        ncol = round(math.tau * r / 2.2)
        for j in range(ncol):
            a = math.tau * (j + 0.5) / ncol; column(b, math.cos(a) * r * 0.97, math.sin(a) * r * 0.97, y1 + 0.9, g1 - 0.3, 0.42 if n == 0 else 0.36, 310 + n * 40 + j)
        b.turned((0, 0, 0), [(inner * 0.92, y1 + 0.9), (inner * 0.92, g1)], NacreB, 24, 305 + n)
        b.turned((0, 0, 0), [(r * 1.05, g1 - 0.3), (r * 1.09, g1 + 0.3), (r * 1.09, g1 + 0.8), (inner, g1 + 0.8)], MarbleL, 32, 306 + n, lambda i: (MarbleL, Gold, MarbleL)[i])
        balustrade_ring(b, r * 1.04, g1 + 0.8, 320 + n)
    r, y0, g1 = 5.6, 39.3, 45.5; ncol = 14
    for j in range(ncol):
        a = math.tau * (j + 0.5) / ncol; column(b, math.cos(a) * r * 0.96, math.sin(a) * r * 0.96, y0, g1 - 0.3, 0.32, 400 + j)
    b.turned((0, 0, 0), [(r * 1.06, g1 - 0.3), (r * 1.1, g1 + 0.3), (r * 1.1, g1 + 0.8), (r * 0.9, g1 + 0.8), (SHAFT_R * 1.3, g1 + 3.4), (SHAFT_R * 0.98, g1 + 4.0)], Aqua, 32, 308, lambda i: (MarbleL, Gold, AquaD, Aqua, AquaL)[i])
    for j in range(16):
        a = math.tau * j / 16; b.tube([(math.cos(a) * rr, yy, math.sin(a) * rr) for rr, yy in ((r * 0.91, g1 + 0.82), (SHAFT_R * 1.31, g1 + 3.42), (SHAFT_R * 0.99, g1 + 4.02))], 0.13, Gold, 4)

def balustrade_ring(b, r, y, seed, h=1.0):
    """A ring of balusters round a gallery's roof."""
    n = max(12, round(math.tau * r / 0.6))
    b.turned((0, 0, 0), [(r + 0.2, y), (r + 0.2, y + 0.16), (r - 0.2, y + 0.16)], MarbleD, 40, seed)
    b.turned((0, 0, 0), [(r + 0.22, y + h - 0.16), (r + 0.22, y + h), (r - 0.22, y + h), (r - 0.22, y + h - 0.16)], MarbleL, 40, seed + 1)
    for i in range(n):
        a = math.tau * i / n; b.turned((math.cos(a) * r, 0, math.sin(a) * r), [(0.1, y + 0.16), (0.16, y + 0.4 * h), (0.08, y + 0.62 * h), (0.11, y + h - 0.16)], Marble, 6, seed + i)

# ---------------------------------------------------------------- the growth: the sea's moss and weed, a coral here and there
def weathered(src, y0):
    """The marble with the sea on it (heights over the sea from y0), as nagahold.py's: darker and greener the deeper, a
    band of weed at the waterline, a coat of moss on what faces up in patches, algae in runs down what is steep. The gold
    and the glazed tiles take less of it."""
    glow = set(GLOWS); metal = {Gold, GoldD, GoldL, Aqua, AquaL, AquaD}; up = [0.0] * len(src.v)
    for f in src.f:
        P_ = [Vector(src.v[i]) for i in f]; n = (P_[1] - P_[0]).cross(P_[2] - P_[0])
        for i in f: up[i] = n.z / n.length if n.length > 1e-9 else 0.0
    for i, c in enumerate(src.c):
        if c in glow: continue
        x, y, z = src.v[i][0], src.v[i][2], -src.v[i][1]; h = y0 + y; k = 0.35 if c in metal else 1.0
        coat = smooth(0.3, 0.75, up[i]) * smooth(0.36, 0.62, 0.7 * noise2(x + 0.4 * y, z - 0.4 * y, 77, 4.6) + 0.3 * noise2(x, z, 78, 1.3))
        run = smooth(0.55, 0.1, abs(up[i])) * smooth(0.5, 0.78, 0.75 * noise2(x * 1.3 + z * 1.1, y * 0.14, 79, 1.5) + 0.25 * noise2(x - z, y, 80, 2.4))
        c = mix(c, mix(MossD, MossDry, smooth(-1.0, 3.0, h)), k * max(0.8 * coat, 0.55 * run))
        c = mix(c, mix(dark(c, 0.3), Film, 0.35), smooth(0.0, -32.0, h) * 0.55)
        c = mix(c, Weed, 0.5 * smooth(-2.2, -0.8, h) * smooth(1.4, 0.2, h))
        src.c[i] = c

class _Garden:
    """Stands in for the growth's builder: the moss and the weed as nagahold.py grows them, and among them, now and then,
    a coral or an anemone."""
    def __init__(s, dst, seed): s.d, s.seed, s.k = dst, seed, 0
    def __getattr__(s, n): return getattr(s.d, n)
    def lump(s, c, radii, col, seed, **kw):
        s.k += 1
        if col != Glim and H(s.seed, s.k) < 0.12:
            col = CORALS[int(H(s.seed + 1, s.k) * len(CORALS)) % len(CORALS)]
            if H(s.seed + 2, s.k) < 0.4: s.d.petals((c[0], c[1] + radii[1] * 0.5, c[2]), radii[0] * 0.8, 7, col, Bead, 0.5); return
            return s.d.lump(c, (radii[0] * 0.7, radii[1] * 1.4, radii[2] * 0.7), col, seed, **kw)
        return s.d.lump(c, radii, col, seed, **kw)
_overgrow = overgrow
def overgrow(src, dst, y0, seed, thick=1.0, walked=False, under=None, wide=1.6):
    return _overgrow(src, _Garden(dst, seed), y0, seed, thick, walked, under, wide)

def murk(sc, density=0.018):
    me = bpy.data.meshes.new('Murk'); h = 300
    vs = [(x, y, z) for z in (-80, -0.02) for y in (-h, h) for x in (-h, h)]
    me.from_pydata(vs, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
    ob = bpy.data.objects.new('Murk', me); sc.collection.objects.link(ob)
    m = bpy.data.materials.new('NereidSea'); m.use_nodes = True; nt = m.node_tree
    for q in list(nt.nodes):
        if q.type == 'BSDF_PRINCIPLED': nt.nodes.remove(q)
    out = next(q for q in nt.nodes if q.type == 'OUTPUT_MATERIAL'); vol = nt.nodes.new('ShaderNodeVolumePrincipled')
    vol.inputs['Color'].default_value = (0.3, 0.75, 0.9, 1); vol.inputs['Density'].default_value = density * 0.55
    nt.links.new(vol.outputs[0], out.inputs['Volume']); me.materials.append(m)

# ---------------------------------------------------------------- the scene
def build():
    sc = sketch_scene('Nereids', (300, 300, 300), (0.2, 0.35, 0.4), 'NereidFloor')
    if GROUND: bpy.data.objects.remove(next(o for o in sc.objects if o.name.startswith('VegGround')))
    G = Ground(GROUND) if GROUND else None
    PL = json.load(open(PLAN)) if PLAN else None
    if G: G.build(sc)
    if VIEW not in UNDER: sea(sc).scale = (4, 4, 1)
    else: murk(sc, 0.007 if VIEW == 'fortress' else 0.018)
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.data.energy = 3.4; sun.data.color = (1, 0.95, 0.86); sun.rotation_euler = (math.radians(55), 0, math.radians(-40))
    bg = next(q for q in sc.world.node_tree.nodes if q.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.58, 0.78, 0.96, 1); bg.inputs[1].default_value = 0.95
    if VIEW in UNDER: bg.inputs[0].default_value = (0.18, 0.55, 0.72, 1); bg.inputs[1].default_value = 1.3; sun.data.energy = 3.0
    if NIGHT:                                  # a moonlit night: the windows, the lamps and the trident's light are what one sees
        bg.inputs[0].default_value = (0.005, 0.011, 0.027, 1); bg.inputs[1].default_value = 1.0
        sun.data.energy = 0.22; sun.data.color = (0.62, 0.72, 1.0); sun.rotation_euler = (math.radians(62), 0, math.radians(150))
        if VIEW in UNDER: bg.inputs[0].default_value = (0.01, 0.04, 0.07, 1)
        for face in (-1, 1):                   # the great pearl lights the crest, the head and the keep's roof
            ld = bpy.data.lights.new('PearlLight', 'POINT'); ld.energy = 8000; ld.color = (1.0, 0.95, 0.88); ld.shadow_soft_size = 4.0
            lo = bpy.data.objects.new('PearlLight', ld); sc.collection.objects.link(lo); lo.location = (0, -(TOWER_Z + face * 18.0), TRIDENT_BAR + 4.4)
    total = 0
    def put(name, f, x=0, y=0, z=0, yaw=0, grow=1.0):
        nonlocal total
        b = FB()
        with b.push((0, 0, 0), yaw=yaw): f(b)
        weathered(b, y)
        ob = b.build(name, x, z, sc); ob.location.z = y; glowing(ob, 4.0); t = sum(len(p.vertices) - 2 for p in ob.data.polygons); total += t
        if MOSS and grow > 0:
            m = FB(); overgrow(b, m, y, 900 + len(name) * 13 + int(x * 7 + z * 3), grow, name in ('court', 'steps', 'avenue'),
                               (lambda p: y + p.y < G.at(x + p.x * math.cos(math.radians(yaw)) + p.z * math.sin(math.radians(yaw)), z - p.x * math.sin(math.radians(yaw)) + p.z * math.cos(math.radians(yaw))) - 0.15) if G and name not in ('court', 'steps', 'avenue') else None)
            if m.f: mo = m.build(name + '_growth', x, z, sc); mo.location.z = y; glowing(mo, 4.0); total += len(m.f)
        print('%-12s %6d tris' % (name, t)); return ob
    at = lambda x, z: G.at(x, z) if G else (GROUND_Y if z > -COURT_DEEP else APRON)
    put('gatehouse', palace_gate, 0, GROUND_Y, 0, grow=0.4); put('court', palace_court, grow=0); put('steps', palace_steps, grow=0); put('avenue', lambda b: avenue(b, at), grow=0.5)
    for s in (-1, 1): put('guardian%d' % s, lambda b, s=s: (bastion(b, 5.2, (PL['guards'][(s + 1) // 2] if PL else -40.6) - GUARD_Y, 0.0, 70), statue(b, 14.0, s, 'conch', 4, False, 1, moss=1.0)), s * 14.6, GUARD_Y, -20.5, grow=0.3)
    for i in range(COBRA_PAIRS):
        for s in (-1, 1):
            z = STAIR_FOOT - COBRA_FIRST - i * COBRA_APART
            put('statue', lambda b, i=i, s=s: avenue_statue(b, s, 200 + i * 2 + s), s * COBRA_X, at(s * COBRA_X, z), z, s * 68, grow=0.3)
    put('seagate', sea_gate, grow=0.6)
    for s in (-1, 1): put('queen%d' % s, lambda b, s=s: statue(b, QUEEN_S, s, 'bearer', 5, False, 1, queen=True, moss=1.0), s * QUEEN_X, QUEEN_FOOT, QUEEN_Z, 0, grow=0.2); pour(sc, s)
    put('great', trident_keep, 0, 0, TOWER_Z, grow=0.5); put('trident', great_trident, 0, 0, TOWER_Z, grow=0)
    if PL:
        for i, (x, z, r, foot, base, top, tiers) in enumerate(PL['towers']): put('tower%d' % i, lambda b: nereid_tower(b, r, foot, base, top, 100 + i * 40, tiers), x, 0, z, grow=0.6)
        for i, (x0, z0, x1, z1, nx, nz, foot, y, high) in enumerate(PL['walls']):
            put('wall%d' % i, lambda b: arcade_wall(b, math.hypot(x1 - x0, z1 - z0), foot, y, high, 400 + i), x0, 0, z0, yaw_out(nx, nz), grow=0.8)
        for i, (x, z, hl, hd, y, wall, roof) in enumerate(PL.get('temples', PL.get('shrines', []))): put('shrine%d' % i, lambda b: temple(b, hl, hd, wall, roof, 500 + i), x, y, z, grow=0.3)
    f = FB(); f.capsule((2.0, GROUND_Y + 1.35, -8), (2.0, GROUND_Y + 2.1, -8), 0.2, hexc('#4f7fd0'), 10); f.sphere((2.0, GROUND_Y + 2.5, -8), 0.26, hexc('#f2c9a0'), 8, 12); f.build('figure', 0, 0, sc)
    print('in all', total)
    G_ = GROUND_Y
    views = {'front': ((0, G_ + 7, 0), (0, G_ + 5.5, -42), 26), 'door': ((0, G_ + 4.5, 0), (4.5, G_ + 3.0, -17), 24),
             'guard': ((14.6, -24.5, -20.5), (0, -29, -47), 30), 'avenue': ((0, APRON + 8, -40), (3, APRON + 5, -112), 24),
             'fortress': ((0, -20, 20), (-14, APRON + 6, -95), 26), 'ward': ((-28, -24, 8), (-6, -22, -14), 30),
             'surface': ((0, 24, 30), (16, 3, -120), 26), 'seagate': ((0, 17, -50), (-34, 4, -124), 28), 'colossi': ((22, 12, -50), (64, 5, -96), 30), 'quarter': ((0, 12, 24), (95, 40, -125), 28), 'far': ((0, 55, 40), (130, 18, -330), 40), 'giants': ((0, 44, 46), (-34, 3, -96), 26), 'afar': ((0, 60, 46), (420, 14, -900), 55), 'back': ((0, 60, 46), (-170, 25, 330), 30), 'head': ((0, 88, 46), (60, 60, -90), 34), 'keepside': ((0, 50, 46), (-60, 30, -60), 30), 'approach': ((0, 52, 46), (45, 2.5, -170), 30), 'upward': ((0, 20, 30), (0, G_ + 3, -44), 20),
             'maw': ((0, G_ + 11, 0), (4, G_ + 2, -33), 20), 'colossus': ((0, 30, 50), (-46, 20, -40), 24),
             'island': ((0, 10, 20), (-120, 62, -90), 28), 'corner': ((-14, -30, -16), (-4, -26, -36), 30), 'keep': ((0, 14, 46), (-40, 8, 4), 30), 'top': ((0, 0, 20), (60, 160, -140), 28)}
    cam = bpy.data.cameras.new('Cam'); cam.clip_end = 3000; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    for v in VIEW.split(','):                                              # (several views from one building: OUT_view.png each)
        look, eye, lens = views[v]; cam.lens = lens
        a, e = Vector((look[0], -look[2], look[1])), Vector((eye[0], -eye[2], eye[1]))
        co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()
        if ARG:
            sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
            sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.25
            sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
            if NIGHT: sc.view_settings.exposure = 0.6
            out = OUT if ',' not in VIEW else OUT[:-4] + '_' + v + '.png'
            sc.render.filepath = out; bpy.ops.render.render(write_still=True, scene=sc.name)
            if NIGHT: bloom(out)

def bloom(path, thresh=0.72, strength=1.1):
    """What the game's glow does to what shines: the bright spill over, softly, at a few sizes."""
    import numpy as np
    im = bpy.data.images.load(path); w, h = im.size
    px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4); rgb = px[..., :3]
    hi = rgb * np.clip((rgb.max(axis=2, keepdims=True) - thresh) / (1 - thresh), 0, 1)
    def box(a, r, ax):
        c = np.cumsum(np.pad(a, [(r + 1, r) if i == ax else (0, 0) for i in range(3)], mode='edge'), axis=ax); n = a.shape[ax]
        return (np.take(c, np.arange(2 * r + 1, 2 * r + 1 + n), axis=ax) - np.take(c, np.arange(n), axis=ax)) / (2 * r + 1)
    def blur(a, r):
        for _ in range(3): a = box(box(a, r, 0), r, 1)
        return a
    k = w / 1600
    glow = sum(wt * blur(hi, max(1, int(r * k))) for r, wt in ((3, 0.5), (10, 0.35), (30, 0.25), (80, 0.2)))
    px[..., :3] = np.clip(rgb + strength * glow, 0, 1)
    im.pixels.foreach_set(px.ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save()

build()
