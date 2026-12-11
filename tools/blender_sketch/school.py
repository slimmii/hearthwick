# The classroom's furniture (game metres, y up, front -Z; wall props keep their back at z = Back1 = 0.61 of a one-tile
# deep prop). Ports to PropMeshes.School.cs: the chalkboard, the pupils' desk with its bench, the teacher's
# desk, the globe and the lectern.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/school.py').read()). It builds its own scene ("School"), with a
# floor, a wall behind the wall pieces and a figure for scale.
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

T = 1.5; Back1 = T * 0.5 - 0.14
Slate = hexc('#34493f'); Chalk = hexc('#eef0e6'); Brass = hexc('#d9a441'); Ocean = hexc('#4a8fc9'); Land = hexc('#8dbf4f'); Sand = hexc('#e3c07a')
Paper = hexc('#f6ecd2')
Books = [hexc(h) for h in ('#d9553f', '#e98a3a', '#3f9a6a', '#3fa7b8', '#4f6bd8', '#7d5bc9', '#8a3b3b')]

def toward(d):
    """A rotation taking local +y to the direction d."""
    d = Vector(d).normalized(); up = Vector((0, 1, 0)); ax = up.cross(d)
    if ax.length < 1e-6: return Matrix.Identity(4) if d.y > 0 else Matrix.Rotation(math.pi, 4, 'X')
    return Matrix.Rotation(math.acos(max(-1, min(1, up.dot(d)))), 4, ax.normalized())

def push_m(b, m): b.stack.append(b.xf @ m); return b

def stroke(b, pts, y0, z, w=0.028, col=Chalk):
    """Chalk on the board: a line through points (x, y) in the board's plane at depth z, x as the reader sees it (who
    faces +z: the prop's -x is their right)."""
    for i in range(len(pts) - 1):
        (x0, ya), (x1, yb) = pts[i], pts[i + 1]
        x0, x1 = -x0, -x1
        ln = math.hypot(x1 - x0, yb - ya)
        # a flat strip in the board's plane, turned about z to run from one point to the next
        with b.push(((x0 + x1) / 2, y0 + (ya + yb) / 2, z), axis=(0, 0, 1), deg=math.degrees(math.atan2(yb - ya, x1 - x0))):
            b.box((0, 0, 0), (ln + w * 0.8, w, 0.006), col)

def chalkboard(b, wood=P.Wood):
    # a slate board in a thick frame between two posts that stand on feet; a tray for the chalk along its foot
    bw, bh, by = 2.5, 1.15, 0.88          # the slate's width, height and lower edge
    zc = Back1 - 0.08
    for sx in (-1, 1):
        b.round_box((sx * 1.36, 1.03, zc), (0.13, 2.06, 0.13), 0.04, wood, 2)                        # post
        b.round_box((sx * 1.36, 0.05, zc - 0.12), (0.2, 0.1, 0.5), 0.04, P.WoodDark, 2)               # foot
        b.sphere((sx * 1.36, 2.1, zc), 0.08, P.WoodDark, 5, 8)                                       # knob
    b.round_box((0, by + bh / 2, zc), (bw + 0.12, bh + 0.12, 0.08), 0.035, light(wood, 0.08), 2)      # frame
    b.box((0, by + bh / 2, zc - 0.042), (bw - 0.04, bh - 0.04, 0.01), Slate)                         # the slate's face
    b.round_box((0, by + bh + 0.1, zc), (bw + 0.3, 0.09, 0.14), 0.035, P.WoodDark, 2)                # top rail
    # the tray, with chalk and a sponge
    b.round_box((0, by - 0.03, zc - 0.1), (bw + 0.1, 0.05, 0.2), 0.02, wood, 2)
    b.round_box((0, by + 0.0, zc - 0.19), (bw + 0.1, 0.05, 0.03), 0.012, wood, 1)
    for x, c in ((-0.7, Chalk), (-0.58, hexc('#f3a6b8')), (0.35, Chalk)):
        b.cyl((x, by + 0.015, zc - 0.11), (x + 0.1, by + 0.015, zc - 0.11), 0.014, 0.014, c, 6)
    b.round_box((0.85, by + 0.03, zc - 0.1), (0.2, 0.07, 0.1), 0.025, hexc('#e8c46a'), 2)
    b.round_box((0.85, by + 0.075, zc - 0.1), (0.2, 0.03, 0.1), 0.012, P.WoodDark, 1)
    # what is written on it: A B C, a sum, a little house in the sun
    f = zc - 0.048; y0 = by
    stroke(b, [(-1.08, 0.72), (-1.0, 0.98), (-0.92, 0.72)], y0, f); stroke(b, [(-1.04, 0.83), (-0.96, 0.83)], y0, f)          # A
    stroke(b, [(-0.82, 0.72), (-0.82, 0.98), (-0.72, 0.96), (-0.72, 0.87), (-0.82, 0.85), (-0.7, 0.82), (-0.7, 0.74), (-0.82, 0.72)], y0, f)   # B
    stroke(b, [(-0.48, 0.96), (-0.58, 0.98), (-0.62, 0.9), (-0.62, 0.8), (-0.58, 0.73), (-0.48, 0.72)], y0, f)              # C
    stroke(b, [(-1.06, 0.45), (-1.06, 0.6)], y0, f)                                                                   # 1
    stroke(b, [(-0.96, 0.52), (-0.86, 0.52)], y0, f); stroke(b, [(-0.91, 0.47), (-0.91, 0.57)], y0, f)                  # +
    stroke(b, [(-0.8, 0.57), (-0.76, 0.6), (-0.7, 0.58), (-0.7, 0.54), (-0.8, 0.45), (-0.69, 0.45)], y0, f)              # 2
    stroke(b, [(-0.62, 0.54), (-0.53, 0.54)], y0, f); stroke(b, [(-0.62, 0.5), (-0.53, 0.5)], y0, f)                    # =
    stroke(b, [(-0.46, 0.58), (-0.4, 0.6), (-0.35, 0.57), (-0.4, 0.53), (-0.35, 0.49), (-0.4, 0.45), (-0.46, 0.47)], y0, f)   # 3
    stroke(b, [(0.35, 0.2), (0.35, 0.5), (0.55, 0.68), (0.75, 0.5), (0.75, 0.2), (0.35, 0.2)], y0, f)                  # house
    stroke(b, [(0.5, 0.2), (0.5, 0.36), (0.6, 0.36), (0.6, 0.2)], y0, f)
    with b.push((-0.98, y0 + 0.86, f)):      # (the sun at the reader's top right)
        pts = [(math.cos(math.tau * i / 10) * 0.08, math.sin(math.tau * i / 10) * 0.08) for i in range(11)]
        stroke(b, pts, 0, 0)
        for i in range(8):
            a = math.tau * i / 8; stroke(b, [(math.cos(a) * 0.12, math.sin(a) * 0.12), (math.cos(a) * 0.18, math.sin(a) * 0.18)], 0, 0, 0.022)
    # a pointer leaning on the right post
    b.cyl((1.15, 0.0, zc - 0.2), (1.28, 1.05, zc - 0.08), 0.018, 0.01, light(P.WoodLight, 0.1), 6)

def school_desk(b, wood=P.Wood, seed=1):
    # two pupils' desk: a top sloping down to them on two end boards, a shelf for their things beneath, and the bench
    # behind it on runners that join it to the desk (they sit facing -Z, toward the board)
    rnd = random.Random(seed)
    w = 2.5
    zf, zb = -0.62, -0.1                                     # the top's far (front) and near edge
    yf, yb = 0.8, 0.72
    tilt = math.degrees(math.atan2(yf - yb, zb - zf))
    for sx in (-1, 1):
        with b.push((sx * (w / 2 - 0.06), 0, 0), yaw=90):
            # (yaw 90: the end boards in the y, z plane, their local x along -z)
            b.extrude([(0.62, 0.0), (0.3, 0.0), (0.1, 0.72), (0.66, 0.8)], 0.08, wood)            # the desk's end
            b.extrude([(-0.62, 0.0), (-0.24, 0.0), (-0.28, 0.42), (-0.58, 0.42)], 0.07, wood)      # the bench's end
        b.round_box((sx * (w / 2 - 0.06), 0.04, 0.0), (0.12, 0.08, 1.36), 0.03, P.WoodDark, 2)    # the runner
    # the top, the flat strip along its far edge with the ink wells, the shelf
    mid = ((zf + zb) / 2 + 0.04, (yf + yb) / 2)
    with b.push((0, mid[1], mid[0]), axis=(1, 0, 0), deg=-tilt):
        b.round_box((0, 0, 0), (w, 0.06, 0.48), 0.025, light(wood, 0.15), 2)
    b.round_box((0, yf + 0.01, zf - 0.04), (w, 0.06, 0.16), 0.025, light(wood, 0.1), 2)
    b.round_box((0, 0.5, -0.36), (w - 0.14, 0.04, 0.42), 0.015, dark(wood, 0.08), 1)
    b.round_box((0, 0.6, -0.57), (w - 0.14, 0.2, 0.03), 0.012, dark(wood, 0.12), 1)
    # the bench
    b.round_box((0, 0.44, 0.44), (w, 0.08, 0.32), 0.035, P.WoodLight, 2)
    b.round_box((0, 0.2, 0.44), (w - 0.14, 0.07, 0.06), 0.02, wood, 1)
    # each pupil's place: an ink well, a slate or a book, a pencil
    for i, x in enumerate((-0.6, 0.6)):
        b.cyl((x + 0.32, yf + 0.04, zf - 0.04), (x + 0.32, yf + 0.09, zf - 0.04), 0.035, 0.03, P.Ink, 8)
        with b.push((x, (yf + yb) / 2 + 0.035, (zf + zb) / 2 + 0.04), axis=(1, 0, 0), deg=-tilt):
            if rnd.random() < 0.5:
                with b.push((0, 0, 0), yaw=rnd.uniform(-12, 12)):
                    b.round_box((0, 0.01, 0), (0.36, 0.02, 0.26), 0.01, P.WoodLight, 1)
                    b.box((0, 0.021, 0), (0.3, 0.004, 0.2), Slate)
                    stroke(b, [(-0.08, 0.0), (-0.04, 0.05), (0.0, 0.0), (0.04, 0.05), (0.08, 0.0)], 0, 0, 0.012) if False else None
            else:
                with b.push((0, 0, 0), yaw=rnd.uniform(-15, 15)):
                    col = Books[rnd.randrange(len(Books))]
                    b.round_box((-0.12, 0.012, 0), (0.24, 0.024, 0.3), 0.008, col, 1); b.round_box((0.12, 0.012, 0), (0.24, 0.024, 0.3), 0.008, col, 1)
                    b.box((-0.11, 0.026, 0), (0.21, 0.006, 0.27), Paper); b.box((0.11, 0.026, 0), (0.21, 0.006, 0.27), Paper)
            b.cyl((0.24, 0.015, -0.12), (0.26, 0.015, 0.06), 0.01, 0.01, P.Gold, 6)
        # books on the shelf
        for k in range(rnd.randrange(1, 4)):
            b.box((x - 0.3 + k * 0.14, 0.56, -0.36), (0.1, 0.08 + 0.02 * k, 0.3), Books[rnd.randrange(len(Books))])

def teacher_desk(b, wood=P.Wood, seed=1):
    # the teacher's desk, a tile wide: a top on two pedestals of drawers, the knee hole between them, pushed to the front
    # (-z), where the teacher sits facing +z; the side the pupils see (+z) is panelled. On it the register, an ink well
    # and quill, books, the hand bell, an apple, a ruler
    rnd = random.Random(seed)
    w, d, top = 1.4, 0.8, 0.8
    zc = -0.32                                   # the desk's middle (its front edge at zc - d / 2)
    zf, zb = zc - d / 2, zc + d / 2
    pw = 0.36                                    # a pedestal's width
    for sx in (-1, 1):
        x = sx * (w / 2 - pw / 2 - 0.03)
        b.round_box((x, 0.04, zc), (pw + 0.04, 0.08, d - 0.02), 0.02, P.WoodDark, 1)              # plinth
        b.round_box((x, 0.41, zc), (pw, 0.68, d - 0.06), 0.025, wood, 2)                          # the carcass
        for k in range(3):                                                                        # its drawers
            y = 0.2 + k * 0.21
            b.round_box((x, y, zf + 0.02), (pw - 0.07, 0.17, 0.03), 0.012, light(wood, 0.12), 1)
            b.sphere((x, y, zf - 0.005), 0.024, Brass, 4, 8)
        b.round_box((x, 0.42, zb - 0.02), (pw - 0.1, 0.5, 0.03), 0.015, light(wood, 0.08), 1)    # a panel at the back
    # the modesty panel between the pedestals, and the drawer over the knee hole
    kw = w - 2 * pw - 0.06
    b.round_box((0, 0.5, zb - 0.06), (kw, 0.5, 0.04), 0.015, dark(wood, 0.06), 1)
    b.round_box((0, 0.5, zb - 0.035), (kw - 0.16, 0.36, 0.02), 0.01, light(wood, 0.06), 1)
    b.round_box((0, 0.69, zc), (kw, 0.12, d - 0.08), 0.015, wood, 1)
    b.round_box((0, 0.69, zf + 0.03), (0.4, 0.09, 0.03), 0.01, light(wood, 0.12), 1)
    b.sphere((0, 0.69, zf + 0.005), 0.022, Brass, 4, 8)
    # the top, with a green leather inlay
    b.round_box((0, top - 0.03, zc), (w + 0.08, 0.06, d + 0.08), 0.025, light(wood, 0.15), 2)
    b.box((0, top + 0.002, zc - 0.03), (w - 0.3, 0.006, d - 0.24), hexc('#4f7a4a'))
    # the register, open in front of the teacher, with a pencil
    with b.push((0.02, top + 0.004, zf + 0.24), yaw=rnd.uniform(-6, 6)):
        for sx in (-1, 1):
            b.round_box((sx * 0.14, 0.012, 0), (0.28, 0.02, 0.34), 0.008, hexc('#6b4a2e'), 1)
            b.box((sx * 0.13, 0.024, 0), (0.25, 0.006, 0.31), Paper)
            for k in range(6): b.box((sx * 0.13, 0.028, -0.12 + k * 0.05), (0.18, 0.002, 0.008), dark(Paper, 0.4))
        b.cyl((0.08, 0.034, -0.04), (0.2, 0.034, 0.1), 0.007, 0.007, P.Gold, 6)                      # a pencil
    # ink well and quill
    ink = Vector((0.5, top, zf + 0.16))
    b.cyl(ink, ink + Vector((0, 0.07, 0)), 0.045, 0.035, P.Ink, 8)
    with b.push(tuple(ink + Vector((0, 0.06, 0))), axis=(0, 0, 1), deg=-22):
        b.cyl((0, 0, 0), (0, 0.22, 0), 0.006, 0.006, P.White, 4)
        b.ellipsoid((0, 0.16, 0), (0.035, 0.1, 0.01), P.White, 4, 8)
    # a stack of books at one end
    y = top
    for k in range(3):
        h = 0.05 + 0.015 * k
        with b.push((-0.5, y + h / 2, zc + 0.08), yaw=rnd.uniform(-10, 10)):
            b.round_box((0, 0, 0), (0.28 - k * 0.03, h, 0.34 - k * 0.03), 0.01, Books[rnd.randrange(len(Books))], 1)
            b.box((0.012, 0, 0), (0.26 - k * 0.03, h - 0.016, 0.32 - k * 0.03), Paper)
        y += h
    # the hand bell at the other end
    b.lathe((0.5, top, zc + 0.16), [(0.0, 0.0), (0.08, 0.0), (0.075, 0.02), (0.055, 0.07), (0.035, 0.11), (0.0, 0.12)], Brass, 12)
    b.cyl((0.5, top + 0.11, zc + 0.16), (0.5, top + 0.2, zc + 0.16), 0.018, 0.016, P.WoodDark, 8)
    b.sphere((0.5, top + 0.22, zc + 0.16), 0.028, P.WoodDark, 4, 8)
    # an apple on the pupils' side, and a ruler
    ap = Vector((-0.2, top + 0.055, zb - 0.1))
    b.sphere(tuple(ap), 0.06, P.Apple, 6, 10)
    b.cyl(tuple(ap + Vector((0, 0.05, 0))), tuple(ap + Vector((0.01, 0.09, 0))), 0.007, 0.006, P.WoodDark, 4)
    b.ellipsoid(tuple(ap + Vector((0.03, 0.08, 0))), (0.03, 0.006, 0.015), P.Leaf, 3, 6)
    with b.push((0.15, top + 0.008, zb - 0.1), yaw=8):
        b.box((0, 0, 0), (0.5, 0.012, 0.05), P.WoodLight)

def globe(b):
    # a turned stand on three splayed feet, a brass half-ring holding the earth tilted, land in blobs on the sea
    rnd = random.Random(7)
    b.lathe((0, 0, 0), [(0.0, 0.1), (0.16, 0.1), (0.13, 0.16), (0.07, 0.22), (0.05, 0.4), (0.075, 0.5), (0.05, 0.6), (0.045, 0.8), (0.07, 0.84), (0.0, 0.86)], P.Wood, 12)
    for i in range(3):
        a = math.tau * i / 3 + 0.5
        b.cyl((math.cos(a) * 0.08, 0.16, math.sin(a) * 0.08), (math.cos(a) * 0.33, 0.02, math.sin(a) * 0.33), 0.04, 0.032, P.Wood, 8)
        b.sphere((math.cos(a) * 0.34, 0.03, math.sin(a) * 0.34), 0.045, P.WoodDark, 4, 8)
    c = Vector((0, 1.18, 0)); R = 0.27
    tilt = 23.5
    with b.push(c, axis=(0, 0, 1), deg=tilt):
        # the meridian: a brass ring round the earth, facing whoever looks at it, with the axle through the poles
        ring = [Vector((math.sin(math.tau * i / 24) * (R + 0.035), math.cos(math.tau * i / 24) * (R + 0.035), 0)) for i in range(25)]
        b.tube(ring, 0.016, Brass, 6, False)
        for sy in (-1, 1): b.sphere((0, sy * (R + 0.05), 0), 0.022, Brass, 4, 8)
        b.sphere((0, 0, 0), R, Ocean, 12, 18)
        for k in range(7):
            # a continent: a random walk of flat blobs on the sphere
            d = Vector((rnd.uniform(-1, 1), rnd.uniform(-0.7, 0.7), rnd.uniform(-1, 1))).normalized()
            for j in range(rnd.randrange(3, 7)):
                d = (d + Vector((rnd.uniform(-0.35, 0.35), rnd.uniform(-0.25, 0.25), rnd.uniform(-0.35, 0.35)))).normalized()
                r = rnd.uniform(0.045, 0.085)
                col = Sand if abs(d.y) < 0.25 and rnd.random() < 0.35 else light(Land, rnd.uniform(-0.1, 0.1))
                with push_m(b, Matrix.Translation(d * (R - 0.012)) @ toward(d)):
                    b.ellipsoid((0, 0, 0), (r, 0.02, r * rnd.uniform(0.7, 1.0)), col, 4, 9)
        # ice at the poles
        for sy in (-1, 1):
            with push_m(b, Matrix.Translation(Vector((0, sy * (R - 0.01), 0))) @ toward((0, sy, 0))):
                b.ellipsoid((0, 0, 0), (0.09, 0.022, 0.09), P.White, 4, 10)
    # the arm from the stand to the meridian's foot
    foot = c + (Matrix.Rotation(math.radians(tilt), 4, 'Z') @ Vector((0, -(R + 0.035), 0)))
    b.cyl((0, 0.85, 0), foot, 0.03, 0.025, Brass, 8)

def lectern(b, wood=P.Wood):
    # a sloping book rest on a turned post over a cross of feet; an open book, a ribbon
    for a in (0, 90):
        with b.push((0, 0, 0), yaw=a):
            b.round_box((0, 0.05, 0), (0.78, 0.1, 0.14), 0.04, P.WoodDark, 2)
    b.lathe((0, 0, 0), [(0.13, 0.08), (0.1, 0.16), (0.065, 0.22), (0.06, 0.5), (0.085, 0.58), (0.06, 0.66), (0.055, 0.86), (0.1, 0.92), (0.0, 0.94)], wood, 10)
    with b.push((0, 1.03, 0.02), axis=(1, 0, 0), deg=-24):
        b.round_box((0, 0, 0), (0.7, 0.18, 0.5), 0.04, light(wood, 0.1), 2)
        b.round_box((0, 0.1, -0.24), (0.72, 0.06, 0.05), 0.02, P.WoodDark, 1)        # the lip the book rests on
        # the open book
        for sx in (-1, 1):
            with b.push((sx * 0.13, 0.1, 0.0), axis=(0, 0, 1), deg=-sx * 6):
                b.round_box((0, 0, 0), (0.27, 0.035, 0.36), 0.01, hexc('#8a3b3b'), 1)
                b.box((0, 0.02, 0), (0.24, 0.02, 0.33), Paper)
                for k in range(5): b.box((0, 0.031, -0.1 + k * 0.05), (0.16, 0.002, 0.012), dark(Paper, 0.45))
        b.box((0.02, 0.12, 0.0), (0.02, 0.005, 0.45), P.Gold)                         # the ribbon

def room(b):
    b.box((0, -0.05, 0), (12, 0.1, 6), P.WoodLight)
    b.box((0, 1.4, 0.75 + 0.12), (12, 2.8, 0.24), hexc('#f1e6cf'))

def figure(b, x, z, y=0.0):
    b.capsule((x, y + 0.3, z), (x, y + 0.95, z), 0.24, hexc('#7fb6e0'), 10)
    b.sphere((x, y + 1.2, z), 0.25, hexc('#f2c9a0'), 8, 12)

def build():
    sc = sketch_scene('School', (8, 6, 6))
    b = FB(); room(b); b.build('room', 0, 0, sc)
    b = FB(); chalkboard(b); b.build('chalkboard', -3, 0, sc)
    for i, z in enumerate((-1.2, -2.7)):      # (turned round to face the board, as the furnisher stands them)
        b = FB()
        with b.push((0, 0, 0), yaw=180): school_desk(b, seed=i + 1)
        b.build('school_desk%d' % i, -2.6, z, sc)
    b = FB(); globe(b); b.build('globe', 3.6, 0, sc)
    b = FB(); lectern(b); b.build('lectern', 5.0, 0, sc)
    b = FB(); figure(b, 0.6, -0.42, 0.18); b.build('pupil', -2.6, -2.7, sc)
    # the teacher's desk beside the board, one row out, turned to face the wall: the teacher sits between, facing the class
    b = FB()
    with b.push((0, 0, 0), yaw=180): teacher_desk(b)
    b.build('teacher_desk', -0.75, -1.5, sc)
    b = FB(); figure(b, 0, 0.1, 0.2); b.build('teacher', -0.75, 0.0, sc)

build()
