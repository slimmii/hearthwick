# Pudgy, comic houses (game metres, y up, front -Z): the look of BuildingMesher.cs after the restyle, so houses sit
# with the soft, rounded farm animals. Chunky rounded timbers, fat corner posts, a stone plinth that bulges out at the
# foot, thick window and door frames, and a thick roof whose slopes puff up between the eave and the ridge, with
# rolled edges all round and a fat ridge roll. Ports to Scripts/Building/BuildingMesher.cs (+ BuildingMesher.Pudgy.cs).
# In the snowy north the roofs lie under snow (snow=True: a thick white blanket over each slope, slid off above the
# eaves, a white ridge, a cap on the chimney).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/house.py').read()). It builds its own scenes ("House", and
# "HouseSnow" on white ground; SNOW_ONLY = True before the exec builds only the second).
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

T = 1.5; StoryH = 2.8; Foundation = 0.25; WallT = 0.24; DoorW = 1.0; DoorH = 2.05; WindowW = 0.85; WindowSill = 0.95; WindowTop = 2.0
Overhang = 0.55; Pitch = 0.75
# the pudgy look
RoofTh = 0.32      # roof thickness at the eave (was 0.14)
Puff = 0.3         # how far a slope bulges up between eave and ridge
BeamW = 0.21; BeamOut = 0.075; BeamR = 0.05   # timbers: width, how far proud of the wall, edge radius
CornerR = 0.22      # the fat round post at an outside corner
PlinthOut = 0.18; PlinthTop = 0.5; PlinthR = 0.15
Plaster = hexc('#f1e6cf'); BeamC = P.WoodDark; StoneC = hexc('#9c968c'); RoofC = P.Roof; Glass = hexc('#bfe3f0'); Shutter = hexc('#3fa7b8')
FrameC = P.Wood
SnowTh = 0.15      # how thick the snow lies on a roof
SnowC = hexc('#f4f7fa'); SnowEdgeC = hexc('#dbe6f2')

def floor_y(l): return Foundation + l * StoryH

def frame(e):
    vert, X, Z = e
    return (V(X * T, 0, Z * T), V(0, 0, 1), V(1, 0, 0)) if vert else (V(X * T, 0, Z * T), V(1, 0, 0), V(0, 0, 1))

def edge_box(b, e, s0, s1, ya, yb, n0, n1, col, r=0.0):
    if s1 - s0 < 1e-3 or yb - ya < 1e-3: return
    p0, u, n = frame(e)
    c = p0 + u * ((s0 + s1) / 2) + n * ((n0 + n1) / 2) + V(0, (ya + yb) / 2, 0)
    sz = V(abs(u.x) * (s1 - s0) + abs(n.x) * (n1 - n0), yb - ya, abs(u.z) * (s1 - s0) + abs(n.z) * (n1 - n0))
    if r > 0: b.round_box(c, sz, r, col, 2)
    else: b.box(c, sz, col)

def round_beam(b, a, d, w, h, col, r):
    """MeshBuilder.RoundBeam: a beam from a to d with rounded edges."""
    a = Vector(a); d = Vector(d); z = d - a; ln = z.length; z.normalize()
    up = Vector((0, 0, -1)) if abs(z.y) > 0.95 else Vector((0, 1, 0))
    x = up.cross(z).normalized(); y = z.cross(x)
    m = Matrix.Translation((a + d) * 0.5) @ Matrix((x, y, z)).transposed().to_4x4()
    b.stack.append(b.xf @ m); b.round_box((0, 0, 0), (w, h, ln + w * 0.5), r, col, 2); b.pop()

# ------------------------------------------------------------------ walls

def wall_edge(b, e, side, level, op, timber, wall, brace_flip):
    """One exterior wall tile (side: +1 = outside toward +n, -1 = toward -n)."""
    h = WallT / 2; y0 = Foundation if level == 0 else floor_y(level); y1 = floor_y(level + 1)
    pieces = []
    if op is None: pieces.append((0, T, y0, y1))
    else:
        w = DoorW if op == 'door' else WindowW; a = (T - w) / 2; d = T - a
        pieces += [(0, a, y0, y1), (d, T, y0, y1)]
        if op == 'door': pieces.append((a, d, y0 + DoorH, y1))
        else: pieces += [(a, d, y0, y0 + WindowSill), (a, d, y0 + WindowTop, y1)]
    for (s0, s1, ya, yb) in pieces: edge_box(b, e, s0, s1, ya, yb, -h, h, wall)
    o0, o1 = (h, h + BeamOut) if side > 0 else (-h - BeamOut, -h)
    if timber:
        # rails at the floor and the top, posts at both ends: chunky and rounded, a little proud of the wall
        edge_box(b, e, -0.02, T + 0.02, y0, y0 + BeamW, o0, o1, BeamC, BeamR)
        edge_box(b, e, -0.02, T + 0.02, y1 - BeamW, y1, o0, o1, BeamC, BeamR)
        edge_box(b, e, 0, BeamW, y0, y1, o0, o1, BeamC, BeamR)
        edge_box(b, e, T - BeamW, T, y0, y1, o0, o1, BeamC, BeamR)
        if op is None:
            p0, u, n = frame(e); off = n * ((o0 + o1) / 2)
            a = p0 + u * (BeamW if brace_flip else T - BeamW) + off + V(0, y0 + BeamW, 0)
            d = p0 + u * (T - BeamW if brace_flip else BeamW) + off + V(0, y1 - BeamW, 0)
            round_beam(b, a, d, BeamW * 0.85, BeamOut, BeamC, BeamR * 0.8)
        if op == 'window':
            a = (T - WindowW) / 2 - 0.15; d = T - a
            edge_box(b, e, a, a + 0.15, y0, y1, o0, o1, BeamC, BeamR)
            edge_box(b, e, d - 0.15, d, y0, y1, o0, o1, BeamC, BeamR)
    if op: opening(b, e, side, op, y0, y1, level)

def opening(b, e, side, op, y0, y1, level):
    h = WallT / 2
    if op == 'door':
        a = (T - DoorW) / 2; d = T - a; top = y0 + DoorH
        edge_box(b, e, a - 0.15, a + 0.02, y0, top + 0.02, -h - 0.1, h + 0.1, FrameC, 0.05)
        edge_box(b, e, d - 0.02, d + 0.15, y0, top + 0.02, -h - 0.1, h + 0.1, FrameC, 0.05)
        edge_box(b, e, a - 0.2, d + 0.2, top - 0.02, top + 0.22, -h - 0.13, h + 0.13, FrameC, 0.07)   # a fat lintel
        # the leaf (closed here), planks and a round window
        edge_box(b, e, a, d, y0, top, -0.04, 0.04, hexc('#c0653f'), 0.03)
        p0, u, n = frame(e)
        b.sphere(p0 + u * (d - 0.17) + n * (side * 0.08) + V(0, y0 + 1.0, 0), 0.06, P.Gold, 5, 8)
        if level == 0:   # a round step
            edge_box(b, e, a - 0.15, d + 0.15, -0.1, Foundation, (h if side > 0 else -h - 0.6), (h + 0.6 if side > 0 else -h), StoneC, 0.1)
    else:
        a = (T - WindowW) / 2; d = T - a; sill = y0 + WindowSill; top = y0 + WindowTop
        edge_box(b, e, a - 0.12, a + 0.02, sill, top, -h - 0.06, h + 0.06, FrameC, 0.04)
        edge_box(b, e, d - 0.02, d + 0.12, sill, top, -h - 0.06, h + 0.06, FrameC, 0.04)
        edge_box(b, e, a - 0.18, d + 0.18, sill - 0.13, sill + 0.02, -h - 0.16, h + 0.16, FrameC, 0.06)   # a fat sill
        edge_box(b, e, a - 0.14, d + 0.14, top - 0.02, top + 0.14, -h - 0.08, h + 0.08, FrameC, 0.06)
        edge_box(b, e, a, d, sill, top, -0.02, 0.02, Glass)
        edge_box(b, e, T / 2 - 0.04, T / 2 + 0.04, sill, top, -0.05, 0.05, FrameC, 0.02)
        edge_box(b, e, a, d, (sill + top) / 2 - 0.04, (sill + top) / 2 + 0.04, -0.05, 0.05, FrameC, 0.02)
        # rounded shutters and a flower box
        o0, o1 = (h + 0.03, h + 0.1) if side > 0 else (-h - 0.1, -h - 0.03)
        sw = WindowW / 2
        edge_box(b, e, a - 0.13 - sw, a - 0.13, sill + 0.05, top - 0.03, o0, o1, Shutter, 0.03)
        edge_box(b, e, d + 0.13, d + 0.13 + sw, sill + 0.05, top - 0.03, o0, o1, Shutter, 0.03)
        f0, f1 = (h + 0.04, h + 0.36) if side > 0 else (-h - 0.36, -h - 0.04)
        edge_box(b, e, a - 0.08, d + 0.08, sill - 0.38, sill - 0.12, f0, f1, P.Wood, 0.07)
        p0, u, n = frame(e); fo = (f0 + f1) / 2
        cols = [hexc('#f3a6b8'), hexc('#d9553f'), hexc('#f2c14e'), hexc('#fbf7ee')]
        for i in range(4):
            pos = p0 + u * (a + 0.06 + i * (WindowW - 0.12) / 3) + n * fo + V(0, sill - 0.1, 0)
            b.sphere(pos, 0.13, P.Leaf, 5, 8); b.sphere(pos + V(0, 0.1, side * 0.04), 0.08, cols[i], 5, 8)

def plinth(b, e, side, s0, s1):
    """The stone foot of an outside wall: it bulges out past the wall and rounds over at the top."""
    h = WallT / 2
    n0, n1 = (-h, h + PlinthOut) if side > 0 else (-h - PlinthOut, h)
    edge_box(b, e, s0, s1, -0.25, PlinthTop, n0, n1, StoneC, PlinthR)

def corner_post(b, x, z, y0, y1, col):
    b.cyl(V(x, y0, z), V(x, y1, z), CornerR, CornerR, col, 14)

# ------------------------------------------------------------------ the roof

def bump(t): return Puff * math.sin(math.pi * t) ** 0.8

def puff_sheet(b, P_, nu, nt, col):
    """A roof slope: P_(u, t) is the flat underside point (t = 0 eave .. 1 ridge); the top is lifted along the slope's
    normal by the thickness plus the puff, as a smooth grid (MeshBuilder.Grid)."""
    pts = [[P_(i / nu, j / nt) for i in range(nu + 1)] for j in range(nt + 1)]
    nrm = (pts[0][nu] - pts[0][0]).cross(pts[nt][0] - pts[0][0]).normalized()
    if nrm.y < 0: nrm = -nrm
    top = [[pts[j][i] + nrm * (RoofTh + bump(j / nt)) for i in range(nu + 1)] for j in range(nt + 1)]
    verts = [p for row in top for p in row]
    faces = [(j * (nu + 1) + i, j * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i + 1, (j + 1) * (nu + 1) + i) for j in range(nt) for i in range(nu)]
    b._emit(verts, faces, col, True)
    # the underside, flat
    b.quad(pts[0][0], pts[0][nu], pts[nt][nu], pts[nt][0], dark(P.Wood, 0.1))
    return nrm

def ease(a, b_, x):
    t = max(0.0, min(1.0, (x - a) / (b_ - a))); return t * t * (3 - 2 * t)

def snow_sheet(b, P_, nrm, nu, seed):
    """Snow on a roof slope (BuildingMesher.SnowSheet): a second sheet over the slope from a scalloped line above the
    eave (where it slid off in rounded tongues) up to the ridge, a rounded lip at its lower edge, thinning to nothing
    at the slope's two ends so the rolled edges of the roof show through."""
    ns = nu * 4; nk = 6
    verts = []
    def lip(x):   # rounded tongues: a smooth noise along the eave, one tongue to a tile or so
        i = math.floor(x); f = x - i; f = f * f * (3 - 2 * f)
        return H(seed, i) + (H(seed, i + 1) - H(seed, i)) * f
    for k in range(nk + 1):
        for i in range(ns + 1):
            u = i / ns
            low = 0.1 + 0.17 * lip(u * nu * 1.3)
            t = min(1.0, low + (1 - low) * k / nk)
            ends = ease(0.0, 0.08, u) * ease(1.0, 0.92, u)
            depth = SnowTh * (1 - (1 - k / nk) ** 3) * ends
            verts.append(P_(u, t) + nrm * (RoofTh + bump(t) + depth + 0.006))
    faces = [(k * (ns + 1) + i, k * (ns + 1) + i + 1, (k + 1) * (ns + 1) + i + 1, (k + 1) * (ns + 1) + i) for k in range(nk) for i in range(ns)]
    b._emit(verts, faces, SnowC, True)

def roll(b, path, rad, col):
    """A rolled edge: a round section of radius rad[i] along path (MeshBuilder.Sweep)."""
    b.sweep(path, rad, rad, col, 12)

def pitched_roof(b, x0, z0, x1, z1, yb, col, hip, wall, timber, snow=False):
    wx = x1 - x0; wz = z1 - z0; alongX = wx >= wz
    ln = wx if alongX else wz; span = wz if alongX else wx
    centre = V((x0 + x1) / 2, yb, (z0 + z1) / 2)
    o = Overhang; half = span / 2; rh = half * Pitch; eaveY = -o * Pitch
    L = ln / 2 + o; Sd = half + o
    b.push(tuple(centre), 0 if alongX else 90)
    hipIn = min(Sd, L) if hip else 0
    r0 = V(-L + hipIn, rh, 0); r1 = V(L - hipIn, rh, 0)
    if hip and r0.x > r1.x: r0.x = r1.x = 0
    edge = dark(col, 0.12)
    nt = 8
    for sd in (-1, 1):
        e0 = V(-L, eaveY, sd * Sd); e1 = V(L, eaveY, sd * Sd)
        nrm = puff_sheet(b, lambda u, t: (e0.lerp(e1, u)).lerp(r0.lerp(r1, u), t), max(2, int(ln / 1.5)), nt, col)
        if snow: snow_sheet(b, lambda u, t: (e0.lerp(e1, u)).lerp(r0.lerp(r1, u), t), nrm, max(2, int(ln / 1.5)), 11 + sd)
        mid = RoofTh * 0.5
        roll(b, [e0 + nrm * mid, e1 + nrm * mid], [mid + 0.05] * 2, edge)
    if hip:
        for sd in (-1, 1):
            a = V(sd * L, eaveY, -Sd); d = V(sd * L, eaveY, Sd); rp = r0 if sd < 0 else r1
            nrm = puff_sheet(b, lambda u, t: (a.lerp(d, u)).lerp(rp, t), 4, nt, col)
            if snow: snow_sheet(b, lambda u, t: (a.lerp(d, u)).lerp(rp, t), nrm, 4, 15 + sd)
            roll(b, [a + nrm * (RoofTh / 2), d + nrm * (RoofTh / 2)], [RoofTh / 2 + 0.03] * 2, edge)
            # the hip lines: rolls from each corner up to the ridge's end
            for cz in (-1, 1):
                c0 = V(sd * L, eaveY, cz * Sd)
                n1 = V(0, Sd, cz * (rh - eaveY)).normalized(); n2 = V(sd * (rh - eaveY), abs(rp.x - sd * L), 0).normalized()
                nn = (n1 + n2).normalized()
                path = []; rad = []
                for j in range(nt + 1):
                    t = j / nt; th = RoofTh + bump(t); path.append(c0.lerp(rp, t) + nn * (th * 0.5)); rad.append(th * 0.5 + 0.04)
                roll(b, path, rad, edge)
    else:
        for sd in (-1, 1):
            x = sd * ln / 2
            # the gable: wall in the wall plane, timbers on it
            a = V(x, 0, -half); d = V(x, 0, half); t = V(x, rh - 0.02, 0)
            b._emit([a, d, t], [(0, 1, 2)], wall, False)
            if timber:
                off = V(sd * 0.05, 0, 0)
                round_beam(b, a + off + V(0, 0.1, 0), d + off + V(0, 0.1, 0), BeamOut, BeamW, BeamC, BeamR)
                round_beam(b, V(x, 0, 0) + off, t + off, BeamW, BeamOut, BeamC, BeamR)
                round_beam(b, a + off, t + off, BeamW * 0.9, BeamOut, BeamC, BeamR)
                round_beam(b, d + off, t + off, BeamW * 0.9, BeamOut, BeamC, BeamR)
            # the roof's end: a roll along each sloped edge, as fat as the roof is there
            xo = sd * L
            for cz in (-1, 1):
                e = V(xo, eaveY, cz * Sd); rr = V(xo, rh, 0)
                nrm = V(0, Sd, cz * (rh - eaveY)).normalized()
                path = []; rad = []
                for j in range(nt + 1):
                    tt = j / nt; th = RoofTh + bump(tt); path.append(e.lerp(rr, tt) + nrm * (th * 0.5)); rad.append(th * 0.5 + 0.03)
                roll(b, path, rad, edge)
    # a fat ridge roll (under snow: white, and fatter)
    top = V(0, RoofTh / Pitch * 0.8 + 0.02, 0)
    rr_ = 0.32 if snow else 0.26; rc_ = SnowC if snow else edge
    if (r1 - r0).length > 0.05: roll(b, [r0 + top - V(0 if hip else 0.08, 0, 0), r1 + top + V(0 if hip else 0.08, 0, 0)], [rr_, rr_], rc_)
    else: b.sphere(r0 + top, rr_ + 0.04, rc_, 8, 12)
    b.pop()
    return rh

def chimney(b, x, z, ybase, ytop, snow=False):
    """A chubby chimney: a rounded stack that narrows a little, a fat rounded cap (under a cushion of snow)."""
    h = ytop - ybase
    b.round_box(V(x, ybase + h * 0.35, z), (0.95, h * 0.7, 0.95), 0.2, P.Stone, 3)
    b.round_box(V(x, ybase + h * 0.72, z), (0.82, h * 0.56, 0.82), 0.18, P.Stone, 3)
    b.round_box(V(x, ytop - 0.08, z), (1.08, 0.3, 1.08), 0.14, P.StoneDark, 3)
    if snow: b.round_box(V(x, ytop + 0.11, z), (1.0, 0.2, 1.0), 0.1, SnowC, 3)

# ------------------------------------------------------------------ a whole house

def house(name, x_at, W, D, levels, roof, timber, wall, openings, chim=None, sc=None, snow=False):
    b = FB()
    # walls: front (z = 0, outside -z), back (z = D), left (x = 0, outside -x), right (x = W)
    sides = [((False, i, 0), -1) for i in range(W)] + [((False, i, D), 1) for i in range(W)] + \
            [((True, 0, j), -1) for j in range(D)] + [((True, W, j), 1) for j in range(D)]
    for l in range(levels):
        for (e, sd) in sides:
            op = openings.get((l,) + e)
            wall_edge(b, e, sd, l, op, timber, wall, ((e[1] + e[2] + l) & 1) == 0)
    # the plinth, in runs broken at doors
    for (e, sd) in sides:
        if openings.get((0,) + e) == 'door':
            a = (T - DoorW) / 2 - 0.15; plinth(b, e, sd, -0.02, a); plinth(b, e, sd, T - a, T + 0.02)
        else: plinth(b, e, sd, -0.02, T + 0.02)
    for (x, z, ox, oz) in ((0, 0, -1, -1), (W * T, 0, 1, -1), (0, D * T, -1, 1), (W * T, D * T, 1, 1)):
        # the post sits a little outward of the corner so it never shows inside; the plinth's corner is a quarter round
        corner_post(b, x + ox * 0.08, z + oz * 0.08, Foundation, floor_y(levels), BeamC if timber else wall)
        c = V(x + ox * WallT / 2, 0, z + oz * WallT / 2)
        b.cyl(c + V(0, -0.25, 0), c + V(0, PlinthTop - PlinthR, 0), PlinthOut, PlinthOut, StoneC, 14, capB=False)
        b.ellipsoid(c + V(0, PlinthTop - PlinthR, 0), (PlinthOut, PlinthR, PlinthOut), StoneC, 5, 14, 0.0)
    # the floor slab top so it reads closed
    b.box(V(W * T / 2, Foundation - 0.05, D * T / 2), (W * T, 0.1, D * T), hexc('#c8a27a'))
    yb = floor_y(levels)
    rh = pitched_roof(b, 0, 0, W * T, D * T, yb, RoofC, roof == 'hip', wall, timber, snow)
    if chim: chimney(b, chim[0], chim[1], yb - 0.4, yb + rh + 1.25, snow)
    b.build(name, x_at, 0, sc)

def build_houses(snow=False):
    sc = sketch_scene('HouseSnow', (20, 12, 14), (0.84, 0.88, 0.93), 'SnowGround') if snow else sketch_scene('House', (20, 12, 14))
    ops = {(0, False, 1, 0): 'window', (0, False, 2, 0): 'door', (0, False, 3, 0): 'window',
           (1, False, 1, 0): 'window', (1, False, 3, 0): 'window', (0, True, 0, 1): 'window', (1, True, 0, 2): 'window',
           (0, True, 5, 2): 'window', (1, True, 5, 1): 'window'}
    house('timber_gable', -11, 5, 4, 2, 'gable', True, Plaster, ops, chim=(5.5, 4.4), sc=sc, snow=snow)
    ops2 = {(0, False, 1, 0): 'door', (0, False, 2, 0): 'window', (0, True, 0, 1): 'window', (0, True, 3, 1): 'window'}
    house('cottage_hip', 3, 3, 3, 1, 'hip', False, hexc('#f4d9a8'), ops2, chim=(1.2, 3.0), sc=sc, snow=snow)

if not globals().get('SNOW_ONLY'): build_houses()
build_houses(snow=True)
