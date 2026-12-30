# The cartwright's carriages (game metres, y up, fronts at -z; the ground at y 0): a pony gig on two tall wheels, a hay wagon
# with ladder sides and bales to sit on, a landau with a boat of a body, buttoned seats, a folded hood and lanterns. All that
# turns with the horse (the fore-carriage: axle, shafts, the turntable) is drawn round the front axle, the body round the rear
# one; the wheels are turned by the game. The horse's middle stands REACH in front of the front axle. Sizes are the game's
# (Carriages/Model/CarriageKinds.cs), the look ports to Carriages/CarriageMeshes*.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/carriage.py -- OUT.png VIEW SAMPLES W H   (VIEW: gig, wagon, landau, each with 'back' or 'side' after it; row)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'marketlook.py').read().rsplit('if bpy.app.background:', 1)[0])
REACH = 2.35; CREAM = hexc('#f2e5c4'); LEATHER = hexc('#8a4f34'); BRASS = hexc('#e3b54e')

def spoked(b, r, w, spokes, paint, line=None, cap=BRASS):
    """A light wheel round the local y axis: a slim painted rim with a line on it, turned spokes, a brass cap on its hub (out: +y)."""
    seg = 32
    b.lathe((0, 0, 0), [(r - .012, -w * .5), (r, -w * .42), (r, w * .42), (r - .012, w * .5)], IRON, seg)
    b.lathe((0, 0, 0), [(r * .88, -w * .36), (r * .9, -w * .48), (r - .012, -w * .48), (r - .012, w * .48), (r * .9, w * .48), (r * .88, w * .36), (r * .88, -w * .36)], paint, seg)
    if line: b.lathe((0, 0, 0), [(r * .945, w * .49), (r * .96, w * .52), (r * .975, w * .49)], line, seg)
    for k in range(spokes):
        d = D(math.tau * k / spokes); b.sweep([d * r * .1 + Y * w * .3, d * r * .28 + Y * w * .26, d * r * .5 + Y * w * .1, d * r * .89], [w * .2, w * .3, w * .17, w * .22], [w * .18, w * .28, w * .16, w * .2], paint, 7)
        if line: b.sweep([d * r * .3 + Y * w * .24, d * r * .34 + Y * w * .22], [w * .31] * 2, [w * .29] * 2, line, 7)
    b.lathe((0, 0, 0), [(0, -w * 1.3), (.05, -w * 1.3), (.075, -w * .9), (.095, -w * .4), (.1, 0), (.095, w * .5), (.07, w * .95), (.055, w * 1.3)], paint, 14)
    b.lathe((0, 0, 0), [(.082, w * .7), (.088, w * .78), (.06, w * 1.3), (.058, w * 1.6), (.03, w * 1.85), (0, w * 1.9)], cap, 14)
def on_axle(b, x, y, z, fn):
    b.stack.append(b.xf @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(-math.pi / 2 if x > 0 else math.pi / 2, 4, 'Z')); fn(); b.pop()
def spring(b, x, y0, y1, z, half, col=IRON):
    """A pair of leaf springs like an eye, from the axle (y0) to what rides on it (y1)."""
    m = (y0 + y1) / 2; h = (y1 - y0) / 2
    for s in (-1, 1):
        for k in range(3):
            w = half * (1 - .28 * k); b.sweep([V(x, m + s * (h * (1 - (q * w / half) ** 2) - .012 * k), z + q * w) for q in (-1, -.6, 0, .6, 1)], [.028] * 5, [.008] * 5, shade(col, .05 * k), 4)
    for s in (-1, 1): b.cyl((x - .035, m, z + s * half), (x + .035, m, z + s * half), .02, .02, BRASS, 8)
    b.round_box((x, y1 - .01, z), (.075, .05, .13), .012, col, 1); b.round_box((x, y0 + .01, z), (.075, .05, .13), .012, col, 1)
def shafts(b, x0, y0, z0, col, gap=.45):
    """Two shafts of bent ash from the axle's bed along the horse's flanks, a breast collar's traces and tugs of leather, brass at their tips."""
    zt = -REACH - .5
    for s in (-1, 1):
        p = smooth3([(s * x0, y0, z0), (s * (x0 + .02), y0 + (.86 - y0) * .5, z0 - .3), (s * gap, .87, -1.3), (s * gap, .98, -1.9), (s * (gap - .02), 1.0, -REACH), (s * (gap + .02), .97, zt)], 14); p = [Vector(q) for q in p]
        b.sweep(p, [lerp3(.042, .026, i / 14) for i in range(15)], [lerp3(.05, .028, i / 14) for i in range(15)], col, 8)
        b.lathe(tuple(p[-1] - Y * .0), [(0, -.03), (.03, -.02), (.034, .01), (0, .034)], BRASS, 8)
        for z in (-REACH - .2,): b.sweep([V(s * (gap - .02), 1.0, z) + (X * s * math.cos(a) + Y * math.sin(a)) * .043 for a in [math.tau * k / 10 for k in range(11)]], [.028] * 11, [.007] * 11, LEATHER, 5)
        # the trace: from the collar's ring to the bar behind
        b.sweep([V(s * .36, 1.02, -REACH - .62), V(s * .4, .93, -REACH + .1), V(s * .42, .8, -1.25), V(s * .3, .64, -.86)], [.006] * 4, [.02] * 4, LEATHER, 5)
    b.sweep([V(-.4, .64, -.86), V(0, .63, -.9), V(.4, .64, -.86)], [.026, .034, .026], [.026, .034, .026], col, 8)

# ------------------------------------------------------------------ the seats: a rounded bench of buttoned cushions
def buttoned(b, c, u, n, w, h, col, nu, nv, puff=.035, hold=GOLD):
    """A padded face, w along u and h across, pulled in at its buttons."""
    c = Vector(c); u = Vector(u); n = Vector(n); v = n.cross(u); v = v if v.y > 0 or abs(v.y) < .3 else -v; g = []; mu, mv = nu * 4, nv * 4
    f = lambda i, j: abs(math.sin(math.pi * (i / 4 + j / 4) / 1) * math.sin(math.pi * (i / 4 - j / 4))) ** .5
    for i in range(mu + 1):
        row = []
        for j in range(mv + 1):
            e = min(i, mu - i, j, mv - j); row.append(c + u * (i / mu - .5) * w + v * (j / mv - .5) * h + n * (0 if e == 0 else puff * (.35 + .65 * f(i, j))))
        g.append(row)
    grid(b, g, col)
    for i in range(1, nu * 2):
        for j in range(1, nv * 2):
            if (i + j) % 2 == 0 and i % 1 == 0: p = c + u * (i / (nu * 2) - .5) * w + v * (j / (nv * 2) - .5) * h + n * puff * .4; b.sphere(tuple(p), .012, hold, 4, 6)
def roll(b, a, c, r, col): b.sweep([Vector(a), Vector(a).lerp(Vector(c), .5), Vector(c)], [r] * 3, [r] * 3, col, 10)

# ------------------------------------------------------------------ the gig
GR = .66
def gig(b, c1=hexc('#3f8f8a')):
    dk, line = dark(c1, .22), CREAM; wood = WD
    for s in (-1, 1): on_axle(b, s * .76, GR, 0, lambda: spoked(b, GR, .07, 14, light(c1, .08), line))
    gig_body(b, c1)
def gig_body(b, c1):
    dk, line = dark(c1, .22), CREAM
    b.cyl((-.76, GR, 0), (.76, GR, 0), .035, .035, IRON, 10); b.round_box((0, GR, 0), (1.1, .09, .09), .03, dk, 2)
    for s in (-1, 1): spring(b, s * .5, GR + .04, .84, 0, .42)
    shafts(b, .46, .8, .5, WL)
    for z in (-.62, .42): b.round_box((0, .8, z), (.98, .07, .08), .02, WK, 1)
    # the floor of boards, the dashboard bowed forward with a brass rail
    for k in range(6): b.round_box(((k - 2.5) * .185, .865, -.2), (.178, .05, 1.28), .01, shade(WL, .16 * (H(3, k) - .5)), 1)
    hw = .6; n = 10; dash = lambda t, x: V(x * (hw - .02 + .05 * t), .84 + .42 * t, -.84 - .16 * t ** 1.6 + .05 * abs(x) ** 3)
    for o in (0, .035):
        g = [[dash(t / 6, x / 6 - 1) + Z * o for x in range(13)] for t in range(7)]; grid(b, g, c1 if o == 0 else light(c1, .1))
    pipe(b, [tuple(dash(q, -1) + Z * .017) for q in (0, .5)] + [tuple(dash(1, x) + V(0, .02, .017)) for x in (-1, -.5, 0, .5, 1)] + [tuple(dash(q, 1) + Z * .017) for q in (.5, 0)], .02, BRASS, 22, 7)
    rosette(b, dash(.55, 0) - Z * .004, -X, V(0, .3, -1).normalized(), .1, GOLD, WHITE, 8)
    for s in (-1, 1): scroll(b, dash(.55, s * .4) - Z * .012, X * s, Y, .09, .018, 2.8, 1.1, .011, GOLD)
    # the body: a tub, its sides swept up from the step to the back in one line, panelled, a gilt line along the edge
    top = lambda z: 1.12 + .42 * max(0, (z + .3) / .8) ** 1.5 if z > -.3 else 1.12 - .2 * ((-.3 - z) / .16) ** 1.3
    zs = [-.46, -.4, -.34, -.28, -.18, -.06, .08, .22, .36, .5]
    for s in (-1, 1):
        out = lambda z, t: V(s * (hw - .06 + .1 * math.sin(math.pi * .5 * t)), .84 + (top(z) - .84) * t, z + .06 * t * (z > .3))
        grid(b, [[out(z, t / 5) for t in range(6)] for z in zs], c1); grid(b, [[out(z, t / 5) - X * s * .045 for t in range(6)] for z in zs], light(c1, .12))
        b.sweep([out(z, 1) - X * s * .022 for z in zs], [.036] * 10, [.026] * 10, WL, 8); b.sweep([out(z, .84) + X * s * .008 for z in zs[2:]], [.008] * 8, [.012] * 8, GOLD, 5); b.sweep([out(z, .16) + X * s * .008 for z in zs], [.008] * 10, [.012] * 10, GOLD, 5)
        c = out(.12, .5) + X * s * .006; scroll(b, c - Z * .1, -Z, Y, .09, .02, -.5, -1.2, .011, GOLD); scroll(b, c + Z * .1, Z, Y, .09, .02, -.5, -1.2, .011, GOLD); rosette(b, c, Z, X * s, .05, WHITE, GOLD)
        # the mudguard: a leaf over the wheel, on two irons
        arc = [math.radians(a) for a in range(-58, 74, 11)]; R_ = GR + .09
        rim = lambda a, x, o=0: V(s * (.76 + x), GR + math.cos(a) * (R_ + o), math.sin(a) * (R_ + o)); grid(b, [[rim(a, x, .02 * (1 - (x / .09) ** 2)) for x in (-.09, -.045, 0, .045, .09)] for a in arc], dk); grid(b, [[rim(a, x, -.012) for x in (-.09, .09)] for a in arc], dark(dk, .2))
        for x in (-.09, .09): b.sweep([rim(a, x) for a in arc], [.012] * len(arc), [.012] * len(arc), c1, 6)
        for a in (-.55, .75): b.sweep([rim(a, -.02, -.01), V(s * .62, .86, math.sin(a) * .62)], [.012] * 2, [.012] * 2, IRON, 5)
        # the step on its iron
        b.sweep([V(s * .5, .84, -.62), V(s * .66, .7, -.64), V(s * .68, .46, -.64)], [.014] * 3, [.014] * 3, IRON, 6); b.round_box((s * .7, .45, -.64), (.2, .025, .16), .01, IRON, 1)
        lantern_on(b, V(s * .7, 1.1, -.56), s, .85)
    # the seat: a box with a drawer line, a buttoned cushion, a padded back in a frame with a carved crest
    b.round_box((0, .98, .12), (2 * hw - .16, .24, .56), .02, dk, 1); b.round_box((0, 1.105, .1), (2 * hw - .1, .035, .66), .015, WL, 1)
    b.stack.append(b.xf @ Matrix.Translation((0, 1.165, .1))); cushion(b, (0, 0, 0), 2 * hw - .12, .15, .62, LEATHER, 10, CREAM); b.pop()
    tilt = Matrix.Translation((0, 1.16, .43)) @ Matrix.Rotation(.2, 4, 'X'); b.stack.append(b.xf @ tilt)
    b.round_box((0, .24, .03), (2 * hw - .06, .5, .05), .02, c1, 1); buttoned(b, (0, .24, .0), X, -Z, 2 * hw - .14, .42, LEATHER, 5, 2, .06); crest(b, 2 * hw - .02, .44, .47, .0, .06, WL, .1)
    rosette(b, V(0, .5, -.004), X, -Z, .05, GOLD, WHITE); b.pop()
    # a hamper strapped on behind
    b.round_box((0, .9, .72), (1.0, .05, .4), .015, WK, 1)
    for k in range(6): y = .95 + .05 * k; b.round_box((0, y, .73), (.72 + .02 * (k % 2), .052, .34 + .02 * (k % 2)), .02, shade(hexc('#c8915e'), .1 * (k % 2)), 2)
    b.round_box((0, 1.25, .73), (.77, .05, .38), .022, dark(hexc('#c8915e'), .1), 2)
    for s in (-1, 1): b.sweep([V(s * .22, .92, .915), V(s * .22, 1.26, .93), V(s * .22, 1.285, .73), V(s * .22, 1.26, .53)], [.024] * 4, [.006] * 4, LEATHER, 5); b.round_box((s * .22, 1.14, .935), (.07, .06, .015), .006, BRASS, 1)
    b.sweep([V(-.09, 1.275, .73), V(-.07, 1.33, .73), V(.07, 1.33, .73), V(.09, 1.275, .73)], [.014] * 4, [.012] * 4, LEATHER, 6)
def lantern_on(b, p, s, k=1.0):
    """A carriage lamp on its bracket: four panes in brass, a chimney over it, a tail below."""
    p = Vector(p); b.sweep([p + X * -s * .1, p + X * -s * .04 + Y * .01, p + Y * .02], [.012] * 3, [.012] * 3, IRON, 6)
    b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Scale(k, 4))
    b.lathe((0, 0, 0), [(0, -.1), (.018, -.08), (.03, -.05), (.02, -.02), (.05, .0), (.075, .02), (.075, .045), (0, .045)], BRASS, 10); b.box((0, .125, 0), (.105, .15, .105), hexc('#ffe7a3'))
    for x in (-1, 1):
        for z in (-1, 1): b.cyl((x * .055, .04, z * .055), (x * .055, .21, z * .055), .01, .01, BRASS, 6)
    b.lathe((0, 0, 0), [(.095, .2), (.09, .225), (.06, .25), (.035, .26), (.035, .3), (.055, .305), (.045, .33), (0, .35)], BRASS, 10); b.pop()

# ------------------------------------------------------------------ the hay wagon
WB = 2.25; WF, WRr = .42, .58
def wagon4(b, c1=hexc('#b5503c')):
    for s in (-1, 1):
        on_axle(b, s * .86, WRr, 0, lambda: wheel(b, WRr, .11, 12, light(c1, .1))); on_axle(b, s * .8, WF, -WB, lambda: wheel(b, WF, .11, 10, light(c1, .1)))
    b.stack.append(b.xf @ Matrix.Translation((0, 0, -WB))); wagon_fore(b, c1); b.pop(); wagon_body(b, c1)
def wagon_fore(b, c1):
    b.cyl((-.82, WF, 0), (.82, WF, 0), .04, .04, IRON, 8); b.round_box((0, WF + .05, 0), (1.3, .16, .17), .03, WK, 2); b.round_box((0, .72, 0), (1.05, .12, .2), .03, WD, 2)
    for s in (-1, 1): b.round_box((s * .46, .62, 0), (.1, .16, .15), .02, WK, 1); b.beam(V(s * .34, .6, .42), V(s * .42, .62, -.85), .08, .09, WK)
    b.lathe((0, .775, 0), [(0, 0), (.36, 0), (.38, .015), (.36, .03), (0, .03)], IRON, 20)
    shafts(b, .42, .64, -.7, WL)
def wagon_body(b, c1):
    dk, li = dark(c1, .2), light(c1, .14); y0 = .94; z0, z1 = -WB - .62, .82; hw = .78; mid = (z0 + z1) / 2; ln = z1 - z0
    b.cyl((-.9, WRr, 0), (.9, WRr, 0), .045, .045, IRON, 8); b.round_box((0, WRr + .05, 0), (1.4, .18, .18), .03, WK, 2); b.round_box((0, .77, 0), (1.2, .16, .2), .03, WD, 2)
    b.beam(V(0, .68, .1), V(0, .74, -WB + .1), .12, .13, WK); b.lathe((0, .81, -WB), [(0, 0), (.34, 0), (.36, .015), (.34, .03), (0, .03)], IRON, 20)
    for z in (z0 + .1, -WB, -1.1, 0, z1 - .1): b.round_box((0, .865, z), (2 * hw - .04, .07, .1), .015, WK, 1)
    n = 9
    for k in range(n): b.round_box(((k - (n - 1) / 2) * 2 * hw / n, y0 - .02, mid), (2 * hw / n - .008, .055, ln), .01, shade(WL, .2 * (H(7, k) - .5)), 1)
    zc = z0 + .98     # (behind it the box ends and the ladders begin)
    for s in (-1, 1):
        # a painted board along the bed, a swept ladder over it, its rungs leaning out
        b.round_box((s * hw, 1.02, (zc + z1) / 2), (.05, .2, z1 - zc), .015, c1, 1); b.sweep([V(s * (hw + .028), 1.09, zc + .05), V(s * (hw + .028), 1.09, z1 - .05)], [.006] * 2, [.012] * 2, CREAM, 5); b.sweep([V(s * (hw + .028), .95, zc + .05), V(s * (hw + .028), .95, z1 - .05)], [.006] * 2, [.012] * 2, CREAM, 5)
        m = 12; at = lambda t: V(s * (hw + .15 + .05 * math.sin(math.pi * t)), 1.52 + .16 * abs(2 * t - 1) ** 2.4, lerp3(zc, z1 + .06, t))
        b.sweep([at(k / m) for k in range(m + 1)], [.036] * (m + 1), [.036] * (m + 1), WD, 8)
        for k in range(m + 1): p = at((k + .5) / (m + 1)); q = V(s * hw, 1.1, p.z); b.sweep([q, q.lerp(p, .5), p], [.02, .024, .018], [.02, .024, .018], WL, 6)
        for k in range(5): rosette(b, V(s * (hw + .026), 1.02, lerp3(zc + .3, z1 - .3, k / 4)), Z, X * s, .055, WHITE if k % 2 else GOLD, c1 if k % 2 else WHITE)
        for z in (zc, z1 - .03): b.round_box((s * hw, 1.2, z), (.09, .62, .09), .025, WK, 2); b.sphere((s * hw, 1.55, z), .055, GOLD, 6, 9)
        # bales to sit on, two to a side
        for k in range(2): bale(b, V(s * .5, y0 + .01, zc + .72 + 1.06 * k), 1.02, .42, .4, 11 + k + (2 if s > 0 else 0))
        b.sweep([V(s * hw, .92, z1 - .1), V(s * (hw + .12), .5, z1 - .1)], [.012] * 2, [.012] * 2, IRON, 5)
    # the tail gate, a lantern on a crooked pole beside it, a sprig in the ladders
    b.round_box((0, 1.14, z1), (2 * hw - .1, .4, .05), .015, c1, 1)
    for y in (1.02, 1.26): b.round_box((0, y, z1 + .03), (2 * hw - .16, .05, .03), .01, dk, 1)
    rosette(b, V(0, 1.14, z1 + .028), -X, Z, .1, GOLD, WHITE, 8)
    for s in (-1, 1): scroll(b, V(s * .3, 1.14, z1 + .036), X * s, Y, .09, .02, 2.8, 1.1, .012, CREAM)
    pipe(b, [(hw, 1.5, z1 - .02), (hw + .02, 2.0, z1 + .02), (hw - .06, 2.3, z1 + .12), (hw - .22, 2.28, z1 + .2)], .024, WK, 12, 7); b.sweep([V(hw - .22, 2.28, z1 + .2), V(hw - .22, 2.16, z1 + .2)], [.006] * 2, [.006] * 2, IRON, 4); lantern_on(b, V(hw - .22, 1.82, z1 + .2), 0, 1.0)
    # the driver's box: a chest with a seat board and a patched cushion, a footboard sloping up before it
    zb = z0 + .66; b.round_box((0, 1.13, zb), (1.36, .36, .46), .025, c1, 2)
    for s in (-1, 1): panel(b, V(s * .33, 1.12, zb - .235), X, -Z, .58, .26, dk, li, .045, .02)
    b.round_box((0, 1.33, zb - .01), (1.5, .05, .56), .02, WL, 2); b.stack.append(b.xf @ Matrix.Translation((0, 1.4, zb))); cushion(b, (0, 0, 0), 1.36, .13, .5, hexc('#5678a8'), 10, CREAM); b.pop()
    for s in (-1, 1): b.sweep([V(s * .72, 1.34, zb + .2), V(s * .74, 1.62, zb + .28), V(s * .74, 1.7, zb + .3)], [.028, .026, .024], [.028, .026, .024], WK, 7)
    b.sweep([V(x * .76, 1.7 + .05 * (1 - x * x), zb + .3 + .05 * (1 - x * x)) for x in (-1, -.5, 0, .5, 1)], [.05] * 5, [.026] * 5, WD, 8, 3)
    for k in range(4): z = z0 - .0 - .1 * k; b.beam(V(-.7, .97 + .055 * k, z), V(.7, .97 + .055 * k, z), .096, .035, shade(WL, .16 * (H(9, k) - .5)))
    for s in (-1, 1): b.sweep([V(s * .6, .9, z0 + .3), V(s * .6, .93, z0), V(s * .6, 1.12, z0 - .36)], [.024] * 3, [.03] * 3, WK, 6)
def bale(b, p, l, w, h, seed):
    """A bale of straw, l along z: bound twice, bristling at its edges."""
    b.stack.append(b.xf @ Matrix.Translation(p)); b.round_box((0, h / 2, 0), (w, h, l), .05, STRAW, 3)
    for z in (-l * .25, l * .25): b.sweep([V(x * (w / 2 + .004), h / 2 + y * (h / 2 + .004), z) for x, y in ((-.86, 1), (.86, 1), (1, .82), (1, -.82), (.86, -1), (-.86, -1), (-1, -.82), (-1, .82), (-.86, 1))], [.012] * 9, [.012] * 9, hexc('#9a7340'), 5)
    for k in range(46):
        q = H(seed, k); z = (H(seed + 1, k) - .5) * l * .98; f = int(q * 4); x = (H(seed + 2, k) - .5) * w * .95
        base, d = ((V(x, h, z), V(.4 * (H(seed + 3, k) - .5), .5, 1.2 * (H(seed + 4, k) - .5))), (V(w / 2, h * H(seed + 5, k), z), V(.6, .2, 1.4 * (H(seed + 4, k) - .5))), (V(-w / 2, h * H(seed + 5, k), z), V(-.6, .2, 1.4 * (H(seed + 4, k) - .5))), (V(x, h * H(seed + 5, k), (l / 2) * (1 if x > 0 else -1)), V(.6 * (H(seed + 4, k) - .5), .2, 1 if x > 0 else -1)))[f]
        d = d.normalized(); b.sweep([base - d * .02, base + d * .05, base + d * .1 - Y * .015], [.007, .006, .002], [.004, .004, .002], shade(STRAW, .3 * (H(seed + 6, k) - .4)), 4)
    b.pop()

# ------------------------------------------------------------------ the landau
LB = 2.15; LF, LR = .42, .6
def landau(b, c1=hexc('#4f6bd8')):
    for s in (-1, 1):
        on_axle(b, s * .84, LR, 0, lambda: spoked(b, LR, .075, 14, CREAM, GOLD)); on_axle(b, s * .76, LF, -LB, lambda: spoked(b, LF, .075, 12, CREAM, GOLD))
    b.stack.append(b.xf @ Matrix.Translation((0, 0, -LB))); landau_fore(b, c1); b.pop(); landau_body(b, c1)
def landau_fore(b, c1):
    dk = dark(c1, .25); b.cyl((-.76, LF, 0), (.76, LF, 0), .035, .035, IRON, 8); b.round_box((0, LF + .02, 0), (1.16, .1, .11), .03, dk, 2)
    for s in (-1, 1): spring(b, s * .46, LF + .06, .78, 0, .4); b.sweep([V(s * .3, .8, .4), V(s * .4, .74, 0), V(s * .42, .66, -.7)], [.03] * 3, [.035] * 3, dk, 7)
    b.round_box((0, .8, 0), (1.06, .08, .16), .025, dk, 2); b.lathe((0, .84, 0), [(0, 0), (.34, 0), (.36, .012), (.34, .025), (0, .025)], BRASS, 22); shafts(b, .42, .66, -.62, CREAM)
def landau_body(b, c1):
    dk, li = dark(c1, .25), light(c1, .12); red = hexc('#a83a44'); n = 24; Z0, Z1 = -1.72, .62   # the boat of a body
    b.cyl((-.84, LR, 0), (.84, LR, 0), .038, .038, IRON, 8); b.round_box((0, LR + .02, 0), (1.3, .11, .12), .03, dk, 2)
    for s in (-1, 1): spring(b, s * .56, LR + .07, .86, 0, .46)
    b.sweep([V(0, LR + .1, .02), V(0, .7, -.5), V(0, .74, -1.4), V(0, .86, -LB + .02)], [.06] * 4, [.05] * 4, dk, 8); b.lathe((0, .865, -LB), [(0, 0), (.33, 0), (.35, .012), (.33, .025), (0, .025)], BRASS, 22)
    mid, half = (Z0 + Z1) / 2, (Z1 - Z0) / 2
    top = lambda q: 1.33 + .3 * abs(q) ** 2.6                       # the edge swings up to either end
    bot = lambda q: .8 + .4 * max(0, abs(q) - .42) ** 1.7 / .58 ** 1.7
    wide = lambda q, t: (.5 + .2 * math.sin(math.pi / 2 * min(1, t * 1.25))) * (1 - .16 * abs(q) ** 3)
    def side(s, q, t, o=0.0): return V(s * (wide(q, t) + o), bot(q) + (top(q) - bot(q)) * t, mid + q * (half + .1 * t * abs(q)))
    qs = [2 * i / n - 1 for i in range(n + 1)]; ts = [0, .12, .3, .5, .7, .86, 1]
    for s in (-1, 1):
        grid(b, [[side(s, q, t) for t in ts] for q in qs], lambda i, j: c1 if 1 <= j <= 4 else dk); grid(b, [[side(s, q, t, -.05) for t in ts] for q in qs], red)
        b.sweep([side(s, q, 1, -.024) + Y * .008 for q in qs], [.042] * (n + 1), [.026] * (n + 1), CREAM, 8)
        for t in (.12, .86): b.sweep([side(s, q, t, .006) for q in qs], [.01] * (n + 1), [.013] * (n + 1), GOLD, 5)
        # the door: a raised panel with the wearer's flower, a handle, the step under it
        for z in (-.24, .24): q = z / half; b.sweep([side(s, q, t, .008) for t in ts], [.012] * 7, [.012] * 7, GOLD, 5)
        c = side(s, 0, .5, .01); rosette(b, c, Z, X * s, .13, GOLD, WHITE, 8)
        for w in (-1, 1): scroll(b, side(s, w * .52, .52, .012), Z * w, Y, .13, .02, 2.6, 1.25, .014, GOLD); scroll(b, side(s, w * .74, .56, .012), -Z * w, Y, .07, .015, 0, 1.1, .011, GOLD)
        b.sweep([side(s, .13, .72, .02) + Z * d for d in (-.05, 0, .05)], [.013] * 3, [.013] * 3, BRASS, 6)
        for z in (-.16, .16): b.sweep([V(s * .5, .82, mid + z), V(s * .7, .66, mid + z), V(s * .74, .47, mid + z)], [.013] * 3, [.013] * 3, IRON, 6)
        b.round_box((s * .78, .46, mid), (.24, .03, .44), .012, dk, 1); b.round_box((s * .78, .478, mid), (.2, .012, .4), .005, hexc('#6b6660'), 1)
        # guards over the wheels, like leaves
        for zc, r, a0, a1 in ((0, LR + .1, -62, 70), (-LB, LF + .1, -52, 40)):
            if zc: continue
            arc = [math.radians(lerp3(a0, a1, k / 10)) for k in range(11)]; P_ = lambda a, x, o=0: V(s * (.84 + x), LR + math.cos(a) * (r + o), zc + math.sin(a) * (r + o))
            grid(b, [[P_(a, x, .022 * (1 - (x / .1) ** 2)) for x in (-.1, -.05, 0, .05, .1)] for a in arc], dk); grid(b, [[P_(a, x, -.012) for x in (-.1, .1)] for a in arc], dark(dk, .2))
            for x in (-.1, .1): b.sweep([P_(a, x) for a in arc], [.012] * 11, [.012] * 11, GOLD, 5)
            for a in (-.5, .8): b.sweep([P_(a, -.03, -.01), V(s * .56, .92, zc + math.sin(a) * .5)], [.012] * 2, [.012] * 2, IRON, 5)
        lantern_on(b, side(s, -.93, .9, .13), s, 1.0)
    for e in (-1, 1):       # its ends, bowed, and the keel between
        m = 8; grid(b, [[side(1, e, t).lerp(side(-1, e, t), x / m) + Z * e * .09 * math.sin(math.pi * x / m) for x in range(m + 1)] for t in ts], lambda i, j: c1 if 1 <= i <= 4 else dk); grid(b, [[side(1, e, t, -.05).lerp(side(-1, e, t, -.05), x / m) + Z * e * (.09 * math.sin(math.pi * x / m) - .05) for x in range(m + 1)] for t in ts], red)
        b.sweep([side(1, e, 1, -.024).lerp(side(-1, e, 1, -.024), x / m) + Z * e * (.09 * math.sin(math.pi * x / m) - .02) + Y * .008 for x in range(m + 1)], [.042] * 9, [.026] * 9, CREAM, 8)
        for t in (.12, .86): b.sweep([side(1, e, t).lerp(side(-1, e, t), x / m) + Z * e * (.09 * math.sin(math.pi * x / m) + .006) for x in range(m + 1)], [.01] * 9, [.013] * 9, GOLD, 5)
    grid(b, [[side(1, q, 0).lerp(side(-1, q, 0), x / 3) for x in range(4)] for q in qs], dk)
    b.round_box((0, .845, mid), (.96, .05, 1.2), .01, WL, 1); b.round_box((0, .876, mid), (.7, .012, .9), .005, hexc('#7a2e3a'), 1)
    # two benches face to face, buttoned, their backs along the ends
    for e in (-1, 1):
        zc = mid + e * .78; b.round_box((0, 1.0, zc), (1.04, .3, .46), .03, dk, 1); b.stack.append(b.xf @ Matrix.Translation((0, 1.19, zc))); cushion(b, (0, 0, 0), 1.12, .15, .56, red, 10, GOLD); b.pop()
        b.stack.append(b.xf @ Matrix.Translation((0, 1.24, mid + e * 1.09)) @ Matrix.Rotation(e * .16, 4, 'X')); buttoned(b, (0, .2, 0), X, -Z * e, 1.1, .42, red, 5, 2, .07); roll(b, (-.52, .43, e * .01), (.52, .43, e * .01), .055, red); b.pop()
    # the hood folded behind: pleats of dark leather over its bows
    for k in range(5):
        a = .1 + .17 * k; r = .5 + .035 * k; p = [V(x * .74, 1.6 + math.sin(a) * r * (1 - .5 * abs(x) ** 6) - .1 * abs(x) ** 4 + .02 * k, mid + half - .02 + math.cos(a) * r * (1 - abs(x) ** 5) + .06) for x in (-1, -.92, -.75, -.4, 0, .4, .75, .92, 1)]
        b.sweep(p, [.05] * 9, [.07] * 9, shade(hexc('#4a3a3e'), .06 * (k % 2)), 8, 2.4)
    for s in (-1, 1): b.sweep([V(s * .73, 1.5, mid + half - .2), V(s * .77, 1.72, mid + half + .1), V(s * .7, 1.95, mid + half + .28)], [.014] * 3, [.014] * 3, BRASS, 6); b.sphere((s * .765, 1.7, mid + half + .08), .035, BRASS, 6, 8)
    # the driver's box on its scrolled irons before the body, a dashboard with a rail
    zb = -LB + .02; y = 1.34
    for s in (-1, 1): b.sweep([V(s * .4, .9, zb + .1), V(s * .52, 1.05, zb + .3), V(s * .5, y - .12, zb + .22)], [.022] * 3, [.022] * 3, IRON, 6); b.sweep([V(s * .4, .9, zb - .1), V(s * .46, .94, zb - .42), V(s * .46, 1.0, zb - .62)], [.026] * 3, [.026] * 3, IRON, 6)
    b.round_box((0, y - .15, zb + .06), (1.1, .3, .44), .05, c1, 2); panel(b, V(0, y - .15, zb - .17), X, -Z, .98, .24, GOLD, li, .025, .02); b.round_box((0, 1.0, zb + .04), (.8, .22, .34), .03, dk, 1)
    b.stack.append(b.xf @ Matrix.Translation((0, y + .05, zb + .06))); cushion(b, (0, 0, 0), 1.24, .15, .5, red, 10, GOLD); b.pop()
    pipe(b, [(-.62, y + .02, zb + .22), (-.64, y + .22, zb + .32), (-.5, y + .3, zb + .36), (0, y + .32, zb + .38), (.5, y + .3, zb + .36), (.64, y + .22, zb + .32), (.62, y + .02, zb + .22)], .022, BRASS, 20, 7)
    b.round_box((0, 1.0, zb - .42), (1.1, .04, .5), .012, WL, 1); g = lambda t, x: V(x * .58, 1.0 + .36 * t, zb - .66 - .16 * t ** 1.5 + .06 * abs(x) ** 3)
    for o, c in ((0, c1), (.035, li)): grid(b, [[g(t / 5, x / 6 - 1) + Z * o for x in range(13)] for t in range(6)], c)
    pipe(b, [tuple(g(0, -1) + Z * .017), tuple(g(.5, -1) + Z * .017)] + [tuple(g(1, x) + V(0, .02, .017)) for x in (-1, -.5, 0, .5, 1)] + [tuple(g(.5, 1) + Z * .017), tuple(g(0, 1) + Z * .017)], .02, GOLD, 22, 7)
    rosette(b, g(.5, 0) - Z * .005, -X, -Z, .11, GOLD, WHITE, 8)
    for s in (-1, 1): scroll(b, g(.5, s * .45) - Z * .012, X * s, Y, .1, .02, 2.8, 1.1, .012, GOLD)

# ------------------------------------------------------------------ who draws it and who sits in it, for the size only
def dummy_horse(b, z):
    b.sphere((0, 1.15, z), .01, IRON); b.capsule((0, 1.12, z - .45), (0, 1.14, z + .5), .33, hexc('#b98a5a'), 14); b.sweep([V(0, 1.25, z - .6), V(0, 1.6, z - .82), V(0, 1.9, z - .98)], [.13, .11, .11], [.22, .16, .14], hexc('#b98a5a'), 10); b.sweep([V(0, 1.95, z - .95), V(0, 1.75, z - 1.25), V(0, 1.6, z - 1.42)], [.13, .1, .08], [.15, .11, .08], hexc('#b98a5a'), 10)
    for x in (-.18, .18):
        for d in (-.46, .5): b.cyl((x, 0, z + d), (x, .95, z + d), .06, .1, hexc('#8a6340'), 8)
    b.sweep([V(0, 1.32, z + .82), V(0, 1.1, z + 1.08), V(0, .5, z + 1.02)], [.06, .09, .03], [.06, .09, .03], hexc('#5a3a28'), 8)
def dummy(b, x, y, z, yaw, col):
    b.stack.append(b.xf @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(yaw, 4, 'Y')); b.capsule((0, .12, 0), (0, .42, 0), .17, col, 12); b.sphere((0, .82, 0), .3, hexc('#f0c49c'), 12, 16); b.sphere((0, .9, .05), .3, hexc('#6b4129'), 12, 16)
    for s in (-1, 1): b.capsule((s * .1, .07, -.05), (s * .1, .07, -.38), .08, dark(col, .3), 8); b.capsule((s * .1, .07, -.38), (s * .1, -.34, -.4), .075, dark(col, .3), 8)
    b.pop()
if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); FOLK = 'folk' in ARG
    sc = sketch_scene('Carriage', (30, 30, 16), (0.36, 0.55, 0.22), 'Grass')
    KIND = VIEW.replace('back', '').replace('side', '').replace('top', ''); FN = {'gig': gig, 'wagon': wagon4, 'landau': landau}
    for i, k in enumerate(FN if KIND == 'row' else [KIND]):
        b = FB(); FN[k](b); b.build(k, i * 3.2); print(k, sum(len(f) - 2 for f in b.f), 'triangles')
        d = FB(); dummy_horse(d, (0 if k == 'gig' else -(WB if k == 'wagon' else LB)) - REACH)
        cols = [hexc(c) for c in ('#d9553f', '#5fa38f', '#e8a33a', '#a77be0', '#4f6bd8', '#f08fb0')]
        ST = {'gig': [(-.29, 1.235, .06, 0), (.29, 1.235, .06, 0)], 'wagon': [(-.34, 1.46, -WB + .02, 0), (.34, 1.46, -WB + .02, 0)] + [(s * .52, 1.35, -WB + 1.08 + 1.06 * k, s * math.pi / 2) for k in range(2) for s in (-1, 1)],
              'landau': [(-.3, 1.46, -LB + .06, 0), (.3, 1.46, -LB + .06, 0)] + [(s * .28, 1.26, -.55 + e * .74, 0 if e > 0 else math.pi) for e in (-1, 1) for s in (-1, 1)]}[k]
        if FOLK:
            for j, q in enumerate(ST): dummy(d, *q, cols[j])
        d.build(k + '_folk', i * 3.2)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    m = {'gig': .7, 'wagon': 1.35, 'landau': 1.2, 'row': 1.6}[KIND]     # (blender's x, y, z: right, toward the front, up)
    at, frm, ln = ((0, m, 1.0), (-4.6, 4.6 + m, 2.5), 42)
    if 'back' in VIEW: at, frm = (0, m * .5, 1.05), (4.2, -4.4, 3.1)
    if 'side' in VIEW: at, frm = (0, m, 1.0), (-7, m, 1.5)
    if 'top' in VIEW: at, frm = (0, m * .8, 1.1), (-2.4, m * .8 - 1.8, 4.2)
    if KIND == 'row': at, frm, ln = (3.2, 1.2, .9), (-2.5, 10, 3.6), 40
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
