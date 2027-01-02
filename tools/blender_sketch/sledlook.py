# The sled run (Sledding/): the sled with its curled runners; Signe's place by the finish, a log shed open to the run with sleds on its wall, its
# gables great runners that curl up over the eaves, a fire basket with log seats, the board with the best times between two runners; the finish,
# two runners five metres tall with a chequered cloth between them; the start, the same but lower with a rope of pennants; a pair of flags; a
# ramp of packed snow on logs; the wands and lanterns along the edges. Game metres, y up. The place is in its own frame: -z looks at the run,
# +x is toward the finish. The game's is Sledding/SledMeshes.cs.
# Headless: blender -b --factory-startup --python tools/blender_sketch/sledlook.py -- OUT.png VIEW SAMPLES W H
#   VIEW: sled, place, shed, finish, start, flags, ramp
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'archerylook.py').read().rsplit('if bpy.app.background:', 1)[0])
SNOW, PACKED, TEAL, MADDER, INK, ICE = hexc('#eef3f8'), hexc('#b8c9dd'), hexc('#2f7f8f'), hexc('#c8473a'), hexc('#31405e'), hexc('#bcdcf0')
def smooth(P, n):
    out = []; m = len(P) - 1
    for i in range(n + 1):
        t = i / n * m; k = min(m - 1, int(t)); f = t - k; a, c = P[k], P[k + 1]; p0, p3 = P[max(0, k - 1)], P[min(m, k + 2)]
        out.append(.5 * ((2 * a) + (c - p0) * f + (2 * p0 - 5 * a + 4 * c - p3) * f * f + (3 * a - p0 - 3 * c + p3) * f ** 3))
    return out

def runner(b, x, k=1., col=MADDER, shoe=True):
    """One runner of a sled, its front curled up (k: its size)."""
    P = smooth([V(x, .05, .62), V(x, .035, .2), V(x, .035, -.3), V(x, .07, -.52), V(x, .2, -.69), V(x, .36, -.71), V(x, .43, -.61), V(x, .37, -.54)], 26)
    n = len(P); w = [.036 - .008 * (i / n) for i in range(n)]; d = [.055 - .02 * (i / n) for i in range(n)]
    b.sweep(P, w, d, col, 8)
    if shoe: b.sweep([p + V(0, -.032, 0) for p in P[:15]], [.03] * 15, [.01] * 15, hexc('#8d949f'), 6)
    b.sphere(P[-1], .034, GILT, 7, 10)

def star6(b, c, u, v, n, r, col, t=.006):
    for k in range(3):
        a = math.pi * k / 3; d = u * math.cos(a) + v * math.sin(a); b.beam(c - d * r + n * t, c + d * r + n * t, r * .22, .008, col)
        for s in (-1, 1):
            e = c + d * (s * r * .62) + n * t
            for q in (-1, 1): w = u * math.cos(a + q * .9) + v * math.sin(a + q * .9); b.beam(e, e + w * (s * r * .3), r * .14, .007, col)

def sled(b, col=MADDER, pad=TEAL):
    for s in (-1, 1):
        runner(b, s * .24, 1, col)
        for z in (.44, .0, -.38): b.sweep([V(s * .24, .06, z), V(s * .235, .14, z), V(s * .22, .225, z)], [.022, .017, .024], [.03, .02, .03], LIGHT, 7)
        b.round_box((s * .236, .165, .03), (.018, .075, .84), .008, col, 1)
        for z in (.22, -.19): star6(b, V(s * .247, .165, z), V(0, 0, 1), V(0, 1, 0), V(s, 0, 0), .032, CHALK, .002)
    for z in (.44, .0, -.38): b.round_box((0, .225, z), (.53, .035, .05), .012, OAK, 1)
    for i in range(5): x = (i - 2) * .092; b.round_box((x, .254, .05 - .012 * abs(i - 2)), (.078, .024, 1.14 - .05 * abs(i - 2)), .01, shade(BARE, .1 * (H(i, 3) - .5)), 1)
    b.cyl(V(-.27, .33, -.7), V(.27, .33, -.7), .02, .02, OAK, 8)                                   # the bar between the curls, the feet against it
    b.round_box((0, .293, .24), (.4, .062, .52), .028, pad, 3)
    for z in (.03, .45): b.round_box((0, .293, z), (.408, .066, .03), .012, GILT, 1)
    for s in (-1, 1): b.sphere((s * .1, .3, -.7), .026, GILT, 6, 9)
    P = smooth([V(-.2, .34, -.69), V(-.17, .42, -.45), V(-.09, .5, -.2), V(0, .52, -.12), V(.09, .5, -.2), V(.17, .42, -.45), V(.2, .34, -.69)], 18); b.sweep(P, [.009] * 19, [.009] * 19, CHALK, 5)

def great(b, x, h, side, col=MADDER, w=.2):
    """A runner stood on end, curling over at the top toward the middle (side: where that is)."""
    P = smooth([V(x, -.5, 0), V(x, h * .35, 0), V(x, h * .7, 0), V(x + side * .1, h * .88, 0), V(x + side * .55, h * 1.0, 0), V(x + side * 1.1, h * .97, 0), V(x + side * 1.3, h * .86, 0), V(x + side * 1.08, h * .79, 0)], 30); n = len(P)
    b.sweep(P, [w * (1 - .45 * i / n) for i in range(n)], [w * .62 * (1 - .35 * i / n) for i in range(n)], col, 8)
    b.sweep([p + (P[min(n - 1, i + 1)] - P[max(0, i - 1)]).normalized().cross(V(0, 0, 1)) * (-side * w * .66 * (1 - .4 * i / n)) for i, p in enumerate(P)][4:], [.05] * (n - 4), [w * .5 * (1 - .35 * i / n) for i in range(4, n)], GILT, 6)
    b.sphere(P[-1], w * .62, GILT, 8, 12)
    for i in range(5): y = h * (.1 + .12 * i); b.round_box((x, y, 0), (w * 1.62, .1, w * 1.16), .03, CHALK if i % 2 else INK, 1)
    for s in (-1, 1): star6(b, V(x, h * .66, s * w * .6), V(1, 0, 0), V(0, 1, 0), V(0, 0, s), w * .62, CHALK, .01)
    i = int(n * .66); b.round_box(P[i] + V(side * .15, w * .62, 0), (.95, .16, w * 1.3), .07, SNOW, 3)
    b.sphere((x, 0, 0), w * 2.1, SNOW, 6, 12)

def bunting(b, a, c, sag, n, cols, size=.34):
    P = [a.lerp(c, i / n) - V(0, sag * math.sin(math.pi * i / n), 0) for i in range(n + 1)]; b.sweep(P, [.018] * (n + 1), [.018] * (n + 1), CHALK, 5)
    for i in range(n):
        m = (P[i] + P[i + 1]) / 2; d = (P[i + 1] - P[i]) * .44; col = cols[i % len(cols)]; o = V(0, 0, .03 * (H(i, 7) - .5))
        for s in (-1, 1): t = V(0, 0, .004 * s); q = [m - d + t, m + d + t, m - V(0, size, 0) + o + t]; b._emit(q, [(0, 1, 2) if s > 0 else (2, 1, 0)], col if s > 0 else dark(col, .1), False)

def hang(b, p, k=1.):
    b.cyl(p + V(0, .1, 0) * k, p + V(0, .24, 0) * k, .13 * k, .03 * k, IRON, 8); b.round_box(p, (.16 * k, .22 * k, .16 * k), .03, hexc('#ffd59a'), 1); b.round_box(p - V(0, .13 * k, 0), (.2 * k, .035 * k, .2 * k), .01, IRON, 1)

def finish(b, hw=7.4):
    H_ = 5.4
    for s in (-1, 1):
        great(b, s * hw, H_, -s, w=.26); hang(b, V(s * (hw - 1.06), H_ * .79 - .5, 0), 1.25); b.cyl(V(s * (hw - 1.06), H_ * .79, 0), V(s * (hw - 1.06), H_ * .79 - .22, 0), .012, .012, IRON, 5)
        log_(b, (s * hw, .2, 0), (s * (hw + 1.0), -.4, .9), .09, 4); log_(b, (s * hw, 1.9, .1), (s * (hw + .5), -.4, 1.5), .09, 5)
    y = H_ * .84; n = 28; rows = 3; c = .36
    def at(i, j): t = i / n; x = lerp(-hw + .1, hw - .1, t); return V(x, y - .3 * math.sin(math.pi * t) - j * c, .07 * math.sin(t * 19) * (j / rows) + .02)
    b.sweep([at(i, 0) for i in range(n + 1)], [.03] * (n + 1), [.03] * (n + 1), CHALK, 6)
    for s in (-1, 1):
        for i in range(n):
            for j in range(rows):
                o = V(0, 0, .004 * s); q = [at(i, j) + o, at(i + 1, j) + o, at(i + 1, j + 1) + o, at(i, j + 1) + o]; col = (CHALK if (i + j) % 2 else INK); b._emit(q, [(0, 1, 2, 3) if s < 0 else (3, 2, 1, 0)], col, True)
    bunting(b, at(0, rows), at(n, rows), .3, 30, [MADDER, HONEY, TEAL], .26)
    # the bell one hears who is down first by
    b.round_box((0, y + .12, 0), (1.1, .16, .2), .05, OAK, 2); b.lathe((0, y - .32, .0), [(.24, 0), (.2, .06), (.15, .2), (.12, .32), (0, .37)], GILT, 16); b.round_box((0, y + .23, 0), (1.14, .09, .26), .04, SNOW, 2)

def start(b, hw=5.6):
    H_ = 3.5
    for s in (-1, 1): great(b, s * hw, H_, -s, TEAL, .2); hang(b, V(s * (hw - .84), H_ * .79 - .42, 0), 1.); b.cyl(V(s * (hw - .84), H_ * .79, 0), V(s * (hw - .84), H_ * .79 - .2, 0), .01, .01, IRON, 5)
    bunting(b, V(-hw + .1, H_ * .8, 0), V(hw - .1, H_ * .8, 0), .35, 24, [MADDER, CHALK, TEAL, HONEY], .34)

def flag(b, side, col):
    """One flag of a pair: side is where the other is not."""
    b.sweep([V(0, -.4, 0), V(0, 1.0, 0), V(0, 2.1, 0)], [.03, .026, .02], [.03, .026, .02], CHALK, 7)
    for i in range(4): b.cyl(V(0, .3 + .42 * i, 0), V(0, .48 + .42 * i, 0), .034, .033, col, 8)
    b.sphere((0, 2.14, 0), .05, GILT, 7, 10); n = 7; g = []
    for i in range(n + 1): t = i / n; h = .62 * (1 - t) + .02; o = .06 * math.sin(t * 5); g.append((V(side * (.02 + .86 * t), 2.04 - .1 * t, o), V(side * (.02 + .86 * t), 2.04 - .1 * t - h, o)))
    for s in (-1, 1):
        for i in range(n): q = [g[i][0], g[i + 1][0], g[i + 1][1], g[i][1]]; q = [p + V(0, 0, .004 * s) for p in q]; b._emit(q, [(0, 1, 2, 3) if s * side < 0 else (3, 2, 1, 0)], (CHALK if 2 <= i < 4 else col), True)
    b.sphere((0, 0, 0), .17, SNOW, 4, 9)

def ramp(b, L_=7., HI=1.25, HW_=3.2):
    """A ramp, its lip at z = -L_ (the way one goes is -z)."""
    lift = lambda t: HI * t * (.45 + .55 * t); n = 14; m = 10
    g = [[V(lerp(-HW_, HW_, i / m), lift(j / n) + .02 - (.1 if i in (0, m) else 0), -L_ * j / n) for j in range(n + 1)] for i in range(m + 1)]; grid(b, g, lambda i, j: mix(SNOW, PACKED, .75 if 1 < i < m - 2 else .2), both=False)
    for s in (-1, 1):
        for k in range(4):
            r = .15; y = .12 + .29 * k; t0 = next((t / 60 for t in range(61) if lift(t / 60) > y + .1), None)
            if t0 is not None: log_(b, (s * (HW_ - .02), y, -L_ * t0), (s * (HW_ - .02), y, -L_ - .12), r, 11 + k + s)
        b.sweep([V(s * HW_, -.4, -L_ + .05), V(s * HW_, 2.3, -L_ + .05)], [.06, .05], [.06, .05], CHALK, 8); [b.cyl(V(s * HW_, 1.35 + .3 * i, -L_ + .05), V(s * HW_, 1.5 + .3 * i, -L_ + .05), .064, .062, MADDER, 9) for i in range(3)]; b.sphere((s * HW_, 2.36, -L_ + .05), .09, GILT, 7, 10)
    for k in range(4): log_(b, (-HW_ - .1, .14 + .29 * k, -L_ + .02), (HW_ + .1, .14 + .29 * k, -L_ + .02), .15, 21 + k)
    for k in range(3):
        z = -2.1 - 1.55 * k
        for s in (-1, 1): q = [V(0, lift((-z + .5) / L_) + .035, z - .5), V(s * 1.1, lift(-z / L_ * 1 - .03) + .035, z + .25), V(s * 1.1, lift((-z - .45) / L_) + .035, z + .62), V(0, lift((-z + .05) / L_) + .035, z - .1)]; b._emit(q, [(0, 1, 2, 3) if s < 0 else (3, 2, 1, 0)], MADDER, False)

def wand(b, lantern=False):
    b.sweep([V(0, -.3, 0), V(.01, .7, 0), V(.05, 1.5 if not lantern else 1.75, 0)], [.022, .018, .012], [.022, .018, .012], BARK, 6)
    if lantern: b.sweep([V(.05, 1.75, 0), V(.12, 1.9, 0), V(.28, 1.88, 0)], [.016, .014, .01], [.016, .014, .01], BARK, 6); hang(b, V(.28, 1.62, 0), .9)
    else: b.cyl(V(.03, 1.12, 0), V(.04, 1.3, 0), .03, .028, MADDER, 7); b._emit([V(.05, 1.3, .003), V(.3, 1.2, .003), V(.05, 1.12, .003)], [(0, 1, 2), (2, 1, 0)], MADDER, False)

def shed(b):
    """Open to the run (-z): from x = -2.7 to 2.7, z = 2.9 to 6."""
    X, Z0, Z1 = 2.7, 3.1, 6.0
    for k in range(10):
        y = .13 + .245 * k
        log_(b, (-X - .25, y, Z1), (X + .25, y, Z1), .135, k)
        for s in (-1, 1): log_(b, (s * X, y + .12, Z1 + .25), (s * X, y + .12, Z0 - .2), .13, 20 + k + s)
    b.round_box((0, .04, 4.5), (5.2, .1, 2.9), .03, OAK, 1)
    for i in range(18): b.round_box((-2.45 + .288 * i, .1, 4.5), (.27, .035, 2.86), .01, shade(LIGHT, .16 * (H(i, 4) - .5)), 1)
    ey, rz, ry, fz, bz = 2.62, 4.5, 3.85, 2.5, 6.5
    # the roof: shakes under a thick quilt of snow, icicles along the front
    def roof(x, t): z = lerp(fz, rz, t) if t <= 1 else lerp(rz, bz, t - 1); y = lerp(ey, ry, t) if t <= 1 else lerp(ry, ey + .05, t - 1); return V(x, y, z)
    for s, (a, c) in enumerate(((0, 1), (2, 1))):
        for r in range(6):
            for i in range(16):
                f = r / 6; p = roof(lerp(-X - .5, X + .5, (i + .5 + .25 * (r % 2)) / 16.25), a + (c - a) * (f + .09)); q = roof(0, c) - roof(0, a); q.normalize(); up = V(0, 1, 0) - q * q.y; up.normalize(); w = V(1, 0, 0)
                b.stack.append(b.xf @ Matrix.Translation(p + up * (.03 + .012 * (i % 2)))); b.beam(V(0, 0, 0) - q * .22, q * .22, .36, .035, shade(DARK, .2 * (H(i, r) - .4))); b.pop()
    m, n = 22, 12; g = []
    for i in range(m + 1):
        row = []
        for j in range(n + 1):
            t = .1 + 1.8 * j / n; x = lerp(-X - .42, X + .42, i / m); e = min(1, min(i, m - i) / 1.6, min(j, n - j) / 1.3); p = roof(x, t); row.append(p + V(0, .03 + (.24 + .07 * math.sin(i * 1.1 + j) + .06 * H(i, j)) * math.sqrt(max(0, e)), 0))
        g.append(row)
    grid(b, g, lambda i, j: SNOW, both=True)
    for i in range(26): x = lerp(-X - .4, X + .4, (i + .5 * H(i, 2)) / 26); l = .12 + .38 * H(i, 9) ** 2; b.cyl(V(x, ey + .02, fz + .02), V(x, ey - l, fz + .02), .03, .002, ICE, 6)
    for s in (-1, 1):
        # the gable: a runner that curls up over the eaves
        P = smooth([V(s * (X + .5), ey + .15, bz + .1), V(s * (X + .5), ry - .12, rz + .1), V(s * (X + .5), ry + .1, rz - .05), V(s * (X + .5), ey + .72, fz + .9), V(s * (X + .5), ey + .05, fz + .05), V(s * (X + .5), ey - .12, fz - .45), V(s * (X + .5), ey + .12, fz - .85), V(s * (X + .5), ey + .48, fz - .78), V(s * (X + .5), ey + .5, fz - .5)], 30)
        b.sweep(P, [.05] * 31, [.13 - .003 * i for i in range(31)], MADDER, 8); b.sweep([p + V(s * .045, 0, 0) for p in P], [.018] * 31, [.05 - .001 * i for i in range(31)], GILT, 6); b.sphere(P[-1], .11, GILT, 8, 12)
        post(b, s * 2.55, Z0 - .2, 2.6, .1)
        b.sweep([V(s * 2.55, 1.8, Z0 - .2), V(s * 2.3, 2.25, Z0 - .2), V(s * 1.85, 2.5, Z0 - .2)], [.06] * 3, [.06] * 3, OAK, 7)
    b.round_box((0, 2.56, Z0 - .2), (5.5, .18, .2), .04, OAK, 2); bunting(b, V(-2.4, 2.46, Z0 - .33), V(2.4, 2.46, Z0 - .33), .16, 14, [MADDER, CHALK, TEAL, HONEY], .24)
    # sleds on the back wall, a bench, the waxing table
    for i, (c, p) in enumerate(((TEAL, MADDER), (HONEY, INK), (MADDER, TEAL))):
        b.stack.append(b.xf @ Matrix.Translation((-1.5 + 1.5 * i, 1.32, 5.72)) @ Matrix.Rotation(math.pi / 2, 4, 'X') @ Matrix.Rotation(0, 4, 'Y')); sled(b, c, p); b.pop()
    b.round_box((-1.9, .5, 4.1), (.5, .06, 1.7), .02, BARE, 1); [b.round_box((-1.9, .28, z), (.4, .4, .08), .02, OAK, 1) for z in (3.45, 4.75)]
    b.round_box((1.9, .88, 4.2), (.7, .07, 1.5), .02, BARE, 1); [b.cyl(V(x, .1, z), V(x, .86, z), .045, .04, DARK, 8) for x in (1.65, 2.15) for z in (3.6, 4.8)]
    for i in range(4): b.cyl(V(1.75 + .09 * i, .915, 3.7 + .1 * (i % 2)), V(1.75 + .09 * i, 1.02 + .04 * (i % 3), 3.7 + .1 * (i % 2)), .04, .036, [CREAM, HONEY, MADDER, TEAL][i], 9)
    b.lathe((1.95, .915, 4.5), [(0, 0), (.13, 0), (.17, .1), (.15, .2), (.06, .24), (0, .25)], hexc('#c9794a'), 12)

def basket(b):
    """The fire: an iron basket on a stone."""
    b.lathe((0, -.1, 0), [(0, 0), (.72, 0), (.68, .2), (.5, .26), (0, .26)], STONE_ if 'STONE_' in globals() else hexc('#8f8a80'), 12)
    for k in range(10): a = math.tau * k / 10; d = V(math.cos(a), 0, math.sin(a)); b.sweep([V(0, .16, 0) + d * .3, V(0, .42, 0) + d * .4, V(0, .72, 0) + d * .5], [.02] * 3, [.02] * 3, IRON, 6)
    for y, r in ((.4, .4), (.68, .49)): P = [V(r * math.cos(math.tau * i / 20), y, r * math.sin(math.tau * i / 20)) for i in range(21)]; b.sweep(P, [.022] * 21, [.022] * 21, IRON, 6)
    for i in range(6): a = i * 1.05; log_(b, (.28 * math.cos(a), .35 + .07 * i, .28 * math.sin(a)), (-.28 * math.cos(a), .42 + .07 * i, -.28 * math.sin(a)), .07, i)
    for i in range(7): a = i * .9; b.lathe((.2 * math.cos(a), .6, .2 * math.sin(a)), [(.12, 0), (.14, .12), (.07, .3 + .2 * H(i, 3)), (0, .5 + .3 * H(i, 3))], [HONEY, hexc('#ff9a3c'), hexc('#ffd35a')][i % 3], 7)

def times(b):
    """The board with the best times, its front at -z."""
    for s in (-1, 1): great(b, s * 1.25, 2.75, -s, TEAL, .09)
    b.round_box((0, 1.3, .03), (2.3, 1.7, .07), .02, DARK, 1); b.round_box((0, 1.2, -.02), (2.1, 1.38, .05), .008, SLATE, 1); b.round_box((0, 2.06, -.03), (2.0, .25, .06), .03, MADDER, 2); b.round_box((0, .44, -.03), (2.4, .09, .12), .02, OAK, 1)
    star6(b, V(0, 2.42, -.02), V(1, 0, 0), V(0, 1, 0), V(0, 0, -1), .17, GILT, .0); b.round_box((0, 2.23, 0), (2.1, .09, .16), .04, SNOW, 2)

def seat(b, seed): log_(b, (-.8, .22, 0), (.8, .22, 0), .22, seed); b.round_box((0, .44, 0), (1.3, .05, .34), .02, hexc('#d8cdb8'), 2)

def place(b):
    def put(f, x, z, yaw=0, *a): b.stack.append(b.xf @ Matrix.Translation((x, 0, z)) @ Matrix.Rotation(yaw, 4, 'Y')); n0 = sum(len(f) - 2 for f in b.f); f(b, *a); b.pop(); print(f.__name__, sum(len(f) - 2 for f in b.f) - n0)
    shed(b); put(basket, -4.6, -1.2); put(seat, -6.3, -.9, math.pi / 2 - .2, 5); put(seat, -4.9, .7, .2, 8); put(times, 5.1, .6, -.5)
    put(sled, 2.4, -2.6, .5, TEAL, MADDER); put(sled, .9, -3.2, .15, MADDER, TEAL); put(sled, -1.2, -3.0, -.3, HONEY, INK)
    for i in range(20): a = math.tau * H(i, 51); r = 7.5 + 3 * H(i, 52); b.sphere((r * math.cos(a), -.05, r * math.sin(a)), .25 + .3 * H(i, 53), SNOW, 5, 10)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('Sled', (.1, .1, .1), (.86, .9, .95), 'Snow'); b = FB()
    if VIEW == 'sled': sled(b)
    elif VIEW in ('place', 'shed'): place(b)
    elif VIEW == 'finish': finish(b)
    elif VIEW == 'start': start(b)
    elif VIEW == 'flags':
        for i, c in enumerate((MADDER, TEAL)):
            for s in (-1, 1): b.stack.append(b.xf @ Matrix.Translation((s * 2, 0, -5 * i))); flag(b, s, c); b.pop()
        for i in range(4): b.stack.append(b.xf @ Matrix.Translation((4.5, 0, 2 - 3 * i))); wand(b, i == 1); b.pop()
    elif VIEW == 'ramp': ramp(b)
    print(sum(len(f) - 2 for f in b.f), 'triangles'); b.build(VIEW, 0)
    # (the sketches' ground is at y = 0 already)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'sled': ((0, 0, .2), (1.7, 1.9, 1.2), 42), 'place': ((0, -1.2, 1.2), (4, 15, 5.2), 32), 'shed': ((0, -4, 1.6), (.8, 4.4, 2.0), 30), 'finish': ((0, 0, 2.6), (3, 15, 3), 30), 'start': ((0, 0, 1.6), (2, 11, 2), 30), 'flags': ((.5, 2, 1), (1.5, -6.5, 2.4), 32), 'ramp': ((0, 4, .6), (7, -3.5, 3.6), 30)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
