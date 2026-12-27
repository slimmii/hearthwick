# What the towns build together (game metres, y up, fronts at -z), piece by piece: each view is a moment of it, by how much of
# the money is in. The clock tower (stone foot, timbered storey, a gallery round it, four gilt dials, an open belfry, a spire like
# a witch's hat) inside its pole scaffold; the hot springs (a pool among boulders under a spring that falls from a rock, a bath
# house beside it) with shear legs over them; the fireworks' stand (racks of rockets, mortars, great wheels). The game's pieces
# are Projects/ProjectMeshes*.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/projectlook.py -- OUT.png VIEW SAMPLES W H
#   VIEW: tower:SHARE, gallery:SHARE, springs:SHARE, fireworks:SHARE (SHARE 0..1 of the money)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'marketlook.py').read().rsplit('if bpy.app.background:', 1)[0])
rails = lambda b, a, c, y, h, n, cols, w: baluster_run(b, (a.x, 0, a.z), (c.x, 0, c.z), y, h, (Vector(c) - Vector(a)).cross(Y).normalized(), cols, w)
B_ = V(0, 0, 1); POLE = hexc('#b98a58'); PLANK = hexc('#d3a56c'); ROPE = hexc('#cdb07a'); LIME = hexc('#e9e2d2'); BLUE = hexc('#2f5d7c'); SLATE = hexc('#4f6f93'); DIAL = hexc('#fbf3dc')
SIDES = [(V(1, 0, 0), V(0, 0, -1)), (V(0, 0, -1), V(-1, 0, 0)), (V(-1, 0, 0), V(0, 0, 1)), (V(0, 0, 1), V(1, 0, 0))]      # (along, out) of the four faces, the front first
def lash(b, p, r=.075): b.lathe(tuple(Vector(p) - Y * .05), [(r, 0), (r + .022, .025), (r + .022, .075), (r, .1)], ROPE, 7)
def pole(b, a, c, r=.06): b.sweep([Vector(a), (Vector(a) + Vector(c)) * .5 + V(.015, 0, .012), Vector(c)], [r * 1.08, r, r * .9], [r * 1.08, r, r * .9], POLE, 7)

# ------------------------------------------------------------------ the clock tower
H1, H2, H3, H4, H5, TIP = .6, 5.2, 9.7, 13.9, 16.7, 22.4       # foot, stone storey's top, gallery, cornice over the dials, eaves, spire's tip
A1, A2, A3, A4 = 2.2, 2.02, 1.88, 1.72                           # half the width of each storey
SP, LIFT = 3.85, 3.05                                            # the scaffold's poles, how high a lift is
def staked(b):
    for sx in (-1, 1):
        for sz in (-1, 1): b.cyl((sx * 5.6, -.1, sz * 5.6), (sx * 5.6, .8, sz * 5.6), .05, .04, POLE, 7)
    for u, n in SIDES:
        c = n * 5.6
        if n.z < 0: segs = ((-5.6, -1.4), (1.4, 5.6)); [b.cyl(tuple(c + u * s * 1.4 - Y * .1), tuple(c + u * s * 1.4 + Y * .8), .05, .04, POLE, 7) for s in (-1, 1)]
        else: segs = ((-5.6, 5.6),)
        for a, e in segs: m = 8; tube(b, [c + u * lerp3(a, e, k / m) + Y * (.7 - .22 * math.sin(math.pi * k / m)) for k in range(m + 1)], .018, ROPE, 4); [b._emit([c + u * lerp3(a, e, (k + .3) / m) + Y * .56, c + u * lerp3(a, e, (k + .7) / m) + Y * .56, c + u * lerp3(a, e, (k + .5) / m) + Y * .32], [(0, 1, 2)], (REDC, WHITE)[k % 2], True) for k in range(1, m - 1)]
def pile(b):
    """What lies about: cut stone, timber, sand, the lime trough, a barrow."""
    for r in range(3):
        for k in range(4 - r): b.round_box((-4.6 + (k + r * .5) * .62, .17 + r * .33, 3.9), (.58, .31, .5), .03, shade(Greys[(k + r) % 4], .08 * (H(r, k) - .5)), 2)
    for k, (x, y) in enumerate(((0, 0), (.27, 0), (.54, 0), (.81, 0), (.13, .24), (.4, .24), (.67, .24), (.27, .48), (.54, .48))): b.cyl((3.7 + x, .13 + y, -3.6), (3.75 + x, .13 + y, .2), .125, .115, shade(WL, .1 * (H(4, k) - .5)), 8)
    b.lump((-4.5, .05, .8), (.95, .62, .8), hexc('#e6cf98'), 5, 2, .08); tube(b, [V(-4.2, .3, .6), V(-3.8, 1.35, .3)], .025, WD); b.round_box((-4.28, .28, .64), (.2, .3, .05), .02, IRON, 1)
    b.round_box((-4.4, .16, -1.4), (1.0, .3, .7), .04, WD, 1); b.round_box((-4.4, .29, -1.4), (.86, .08, .56), .02, LIME, 1); tube(b, [V(-4.2, .3, -1.3), V(-3.95, 1.3, -1.05)], .022, WL)
    at_(b, -3.4, 0, -4.4, .7); barrow(b, WD); b.pop()
def lift(b, k, hatch):
    """A lift of the scaffold: poles, ledgers lashed to them, a floor of planks round the tower, braces, a ladder up to it."""
    y0, y1 = k * LIFT, (k + 1) * LIFT; inn = 2.72
    P_ = [(x, z) for x in (-SP, -1.3, 1.3, SP) for z in (-SP, SP)] + [(x, z) for x in (-SP, SP) for z in (-1.3, 1.3)]
    for i, (x, z) in enumerate(P_): j = .04 * math.sin(i * 7 + k); pole(b, (x + j, y0 - .1, z), (x - j, y1 + .95, z + j)); lash(b, (x, y1 - .1, z)); lash(b, (x, y1 + .72, z))
    for u, n in SIDES:
        c = n * (SP + .09)
        for y in (y1 - .1, y1 + .72): pole(b, c - u * (SP + .3) + Y * y, c + u * (SP + .3) + Y * (y + .03), .048)
        s = 1 if k % 2 else -1; pole(b, c - u * s * 3.7 + Y * (y0 + .2) + n * .06, c + u * s * 1.3 + Y * (y1 - .1) + n * .06, .042)
        # putlogs in to the wall, planks on them
        for q in (-2.6, 0, 2.6): pole(b, c + u * q + Y * (y1 - .07), n * 2.2 + u * q + Y * (y1 - .07), .045)
        for r in range(3):
            w = (SP - inn) / 3; o = inn + w * (r + .5); a, e = (-SP - .1, SP + .1) if n.z else (-inn, inn); cut = n.z > 0 and hatch
            for a, e in (((a, hatch - .5), (hatch + .5, e)) if cut else ((a, e),)): m = a + (e - a) * (.4 + .2 * H(k, r)); [b.round_box(tuple(n * o + u * (p + q) / 2 + Y * (y1 + .01 + .008 * (r % 2))), tuple(abs(x) + abs(z) + (.05 if i == 1 else 0) for i, (x, z) in enumerate(zip(u * (q - p - .02), n * (w - .02)))), .015, shade(PLANK, .16 * (H(k * 5 + r, int(p * 9)) - .5)), 1) for p, q in ((a, m), (m, e))]
    if hatch:
        for s in (-1, 1): b.beam(V(hatch + s * .24, y0, 3.05), V(hatch + s * .24, y1 + 1.0, 3.05), .05, .07, WL)
        for i in range(12): y = y0 + .3 + i * .32; b.cyl((hatch - .24, y, 3.05), (hatch + .24, y, 3.05), .022, .022, WD, 6)
def hoist(b, k):
    """The arm over the top lift, its rope down to the ground."""
    y = (k + 1) * LIFT; b.stack.append(b.xf @ Matrix.Translation((SP, y, -1.3)))
    b.round_box((0, 1.2, 0), (.16, 2.6, .16), .03, WD, 1); b.beam(V(-.5, 2.4, 0), V(1.35, 2.55, 0), .13, .15, WD); b.beam(V(0, 1.5, 0), V(.85, 2.45, 0), .08, .08, WK)
    b.stack.append(b.xf @ Matrix.Translation((1.22, 2.36, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); b.lathe((0, 0, 0), [(.05, -.05), (.16, -.05), (.12, 0), (.16, .05), (.05, .05)], IRON, 12); b.pop()
    d = y * .55; tube(b, [V(1.36, 2.36, 0), V(1.36, 2.4 - d, 0)], .016, ROPE, 4); tube(b, [V(1.08, 2.36, 0), V(.3, .2, .1)], .016, ROPE, 4)
    q = V(1.36, 2.4 - d, 0); [tube(b, [q, q + V(sx * .3, -.55, sz * .25)], .012, ROPE, 4) for sx in (-1, 1) for sz in (-1, 1)]; b.round_box(tuple(q - Y * .58), (.7, .06, .6), .02, WL, 1); [b.round_box(tuple(q + V(-.16 + .32 * i, -.42, 0)), (.3, .26, .4), .03, Greys[i], 2) for i in range(2)]; b.pop()
def plinth(b):
    b.box((0, .1, 0), (5.3, .9, 5.3), hexc('#8b8175'))
    for i, (u, n) in enumerate(SIDES): stone_run(b, lambda s, u=u, n=n: (n * 2.65 + u * s, u, n), -2.65, 2.65, [-.3, .08, .44], 10 + i, .12, .5, .9); b.round_box(tuple(n * 2.6 + Y * .52), tuple(abs(x) * 5.6 + abs(z) * .5 + (.16 if q == 1 else 0) for q, (x, z) in enumerate(zip(u, n))), .04, light(STONE, .12), 2)
    for k in range(3): b.round_box((0, .42 - .19 * k - .1, -2.9 - .33 * k), (2.4 + .3 * k, .2, .5), .04, shade(light(STONE, .1), .05 * (k % 2)), 2)
def courses(b, part):
    """A third of the stone storey."""
    y0, y1 = lerp3(H1, H2, part / 3), lerp3(H1, H2, (part + 1) / 3); n_ = 4; rows = [lerp3(y0, y1, k / n_) for k in range(n_ + 1)]
    b.box((0, (y0 + y1) / 2, 0), (2 * A1, y1 - y0, 2 * A1), hexc('#a89c8a'))
    for i, (u, n) in enumerate(SIDES):
        f = lambda s, u=u, n=n: (n * A1 + u * s, u, n)
        if i == 0 and part < 2:
            stone_run(b, f, -A1, -1.02, rows, 30 + part * 9, .1); stone_run(b, f, 1.02, A1, rows, 33 + part * 9, .1)
        elif i == 0: stone_run(b, f, -A1, A1, rows[1:], 36, .1)
        else: stone_run(b, f, -A1, A1, rows, 30 + part * 9 + i, .1)
    for sx in (-1, 1):
        for sz in (-1, 1): quoins(b, V(sx * (A1 + .1), 0, sz * (A1 + .1)), sx, sz, y0, y1, 60 + part * 5 + sx + 2 * sz)
def doorway(b):
    b.stack.append(b.xf @ Matrix.Translation((0, 0, -A1))); arch_stones(b, .95, .34, 11, 2.45, -.24, .05, 5, cols=[light(STONE, .02 + .04 * q) for q in range(5)]); z0 = -.02
    for s in (-1, 1): [b.round_box((s * 1.12, .62 + .18 + .37 * k, -.1), (.36, .35, .3), .035, shade(light(STONE, .1), .1 * (H(k, s + 2) - .5)), 2) for k in range(5)]
    O = [(-.95, .6), (.95, .6)] + [(.95 * math.cos(math.pi * k / 12), 2.45 + .95 * math.sin(math.pi * k / 12)) for k in range(13)]; b._emit([V(x, y, z0) for x, y in O], [tuple(range(len(O)))], hexc('#4a3627'), True)
    for i in range(6): x = -.79 + .316 * i; top = 2.45 + math.sqrt(max(0, .9 - x * x)); b.round_box((x, (.62 + top) / 2, -.06), (.3, top - .62, .07), .012, shade(BLUE, .14 * (H(8, i) - .5)), 1)
    for y in (1.15, 2.35):
        for s in (-1, 1): b.sweep([V(s * .92, y, -.11), V(s * .4, y, -.12), V(s * .1, y + .04, -.12)], [.05, .035, .015], [.02] * 3, IRON, 5)
    for s in (-1, 1): b.lathe((s * .16, 1.6, -.14), [(0, -.05), (.05, -.04), (.05, .04), (0, .05)], GOLD, 8); wall_lantern(b, V(s * 1.62, 2.35, -.1), X, F)
    b.pop()
def timbered(b, part):
    """Half of the timbered storey."""
    y0, y1 = (H2, lerp3(H2, H3, .5)) if part == 0 else (lerp3(H2, H3, .5), H3); T = WK
    b.box((0, (y0 + y1) / 2, 0), (2 * A2, y1 - y0, 2 * A2), PLASTER)
    for sx in (-1, 1):
        for sz in (-1, 1): b.round_box((sx * A2, (y0 + y1) / 2, sz * A2), (.3, y1 - y0, .3), .04, T, 1)
    if part == 0: [b.round_box(tuple(n * (A2 + .12) + Y * (y0 + .02)), tuple(abs(x) * (2 * A2 + .7) + abs(z) * .5 + (.2 if q == 1 else 0) for q, (x, z) in enumerate(zip(u, n))), .05, light(STONE, .12), 2) for u, n in SIDES]
    for i, (u, n) in enumerate(SIDES):
        c = n * (A2 + .03)
        for y in ((y0 + .24, y1 - .02) if part == 0 else (y1 - .16,)): b.beam(c - u * A2 + Y * y, c + u * A2 + Y * y, .22, .14, T)
        for s in (-1, 1):
            b.beam(c + u * s * .62 + Y * (y0 + .1), c + u * s * .62 + Y * y1, .16, .13, T)
            a, e = (s * 1.86, s * .7) if part == 0 else (s * .7, s * 1.86); b.sweep([c + u * a + Y * (y0 + .3), c + u * (a + e) / 2 + Y * ((y0 + y1) / 2 + .12) , c + u * e + Y * (y1 - .15)], [.08] * 3, [.07] * 3, T, 5)
        if part == 1 or i % 2: pass
        if part == 0: window_dress(b, c + Y * (y0 + .75) - n * .01, u, n, .78, 1.05, 40 + i, hexc('#4f9a90'), True)
        else: rosette(b, c + Y * (y0 + 1.0) + n * .02, u, n, .34, GOLD, REDC, 8)
def gallery(b):
    G = 3.0; y = H3
    for u, n in SIDES:
        for q in (-1.7, -.57, .57, 1.7): b.sweep([n * (A2 + .02) + u * q + Y * (y - 1.05), n * (A2 + .3) + u * q + Y * (y - .75), n * (G - .15) + u * q + Y * (y - .16)], [.075, .085, .08], [.075, .09, .08], WK, 6)
        for r in range(3): w = (G - A3) / 3; o = A3 + w * (r + .5); L_ = G if n.z else A3 + .02; b.round_box(tuple(n * o + Y * (y - .02)), tuple(abs(x) * 2 * L_ + abs(z) * (w - .015) + (.12 if q == 1 else 0) for q, (x, z) in enumerate(zip(u, n))), .02, shade(PLANK, .12 * (H(3, r) - .5)), 1)
        b.beam(n * G - u * (G + .06) + Y * (y - .06), n * G + u * (G + .06) + Y * (y - .06), .16, .24, WK)
def railing(b):
    G = 2.94; y = H3 + .04
    for u, n in SIDES:
        rails(b, n * G - u * G, n * G + u * G, y, .92, 15, (WHITE, REDC), .2); b.round_box(tuple(n * G + Y * (y + .98)), tuple(abs(x) * (2 * G + .2) + abs(z) * .16 + (.09 if q == 1 else 0) for q, (x, z) in enumerate(zip(u, n))), .03, WK, 1)
        flower_box(b, n * (G + .16) + Y * (y + .3), u, n, 1.6, 3)
    for sx in (-1, 1):
        for sz in (-1, 1): b.lathe((sx * G, y, sz * G), [(.1, 0), (.1, .95), (.13, 1.0), (.13, 1.08), (.06, 1.14), (.1, 1.24), (.07, 1.34), (0, 1.38)], WK, 10)
def clockwall(b):
    y0, y1 = H3, H4; b.box((0, (y0 + y1) / 2, 0), (2 * A3, y1 - y0, 2 * A3), BLUE)
    for sx in (-1, 1):
        for sz in (-1, 1): b.lathe((sx * A3, y0, sz * A3), [(.2, 0), (.2, .3), (.15, .36), (.14, 3.4), (.2, 3.5), (.22, 3.7), (.2, 4.2)], WHITE, 12); [b.lathe((sx * A3, y0, sz * A3), [(.15, q - .04), (.18, q), (.15, q + .04)], GOLD, 12) for q in (.4, 3.36)]
    for u, n in SIDES:
        c = n * A3
        for s in (-1, 0, 1): panel(b, c + u * s * 1.12 + Y * (y0 + .55), u, n, 1.05, .9, WHITE, light(BLUE, .12), .07, .05); rosette(b, c + u * s * 1.12 + Y * (y0 + .55) + n * .05, u, n, .17, GOLD, REDC, 8)
        # a cornice in three steps
        for q, (o, h, col) in enumerate(((.12, .14, WHITE), (.26, .12, light(BLUE, .1)), (.42, .16, WHITE))): b.round_box(tuple(n * (A3 + o / 2) + Y * (y1 - .3 + .14 * q)), tuple(abs(x) * (2 * A3 + 2 * o) + abs(z) * o + (h if i == 1 else 0) for i, (x, z) in enumerate(zip(u, n))), .03, col, 1)
        for s in range(9): b.round_box(tuple(n * (A3 + .17) + u * (-1.76 + .44 * s) + Y * (y1 - .42)), (.13, .16, .13), .02, GOLD, 1)
def dials(b, faces=4):
    R, cy = 1.36, H3 + 2.52
    for u, n in SIDES[:faces]:
        c = n * (A3 + .02) + Y * cy; P_ = lambda a, r, o: c + (u * math.sin(a) + Y * math.cos(a)) * r + n * o
        grid(b, [[P_(math.tau * k / 40, r, o) for k in range(40)] for r, o in ((R + .2, 0), (R + .2, .08), (R + .1, .15), (R, .1), (R - .02, .05))], GOLD, True)
        b._emit([P_(math.tau * k / 40, R, .045) for k in range(40)], [tuple(range(40))], DIAL, True); grid(b, [[P_(math.tau * k / 40, r, .052) for k in range(40)] for r in (R * .66, R * .63)], BLUE, True); grid(b, [[P_(math.tau * k / 40, r, .052) for k in range(40)] for r in (R * .985, R * .96)], BLUE, True)
        for k in range(12):
            a = math.tau * k / 12; m = .05 if k % 3 else .08; t = u * math.cos(a) - Y * math.sin(a); r0, r1 = R * .7, R * .93; b._emit([P_(a, r0, .056) - t * m * .5, P_(a, r0, .056) + t * m * .5, P_(a, r1, .056) + t * m, P_(a, r1, .056) - t * m], [(0, 1, 2, 3)], BLUE if k % 3 else REDC, True)
        for k in range(16): a = math.tau * k / 16; t = u * math.cos(a) - Y * math.sin(a); b._emit([P_(a, .2, .055) - t * .07, P_(a, .2, .055) + t * .07, P_(a, R * (.56 if k % 2 == 0 else .42), .055)], [(0, 1, 2)], GOLD if k % 2 == 0 else hexc('#f3d58a'), True)
        for a, ln, w in ((-1.05, .78, .075), (.95, 1.12, .055)):
            d = u * math.sin(a) + Y * math.cos(a); t = u * math.cos(a) - Y * math.sin(a); b.sweep([c + d * -.2 + n * .1, c + n * .1, c + d * ln * .6 + n * .1, c + d * ln * .78 + n * .1, c + d * ln + n * .1], [w * .9, w * .6, w * .7, w * 1.6, .008], [.018] * 5, hexc('#26303c'), 4)
        b.sphere(tuple(c + n * .11), .1, GOLD, 6, 10)
def belfry(b):
    y0, y1 = H4, H5; b.box((0, y0 + .08, 0), (2 * A4 + .3, .18, 2 * A4 + .3), WL)
    for sx in (-1, 1):
        for sz in (-1, 1): b.round_box((sx * A4, (y0 + y1) / 2, sz * A4), (.36, y1 - y0, .36), .05, WHITE, 2); b.round_box((sx * A4, y0 + .5, sz * A4), (.46, .14, .46), .03, GOLD, 1)
    for u, n in SIDES:
        rails(b, n * A4 - u * (A4 - .2), n * A4 + u * (A4 - .2), y0 + .16, .6, 8, (WHITE, BLUE), .18); b.beam(n * A4 - u * A4 + Y * (y0 + .8), n * A4 + u * A4 + Y * (y0 + .8), .12, .12, WHITE)
        for s in (-1, 1): arch(b, tuple(n * A4 + u * s * (A4 - .16) + Y * (y1 - .95)), tuple(u * -s), 1.35, .82, .12, .16, WHITE)
        b.beam(n * A4 - u * (A4 + .1) + Y * (y1 - .08), n * A4 + u * (A4 + .1) + Y * (y1 - .08), .26, .22, WK)
def bell(b):
    y = H5 - .42; b.beam(V(-A4, y + .12, 0), V(A4, y + .12, 0), .2, .2, WK); b.round_box((0, y + .0, 0), (.7, .24, .24), .05, WD, 1)
    b.lathe((0, y - 1.45, 0), [(0, 1.32), (.16, 1.32), (.3, 1.24), (.38, 1.05), (.42, .7), (.5, .38), (.66, .16), (.72, .04), (.7, 0), (.6, .02), (.4, .5), (0, .9)], hexc('#d9a23f'), 20)
    for q, r in ((.13, .69), (.3, .565), (.98, .4)): b.lathe((0, y - 1.45, 0), [(r - .02, q - .03), (r + .025, q), (r - .02, q + .03)], light(GOLD, .1), 20)
    b.sweep([V(0, y - .5, 0), V(0, y - 1.35, 0)], [.03, .035], [.03, .035], IRON, 6); b.sphere((0, y - 1.46, 0), .11, IRON, 6, 9)
SW = lambda t: .55 * t + .45 * t * t
E_ = 2.55
def spire_at(i, u, t): uu, n = SIDES[i]; k = t * .97; return n * E_ * (1 - k) + uu * E_ * (1 - k) * (2 * u - 1) + Y * (H5 + (TIP - H5) * SW(k))
def rafters(b):
    for i, (u, n) in enumerate(SIDES):
        for q in (0, .25, .5, .75, 1): b.sweep([spire_at(i, q if q in (0, 1) else lerp3(.5, q, 1), t) for t in (0, .25, .5, .75, .98)], [.07] * 5, [.07] * 5, WL, 5)
        for t in (.02, .3, .55, .78): b.beam(spire_at(i, 0, t), spire_at(i, 1, t), .1, .1, WD)
def roofing(b, part):
    """A third of the slates."""
    a, e = part / 3, (part + 1) / 3
    for i, (u, n) in enumerate(SIDES):
        nn = (spire_at(i, 1, .3) - spire_at(i, 0, .3)).cross(spire_at(i, .5, .5) - spire_at(i, .5, .1)).normalized(); nn = nn if nn.dot(n) > 0 else -nn
        f = lambda x, t: spire_at(i, x, a + (e - a) * t)
        m = 4; grid(b, [[f(x, k / m) for x in (0, 1)] for k in range(m + 1)], dark(SLATE, .3)); tiles(b, f, nn, 'slate', SLATE, 80 + i + part * 7, th=lambda t: .02)
    if part == 0:
        for u, n in SIDES: b.beam(n * E_ - u * E_ + Y * (H5 - .02), n * E_ + u * E_ + Y * (H5 - .02), .14, .16, GOLD); [b.lathe(tuple(n * E_ + u * (-2.2 + .55 * k) + Y * (H5 - .32)), [(0, 0), (.05, .06), (.03, .16), (.05, .2), (0, .24)], GOLD, 6) for k in range(9)]
    if part == 1:
        for i, (u, n) in enumerate(SIDES): p = spire_at(i, .5, .3); dormer(b, p - n * .1, n, SLATE, SLATE, 'slate', WHITE, 8 + i, .8, .7)
    if part == 2: [ridge_caps(b, spire_at(i, 0, t0) , spire_at(i, 0, t1), light(SLATE, .1), i, .1) for i in range(4) for t0, t1 in ((0, .3), (.3, .6), (.6, .93))]
def vane(b): b.lathe((0, TIP - .35, 0), [(.18, 0), (.2, .1), (.08, .3), (.17, .5), (.17, .62), (.06, .75), (0, .8)], GOLD, 10); weathercock(b, V(0, TIP + .35, 0))
def climb(b):
    """The ladder up the back to the gallery, in its hoops."""
    for s in (-1, 1): b.beam(V(s * .27, 0, 2.6), V(s * .27, H3 + 1.05, 2.6), .06, .08, WK)
    for i in range(33): y = .3 + i * .3; b.cyl((-.27, y, 2.6), (.27, y, 2.6), .024, .024, WL, 6)
    for y in (1.6, 4.4, 7.2): [b.beam(V(s * .27, y, 2.6), V(s * .27, y, 2.0), .05, .05, IRON) for s in (-1, 1)]
def square(b):
    """What the tower stands in: flags, lamps, benches, beds of flowers, bunting."""
    rnd = 0
    for i in range(-6, 6):
        for j in range(-6, 6):
            x, z = i * .92 + .46, j * .92 + .46
            if abs(x) < 2.5 and abs(z) < 2.5 or math.hypot(x, z) > 5.7: continue
            b.round_box((x, .02, z), (.88, .1, .88), .03, shade(mix(hexc('#cdbfa6'), STONE, H(i, j)), .1 * (H(j, i) - .5)), 1)
    for sx in (-1, 1):
        for sz in (-1, 1): at_(b, sx * 4.6, .05, sz * 4.6); lamp(b); b.pop()
        for k in range(18): a = k * 2.4; r = .1 + .055 * k ** .8; blossom(b, V(sx * 3.1 + math.cos(a) * r * 1.3, .42, -3.0 + math.sin(a) * r), V(math.cos(a) * .2, 1, math.sin(a) * .2).normalized(), .085, (REDC, WHITE, GOLD, hexc('#7d8fe0'))[k % 4], k)
        b.round_box((sx * 3.1, .2, -3.0), (1.5, .34, 1.0), .08, STONE, 2); b.lump((sx * 3.1, .34, -3.0), (.66, .14, .42), LEAFD, 3, 2, .12)
        a, c = V(sx * 2.9, H3 + .9, -2.9), V(sx * 4.6, 3.3, -4.6); m = 9; pts = [a.lerp(c, k / m) - Y * 1.1 * math.sin(math.pi * k / m) for k in range(m + 1)]; tube(b, pts, .014, ROPE, 4); [b._emit([pts[k].lerp(pts[k + 1], .2), pts[k].lerp(pts[k + 1], .8), pts[k].lerp(pts[k + 1], .5) - Y * .42], [(0, 1, 2)], (REDC, GOLD, WHITE, BLUE)[k % 4], True) for k in range(m)]
TOWER = [(0, .93, staked), (0, .62, pile)] + [(q, e, (lambda b, k=k: lift(b, k, (1.9, -1.9)[k % 2]))) for k, (q, e) in enumerate(((.01, .97), (.14, .955), (.27, .94), (.42, .91), (.55, .885), (.67, .86)))] \
    + [(q, e, (lambda b, k=k: hoist(b, k))) for k, (q, e) in enumerate(((.02, .14), (.14, .27), (.27, .42), (.42, .55), (.55, .67), (.67, .86)))] \
    + [(.04, 9, plinth), (.07, 9, lambda b: courses(b, 0)), (.1, 9, lambda b: courses(b, 1)), (.12, 9, doorway), (.16, 9, lambda b: courses(b, 2)), (.2, 9, lambda b: timbered(b, 0)), (.24, 9, lambda b: timbered(b, 1)), (.3, 9, gallery), (.35, 9, clockwall), (.46, 9, belfry), (.58, .72, rafters),
       (.62, 9, lambda b: roofing(b, 0)), (.67, 9, lambda b: roofing(b, 1)), (.72, 9, lambda b: roofing(b, 2)), (.76, 9, vane), (.8, 9, dials), (.84, 9, bell), (.9, 9, railing), (.945, 9, climb), (1, 9, square)]

# ------------------------------------------------------------------ the hot springs
WATER = hexc('#6fd0cf'); ROCKC = [hexc('#9a958c'), hexc('#8a857f'), hexc('#aba394'), hexc('#7f7b78')]
RX, RZ, WY = 3.15, 2.55, .62
RIM = lambda a, r=1.0: V(math.cos(a) * (RX + .22 * math.sin(3 * a + .6)) * r, 0, math.sin(a) * (RZ + .18 * math.sin(2 * a)) * r)
def dug(b):
    for k in range(26): a = math.tau * k / 26; b.lump(tuple(RIM(a, 1.22) + Y * .02), (.55, .28 + .12 * H(3, k), .45), hexc('#8a6446'), k, 1, .2)
    b._emit([RIM(math.tau * k / 24, 1.05) + Y * .06 for k in range(24)], [tuple(range(24))], hexc('#6e4c33'), True)
def bed_(b):
    b._emit([RIM(math.tau * k / 24, 1.05) + Y * .08 for k in range(24)], [tuple(range(24))], hexc('#b9ab90'), True)
    for k in range(110): a = k * 2.4; r = math.sqrt(k / 110) * .98; b.lump(tuple(RIM(a, r) + Y * .07), (.15, .05, .13), mix(hexc('#d8cbb0'), hexc('#8fa3a0'), H(9, k)), k, 1, .1)
def rim(b, part, of=6):
    for k in range(int(30 * part / of), int(30 * (part + 1) / of)):
        a = -math.pi / 2 + .28 + (math.tau - .56) * (k + .5) / 30; p = RIM(a, 1.1); s = .38 + .16 * H(5, k); b.lump(tuple(p + Y * .3), (s * 1.12, .48 + .16 * H(6, k), s), mix(ROCKC[k % 4], MossD, .25 * (H(7, k) > .55)), k, 2, .16, box=.35)
        q = RIM(a, 1.32); b.lump(tuple(q + Y * .08), (.3 + .1 * H(8, k), .26, .28), ROCKC[(k + 1) % 4], k + 50, 1, .2, box=.3)
        w = RIM(a, .93); b.round_box(tuple(w + Y * .13), (.5, .2, .5), .06, hexc('#b3a78f'), 1)
def steps_(b):
    for k in range(3): b.round_box((0, .1 + .19 * k, -RZ - 1.32 + .36 * k), (1.5, .2, .55), .05, shade(light(STONE, .08), .06 * (k % 2)), 2)
    for k in range(2): b.round_box((0, .42 - .2 * k, -RZ + .12 + .34 * k), (1.35, .18, .45), .05, shade(STONE, .05 * k), 2)
    for s in (-1, 1): b.lathe((s * .82, 0, -RZ - 1.2), [(.05, 0), (.045, 1.0), (.07, 1.04), (0, 1.12)], WK, 8); b.lathe((s * .82, .3, -RZ + .1), [(.05, 0), (.045, 1.1), (.07, 1.14), (0, 1.22)], WK, 8); b.sweep([V(s * .82, .96, -RZ - 1.2), V(s * .82, 1.36, -RZ + .1)], [.035] * 2, [.045] * 2, WL, 6)
OUT_ = [(0, .2, 3.9, 1.5, 1.2), (-1.6, .1, 3.7, 1.2, .95), (1.6, .1, 3.8, 1.25, 1.0), (.2, 1.3, 4.3, 1.35, 1.0), (-1.0, 1.1, 4.4, 1.0, 1.0), (1.2, 1.2, 4.5, 1.05, .95), (.0, 2.3, 4.8, 1.0, .8), (-.8, 2.0, 4.8, .7, .8), (.9, 2.1, 4.9, .7, .8), (-2.8, .0, 3.4, .8, .6), (2.7, 0, 3.5, .8, .65)]
def crag(b, part):
    for k, (x, y, z, r, h) in enumerate(OUT_):
        if k // 3 != part and not (part == 2 and k > 8): continue
        b.lump((x, y + h * .4, z + .2), (r, h * .95, r * .85), mix(ROCKC[k % 4], MossD, .12), k + 7, 2, .17, box=.4)
        if y + h > 1: b.lump((x + .1, y + h * 1.28, z + .25), (r * .7, h * .16, r * .55), mix(MossD, LEAF, .4), k + 90, 2, .12)
def upper(b):
    c = V(0, 1.72, 3.0)
    for k in range(11): a = math.tau * k / 11; b.lump(tuple(c + V(math.cos(a) * .92, -.04, math.sin(a) * .72)), (.3, .26, .28), ROCKC[k % 4], k + 30, 1, .18, box=.3)
    b.lump(tuple(c + V(0, -.62, .1)), (1.15, .62, .9), ROCKC[1], 5, 2, .14, box=.4); b._emit([c + V(math.cos(math.tau * k / 16) * .86, .06, math.sin(math.tau * k / 16) * .66) for k in range(16)], [tuple(range(16))], WATER, True)
def flume(b):
    """The water: from the rock into the upper basin, over its lip into the pool."""
    for p in ([V(0, 3.0, 4.0), V(0, 2.95, 3.72), V(0, 2.5, 3.5), V(0, 1.78, 3.42)], [V(0, 1.8, 2.35), V(0, 1.76, 2.12), V(0, 1.35, 1.95), V(0, WY, 1.9)]):
        g = [[Vector(q) + X * s * (.3 + .1 * i) + V(0, 0, -.05 * (1 - s * s)) for s in (-1, -.5, 0, .5, 1)] for i, q in enumerate(p)]; grid(b, g, light(WATER, .45), both=True)
def pool(b, y): b._emit([RIM(math.tau * k / 48, 1.02) + Y * y for k in range(48)], [tuple(range(48))], WATER, True)
def deck(b):
    for i in range(13): b.round_box((-4.65, .3, -2.9 + .46 * i), (2.1, .08, .43), .02, shade(PLANK, .16 * (H(2, i) - .5)), 1)
    for z in (-2.9, 0, 2.7): b.beam(V(-5.6, .18, z), V(-3.7, .18, z), .14, .16, WK); [b.round_box((x, .05, z), (.3, .3, .3), .05, STONE, 1) for x in (-5.5, -3.8)]
def posts_(b):
    for z in (-2.6, 2.4):
        for x in (-5.5, -3.75): b.lathe((x, .3, z), [(.12, 0), (.12, .2), (.085, .27), (.085, 1.9), (.12, 1.98), (.1, 2.1), (.1, 2.35)], WK, 10)
        b.beam(V(-5.75, 2.66, z), V(-3.45, 2.66, z), .16, .18, WK)
    for x in (-5.5, -3.75): b.beam(V(x, 2.62, -3.0), V(x, 2.62, 2.8), .16, .18, WK); [arch(b, (x, 1.95, z), (0, 0, s), .5, .55, .07, .09, WK) for z, s in ((-2.52, 1), (2.32, -1))]
def bathroof(b): b.stack.append(b.xf @ Matrix.Translation((-4.62, 0, 0))); swept(b, 1.65, 2.7, 1.35, -3.3, 3.1, 'shingles', hexc('#8f6a4c'), 21, .35); b.pop()
def bathhouse(b):
    for i in range(16): b.round_box((-5.55, 1.25, -2.4 + .3 * i), (.06, 1.8, .28), .012, shade(hexc('#5fa38f'), .14 * (H(7, i) - .5)), 1)
    b.round_box((-5.2, .74, -.1), (.5, .08, 3.6), .03, WL, 1); [b.round_box((-5.2, .52, z), (.4, .38, .1), .02, WD, 1) for z in (-1.7, -.1, 1.5)]
    for k in range(4): q = V(-5.2, .8, -1.5 + .42 * k); [b.round_box(tuple(q + Y * (.05 + .09 * j)), (.34, .085, .3), .035, (WHITE, hexc('#8fc6c8'), hexc('#f0b7a4'))[(j + k) % 3], 2) for j in range(3 - k % 2)]
    tube(b, [V(-5.46, 1.95, -2.2), V(-5.46, 1.95, 2.0)], .025, GOLD, 6)
    for k, c in enumerate((hexc('#e8857a'), WHITE, hexc('#6fb6c4'))): z = .4 + .62 * k; grid(b, [[V(-5.42 - .05 * s, 1.97 - .75 * t, z + .22 * q) for q in (-1, 0, 1)] for t, s in ((0, 0), (.5, .2), (1, 0))], c, both=True)
    bucket(b, V(-4.1, .34, 1.7), .19, .3); bucket(b, V(-4.45, .34, 2.05), .16, .26); b.stack.append(b.xf @ Matrix.Translation((-4.0, .34, -2.1))); barrel(b); b.pop()
    for z in (-2.6, 0, 2.4): tube(b, [V(-3.6, 2.58, z), V(-3.6, 2.3, z)], .012, IRON, 4); b.lathe((-3.6, 1.92, z), [(0, 0), (.1, .02), (.15, .1), (.15, .24), (.1, .34), (.04, .38)], hexc('#ffd98a'), 10); b.lathe((-3.6, 1.92, z), [(.06, -.03), (.12, -.01), (.12, .03)], REDC, 10)
def lanterns_(b):
    for x, z in ((3.9, -2.2), (3.7, 2.4), (-2.6, -3.7)):
        b.lathe((x, 0, z), [(.32, 0), (.34, .14), (.18, .2), (.14, .3), (.13, .85), (.26, .95), (.3, 1.02)], STONE, 8); b.round_box((x, 1.19, z), (.36, .34, .36), .03, hexc('#ffd98a'), 1); [b.round_box((x + sx * .19, 1.19, z + sz * .19), (.08, .36, .08), .02, STONE, 1) for sx in (-1, 1) for sz in (-1, 1)]; b.lathe((x, 1.36, z), [(.46, 0), (.44, .08), (.2, .26), (.1, .3), (.12, .4), (0, .48)], dark(STONE, .1), 8)
def green(b):
    t = V(4.3, 0, .6); b.limb([tuple(t), tuple(t + V(-.2, 1.0, 0)), tuple(t + V(-.7, 1.9, -.1)), tuple(t + V(-1.4, 2.6, -.2))], [.2, .16, .13, .08], WK, 8); b.limb([tuple(t + V(-.3, 1.3, 0)), tuple(t + V(.3, 2.2, .3)), tuple(t + V(.5, 2.8, .4))], [.12, .09, .06], WK, 7)
    for k, (x, y, z, r) in enumerate(((-1.6, 2.8, -.3, .85), (-.8, 3.2, .1, .95), (.4, 3.1, .5, .85), (-.3, 2.7, -.6, .7), (-2.2, 2.5, .1, .6))): b.lump(tuple(t + V(x, y, z)), (r, r * .62, r * .9), shade(hexc('#f3a9bf'), .12 * (H(2, k) - .5)), k, 2, .2); [blossom(b, t + V(x, y, z) + V(math.cos(q * 2.4) * r * .9, .3 * math.sin(q), math.sin(q * 2.4) * r * .85), V(math.cos(q * 2.4), .5, math.sin(q * 2.4)).normalized(), .11, (WHITE, hexc('#fbd3de'))[q % 2], q) for q in range(9)]
    for k in range(9): a = (-.9, -.7, .3, .55, .8, 2.3, 2.5, -2.3, -2.1)[k]; q = RIM(a, 1.5); [b.blade(tuple(q), tuple(q + V(math.cos(j * 1.1) * .5, .55 + .12 * (j % 2), math.sin(j * 1.1) * .5)), .13, shade(LEAF, .1 * (j % 3 - 1)), .3, 3) for j in range(6)]
    c = V(1.1, WY, -.4); b.lump(tuple(c + Y * .05), (.2, .12, .14), hexc('#f2c14e'), 1, 2, .04); b.sphere(tuple(c + V(.15, .22, 0)), .09, hexc('#f2c14e'), 7, 10); b.lump(tuple(c + V(.25, .2, 0)), (.06, .025, .05), hexc('#e8862e'), 1, 1, 0)
def shear(b):
    """Shear legs over the pool with a boulder in their sling, planks to it on trestles."""
    t = V(.4, 4.7, .3)
    for x, z in ((-2.9, -3.1), (3.6, -2.7), (.4, 4.3)): pole(b, (x, -.1, z), tuple(t + (V(x, 4.7, z) - t) * -.05), .085)
    lash(b, t - Y * .2, .16); lash(b, t - Y * .05, .15); b.lathe(tuple(t - Y * .55), [(.03, 0), (.13, .05), (.13, .2), (.03, .25)], IRON, 9); tube(b, [t - Y * .3, t - Y * 2.3], .02, ROPE, 5); tube(b, [t - Y * .5, V(-2.2, .7, -2.4)], .02, ROPE, 4)
    q = t - Y * 2.9; b.lump(tuple(q), (.5, .4, .44), ROCKC[0], 3, 2, .16, box=.35); [tube(b, [t - Y * 2.3, q + V(sx * .46, .05, sz * .1), q + V(sx * .1, -.42, 0)], .018, ROPE, 4) for sx, sz in ((-1, 1), (1, -1))]
def catwalk(b):
    for x0, z0, x1, z1 in ((-5.2, -4.2, 2.4, -4.2), (4.6, -3.4, 4.6, 2.6)):
        a, c = V(x0, .75, z0), V(x1, .75, z1); u = (c - a).normalized(); n = V(-u.z, 0, u.x)
        for r in (-1, 0, 1): b.sweep([a + n * r * .27, c + n * r * .27], [.125] * 2, [.03] * 2, shade(PLANK, .08 * r), 4)
        for k in range(4):
            p = a.lerp(c, (k + .2) / 3.4)
            for s in (-1, 1): pole(b, p + n * s * .55 - Y * .8, p + n * s * .3 - Y * .02, .045); pole(b, p + n * s * .3 - Y * .8, p + n * s * .4 + Y * .9, .04)
            pole(b, p - n * .5 - Y * .08, p + n * .5 - Y * .08, .045)
        for s in (-1, 1): pole(b, a + n * s * .4 + Y * .85, c + n * s * .4 + Y * .85, .035)
def stonepile(b):
    for k in range(9): b.lump((4.1 + .55 * (k % 3) - .2, .25 + .4 * (k // 6), -4.6 + .6 * (k // 3 % 2)), (.4, .3, .36), ROCKC[k % 4], k, 2, .16, box=.35)
    at_(b, -3.2, 0, -5.0, 1.2); barrow(b, WD); b.pop()
SPRINGS = [(0, .9, staked), (0, .7, stonepile), (.01, .8, catwalk), (.04, .6, shear), (.03, .2, dug), (.2, 9, bed_)] + [(.08 + .035 * k, 9, (lambda b, k=k: rim(b, k))) for k in range(6)] + [(.3, 9, steps_), (.35, 9, lambda b: crag(b, 0)), (.4, 9, lambda b: crag(b, 1)), (.45, 9, lambda b: crag(b, 2)), (.5, 9, upper), (.55, 9, flume),
    (.55, .6, lambda b: pool(b, .22)), (.6, .65, lambda b: pool(b, .42)), (.65, 9, lambda b: pool(b, WY)), (.7, 9, deck), (.75, 9, posts_), (.8, 9, bathroof), (.86, 9, bathhouse), (.92, 9, lanterns_), (1, 9, green)]

# ------------------------------------------------------------------ the fireworks' stand
CR = [hexc('#d9553f'), hexc('#f2c14e'), hexc('#5678a8'), hexc('#6fae5a'), hexc('#a77be0'), hexc('#f7f1e6')]
def rocket(b, p, s, k):
    c, c2 = CR[k % 6], CR[(k + 5) % 6]; p = Vector(p); tube(b, [p, p + Y * 1.5 * s], .014 * s, WL, 5); b.lathe(tuple(p + Y * .95 * s), [(.06 * s, 0), (.085 * s, .02 * s), (.085 * s, .5 * s), (.12 * s, .52 * s), (.06 * s, .68 * s), (0, .82 * s)], c, 9)
    for q in (.1, .26, .4): b.lathe(tuple(p + Y * (.95 + q) * s), [(.087 * s, -.03 * s), (.092 * s, 0), (.087 * s, .03 * s)], c2, 9)
def mortar(b, x, z, r, h, k):
    b.lathe((x, .56, z), [(r * 1.15, 0), (r * 1.15, .06), (r, .08), (r, h), (r * 1.12, h + .02), (r * 1.12, h + .08), (r * .82, h + .08), (r * .8, h * .5), (0, h * .5)], CR[k % 6], 14)
    for q in (.25, .7): b.lathe((x, .56, z), [(r + .005, h * q - .04), (r + .025, h * q), (r + .005, h * q + .04)], IRON, 14)
def fstage(b):
    for i in range(12): b.round_box((-2.75 + .5 * i, .5, .2), (.47, .09, 3.2), .02, shade(PLANK, .16 * (H(1, i) - .5)), 1)
    for x in (-2.8, -.95, .95, 2.8):
        for z in (-1.2, 1.6): b.round_box((x, .22, z), (.18, .5, .18), .03, WK, 1)
        b.beam(V(x, .4, -1.4), V(x, .4, 1.8), .12, .14, WK)
def fframe(b):
    for x in (-2.8, 0, 2.8): pole(b, (x, .5, 1.5), (x, 5.2, 1.5), .08); pole(b, (x, .1, 3.1), (x, 3.6, 1.55), .06); [lash(b, (x, y, 1.5), .09) for y in (1.9, 3.3, 4.7)]
    for y in (1.9, 3.3, 4.7): pole(b, (-3.2, y, 1.42), (3.2, y + .04, 1.42), .06)
    pole(b, (-2.8, .7, 1.56), (0, 3.2, 1.56), .045); pole(b, (2.8, .7, 1.56), (0, 3.2, 1.56), .045)
def frack(b, row): y = (.55, 1.9, 3.3)[row]; [rocket(b, (-2.5 + .38 * i, y - .1, 1.28), .72, i + row) for i in range(14) if abs(-2.5 + .38 * i) > .2]
def fsmall(b): [mortar(b, -2.3 + .52 * i, -.85, .13, .55, i) for i in range(10)]
def fmid(b): [mortar(b, -2.1 + .84 * i, -.2, .2, .8, i + 2) for i in range(6)]
def fbig(b): [mortar(b, x, .62, .34, 1.15, i + 1) for i, x in enumerate((-1.9, -.65, .65, 1.9))]
def fwheel(b, x, r):
    c = V(x, 5.3 if x else 5.9, 1.3); tube(b, [V(x, 4.6, 1.45), c], .06, WK); b.stack.append(b.xf @ Matrix.Translation(c) @ Matrix.Rotation(math.pi / 2, 4, 'X')); b.lathe((0, 0, 0), [(r - .05, -.03), (r, -.03), (r, .03), (r - .05, .03), (r - .05, -.03)], GOLD, 24); b.lathe((0, 0, 0), [(0, -.06), (.12, -.05), (.12, .05), (0, .06)], REDC, 10); b.pop()
    for k in range(8): a = math.tau * k / 8; d = V(math.cos(a), math.sin(a), 0); t = V(-math.sin(a), math.cos(a), 0); b.beam(c, c + d * r, .035, .035, WL); q = c + d * r; b.sweep([q - t * .17, q + t * .17], [.055] * 2, [.055] * 2, CR[k % 6], 7)
def fdress(b):
    for s in (-1, 1): pole(b, (s * 3.4, 0, -1.3), (s * 3.4, 4.6, -1.3), .06); b.sphere((s * 3.4, 4.65, -1.3), .11, GOLD, 6, 9)
    a, c = V(-3.4, 4.4, -1.3), V(3.4, 4.4, -1.3); m = 14; pts = [a.lerp(c, k / m) - Y * .9 * math.sin(math.pi * k / m) for k in range(m + 1)]; tube(b, pts, .014, ROPE, 4); [b._emit([pts[k].lerp(pts[k + 1], .12), pts[k].lerp(pts[k + 1], .88), pts[k].lerp(pts[k + 1], .5) - Y * .42], [(0, 1, 2)], CR[k % 6], True) for k in range(m)]
    b.stack.append(b.xf @ Matrix.Translation((-3.6, 0, -.2))); barrel(b); b.pop(); crate(b, (3.65, .3, .3), .8, .6, .55, WL); [rocket(b, (3.45 + .13 * k, .3, .3 + .1 * (k % 2)), .6, k) for k in range(4)]
FIRE = [(0, 9, fstage), (0, 9, fframe), (.05, 9, fsmall), (.15, 9, lambda b: frack(b, 0)), (.3, 9, fmid), (.4, 9, lambda b: frack(b, 1)), (.55, 9, fbig), (.65, 9, lambda b: frack(b, 2)), (.75, 9, fdress), (.85, 9, lambda b: (fwheel(b, -2.8, .62), fwheel(b, 2.8, .62))), (1, 9, lambda b: fwheel(b, 0, .95))]

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); VIEW, SHARE = VIEW.split(':'); SHARE = float(SHARE)
    sc = sketch_scene('ProjectLook', (60, 60, 16), (0.36, 0.55, 0.22), 'Grass')
    for i, (q, e, fn) in enumerate({'tower': TOWER, 'back': TOWER, 'gallery': TOWER, 'springs': SPRINGS, 'fireworks': FIRE}[VIEW]):
        if q <= SHARE < e: b = FB(); fn(b); b.build('piece%d' % i, 0); print(i, fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'tower': ((0, 0, 11), (12, 25, 6), 32), 'back': ((0, 0, 11), (-15, -30, 9), 32), 'gallery': ((0, 0, 12.2), (6, 12, 14), 32), 'springs': ((-.4, 0, 1.0), (4.5, 11.5, 5.8), 30), 'fireworks': ((0, 0, 2.7), (4, 11, 3.4), 30)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
