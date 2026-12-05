# Round room (tower) sketches (game metres, y up, front -Z): the round wall with its door and windows in slots, the
# timber framing, the cone roof and the flat roof with battlements, and towers with squared quarters (against a house,
# on its corner) under a roof that is cone over the round quarters and pyramid over the square ones. Ports to Scripts/Building/BuildingMesher.Arcs.cs.
# In the snowy north the cone carries a cap of snow (snow=True), like the house roofs (house.py).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/tower.py').read()). It builds its own scenes ("Tower",
# "TowerJoined", and "TowerSnow" on white ground; SNOW_ONLY = True before the exec builds only the last).
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

T = 1.5; StoryH = 2.8; Foundation = 0.25; WallT = 0.24; DoorW = 1.0; DoorH = 2.05; WindowW = 0.85; WindowSill = 0.95; WindowTop = 2.0
Overhang = 0.38; Pitch = 0.75
Plaster = hexc('#f1e6cf'); BeamC = P.WoodDark; StoneC = hexc('#9c968c'); RoofC = P.Roof; Glass = hexc('#bfe3f0'); Shutter = hexc('#3fa7b8')

def adir(a): return V(math.sin(a), 0, -math.cos(a))          # angle 0 faces -z (the lot front), a quarter turn faces +x

def arc_box(b, a0, a1, ya, yb, r0, r1, col):
    """A box bent round the y axis: angles [a0, a1], heights [ya, yb], radii [r0, r1]."""
    if a1 - a0 < 1e-4 or yb - ya < 1e-4: return
    n = max(1, math.ceil((a1 - a0) * r1 / 0.3))
    for i in range(n):
        p = a0 + (a1 - a0) * i / n; q = a0 + (a1 - a0) * (i + 1) / n
        P0 = lambda a, r, y: adir(a) * r + V(0, y, 0)
        b.quad(P0(p, r1, ya), P0(q, r1, ya), P0(q, r1, yb), P0(p, r1, yb), col)      # outside
        b.quad(P0(p, r0, ya), P0(q, r0, ya), P0(q, r0, yb), P0(p, r0, yb), col)      # inside
        b.quad(P0(p, r0, yb), P0(q, r0, yb), P0(q, r1, yb), P0(p, r1, yb), col)      # top
        b.quad(P0(p, r0, ya), P0(q, r0, ya), P0(q, r1, ya), P0(p, r1, ya), col)      # bottom
    for a in (a0, a1):
        P0 = lambda r, y: adir(a) * r + V(0, y, 0)
        b.quad(P0(r0, ya), P0(r1, ya), P0(r1, yb), P0(r0, yb), col)

whole_arc_box = arc_box

def slots(R): return 2 * int(math.pi * R / 0.966)

def clip(a0, a1, quarters):
    """The parts of an angle range on quarters that are still round (quarter q starts at q * 90 degrees)."""
    out = []
    for q in range(4):
        if not quarters[q]: continue
        for k in (-1, 0, 1):
            lo = max(a0, (q + 4 * k) * math.pi / 2); hi = min(a1, (q + 1 + 4 * k) * math.pi / 2)
            if hi - lo > 1e-4:
                if out and abs(out[-1][1] - lo) < 1e-5: out[-1] = (out[-1][0], hi)
                else: out.append((lo, hi))
    return out

def tower_walls(b, R, level=0, openings=None, timber=True, wall=Plaster, quarters=(1, 1, 1, 1)):
    """One storey of the round wall, on the quarters that are round. openings: {slot: 'door' | 'window'}."""
    openings = openings or {}
    def arc_box(b, a0, a1, ya, yb, r0, r1, col):
        for (p, q) in clip(a0, a1, quarters): whole_arc_box(b, p, q, ya, yb, r0, r1, col)
    rm = R * T; h = WallT / 2; n = slots(R); da = math.tau / n
    y0 = Foundation + level * StoryH; y1 = Foundation + (level + 1) * StoryH
    for k in range(n):
        mid = k * da; a0 = mid - da / 2; a1 = mid + da / 2; op = openings.get(k)
        pieces = []
        if op is None: pieces.append((a0, a1, y0, y1))
        else:
            hw = (DoorW if op == 'door' else WindowW) / 2 / rm
            pieces += [(a0, mid - hw, y0, y1), (mid + hw, a1, y0, y1)]
            if op == 'door': pieces.append((mid - hw, mid + hw, y0 + DoorH, y1))
            else: pieces += [(mid - hw, mid + hw, y0, y0 + WindowSill), (mid - hw, mid + hw, y0 + WindowTop, y1)]
        for (p, q, ya, yb) in pieces: arc_box(b, p, q, ya, yb, rm - h, rm + h, wall)
        if timber:
            pw = 0.16 / rm
            arc_box(b, a0, a1, y0, y0 + 0.16, rm + h, rm + h + 0.05, BeamC); arc_box(b, a0, a1, y1 - 0.16, y1, rm + h, rm + h + 0.05, BeamC)
            arc_box(b, a0 - pw / 2, a0 + pw / 2, y0, y1, rm + h, rm + h + 0.05, BeamC)       # a post where two slots meet
            if op == 'window':
                hw = WindowW / 2 / rm; g = 0.12 / rm
                arc_box(b, mid - hw - g, mid - hw, y0, y1, rm + h, rm + h + 0.05, BeamC); arc_box(b, mid + hw, mid + hw + g, y0, y1, rm + h, rm + h + 0.05, BeamC)
        if op == 'door':
            hw = DoorW / 2 / rm; f = 0.1 / rm
            arc_box(b, mid - hw - f, mid - hw, y0, y0 + DoorH, rm - h - 0.04, rm + h + 0.04, P.Wood)
            arc_box(b, mid + hw, mid + hw + f, y0, y0 + DoorH, rm - h - 0.04, rm + h + 0.04, P.Wood)
            arc_box(b, mid - hw - f * 1.2, mid + hw + f * 1.2, y0 + DoorH, y0 + DoorH + 0.14, rm - h - 0.065, rm + h + 0.065, P.Wood)
            # the leaf stays flat, on the chord between the jambs
            a = adir(mid - hw) * rm; d = adir(mid + hw) * rm; c = (a + d) / 2
            with b.push((c.x, y0 + DoorH / 2, c.z), axis=(0, 1, 0), deg=-math.degrees(mid)):
                b.round_box((0, 0, 0), (DoorW - 0.02, DoorH - 0.02, 0.07), 0.03, P.Wood, 2)
                b.cyl((0, DoorH * 0.25, -0.045), (0, DoorH * 0.25, 0.045), 0.12, 0.12, P.Glass, 12)
            if level == 0:       # the step outside
                arc_box(b, mid - hw - f, mid + hw + f, 0, Foundation * 0.5, rm + h, rm + h + 0.75, StoneC)
                arc_box(b, mid - hw - f * 0.5, mid + hw + f * 0.5, 0, Foundation, rm + h, rm + h + 0.38, StoneC)
        if op == 'window':
            hw = WindowW / 2 / rm; f = 0.08 / rm; sill = y0 + WindowSill; top = y0 + WindowTop
            arc_box(b, mid - hw - f, mid - hw, sill, top, rm - h - 0.03, rm + h + 0.03, P.Wood)
            arc_box(b, mid + hw, mid + hw + f, sill, top, rm - h - 0.03, rm + h + 0.03, P.Wood)
            arc_box(b, mid - hw - f * 1.6, mid + hw + f * 1.6, sill - 0.08, sill, rm - h - 0.1, rm + h + 0.1, P.Wood)
            arc_box(b, mid - hw - f * 1.2, mid + hw + f * 1.2, top, top + 0.1, rm - h - 0.04, rm + h + 0.04, P.Wood)
            arc_box(b, mid - hw, mid + hw, sill, top, rm - 0.02, rm + 0.02, Glass)
            arc_box(b, mid - 0.03 / rm, mid + 0.03 / rm, sill, top, rm - 0.05, rm + 0.05, P.Wood)
            arc_box(b, mid - hw, mid + hw, (sill + top) / 2 - 0.03, (sill + top) / 2 + 0.03, rm - 0.05, rm + 0.05, P.Wood)
            sw = WindowW / 2 / rm       # shutters folded open against the wall, and a flower box
            arc_box(b, mid - hw - f * 1.25 - sw, mid - hw - f * 1.25, sill + 0.04, top - 0.02, rm + h + 0.02, rm + h + 0.07, Shutter)
            arc_box(b, mid + hw + f * 1.25, mid + hw + f * 1.25 + sw, sill + 0.04, top - 0.02, rm + h + 0.02, rm + h + 0.07, Shutter)
            arc_box(b, mid - hw - 0.05 / rm, mid + hw + 0.05 / rm, sill - 0.3, sill - 0.08, rm + h + 0.02, rm + h + 0.3, P.Wood)
            for i in range(4):
                p = adir(mid - hw + 0.08 / rm + i * (WindowW - 0.16) / 3 / rm) * (rm + h + 0.16) + V(0, sill - 0.05, 0)
                b.sphere(p, 0.1, P.Leaf, 5, 8); b.sphere(p + V(0, 0.08, 0), 0.065, [hexc('#f3a6b8'), hexc('#d9553f'), hexc('#f2c14e'), hexc('#fbf7ee')][i], 4, 8)

def tower_floor(b, R, level=0):
    rm = R * T; y = Foundation + level * StoryH; seg = max(12, math.ceil(math.tau * rm / 0.3))
    ring = [adir(math.tau * i / seg) * rm for i in range(seg)]
    b._emit([p + V(0, y, 0) for p in ring], [tuple(range(seg))], hexc('#c8915e'), False)
    ya = -0.4 if level == 0 else y - 0.2
    for i in range(seg):
        p = ring[i]; q = ring[(i + 1) % seg]
        b.quad(p + V(0, ya, 0), q + V(0, ya, 0), q + V(0, y, 0), p + V(0, y, 0), StoneC if level == 0 else P.WoodDark)

SnowC = hexc('#f4f7fa')

def snow_cap(b, pts, eave, apex, th, seed):
    """Snow on a stretch of a tower's roof (BuildingMesher.SnowCap): a sheet over the roof from a line of rounded
    tongues a third of the way up to the point, lifted off the tiles by its thickness (a rounded lip below). pts: the
    eaves line of the stretch (a quarter, or the whole circle)."""
    tip = V(0, apex + th, 0); nk = 4; n = len(pts)
    def lip(x):
        i = math.floor(x); f = x - i; f = f * f * (3 - 2 * f)
        return H(seed, i) + (H(seed, i + 1) - H(seed, i)) * f
    verts = []
    for k in range(nk + 1):
        for i in range(n):
            low = 0.24 + 0.2 * lip(i * 0.45)
            t = low + (0.97 - low) * k / nk
            verts.append((pts[i] + V(0, eave + th, 0)).lerp(tip, t) + V(0, 0.02 + 0.17 * (1 - (1 - k / nk) ** 3), 0))
    faces = [(k * n + i, k * n + i + 1, (k + 1) * n + i + 1, (k + 1) * n + i) for k in range(nk) for i in range(n - 1)]
    b._emit(verts, faces, SnowC, True)

def cone_roof(b, R, level, col=RoofC, snow=False):
    """The cone: eaves past the wall like the other roofs, a finial on the point."""
    rm = R * T; yb = Foundation + (level + 1) * StoryH; re = rm + WallT / 2 + Overhang
    rise = cone_rise(R); eave = yb - (WallT / 2 + Overhang) * rise / rm; apex = yb + rise; th = 0.14
    seg = max(16, math.ceil(math.tau * re / 0.35))
    for i in range(seg):
        p = adir(math.tau * i / seg) * re; q = adir(math.tau * (i + 1) / seg) * re
        b._emit([p + V(0, eave + th, 0), q + V(0, eave + th, 0), V(0, apex + th, 0)], [(0, 1, 2)], col if i % 2 else dark(col, 0.04), False)
        b._emit([p + V(0, eave, 0), q + V(0, eave, 0), V(0, apex, 0)], [(0, 1, 2)], dark(P.Wood, 0.1), False)     # underside
        b.quad(p + V(0, eave, 0), q + V(0, eave, 0), q + V(0, eave + th, 0), p + V(0, eave + th, 0), P.WoodDark)   # fascia
    if snow:
        snow_cap(b, [adir(math.tau * i / seg) * re for i in range(seg + 1)], eave, apex, th, 31)
        b.sphere((0, apex + th + 0.1, 0), 0.3, SnowC, 6, 10)
    b.cyl((0, apex + th - 0.25, 0), (0, apex + th + 0.05, 0), 0.2, 0.06, dark(col, 0.2), 10)
    b.cyl((0, apex + th, 0), (0, apex + th + 0.5, 0), 0.05, 0.03, dark(P.Gold, 0.2), 6); b.sphere((0, apex + th + 0.55, 0), 0.08, P.Gold, 5, 8)

def tent_roof(b, R, level, kinds, col=RoofC):
    """The roof of a tower with squared quarters. Per quarter: 'round' the cone, 'square' a pyramid corner over the
    tower's own square quarter, 'over' the cone again (over a neighbour's roof), None nothing. One point, one eaves line."""
    rm = R * T; yb = Foundation + (level + 1) * StoryH; re = rm + WallT / 2 + Overhang
    rise = cone_rise(R); eave = yb - (WallT / 2 + Overhang) * rise / rm; apex = yb + rise; th = 0.14
    for q in range(4):
        if kinds[q] is None: continue
        a0 = q * math.pi / 2
        if kinds[q] == 'square': pts = [adir(a0) * re, adir(a0 + math.pi / 4) * (re * math.sqrt(2)), adir(a0 + math.pi / 2) * re]
        else:
            seg = max(4, math.ceil(math.pi / 2 * re / 0.35))
            pts = [adir(a0 + math.pi / 2 * i / seg) * re for i in range(seg + 1)]
        for i in range(len(pts) - 1):
            p, r = pts[i], pts[i + 1]
            b._emit([p + V(0, eave + th, 0), r + V(0, eave + th, 0), V(0, apex + th, 0)], [(0, 1, 2)], col if (i + q) % 2 else dark(col, 0.04), False)
            b._emit([p + V(0, eave, 0), r + V(0, eave, 0), V(0, apex, 0)], [(0, 1, 2)], dark(P.Wood, 0.1), False)
            b.quad(p + V(0, eave, 0), r + V(0, eave, 0), r + V(0, eave + th, 0), p + V(0, eave + th, 0), P.WoodDark)
    b.cyl((0, apex + th - 0.25, 0), (0, apex + th + 0.05, 0), 0.2, 0.06, dark(col, 0.2), 10)
    b.cyl((0, apex + th, 0), (0, apex + th + 0.5, 0), 0.05, 0.03, dark(P.Gold, 0.2), 6); b.sphere((0, apex + th + 0.55, 0), 0.08, P.Gold, 5, 8)

def straight_wall(b, x0, z0, x1, z1, level=0, wall=Plaster):
    y0 = Foundation + level * StoryH
    b.box(((x0 + x1) / 2, y0 + StoryH / 2, (z0 + z1) / 2), (abs(x1 - x0) + WallT, StoryH, abs(z1 - z0) + WallT), wall)

def house(b, x0, z0, x1, z1, col=RoofC):
    """A plain house block with a gable roof (ridge along x), to stand a tower against."""
    for (a, c, d, e) in ((x0, z0, x1, z0), (x0, z1, x1, z1), (x0, z0, x0, z1), (x1, z0, x1, z1)): straight_wall(b, a, c, d, e)
    yb = Foundation + StoryH; o = Overhang; half = (z1 - z0) / 2; zc = (z0 + z1) / 2; top = yb + half * Pitch
    for sgn in (-1, 1):
        b.quad(V(x0 - o, yb - o * Pitch, zc + sgn * (half + o)), V(x1 + o, yb - o * Pitch, zc + sgn * (half + o)), V(x1 + o, top, zc), V(x0 - o, top, zc), col)
    for x in (x0, x1): b._emit([V(x, yb, z0), V(x, yb, z1), V(x, top, zc)], [(0, 1, 2)], Plaster, False)

def cone_rise(R): return R * T * Pitch * 1.6 + 0.4      # (steeper than a house roof: a tower wants a pointed hat)

def flat_roof(b, R, level, wall=Plaster):
    rm = R * T; yb = Foundation + (level + 1) * StoryH; h = 0.5; t = 0.24
    seg = max(12, math.ceil(math.tau * rm / 0.3))
    b._emit([adir(math.tau * i / seg) * (rm + 0.05) + V(0, yb + 0.12, 0) for i in range(seg)], [tuple(range(seg))], light(P.Stone, 0.1), False)
    arc_box(b, 0, math.tau, yb, yb + 0.12, rm - 0.3, rm + 0.05, light(P.Stone, 0.1))
    arc_box(b, 0, math.tau, yb, yb + h, rm + WallT / 2 - t, rm + WallT / 2, wall)
    n = max(6, round(math.tau * rm / 0.75)); da = math.tau / n     # battlements: a merlon and a gap, about 0.75 m a pair
    for i in range(n): arc_box(b, i * da, i * da + da * 0.48, yb + h, yb + h + 0.3, rm + WallT / 2 - t, rm + WallT / 2, wall)

def tower(name, R, levels, roof, x, sc, timber=True, wall=Plaster, snow=False):
    b = FB()
    for l in range(levels):
        n = slots(R)
        ops = {k: 'window' for k in range(0, n, 2)}
        if l == 0: ops[0] = 'door'
        tower_walls(b, R, l, ops, timber, wall); tower_floor(b, R, l)
    cone_roof(b, R, levels - 1, snow=snow) if roof == 'cone' else flat_roof(b, R, levels - 1, wall)
    b.build(name, x, 0, sc)

def build_towers():
    sc = sketch_scene('Tower', (22, 12, 12))
    tower('turret', 1, 1, 'cone', -12, sc)
    tower('tower_r2', 2, 1, 'cone', -5, sc)
    tower('tower_r2_two', 2, 2, 'cone', 3, sc)
    tower('keep_r3_flat', 3, 2, 'flat', 13, sc, timber=False, wall=hexc('#b8b2a6'))

def build_joined():
    """Towers joined to a house: against its wall (two quarters squared, a D), and on its corner (three quarters round)."""
    sc = sketch_scene('TowerJoined', (0, 14, 16))
    R = 2; rm = R * T
    b = FB()       # against the wall: the +x quarters (0 and 1) are square, the house stands at x >= rm
    tower_walls(b, R, 0, {8: 'window', 10: 'window', 9: 'door'}, quarters=(0, 0, 1, 1)); tower_floor(b, R, 0)
    straight_wall(b, 0, -rm, rm, -rm); straight_wall(b, 0, rm, rm, rm); straight_wall(b, rm, -rm, rm, rm)
    tent_roof(b, R, 0, ('square', 'square', 'round', 'round'))
    house(b, rm, -rm - T, rm + 6 * T, rm + T)
    b.build('tower_against_wall', -8, 0, sc)
    b = FB()       # on the corner: the house has the quarter +x, +z (1); the cone carries on over its roof
    tower_walls(b, R, 0, {10: 'window', 11: 'door', 2: 'window'}, quarters=(1, 0, 1, 1)); tower_floor(b, R, 0)
    tent_roof(b, R, 0, ('round', 'over', 'round', 'round'))
    house(b, 0, 0, 6 * T, 4 * T)
    b.build('tower_on_corner', 8, 0, sc)

def build_snow():
    sc = sketch_scene('TowerSnow', (14, 10, 10), (0.84, 0.88, 0.93), 'SnowGround')
    tower('turret_snow', 1, 1, 'cone', -7, sc, snow=True)
    tower('tower_r2_snow', 2, 2, 'cone', 2, sc, snow=True)

if not globals().get('SNOW_ONLY'):
    build_towers()
    build_joined()
build_snow()
