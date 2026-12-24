# The scenes of dwarfhalls.py (which runs this file): a furnished home cut open, the steps of carving, the city.
HT = 2.8                                             # a room's height (BuildingDims.StoryH)
def rock_top(b, x0, x1, z0, z1, rooms, y, seed, cell=0.25):
    """The rock where it is cut away to look in: dark, in beds, but for the rooms (x0, x1, z0, z1), each with a lining of dressed
    stone round it whose cut edge is pale."""
    xs = sorted({x0, x1, *[r[0] for r in rooms], *[r[1] for r in rooms]}); zs = sorted({z0, z1, *[r[2] for r in rooms], *[r[3] for r in rooms]}); inside = lambda x, z: any(r[0] < x < r[1] and r[2] < z < r[3] for r in rooms)
    for i in range(len(xs) - 1):
        for j in range(len(zs) - 1):
            a, c, d, e = xs[i], xs[i + 1], zs[j], zs[j + 1]
            if inside((a + c) / 2, (d + e) / 2): continue
            ground(b, lambda x, z: y, a, c, d, e, cell, lambda p, q, a=a, d=d: (lambda w: shade(mix(RKD, RK, 0.25 + 0.55 * w), (hv(seed + p, q) - 0.5) * 0.05))(0.5 + 0.5 * math.sin((a + p * cell) * 0.7 + (d + q * cell) * 1.9 + 5 * noise((a + p * cell) / 2.5, 0, (d + q * cell) / 2.5, 4))))
def room_walls(b, rooms, y, col, seed, finish=True):
    """The faces between rock and room: dressed courses, a skirting, a rail, the pale edge on top."""
    inside = lambda x, z: any(r[0] < x < r[1] and r[2] < z < r[3] for r in rooms); xs = sorted({v for r in rooms for v in r[:2]}); zs = sorted({v for r in rooms for v in r[2:4]}); e = 0.01; T_ = 0.2
    def run(p, q, n, k):
        p, q, n = Vector(p), Vector(q), Vector(n); m = (p + q) / 2; Y_ = V(0, y, 0)
        if finish:
            wall(b, p, q, q + Y_, p + Y_, col, seed + k * 13, 0.47, 0.85, behind=m - n * 9 + V(0, 1, 0)); d = (q - p); L_ = d.length; d.normalize(); C_ = lambda yy, h, t, c: b.box(tuple(m + n * t / 2 + V(0, yy, 0)), (abs(d.x) * L_ + abs(n.x) * t, h, abs(d.z) * L_ + abs(n.z) * t), c); C_(0.11, 0.22, 0.1, AshD); C_(2.12, 0.1, 0.09, AshL); C_(y - 0.03, 0.09, 0.06, AshL); s = m - n * T_ / 2 + V(0, y + 0.012, 0); b.box(tuple(s), (abs(d.x) * (L_ + 2 * T_) + abs(n.x) * T_, 0.03, abs(d.z) * (L_ + 2 * T_) + abs(n.z) * T_), AshL)
        else:
            d = q - p; L_ = d.length; b.stack.append(b.xf @ Matrix.Translation(m) @ Matrix.Rotation(math.atan2(-n.x, -n.z), 4, 'Y')); rough(b, -L_ / 2 - 0.1, L_ / 2 + 0.1, 0, y, seed + k, 0.5, 0.42, None, 0.1, tone=0.06); b.stack.pop()
    k = 0
    for x in xs:
        for j in range(len(zs) - 1):
            zc = (zs[j] + zs[j + 1]) / 2; l, r = inside(x - e, zc), inside(x + e, zc); k += 1
            if l != r: run((x, 0, zs[j]), (x, 0, zs[j + 1]), (1 if r else -1, 0, 0), k)
    for z in zs:
        for i in range(len(xs) - 1):
            if not finish and z == zs[0]: continue                    # (the mouth of what is being hewn)
            xc = (xs[i] + xs[i + 1]) / 2; l, r = inside(xc, z - e), inside(xc, z + e); k += 1
            if l != r: run((xs[i], 0, z), (xs[i + 1], 0, z), (0, 0, 1 if r else -1), k)
def corner(b, x, z, h=HT, s=1.0): b.turned((x, 0, z), [(0.3 * s, 0), (0.3 * s, 0.25), (0.2 * s, 0.34), (0.17 * s, h - 0.55), (0.28 * s, h - 0.3), (0.3 * s, h + 0.03), (0, h + 0.03)], Ash, 8, 7, twist=0); b.turned((x, h * 0.5, z), [(0.2 * s, -0.09), (0.225 * s, -0.07), (0.225 * s, 0.07), (0.2 * s, 0.09)], Gold, 8, 1, twist=0)
def jambs(b, x, z, w, along='z', h=HT):
    """A doorway cut open: two posts either side of a passage."""
    for s in (-1, 1): p = (x, z + s * (w / 2 + 0.02)) if along == 'z' else (x + s * (w / 2 + 0.02), z); b.box((p[0], h / 2, p[1]), (0.34, h + 0.05, 0.34), AshL); b.box((p[0], 1.5, p[1]), (0.38, 0.14, 0.38), Bronze)
def front_wall(b, x0, x1, z, t, opens, y, seed, col=Ash):
    """The home's own face, cut at the rooms' height: thick, with its doors and windows (x, w, foot, h, kind)."""
    xs = [x0]
    for x, w, f, h, k in sorted(opens): xs += [x - w / 2, x + w / 2]
    xs.append(x1)
    for i in range(0, len(xs), 2): frus(b, (xs[i], xs[i + 1], z, z + t, 0), (xs[i], xs[i + 1], z, z + t, y), col, seed + i, course=0.47, block=0.85, top=AshL)
    for x, w, f, h, k in opens:
        if f > 0: frus(b, (x - w / 2, x + w / 2, z, z + t, 0), (x - w / 2, x + w / 2, z, z + t, f), col, seed, course=0.47, block=0.85, top=AshL); window(b, x, f + 0.02, z + 0.12, w - 0.1, h, seed, 0.12)
        else: door(b, x, 0.02, z + 0.06, w, h, seed, 0.2, steps=True)

def small_home(b, light=True, w=9.0, d=7.5):
    """Six tiles by five, for the carving's last step: one hall with a hearth, a bed in the corner, a bench to work at."""
    hw = w / 2; R = [(-hw + 0.3, hw - 0.3, 0.6, d - 0.3)]; room_walls(b, R, HT, hexc('#a5968a'), 3); flags(b, R[0][0], R[0][1], R[0][2], R[0][3], 0, 0.75, hexc('#8b7d72'), 5)
    front_wall(b, -hw + 0.3, hw - 0.3, 0.15, 0.5, [(0, 1.3, 0, 2.2, 'd'), (-2.7, 1.15, 0.9, 1.3, 'w'), (2.7, 1.15, 0.9, 1.3, 'w')], HT, 9); [corner(b, x, z) for x in R[0][:2] for z in R[0][2:]]
    P_ = lambda f, x, z, yaw=0, *a, **k: (b.push((x, 0, z), yaw=yaw), f(b, *a, **k), b.pop()); P_(hearth, 0.2, d - 0.75); P_(rug, 0.2, 4.0, 0, 3.0, 2.2); P_(table, 0.2, 3.9, 0, 2.0, 1.0); P_(feast, 0.2, 3.9, 0, 1.9); P_(chair, -0.4, 5.0, 0); P_(chair, 1.0, 5.0, 0, Teal_); P_(bench, 0.2, 2.9)
    P_(bigbed, -2.95, 5.9, 0, Teal_, Cream, 1.8); P_(chest, -3.8, 3.7, -90); P_(shelf, 3.95, 5.6, 90, 1.5, 3, 'crocks'); P_(kegs, 3.2, 2.2, 90, 2); P_(crystal_lamp, -1.55, 6.5); P_(rack, -3.98, 2.3, -90)

def scene_home():
    """Ten tiles by six and a half: a hall between a smithy, a brewery, a kitchen and a bedroom."""
    global MAT
    MAT = new_toon(0, (0, 0, 0)); R = [(-3.3, 3.3, 0.7, 9.0), (-8.1, -4.05, 0.7, 4.65), (-8.1, -4.05, 5.4, 9.0), (4.05, 8.1, 0.7, 4.35), (4.05, 8.1, 5.1, 9.0)]; Q = [(-4.05, -3.3, 1.9, 3.3), (-4.05, -3.3, 6.4, 7.8), (3.3, 4.05, 1.9, 3.3), (3.3, 4.05, 6.3, 7.7)]; A_ = R + Q
    b = FB(); rock_top(b, -16, 16, 0.75, 17, A_, HT, 3); room_walls(b, A_, HT, hexc('#a5968a'), 3); [ground(b, lambda x, z: HT, *sorted((s * 8.1, s * 16)), 0.1, 0.8, 0.3, mix(RKD, RK, 0.5)) for s in (-1, 1)]; put('shell', b)
    b = FB(); flags(b, -3.3, 3.3, 0.7, 9.0, 0, 0.95, hexc('#8b7d72'), 5); [flags(b, *r, 0, s, c, 8 + i) for i, (r, s, c) in enumerate(((R[1], 0.6, hexc('#6f6763')), (R[2], 0.6, hexc('#7d726a')), (R[3], 0.5, hexc('#97877a'))))]; [flags(b, *q, 0, 0.5, AshL, 30) for q in Q]
    for i in range(14): b.box((4.05 + 0.29 * i + 0.14, 0.035, 7.05), (0.275, 0.07, 3.9), shade(Wood, (hv(i, 4) - 0.5) * 0.25))
    for x, z, w in ((-3.68, 2.6, 1.4), (-3.68, 7.1, 1.4), (3.68, 2.6, 1.4), (3.68, 7.0, 1.4)): jambs(b, x, z, w)
    for r in R: [corner(b, x, z, s=1.0 if r is R[0] else 0.75) for x in r[:2] for z in r[2:]]
    put('floors', b); b = FB(); front_wall(b, -8.1, 8.1, 0.2, 0.55, [(0, 1.9, 0, 2.35, 'd'), (-2.3, 1.1, 0.9, 1.3, 'w'), (2.3, 1.1, 0.9, 1.3, 'w'), (-6.1, 1.6, 0.8, 1.45, 'w'), (6.1, 1.6, 0.8, 1.45, 'w')], HT, 9)
    for s in (-1, 1):
        rough(b, s * 12.05 - 3.95, s * 12.05 + 3.95, 0, HT, 5 + s, 0.8, 0.55, None, 0.4); bracket(b, s * 1.45, 1.5, 0.15); pot(b, s * 3.6, 0, -0.7, 3 + s, 0.9)
        for x in (3.62, 8.0): pilaster(b, s * x, 0, 0.25, 0.6, HT + 0.05, 4 + s)
    flags(b, -16, 16, -9, 0.2, 0, 1.1, hexc('#756a63'), 9); put('front', b)
    b = FB(); P_ = lambda f, x, z, yaw=0, *a, **k: (b.push((x, 0, z), yaw=yaw), f(b, *a, **k), b.pop())
    P_(hearth, 0, 8.55); P_(rug, 0, 4.7, 0, 4.4, 4.2); P_(table, 0, 4.6, 90, 3.0, 1.2); P_(feast, 0, 4.6, 90, 3.0); P_(bench, -1.05, 4.6, 90, 2.6); P_(bench, 1.05, 4.6, 90, 2.6); P_(chair, 0, 6.65, 0); P_(chair, -2.35, 7.3, -140, Teal_); P_(chair, 2.35, 7.3, 140, Teal_); P_(shelf, -3.1, 4.7, -90, 1.6, 2, 'books'); P_(rack, 3.12, 4.75, 90); P_(crystal_lamp, -2.75, 1.35); P_(crystal_lamp, 2.75, 1.35)
    P_(forge, -6.5, 4.0); P_(anvil, -6.2, 2.35, 15); P_(shelf, -7.9, 2.2, -90, 1.5, 7, 'ingots'); P_(lambda q: bucket(q, V(0, 0, 0), 0.28, 0.42), -4.75, 4.1); P_(cart, -4.9, 1.45, 90)
    P_(kegs, -6.2, 8.35, 0, 3); P_(barrel, -4.6, 6.0) if False else P_(barrel, -7.6, 6.0); P_(table, -5.6, 6.2, 0, 1.6, 0.8); P_(feast, -5.6, 6.2, 0, 1.5); P_(stool, -6.0, 5.85) if False else None; P_(barrel, -7.55, 6.95)
    P_(stove, 5.3, 3.8); P_(hams, 7.1, 3.9); P_(table, 6.4, 2.3, 0, 1.8, 0.9); P_(feast, 6.4, 2.3, 0, 1.7, 3); P_(shelf, 7.88, 2.4, 90, 1.5, 5, 'crocks'); P_(stool, 5.9, 1.45); P_(stool, 6.9, 1.45); P_(lambda q: sack(q, V(0, 0, 0), 0.5, Cream), 7.5, 4.0)
    P_(bigbed, 6.1, 7.85, 0, Teal_, Ochre); P_(rug, 6.1, 5.95, 0, 2.4, 1.1, Plum, Gold); P_(chest, 4.45, 8.2, -90, 0.95); P_(shelf, 7.88, 6.0, 90, 1.2, 9, 'books'); P_(crystal_lamp, 7.65, 8.6); P_(chair, 4.6, 5.5, -150, Plum)
    put('furniture', b)
    if VS == ['hall']:                       # seen from inside: the rock over it, cut in ribs from pillar to pillar, a ring of candles
        q = FB(); H1_ = 3.35; q.quad(V(-8.2, H1_ + 0.02, 0.6), V(8.2, H1_ + 0.02, 0.6), V(8.2, H1_ + 0.02, 9.1), V(-8.2, H1_ + 0.02, 9.1), hexc('#6b605b')); [q.quad(V(s * 3.3, HT, 0.7), V(s * 3.3, HT, 9.0), V(s * 2.5, H1_, 9.0), V(s * 2.5, H1_, 0.7), hexc('#8d8078')) for s in (-1, 1)]; [q.quad(V(-3.3, HT, z), V(3.3, HT, z), V(3.3, H1_, z), V(-3.3, H1_, z), hexc('#8d8078')) for z in (0.7, 9.0)]
        [q.quad(V(s * 3.28, HT + 0.02, 0.3), V(s * 8.4, HT + 0.02, 0.3), V(s * 8.4, HT + 0.02, 9.3), V(s * 3.28, HT + 0.02, 9.3), hexc('#6b605b')) for s in (-1, 1)]; [lamp(x, 2.35, z, e, '#ffc684', 0.5) for x, z, e in ((0, 4.55, 170), (0, 1.6, 120), (-2.4, 3.6, 45), (2.4, 3.0, 45), (0, 6.6, 70))]; lamp(1.2, 1.9, 1.2, 60, '#b8ccff', 0.8)
        for z in (0.95, 3.1, 6.0, 8.6):
            q.box((0, H1_ - 0.1, z), (5.4, 0.26, 0.42), Ash); [q.beam((s * 2.5, H1_ - 0.08, z), (s * 3.32, HT - 0.12, z), 0.42, 0.26, Ash) for s in (-1, 1)]; [q.box((s * 2.55, H1_ - 0.12, z), (0.3, 0.3, 0.5), Bronze) for s in (-1, 1)]
        for x in (-1.2, 1.2): q.box((x, H1_ - 0.07, 4.8), (0.26, 0.18, 8.2), AshL)
        chandelier(q, 0, 2.42, 4.55, 0.62, 0.95, 1, 8); put('ceiling', q); folk('miner', (-1.6, 0, 5.5), -90, **AM); folk('warden', (1.7, 0, 5.2), 80, **A0)
    folk('smith', (-6.95, 0, 1.75), 215, **AH); folk('brewer', (-5.5, 0, 7.1) if VS != ['hall'] else (0.55, 0, 7.5), 170 if VS != ['hall'] else -10, **AM); folk('baker', (6.4, 0, 3.15), 0, **A0); folk('elder', (-2.2, 0, 2.6) if VS != ['hall'] else (-2.35, 0, 6.35), 150 if VS != ['hall'] else -50, **A0); folk('miner', (1.7, 0, -1.7), 25, **AW)
    world('#6a7084', 0.62); area((-7, 12, -8), (0, 0, 4), '#ffe2bd', 1500, 5); area((10, 13, 2), (0, 0, 5), '#a9c6ff', 800, 6)
    for x, y, z, e in ((0, 1.0, 7.8, 110), (0, 2.3, 4.6, 60), (-6.4, 1.6, 3.4, 95), (-5.6, 1.5, 6.2, 40), (5.3, 1.4, 3.0, 40), (6.4, 1.6, 2.2, 30), (-1.45, 1.6, -0.6, 22), (1.45, 1.6, -0.6, 22)): lamp(x, y, z, e)
    lamp(7.4, 1.5, 8.2, 28, '#7fe8e0'); lamp(-2.7, 1.5, 1.4, 14, '#7fe8e0'); lamp(2.7, 1.5, 1.4, 14, '#7fe8e0')
    shoot({'home': ((0, 0.2, 4.0), (0, 18.4, -7.6), 34), 'hall': ((0.25, 1.2, 8.4), (1.9, 1.85, 0.95), 21)}, 0.0)

def scene_carve():
    """Three plots side by side in a street's face: marked out, being hewn, lived in."""
    global MAT
    MAT = new_toon(0, (0, 0, 0)); X_ = (10.9, 0.0, -10.9); w, d = 9.0, 7.5; hw = w / 2        # (+x is on the viewer's left)
    raw = [(-hw, hw, 0.0, d)]; rm = [(X_[1] - hw, X_[1] + hw, 0.0, d), (X_[2] - hw + 0.3, X_[2] + hw - 0.3, 0.6, d - 0.3)]
    b = FB(); rock_top(b, -23, 23, 0.2, 17, [rm[0], (rm[1][0], rm[1][1], 0.2, rm[1][3])], HT, 3); flags(b, -23, 23, -11, 0.6, 0, 1.1, hexc('#756a63'), 9); put('rock', b)
    b = FB(); rough(b, X_[1] + hw, 23, 0, HT, 21, 0.85, 0.5, None, 0.45); rough(b, X_[2] + hw - 0.3, X_[1] - hw, 0, HT, 22, 0.75, 0.5, None, 0.35); rough(b, -23, X_[2] - hw + 0.3, 0, HT, 23, 0.75, 0.5, None, 0.35); put('face', b)
    # 1: marked. The tiles glow on the rock where it will be cut, down its face too
    b = FB(); x0 = X_[0]
    for i in range(7): x = x0 - hw + 1.5 * i; t = 0.07 if i in (0, 6) else 0.03; b.box((x, HT + 0.03, d / 2), (t, 0.03, d), Mark); b.box((x, HT / 2, -0.52), (t, HT, 0.04), Mark) if i in (0, 6) else None
    for j in range(6): t = 0.07 if j in (0, 5) else 0.03; b.box((x0, HT + 0.03, 1.5 * j), (w, 0.03, t), Mark)
    b.box((x0, HT, -0.52), (w, 0.07, 0.04), Mark); b.box((x0, 0.06, -0.52), (w, 0.07, 0.04), Mark)
    with b.push((x0, 0, 0)): survey(b, -hw, hw, -1.3, 6)
    put('marks', b)
    # 2: hewn. Raw walls, an uneven floor, props, rubble, rails out to the street, a scaffold
    b = FB(); room_walls(b, [rm[0]], HT, RK, 40, False); ground(b, lambda x, z: 0.02 + 0.13 * noise(x / 0.8, 0, z / 0.8, 8), -hw - 0.7, hw + 0.7, 0, d + 0.7, 0.36, lambda i, j: shade(mix(RK, RKD, hv(i, j) * 0.6), 0.06))
    for x, z, r, h, s in ((3.2, 6.2, 1.1, 0.8, 1), (-3.5, 6.6, 0.9, 0.6, 2), (3.7, 2.0, 0.7, 0.4, 3), (-3.4, 0.6, 0.6, 0.3, 4)): rubble(b, x, z, r, h, s, 26)
    rails(b, (0.3, 0.06, 5.0), (0.3, 0.06, -4.6)); b.push((0.3, 0.1, 1.6)); cart(b, True, 3); b.pop()
    for x in (-2.2, 2.4): 
        for z in (2.4, 5.0): b.cyl((x, 0, z), (x, HT, z), 0.13, 0.12, Wood, 9); b.lathe((x, HT - 0.42, z), [(0.13, 0), (0.17, 0.02), (0.17, 0.1), (0.13, 0.12)], Iron, 10)
        b.beam((x, HT - 0.12, 1.6), (x, HT - 0.12, 5.8), 0.26, 0.24, WoodL)
    for x in (-3.9, -2.75): [b.cyl((x, 0, z), (x, 2.3, z), 0.05, 0.05, WoodL, 7) for z in (3.4, 5.2)]
    for k in range(4): b.box((-3.9 + 0.29 * k + 0.14, 1.42, 4.3), (0.26, 0.05, 2.1), shade(WoodL, 0.1 * (k % 2)))
    for x in (-3.9, 3.9): b.cyl((x, 0, 0.35), (x, HT, 0.35), 0.17, 0.15, Wood, 9)
    b.beam((-4.3, HT - 0.1, 0.35), (4.3, HT - 0.1, 0.35), 0.3, 0.3, WoodL)
    b.beam((-2.75, 0, 3.0), (-2.75, 1.42, 3.4), 0.06, 0.06, Wood); [bracket_ for bracket_ in ()]; crystal(b, (4.1, 1.3, 4.1), 0.7, 0.13, 6); crystal(b, (-1.6, 0.1, 7.1), 0.8, 0.15, 9); lantern(b, 2.4, 1.75, 2.15, 1.1, 0.5); lantern(b, -2.2, 1.75, 4.75, 1.1, 0.5); put('hewn', b)
    b = FB(); b.push((X_[1] + 0, 0, 0)); survey(b, 3.0, 4.4, -1.4, 1) if False else None; b.pop(); b.push((-2.9, 0, -1.7), yaw=35); crate(b, (0, 0, 0), 0.9, 0.7, 0.6, WoodL); b.pop(); put('crates', b)
    # 3: lived in
    b = FB(); b.push((X_[2], 0, 0)); small_home(b); [bracket(b, s * 1.05, 1.45, 0.1) for s in (-1, 1)]; [pot(b, s * 3.9, 0, -0.75, 5 + s, 0.8) for s in (-1, 1)]; b.pop(); put('home', b)
    folk('miner', (2.9, 0.1, 4.6), 200, **AP); folk('warden', (-0.95, 0.08, 1.9), -60, **A0); folk('smith', (X_[0] - 1.6, 0, -2.6), 165, **A0); folk('brewer', (X_[0] + 0.1, 0, -2.9), 190, **A0); folk('baker', (X_[2] - 1.5, 0, -2.2), 30, **AW); folk('elder', (X_[2] + 1.9, 0.0, 4.4), -60, **A0)
    world('#6a7084', 0.62); area((-12, 15, -12), (-3, 0, 3), '#ffe2bd', 2600, 7); area((16, 15, -4), (4, 0, 4), '#a9c6ff', 1700, 7)
    for x, y, z, e, c in ((2.4, 1.7, 1.8, 45, '#ffb05c'), (-2.2, 1.7, 4.4, 45, '#ffb05c'), (4.0, 1.7, 3.8, 18, '#7fe8e0'), (-1.6, 0.9, 6.7, 14, '#7fe8e0'), (X_[2] + 0.2, 0.9, 5.9, 70, '#ffb05c'), (X_[2], 2.0, 3.6, 45, '#ffb05c'), (X_[2] - 1.5, 1.4, 6.0, 16, '#7fe8e0'), (X_[2] - 1.05, 1.5, -0.7, 16, '#ffb05c'), (X_[2] + 1.05, 1.5, -0.7, 16, '#ffb05c'), (X_[0], 3.5, 3.5, 60, '#5fe0ff')): lamp(x, y, z, e, c)
    shoot({'carve': ((0, 0.0, 2.75), (0, 24.5, -16.5), 32.5)}, 0.0)

if VS[0] in ('home', 'hall'): scene_home()
elif VS[0] == 'carve': scene_carve()
else: exec(open(S + 'dwarfhalls_city.py').read())
