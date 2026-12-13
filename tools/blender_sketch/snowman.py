# The snowmen players build in the snowy north (Scripts/Snowmen/SnowmanMeshes.cs): a rolled snowball (a lumpy, faceted
# ball, drawn at any size by scaling one mesh), stacked up to three high, and the decorations "Decorate" puts on a stack
# of two or three at random: eyes (coal, pebbles or acorns), a nose (a carrot, a stubby one or a twig), a smile of coal,
# buttons down the body, twig arms (up, down or waving), a hat (a wooden pail, a knit cap with a bobble, an iron pot) and
# a scarf. Game metres, y up, the face looks along -Z.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/snowman.py').read()). It builds its own scene ("Snowman"), on
# white ground.
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Snow = hexc('#f4f7fb'); SnowShade = hexc('#dfe7f2'); Coal = hexc('#2c2a2e'); Pebble = hexc('#8d8a86'); Acorn = hexc('#8a5a2b')
AcornCap = hexc('#5e4a2c'); Carrot = hexc('#f08a2c'); CarrotTip = hexc('#e0702a'); Leaf = hexc('#5f9a3a'); Twig = hexc('#5b3a24')
Wood = hexc('#a8743f'); WoodDark = hexc('#7a5230'); Hoop = hexc('#4a4a50'); Iron = hexc('#3d3c40')
Scarves = [hexc('#c8423a'), hexc('#3f7fc0'), hexc('#e0b23a'), hexc('#4f9a5a'), hexc('#9a4fb0')]

def centres(radii):
    """Where each ball's centre is over the ground: the bottom one sunk in a little, each next one sat down into the one under it."""
    ys = [radii[0] * 0.88]
    for i in range(1, len(radii)): ys.append(ys[-1] + (radii[i - 1] + radii[i]) * 0.8)
    return ys

def ball(b, c, r, seed):
    b.lump(c, r, Snow, seed, 2, 0.045, 0.12)

def on(c, r, el, az, out=1.0):
    """A point on a ball's face: el up from its equator, az round from the front (-Z) toward +x."""
    return Vector((c[0] + math.sin(az) * math.cos(el) * r * out, c[1] + math.sin(el) * r * out, c[2] - math.cos(az) * math.cos(el) * r * out))

def decorate(b, radii, seed):
    ys = centres(radii); n = len(radii)
    hr = radii[-1]; hc = (0, ys[-1], 0); br = radii[-2]; bc = (0, ys[-2], 0)
    R = lambda k: H(seed, k)
    # eyes
    eye = int(R(1) * 3); sep = 0.3 + 0.12 * R(2); el = 0.22 + 0.1 * R(3)
    for s in (-1, 1):
        p = on(hc, hr, el, s * sep, 0.97)
        if eye == 0: b.lump(p, hr * 0.12, Coal, seed + 10 + s, 0, 0.2)
        elif eye == 1: b.lump(p, (hr * 0.12, hr * 0.1, hr * 0.09), Pebble, seed + 12 + s, 0, 0.15)
        else:
            b.lump(p, hr * 0.11, Acorn, seed + 14 + s, 0, 0.1)
            b.lump(on(hc, hr, el + 0.07, s * sep, 1.0), (hr * 0.12, hr * 0.06, hr * 0.12), AcornCap, seed + 16 + s, 0, 0.2)
    # nose
    nose = R(4); tip_len = hr * (0.7 + 0.5 * R(5)); root = on(hc, hr, -0.02, (R(6) - 0.5) * 0.1, 0.9)
    droop = (R(7) - 0.5) * 0.2
    tip = Vector((root.x, root.y + droop * tip_len, root.z - tip_len))
    if nose < 0.7:
        b.limb([root, (root + tip) / 2, tip], [hr * 0.17, hr * 0.1, hr * 0.015], Carrot, 6, seed + 20, CarrotTip, CarrotTip)
        if R(8) < 0.5:  # a tuft of leaf at the root
            for k in range(3):
                a = k * 2.1 + R(9); b.limb([root + Vector((0, 0, 0.01)), root + Vector((math.cos(a) * hr * 0.12, hr * 0.12, 0.03))], [hr * 0.025, hr * 0.01], Leaf, 4, seed + 22 + k)
    elif nose < 0.85:
        stub = Vector((root.x, root.y, root.z - hr * 0.35))
        b.limb([root, stub], [hr * 0.18, hr * 0.11], Carrot, 6, seed + 23, CarrotTip, CarrotTip)
    else:
        b.limb([root, tip], [hr * 0.07, hr * 0.04], Twig, 5, seed + 24, WoodDark, WoodDark)
    # a smile of coal
    if R(10) < 0.75:
        k = 5 if R(11) < 0.6 else 3; w = 0.4 + 0.15 * R(12)
        for i in range(k):
            t = i / (k - 1) * 2 - 1
            b.lump(on(hc, hr, -0.33 - 0.12 * (1 - t * t), t * w, 0.98), hr * 0.065, Coal, seed + 30 + i, 0, 0.2)
    # buttons down the body (and the bottom ball, on a three)
    if R(13) < 0.8:
        col = Coal if R(14) < 0.7 else Pebble
        for i in range(3):
            b.lump(on(bc, br, 0.42 - i * 0.36, 0, 0.98), br * 0.085, col, seed + 40 + i, 0, 0.2)
    # twig arms
    if R(15) < 0.85:
        for s in (-1, 1):
            lift = [0.5, -0.35, 0.15][int(R(16 + s) * 3)] if R(18) < 0.5 else (0.5 if s > 0 else -0.3) * (1 if R(19) < 0.5 else -1)
            root_ = on(bc, br, 0.18, s * 1.5708, 0.85)
            d = Vector((s * math.cos(lift), math.sin(lift), 0.05 * s))
            L = br * (1.1 + 0.4 * R(20 + s)); elbow = root_ + d * L * 0.55 + Vector((0, 0.04 * s * (R(22) - 0.5), 0))
            end = root_ + d * L
            b.limb([root_, elbow, end], [br * 0.05, br * 0.04, br * 0.025], Twig, 5, seed + 50 + s)
            # fingers: two little forks at the end
            for f in (-1, 1):
                fd = Vector((d.x, d.y + 0.6 * f, 0)).normalized()
                b.limb([end - d * 0.02, end + fd * br * 0.22], [br * 0.025, br * 0.01], Twig, 4, seed + 54 + s + f)
    # a scarf round the neck
    if R(25) < 0.6:
        col = Scarves[int(R(26) * len(Scarves))]
        neck_y = ys[-1] - hr * 0.72; nr = hr * 0.82
        b.turned((0, neck_y - hr * 0.1, 0), [(nr * 1.02, 0), (nr * 1.2, hr * 0.1), (nr * 1.18, hr * 0.2), (nr * 0.98, hr * 0.3)], col, 9, seed + 60)
        side = -1 if R(27) < 0.5 else 1
        # the loose end: over the shoulder and down the front of the body
        top = on((0, neck_y, 0), nr * 1.12, 0, side * 0.55); mid = on(bc, br, 0.62, side * 0.5, 1.04); bot = on(bc, br, 0.25, side * 0.45, 1.06)
        b.limb([top, mid, bot], [hr * 0.13, hr * 0.12, hr * 0.12], col, 4, seed + 61, shade(col, -0.15), shade(col, -0.15))
    # a hat
    hat = R(30); top_y = ys[-1] + hr * 0.82
    if hat < 0.3:   # a wooden pail, upside down, a bit askew
        b.turned((0, top_y - hr * 0.08, 0), [(hr * 0.72, 0), (hr * 0.74, hr * 0.06), (hr * 0.58, hr * 0.7), (0, hr * 0.7)], Wood, 10, seed + 70, None, None, 0.0, 0.03)
        b.turned((0, top_y - hr * 0.02, 0), [(hr * 0.75, 0), (hr * 0.75, hr * 0.06)], Hoop, 10, seed + 71)
        b.turned((0, top_y + hr * 0.5, 0), [(hr * 0.62, 0), (hr * 0.62, hr * 0.05)], Hoop, 10, seed + 72)
    elif hat < 0.6:   # a knit cap with a bobble
        col = Scarves[int(R(31) * len(Scarves))]; band = shade(col, 0.25)
        b.turned((0, top_y - hr * 0.3, 0), [(hr * 0.86, 0), (hr * 0.88, hr * 0.16), (hr * 0.8, hr * 0.3)], band, 10, seed + 73)
        b.turned((0, top_y - hr * 0.02, 0), [(hr * 0.8, 0), (hr * 0.72, hr * 0.22), (hr * 0.45, hr * 0.42), (hr * 0.12, hr * 0.52), (0, hr * 0.54)], col, 10, seed + 74)
        b.lump((0, top_y + hr * 0.56, 0), hr * 0.2, band, seed + 75, 1, 0.25)
    elif hat < 0.8:   # an iron pot with a handle
        b.turned((0, top_y - hr * 0.1, 0), [(hr * 0.66, 0), (hr * 0.7, hr * 0.32), (hr * 0.62, hr * 0.48), (0, hr * 0.5)], Iron, 10, seed + 76)
        b.limb([(-hr * 0.66, top_y + hr * 0.1, 0), (0, top_y - hr * 0.35, -hr * 0.66), (hr * 0.66, top_y + hr * 0.1, 0)], [hr * 0.03] * 3, Iron, 4, seed + 77)
    # (otherwise bare-headed)

def snowman(sc, at_x, radii, seed, at_z=0.0):
    b = FB(); ys = centres(radii)
    for i, r in enumerate(radii): ball(b, (0, ys[i], 0), r, 300 + i * 7)
    if len(radii) >= 2: decorate(b, radii, seed)
    return b.build('snowman_%d' % seed, at_x, at_z, sc)

def build():
    sc = sketch_scene('Snowman', (10, 4, 6), (0.93, 0.95, 0.98), 'SnowGround')
    snowman(sc, -4.5, [0.52, 0.38, 0.27], 7351)
    snowman(sc, -1.5, [0.55, 0.42, 0.3], 91822)
    snowman(sc, 1.5, [0.48, 0.33], 40417)
    snowman(sc, 4.5, [0.5, 0.4, 0.26], 66190)
    b = FB(); ball(b, (0, 0.14 * 0.88, 0), 0.14, 9); b.build('snowball_small', 6.2, 1.0, sc)
    # a figure for scale (about the player's height)
    b = FB(); b.capsule((0, 0.35, 0), (0, 1.15, 0), 0.22, hexc('#7fb6e0'), 10); b.sphere((0, 1.5, 0), 0.24, hexc('#f2c9a0'), 8, 12); b.build('figure', 0, 1.5, sc)

build()
