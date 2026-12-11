# The doctor's practice's furniture (game metres, y up, front -Z; wall props keep their back at z = Back1 = 0.61 of a
# one-tile deep prop, 1.36 of a two-tile deep one). Ports to PropMeshes.Practice.cs: the sickbed, the medicine cabinet,
# the apothecary bench and the folding screen.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/practice.py').read()). It builds its own scene ("Practice").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

T = 1.5; Back1 = T * 0.5 - 0.14
Brass = hexc('#d9a441'); Paper = hexc('#f6ecd2'); Linen = hexc('#f4efe2'); Sage = hexc('#8fb98a'); Herb = hexc('#6f9a4a'); Lavender = hexc('#9d86c9')
Glass = [hexc(h) for h in ('#4f9a6a', '#8a5a3a', '#5a7fbf', '#b5643c', '#7d5bc9')]
Terracotta = hexc('#c96f45')

def bottle(b, p, c, s=1.0):
    p = Vector(p)
    b.lathe(p, [(0.0, 0.0), (0.05 * s, 0.0), (0.055 * s, 0.02 * s), (0.055 * s, 0.12 * s), (0.03 * s, 0.17 * s), (0.02 * s, 0.2 * s), (0.0, 0.2 * s)], c, 10)
    b.cyl(p + V(0, 0.19 * s, 0), p + V(0, 0.23 * s, 0), 0.023 * s, 0.021 * s, P.WoodLight, 8)
    b.cyl(p + V(0, 0.06 * s, 0), p + V(0, 0.11 * s, 0), 0.057 * s, 0.057 * s, Paper, 10, False, False)        # the label

def jar(b, p, c, h=0.16, r=0.06):
    p = Vector(p)
    b.cyl(p, p + V(0, h, 0), r, r, c, 10)
    b.cyl(p + V(0, h, 0), p + V(0, h + 0.03, 0), r * 0.8, r * 0.8, P.WoodDark, 10)
    b.cyl(p + V(0, h * 0.35, 0), p + V(0, h * 0.65, 0), r + 0.003, r + 0.003, Paper, 10, False, False)

def bundle(b, p, c, ln=0.3):
    """A bunch of herbs hung head down from p: a tie, the stems, the leafy heads."""
    p = Vector(p)
    b.cyl(p, p + V(0, -0.06, 0), 0.006, 0.006, P.Rope, 4)
    b.cyl(p + V(0, -0.06, 0), p + V(0, -0.1, 0), 0.025, 0.03, P.Rope, 6)
    b.cyl(p + V(0, -0.1, 0), p + V(0, -0.14, 0), 0.03, 0.04, dark(c, 0.25), 6, False, False)
    b.ellipsoid(p + V(0, -0.14 - ln * 0.45, 0), (0.045, ln * 0.45, 0.04), c, 5, 8)
    for sx in (-1, 1):       # leafy sprigs splaying out of the bunch
        b.ellipsoid(p + V(sx * 0.035, -0.12 - ln * 0.4, 0), (0.035, ln * 0.38, 0.03), shade(c, 0.1 * sx), 4, 7)

def sickbed(b, wood=P.WoodLight, blanket=Sage):
    # a plain high cot: four posts, rails, a thin mattress with a white sheet, a pillow, a folded blanket at the foot and
    # a slate hung on the footboard
    back, front = T - 0.14, -T + 0.18
    zc = (back + front) / 2; ln = back - front; w = 0.95
    for sx in (-1, 1):
        for z, h in ((back - 0.05, 1.0), (front + 0.05, 0.75)):
            b.round_box((sx * w / 2, h / 2, z), (0.13, h, 0.13), 0.045, P.Wood, 2)
            b.sphere((sx * w / 2, h + 0.04, z), 0.085, P.WoodDark, 5, 8)
        b.round_box((sx * w / 2, 0.4, zc), (0.1, 0.14, ln - 0.08), 0.04, P.Wood, 2)                  # side rail
        b.round_box((sx * w / 2, 0.12, zc), (0.07, 0.07, ln - 0.08), 0.025, dark(P.Wood, 0.1), 1)      # stretcher
    b.round_box((0, 0.78, back - 0.05), (w, 0.34, 0.08), 0.035, wood, 2)                               # headboard
    b.round_box((0, 0.58, front + 0.05), (w, 0.26, 0.08), 0.035, wood, 2)                              # footboard
    b.round_box((0, 0.49, zc), (w - 0.1, 0.1, ln - 0.14), 0.05, hexc('#e6dcc4'), 2)                   # mattress
    b.round_box((0, 0.55, zc - 0.05), (w - 0.06, 0.04, ln - 0.3), 0.02, Linen, 2)                     # the sheet
    b.round_box((0, 0.62, back - 0.34), (w - 0.28, 0.13, 0.36), 0.06, P.White, 3)                     # pillow
    b.round_box((0, 0.6, front + 0.42), (w - 0.04, 0.08, 0.5), 0.035, blanket, 2)                     # the folded blanket
    b.round_box((0, 0.61, front + 0.3), (w - 0.02, 0.03, 0.08), 0.012, light(blanket, 0.35), 1)
    # the patient's slate on the footboard
    with b.push((0.18, 0.6, front - 0.01), axis=(1, 0, 0), deg=8):
        b.round_box((0, 0, 0), (0.24, 0.3, 0.02), 0.01, P.Wood, 1)
        b.box((0, -0.01, -0.012), (0.19, 0.22, 0.004), Paper)
        for k in range(4): b.box((0, 0.06 - k * 0.045, -0.015), (0.13, 0.012, 0.003), dark(Paper, 0.5))
    b.cyl((0.18, 0.77, front + 0.03), (0.18, 0.72, front - 0.01), 0.005, 0.005, P.Rope, 4)

def medicine_cabinet(b, wood=P.Wood, seed=3):
    # a tall apothecary's cabinet: a base of little drawers with brass pulls and labels, a work top, open shelves above
    # with bottles and jars, a crown on top
    rnd = random.Random(seed)
    w, d = 1.25, 0.5; zc = Back1 - d / 2; fz = zc - d / 2
    b.round_box((0, 0.06, zc), (w + 0.04, 0.12, d + 0.04), 0.03, P.WoodDark, 2)
    b.round_box((0, 0.5, zc), (w, 0.78, d), 0.04, wood, 2)
    for r in range(4):
        for c in range(3):
            x = (c - 1) * 0.38; y = 0.21 + r * 0.185
            b.round_box((x, y, fz), (0.35, 0.16, 0.03), 0.015, light(wood, 0.12), 1)
            b.box((x, y + 0.035, fz - 0.016), (0.12, 0.04, 0.004), Paper)
            b.sphere((x, y - 0.025, fz - 0.025), 0.022, Brass, 4, 8)
    b.round_box((0, 0.92, zc - 0.02), (w + 0.1, 0.06, d + 0.06), 0.025, P.WoodLight, 2)              # work top
    # the hutch: back board, sides, shelves, crown
    hd = 0.3; hz = Back1 - hd / 2
    b.box((0, 1.42, Back1 - 0.02), (w - 0.06, 0.98, 0.04), dark(wood, 0.28))
    for sx in (-1, 1): b.round_box((sx * (w / 2 - 0.035), 1.42, hz), (0.07, 0.98, hd), 0.02, wood, 2)
    for y in (1.3, 1.62): b.round_box((0, y, hz), (w - 0.08, 0.04, hd), 0.012, wood, 1)
    b.round_box((0, 1.94, hz - 0.02), (w + 0.12, 0.08, hd + 0.08), 0.03, P.WoodDark, 2)
    b.ellipsoid((0, 1.98, Back1 - 0.06), (0.32, 0.12, 0.04), P.WoodDark, 4, 14, 0.0)
    # what stands on the shelves and the top
    for y in (0.95, 1.32, 1.64):
        x = -w / 2 + 0.14
        while x < w / 2 - 0.12:
            k = rnd.random()
            if k < 0.5: bottle(b, (x, y, hz - 0.02), Glass[rnd.randrange(len(Glass))], rnd.uniform(0.85, 1.15)); x += 0.13
            elif k < 0.85: jar(b, (x + 0.02, y, hz - 0.02), light(Glass[rnd.randrange(len(Glass))], 0.25), rnd.uniform(0.12, 0.2), 0.065); x += 0.17
            else: x += 0.1
    # a mortar on the top, in front
    mortar(b, (0.35, 0.95, fz + 0.1), 0.8)

def mortar(b, p, s=1.0):
    p = Vector(p)
    b.lathe(p, [(0.0, 0.0), (0.06 * s, 0.0), (0.075 * s, 0.02 * s), (0.09 * s, 0.07 * s), (0.095 * s, 0.1 * s), (0.08 * s, 0.1 * s), (0.07 * s, 0.06 * s), (0.0, 0.05 * s)], P.Stone, 12)
    b.capsule(p + V(0.0, 0.06 * s, 0.0), p + V(0.05 * s, 0.2 * s, -0.03 * s), 0.018 * s, light(P.Stone, 0.15), 8)

def scales(b, p):
    p = Vector(p)
    b.cyl(p, p + V(0, 0.025, 0), 0.08, 0.07, Brass, 10)
    b.cyl(p, p + V(0, 0.28, 0), 0.015, 0.015, Brass, 6)
    b.beam(p + V(-0.17, 0.27, 0), p + V(0.17, 0.27, 0), 0.02, 0.02, Brass)
    for sx in (-1, 1):
        b.cyl(p + V(sx * 0.16, 0.27, 0), p + V(sx * 0.16, 0.14, 0), 0.004, 0.004, Brass, 4, False, False)
        b.cyl(p + V(sx * 0.16, 0.11, 0), p + V(sx * 0.16, 0.14, 0), 0.04, 0.075, Brass, 10)

def apothecary_bench(b, wood=P.Wood, seed=4):
    # a stout table against the wall, a rack behind it with herbs hung up to dry, and on the top: a mortar, scales,
    # bottles, an open herbal, a basket of picked leaves
    rnd = random.Random(seed)
    d = 0.75; zc = Back1 - d / 2
    b.round_box((0, 0.86, zc), (2.5, 0.1, d), 0.04, P.WoodLight, 2)
    for sx in (-1, 1):
        for sz in (-1, 1): b.round_box((sx * 1.1, 0.41, zc + sz * 0.28), (0.13, 0.82, 0.13), 0.04, wood, 2)
    b.round_box((0, 0.17, zc), (2.24, 0.05, 0.62), 0.02, wood, 1)
    for i, x in enumerate((-0.75, -0.25, 0.3, 0.8)):                                                   # pots under the table
        b.cyl((x, 0.2, zc), (x, 0.38, zc), 0.1, 0.12, light(Terracotta, i * 0.04), 10)
        b.cyl((x, 0.38, zc), (x, 0.42, zc), 0.13, 0.13, light(Terracotta, 0.1), 10)
    # the rack: two posts, a rail, bunches of herbs
    rz = Back1 - 0.06
    for sx in (-1, 1): b.round_box((sx * 1.15, 1.35, rz), (0.08, 0.9, 0.08), 0.025, wood, 2)
    b.cyl((-1.2, 1.72, rz), (1.2, 1.72, rz), 0.03, 0.03, P.WoodDark, 8)
    for i in range(9):
        x = -1.0 + i * 0.25
        bundle(b, (x, 1.72, rz), [Herb, light(Herb, 0.15), Lavender, dark(Herb, 0.1), hexc('#c9b04a')][rnd.randrange(5)], rnd.uniform(0.2, 0.32))
    y = 0.91
    mortar(b, (-0.85, y, zc - 0.1))
    scales(b, (-0.35, y, zc + 0.1))
    for i in range(3): bottle(b, (0.1 + i * 0.13, y, zc + 0.18 - (i % 2) * 0.08), Glass[rnd.randrange(len(Glass))])
    # the open herbal
    with b.push((0.62, y, zc - 0.12), yaw=-10):
        for sx in (-1, 1):
            b.round_box((sx * 0.12, 0.012, 0), (0.24, 0.024, 0.32), 0.008, hexc('#3f6b4a'), 1)
            b.box((sx * 0.11, 0.026, 0), (0.21, 0.006, 0.29), Paper)
        b.ellipsoid((-0.11, 0.03, 0.02), (0.06, 0.004, 0.09), Herb, 3, 8)                           # a leaf drawn on the page
        for k in range(5): b.box((0.11, 0.03, -0.1 + k * 0.05), (0.15, 0.002, 0.012), dark(Paper, 0.45))
    # a basket of picked leaves
    b.lathe((1.0, y, zc + 0.12), [(0.0, 0.0), (0.13, 0.0), (0.16, 0.12), (0.15, 0.13), (0.0, 0.1)], hexc('#c8a066'), 12)
    for k in range(6):
        a = k / 6 * math.tau
        b.ellipsoid((1.0 + math.cos(a) * 0.07, y + 0.13, zc + 0.12 + math.sin(a) * 0.07), (0.05, 0.02, 0.035), light(Herb, rnd.uniform(-0.1, 0.15)), 3, 6)

def folding_screen(b, cloth=Linen, wood=P.Wood):
    # three cloth panels in wooden frames, zig-zag, each with a little embroidered sprig
    pw, ph = 0.46, 1.6
    angles = (30, -30, 30)
    xs = []
    x = -0.6
    for i, a in enumerate(angles):
        ra = math.radians(a)
        x0, z0 = x, (0.12 if i % 2 == 0 else -0.12)
        cx = x0 + math.cos(ra) * pw / 2
        with b.push((cx, 0, 0), yaw=a):
            for sx in (-1, 1):
                b.round_box((sx * (pw / 2 - 0.02), ph / 2 + 0.06, 0), (0.05, ph + 0.12, 0.05), 0.02, wood, 2)
                b.sphere((sx * (pw / 2 - 0.02), ph + 0.14, 0), 0.035, P.WoodDark, 4, 6)
                b.round_box((sx * (pw / 2 - 0.02), 0.02, 0), (0.08, 0.04, 0.14), 0.015, P.WoodDark, 1)
            for y in (0.2, ph + 0.05): b.round_box((0, y, 0), (pw - 0.04, 0.05, 0.04), 0.015, wood, 1)
            b.box((0, (0.2 + ph + 0.05) / 2, 0), (pw - 0.08, ph - 0.2, 0.012), cloth)
            # the sprig
            for sz in (-1, 1):
                zz = sz * 0.008
                b.beam((0, 0.85, zz), (0, 1.15, zz), 0.012, 0.004, Herb)
                for k in range(3):
                    for s2 in (-1, 1): b.ellipsoid((s2 * 0.035, 0.92 + k * 0.08, zz), (0.03, 0.015, 0.004), light(Herb, 0.1), 3, 6)
        x += math.cos(ra) * pw

def room(b):
    b.box((0, -0.05, 0), (12, 0.1, 6), P.WoodLight)
    b.box((0, 1.4, 0.75 + 0.12), (12, 2.8, 0.24), hexc('#d9e8c4'))

def figure(b, x, z, y=0.0):
    b.capsule((x, y + 0.3, z), (x, y + 0.95, z), 0.24, hexc('#7fb6e0'), 10)
    b.sphere((x, y + 1.2, z), 0.25, hexc('#f2c9a0'), 8, 12)

def build():
    sc = sketch_scene('Practice', (8, 6, 6))
    b = FB(); room(b); b.build('p_room', 0, 0, sc)
    b = FB(); sickbed(b); b.build('sickbed', -4.0, -0.75, sc)
    b = FB(); medicine_cabinet(b); b.build('medicine_cabinet', -2.2, 0, sc)
    b = FB(); apothecary_bench(b); b.build('apothecary_bench', 0.6, 0, sc)
    b = FB(); folding_screen(b); b.build('folding_screen', 3.2, -0.5, sc)
    b = FB(); figure(b, 0, 0); b.build('doctor', 4.6, -0.5, sc)

build()
