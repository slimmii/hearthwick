# Hearthwick's town wall (game metres, y up, fronts at -z), the big thing Hearthwick builds together: honey coloured stone in courses
# with a walk on top behind a parapet, planks out over the town on brackets, a flower box here and there; round towers where it
# bends (some with a tiled hat, some open with a fire basket); and a gatehouse on every road, its doors always open: an arch under a
# timbered room between two hatted drums. The way it runs, the ground, the lots and the roads come from the game's world (a JSON
# the route finder writes). Headless:
#   blender -b --factory-startup --python tools/blender_sketch/citywall.py -- OUT.png VIEW SAMPLES W H GROUND.json
#   VIEW: town, gate, inside, walk, tower (several with commas: OUT_view.png)
import sys, os, math, json
import numpy as np
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'projectlook.py').read().rsplit('if bpy.app.background:', 1)[0])
def other(name, cut):      # another sketch's shapes, their names kept apart from these
    q = {'__name__': 'sketch', '__file__': S + name}; exec(open(S + name).read().rsplit(cut, 1)[0], q); return q
HONEY = [hexc(c) for c in ('#e0c391', '#d3b27e', '#ead2a6', '#c7a272', '#dcbc8a', '#cdb594')]; CORE = hexc('#a68a62'); CAP = hexc('#f0ddb8')
TILE = hexc('#cf5a40'); TIMB = hexc('#6f4a30'); FLAG = [hexc('#c8413a'), hexc('#2f5d7c')]
WALK, TH, PAR = 5.2, 2.2, .46                   # how high one walks over the ground, how thick the wall is, and its parapet
UP = V(0, 1, 0)

def rb(b, c, u, n, size, r, col, seg=1):        # a rounded box on a face: along u, up, out n
    b.stack.append(b.xf @ Matrix.Translation(Vector(c)) @ Matrix((u, n.cross(u), n)).transposed().to_4x4()); b.round_box((0, 0, 0), size, r, col, seg); b.pop()
def cross(n): return V(n.z, 0, -n.x)
def face_stones(b, at, L_, y0, y1, seed, skip=None, wmin=.55, wmax=1.15, h=.46, moss=1.0):
    """Cut stone in courses over a face: at(s, y) -> (point, along, out); y0(s), y1(s): foot and top; moss low down."""
    r = 0
    lo = min(y0(s) for s in (0, L_ / 2, L_)); hi = max(y1(s) for s in (0, L_ / 2, L_)); R = int((hi - lo) / h) + 1
    for r in range(R):
        s = -.4 * H(seed, r); k = 0
        while s < L_ - .02:
            w = wmin + (wmax - wmin) * H(seed + r * 31, k); a, e = max(0, s), min(L_, s + w); s += w; k += 1
            if e - a < .12: continue
            m = (a + e) / 2; ya, yb = lo + r * h, lo + (r + 1) * h; top = y1(m)
            if yb < y0(m) or ya > top - .06: continue
            yb = min(yb, top)
            if skip and skip(m, (ya + yb) / 2): continue
            sd = seed * 7 + r * 71 + k * 3; c = shade(HONEY[int(H(sd, 1) * 6) % 6], (H(sd, 2) - .5) * .12); up = (ya - y0(m))
            if up < 1.1 and H(sd, 3) < .5 * moss * (1 - up / 1.2): c = mix(c, MossD, .15 + .3 * H(sd, 4))
            p, u, n = at(a, ya); pillow(b, p + u * .012, u, UP, n, e - a - .024, yb - ya - .024, .055 + .05 * H(sd, 5), c, sd, .04, .012)

def merlon(b, c, u, n, w, seed):
    """One stands on the parapet's sill at c: stone, a slanting cap over it."""
    for r in range(2):
        t = .5 + (.12 if (r + seed) % 2 else -.12)
        for q, e in ((0, t), (t, 1)): rb(b, c + UP * (.21 + .42 * r) + u * w * ((q + e) / 2 - .5), u, n, (w * (e - q) - .015, .405, PAR), .05, shade(HONEY[int(H(seed, r * 2 + (q > 0)) * 6) % 6], .14 * (H(seed, 2 + r) - .5)), 1)
    rb(b, c + UP * .87, u, n, (w + .1, .08, PAR + .14), .025, CAP, 1)
    for s in (-1, 1):       # a little roof of tiles
        lo, hi = c + UP * .9 + n * s * (PAR / 2 + .13), c + UP * 1.17; sl = (hi - lo).normalized(); nn = u.cross(sl) if u.cross(sl).y > 0 else sl.cross(u)
        for r in range(2):
            m = 4 + r % 2
            for i in range(m):
                x0, x1 = -w / 2 - .08 + (w + .16) * max(0, i - .5 * (r % 2)) / 4, -w / 2 - .08 + (w + .16) * min(4, i + 1 - .5 * (r % 2)) / 4; q = lo + sl * (.09 + .17 * r) + nn * (.03 + .02 * r) + u * (x0 + x1) / 2
                b.stack.append(b.xf @ Matrix.Translation(q) @ Matrix((u, u.cross(nn) * -1, nn)).transposed().to_4x4()); b.round_box((0, 0, 0), (x1 - x0 - .012, .23, .05), .018, tile_colour(TILE, 'rooftiles', seed + s, i, r * .5, q), 1); b.pop()
    b.sweep([c + UP * 1.2 - u * (w / 2 + .1), c + UP * 1.22, c + UP * 1.2 + u * (w / 2 + .1)], [.05, .055, .05], [.05, .055, .05], dark(TILE, .1), 6)

def curtain(b, A, C, yA, yC, ground, inn, seed, extra=()):
    """A stretch of wall from A to C (P: x, z on its middle), walked at height yA to yC; inn: toward the town."""
    d = V(C.x - A.x, 0, C.z - A.z); L_ = d.length; u = d / L_; n = -inn; base = V(A.x, 0, A.z); yw = lambda s: yA + (yC - yA) * s / L_
    gr = lambda s, o: ground(base.x + u.x * s + n.x * o, base.z + u.z * s + n.z * o)
    h = TH / 2; m = max(2, int(L_ / 2)); bat = .32
    for i in range(m):
        s0, s1 = L_ * i / m, L_ * (i + 1) / m; q = lambda s, o, y: base + u * s + n * o + UP * y
        for o, sg in ((h, 1), (-h, -1)):
            f0, f1 = gr(s0, o) - .8, gr(s1, o) - .8; b.quad(q(s0, o, f0), q(s1, o, f1), q(s1, o, yw(s1) - .02), q(s0, o, yw(s0) - .02), CORE)
        b.quad(q(s0, -h, yw(s0) - .02), q(s1, -h, yw(s1) - .02), q(s1, h, yw(s1) - .02), q(s0, h, yw(s0) - .02), CORE)
    # the faces: stones, a battered foot outside, a band where one walks
    face_stones(b, lambda s, y: (base + u * s + n * h + UP * y, u, n), L_, lambda s: gr(s, h) - .3, lambda s: yw(s) - .1, seed)
    face_stones(b, lambda s, y: (base + u * s - n * h + UP * y, u, -n), L_, lambda s: gr(s, -h) - .3, lambda s: yw(s) - .3, seed + 5)
    k = max(1, round(L_ / 1.2))
    for i in range(k):
        s = L_ * (i + .5) / k; g = min(gr(s, h + .3), gr(s, h)); w = L_ / k - .03; c = HONEY[int(H(seed + 9, i) * 6) % 6]
        for q in range(2): rb(b, base + u * s + n * (h + .02) + UP * (g + .1 + .5 * q), u, n, (w, .48, .62 - .26 * q), .08, mix(shade(c, -.06), MossD, .4 * H(seed + 3, i + q) ** 2), 1)
        rb(b, base + u * s + n * (h + .08) + UP * (yw(s) - .02), u, n, (w + .02, .2, .36), .05, shade(CAP, .06 * (H(seed, i) - .5)), 1)
        for t in (-.25, .25): rb(b, base + u * (s + t * w) + n * (h + .1) + UP * (yw(s) - .27), u, n, (.2, .3, .28), .05, shade(c, -.08), 1)
    # the parapet: a sill of stone, merlons with tiled caps
    k = max(2, round(L_ / 1.75)); w = L_ / k
    for i in range(k):
        s = w * (i + .5); c = base + u * s + n * (h - PAR / 2 + .12); y = yw(s)
        rb(b, c + UP * (y + .42), u, n, (w + .01, .86, PAR), .03, shade(HONEY[i % 6], -.03), 1); rb(b, c + UP * (y + .87), u, n, (w - .02, .1, PAR + .12), .03, CAP, 1)
        merlon(b, c + UP * (y + .9), u, n, w * .58, seed * 3 + i)
    # the walk: flags, and planks on brackets out over the town, a rail
    k = max(1, round(L_ / .8))
    for i in range(k):
        s = L_ * (i + .5) / k; y = yw(s)
        for q in range(2): rb(b, base + u * s + n * (.2 - .82 * q) + UP * y, u, n, (L_ / k - .02, .1, .8), .03, shade(mix(hexc('#cdbfa6'), STONE, .5 * H(seed + i, q)), .1 * (H(q, i + seed) - .5)), 1)
    k = max(1, round(L_ / .3)); OUT_ = h + .62
    for i in range(k): s = L_ * (i + .5) / k; rb(b, base + u * s - n * (h + .16) + UP * (yw(s) + .04), u, n, (L_ / k - .015, .06, 1.0), .015, shade(PLANK, .18 * (H(seed + 2, i) - .5)), 1)
    k = max(1, round(L_ / 2.3))
    for i in range(k + 1):
        s = min(max(L_ * i / k, .1), L_ - .1); q = base + u * s + UP * yw(s)
        b.beam(q - n * (h - .1) - UP * .09, q - n * OUT_ - UP * .09, .14, .16, TIMB); b.sweep([q - n * h - UP * .95, q - n * (h + .22) - UP * .6, q - n * (OUT_ - .1) - UP * .16], [.06, .075, .06], [.06, .075, .06], TIMB, 6)
        b.lathe(tuple(q - n * (OUT_ - .06)), [(.06, 0), (.06, .12), (.045, .18), (.055, .5), (.04, .8), (.07, .9), (.07, 1.0), (.045, 1.05), (.06, 1.12), (0, 1.18)], TIMB, 8)
    e0, e1 = base - n * (OUT_ - .06) + UP * yA, base + u * L_ - n * (OUT_ - .06) + UP * yC
    for y, r in ((.94, .045), (.5, .03)): tube(b, [e0 + UP * y, e1 + UP * y], r, WL if y > .9 else TIMB, 6)
    rnd = [H(seed, 60 + i) for i in range(8)]
    for t in (.3, .72):
        if L_ > 9 and rnd[int(t * 5)] < .75: s = L_ * t; flower_box(b, base + u * s - n * (OUT_ + .02) + UP * (yw(s) + .56), -u, -n, 1.5, seed + int(t * 9))
    # slits, ivy or roses, a banner
    for t in ((.28, .72) if L_ > 14 else (.5,)):
        s = L_ * t; q = base + u * s + n * (h + .1) + UP * (yw(s) - 2.1); rb(b, q, u, n, (.5, 1.3, .1), .04, CAP, 1); box3(b, q + n * .05, u, n, .12, .95, .03, hexc('#3a3028'))
    if L_ > 8 and rnd[1] < .7: s = L_ * (.12 + .7 * rnd[2]); vine(b, lambda x, s=s: (base + u * (s + x) + n * (h + .06) + UP * gr(min(max(s + x, 0), L_), h), u, n), 0, .05 * (rnd[3] - .5), 4.3, seed + 7, lambda x, y: 0 < s + x < L_ and y < 4.7, .16 if rnd[4] < .5 else .0, 2.6)
    if L_ > 8 and rnd[5] < .6: s = L_ * (.15 + .6 * rnd[6]); vine(b, lambda x, s=s: (base + u * (s + x) - n * (h + .06) + UP * gr(min(max(s + x, 0), L_), -h), u, -n), 0, .04, 3.6, seed + 17, lambda x, y: 0 < s + x < L_ and y < 4.2, .2, 2.2)
    if L_ > 14 and rnd[7] < .5: banner(b, base + u * L_ * .5 + n * (h + .16) + UP * (yw(L_ / 2) - .5), u, n, .95, 2.7, FLAG[seed % 2])

def banner(b, p, u, n, w, ln, col):
    """Hearthwick's own: a flame on a hearth stone, a gilt edge, two tails."""
    b.beam(p - u * (w / 2 + .15) + n * .12, p + u * (w / 2 + .15) + n * .12, .05, .05, TIMB); [b.sphere(tuple(p + u * s * (w / 2 + .17) + n * .12), .05, GOLD, 5, 8) for s in (-1, 1)]
    f = lambda x, y, o=0: p + u * x * w / 2 - UP * y * ln + n * (.13 + .035 * math.sin(y * 7 + x) + o); m = 9
    for o, k, c in ((0, 1, GOLD), (.008, .86, col)):
        g = [[f(x * k, y * (.985 if o else 1), o) for x in (-1, -.5, 0, .5, 1)] for y in [.86 * i / m for i in range(m + 1)]]; grid(b, g, c, False, True)
        for s in (-1, 1): b._emit([f(0, .86, o), f(s * k, .86, o), f(s * k * .55, 1.0 if not o else .975, o)], [(0, 1, 2)], c, True)
    fl = lambda pts, c, o: b._emit([f(x, y, o) for x, y in pts], [tuple(range(len(pts)))], c, True)
    y0 = .42; fl([(-.42, y0 + .1), (.42, y0 + .1), (.5, y0 + .16), (-.5, y0 + .16)], hexc('#f4ead6'), .016)
    fl([(-.3, y0 + .08), (-.42, y0), (-.24, y0 - .1), (-.2, y0 - .03), (0, y0 - .24), (.13, y0 - .08), (.22, y0 - .14), (.42, y0), (.3, y0 + .08)], hexc('#f2a13c'), .02); fl([(-.14, y0 + .08), (-.17, y0 + .01), (0, y0 - .11), (.17, y0 + .01), (.14, y0 + .08)], hexc('#ffe08a'), .026)

def hat(b, r, y0, y1, seed, col=TILE, kind='rooftiles', flag=0):
    """A round tower's hat of tiles, flaring at the eave, a gilt ball and a pennant on it."""
    prof = [(r * (1 - t) ** 1 * .82 + r * .18 * (1 - t) ** 5, y0 + (y1 - y0) * t) for t in [i / 9 for i in range(9)]] + [(.1, y1 - .12)]; rows = []
    b.lathe((0, 0, 0), [(max(.02, q - .05), y - .03) for q, y in prof] , dark(col, .35), 28); b.lathe((0, 0, 0), [(r - .7, y0 + .12), (r - .06, y0 - .1), (r + .02, y0 - .04), (r + .02, y0 + .04)], TIMB, 28)
    for i in range(len(prof) - 1):
        (r0, a0), (r1, a1) = prof[i], prof[i + 1]; m = max(1, round(math.hypot(r1 - r0, a1 - a0) / .42)); rows += [(lerp3(r0, r1, q / m), lerp3(a0, a1, q / m), lerp3(r0, r1, (q + 1) / m), lerp3(a0, a1, (q + 1) / m)) for q in range(m)]
    for j, (r0, a0, r1, a1) in enumerate(rows):
        cnt = max(7, round(math.tau * r0 / .42)); sl = V(r1 - r0, a1 - a0, 0).normalized(); nn = V(sl.y, -sl.x, 0)
        for k in range(cnt):
            t0, t1 = math.tau * (k + .5 * (j % 2)) / cnt, math.tau * (k + 1 + .5 * (j % 2)) / cnt; c = tile_colour(col, kind, seed + j, k, j / len(rows), YD(t0) * r0 + Y * a0)
            f = lambda a, t, o: YD(a) * (lerp3(r0, r1, t) + nn.x * o) + Y * (lerp3(a0, a1, t) + nn.y * o); tm = (t0 + t1) / 2; g_ = .012 / max(.4, r0)
            P0 = [f(t0 + g_, 1.12, 0), f(t1 - g_, 1.12, 0), f(t1 - g_, .06, .07), f(tm, -.08, .085), f(t0 + g_, .06, .07)]; b._emit(P0, [tuple(range(5))], c, False)
            b.quad(P0[2], P0[3], f(tm, -.08, 0), f(t1 - g_, .06, 0), dark(c, .3)); b.quad(P0[3], P0[4], f(t0 + g_, .06, 0), f(tm, -.08, 0), dark(c, .3))
    b.lathe((0, y1 - .3, 0), [(.16, 0), (.2, .1), (.08, .25), (.17, .42), (.17, .52), (.05, .66), (.035, 1.9), (0, 1.95)], GOLD, 10)
    a, w = .7, FLAG[flag % 2]; m = 8; g = [[V(math.cos(a), 0, math.sin(a)) * (.04 + 1.5 * i / m) + V(-math.sin(a), 0, math.cos(a)) * .1 * math.sin(i * 1.1) * i / m + Y * (y1 + 1.5 - q * (1 - i / m) - .1 * i / m) for q in (0, .55)] for i in range(m + 1)]; grid(b, g, w, False, True)

def drum(b, r, ya, yb, seed, skip=None, bands=()):
    """A round tower's stones."""
    b.lathe((0, 0, 0), [(r - .02, ya), (r - .02, yb)], CORE, 32); L_ = math.tau * r
    face_stones(b, lambda s, y: (YD(s / r) * r + UP * y, V(-math.cos(s / r), 0, math.sin(s / r)), YD(s / r)), L_, lambda s: ya + .5, lambda s: yb, seed, skip, .4, .72)
    for y in bands: ring_stones(b, r + .16, y - .12, y + .12, max(10, round(L_ / .7)), .5, seed + int(y), [CAP] * 5, .1)
    for q in range(2): ring_stones(b, r + .34 - .16 * q, ya + .5 + .45 * q, ya + .97 + .45 * q, max(10, round(L_ / .85)), .6, seed + q, HONEY[:5], .5)

def tower_window(b, r, a, y, seed, w=.6, h=.95):
    n = YD(a); u = V(-math.cos(a), 0, math.sin(a)); window_dress(b, n * (r + .03) + UP * y, u, n, w, h, seed, hexc('#3f7f86') if seed % 2 else hexc('#b8483c'), True)
    for s in (-1, 1): rb(b, n * (r + .04) + u * s * (w / 2 + .07) + UP * (y + h / 2), u, n, (.13, h + .14, .14), .03, TIMB, 1)
    rb(b, n * (r + .06) + UP * (y + h + .1), u, n, (w + .4, .16, .2), .04, CAP, 1)
def door_hole(b, r, a, y):
    """Where the walk goes through a tower: an arch of stones round the dark."""
    n = YD(a); u = V(-math.cos(a), 0, math.sin(a)); c = n * (r + .05) + UP * y; O = [(-.62, 0), (.62, 0)] + [(.62 * math.cos(math.pi * k / 10), 1.55 + .62 * math.sin(math.pi * k / 10)) for k in range(11)]
    b._emit([c + n * .06 + u * x + UP * q for x, q in O], [tuple(range(13))], hexc('#4b382b'), True)
    for s in (-1, 1): [rb(b, c + u * s * .76 + UP * (.2 + .4 * k), u, n, (.3, .38, .36), .04, shade(CAP, .08 * (H(k, s + 3) - .5)), 1) for k in range(4)]
    for k in range(7): t = math.pi * (k + .5) / 7; e = u * math.cos(t) + UP * math.sin(t); rb(b, c + UP * 1.55 + e * .78, (u * -math.sin(t) + UP * math.cos(t)), n, (.36, .32, .36), .04, shade(CAP, .08 * (H(k, 9) - .5)), 1)

def hat_tower(b, foot, yw, doors, seed):
    """A tower with a room over the walk: a timbered top out on brackets, a tiled hat. doors: which ways the walk leaves it (angles)."""
    r = 2.75; top = yw + 2.9; near = lambda a: min(abs((a - d + math.pi) % math.tau - math.pi) for d in doors)
    drum(b, r, foot - 1, top, seed, lambda s, y: y > yw - .3 and y < yw + 2.3 and near(s / r) < .3, (yw - .1,))
    for d in doors: door_hole(b, r, d, yw + .02)
    # the room: a jettied ring of plaster and posts
    R, y0, y1 = r + .42, top, top + 2.15; K = 14; ring(b, y0 + .02, r - .1, .16, .62, TIMB, 28); b.lathe((0, 0, 0), [(R - .04, y0 + .1), (R - .04, y1)], PLASTER, 28)
    for k in range(K):
        a = math.tau * k / K; n = YD(a); b.beam(n * (R + .0) + UP * y0, n * (R + .0) + UP * y1, .17, .15, TIMB); b.sweep([n * (r + .04) + UP * (y0 - .75), n * (r + .2) + UP * (y0 - .4), n * (R - .02) + UP * (y0 - .06)], [.08, .1, .08], [.08, .1, .08], TIMB, 6)
        a2 = a + math.tau / K; e = YD(a2)
        if k % 2: s = 1 if k % 4 == 1 else -1; p, q = (n, e) if s > 0 else (e, n); b.beam(p * R + UP * (y0 + .2), q * R + UP * (y1 - .15), .12, .09, TIMB)
        else: tower_window(b, R * math.cos(math.pi / K), a + math.pi / K, y0 + .62, seed + k, .56, .85)
    for y in (y0 + .2, y1 - .06): ring(b, y, R - .05, .09, .12, TIMB, 28)
    for a in (1.0, 2.6, 4.2, 5.6):
        if near(a) > .5: n = YD(a); u = cross(n); q = n * (r + .06) + UP * (yw - 2.2); rb(b, q, u, n, (.46, 1.2, .12), .04, CAP, 1); box3(b, q + n * .065, u, n, .12, .86, .03, hexc('#3a3028'))
    hat(b, R + .55, y1 - .05, y1 + 5.2, seed, flag=seed)
def open_tower(b, foot, yw, seed, inn_a):
    """A broad one, open to the sky at the walk's own height: merlons round its outer side, a fire basket in its middle."""
    r = 2.95; drum(b, r, foot - 1, yw - .1, seed, None, (yw - .05,)); b.lathe((0, 0, 0), [(r + .1, yw - .1), (r + .1, yw + .04), (0, yw + .05)], hexc('#c4b79d'), 28)
    for i in range(3): [rb(b, YD(math.tau * k / (6 + 6 * i)) * (.5 + .85 * i) + UP * (yw + .05), cross(YD(math.tau * k / (6 + 6 * i))), YD(math.tau * k / (6 + 6 * i)), (.8, .06, .8), .03, shade(mix(hexc('#cdbfa6'), STONE, .4 * H(k, i)), .1 * (H(i, k) - .5)), 1) for k in range(6 + 6 * i)]
    K = 16
    for k in range(K):
        a = math.tau * k / K; da = abs((a - inn_a + math.pi) % math.tau - math.pi); n = YD(a); u = cross(n); c = n * (r - .1)
        if da < .95: continue
        if da < 1.45 : continue
        rb(b, c + UP * (yw + .42), u, n, (math.tau * r / K + .06, .9, PAR), .04, HONEY[k % 6], 1); rb(b, c + UP * (yw + .89), u, n, (math.tau * r / K + .06, .1, PAR + .12), .03, CAP, 1); merlon(b, c + UP * (yw + .92), u, n, .72, seed + k)
    for k in range(5):
        a = inn_a - .8 + 1.6 * k / 4; b.lathe(tuple(YD(a) * (r - .05) + UP * yw), [(.06, 0), (.045, .18), (.055, .5), (.04, .8), (.07, .9), (.07, 1.0), (0, 1.1)], TIMB, 8)
    tube(b, [YD(inn_a - .8 + 1.6 * k / 12) * (r - .05) + UP * (yw + .92) for k in range(13)], .045, WL, 6)
    b.lathe((0, yw, 0), [(.3, 0), (.34, .1), (.12, .2), (.09, .8), (.2, .92), (.42, 1.1), (.46, 1.3), (.4, 1.3), (.3, 1.1)], IRON, 12)
    for i in range(9): a = i * 2.1; b.sweep([D(a) * .22 + UP * (yw + 1.15), D(a) * .16 + UP * (yw + 1.5), D(a + .4) * .06 + UP * (yw + 1.75 + .35 * H(9, i))], [.1, .11, .005], [.07, .07, .005], (hexc('#ff9a3a'), hexc('#ffd24a'), hexc('#ff7a2a'))[i % 3], 6)
    for a in (1.0, 2.6, 4.2, 5.6): n = YD(a); u = cross(n); q = n * (r + .06) + UP * (yw - 2.2); rb(b, q, u, n, (.46, 1.2, .12), .04, CAP, 1); box3(b, q + n * .065, u, n, .12, .86, .03, hexc('#3a3028'))

GX, GR, GD = 4.75, 2.05, 2.4        # the gate's drums stand so far off the road's middle, their radius, half how deep the passage is
def gatehouse(b, foot, yw, seed):
    """Its front looks along -z, the wall runs along x; the road goes through under its middle at height 0 (foot: how deep it stands)."""
    hw = 2.75; sp = 2.7; rise = 1.75; F_ = V(0, 0, -1); ar = lambda x: sp + rise * math.sqrt(max(0, 1 - (x / hw) ** 2)); top = yw + .1
    # the block with the way through it: its two faces round the arch, the vault, the passage's sides
    for z, n in ((-GD, F_), (GD, Z)):
        u = X if n.z < 0 else -X; m = 16; xs = [-hw + 2 * hw * k / m for k in range(m + 1)]
        for k in range(m): b.quad(V(xs[k], ar(xs[k]), z), V(xs[k + 1], ar(xs[k + 1]), z), V(xs[k + 1], top, z), V(xs[k], top, z), CORE)
        for s in (-1, 1): b.quad(V(s * hw, -foot, z), V(s * (GX - .5), -foot, z), V(s * (GX - .5), top, z), V(s * hw, top, z), CORE)
        W_g = GX - .5; face_stones(b, lambda s, y, u=u, n=n, z=z: (V(0, y, z) + u * (s - W_g), u, n), 2 * W_g, lambda s: -.4, lambda s: top, seed + int(z), lambda s, y: abs(s - W_g) < hw + .5 and y < ar(min(hw, max(-hw, (s - W_g) * .86))) + .55, .4, .8, .4)
        for k in range(15):      # its arch: long and short stones, a key
            t = math.pi * (k + .5) / 15; ex, ey = math.cos(t), math.sin(t); p = V(ex * (hw + .24), sp + ey * (rise + .24), z); nrm = V(ex / hw, ey / rise, 0).normalized(); tan = V(-nrm.y, nrm.x, 0); key = k == 7
            rb(b, p + nrm * (.12 if key else 0) + n * .06, tan if n.z > 0 else -tan, n, (.6 if not key else .7, .56 if k % 2 else .48, .34 if not key else .5), .05, shade(CAP, .1 * (H(seed, k) - .5)), 1)
        for s in (-1, 1): [rb(b, V(s * (hw + .2), .25 + .5 * k, z) + n * .06, X, Z, (.5 if k % 2 else .7, .48, .34), .05, shade(CAP, .1 * (H(k, s + 5) - .5)), 1) for k in range(5)]
    m = 16
    for k in range(m): t0, t1 = math.pi * k / m, math.pi * (k + 1) / m; q = lambda t, z: V(math.cos(t) * hw, sp + math.sin(t) * rise, z); b.quad(q(t0, -GD), q(t1, -GD), q(t1, GD), q(t0, GD), shade(CORE, .1 * (H(k, 2) - .5)))
    for s in (-1, 1): b.quad(V(s * hw, -foot, -GD), V(s * hw, -foot, GD), V(s * hw, sp, GD), V(s * hw, sp, -GD), CORE); face_stones(b, lambda x, y, s=s: (V(s * hw, y, -GD + x), Z, X * -s), 2 * GD, lambda x: -.3, lambda x: sp, seed + 31 + s, None, .5, 1.0)
    # the portcullis, drawn up for good; its doors folded back against the passage, a garland on each
    for i in range(9): x = -2.4 + .6 * i; y = ar(x) - .02; b.box((x, y - .32, -GD + .75), (.1, 1.0, .1), dark(WD, .15)); b.lathe((x, y - .98, -GD + .75), [(0, -.16), (.07, 0), (.05, .1)], IRON, 5)
    b.box((0, sp + 1.05, -GD + .75), (4.5, .11, .13), dark(WD, .15))
    for s in (-1, 1):
        for i in range(5): z = -GD + 1.45 + .52 * i; h_ = 2.75 + .5 * math.sin(math.pi * (i + 1) / 6); b.round_box((s * (hw - .16), h_ / 2 + .06, z), (.12, h_, .5), .02, shade(WD, .16 * (H(i, s + 8) - .5)), 1)
        for y in (.7, 2.1): b.round_box((s * (hw - .25), y, -GD + 2.5), (.05, .13, 2.5), .02, IRON, 1); [rivet(b, V(s * (hw - .28), y, -GD + 1.45 + .52 * i), X * -s, .04, IRON) for i in range(5)]
        c = V(s * (hw - .3), 1.75, -GD + 2.5)
        for k in range(18): a = math.tau * k / 18; q = c + (Z * math.cos(a) + UP * math.sin(a)) * .34; b.lump(tuple(q), (.05, .085, .085), (LEAF, LEAFD)[k % 2], k, 0, .15); k % 3 == 0 and blossom(b, q - X * s * .06, X * -s, .07, ROSE[k % 3], k)
    # the two drums: they stand out before the wall and have hats of their own
    for s in (-1, 1):
        b.stack.append(b.xf @ Matrix.Translation((s * GX, 0, -1.15))); hi = yw + 4.3
        drum(b, GR, -foot, hi, seed + 40 + s, None, (yw - .05, hi - .1)); K = 12
        for k in range(K): n = YD(math.tau * k / K); b.sweep([n * (GR + .05) + UP * (hi - .8), n * (GR + .17) + UP * (hi - .45), n * (GR + .3) + UP * (hi - .1)], [.09, .11, .1], [.09, .11, .1], CAP, 6)
        tower_window(b, GR, s * .0, yw + 1.5, seed + s, .56, .95); tower_window(b, GR, -s * 1.15, yw + 1.5, seed + s + 4, .56, .95)
        for a in (0, -s * .95): n = YD(a); u = cross(n); q = n * (GR + .06) + UP * 1.7; rb(b, q, u, n, (.46, 1.1, .12), .04, CAP, 1); box3(b, q + n * .065, u, n, .12, .8, .03, hexc('#3a3028'))
        hat(b, GR + .62, hi, hi + 5.4, seed + 50 + s, flag=0 if s < 0 else 1); b.pop()
        banner(b, V(s * GX, yw + .1, -1.15 - GR - .16), X, F_, 1.05, 3.0, FLAG[0 if s < 0 else 1])
        wall_lantern(b, V(s * (hw + .28), 3.35, -GD - .2), X, F_); wall_lantern(b, V(s * (hw + .4), 3.2, GD + .16), -X, Z)
    # the room over the way: timber and plaster out on brackets, a tiled roof, windows both ways; the walk goes through it
    y0, y1 = top, top + 2.75; w, d0, d1 = GX - .9, -GD - .55, GD + .45; b.box((0, (y0 + y1) / 2, (d0 + d1) / 2), (2 * w, y1 - y0, d1 - d0), PLASTER)
    for z, n in ((d0, F_), (d1, Z)):
        for y, t in ((y0 + .1, .26), (y1 - .1, .2), (y0 + .88, .14)): b.beam(V(-w, y, z) + n * .03, V(w, y, z) + n * .03, t, .14, TIMB) if False else rb(b, V(0, y, z) + n * .04, X, Z, (2 * w + .1, t, .14), .03, TIMB, 1)
        for i in range(6): x = -w + 2 * w * i / 5; rb(b, V(x, (y0 + y1) / 2, z) + n * .05, X, Z, (.18, y1 - y0, .14), .03, TIMB, 1)
        for i in range(8): x = -w + .3 + (2 * w - .6) * i / 7; b.sweep([V(x, y0 - .7, z - n.z * .5), V(x, y0 - .4, z - n.z * .3), V(x, y0 - .04, z - n.z * .04)], [.08, .1, .08], [.08, .1, .08], TIMB, 6) if ar(min(hw, abs(x))) < y0 - .5 else None
        for i in (0, 2, 4): x = -w + 2 * w * (i + .5) / 5; window_dress(b, V(x, y0 + .98, z) + n * .06, X if n.z < 0 else -X, n, .74, 1.05, seed + i, hexc('#3f7f86'), True)
        for i in (1, 3): x = -w + 2 * w * (i + .5) / 5; [b.beam(V(x - s * .62, y0 + .95, z) + n * (.05 + .01 * s), V(x + s * .62, y1 - .2, z) + n * (.05 + .01 * s), .13, .09, TIMB) for s in (-1, 1)]
    # Hearthwick's arms over the arch
    q = V(0, top - .12, -GD - .72); sh = [(-.5, .42), (.5, .42), (.5, -.05), (.33, -.38), (0, -.62), (-.33, -.38), (-.5, -.05)]; sh = [(x * 1.35, y * 1.35) for x, y in sh]
    for k, o, c in ((1.18, 0, GOLD), (1, .04, FLAG[0])): b._emit([q + V(x * k, y * k, -o) for x, y in sh] + [q + V(x * k, y * k, .2) for x, y in sh], [tuple(range(7))] + [(i, (i + 1) % 7, 7 + (i + 1) % 7, 7 + i) for i in range(7)], c, False)
    for pts, c, o in (([(-.22, -.18), (-.3, 0), (-.17, .17), (-.13, .06), (0, .34), (.1, .1), (.17, .2), (.3, 0), (.22, -.18)], hexc('#f2a13c'), .05), ([(-.1, -.18), (-.12, -.05), (0, .12), (.12, -.05), (.1, -.18)], hexc('#ffe08a'), .06)): b._emit([q + V(x * 1.35, y * 1.35, -o) for x, y in pts], [tuple(range(len(pts)))], c, True)
    # the roof: its ridge along the wall, dormers to either side
    zc = (d0 + d1) / 2; half = (d1 - d0) / 2 + .55; hy = y1 + 3.0; L_ = w + .15; r0, r1 = V(-L_, hy, zc), V(L_, hy, zc)
    for s in (-1, 1):
        e0, e1 = V(-L_, y1 - .32, zc + s * half), V(L_, y1 - .32, zc + s * half); f = lambda x, t: e0.lerp(e1, x).lerp(r0.lerp(r1, x), t); n = V(0, half, s * 3.3).normalized()
        puff_sheet(b, f, 5, 8, dark(TILE, .35)); tiles(b, f, n, 'rooftiles', TILE, seed + 70 + s); rafter_tails(b, f, n, 2 * L_, TIMB, seed)
        dormer(b, f(.5, .32) + n * .1, V(0, 0, s), None, TILE, 'rooftiles', PLASTER, seed + 3)
    for s in (-1, 1): b._emit([V(s * w, y1 - .1, d0), V(s * w, y1 - .1, d1), V(s * w, hy - .1, zc)], [(0, 1, 2)], PLASTER, False)
    ridge_caps(b, r0 + UP * .2, r1 + UP * .2, dark(TILE, .1), seed)
def stairs(b, yw, seed, s=1):
    """Up to the walk along the wall's inner face (the wall's middle is z = 0, the town at +z), climbing toward x = 0 from s * its length."""
    n = 22; st = yw / n; go = .36; z = TH / 2 + .8
    for i in range(n):
        x = s * (.6 + go * (n - i - .5)); h_ = st * (i + 1); b.box((x, h_ / 2 - .4, z), (go, h_ + .75, 1.36), CORE); b.round_box((x, h_ - .05, z), (go + .05, .12, 1.48), .03, shade(CAP, .1 * (H(seed, i) - .5)), 1)
    ln = go * n; face_stones(b, lambda q, y: (V(s * (.6 + q), y, z + .68), X * s, Z), ln, lambda q: -.3, lambda q: yw * (1 - q / ln) - .12, seed, None, .4, .8, .4)
    b.box((0, yw / 2 - .4, z), (1.25, yw + .7, 1.36), CORE); face_stones(b, lambda q, y: (V(-.62 + q, y, z + .68), X, Z), 1.24, lambda q: -.3, lambda q: yw - .1, seed + 3, None, .4, .7, .4); b.round_box((0, yw, z), (1.3, .12, 1.5), .03, CAP, 1)
    for k in range(6): x = s * (.6 + ln * k / 5); y = yw * (1 - k / 5); b.lathe((x, y, z + .62), [(.055, 0), (.045, .2), (.055, .5), (.04, .8), (.07, .95), (0, 1.08)], TIMB, 8)
    tube(b, [V(s * .6, yw + .95, z + .62), V(s * (.6 + ln), .95, z + .62)], .045, WL, 6)

# ------------------------------------------------------------------ the town it goes round
class Land:
    def __init__(s, f):
        d = s.d = json.load(open(f)); s.R = d['R']; n = s.n = int(round(len(d['h']) ** .5)); h = np.array(d['h'], float).reshape(n, n); s.wet = h < -900
        lo = np.where(s.wet, np.nan, h)
        for _ in range(40):      # (the water's bed: a little under its banks)
            if not np.isnan(lo).any(): break
            q = np.pad(lo, 1, constant_values=np.nan); near = np.stack([q[:-2, 1:-1], q[2:, 1:-1], q[1:-1, :-2], q[1:-1, 2:]]); m = np.isnan(lo)
            with np.errstate(all='ignore'):
                import warnings; warnings.simplefilter('ignore'); lo = np.where(m, np.nanmin(near, 0), lo)
        s.h = np.where(s.wet, lo - .35, lo); s.h = np.nan_to_num(s.h)
        s.gates = []; s.nodes = []
    def __call__(s, x, z):
        fx = min(max((x + s.R) / 2, 0), s.n - 1.001); fz = min(max((z + s.R) / 2, 0), s.n - 1.001); i, j = int(fx), int(fz); a, c = fx - i, fz - j; h = s.h
        return float((h[j, i] * (1 - a) + h[j, i + 1] * a) * (1 - c) + (h[j + 1, i] * (1 - a) + h[j + 1, i + 1] * a) * c)
def seg_dist(X_, Z_, a, c):
    dx, dz = c[0] - a[0], c[1] - a[1]; L2 = dx * dx + dz * dz or 1e-9; t = np.clip(((X_ - a[0]) * dx + (Z_ - a[1]) * dz) / L2, 0, 1); return np.hypot(X_ - a[0] - t * dx, Z_ - a[1] - t * dz)

def ground_mesh(land, sc, step=.8, R=None):
    R = R or land.R - 2; m = int(2 * R / step) + 1; ax = np.linspace(-R, R, m); X_, Z_ = np.meshgrid(ax, ax); fx, fz = (X_ + land.R) / 2, (Z_ + land.R) / 2; i, j = np.minimum(fx.astype(int), land.n - 2), np.minimum(fz.astype(int), land.n - 2); a, c = fx - i, fz - j
    bil = lambda h: (h[j, i] * (1 - a) + h[j, i + 1] * a) * (1 - c) + (h[j + 1, i] * (1 - a) + h[j + 1, i + 1] * a) * c
    Y_ = bil(land.h); wet = bil(land.wet.astype(float)); rs = np.random.RandomState(3)
    def noise(k): g = rs.rand(int(2 * R / k) + 3, int(2 * R / k) + 3); px, pz = (X_ + R) / k, (Z_ + R) / k; p, q = px.astype(int), pz.astype(int); u, v = px - p, pz - q; u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v); return (g[q, p] * (1 - u) + g[q, p + 1] * u) * (1 - v) + (g[q + 1, p] * (1 - u) + g[q + 1, p + 1] * u) * v
    N1, N2, N3 = noise(14), noise(4), noise(1.3); C = np.zeros((m, m, 3)); lc = lambda h: np.array(hexc(h))
    mixn = lambda A, B, t: A + (B - A) * np.clip(t, 0, 1)[..., None]
    C[:] = lc('#79ab48'); C = mixn(C, lc('#95bf5a'), N1 * 1.1 - .2); C = mixn(C, lc('#5f9440'), (N2 - .5) * .9); C *= (1 + .1 * (N3 - .5))[..., None]
    for f in land.d['fields']:
        p = np.array(f); inside = np.ones_like(X_, bool); area = 0
        for k in range(4): a_, c_ = p[k], p[(k + 1) % 4]; inside &= ((c_[0] - a_[0]) * (Z_ - a_[1]) - (c_[1] - a_[1]) * (X_ - a_[0])) > 0
        e = p[1] - p[0]; e = e / np.hypot(*e); row = np.sin(((Z_ - p[0][1]) * e[0] - (X_ - p[0][0]) * e[1]) * 4.2); C = np.where(inside[..., None], mixn(np.broadcast_to(lc('#d9b95c'), C.shape), lc('#b4903f'), row * .5 + .5), C); Y_ += np.where(inside, .25 + .15 * row, 0)
    for r in land.d['roads']:
        q = np.full(X_.shape, 1e9)
        for a_, c_ in zip(r['p'], r['p'][1:]):
            if min(abs(a_[0]), abs(c_[0])) > R + 80 and a_[0] * c_[0] > 0: continue
            q = np.minimum(q, seg_dist(X_, Z_, a_, c_))
        near = np.hypot(X_, Z_) < 100; col = np.where(near[..., None], lc('#cbb795') * (1 + .16 * (N3 - .5))[..., None], lc('#c29a68') * (1 + .1 * (N3 - .5))[..., None]); C = mixn(C, col, (r['w'] / 2 + .35 + .5 * (N3 - .5) - q) / .5)
    C = mixn(C, lc('#d6cab0') * (1 + .16 * (N3 - .5))[..., None], (land.d['plaza'] + .2 - np.hypot(X_, Z_)) / .4)
    C = mixn(C, lc('#cdb98a'), wet * 5); C = mixn(C, lc('#5aa9c4'), (wet - .35) * 6)
    me = bpy.data.meshes.new('Land'); co = np.stack([X_, -Z_, Y_], -1).reshape(-1, 3); I = np.arange(m * m).reshape(m, m); F_ = np.stack([I[:-1, :-1], I[1:, :-1], I[1:, 1:], I[:-1, 1:]], -1).reshape(-1, 4)
    me.vertices.add(len(co)); me.vertices.foreach_set('co', co.ravel()); me.loops.add(F_.size); me.loops.foreach_set('vertex_index', F_.ravel()); me.polygons.add(len(F_)); me.polygons.foreach_set('loop_start', np.arange(0, F_.size, 4)); me.update(calc_edges=True)
    lin_ = np.where(C <= .04045, C / 12.92, ((np.clip(C, 0, 1) + .055) / 1.055) ** 2.4); ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); ca.data.foreach_set('color', np.concatenate([lin_, np.ones((m, m, 1))], -1).ravel()); me.polygons.foreach_set('use_smooth', np.ones(len(F_), bool))
    ob = bpy.data.objects.new('Land', me); sc.collection.objects.link(ob); me.materials.append(bpy.data.materials['Toon'])

def route(land):
    """The corners and gates in the order they come; a gate stands square to its road, a corner too near one gives way to it."""
    d = land.d; vs = [V(x, 0, z) for x, z in d['v']]; gates = []
    for a, c, k in d['runs']:
        if k != 'Road': continue
        m = V((a[0] + c[0]) / 2, 0, (a[1] + c[1]) / 2); best = min(((float(seg_dist(np.float64(m.x), np.float64(m.z), p, q)), p, q) for r in d['roads'] for p, q in zip(r['p'], r['p'][1:])), key=lambda t: t[0]); dr = V(best[2][0] - best[1][0], 0, best[2][1] - best[1][1]).normalized()
        p = V(best[1][0], 0, best[1][1]); m = p + dr * (m - p).dot(dr); gates.append((m, dr if dr.dot(m) > 0 else -dr))      # (outwards)
    items = []
    for i, v in enumerate(vs):
        items.append(('t', v)); c = vs[(i + 1) % len(vs)]
        for g in gates:
            t = (g[0] - v).dot((c - v).normalized())
            if 0 < t < (c - v).length and (v + (c - v).normalized() * t - g[0]).length < 1.5: items.append(('g', g))
    P_ = lambda g: [g[0] + cross(g[1]) * s * GX for s in (-1, 1)]
    keep = [it for it in items if it[0] == 'g' or all(min((it[1] - q).length for q in P_(g)) > 8.5 for g in gates)]; out = []
    for it in keep:
        if out and it[0] == 't' and out[-1][0] == 't' and (it[1] - out[-1][1]).length < 10.5: continue
        out.append(it)
    return out

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); land = Land(ARG[5]); g = land; import time; T0 = time.time(); VS = VIEW.split(',')
    sc = sketch_scene('CityWall', (1, 1, 1), (0.36, 0.55, 0.22), 'Grass'); tris = {}
    def make(name, fn, x=0, y=0, z=0, yaw=0):
        b = FB(); fn(b); o = b.build(name, x); o.location = (x, -z, y); o.rotation_euler = (0, 0, yaw); tris[name] = sum(len(f) - 2 for f in b.f); return o
    def again(o, x, y, z, yaw=0, s=1): q = bpy.data.objects.new(o.name, o.data); q.location = (x, -z, y); q.rotation_euler = (0, 0, yaw); q.scale = (s, s, s); sc.collection.objects.link(q); return q
    # ---- the wall
    way = route(land); N = len(way); walk = {}; ports = {}
    for i, (k, v) in enumerate(way):
        c = v if k == 't' else v[0]; walk[i] = g(c.x, c.z) + WALK if k == 'g' else max(g(c.x + math.cos(a) * 2, c.z + math.sin(a) * 2) for a in range(6)) + WALK
    inner = lambda p, u: (lambda n: n if n.dot(-p) > 0 else -n)(cross(u)); total = 0; lots = land.d['lots']; near = 9e9
    def port(i, to):
        k, v = way[i]
        if k == 't': return v
        q = [v[0] + cross(v[1]) * s * (GX - .3) for s in (-1, 1)]; return min(q, key=lambda p: (p - to).length)
    for i in range(N):
        j = (i + 1) % N; ci = way[i][1] if way[i][0] == 't' else way[i][1][0]; cj = way[j][1] if way[j][0] == 't' else way[j][1][0]; a, c = port(i, cj), port(j, ci); u = (c - a).normalized(); L0 = (c - a).length; total += L0
        for q in np.arange(0, L0, .5):
            p = a + u * float(q)
            for l in lots: near = min(near, math.hypot(max(0, l[0] - p.x, p.x - l[2]), max(0, l[1] - p.z, p.z - l[3])) - TH / 2 - .7)
        off = lambda k: 2.35 if way[k][0] == 't' else 1.6; A, C = a + u * off(i), c - u * off(j)
        make('curtain%d' % i, lambda b: curtain(b, A, C, walk[i], walk[j], g, inner((A + C) / 2, u), 11 + i * 3)); ports.setdefault(i, []).append(u); ports.setdefault(j, []).append(-u)
    hats = 0
    for i, (k, v) in enumerate(way):
        c = v if k == 't' else v[0]; low = min(g(c.x + math.cos(a) * 3, c.z + math.sin(a) * 3) for a in range(7))
        if k == 'g': y = g(c.x, c.z); yaw = math.atan2(-v[1].x, -v[1].z); make('gate%d' % i, lambda b: gatehouse(b, y - low + 1.2, WALK, 5 + i), c.x, y, c.z, yaw); near = min(near, *[math.hypot(max(0, l[0] - p.x, p.x - l[2]), max(0, l[1] - p.z, p.z - l[3])) - GR - .4 for l in lots for p in (c + cross(v[1]) * s * GX for s in (-1, 1))])
        else:
            nearg = min((v - q[1][0]).length for q in way if q[0] == 'g'); doors = [math.atan2(-u.x, -u.z) for u in ports[i]]; near = min(near, *[math.hypot(max(0, l[0] - v.x, v.x - l[2]), max(0, l[1] - v.z, v.z - l[3])) - 3.3 for l in lots])
            hats += 1; m = -(ports[i][0] + ports[i][1]); m = -v if m.length < .15 else (m if m.dot(-v) > 0 else -m)
            if hats % 2: make('hat%d' % i, lambda b: hat_tower(b, low, walk[i], doors, 20 + i), v.x, 0, v.z)
            else: make('open%d' % i, lambda b: open_tower(b, low, walk[i], 20 + i, math.atan2(-m.x, -m.z)), v.x, 0, v.z)
    # stairs inside, by each gate
    for i, (k, v) in enumerate(way):
        if k != 'g': continue
        for j, s0 in (((i + 1) % N, 1),):
            cj = way[j][1] if way[j][0] == 't' else way[j][1][0]; a = port(i, cj); u = ((cj if way[j][0] == 't' else port(j, v[0])) - a).normalized(); inn = inner(a, u); p = a + u * 2.9; y = g(p.x + inn.x * 2, p.z + inn.z * 2); yaw = math.atan2(inn.x, inn.z); sx = 1 if V(math.cos(yaw), 0, -math.sin(yaw)).dot(u) > 0 else -1
            make('stairs%d' % i, lambda b: stairs(b, WALK + g(v[0].x, v[0].z) + (walk[j] - walk[i]) * .1 - y, 70 + i, sx), p.x, y, p.z, yaw)
    print('WALL %d m, %d towers, %d gates, nearest a lot %.1f m; built in %.0f s; triangles %d' % (total, sum(1 for w in way if w[0] == 't'), sum(1 for w in way if w[0] == 'g'), near, time.time() - T0, sum(tris.values())))
    ground_mesh(land, sc)
    # ---- the houses, the clock tower, trees, people
    ops = {(0, False, 1, 0): 'window', (0, False, 2, 0): 'door', (0, False, 4, 0): 'window', (1, False, 1, 0): 'window', (1, False, 3, 0): 'window', (1, False, 4, 0): 'window', (0, True, 0, 1): 'window', (1, True, 0, 2): 'window', (0, True, 6, 2): 'window', (1, True, 6, 1): 'window', (0, False, 1, 4): 'window', (0, False, 4, 4): 'window', (1, False, 2, 4): 'window', (1, False, 4, 4): 'window'}
    o1 = {(0, False, 0, 0): 'window', (0, False, 2, 0): 'door', (0, False, 4, 0): 'window', (0, True, 0, 1): 'window', (0, True, 5, 1): 'window', (0, False, 1, 4): 'window', (0, False, 3, 4): 'window'}
    hl = other('houselook.py', "if __name__ == '__main__'"); before = set(bpy.data.objects); kinds = []
    for nm, a in (('timber', (6, 4, 2, True, Plaster, hexc('#cf5a40'), 'rooftiles', ops)), ('blue', (6, 4, 2, True, hexc('#f0dcc0'), hexc('#6d7f92'), 'slate', ops)), ('thatched', (5, 4, 1, True, hexc('#f3e6c8'), hexc('#dcb65e'), 'thatch', o1)), ('stone', (5, 4, 1, False, hexc('#ecd3a2'), hexc('#b5503c'), 'rooftiles', o1))):
        hl['rich_house'](nm, 0, *a, sc, 11 + len(kinds), chim=(a[0] * T - 1.6, 4.0), roses=[(((False, 0, 0), -1), .35, .03, 3.4)]); o = [q for q in bpy.data.objects if q not in before and q.type == 'MESH'][-1]; before = set(bpy.data.objects); kinds.append((o, a[0] * T, a[1] * T)); o.location = (0, 900, 0)
    pick = {'Rosehip Cottage': 2, "Miller's Row": 0, 'Tavern Corner': 1, 'Smithy Yard': 3, 'Brookside': 0, 'Old Orchard': 3, 'Lantern Lane': 1, 'Sunny Patch': 2, 'Hillcrest': 1, 'Meadow View': 0, 'Southfield': 2, "Juniper's Nest": 3, "Teasel's Rest": 0}
    for l in lots:
        cx, cz = (l[0] + l[2]) / 2, (l[1] + l[3]) / 2
        if l[5] == 'Clock tower':
            b = FB(); [fn(b) for q, e, fn in TOWER if q <= 1 < e]; o = b.build('clock', 0); o.location = (cx, -cz, g(cx, cz)); o.rotation_euler = (0, 0, l[7] * math.pi / 2)
        elif l[5] in pick:
            o, w, dp = kinds[pick[l[5]]]; yaw = l[7] * math.pi / 2; q = V(-w / 2, 0, -dp / 2); q = V(q.x * math.cos(yaw) + q.z * math.sin(yaw), 0, -q.x * math.sin(yaw) + q.z * math.cos(yaw)); again(o, cx + q.x, g(cx, cz), cz + q.z, yaw)
    tl = other('treelook.py', "if __name__ == '__main__'"); G_ = tl['gradient']; protos = []
    for nm, fn in (('oak', lambda b: tl['oak2'](b, G_(hexc('#5fb04a')))), ('poplar', lambda b: tl['poplar2'](b, G_(hexc('#79c255')))), ('birch', lambda b: tl['birch2'](b, G_(hexc('#a9cf55')))), ('fir', lambda b: tl['fir2'](b, G_(hexc('#4a9458')))), ('bush', lambda b: tl['bush2'](b, hexc('#55994b'), 1)), ('rose', lambda b: tl['bush2'](b, hexc('#68a653'), 5, 'rose'))):
        b = tl['FB'](); fn(b); o = b.build(nm, 0); o.location = (0, 900, 0); protos.append(o)
    rs = np.random.RandomState(11); poly = [w[1] if w[0] == 't' else w[1][0] for w in way]; put = []
    def wall_d(x, z): return min(float(seg_dist(np.float64(x), np.float64(z), (p.x, p.z), (q.x, q.z))) for p, q in zip(poly, poly[1:] + poly[:1]))
    segs = [(a, c) for r in land.d['roads'] for a, c in zip(r['p'], r['p'][1:])]
    for _ in range(9000):
        if len(put) > 520: break
        x, z = rs.uniform(-270, 270, 2); small = rs.rand() < .3; far = math.hypot(x, z) > 105; rr = 5.5 if not small else 2.6
        if not far and rs.rand() < .25: continue
        if math.hypot(x, z) < 17 or land.wet[int((z + land.R) / 2), int((x + land.R) / 2)] or any(l[0] - 1 < x < l[2] + 1 and l[1] - 1 < z < l[3] + 1 for l in lots) or wall_d(x, z) < (6.5 if not small else 3.6) or any(math.hypot(x - q[0], z - q[1]) < rr for q in put): continue
        if min(float(seg_dist(np.float64(x), np.float64(z), a, c)) for a, c in segs) < (6 if not small else 4) or any(math.hypot(x - q[0], z - q[1]) < q[2] + 2 for q in land.d['sites']): continue
        if any(min(p[0] for p in f) - 3 < x < max(p[0] for p in f) + 3 and min(p[1] for p in f) - 3 < z < max(p[1] for p in f) + 3 for f in land.d['fields']): continue
        put.append((x, z)); again(protos[4 + rs.randint(2)] if small else protos[rs.choice([0, 0, 1, 2, 3])], x, g(x, z) - .1, z, rs.uniform(0, 6.2), rs.uniform(.85, 1.25))
    # fences of the lots with nothing round them, so one sees whose ground it is
    b = FB()
    for l in lots:
        if max(abs(l[0]), abs(l[1])) > 100 or l[5] == 'Clock tower': continue
        cs = [(l[0], l[1]), (l[2], l[1]), (l[2], l[3]), (l[0], l[3])]; fr = {0: 0, 2: 2, 1: 3, 3: 1}[l[7]]
        for k in range(4):
            if k == fr: continue
            a, c = V(cs[k][0], 0, cs[k][1]), V(cs[(k + 1) % 4][0], 0, cs[(k + 1) % 4][1]); m = max(2, round((c - a).length / 1.6)); q = [(lambda p: V(p.x, g(p.x, p.z), p.z))(a.lerp(c, i / m)) for i in range(m + 1)]
            for p in q: b.cyl(p - Y * .2, p + Y * .95, .06, .055, WL, 6)
            for y in (.4, .75): b.sweep([p + Y * y for p in q], [.035] * len(q), [.05] * len(q), WL, 4)
    b.build('fences', 0)
    cl = other('charlook.py', 'if bpy.app.background:'); pb = cl['FB'](); cl['person'](pb); person_ = pb.build('person', 0); person_.location = (0, 900, 0); [setattr(p, 'use_smooth', True) for p in person_.data.polygons]
    def on_walk(i, t, off=0.0, yaw=0): j = (i + 1) % N; ci, cj = [w[1] if w[0] == 't' else w[1][0] for w in (way[i], way[j])]; a, c = port(i, cj), port(j, ci); u = (c - a).normalized(); p = a.lerp(c, t) + inner(a, u) * off; return p, u, walk[i] + (walk[j] - walk[i]) * t
    tufts = []
    for k in range(5):
        b = FB(); q = np.random.RandomState(40 + k)
        for i in range(70):
            x, z = q.uniform(-.75, .75, 2); h_ = q.uniform(.1, .24); a = q.uniform(0, 6.3); e, l = D(a) * .022, D(a + 1.5) * q.uniform(.02, .12); c = mix(hexc('#6fa544'), hexc('#a2c962'), q.rand()); p = V(x, -.02, z)
            b._emit([p - e, p + e, p + e * .6 + l * .4 + Y * h_ * .6, p + l + Y * h_, p - e * .6 + l * .4 + Y * h_ * .6], [(0, 1, 2, 3, 4)], c, True)
        for i in range((0, 0, 1, 3, 5)[k]): x, z = q.uniform(-.7, .7, 2); h_ = q.uniform(.2, .32); b.cyl(V(x, 0, z), V(x, h_, z), .01, .01, hexc('#5f9440'), 4); blossom(b, V(x, h_, z), Y, .06, (hexc('#fff6e0'), hexc('#f5c945'), hexc('#e98aa4'))[i % 3], i)
        o = b.build('tuft%d' % k, 0); o.location = (0, 900, 0); tufts.append(o)
    # (thick round the places the pictures are taken from)
    def lawn(cx, cz, R_, cnt):
        for _ in range(cnt):
            a, q = rs.uniform(0, math.tau), R_ * rs.rand() ** .7; x, z = cx + math.cos(a) * q, cz + math.sin(a) * q
            if land.wet[int((z + land.R) / 2), int((x + land.R) / 2)] or wall_d(x, z) < 1.6 or min(float(seg_dist(np.float64(x), np.float64(z), a_, c_)) for a_, c_ in segs) < 2.9 or math.hypot(x, z) < 13: continue
            again(tufts[rs.choice(5, p=[.36, .34, .14, .1, .06])], x, g(x, z), z, rs.uniform(0, 6.2), rs.uniform(.9, 1.4))
    # ---- light and sky
    for o in sc.collection.objects:
        if o.type == 'LIGHT': o.data.energy = 4.4; o.data.angle = .02; o.data.color = (1, .93, .8); o.rotation_euler = (math.radians(54), 0, math.radians(38))
    nt = sc.world.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND'); tc = nt.nodes.new('ShaderNodeTexCoord'); sp_ = nt.nodes.new('ShaderNodeSeparateXYZ'); cr = nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(tc.outputs['Generated'], sp_.inputs[0]); nt.links.new(sp_.outputs['Z'], cr.inputs[0]); nt.links.new(cr.outputs[0], bg.inputs[0]); bg.inputs[1].default_value = .85
    cr.color_ramp.elements[0].position = 0; cr.color_ramp.elements[0].color = (.8, .88, .95, 1); cr.color_ramp.elements[1].position = .55; cr.color_ramp.elements[1].color = (.2, .45, .85, 1)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co; cam.clip_end = 2000; cam.clip_start = .1
    gi = [i for i, w in enumerate(way) if w[0] == 'g']; east = max(gi, key=lambda i: way[i][1][0].x); west = min(gi, key=lambda i: way[i][1][0].x); E_ = way[east][1]; ty = g(E_[0].x, E_[0].z)
    print([(i, w[0], [round(q) for q in ((w[1] if w[0] == 't' else w[1][0]).x, (w[1] if w[0] == 't' else w[1][0]).z)], round(walk[i], 1)) for i, w in enumerate(way)])
    cr_ = cross(E_[1]); wi = next(i for i in range(N) if way[i][0] == 't' and way[(i + 1) % N][0] == 't' and way[i][1].z < -50 and way[i][1].x > 20) if True else 0
    pw, uw, yw_ = on_walk(wi, .12); p2, _, y2 = on_walk(wi, .55, .1); again(person_, p2.x, y2 + .06, p2.z, 2.6)
    for q, s, yw in ((E_[0] + E_[1] * 7 + cr_ * 1.2, 1, 1.9), (E_[0] - E_[1] * 7 - cr_ * 1.0, 1, .6)): again(person_, q.x, g(q.x, q.z), q.z, yw)
    lawn(E_[0].x, E_[0].z, 30, 4200); lawn(way[wi][1].x * 1.12, way[wi][1].z * 1.12, 24, 2600); lawn(pw.x, pw.z, 26, 2000)
    views = {'town': (V(4, 4, 4), V(128, 92, 158), 32), 'gate': (E_[0] + UP * (ty + 5.4), E_[0] + E_[1] * 23 + cr_ * 9 + UP * (ty + 3.6), 24), 'inside': (E_[0] + UP * (ty + 4.6) - cr_ * 4, E_[0] - E_[1] * 21 - cr_ * 11 + UP * (ty + 5.5), 24),
             'walk': (pw + uw * 14 + UP * (yw_ + 1.2) + inner(pw, uw) * 2.6, pw + UP * (yw_ + 2.5) + inner(pw, uw) * .55, 22), 'tower': (V(way[wi][1].x, walk[wi] + .5, way[wi][1].z), way[wi][1] * 1.27 + UP * (walk[wi] - 2.2) + V(9, 0, 3), 24)}
    sc.render.engine = 'CYCLES'; gpu_ = other('dwarffolk.py', 'if bpy.app.background')['gpu']; gpu_(sc); sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
    print('scene in %.0f s' % (time.time() - T0))
    for v in VS:
        at, frm, ln = views[v]; co.location = (frm.x, -frm.z, frm.y); dr = Vector((at.x - frm.x, -(at.z - frm.z), at.y - frm.y)); co.rotation_euler = dr.to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln; sc.render.filepath = OUT.replace('.png', '_' + v + '.png'); bpy.ops.render.render(write_still=True, scene=sc.name); print(v, 'in %.0f s' % (time.time() - T0))
