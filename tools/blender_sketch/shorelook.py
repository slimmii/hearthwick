# What lies about on the shore, in the snow and in the air made to look made (game metres, y up, fronts at -z): Nerissa's
# shack with a shell crest over its porch, a curled bow with an eye, a stovepipe and a fish for a weathercock, rope rails,
# glass floats in nets, weed and barnacles on its stilts, an anchor, a sand castle; the rowboat's lapped strakes, a curled
# stem with an eye, rope fenders, ribs, a striped cushion and a lantern on a crook; a snowman's knitted things; the glider
# as a painted bird: rows of feathers, a carved head, spoked wheels, streamers. Sizes are the game's (Shack/ShackMeshes.cs,
# Boats/BoatMeshes.cs, Snowmen/SnowmanMeshes.cs, Paragliding/GliderMeshes.cs). Headless:
#   blender -b --factory-startup --python tools/blender_sketch/shorelook.py -- OUT.png VIEW SAMPLES W H   (VIEW: shack, shackback, boat, snowman, glider, gliderunder)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'marketlook.py').read().rsplit('if bpy.app.background:', 1)[0])
def old(name):
    """A sketch's own functions, without the scene it builds."""
    env = {'__file__': S + name, '__name__': name}; exec(open(S + name).read().rsplit('\nbuild()', 1)[0], env); return env
SEAWEED = [hexc('#4f7a3a'), hexc('#6b8f3f'), hexc('#7d6a2f')]; HEMP = hexc('#c9ab78'); BRASS = hexc('#e0ad3e'); CORAL = [hexc('#f2806b'), hexc('#f3a0b4'), hexc('#f7c26a')]
FLOATS = [hexc('#6fd0b0'), hexc('#7fc4e8'), hexc('#f0c070')]; SHELL = [hexc('#f7d9c4'), hexc('#f2b8a0'), hexc('#f6ece0'), hexc('#e8a6a0'), hexc('#d9c6e8')]

def fan_shell(b, c, u, v, n, r, col, ribs=9, cup=.16):
    """A scallop lying against a face: v the way its fan opens, n out of the face."""
    c, u, v, n = Vector(c), Vector(u), Vector(v), Vector(n); g = []
    for i in range(6):
        t = i / 5; row = []
        for j in range(ribs * 2 + 1): a = (j / (ribs * 2) - .5) * 2.5; rb = 1 if j % 2 else -1; q = r * t * (1 + .045 * rb * t); row.append(c + u * math.sin(a) * q + v * math.cos(a) * q + n * (r * cup * math.sin(math.pi * min(1, t * .85 + .08)) + .022 * r * rb * t + .01))
        g.append(row)
    grid(b, g, lambda i, j: shade(mix(dark(col, .12), light(col, .22), i / 5), .1 if int(j) % 2 else -.08)); b.sweep([c - u * r * .24 + n * .02, c + u * r * .24 + n * .02], [r * .09] * 2, [r * .07] * 2, dark(col, .1), 6)
def star(b, c, n, r, col, turn=0.0):
    """A starfish on a face."""
    c, n = Vector(c), Vector(n).normalized(); u = n.cross(Y if abs(n.y) < .9 else X).normalized(); v = n.cross(u)
    for k in range(5): a = turn + math.tau * k / 5; d = u * math.cos(a) + v * math.sin(a); b.sweep([c + n * .02 * r, c + d * r * .45 + n * .14 * r, c + d * r + n * .02], [r * .26, r * .2, r * .05], [r * .2, r * .15, r * .04], col, 6); [b.lump(tuple(c + d * r * q + n * r * (.3 - q * .22)), (r * .05,) * 3, light(col, .35), k, 1, 0) for q in (.2, .45, .7)]
def coral(b, p, h, col, seed):
    p = Vector(p)
    def arm(q, d, ln, r, k, sd):
        t = q + d * ln; b.sweep([q, q.lerp(t, .5) + V(H(sd, 1) - .5, 0, H(sd, 2) - .5) * ln * .2, t], [r, r * .8, r * .6], [r, r * .8, r * .6], col, 6); b.lump(tuple(t), (r * .8,) * 3, light(col, .3), sd, 1, 0)
        if k > 0: [arm(t, (d + V(math.cos(a), 0, math.sin(a)) * .75).normalized(), ln * .72, r * .7, k - 1, sd * 3 + i) for i, a in enumerate((sd * 1.3, sd * 1.3 + 2.4))]
    for i in range(3): a = i * 2.1 + seed; arm(p, (Y + D(a) * .5).normalized(), h * .4, h * .075, 2, seed + i)
def glass_float(b, p, r, col, hang=0.0):
    """A glass float in its net."""
    p = Vector(p); b.sphere(tuple(p), r, col, 10, 14)
    for k in range(6):
        a = math.tau * k / 6; tube(b, [p + (Y * math.cos(t) + D(a + .5 * math.sin(t * 2)) * math.sin(t)) * (r + .006) for t in [math.pi * i / 8 for i in range(9)]], .006, HEMP, 4); tube(b, [p + (Y * math.cos(t) + D(a - .5 * math.sin(t * 2)) * math.sin(t)) * (r + .006) for t in [math.pi * i / 8 for i in range(9)]], .006, HEMP, 4)
    b.lathe(tuple(p + Y * r), [(.0, .05), (.02, .035), (.022, .0), (0, -.01)], HEMP, 6)
    if hang: tube(b, [p + Y * r, p + Y * (r + hang)], .008, HEMP, 5)
def spiral(c, u, v, r, turns, n=22, grow=1.0): return [Vector(c) + (Vector(u) * math.cos(a) + Vector(v) * math.sin(a)) * r * (1 - .86 * i / n) for i, a in ((i, math.tau * turns * i / n) for i in range(n + 1))]
def painted_eye(b, c, u, v, n, r, white=WHITE, iris=hexc('#2f6f9a')):
    """The eye at a boat's bow: an almond with a brow, u forward."""
    c, u, v, n = Vector(c), Vector(u), Vector(v), Vector(n); P_ = lambda x, y, h: c + u * x * r + v * y * r + n * h
    b._emit([P_(math.cos(a) * 1.25, math.sin(a) * .8 * (1 - .3 * math.cos(a)), .006) for a in [math.tau * i / 14 for i in range(14)]], [tuple(range(14))], hexc('#2a2420'), False)
    b._emit([P_(math.cos(a) * 1.08, math.sin(a) * .64 * (1 - .3 * math.cos(a)), .009) for a in [math.tau * i / 14 for i in range(14)]], [tuple(range(14))], white, False)
    for q, h, col in ((.5, .012, iris), (.26, .015, hexc('#1d1a18'))): b._emit([P_(math.cos(a) * q + .1, math.sin(a) * q, h) for a in [math.tau * i / 10 for i in range(10)]], [tuple(range(10))], col, False)
    b.sweep([P_(-1.2, .75, .01), P_(-.2, 1.2, .015), P_(1.1, .95, .01)], [.07 * r * 2, .1 * r * 2, .03 * r], [.012] * 3, GOLD, 5)

# ------------------------------------------------------------------ the shack
def ship_wheel(b, c, u, n, r, col):
    c, u, n = Vector(c), Vector(u), Vector(n); v = n.cross(u)
    for q, w in ((.68, .07), (.2, .06)): p = [c + (u * math.cos(a) + v * math.sin(a)) * r * q for a in [math.tau * i / 20 for i in range(21)]]; b.sweep(p, [w * r * 1.3] * 21, [w * r] * 21, col, 6)
    p = [c + (u * math.cos(a) + v * math.sin(a)) * r * .68 + n * .07 * r for a in [math.tau * i / 20 for i in range(21)]]; tube(b, p, .02 * r, GOLD, 5)
    for k in range(8): a = math.tau * k / 8; d = u * math.cos(a) + v * math.sin(a); b.sweep([c + d * r * q for q in (.15, .32, .45, .6, .76, .84, .94, 1.0)], [r * w for w in (.05, .035, .055, .035, .03, .05, .055, .03)], [r * w for w in (.05, .035, .055, .035, .03, .05, .055, .03)], light(col, .1), 6)
    rosette(b, c + n * .05 * r, u, n, r * .2, GOLD, BRASS, 8)
def anchor(b, c, h, col=IRON):
    c = Vector(c); b.sweep([c, c + Y * h], [.03, .026], [.03, .026], col, 7); b.sweep([c + V(-.24, h * .82, 0), c + V(.24, h * .82, 0)], [.03] * 2, [.03] * 2, WD, 6)
    p = [c + V(math.sin(a) * h * .36, h * .36 - math.cos(a) * h * .36, 0) for a in [-1.25 + 2.5 * i / 10 for i in range(11)]]; b.sweep(p, [.02 + .02 * math.sin(math.pi * i / 10) for i in range(11)], [.02 + .018 * math.sin(math.pi * i / 10) for i in range(11)], col, 6)
    for q in (p[0], p[-1]): d = (q - c - Y * h * .36).normalized(); b.sweep([q - V(d.y, -d.x, 0) * .09 * (1 if q.x > c.x else -1), q + Y * .02, q + V(math.copysign(.02, q.x - c.x), .13, 0)], [.01, .06, .004], [.03, .03, .004], col, 5)
    tube(b, [c + Y * (h + .05) + (X * math.cos(a) + Y * math.sin(a)) * .06 for a in [math.tau * i / 12 for i in range(13)]], .013, col, 5); tube(b, [c + V(.03, h * .95, .03), c + V(.05, h * .6, .06), c + V(-.05, h * .4, .05), c + V(.06, h * .2, .06), c + V(.3, .03, .1), c + V(.55, .02, -.05)], .018, HEMP, 5)
def sand_castle(b, p):
    p = Vector(p); sand = hexc('#e8d29a'); b.lathe(tuple(p), [(.42, -.02), (.36, .06), (.3, .09), (0, .09)], sand, 16)
    for x, z, r, h in ((0, 0, .12, .3), (-.2, -.1, .08, .17), (.2, -.1, .08, .17), (-.15, .17, .08, .15), (.16, .16, .08, .16)):
        q = p + V(x, .07, z); b.lathe(tuple(q), [(r * 1.15, 0), (r, h * .3), (r * .95, h * .86), (r * 1.1, h * .9), (r * 1.1, h), (0, h)], shade(sand, .1 * (H(5, int(x * 50)) - .5)), 12)
        for k in range(5): a = math.tau * k / 5; b.round_box(tuple(q + D(a) * r * .92 + Y * (h + .015)), (.035, .04, .035), .008, light(sand, .08), 1)
    fan_shell(b, p + V(0, .2, -.125), X, Y, F, .05, SHELL[1], 5); b.beam(p + V(0, .36, 0), p + V(0, .56, 0), .008, .008, WD); b._emit([p + V(0, .56, 0), p + V(.13, .51, .01), p + V(0, .46, 0)], [(0, 1, 2)], REDC, False); b._emit([p + V(0, .56, 0), p + V(0, .46, 0), p + V(.13, .51, .01)], [(0, 1, 2)], REDC, False)
def shack(b):
    K = old('shack.py'); W_, DP, PO, DK, WA = K['W'], K['DP'], K['PORCH'], K['DECK'], K['WALL']; hull = K['hull']
    for fn in ('deck', 'walls', 'roof', 'mirror', 'hammock', 'outside'): K[fn](b)
    K['tub'](b, K['TUB']); K['shelf'](b, W_ / 2 - .2, .55); zf = -DP / 2 - PO; HZ = -PO / 2 + .1
    # a crest over the porch: a great scallop in a wreath of coral, starfish by it; painted waves along the white strake
    c = V(0, DK + WA + .16, HZ - 3.05 - .07); fan_shell(b, c - Y * .1, X, Y, F, .62, SHELL[1], 11, .2); b.sphere(tuple(c + V(0, .02, -.14)), .085, hexc('#fdf3ea'), 8, 12)
    for s in (-1, 1): star(b, c + V(s * .72, .06, .06), F, .17, CORAL[2] if s < 0 else CORAL[0], .3 * s); scroll(b, c + V(s * 1.02, .0, .03), X * s, Y, .1, .02, 3.0, 1.2, .025, GOLD); fan_shell(b, c + V(s * 1.42, -.05, .05), X, Y, F, .2, SHELL[4], 7)
    # a curl at the bow with gilt, an eye each side; the stern's boards framed, a wheel on it
    top = Vector(hull(1, 0, .05)); 
    q = top + V(.02, .16, 0); b.sweep([top + V(-.35, -.02, 0), top + V(-.12, .02, 0), top + V(.06, .06, 0)] + spiral(q + V(.0, .06, 0), Y * -1, X, .17, 1.3, 18), [.075, .08, .075] + [.07 - .0025 * i for i in range(19)], [.09, .09, .085] + [.08 - .003 * i for i in range(19)], WK, 8); b.sphere(tuple(q + V(0, .06, 0)), .05, GOLD, 6, 10)
    for s in (-1, 1): p = Vector(hull(.86, s * .72, .06)); painted_eye(b, p, V(.86, 0, -s * .5).normalized(), Y, V(.42, .3, s * .85).normalized(), .13)
    # a stovepipe and a fish that turns with the wind
    p = Vector(hull(-.52, .3, -.1)); b.cyl(tuple(p), tuple(p + Y * .72), .1, .1, IRON, 12); b.lathe(tuple(p), [(.2, .02), (.17, .1), (.11, .14)], IRON, 12); b.lathe(tuple(p + Y * .72), [(.115, -.05), (.125, 0), (.115, .02)], light(IRON, .1), 12); b.lathe(tuple(p + Y * .8), [(.2, 0), (.12, .09), (0, .13)], light(IRON, .05), 12); [b.beam(p + D(a) * .1 + Y * .7, p + D(a) * .15 + Y * .82, .012, .012, IRON) for a in (0, 2.1, 4.2)]
    p = Vector(hull(.12, 0, .1)); b.cyl(tuple(p - Y * .1), tuple(p + Y * .85), .022, .016, WK, 7); b.sphere(tuple(p + Y * .87), .035, GOLD, 6, 8); f = p + Y * .7
    plate(b, [(f.x + x, f.y + y_) for x, y_ in ((-.3, .1), (-.2, .0), (-.3, -.1), (-.1, -.045), (.08, -.085), (.22, -.03), (.28, .01), (.2, .06), (.06, .1), (-.1, .05))], f.z - .012, f.z + .012, GOLD)
    # rope rails round the porch, floats and shells on them
    posts = [V(s * (W_ / 2 - .06), DK, zf + .2) for s in (-1, 1)]
    for s in (-1, 1):
        a = V(s * .98, DK, zf + .12); b.limb([a - Y * .1, a + Y * .5, a + Y * .98], [.055, .05, .055], K['Drift'][1], 8); b.lathe(tuple(a + Y * .98), [(.06, 0), (.07, .02), (.05, .05), (0, .07)], K['Drift'][2], 8); [tube(b, [a + Y * (.8 + .035 * k) + D(t) * .062 for t in [math.tau * i / 10 for i in range(11)]], .017, HEMP, 5) for k in range(3)]
        for h, sg in ((.82, .16), (.45, .12)):
            for A, B_ in ((a, V(s * (W_ / 2 - .04), DK, zf + .2)), (V(s * (W_ / 2 - .04), DK, zf + .2), V(s * (W_ / 2 - .04), DK, -DP / 2 - .05))): tube(b, [A.lerp(B_, t) + Y * (h - sg * 4 * t * (1 - t)) for t in [i / 8 for i in range(9)]], .024, HEMP, 6)
        glass_float(b, a + V(s * .62, .5, -.03), .1, FLOATS[0 if s < 0 else 1])
    # a cluster of floats under the eave
    for i, (x, h, r) in enumerate(((0, .3, .13), (.17, .55, .1), (-.15, .62, .09))): glass_float(b, V(-W_ / 2 + 1.35 + x, DK + WA - .1 - h, zf + .1), r, FLOATS[i], h - r)
    # what the sea has done to the stilts: weed, barnacles, mussels
    for i, x in enumerate((-W_ / 2 + .2, 0, W_ / 2 - .2)):
        for j, z in enumerate((zf + .25, -DP / 2, .3, DP / 2 - .25)):
            for k in range(7): a = k * 2.4 + i + j; b.lump((x + math.cos(a) * .115, .02 + .22 * H(i * 4 + j, k), z + math.sin(a) * .115), (.03,) * 3, (hexc('#e9e2d0'), hexc('#39424f'))[k % 3 == 2], k, 1, .1)
            for k in range(4): a = k * 1.7 + i; q = V(x + math.cos(a) * .12, .34, z + math.sin(a) * .12); b.sweep([q, q + D(a) * .03 - Y * .14, q + D(a) * .06 - Y * .28], [.028, .034, .006], [.008] * 3, SEAWEED[k % 3], 4)
    # round it: an anchor, a sand castle, a barrel of rods, coral, shells and stars, grass in the sand
    anchor(b, V(-1.75, .0, zf - .35), 1.15); sand_castle(b, V(1.75, 0, zf - .75)); at_(b, W_ / 2 + .55, 0, -.9); barrel(b); [b.sweep([V(.05 * i, .7, 0), V(.12 * i, 1.6, .1), V(.3 * i, 2.5, .2 + .1 * i)], [.018, .014, .006], [.018, .014, .006], WD, 5) for i in (-1, 0, 1)]; b.pop()
    for x, z, h, k in ((-2.75, zf + .1, .42, 0), (2.75, zf + .5, .34, 1), (-2.9, 1.2, .4, 2)): coral(b, (x, -.03, z), h, CORAL[k], k + 3)
    for i in range(16):
        a = 2.4 * i; r = 2.9 + 1.4 * H(31, i); x, z = math.cos(a) * r, -1 + math.sin(a) * r * .95
        if abs(x) < 1 and z < zf: continue
        (star(b, (x, .01, z), Y, .1 + .05 * H(32, i), CORAL[i % 3], i) if i % 3 == 0 else fan_shell(b, (x, .0, z), D(i), D(i + math.pi / 2), Y, .09 + .05 * H(33, i), SHELL[i % 5], 6))
    for i in range(7):
        a = i * .9 + .4; q = V(math.cos(a) * 3.3, 0, -.6 + math.sin(a) * 3.1)
        if abs(q.x) < 1.6 and q.z < zf: continue
        [b.blade(tuple(q + D(k) * .08), tuple(q + D(k) * (.2 + .1 * H(i, k)) + Y * (.35 + .25 * H(i + 9, k))), .02, hexc('#a9b86a') if k % 2 else hexc('#8fa356')) for k in range(8)]
def shackback(b): shack(b); K = old('shack.py'); ship_wheel(b, V(-1.2, .55 + 1.25, 1.8 + .1), -X, Z, .48, WD)

# ------------------------------------------------------------------ the rowboat
def rowboat(b, paint=hexc('#4f6bd8')):
    K = old('rowboat.py'); half, top, bottom = K['half'], K['top'], K['bottom']; HL, SK = K['HALF_LEN'], K['SKIN']; NR, ST = 6, 20; OUT_ = .013; accent = REDC if paint != REDC else GOLD
    def sec(t, a, inset=0.0, out=0.0):
        w = max(half(t) - inset, 0); y0, y1 = bottom(t) + inset, top(t); an = math.pi / 2 * a
        return V(max(0, w * max(math.sin(an), 0) ** .72 + out), y1 - (y1 - y0) * max(math.cos(an), 0) ** .85 , t * HL)
    M_ = lambda p, m: V(-p.x, p.y, p.z) if m else p
    ts = [-1 + 2 * i / ST for i in range(ST + 1)]
    for m in (False, True):
        for j in range(NR):   # lapped strakes: each one's lower edge stands out over the next one down
            a0, a1 = j / NR, (j + 1) / NR; col = WHITE if j == NR - 1 else shade(paint, (-.14, 0, -.05, .03, -.03, 0)[j]); g = [[M_(sec(t, a0, 0, -.004), m) for t in ts], [M_(sec(t, a0 + .01, 0, OUT_ * min(1, (1 - abs(t)) * 8 + .25)), m) for t in ts], [M_(sec(t, (a0 + a1) / 2, 0, OUT_ * .6), m) for t in ts], [M_(sec(t, a1, 0, 0), m) for t in ts]]; grid(b, g if m else list(reversed(g)), col)
            g = [[M_(sec(t, a0 + (a1 - a0) * k / 2, SK), m) for t in ts] for k in range(3)]; grid(b, list(reversed(g)) if m else g, shade(hexc('#c8915e'), -.1 if j % 2 else 0))
        rail = [M_(sec(t, 1) + V(.004, .012, 0), m) for t in ts]; b.sweep(rail, [.034] * 21, [.024] * 21, WK, 8); tube(b, [p + V(-.03 if m else .03, -.028, 0) for p in rail], .011, GOLD, 5)
        # rope fenders in swags under the rail
        pts = [];
        for i in range(41): t = -.82 + 1.64 * i / 40; q = M_(sec(t, 1), m); pts.append(q + V((-1 if m else 1) * .03, -.05 - .055 * abs(math.sin(math.pi * i / 8)), 0))
        tube(b, pts, .016, HEMP, 6); [b.lathe(tuple(pts[i]), [(.0, .035), (.026, .02), (.026, -.02), (0, -.035)], GOLD, 7) for i in range(0, 41, 8)]
        for t in (-.6, -.36, -.12, .12, .36, .6, .82): b.sweep([M_(sec(t, a, SK + .008), m) for a in (.12, .35, .6, .82, .98)], [.022] * 5, [.012] * 5, WD, 5)   # ribs
        s = -1 if m else 1; p = sec(-.8, .72); p2 = sec(-.7, .72); fw = (sec(-.88, .72) - p2).normalized(); painted_eye(b, M_(p + V(.012, .0, 0), m), V(fw.x * s, 0, fw.z).normalized(), Y, V(s * -fw.z, .15, fw.x).normalized() if True else X, .062)
        c = M_(sec(-.52, .74), m) + X * s * .016; scroll(b, c, V(-.25 * s, 0, 1).normalized(), Y, .05, .009, 3, 1.2, .012, GOLD)
    # the transom: boards in a carved frame, a flower
    zt = HL; o = [V(sec(1, a).x, sec(1, a).y, zt) for a in [i / 8 for i in range(9)]]; O = [V(-p.x, p.y, p.z) for p in reversed(o)] + o[1:]; b._emit(list(O) + [V(0, top(1) + .05, zt)], [tuple(range(len(O) + 1))], dark(paint, .1), False)
    b.sweep([p + Z * .008 for p in O], [.02] * len(O), [.014] * len(O), WHITE, 6); b.sweep([V(-half(1) - .02, top(1) + .015, zt - .01), V(0, top(1) + .075, zt - .01), V(half(1) + .02, top(1) + .015, zt - .01)], [.035] * 3, [.026] * 3, WK, 8); rosette(b, (0, top(1) - .13, zt + .012), X, Z, .07, GOLD, accent, 8)
    for s in (-1, 1): scroll(b, V(s * .12, top(1) - .15, zt + .012), X * s, Y, .035, .007, 2.6, 1.2, .01, GOLD)
    # the stem: up, back and round in a curl; the keel
    st = V(0, top(-1), -HL); b.sweep([V(0, bottom(t), t * HL - .02) for t in (-.62, -.8, -.92)] + [V(0, (bottom(-1) + top(-1)) / 2, -HL - .025), st + V(0, .05, -.05)] + spiral(st + V(0, .15, .015), Z * -1, Y, .085, 1.25, 16), [.03] * 5 + [.03 - .0008 * i for i in range(17)], [.05, .05, .05, .05, .05] + [.045 - .0018 * i for i in range(17)], WK, 8); b.sphere(tuple(st + V(0, .15, .015)), .026, GOLD, 6, 8)
    b.sweep([V(0, bottom(t) - .012, t * HL) for t in (-.8, -.4, 0, .4, .8, .98)], [.026] * 6, [.03] * 6, hexc('#3a2a22'), 6); tube(b, [V(0, top(-1) - .02, -HL + .02) + (X * math.cos(a) + Y * math.sin(a)) * .045 for a in [math.tau * i / 12 for i in range(13)]], .011, BRASS, 5)
    # inside: floorboards, thwarts with knees, a striped cushion, a coil, a bucket, a folded net, a lantern on a crook
    for k, (z0, z1) in [(k, K['plank_span'](k * .13, .085, .11)) for k in range(-2, 3) if K['plank_span'](k * .13, .085, .11)]: b.round_box((k * .13, .088, (z0 + z1) / 2), (.118, .026, z1 - z0), .008, shade(hexc('#b07a4a'), -.1 if k % 2 else .03), 1)
    for z0, z1, y in ((K['SEAT_Z'] - .13, K['SEAT_Z'] + .13, K['SEAT_Y']), (K['STERN_Z'] - .14 if 'STERN_Z' in K else .72, HL - SK, .34), (-1.1, -.88, .37)):
        w = min(K['inner_half'](z0 / HL, y - .05), K['inner_half'](z1 / HL, y - .05)); b.round_box((0, y - .025, (z0 + z1) / 2), (2 * w + .02, .05, z1 - z0), .014, hexc('#c8915e'), 2)
        for s in (-1, 1): x = s * w; b.sweep([V(x * .8, y + .0, (z0 + z1) / 2), V(x * .96, y + .03, (z0 + z1) / 2), V(x * 1.02, y + .11, (z0 + z1) / 2)], [.02] * 3, [.018, .03, .014], WD, 5)
    for i in range(7): b.round_box((-.21 + .07 * i, .365, .93), (.07, .05, .24), .022, WHITE if i % 2 else accent, 2)
    for k, r in enumerate((.1, .085, .1)): tube(b, [V(0, .13 + .045 * k, -.72) + D(a) * r for a in [math.tau * i / 14 for i in range(15)]], .022, HEMP, 6)
    c = V(-.3, .1, .52); b.lathe(tuple(c), [(0, .01), (.06, 0), (.085, .15), (.075, .15), (.055, .03)], hexc('#8a6a4a'), 12); [b.lathe(tuple(c), [(.062 + .16 * h, h - .008), (.068 + .16 * h, h), (.063 + .16 * h, h + .008)], BRASS, 12) for h in (.03, .11)]
    p = V(.3, .32, 1.14); b.sweep([p, p + Y * .5, p + V(-.01, .68, -.03), p + V(-.03, .75, -.12), p + V(-.04, .7, -.2)], [.016, .014, .013, .012, .009], [.016, .014, .013, .012, .009], IRON, 6); hanging_lantern(b, p + V(-.04, .7, -.2), .06, .55) if 'hanging_lantern' in globals() else b.lathe(tuple(p + V(-.04, .5, -.2)), [(0, -.02), (.05, 0), (.06, .02), (.055, .13), (.065, .15), (.02, .2), (0, .21)], hexc('#ffe7a3'), 8)
    for s in (-1, 1): x = s * (half(K['LOCK_Z'] / HL) + .01); y = top(K['LOCK_Z'] / HL); b.round_box((x, y + .035, K['LOCK_Z']), (.07, .05, .2), .015, WD, 2); tube(b, [V(x, y + .17, K['LOCK_Z'] - .045), V(x, y + .1, K['LOCK_Z'] - .042), V(x, y + .075, K['LOCK_Z']), V(x, y + .1, K['LOCK_Z'] + .042), V(x, y + .17, K['LOCK_Z'] + .045)], .012, BRASS, 6)

# ------------------------------------------------------------------ the snowmen
SN = hexc('#f4f7fb'); WOOL = [hexc('#c8423a'), hexc('#3f7fc0'), hexc('#e0b23a'), hexc('#4f9a5a'), hexc('#9a4fb0')]
def on(c, r, el, az, o=1.0): return c + V(math.sin(az) * math.cos(el), math.sin(el), -math.cos(az) * math.cos(el)) * r * o
def knit(b, c, prof, col, col2, M=18, bands=2):
    """Something knitted, turned round c: ribs up it, stripes round it."""
    g = [[c + D(math.tau * j / M) * r * (1 + (.03 if j % 2 else -.01)) + Y * y for j in range(M)] for r, y in prof]; grid(b, g, lambda i, j: shade(col2 if int(i) % (bands + 1) == bands else col, .07 if int(j) % 2 else -.07), True)
def snowman(b, radii=(.52, .38, .27), seed=1, hat=0):
    ys = [radii[0] * .88]; [ys.append(ys[-1] + (radii[i] + radii[i + 1]) * .82) for i in range(len(radii) - 1)]
    for i, r in enumerate(radii): b.lump((0, ys[i], 0), (r,) * 3, SN, 300 + i * 7, 3, .03)
    for i in range(12): a = i * 2.4; b.lump(tuple(D(a) * radii[0] * (.8 + .5 * H(41, i)) + Y * .0), (.09 + .08 * H(42, i), .05, .09), SN, i, 1, .1)
    hc, hr, bc, br = V(0, ys[-1], 0), radii[-1], V(0, ys[-2], 0), radii[-2]; wool, wool2 = WOOL[seed % 5], WOOL[(seed + 2) % 5]
    for s in (-1, 1):   # coal eyes with a glint, brows of twig, cheeks
        p = on(hc, hr, .24, s * .34, .97); b.lump(tuple(p), (hr * .13, hr * .14, hr * .08), hexc('#26242a'), 3, 2, .06); b.sphere(tuple(p + V(-.02, .03, -.07) * hr * 1.0 + V(-hr * .03, hr * .04, -hr * .06)), hr * .03, WHITE, 4, 6); q = on(hc, hr, .5, s * .36, 1.0); b.sweep([q - V(s * -.1, .03, 0) * hr * 1.2, q + V(0, .05 * hr, -.02 * hr), q + V(s * .13, 0, .05) * hr], [hr * .025] * 3, [hr * .025] * 3, WK, 5)
        q = on(hc, hr, -.08, s * .62, 1.0); n = (q - hc).normalized(); u = Y.cross(n).normalized(); b._emit([q + (u * math.cos(a) + n.cross(u) * math.sin(a)) * hr * .14 + n * .003 for a in [math.tau * i / 10 for i in range(10)]], [tuple(range(10))], hexc('#f6c4c4'), False)
    root = on(hc, hr, -.02, .03, .9); n = 9; g = [[root + V(math.cos(math.tau * j / 9), math.sin(math.tau * j / 9), 0) * hr * (.17 * (1 - t) ** .8 + .008) * (1.07 if i % 2 else .96) + V(.05 * t, -.1 * t * t, -t) * hr * 1.05 for j in range(9)] for i, t in ((i, i / n) for i in range(n + 1))]; grid(b, g, lambda i, j: shade(hexc('#f08a2c'), -.1 if int(i) % 2 else .04), True)
    for i in range(6): t = i / 5 * 2 - 1; b.lump(tuple(on(hc, hr, -.36 - .13 * (1 - t * t), t * .5, .98)), (hr * .06,) * 3, hexc('#26242a'), i, 1, .15)
    for i in range(3): p = on(bc, br, .42 - i * .36, 0, .985); b.lathe(tuple(p), [(0, 0)], SN, 3) if False else rosette(b, p + F * .01, X, F, br * .1, (GOLD, REDC, GOLD)[i], WK, 6)
    for s in (-1, 1):   # arms of twig in mittens
        fr = on(bc, br, .18, s * math.pi / 2, .85); d = V(s * .86, .42 if s > 0 else -.1, -.18).normalized(); e = fr + d * br * 1.45; b.limb([fr, fr.lerp(e, .5) + Y * .03, e], [br * .055, br * .045, br * .035], WK, 6); tw = fr.lerp(e, .55); b.limb([tw, tw + V(s * .3, .5, .2) * br * .5], [br * .028, br * .01], WK, 5)
        b.lump(tuple(e + d * br * .12), (br * .15, br * .17, br * .1), wool, 3, 2, .05); b.lump(tuple(e + d * br * .08 + V(0, .12, -.08) * br), (br * .06, br * .08, br * .05), wool, 4, 1, .05); b.sweep([e - d * br * .1, e + d * br * .02], [br * .1, br * .11], [br * .1, br * .11], light(wool, .25), 9)
    # a striped scarf, both ends down the front with a fringe
    ny, nr = hc.y - hr * .74, hr * .86; knit(b, V(0, ny - hr * .12, 0), [(nr * .9, 0), (nr * 1.12, hr * .05), (nr * 1.2, hr * .16), (nr * 1.12, hr * .28), (nr * .9, hr * .33)], wool, wool2, 22, 1)
    for s, az, ln in ((1, .42, .2), (-1, .2, .42)):
        P0 = on(V(0, ny, 0), nr, 0, az, 1.16); pts = [P0, on(bc, br, .62, az * .95, 1.05), on(bc, br, .4, az * .9, 1.06), on(bc, br, ln - .1, az * .85, 1.06)]
        for k in range(3): m = [pts[k].lerp(pts[k + 1], q) for q in (0, .5)]; b.sweep([m[0], m[1]], [hr * .16] * 2, [hr * .05] * 2, wool, 6); b.sweep([m[1], pts[k + 1]], [hr * .16] * 2, [hr * .05] * 2, wool2, 6)
        for k in range(5): q = pts[-1] + X * hr * (.07 * k - .14); b.sweep([q, q - Y * hr * .16 + F * .005], [hr * .022, hr * .012], [hr * .022, hr * .012], light(wool, .2), 4)
    ty = hc.y + hr * .82
    if hat == 0:   # a pail: staves, hoops, its handle hanging, a sprig of holly
        M = 12; g = [[V(0, ty - hr * .06, 0) + D(math.tau * j / 24) * r * (1.0 if j % 2 else 1.03) + Y * y for j in range(24)] for r, y in ((hr * .7, 0), (hr * .75, .01), (hr * .58, hr * .74), (hr * .52, hr * .76), (0, hr * .72))]; grid(b, g, lambda i, j: shade(hexc('#a8743f'), .1 * (H(7, int(j) // 2) - .5) - (.0)), True)
        for h, r in ((.1, .745), (.56, .64)): b.lathe((0, ty - hr * .06 + hr * h, 0), [(hr * r, -hr * .04), (hr * (r + .03), -hr * .03), (hr * (r + .02), hr * .03), (hr * (r - .01), hr * .04)], hexc('#5a5a62'), 20)
        tube(b, [V(math.cos(a) * hr * .76, ty + hr * .02 - math.sin(a) * hr * .45, -math.sin(a) * hr * .62) for a in [math.pi * i / 10 for i in range(11)]], hr * .025, IRON, 5)
        for k in range(3): leaf(b, V(.0, ty + hr * .42, -hr * .66) + V((k - 1) * .06, 0, 0) * hr, V((k - 1) * .8, .6, -.1).normalized(), F, hr * .3, LEAFD); 
        [b.sphere(tuple(V((k - 1) * .05 * hr, ty + hr * (.38 + .06 * (k % 2)), -hr * .72)), hr * .05, REDC, 5, 7) for k in range(3)]
    elif hat == 1:   # a knitted cap: a ribbed band, zigzags, a bobble
        knit(b, V(0, ty - hr * .34, 0), [(hr * .8, 0), (hr * .92, hr * .02), (hr * .95, hr * .14), (hr * .9, hr * .28), (hr * .8, hr * .3)], light(wool, .28), light(wool, .28), 24); knit(b, V(0, ty - hr * .06, 0), [(hr * .84, 0), (hr * .82, hr * .14), (hr * .74, hr * .28), (hr * .6, hr * .42), (hr * .38, hr * .54), (hr * .14, hr * .6), (0, hr * .61)], wool, wool2, 24, 1)
        for i in range(26): d = (D(i * 2.4) * math.cos(i / 26 * 3 - 1.5) + Y * math.sin(i / 26 * 3 - 1.5)); q = V(0, ty + hr * .66, 0); b.sweep([q, q + d * hr * .23], [hr * .05, hr * .03], [hr * .05, hr * .03], light(wool, .28 if i % 2 else .1), 4)
    else:   # a tall hat, a ribbon and a feather
        q = V(0, ty - hr * .04, 0); b.lathe(tuple(q), [(0, 0), (hr * 1.05, -.0), (hr * 1.08, hr * .05), (hr * 1.0, hr * .07), (hr * .66, hr * .09), (hr * .6, hr * .5), (hr * .66, hr * .92), (hr * .6, hr * .96), (0, hr * .93)], hexc('#33303c'), 22); b.lathe(tuple(q), [(hr * .665, hr * .09), (hr * .68, hr * .12), (hr * .64, hr * .28), (hr * .62, hr * .3)], wool, 22)
        f = q + V(hr * .6, hr * .2, -hr * .25); b.sweep([f, f + V(.08, .28, .02) * hr * 2, f + V(.02, .5, .1) * hr * 2], [.03 * hr * 3, .05 * hr * 3, .004], [.006] * 3, REDC, 5)
def snowmen(b):
    for i, (r, h) in enumerate((((.52, .38, .27), 0), ((.55, .42, .3), 1), ((.48, .33), 2))): at_(b, (i - 1) * 1.7, 0, 0); snowman(b, r, i, h); b.pop()

# ------------------------------------------------------------------ the glider
def glider(b, pal=(hexc('#efe3c8'), hexc('#c8473a'))):
    K = old('paraglider.py'); SP = K['sail_point']; cream, dye = pal; K['harness'](b); K['frame'](b)
    lift = lambda s, u, h: Vector(SP(s, u)) + Y * h
    NS = 24
    # the canvas between its battens, a dyed band with a gilt hem along the leading edge
    for j0, j1, col in ((0, .05, GOLD), (.05, .24, dye), (.24, 1, cream)):
        nu = 1 if j1 < .1 else 2 if j1 < .3 else 5
        g = [[lift(-1 + 2 * i / NS, j0 + (j1 - j0) * j / nu, .004 + .02 * abs(math.sin(math.pi * i / 2))) for i in range(NS + 1)] for j in range(nu + 1)]; grid(b, g, col); grid(b, [[p - Y * .008 for p in r] for r in reversed(g)], dark(col, .16))
    # feathers painted and sewn on: rows that overlap like tiles, the last one hanging past the trailing edge
    def feather(s, u, ln, w, col, tip, h):
        p = lift(s, u, h); a = abs(s); back = (Vector(SP(s, min(1, u + .1))) - Vector(SP(s, u))); back = V(back.x, back.y * .6, abs(back.z) + 1e-5).normalized(); back = (back + X * s * .22).normalized(); sd = back.cross(Y).normalized(); n = 6; L_, R_ = [], []
        ws = (.62, .86, 1.0, .98, .8, .42, .06)
        for i in range(n + 1): t = i / n; q = p + back * ln * t - Y * (.03 * t * t * ln / .3); L_.append(q - sd * w * ws[i] / 2); R_.append(q + sd * w * ws[i] / 2)
        mid = [(l + r) / 2 + Y * .012 for l, r in zip(L_, R_)]
        for flip, dz, dk in ((False, 0, 0), (True, -.006, .16)):
            g = [[l + Y * dz, m + Y * dz, r + Y * dz] for l, m, r in zip(L_, mid, R_)]; g = list(reversed(g)) if flip else g
            grid(b, g, lambda i, j: dark(mix(col, tip, max(0, ((n - i if flip else i) / n - .45) * 2.2) if (n - i if flip else i) / n > .45 else 0), dk))
        b.sweep([m + Y * .004 for m in mid[:-1]], [.006] * n, [.004] * n, light(tip, .3), 4)
    for r, (u, ln, k, c0, c1) in enumerate(((.8, .34, 23, cream, dye), (.6, .3, 21, light(cream, .1), mix(cream, dye, .5)), (.42, .26, 18, cream, GOLD), (.25, .24, 15, dye, light(dye, .2)))):
        for i in range(k): s = -.93 + 1.86 * i / (k - 1); f = 1 - .5 * abs(s) ** 3; feather(s, u, ln * f, 4.3 / k * .62, c0, c1, .03 + .012 * r + .004 * (i % 2))
    # the tips: long feathers and streamers
    for s in (-1, 1):
        tp = lift(s, .4, .01)
        for k in range(4): d = V(s * (.9 - .2 * k), .0, .3 + .28 * k).normalized(); sd = d.cross(Y).normalized(); q = tp - d * .06; b.sweep([q, q + d * .18, q + d * .34, q + d * (.46 - .03 * k)], [.03, .055, .045, .004], [.006] * 4, (dye, cream, dye, GOLD)[k], 4)
        p = [tp + V(s * (.1 + .02 * math.sin(i)), -.05 - .03 * i + .04 * math.sin(i * 1.4), .1 + .13 * i) for i in range(8)]; g = [[q - X * .025, q + X * .025] for q in p]; grid(b, g, dye); grid(b, list(reversed(g)), dark(dye, .1))
    # a carved head at the nose: a bird's, its crest swept back, a hooked beak, an eye ringed with gilt
    N_ = Vector(SP(0, 0)) + V(0, .02, -.02); b.sweep([N_ + V(0, .0, .26), N_ + V(0, .03, .08), N_ + V(0, .08, -.08), N_ + V(0, .1, -.2), N_ + V(0, .07, -.29)], [.05, .075, .085, .08, .045], [.05, .085, .1, .085, .045], dye, 10); b.sweep([N_ + V(0, .09, -.26), N_ + V(0, .09, -.36), N_ + V(0, .04, -.44), N_ + V(0, -.03, -.45)], [.045, .04, .026, .004], [.05, .045, .03, .004], GOLD, 8)
    for s in (-1, 1): c = N_ + V(s * .075, .12, -.2); b.sphere(tuple(c), .028, GOLD, 6, 10); b.sphere(tuple(c + V(s * .012, .002, -.004)), .021, hexc('#1d1a18'), 6, 10); b.sphere(tuple(c + V(s * .028, .012, -.012)), .006, WHITE, 4, 6); scroll(b, N_ + V(s * .085, .07, -.02), Z, Y, .04, .008, 2.6, 1.2, .008, GOLD)
    for k in range(4): q = N_ + V(0, .15 - .015 * k, -.16 + .09 * k); b.sweep([q, q + V(0, .1, .07), q + V(0, .13 - .02 * k, .2)], [.018, .03, .004], [.02, .02, .004], (GOLD, dye, cream, dye)[k], 5)
    # the bar in leather, spoked wheels, pennants on the wires
    for s in (-1, 1):
        w = V(s * (K['BAR_X'] + .05), K['BAR_Y'], K['BAR_Z']); r = .1; ring_ = [w + (Y * math.cos(a) + Z * math.sin(a)) * r for a in [math.tau * i / 16 for i in range(17)]]; b.sweep(ring_, [.02] * 17, [.018] * 17, WL, 6); [b.sweep([w, w + (Y * math.cos(a) + Z * math.sin(a)) * r], [.012, .009], [.012, .009], WD, 5) for a in [math.tau * k / 6 for k in range(6)]]; b.sphere(tuple(w), .024, GOLD, 6, 8)
def gliderunder(b): glider(b, (hexc('#efe3c8'), hexc('#3d6fa8')))

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('ShoreLook', (40, 40, 20), {'boat': (.24, .55, .62), 'snowman': (.93, .95, .98), 'glider': (.36, .55, .22), 'gliderunder': (.36, .55, .22)}.get(VIEW, (.8, .7, .48)), 'Ground' + VIEW)
    fn = {'shack': shack, 'shackback': shackback, 'boat': rowboat, 'snowman': snowmen, 'glider': glider, 'gliderunder': gliderunder}[VIEW]
    b = FB(); b.stack.append(b.xf @ Matrix.Translation((0, 1.4 if 'glider' in VIEW else -.12 if VIEW == 'boat' else 0, 0))); fn(b); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'shack': ((.1, .8, 1.7), (-3.4, 10.5, 3.2), 42), 'shackback': ((0, .5, 1.6), (6.5, -8.5, 3.4), 42), 'boat': ((0, 0, .3), (-2.6, 2.9, 1.8), 42), 'snowman': ((0, 0, .85), (-.8, 5.4, 1.5), 40), 'glider': ((0, .1, 2.5), (-2.6, 4.6, 4.6), 38), 'gliderunder': ((0, .1, 2.4), (2.2, 4.4, 1.3), 38)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
