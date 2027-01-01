# Falka's Leap (Soaring/): the platform on the highest summit where the gliding contest is held. Planks on trunks and long struts over the
# edge of the mountain; over the lip one leaps from the great falcon, its wings of painted boards spread from post to post; her nook under a
# striped sail with a stove and rolled-up wings, the rack with the racing wings, the board with the farthest flights, the windsock, a rope
# rail with pennants. Game metres, y up, the planks' top at y = 0, x across, from z = 0 (the summit) to z = -12 (the lip). The places
# are Soaring/Model/SoarSpot.cs's (its near side, hand, is +x here). The game's is Soaring/SoarMeshes.cs.
# Headless: blender -b --factory-startup --python tools/blender_sketch/glidelook.py -- OUT.png VIEW SAMPLES W H
#   VIEW: place, back, gate, nook, board, under
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'archerylook.py').read().rsplit('if bpy.app.background:', 1)[0])
SNOW, TEAL, MADDER, INK, FROSTY = hexc('#eef3f8'), hexc('#2f7f8f'), hexc('#c8473a'), hexc('#31405e'), hexc('#dbe6f0')
HW, LONG, GATE = 3.6, 12.0, -10.6

def ground(x, z):
    """The mountain under it, against the planks: level near the summit, then away."""
    r = math.hypot(x - 9.6, z + 1.5); return -.16 if r < 8 else -.16 - 2.4 * (r - 8) - .05 * (r - 8) ** 2

def feather(b, root, d, ln, w, col, tip, n=V(0, 0, -1), t=.022):
    """A feather of painted board: a shaft's length of it in col, its end dipped."""
    root, d = Vector(root), Vector(d).normalized(); ws = [.62, .9, 1, .96]; cut = .66
    P = [root + d * ln * q for q in (0, .22, .45, cut)]; b.sweep(P, [w * q for q in ws], [t] * 4, col, 4, [n] * 4) if False else None
    u = d.cross(n).normalized()
    def slab(us, c, k):
        for s in (1, -1):
            o = n * (s * t * k); pts = [root + d * ln * q + u * w * ww + o for q, ww in us] + [root + d * ln * q - u * w * ww + o for q, ww in reversed(us)]
            b._emit(pts, [tuple(range(len(pts))) if s < 0 else tuple(reversed(range(len(pts))))], c if s > 0 else dark(c, .1), False)
    slab([(0, .6), (.3, .94), (.62, 1), (cut, .99)], col, 1); slab([(cut - .01, .99), (.84, .8), (.95, .42), (1, .05)], tip, 1.02)
    b.beam(root + n * (t + .004), root + d * ln * .9 + n * (t + .004), .018, .012, GILT); b.beam(root - n * (t + .004), root + d * ln * .9 - n * (t + .004), .018, .012, GILT)

def falcon(b):
    """Over the lip: its head over the middle looking out, a wing to either post."""
    z = GATE
    for s in (-1, 1):
        log_(b, (s * 3.3, -3.0, z), (s * 3.3, 3.55, z), .13, 3 + s); lash(b, V(s * 3.3, .5, z), (0, 1, 0), .13, 6, .016); lash(b, V(s * 3.3, 3.05, z), (0, 1, 0), .13, 5, .016, MADDER)
        # the arm of the wing: up from the shoulder, over, down to the post
        arm = [V(s * .22, 3.55, z), V(s * .9, 3.98, z), V(s * 1.75, 4.42, z), V(s * 2.6, 4.5, z), V(s * 3.3, 4.12, z), V(s * 3.72, 3.5, z)]
        ks = [q for q in arm]; n = 22; P = []
        for i in range(n + 1):
            t = i / n * 5; k = min(4, int(t)); f = t - k; a, c = arm[k], arm[k + 1]; p0 = arm[max(0, k - 1)]; p3 = arm[min(5, k + 2)]
            P.append(.5 * ((2 * a) + (c - p0) * f + (2 * p0 - 5 * a + 4 * c - p3) * f * f + (3 * a - p0 - 3 * c + p3) * f ** 3))
        rows = ((.13, 15, .10, 1.2, MADDER, INK, 0), (.0, 15, .095, .8, CREAM, MADDER, 1), (-.05, 14, .085, .46, TEAL, GILT, 2))
        for lift, m, w, ln, c, tp, r in rows:
            for i in range(m):
                f = (i + .5 + .25 * (r % 2)) / m; q = f * n; k = min(n - 1, int(q)); p = P[k].lerp(P[k + 1], q - k)
                a = lerp(-.02, .92, f ** 1.5); d = V(s * math.sin(a), -math.cos(a), 0); L_ = ln * (.72 + .55 * math.sin(math.pi * min(1, f * .9 + .12))) * (.84 if f < .15 else 1)
                for side in (-1, 1): feather(b, p + V(0, .02, side * (.05 + .03 * r)) , d, L_, w, shade(c, .1 * (H(i, r + 9) - .5)), tp, V(0, 0, side), .012)
        b.sweep(P, [lerp(.15, .07, i / n) for i in range(n + 1)], [lerp(.16, .08, i / n) for i in range(n + 1)], DARK, 8); b.sweep([p + V(0, .09, 0) for p in P[1:-1]], [.03] * (n - 1), [.05] * (n - 1), GILT, 6)
        for i in range(5): p = P[3 + 4 * i]; b.round_box(p + V(0, .15, 0), (.5, .09, .24), .045, SNOW, 2)
    # the head, looking out and a little down; the sun behind it, which is what one sees coming from the summit
    c = V(0, 3.95, z); b.cyl(c + V(0, .1, .1), c + V(0, .1, .16), .62, .62, GILT, 24); b.cyl(c + V(0, .1, .16), c + V(0, .1, .185), .5, .5, MADDER, 24)
    for k in range(12): a = math.tau * k / 12; d = V(math.cos(a), math.sin(a), 0); b.beam(c + V(0, .1, .13) + d * .6, c + V(0, .1, .13) + d * (.86 if k % 2 else .76), .1, .03, GILT)
    b.sweep([c + V(0, -.5, .0), c + V(0, -.1, .0), c + V(0, .28, -.1), c + V(0, .42, -.3)], [.34, .36, .33, .2], [.24, .28, .3, .22], CREAM, 12); b.sphere(c + V(0, .26, -.26), .3, INK, 9, 14); b.sphere(c + V(0, .16, -.34), .255, CREAM, 8, 12)
    b.sweep([c + V(0, .2, -.52), c + V(0, .17, -.68), c + V(0, .04, -.8), c + V(0, -.1, -.78)], [.13, .11, .06, 0], [.12, .1, .05, 0], HONEY, 8)
    for s in (-1, 1): b.sphere(c + V(s * .19, .27, -.45), .07, hexc('#1c1a1e'), 7, 10); b.sphere(c + V(s * .205, .3, -.505), .022, WHITE, 5, 7); b.sweep([c + V(s * .2, .2, -.47), c + V(s * .24, .02, -.4), c + V(s * .2, -.14, -.34)], [.045, .05, 0], [.03, .03, 0], INK, 6)
    for i in range(7): x = (i - 3) * .1; feather(b, c + V(x, .02 - abs(x) * .3, -.3), V(x * .8, -1, .1), .5, .07, CREAM, [MADDER, TEAL][i % 2], V(0, 0, -1), .012)
    b.round_box(c + V(0, .56, -.16), (.42, .1, .42), .05, SNOW, 2)

def deck(b):
    # trunks under it, running out; planks across, no two alike; the last ones painted
    for x in (-3.0, -1.0, 1.0, 3.0): log_(b, (x, -.24, .35), (x, -.24, -LONG - .15 - .3 * H(int(x * 3), 5)), .13, int(x * 7))
    n = 44
    for i in range(n):
        z = -(i + .5) * LONG / n; w = HW + .05 * (H(i, 1) - .3); c = shade(LIGHT, .26 * (H(i, 2) - .5))
        if i >= n - 3: c = (MADDER, CHALK, MADDER)[i - n + 3]
        b.round_box((.03 * (H(i, 3) - .5), -.045, z), (2 * w, .09, LONG / n - .018), .02, c, 1)
        for s in (-1, 1): b.cyl((s * 3.0, .0, z), (s * 3.0, .008, z), .022, .018, IRON, 6)
    # two ramps of painted planks up to the lip: hers, yours; wings painted on the planks
    for s, c in ((-1, MADDER), (1, TEAL)):
        x = s * 1.45
        for k in range(3):
            z = -7.6 - .95 * k
            for q in (-1, 1): b._emit([V(x, .006, z - .42), V(x + q * .62, .006, z + .1), V(x + q * .62, .006, z + .34), V(x, .006, z - .16)], [(0, 1, 2, 3), (3, 2, 1, 0)], c if k != 1 else CHALK, False)
        b.cyl((x, 0, -7.0), (x, .007, -7.0), .34, .34, c, 20); b.cyl((x, .007, -7.0), (x, .011, -7.0), .25, .25, CHALK, 20)
    # what holds it up: posts where there is ground, struts back to the rock where there is none
    for z in (-3.2, -6.2, -9.0, -11.4):
        log_(b, (-HW - .1, -.5, z), (HW + .1, -.5, z), .12, int(z * 3))
        for x in (-3.0, 0, 3.0):
            g = ground(x, z)
            if g > -7: log_(b, (x, g - .5, z), (x, -.5, z), .13, int(z + x)); b.sweep([V(x, g - .1, z), V(x, g + .25, z)], [.28, .24], [.28, .24], STONE, 8)
            else:
                for q in (0.,):
                    zz = z; xx = x
                    while ground(xx, zz) < -3 - .9 * (zz - z) and zz < 0: zz += .2; xx += .1
                    log_(b, (x, -.5, z), (xx, ground(xx, zz) - .2, zz), .12, int(z + x))
        if ground(0, z) > -9:
            for q in (-1, 1): log_(b, (q * 3.0, -.7, z), (0, max(-6, ground(0, z) * .7), z), .06, int(z * 2 + q))

def rail(b, x, z0, z1, seed):
    """Posts with a carved knob, two ropes, pennants on the upper one."""
    n = max(1, round(abs(z1 - z0) / 1.5)); P = [V(x, 0, lerp(z0, z1, i / n)) for i in range(n + 1)]
    for i, p in enumerate(P):
        log_(b, p - V(0, .5, 0), p + V(0, .98, 0), .07, seed + i); b.sphere(p + V(0, 1.03, 0), .09, (MADDER, TEAL, GILT)[i % 3], 7, 10); b.round_box(p + V(0, 1.12, 0), (.14, .05, .14), .025, SNOW, 1)
    for a, c in zip(P, P[1:]):
        for y, sag in ((.9, .07), (.48, .05)): tube(b, [a.lerp(c, t / 6) + V(0, y - sag * math.sin(math.pi * t / 6), 0) for t in range(7)], .02, CHALK, 6)
        for k in range(4):
            t = (k + .5) / 4; p = a.lerp(c, t) + V(0, .9 - .07 * math.sin(math.pi * t), 0); cc = (MADDER, CHALK, TEAL, HONEY)[(k + seed) % 4]; o = .05 * (H(k, seed) - .3)
            b._emit([p + V(0, 0, -.11), p + V(0, 0, .11), p + V(o, -.24, .0)], [(0, 1, 2), (2, 1, 0)], cc, False)

def nook(b):
    """Falka's: a striped sail on four poles at the far side by the way in, a stove with a kettle, a chest, rolled wings; in the world's frame."""
    x0, x1, z0, z1 = -3.5, -.9 - .6, -.25, -3.1
    for x, h in ((x0, 2.45), (x1, 2.95)):
        for z in (z0, z1): log_(b, (x, -.4, z), (x, h, z), .06, int(x * 5 + z))
    g = [[V(lerp(x0 - .25, x1 + .3, u), lerp(2.45, 2.95, u) + .05 - .16 * math.sin(math.pi * v) * math.sin(math.pi * u), lerp(z0 + .25, z1 - .25, v)) for v in [j / 10 for j in range(11)]] for u in [i / 8 for i in range(9)]]
    grid(b, g, lambda i, j: MADDER if (j // 2) % 2 else CHALK, both=True)
    for i in range(11): z = lerp(z0 + .2, z1 - .2, i / 10); b._emit([V(x1 + .3, 3.0, z - .13), V(x1 + .3, 3.0, z + .13), V(x1 + .33, 2.76, z)], [(0, 1, 2), (2, 1, 0)], MADDER if i % 2 else CHALK, False)
    # a stove of iron on a stone, its pipe out through the sail, a kettle on it
    p = V(-3.05, 0, -.75); b.round_box(p + V(0, .05, 0), (.62, .1, .62), .03, STONE, 1); b.lathe(p + V(0, .1, 0), [(0, 0), (.2, 0), (.26, .14), (.26, .42), (.2, .52), (0, .52)], IRON, 12); b.cyl(p + V(0, .62, 0), p + V(0, 2.9, 0), .055, .055, IRON, 9); b.cyl(p + V(0, 2.9, 0), p + V(0, 2.98, 0), .11, .03, IRON, 9)
    b.round_box(p + V(.25, .3, 0), (.05, .17, .2), .02, hexc('#ff9a3c'), 1); b.lathe(p + V(.05, .62, .06), [(0, 0), (.1, 0), (.12, .07), (.06, .15), (0, .16)], hexc('#c9794a'), 10)
    # a chest, a table with a map and a spyglass, rolled-up sails standing in a barrel
    b.round_box((-3.05, .26, -2.7), (.75, .46, .5), .04, OAK, 1); b.round_box((-3.05, .53, -2.7), (.78, .1, .54), .045, MADDER, 2)
    for s in (-1, 1): b.round_box((-3.05 + s * .24, .3, -2.7), (.06, .5, .53), .015, GILT, 1)
    b.round_box((-3.05, .72, -1.75), (.72, .06, .95), .02, BARE, 1)
    for x in (-3.3, -2.8):
        for z in (-1.38, -2.12): b.cyl((x, 0, z), (x, .7, z), .04, .035, DARK, 7)
    b.round_box((-3.05, .757, -1.75), (.5, .012, .66), .004, PAPER, 1); b.cyl((-3.2, .8, -1.95), (-2.95, .8, -1.6), .03, .022, GILT, 9); b.cyl((-2.95, .8, -1.6), (-2.87, .8, -1.49), .036, .036, DARK, 9)

def rolled(b, p, lean, c, seed):
    """A racing wing rolled up round its poles, the carved bird's head of its nose on top."""
    b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Rotation(lean[0], 4, 'X') @ Matrix.Rotation(lean[1], 4, 'Z'))
    b.sweep([V(0, y, 0) for y in (0, .25, .8, 1.4, 1.8, 1.95)], [.05, .12, .15, .14, .09, .05], [.05, .12, .15, .14, .09, .05], CREAM, 10)
    for k in range(3): a = 1.3 * seed + 2.1 * k; b.sweep([V(.13 * math.cos(a + y * 1.4), y, .13 * math.sin(a + y * 1.4)) for y in (.2, .6, 1.0, 1.4, 1.75)], [.05, .06, .06, .055, .03], [.03, .03, .03, .03, .02], c if k % 2 == 0 else GILT, 6)
    for y in (.45, 1.25): lash(b, V(0, y, 0), (0, 1, 0), .15, 3, .016)
    b.sphere((0, 2.02, -.02), .11, c, 7, 10); b.sweep([V(0, 2.04, -.1), V(0, 2.02, -.2), V(0, 1.95, -.24)], [.05, .035, 0], [.045, .03, 0], HONEY, 7); b.pop()

def rack(b, x=2.95, z=-4.3):
    """Where the racing wings stand, against the rail of the near side: two bars, five wings."""
    for q in (-1, 1): log_(b, (x + .25, -.1, z + q * 1.15), (x + .25, 1.55, z + q * 1.15), .06, 7 + q); b.round_box((x + .0, .09, z + q * 1.15), (.6, .09, .12), .02, OAK, 1)
    for y in (.95, 1.5): log_(b, (x + .25, y, z - 1.3), (x + .25, y, z + 1.3), .05, int(y * 9))
    b.round_box((x - .12, .1, z), (.14, .16, 2.5), .03, OAK, 1)
    for i, c in enumerate((MADDER, TEAL, HONEY, INK, MADDER)): rolled(b, V(x - .0, .06, z - .96 + .48 * i), (.02 * (-1) ** i, -.06), c, i)

def flights(b):
    """The board with the farthest flights, its front at -z: a slate in a frame under a small pair of wings."""
    for s in (-1, 1): log_(b, (s * 1.12, -.3, 0), (s * 1.12, 2.42, 0), .075, 30 + s); lash(b, V(s * 1.12, .55, 0), (0, 1, 0), .078, 4, .014, MADDER)
    b.round_box((0, 1.34, .02), (2.12, 1.66, .07), .02, DARK, 1); b.round_box((0, 1.26, -.02), (1.96, 1.36, .05), .008, SLATE, 1); b.round_box((0, 2.14, -.03), (1.86, .25, .06), .03, TEAL, 2)
    for y in (.52, ): b.round_box((0, y, -.03), (2.3, .09, .12), .02, OAK, 1)
    for s in (-1, 1):
        for r, (ln, c, t) in enumerate(((.62, MADDER, INK), (.4, CREAM, MADDER))):
            for i in range(6): f = (i + .5) / 6; a = lerp(1.95, 1.2, f) if r == 0 else lerp(2.0, 1.35, f); feather(b, V(s * (.12 + .5 * f), 2.5 + .18 * math.sin(f * 2.2), -.05 - .03 * r), V(s * math.sin(a), -math.cos(a) * 1., 0), ln * (.7 + .5 * f), .06, c, t, V(0, 0, -1), .01)
    b.sphere((0, 2.55, -.06), .17, GILT, 8, 12); b.round_box((0, 2.72, -.04), (.3, .07, .26), .03, SNOW, 1)

def sock(b):
    """The mast with the windsock, blown out along +x."""
    b.lathe((0, -.3, 0), [(.085, 0), (.07, 1), (.04, 4.6)], CHALK, 9)
    for i in range(5): y = .5 + .8 * i; b.cyl(V(0, y, 0), V(0, y + .3, 0), .078 - .006 * i, .076 - .006 * i, TEAL, 9)
    b.sphere((0, 4.38, 0), .09, GILT, 7, 10)
    for i in range(5): r0, r1 = .23 - .03 * i, .2 - .03 * i; b.cyl(V(.1 + .34 * i, 4.1 - .03 * i * i, 0), V(.44 + .34 * i, 4.1 - .03 * (i + 1) ** 2, 0), r0, r1, MADDER if i % 2 == 0 else CHALK, 12)

def lamp(b, x, z, s):
    b.sweep([V(x, .95, z), V(x, 1.7, z), V(x - s * .1, 2.15, z), V(x - s * .42, 2.2, z)], [.05, .045, .04, .025], [.05, .045, .04, .025], BARK, 7); c = V(x - s * .42, 1.94, z)
    b.round_box(c, (.15, .2, .15), .03, hexc('#ffd59a'), 1); b.cyl(c + V(0, .1, 0), c + V(0, .2, 0), .12, .03, IRON, 8); b.round_box(c - V(0, .12, 0), (.18, .03, .18), .01, IRON, 1)

def place(b):
    deck(b); falcon(b); nook(b); rack(b); rail(b, -HW + .05, -.1, -10.3, 50); rail(b, HW - .05, -3.3, -10.3, 60)
    b.stack.append(b.xf @ Matrix.Translation((-3.15, 0, -5.9)) @ Matrix.Rotation(-math.pi / 2, 4, 'Y')); flights(b); b.pop()
    b.stack.append(b.xf @ Matrix.Translation((3.45, 0, -11.55))); sock(b); b.pop(); lamp(b, HW - .05, -3.3, 1); lamp(b, -HW + .05, -8.9, -1); lamp(b, HW - .05, -8.8, 1)
    for i in range(16): x = (-1) ** i * (HW - .25 - .25 * H(i, 90)); z = -3.4 - 8 * H(i, 91); b.sphere((x, -.03, z), .2 + .14 * H(i, 92), SNOW, 4, 9)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('Glide', (.1, .1, .1), (.9, .93, .97), 'Snow'); b = FB()
    place(b); print(sum(len(f) - 2 for f in b.f), 'triangles')
    # the mountain
    n = 60; g = [[V(x, ground(x, z), z) for z in [lerp(8, -26, j / n) for j in range(n + 1)]] for x in [lerp(-16, 22, i / n) for i in range(n + 1)]]; grid(b, g, lambda i, j: FROSTY if g[i][j].y > -3 else hexc('#7d8492'), both=True)
    b.build('place', 0)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'place': ((0, 6, .6), (-13, 23, 5.5), 32), 'back': ((0, 7.5, 1.9), (4.6, -5.5, 3.8), 26), 'gate': ((0, 10, 2.6), (1.4, 1.5, 2.2), 30), 'nook': ((-2.6, 2.2, 1.1), (2.6, -1.8, 2.1), 32), 'board': ((-3, 5.9, 1.3), (2.2, 5.4, 1.8), 36), 'under': ((0, 6, -2), (-15, 17, -4), 30)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
