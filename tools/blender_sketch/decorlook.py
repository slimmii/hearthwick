# The big things that stand about in the valley, made to look built (game metres, y up, fronts at -z): the tower mill with its
# reefing stage, an ogee cap of shingles, a tail pole and twisted sails with red hems; the barn (boards, stone foot, a swept
# roof, hay tumbling out of the loft under a hoist); the shepherd's hut on its cartwheels; the lighthouse on its rocks; a
# sailing boat with a patched sail; a wooden bridge between stone piers; the harbour's treadwheel crane. Sizes are the
# game's (WorldDecor.cs, WorldDecor.Windmill.cs, WorldDressing.cs). Ports to Scripts/World/WorldDecor.Look.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/decorlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: mill, barn, hut, light, ship, bridge)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'yardlook.py').read().rsplit('if bpy.app.background:', 1)[0])
_stalk = flower      # (a house's flower looks along an axis, a garden's stands on a stalk)
def flower(b, p, h, *a): (_stalk if isinstance(h, (int, float)) else blossom)(b, p, h, *a)
PLASTER = hexc('#f4ead6'); REDC = hexc('#d9553f'); HAY = hexc('#e3bd5a'); SAIL = hexc('#fbf4e4')
YD = lambda a: V(-math.sin(a), 0, -math.cos(a))           # the game's yaw: 0 looks at -z
def at_(b, x, y, z, yaw=0): b.stack.append(b.xf @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(yaw, 4, 'Y'))
def tube(b, pts, r, col, seg=6): pts = [Vector(p) for p in pts]; b.sweep(pts, [r] * len(pts), [r] * len(pts), col, seg)
def ring(b, y, r, w, d, col, n=28): g = [[YD(math.tau * i / n) * q + Y * (y + h) for q, h in ((r, -w), (r + d, -w * .8), (r + d, w * .8), (r, w))] for i in range(n)]; b_ = [[g[i][k] for i in range(n)] for k in range(4)]; grid(b, b_, col, True)

# ------------------------------------------------------------------ the mill
MF, MY0, MY1, MR0, MR1 = .5, .5, 9.0, 3.4, 2.5
MO = lambda y: MR0 + (MR1 - MR0) * (y - MY0) / (MY1 - MY0)
def mill_window(b, a, y, w=.62, h=.84, shut=REDC, flowers=True):
    p = YD(a) * (MO(y) + .02) + Y * (y - h / 2); u = V(-math.cos(a), 0, math.sin(a)); n = YD(a)
    window_dress(b, p, u, n, w, h, int(a * 9 + y * 5), shut, flowers)
    for s in (-1, 1): box3(b, p + u * s * (w / 2 + .05) + Y * h / 2, u, n, .1, h + .12, .14, WK)
    box3(b, p - Y * .04 + n * .04, u, n, w + .3, .09, .24, WD)
    for k in range(5): t = (k - 2) / 2; q = p + Y * (h + .1 + .05 * (1 - t * t)) + u * t * (w * .5); at = Matrix(); pillow(b, q - u * .09, u, Y, n, .17, .22, .09, shade(Greys[k % 5], .1), 7 * k + int(y), .025, .01)
def mill_tower(b):
    n = 40
    g = [[YD(math.tau * i / n) * MO(y) + Y * y for i in range(n)] for y in [MY0 + (MY1 - MY0) * k / 14 for k in range(15)]]
    grid(b, g, lambda i, j: shade(PLASTER, .05 * (vnoise2(j * .5, i * .6, 3) - .5) - (.1 * max(0, 1 - i / 3))), True)
    for r in range(3): ring_stones(b, 3.86 - .06 * r, -.3 + r * .27, -.03 + r * .27, 26, .5, 31 + r)
    wall = lambda a0, y: (lambda s: (YD(a0 + s / MO(y)) * (MO(y) + .015), V(-math.cos(a0 + s / MO(y)), 0, math.sin(a0 + s / MO(y))), YD(a0 + s / MO(y))))
    for a, y, sd in ((.95, 1.25, 4), (-1.3, 5.3, 9), (.5, 7.6, 11), (-.42, 5.0, 17), (2.6, 2.6, 21), (-2.4, 6.6, 25)): bare_brick(b, wall(a, y), 0, y, sd)
    # the door under an arch of stones, a millstone against the wall, a lantern, a step
    dw, dh = 1.6, 2.35; z = -MO(MF) - .02
    for i in range(6): x = (i - 2.5) * dw / 6; b.round_box((x, MF + dh / 2, z + .02), (dw / 6 - .012, dh, .07), .015, shade(hexc('#3f8a6a'), .16 * (H(i, 3) - .5)), 1)
    for y in (.4, 1.75):
        b.round_box((.12, MF + y, z - .03), (dw * .82, .09, .03), .01, IRON, 1); b._emit([V(-.55, MF + y - .11, z - .035), V(-.72, MF + y, z - .035), V(-.55, MF + y + .11, z - .035), V(-.5, MF + y, z - .035)], [(0, 1, 2, 3)], IRON, False)
        for x in (.6, .3, 0, -.3): rivet(b, V(x, MF + y, z - .045), V(0, 0, -1), .022, IRON)
    b.sweep([V(-.55 + .07 * math.cos(a), MF + 1.1 + .07 * math.sin(a), z - .05) for a in [math.tau * i / 10 for i in range(11)]], [.012] * 11, [.012] * 11, GOLD, 5)
    for s in (-1, 1):
        y = MF
        for k in range(6): h = dh / 6; w = .34 if k % 2 else .24; b.round_box((s * (dw / 2 + w / 2), y + h / 2, z + .02), (w, h - .02, .26), .03, shade(Greys[(k + (s > 0)) % 5], .12), 1); y += h
    for k in range(9): a0, a1 = math.pi * k / 9 + .015, math.pi * (k + 1) / 9 - .015; r0, r1 = .86, 1.2 + (.08 if k == 4 else 0); f = lambda a, r: V(math.cos(a) * r, MF + dh - .42 + math.sin(a) * r * .72, z - .1); q = [f(a0, r0), f(a1, r0), f(a1, r1), f(a0, r1)]; b._emit(q, [(0, 1, 2, 3)], shade(Greys[k % 5], .14), False); [b.quad(q[i], q[(i + 1) % 4], q[(i + 1) % 4] + Z * .25, q[i] + Z * .25, shade(Greys[k % 5], -.05)) for i in range(4)]
    b._emit([V(math.cos(math.pi * k / 10) * .87, MF + dh - .42 + math.sin(math.pi * k / 10) * .87 * .72, z - .02) for k in range(11)], [tuple(range(11))], hexc('#5b4a3a'), False)
    rosette(b, V(0, MF + dh - .02, z - .05), X, V(0, 0, -1), .16, GOLD, REDC, 8)
    for k, (w, y) in enumerate(((2.3, .12), (1.9, .3))): b.round_box((0, y, -3.95 + .28 * k), (w, .2, .62), .04, shade(STONE, .1), 2)
    wall_lantern(b, V(1.25, 2.3, -3.02), X, V(0, 0, -1))
    m = V(-1.95, .93, -3.42); at_(b, *m, .5); b.stack.append(b.xf @ Matrix.Rotation(math.radians(80), 4, 'X')); b.lathe((0, 0, 0), [(.17, -.12), (.78, -.12), (.82, -.08), (.82, .08), (.78, .12), (.17, .12), (.17, -.12)], light(STONE, .05), 24)
    for k in range(8): a = math.tau * k / 8; b.sweep([D(a) * .22 + Y * .125, D(a + .22) * .74 + Y * .125], [.018] * 2, [.008] * 2, dark(STONE, .3), 4); b.sweep([D(a) * .22 - Y * .125, D(a + .22) * .74 - Y * .125], [.018] * 2, [.008] * 2, dark(STONE, .3), 4)
    b.pop(); b.pop()
    # climbing roses on the left, hoops of oak
    vine(b, wall(1.55, 2.0), 0, -.02, 3.4, 7, lambda s, y: True, .2, 1.0)
    for y in (4.05, 6.6): ring(b, y, MO(y) - .02, .1, .07, WD, 36)
    # the reefing stage: a ring of boards on braces, a rail of turned balusters
    ys, ro = 3.62, 3.86; K = 28
    for k in range(K):
        a0, a1 = math.tau * k / K + .006, math.tau * (k + 1) / K - .006; ri = MO(ys) - .03; c = shade(WL, .2 * (H(k, 5) - .5)); p = [YD(a0) * ri, YD(a1) * ri, YD(a1) * ro, YD(a0) * ro]
        b._emit([q + Y * ys for q in p] + [q + Y * (ys - .07) for q in p], [(0, 1, 2, 3), (7, 6, 5, 4), (2, 3, 7, 6)], c, False)
    ring(b, ys - .1, ro - .1, .08, .07, WK, 28)
    for k in range(14):
        a = math.tau * (k + .5) / 14; d = YD(a); b.beam(d * (MO(ys) - .05) + Y * (ys - .12), d * (ro - .03) + Y * (ys - .12), .1, .12, WK)
        b.sweep([d * (MO(2.75) + .02) + Y * 2.72, d * (MO(3.0) + .2) + Y * 3.05, d * (ro - .16) + Y * 3.46], [.055, .06, .05], [.055, .06, .05], WD, 6)
        b.lathe(tuple(d * (ro - .07)), [(.055, ys), (.055, ys + .1), (.035, ys + .16), (.05, ys + .4), (.03, ys + .62), (.055, ys + .7), (.055, ys + .82), (.07, ys + .85), (.045, ys + .92), (0, ys + .95)], WHITE, 8)
        for q in range(1, 4): e = YD(a + math.tau / 14 * q / 4) * (ro - .07); b.sweep([e + Y * ys, e + Y * (ys + .22), e + Y * (ys + .72)], [.016, .026, .016], [.016, .026, .016], WHITE, 6)
    tube(b, [YD(math.tau * k / 42) * (ro - .07) + Y * (ys + .74) for k in range(43)], .038, REDC, 6)
    for k in (0, 1, 13, 12, 5, 8): flower_box(b, YD(math.tau * (k + 1) / 14) * (ro + .06) + Y * (ys + .5), V(-math.cos(math.tau * (k + 1) / 14), 0, math.sin(math.tau * (k + 1) / 14)), YD(math.tau * (k + 1) / 14), .95, k + 3)
    for a, y in ((1.9, 2.1), (-2.2, 2.1), (.62, 5.6), (-.85, 6.0), (2.6, 5.4), (-2.6, 5.4), (0, 6.95)): mill_window(b, a, y)
def mill_cap(b):
    # an ogee of shingles over a carved curb, a gable for the shaft, a tail pole to turn it by
    prof = [(3.02, 8.72), (3.0, 9.1), (2.72, 9.75), (2.2, 10.35), (1.5, 10.8), (.85, 11.1), (.42, 11.4), (.2, 11.8)]
    ring(b, 8.86, MR1 - .02, .16, .42, WK, 32)
    for k in range(32): a = math.tau * k / 32; b._emit([YD(a - .09) * 2.98 + Y * 8.78, YD(a + .09) * 2.98 + Y * 8.78, YD(a + .055) * 3.0 + Y * 8.55, YD(a) * 3.0 + Y * 8.46, YD(a - .055) * 3.0 + Y * 8.55], [tuple(range(5))], (WHITE, REDC)[k % 2], False)
    sh = hexc('#8a5a48')
    rows = []
    for i in range(len(prof) - 1):
        (r0, y0), (r1, y1) = prof[i], prof[i + 1]; m = max(1, round(math.hypot(r1 - r0, y1 - y0) / .32))
        for q in range(m): rows.append((lerp3(r0, r1, q / m), lerp3(y0, y1, q / m), lerp3(r0, r1, (q + 1) / m), lerp3(y0, y1, (q + 1) / m)))
    for j, (r0, y0, r1, y1) in enumerate(rows):
        cnt = max(8, round(math.tau * r0 / .36)); sl = V(r1 - r0, y1 - y0, 0).normalized(); nn = V(sl.y, -sl.x, 0)
        for k in range(cnt):
            a0, a1 = math.tau * (k + .5 * (j % 2)) / cnt, math.tau * (k + 1 + .5 * (j % 2)) / cnt; c = tile_colour(sh, 'shingles', 41 + j, k, j / len(rows), YD(a0) * r0 + Y * y0); am = (a0 + a1) / 2; f = lambda a, t, o: YD(a) * (lerp3(r0, r1, t) + nn.x * o) + Y * (lerp3(y0, y1, t) + nn.y * o); g_ = .012
            P0 = [f(a0 + g_, 1.12, .0), f(a1 - g_, 1.12, .0), f(a1 - g_, .06, .075), f(am, -.1, .08), f(a0 + g_, .06, .075)]; b._emit(P0, [tuple(range(5))], c, False); b.quad(P0[2], P0[3], f(am, -.1, .0), f(a1 - g_, .06, 0), dark(c, .3)); b.quad(P0[3], P0[4], f(a0 + g_, .06, 0), f(am, -.1, 0), dark(c, .3))
    b.lathe((0, 0, 0), [(.24, 11.7), (.3, 11.76), (.16, 11.86), (.12, 12.0), (.24, 12.14), (.16, 12.3), (.05, 12.42), (0, 12.6)], GOLD, 12)
    weathercock(b, V(0, 12.5, 0))
    # the gable the shaft comes out of
    zf = -2.95; b._emit([V(-1.05, 8.95, zf), V(1.05, 8.95, zf), V(1.05, 9.7, zf), V(0, 10.75, zf), V(-1.05, 9.7, zf)], [tuple(range(5))], hexc('#4f6bd8'), False)
    for s in (-1, 1): b._emit([V(s * 1.05, 8.95, zf), V(s * 1.05, 9.7, zf), V(s * 1.05, 9.7, -1.6), V(s * 1.05, 8.95, -1.6)], [(0, 1, 2, 3)], hexc('#41579f'), False)
    at_(b, 0, 0, 0); swept(b, 1.3, 9.55, 1.3, zf - .22, -1.0, 'shingles', sh, 6, .1); b.pop()
    for k in range(10): a = math.tau * k / 10; b.sweep([V(0, 9.72, zf - .03) + V(math.cos(a), math.sin(a), 0) * .5, V(0, 9.72, zf - .03) + V(math.cos(a), math.sin(a), 0) * (.8 if k % 2 else .68)], [.05, .012], [.03, .01], GOLD, 5)
    b.lathe((0, 11.02, zf - .2), [(.03, -.2), (.07, 0), (.04, .1), (.06, .16), (0, .34)], GOLD, 9)
    b.sweep([V(0, 9.68, -1.5), V(0, 9.72, zf), V(0, 9.74, zf - .42)], [.36, .36, .32], [.36, .36, .32], WK, 12); b.stack.append(b.xf @ Matrix.Translation((0, 9.73, zf - .2)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); b.lathe((0, 0, 0), [(.36, -.05), (.4, -.04), (.4, .04), (.36, .05)], IRON, 14); b.pop()
    # the tail pole
    t0, t1 = V(0, 9.3, 2.4), V(0, 4.55, 4.35); b.sweep([t0, t0.lerp(t1, .5), t1], [.13, .12, .1], [.13, .12, .1], WD, 8)
    for s in (-1, 1): b.sweep([V(s * 2.7, 9.0, .8), V(s * 1.5, 6.9, 2.95), V(0, 5.2, 4.08)], [.07] * 3, [.07] * 3, WD, 7); b.beam(V(s * 2.4, 8.95, 1.6), V(s * .1, 8.95, 2.75), .12, .14, WK)
    b.stack.append(b.xf @ Matrix.Translation((.16, 4.8, 4.26)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')); wheel(b, .42, .07, 8, REDC); b.pop()
    tube(b, [V(.1, 4.7, 4.3), V(.2, 4.2, 4.1), V(.1, 3.75, 3.78)], .018, hexc('#b08a5a'), 5)
def mill_sails(b, spin=.4):
    b.stack.append(b.xf @ Matrix.Translation((0, 9.76, -3.45)) @ Matrix.Rotation(math.radians(-7), 4, 'X') @ Matrix.Rotation(spin, 4, 'Z'))
    b.stack.append(b.xf @ Matrix.Rotation(-math.pi / 2, 4, 'X')); b.lathe((0, 0, 0), [(0, -.1), (.4, -.1), (.46, 0), (.46, .16), (.38, .2), (.3, .34), (.16, .46), (0, .52)], IRON, 12); b.lathe((0, 0, 0), [(.2, .4), (.22, .44), (.1, .6), (0, .66)], GOLD, 10); b.pop()
    for q in range(4):
        b.stack.append(b.xf @ Matrix.Rotation(q * math.pi / 2, 4, 'Z'))
        b.sweep([V(0, .1, -.12), V(0, 3.2, -.16), V(0, 6.6, -.24)], [.15, .115, .06], [.12, .095, .055], WD, 8)
        for y in (.75, 1.15): b.round_box((0, y, -.14), (.36, .07, .28), .02, IRON, 1)
        tw = lambda y: math.radians(24 - 20 * (y - 1.2) / 5.4)                       # the sail's twist, steep at the hub
        P_ = lambda x, y, o=0: V(x * math.cos(tw(y)), y, -.18 - .06 * y / 6.6 + x * math.sin(tw(y)) - o)
        ys = [1.25 + 5.3 * i / 11 for i in range(12)]
        for y in ys: b.sweep([P_(-.3, y), P_(0, y), P_(1.38, y)], [.02, .026, .018], [.02, .026, .018], WL, 5)
        for x in (-.3, .72, 1.38): b.sweep([P_(x, y) for y in ys], [.022] * 12, [.022] * 12, WL, 5)
        g = [[P_(.05 + 1.3 * j / 6, y, .035 + .085 * math.sin(math.pi * j / 6) * (1 + .4 * math.cos(i * math.pi))) for j in range(7)] for i, y in enumerate(ys[1:])]
        grid(b, g[:-1], lambda i, j: shade(SAIL, -.05 * (i % 2)), False, True); grid(b, g[-2:], REDC, False, True); g2 = [[p for p in r[:2]] for r in g]
        for y in ys[1:-1:2]: tube(b, [P_(1.33, y, .03), P_(1.46, y, .0), P_(1.36, y + .06, -.04)], .012, hexc('#b08a5a'), 4)
        b._emit([P_(-.06, y) for y in (ys[0], ys[-1])] + [P_(-.32, y, .02) for y in (ys[-1], ys[0])], [(0, 1, 2, 3)], hexc('#4f6bd8'), False)
        b.pop()
    b.pop()

# ------------------------------------------------------------------ the barn
def barn(b, red=hexc('#b8432f')):
    w, L, y0, wh, rg = 7.0, 9.0, .55, 3.6, 6.7; hw, hl = w / 2, L / 2; W = hexc('#f6efe0')
    b.box((0, y0 + wh / 2, 0), (w - .06, wh, L - .06), dark(red, .35))
    rows = [-.35, -.05, .25, .52]
    for at, ln in ((lambda s: (V(-hw - .06 + s, 0, -hl - .06), X, -Z), w + .12), (lambda s: (V(hw + .06 - s, 0, hl + .06), -X, Z), w + .12), (lambda s: (V(hw + .06, 0, -hl - .06 + s), Z, X), L + .12), (lambda s: (V(-hw - .06, 0, hl + .06 - s), -Z, -X), L + .12)): stone_run(b, at, 0, ln, rows, int(ln * 7), .1, .4, .85)
    for sz in (-1, 1):
        n = 24
        for i in range(n):
            x = -hw + w * (i + .5) / n; top = y0 + wh + (rg - y0 - wh - .2) * (1 - abs(x) / hw) ** 1.0; b._emit([V(x - w / n / 2 + .008, y0, sz * (hl + .02)), V(x + w / n / 2 - .008, y0, sz * (hl + .02)), V(x + w / n / 2 - .008, top - .03 * sz * 0, sz * (hl + .02)), V(x - w / n / 2 + .008, top, sz * (hl + .02))], [(0, 1, 2, 3)], shade(red, .2 * (H(i, 4 + sz) - .5)), False)
    for sx in (-1, 1):
        n = 30
        for i in range(n): z = -hl + L * (i + .5) / n; b.round_box((sx * (hw + .01), y0 + wh / 2, z), (.05, wh, L / n - .014), .012, shade(red, .2 * (H(i, 9 + sx) - .5)), 1)
    # oak: corner posts, a beam over the doors, braces
    for sx in (-1, 1):
        for sz in (-1, 1): b.round_box((sx * hw, y0 + wh / 2, sz * hl), (.26, wh + .1, .26), .04, W, 1); 
        for z in (-1.5, 1.5): b.round_box((sx * (hw + .03), y0 + wh / 2, z), (.12, wh, .2), .03, W, 1)
        b.round_box((sx * (hw + .04), y0 + 1.2, 0), (.1, .16, L), .03, W, 1); b.round_box((sx * (hw + .05), y0 + wh - .1, 0), (.16, .2, L), .03, W, 1)
        for z0, z1 in ((-hl, -1.5), (1.5, hl)): b.beam(V(sx * (hw + .035), y0 + 1.3, z0 + .15), V(sx * (hw + .035), y0 + wh - .2, z0 + .95), .13, .08, W); b.beam(V(sx * (hw + .035), y0 + 1.3, z1 - .15), V(sx * (hw + .035), y0 + wh - .2, z1 - .95), .13, .08, W)
    for sz in (-1, 1): b.round_box((0, y0 + wh, sz * (hl + .05)), (w + .1, .2, .14), .03, W, 1)
    # the big doors
    z = -hl - .07; dh = 2.95
    for s in (-1, 1):
        for k in range(6): b.round_box((s * (.14 + .27 * k + 0), y0 + dh / 2 - .05, z), (.255, dh - .1, .06), .012, shade(hexc('#3f8a6a'), .16 * (H(k, 13 + s) - .5)), 1)
        c = s * .82
        for y in (.18, 1.45, dh - .2): b.round_box((c, y0 + y, z - .05), (1.56, .17, .06), .02, W, 1)
        for y1, y2 in ((.26, 1.37), (1.53, dh - .28)): b.beam(V(s * .1, y0 + y1, z - .045), V(s * 1.52, y0 + y2, z - .045), .13, .05, W); b.beam(V(s * 1.52, y0 + y1, z - .05), V(s * .1, y0 + y2, z - .05), .13, .05, W)
        b.round_box((s * 1.72, y0 + dh / 2, z), (.18, dh + .1, .16), .03, WK, 1)
        b.sweep([V(s * .13, y0 + 1.75, z - .08), V(s * .13, y0 + 1.72, z - .15), V(s * .13, y0 + 1.4, z - .15), V(s * .13, y0 + 1.37, z - .08)], [.022] * 4, [.022] * 4, IRON, 6)
        for y in (.35, dh - .4): b.sweep([V(s * 1.64, y0 + y, z - .09), V(s * 1.2, y0 + y, z - .09), V(s * .95, y0 + y + .08, z - .09)], [.03, .03, .01], [.015] * 3, IRON, 5)
        wall_lantern(b, V(s * 2.12, y0 + 2.5, -hl - .02), X, V(0, 0, -1))
        barrel_at = 1
    b.round_box((0, y0 + dh + .08, z - .02), (3.75, .24, .24), .04, WK, 1)
    pts = [V(.11 * math.cos(a), y0 + dh + .34 + .13 * math.sin(a), z - .03) for a in [-.6 + (math.pi + 1.2) * i / 9 for i in range(10)]]; b.sweep([p for p in pts], [.03] * 10, [.018] * 10, IRON, 6)
    b.round_box((0, .3, -hl - .75), (3.5, .14, 1.5), .04, WL, 1) if False else [b.stack.append(b.xf @ Matrix.Translation((0, .27, -hl - .85)) @ Matrix.Rotation(math.radians(-16), 4, 'X')), [b.round_box((-1.55 + .345 * k, 0, 0), (.33, .09, 1.75), .02, shade(WL, .16 * (H(k, 3) - .5)), 1) for k in range(10)], b.pop()]
    # the hayloft: an arched door, hay tumbling out, a hoist
    ly = 4.35; b._emit([V(-.7, ly, z + .02), V(.7, ly, z + .02), V(.7, ly + .8, z + .02)] + [V(.7 * math.cos(math.pi * i / 8), ly + .8 + .45 * math.sin(math.pi * i / 8), z + .02) for i in range(1, 8)] + [V(-.7, ly + .8, z + .02)], [tuple(range(11))], hexc('#4a2d22'), False)
    b.sweep([V(-.76, ly - .02, z - .02), V(-.76, ly + .8, z - .02)] + [V(-.76 * math.cos(math.pi * i / 8), ly + .8 + .5 * math.sin(math.pi * i / 8), z - .02) for i in range(1, 8)] + [V(.76, ly + .8, z - .02), V(.76, ly - .02, z - .02)], [.08] * 11, [.07] * 11, W, 6); b.round_box((0, ly - .06, z - .08), (1.8, .12, .34), .03, W, 1)
    b.lump((0, ly + .28, z - .02), (.62, .42, .3), HAY, 5, 2, .12)
    for k in range(80): a = H(k, 1) * 5.4 - 2.7; e = V((H(k, 2) - .5) * 1.15, ly + .05 + .55 * H(k, 3), z - .2); b.blade(tuple(e), tuple(e + V(math.sin(a) * .25, -.12 - .3 * H(k, 4), -.12 - .12 * H(k, 5))), .018, shade(HAY, .25 * (H(k, 6) - .5)))
    for k in range(18): s = -1 if k % 2 else 1; e = V((H(k, 7) - .5) * .9, ly - .1, z - .24); b.blade(tuple(e), tuple(e + V(.1 * s, -.35 - .3 * H(k, 8), .02)), .016, shade(HAY, .2 * (H(k, 9) - .5)))
    b.beam(V(0, 6.02, -hl + .4), V(0, 6.02, -hl - 1.35), .16, .2, WK); b.sweep([V(0, 5.6, -hl - .05), V(0, 5.8, -hl - .4), V(0, 5.95, -hl - .8)], [.05] * 3, [.05] * 3, WK, 6)
    b.stack.append(b.xf @ Matrix.Translation((0, 5.72, -hl - 1.2)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')); b.lathe((0, 0, 0), [(0, -.05), (.17, -.05), (.17, -.03), (.13, 0), (.17, .03), (.17, .05), (0, .05)], WD, 14); b.pop()
    tube(b, [V(0, 5.72, -hl - 1.36), V(0, 4.3, -hl - 1.36), V(0, 3.95, -hl - 1.36)], .02, hexc('#b08a5a'), 5); b.sweep([V(0, 3.95, -hl - 1.36), V(0, 3.82, -hl - 1.36), V(.08, 3.76, -hl - 1.36), V(.1, 3.86, -hl - 1.36)], [.02, .022, .02, .006], [.02, .022, .02, .006], IRON, 6)
    # an owl's round window, windows down the sides, the roof
    for a in range(1): b.sweep([V(.3 * math.cos(t), 3.98 - .0 + 0, 0) for t in ()] or [V(0, 0, 0), V(0, .001, 0)], [.001] * 2, [.001] * 2, W, 3)
    for sx in (-1, 1):
        for zz in (-3.0, 0, 3.0): window_dress(b, V(sx * (hw + .05), y0 + 1.75, zz), V(0, 0, sx), V(sx, 0, 0), .72, .9, int(zz * 3 + sx), hexc('#3f8a6a'), True); [box3(b, V(sx * (hw + .07), y0 + 1.75 + yy, zz), V(0, 0, sx), V(sx, 0, 0), .95, .1, .14, W) for yy in (-.05, .95)]; [box3(b, V(sx * (hw + .07), y0 + 2.2, zz + q * .41), V(0, 0, sx), V(sx, 0, 0), .1, 1.0, .14, W) for q in (-1, 1)]
    swept(b, hw + .75, y0 + wh - .5, rg - y0 - wh + .55, -hl - .62, hl + .62, 'slate', hexc('#5a6378'), 21, .32, WL, .1)
    # a louvred lantern on the ridge with the cock
    b.round_box((0, 6.95, .6), (1.0, .8, 1.0), .03, W, 1)
    for a in range(4):
        b.stack.append(b.xf @ Matrix.Translation((0, 6.98, .6)) @ Matrix.Rotation(a * math.pi / 2, 4, 'Y'))
        for k in range(4): b.beam(V(-.36, -.22 + k * .15, -.52), V(.36, -.22 + k * .15, -.52), .1, .03, shade(hexc('#3f8a6a'), .1 * (k % 2)))
        b.pop()
    b.stack.append(b.xf @ Matrix.Translation((0, 0, .6))); swept(b, .72, 7.3, .7, -.72, .72, 'slate', hexc('#5a6378'), 5, .1); weathercock(b, V(0, 7.95, 0)); b.pop()
    # what leans about it
    b.stack.append(b.xf @ Matrix.Translation((2.75, .62, -hl - .28)) @ Matrix.Rotation(math.radians(78), 4, 'X') @ Matrix.Rotation(.3, 4, 'Y')); wheel(b, .62, .09, 10, WD); b.pop()
    vine(b, lambda s: (V(hw + .1, 0, hl - .5 - s), V(0, 0, -1), X), 0, .02, 3.7, 12, lambda s, y: y < 1.6 or s < .85, .2)

# ------------------------------------------------------------------ the shepherd's hut
def hut(b, paint=hexc('#3f8a6a')):
    L, w, fy, wh = 3.4, 1.9, .75, 1.5; hw, hl = w / 2, L / 2; C = hexc('#f4e6c8')
    b.box((0, fy + wh / 2, 0), (w - .06, wh, L - .06), dark(paint, .3))
    for sx in (-1, 1):
        for i in range(12): z = -hl + L * (i + .5) / 12; b.round_box((sx * hw, fy + wh / 2, z), (.045, wh, L / 12 - .01), .01, shade(paint, .16 * (H(i, 2 + sx) - .5)), 1)
        b.round_box((sx * (hw + .02), fy + .42, 0), (.06, .08, L + .04), .02, C, 1); b.round_box((sx * (hw + .03), fy + wh - .05, 0), (.09, .12, L + .1), .03, C, 1)
        for i in range(9): z = -hl + .22 + i * (L - .44) / 8; rosette(b, V(sx * (hw + .035), fy + .22, z), V(0, 0, 1), V(sx, 0, 0), .075, (hexc('#e8a33a'), hexc('#e0546a'), C)[i % 3], REDC, 6)
        for sz in (-1, 1): b.round_box((sx * hw, fy + wh / 2, sz * hl), (.12, wh + .06, .12), .03, C, 1)
        window_dress(b, V(sx * (hw + .06), fy + .62, .3), V(0, 0, sx), V(sx, 0, 0), .62, .6, 4 + sx, REDC, True); [box3(b, V(sx * (hw + .06), fy + .62 + yy, .3), V(0, 0, sx), V(sx, 0, 0), .8, .07, .1, C) for yy in (-.03, .63)]; [box3(b, V(sx * (hw + .06), fy + .92, .3 + q * .35), V(0, 0, sx), V(sx, 0, 0), .07, .66, .1, C) for q in (-1, 1)]
    b.round_box((0, fy - .06, 0), (w + .12, .14, L + .12), .03, WK, 1)
    for x in (-.45, .45): b.round_box((x, fy - .2, 0), (.12, .18, L - .1), .03, dark(WK, .1), 1)
    # a bowed roof of boards under tarred felt, its ends painted
    arc = lambda t, r=1.0, dx=0: V(-math.cos(math.pi * t) * (hw + .2) * r, fy + wh - .04 + math.sin(math.pi * t) ** .85 * .62 * r, 0)
    for sz in (-1, 1): b._emit([arc(i / 12, .86) + Z * sz * (hl + .005) for i in range(13)], [tuple(range(13))], C, False); b.sweep([arc(i / 14) + Z * sz * (hl + .2) for i in range(15)], [.055] * 15, [.09] * 15, REDC, 6); rosette(b, V(0, fy + wh + .22, sz * (hl + .02)), X, V(0, 0, sz), .15, hexc('#e8a33a'), REDC, 8); [b.blade(tuple(V(q * .2, fy + wh + .18, sz * (hl + .02))), tuple(V(q * .62, fy + wh + .1, sz * (hl + .025))), .05, LEAF) for q in (-1, 1)]
    for i in range(9):
        z0, z1 = -hl - .2 + (L + .4) * i / 9, -hl - .2 + (L + .4) * (i + 1) / 9; c = shade(hexc('#6f7f95'), .1 * (H(i, 6) - .5)); g = [[arc(k / 14, 1.0 + (.035 if q else 0)) + Z * z for k in range(15)] for z, q in ((z0, 0), (z0 + .01, 1), (z1 - .05, 1), (z1, 0))]; grid(b, g, c, False, True)
    # wheels, axles, a shaft
    for sz in (-1, 1):
        b.beam(V(-hw - .1, .42, sz * 1.09), V(hw + .1, .42, sz * 1.09), .1, .12, WK)
        for sx in (-1, 1): b.stack.append(b.xf @ Matrix.Translation((sx * (hw + .08), .42, sz * 1.09)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')); wheel(b, .42, .08, 8, hexc('#e8a33a')); b.pop(); b.sweep([V(sx * .5, .46, sz * 1.09), V(sx * .5, .62, sz * 1.09 + .2), V(sx * .5, .58, sz * 1.09 - .2)], [.03] * 3, [.03] * 3, IRON, 5)
    for s in (-1, 1): b.sweep([V(s * .36, .52, -hl + .1), V(s * .2, .4, -hl - .6), V(0, .16, -hl - 1.45)], [.05, .045, .04], [.05, .045, .04], WL, 7)
    b.sweep([V(-.18, .16, -hl - 1.48), V(0, .17, -hl - 1.5), V(.18, .16, -hl - 1.48)], [.035] * 3, [.035] * 3, WK, 6)
    # the front: a stable door, its top half open; steps; a lantern; a crook and a fleece
    z = -hl - .03
    for i in range(9): x = -hw + .06 + (w - .12) * (i + .5) / 9; b.round_box((x, fy + wh / 2, z + .01), ((w - .12) / 9 - .01, wh, .04), .01, shade(paint, .16 * (H(i, 8) - .5)), 1)
    b._emit([V(-.4, fy + .05, z - .02), V(.4, fy + .05, z - .02), V(.4, fy + 1.42, z - .02), V(-.4, fy + 1.42, z - .02)], [(0, 1, 2, 3)], hexc('#4a2d22'), False)
    for i in range(4): b.round_box((-.3 + .2 * i, fy + .36, z - .05), (.19, .64, .05), .012, shade(REDC, .12 * (H(i, 3) - .5)), 1)
    b.beam(V(-.36, fy + .1, z - .085), V(.36, fy + .62, z - .085), .07, .03, C); b.round_box((0, fy + .69, z - .07), (.84, .07, .14), .02, C, 1)
    b.stack.append(b.xf @ Matrix.Translation((.42, fy + 1.07, z - .05)) @ Matrix.Rotation(math.radians(-112), 4, 'Y'))
    for i in range(4): b.round_box((-.1 - .19 * i, 0, 0), (.18, .66, .045), .012, shade(REDC, .12 * (H(i, 5) - .5)), 1)
    b._emit([V(-.4, .16, -.03), V(-.48, .08, -.03), V(-.4, -.06, -.03), V(-.32, .08, -.03)], [(0, 1, 2, 3)], dark(REDC, .5), False); b.pop()
    for s in (-1, 1): b.round_box((s * .45, fy + .74, z - .04), (.1, 1.48, .1), .02, C, 1)
    b.round_box((0, fy + 1.46, z - .04), (1.02, .1, .12), .02, C, 1)
    for i in range(3): b.round_box((0, .15 + i * .22, z - .72 + i * .2), (.86, .06, .28), .015, shade(WL, .08 * i), 1)
    for s in (-1, 1): b.beam(V(s * .4, 0, z - .86), V(s * .4, .72, z - .18), .05, .14, WK)
    wall_lantern(b, V(-.68, fy + 1.25, z), X, V(0, 0, -1)); b.sweep([V(.74, .1, z - .14), V(.72, 1.0, z - .1), V(.7, 1.72, z - .07), V(.74, 1.86, z - .07), V(.84, 1.86, z - .07), V(.87, 1.76, z - .07)], [.018] * 6, [.018] * 6, WL, 6)
    # the stove's pipe
    b.lathe((.5, fy + wh + .3, 1.0), [(.17, 0), (.15, .06), (.09, .1), (.09, .62), (.12, .64), (.12, .7), (.09, .72), (.09, .84)], IRON, 10); b.lathe((.5, fy + wh + 1.14, 1.0), [(.05, 0), (.05, .08), (.2, .08), (.19, .12), (.05, .24), (0, .25)], IRON, 10)
    for x, zz in ((-.2, -.4), (.15, .1), (-.1, .6)): pass
    at_(b, -1.35, 0, -1.6, .4); milkcan(b); b.pop()
def milkcan(b): b.lathe((0, 0, 0), [(0, 0), (.15, 0), (.16, .03), (.16, .3), (.14, .36), (.08, .44), (.08, .5), (.11, .51), (.11, .55), (.05, .58), (0, .59)], hexc('#aeb6bf'), 14); [b.sweep([V(s * .155, .28, 0), V(s * .21, .3, 0), V(s * .2, .38, 0), V(s * .12, .4, 0)], [.012] * 4, [.012] * 4, hexc('#8f98a3'), 5) for s in (-1, 1)]

# ------------------------------------------------------------------ the lighthouse
def lighthouse(b, red=hexc('#c8463a')):
    h, r0, r1 = 15, 2.3, 1.5; IR = hexc('#2b2f38'); R = lambda y: lerp3(r0, r1, ((y - .6) / h)) + .55 * max(0, 1 - (y - .6) / 2.2) ** 2; W = hexc('#f7f2e8')
    n = 32; K = 5
    for i in range(K):
        ya, yb = .6 + h * i / K, .6 + h * (i + 1) / K; ys = [lerp3(ya, yb, q / 4) for q in range(5)]; c = W if i % 2 == 0 else red; grid(b, [[D(math.tau * j / n) * R(y) + Y * y for j in range(n)] for y in ys], lambda q, j, c=c: shade(c, .06 * (vnoise2(j * .5, q + i * 4, 5) - .5)), True)
        if i: b.lathe((0, 0, 0), [(R(ya) - .02, ya - .09), (R(ya) + .06, ya - .07), (R(ya) + .06, ya + .07), (R(ya) - .02, ya + .09)], IR if i % 2 == 0 else light(STONE, .2), 32)
    for r in range(4): ring_stones(b, 3.02 - .03 * r, -.55 + r * .3, -.25 + r * .3, 20, .5, 51 + r)
    for k in range(22): a = math.tau * k / 22 + .1 * H(k, 1); q = 3.15 + .55 * H(k, 2); b.lump(tuple(D(a) * q + Y * (-.05 + .1 * H(k, 6))), (.4 + .35 * H(k, 3), .28 + .3 * H(k, 4), .4 + .3 * H(k, 5)), mix(hexc('#77736f'), MossD, .5 * (H(k, 7) > .6)), k, 1, .22, box=.35)
    top = .6 + h
    # corbels, the gallery, its iron rail with scrolls
    for k in range(12): d = D(math.tau * k / 12); b.sweep([d * (R(top - .9) + .0) + Y * (top - .95), d * (r1 + .28) + Y * (top - .55), d * (r1 + .62) + Y * (top - .08)], [.07, .09, .1], [.07, .09, .1], W, 7)
    b.lathe((0, 0, 0), [(r1 - .1, top - .1), (r1 + .68, top - .1), (r1 + .78, top - .04), (r1 + .78, top + .1), (r1 + .7, top + .16), (r1 * .6, top + .16)], IR, 28)
    for k in range(16):
        a = math.tau * k / 16; d = D(a); t = V(-math.sin(a), 0, math.cos(a)); b.lathe(tuple(d * (r1 + .66) + Y * (top + .16)), [(.045, 0), (.03, .08), (.022, .5), (.04, .54), (.022, .58), (.022, .92), (.05, .98), (0, 1.05)], IR, 7)
        m = D(a + math.tau / 32) * (r1 + .66) + Y * (top + .56); [scroll(b, m + t * s * .12, t * s, Y, .13, .03, 2.6, 1.1, .014, IR, 12) for s in (-1, 1)]
    for y in (.24, .92): tube(b, [D(math.tau * k / 32) * (r1 + .66) + Y * (top + .16 + y) for k in range(33)], .026, IR, 5)
    # the lantern room: a drum, diamond panes, the lens inside it, a copper dome
    b.lathe((0, 0, 0), [(1.32, top + .16), (1.32, top + .55), (1.38, top + .58), (1.38, top + .66), (1.2, top + .68)], red, 16)
    b.lathe((0, 0, 0), [(1.22, top + .66), (1.22, top + 2.1)], hexc('#ffe7a8'), 16); b.lathe((0, 0, 0), [(0, top + .8), (.3, top + .8), (.5, top + 1.1), (.55, top + 1.38), (.5, top + 1.66), (.3, top + 1.95), (0, top + 1.95)], hexc('#fff3c8'), 12)
    for k in range(8):
        a0, a1 = math.tau * k / 8, math.tau * (k + 1) / 8; p0, p1 = D(a0) * 1.25, D(a1) * 1.25; b.sweep([p0 + Y * (top + .64), p0 + Y * (top + 2.12)], [.045] * 2, [.045] * 2, IR, 6)
        for q0, q1 in ((0, 1), (1, 0)): c_ = lambda t: D(lerp3(a0, a1, t)) * 1.255; tube(b, [c_(lerp3(q0, q1, t)) + Y * (top + .68 + 1.42 * t) for t in (0, .33, .66, 1)], .018, IR, 4)
    cop = hexc('#58a08c'); pr = [(1.55, top + 2.08), (1.56, top + 2.16), (1.36, top + 2.3), (1.22, top + 2.55), (.95, top + 2.85), (.5, top + 3.08), (.24, top + 3.16), (.2, top + 3.32), (.3, top + 3.38), (.3, top + 3.46), (0, top + 3.6)]; b.lathe((0, 0, 0), pr, cop, 16)
    for k in range(8): d = D(math.tau * k / 8); b.sweep([d * (r + .015) + Y * y for r, y in pr[1:7]], [.035] * 6, [.03] * 6, light(cop, .14), 5); b.sweep([d * 1.55 + Y * (top + 2.12), d * 1.72 + Y * (top + 2.2), d * 1.72 + Y * (top + 2.36)], [.03, .026, .008], [.03, .026, .008], GOLD, 5)
    b.sphere((0, top + 3.66, 0), .17, GOLD, 8, 12); weathercock(b, V(0, top + 3.7, 0))
    # up the tower: hooded windows, the door under a hood of its own, a lifebelt, a net
    for i, (wy, a) in enumerate(((3.9, .0), (6.6, .5), (9.4, .95), (12.4, 1.4))):
        nrm = YD(a); u = V(-math.cos(a), 0, math.sin(a)); p = nrm * (R(wy) - .0) + Y * wy; window_dress(b, p, u, nrm, .5, .78, i, None, i == 0); [box3(b, p + u * s * .3 + Y * .39, u, nrm, .1, .86, .16, STONE) for s in (-1, 1)]; box3(b, p - Y * .06 + nrm * .04, u, nrm, .8, .1, .24, STONE)
        for k in range(5): t = (k - 2) / 2; pillow(b, p + Y * (.8 + .16 * (1 - t * t)) + u * (t * .3 - .085), u, Y, nrm, .16, .2, .13, shade(STONE, .1 * (k % 2)), k + i * 7, .02, .01)
    door_dress(b, V(0, .52, -R(.9) + .02), X, V(0, 0, -1), 1.0, 1.95, 5, hexc('#3f6ea8'), red)
    for k in range(3): b.round_box((0, .42 - .18 * k, -R(.6) - .4 - .32 * k), (1.7 + .2 * k, .18, .5), .04, shade(STONE, .06), 2)
    c = V(-1.6, 1.5, -2.25); nn = c.normalized(); nn.y = 0; nn.normalize(); u = V(nn.z, 0, -nn.x)
    for k in range(8): g = [[c + (u * math.cos(t) + Y * math.sin(t)) * (.3 + .085 * math.cos(q)) + nn * .085 * math.sin(q) for q in [math.tau * j / 8 for j in range(8)]] for t in [math.tau * (k + m / 3) / 8 for m in range(4)]]; grid(b, [list(r) for r in g], red if k % 2 else W, True)

# ------------------------------------------------------------------ a sailing boat
def ship(b, hull=hexc('#3f6ea8'), sail=SAIL, stripe=REDC):
    L = 5.4; N_ = 21
    def rib(t, k): z = -L / 2 + L * t; w = 1.02 * (math.sin(math.pi * min(1, .05 + t * .8)) ** .58); top = .72 + .42 * (1 - t) ** 3 + .2 * t ** 3; keel = -.42 + .6 * (1 - t) ** 5 + .25 * t ** 5; return w * (k ** .55) * (.6 + .4 * k ** .5), keel + (top - keel) * k ** 1.3, z
    for s in (-1, 1):
        for q in range(6):
            k0, k1 = q / 6, (q + 1) / 6; g = []
            for i in range(N_): t = i / (N_ - 1); x0, y0, z = rib(t, k0); x1, y1, _ = rib(t, k1); g.append([V(s * (x0 + (.025 if q else 0)), y0 - (.018 if q else 0), z), V(s * x1, y1, z)])
            c = dark(REDC, .15) if q < 2 else hull if q < 5 else WHITE; grid(b, g, shade(c, .06 * (q % 2)), False, True); 
            if q > 2: grid(b, [[p - V(s * .05, 0, 0) for p in r] for r in g], shade(WL, -.06 * (q % 2)), False, True)
        b.sweep([V(s * rib(i / 20, 1)[0], rib(i / 20, 1)[1] + .015, rib(i / 20, 1)[2]) for i in range(21)], [.055] * 21, [.04] * 21, WK, 6)
    b._emit([V(-rib(1, k)[0], rib(1, k)[1], L / 2) for k in (1, .8, .6, .4, .2, 0)] + [V(rib(1, k)[0], rib(1, k)[1], L / 2) for k in (.2, .4, .6, .8, 1)], [tuple(range(11))], hull, False)
    b.sweep([V(0, -.38, -1.7), V(0, -.05, -2.35), V(0, .6, -2.76), V(0, 1.3, -2.86), V(0, 1.5, -2.78)], [.06, .07, .07, .065, .05], [.09, .09, .09, .08, .05], WK, 7); scroll(b, V(0, 1.46, -2.72), -Z, Y, .12, .02, -.6, 1.3, .035, GOLD)
    b.sweep([V(0, -.3, 2.72), V(0, .3, 2.84), V(0, .95, 2.86)], [.03] * 3, [.16, .14, .07], WK, 6); b.sweep([V(0, .98, 2.86), V(0, 1.02, 2.2), V(.04, 1.0, 1.7)], [.025] * 3, [.03] * 3, WL, 6)
    for i in range(9): z = -1.75 + i * .43; t = (z + L / 2) / L; w = rib(t, .55)[0] - .06; b.round_box((0, .2, z), (w * 2, .05, .41), .012, shade(WL, .12 * (H(i, 2) - .5)), 1)
    for z in (-1.3, .5, 1.75): t = (z + L / 2) / L; b.round_box((0, .55, z), (rib(t, .85)[0] * 2 - .08, .07, .34), .02, WL, 1)
    # an eye at the bow, a gilt name board
    for s in (-1, 1): p = V(s * (rib(.13, .86)[0] + .035), rib(.13, .86)[1], rib(.13, .86)[2]); n = V(s, .15, -.75).normalized(); u = V(n.z, 0, -n.x).normalized(); rosette(b, p, u, n, .11, WHITE, hexc('#2a2d3a'), 8)
    m = V(0, 0, -.55); b.lathe(tuple(m), [(.09, .1), (.085, 2.0), (.06, 5.3), (.09, 5.34), (.09, 5.42), (.04, 5.5), (0, 5.62)], WD, 9); ring_ = [m + D(math.tau * j / 8) * .1 + Y * 1.0 for j in range(9)]; tube(b, ring_, .025, IRON, 5)
    # gaff and boom, a full sail with a striped foot, a patch, reef points; a jib
    boom0, boom1, gaff0, gaff1 = m + V(0, 1.15, .1), m + V(.35, 1.2, 2.95), m + V(0, 3.75, .1), m + V(.2, 5.0, 1.9)
    b.sweep([boom0, boom1], [.045, .035], [.045, .035], WD, 7); b.sweep([gaff0, gaff1], [.04, .03], [.04, .03], WD, 7); g = []
    for i in range(11):
        t = i / 10; a, c = boom0.lerp(gaff0, t), boom1.lerp(gaff1, t); g.append([a.lerp(c, j / 8) + V(.42 * math.sin(math.pi * j / 8) * math.sin(math.pi * (.12 + .8 * t)), 0, 0) + Y * (.05 * math.sin(math.pi * j / 8) * (1 if t == 0 else 0)) for j in range(9)])
    for i in range(10): grid(b, g[i:i + 2], stripe if i in (1, 3) else shade(sail, -.03 * (i % 2)), False, True)
    for j in range(1, 8, 1): p = g[5][j]; [tube(b, [p + V(s * .02, 0, 0), p + V(s * .035, -.1, .01), p + V(s * .03, -.2, -.01)], .008, hexc('#b08a5a'), 3) for s in (-1, 1)]
    for i in range(0, 11, 2): tube(b, [g[i][0] + V(-.0, 0, .0), m + V(0, g[i][0].y - m.y, -.09)], .014, hexc('#b08a5a'), 4)
    p = g[7][4]; u = (g[7][5] - g[7][4]).normalized(); v = (g[8][4] - g[7][4]).normalized(); [b._emit([p + n_ + u * x + v * y for x, y in ((-.16, -.14), (.17, -.16), (.18, .15), (-.15, .17))], [(0, 1, 2, 3)], hexc('#e8c07a'), False) for n_ in (V(.03, 0, 0), V(-.03, 0, 0))]
    A, B_, C_ = m + V(0, 4.7, -.1), V(0, 1.15, -2.95), m + V(-.05, 1.15, -.2); j_ = [[A.lerp(B_, t).lerp(A.lerp(C_, t), q / 5) + V(.24 * math.sin(math.pi * q / 5) * math.sin(math.pi * t), 0, 0) for q in range(6)] for t in [k / 8 for k in range(9)]]
    for i in range(8): grid(b, j_[i:i + 2], stripe if i in (6,) else shade(sail, -.03 * (i % 2)), False, True)
    b.sweep([V(0, .95, -2.5), V(0, 1.22, -3.5)], [.05, .03], [.05, .03], WD, 7)
    for s in (-1, 1): [tube(b, [m + Y * 4.9, V(s * (rib(t, 1)[0] + .02), rib(t, 1)[1], rib(t, 1)[2])], .012, hexc('#8a6a48'), 4) for t in (.42, .52)]
    tube(b, [m + Y * 5.3, V(0, 1.2, -3.45)], .012, hexc('#8a6a48'), 4); b.sweep([m + Y * 5.5, m + V(.1, 5.52, .3), m + V(-.05, 5.46, .6), m + V(.08, 5.48, .95)], [.01] * 4, [.13, .11, .07, .004], REDC, 6)
    at_(b, -.35, .23, 1.15); b.stack.append(b.xf @ Matrix.Scale(.62, 4)); barrel(b); b.pop(); b.pop()
    for k in range(4): rope(b, [V(.4, .27 + .035 * k, 1.1) + D(math.tau * j / 12) * (.2 - .02 * k) for j in range(13)], .022, hexc('#c8a878'), 5)

# ------------------------------------------------------------------ a bridge, the crane
def bridge(b, W=5.0, span=16.0):
    n = 9; arch_ = 1.0; Dk = lambda t: V(0, 1.6 + math.sin(math.pi * t) * arch_, -span / 2 + span * t)
    m = 34
    for i in range(m): p, q = Dk((i + .5) / m), Dk((i + .9) / m); a = math.atan2(q.y - p.y, q.z - p.z); b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Rotation(-a, 4, 'X')); b.round_box((.05 * (H(i, 3) - .5), 0, 0), (W + .4 + .12 * (H(i, 1) - .5), .12, span / m * 1.0 - .02), .025, shade(WL, .22 * (H(i, 2) - .5)), 1); b.pop()
    for s in (-1, 1):
        x = s * (W / 2 + .1); b.sweep([Dk(k / 12) + V(x, -.24, 0) for k in range(13)], [.13] * 13, [.17] * 13, WD, 4, 3)
        b.sweep([Dk(k / 12) + V(x * .3, -.24, 0) for k in range(13)], [.12] * 13, [.16] * 13, WK, 4, 3)
        # posts with carved heads, a rail that follows, saltires between
        for i in range(n):
            p = Dk(i / (n - 1)) + V(x, 0, 0); b.round_box(tuple(p + Y * .5), (.2, 1.24, .2), .035, WD, 1); b.round_box(tuple(p + Y * 1.14), (.27, .08, .27), .025, WK, 1); b.lathe(tuple(p + Y * 1.18), [(.09, 0), (.05, .04), (.1, .12), (.07, .2), (0, .24)], WK, 8)
            rosette(b, p + V(s * .105, .78, 0), Z, V(s, 0, 0), .075, WHITE)
            if i < n - 1:
                q = Dk((i + 1) / (n - 1)) + V(x, 0, 0); mid = (p + q) / 2
                b.sweep([p + Y * 1.0, mid + Y * 1.02, q + Y * 1.0], [.06] * 3, [.05] * 3, WL, 6); b.sweep([p + Y * .3, q + Y * .3], [.04] * 2, [.05] * 2, WL, 6)
                b.beam(p + Y * .33 + Z * .1, q + Y * .96 - Z * .1, .06, .05, WD); b.beam(p + Y * .96 + Z * .1, q + Y * .33 - Z * .1, .06, .05, WD)
        if True:
            for i in (2, 6): p = Dk(i / (n - 1)) + V(x * 1.0, .62, 0); flower_box(b, p + V(s * .2, 0, .9), V(0, 0, s), V(s, 0, 0), 1.2, i + s)
    # trestles: raking legs, a cap, a brace; at each end a pier of stones with a lantern
    for t in (.3, .5, .7):
        p = Dk(t); b.round_box((0, p.y - .48, p.z), (W + .5, .28, .3), .05, WK, 1)
        for x, r in ((-W / 2, .5), (-W / 6, .12), (W / 6, -.12), (W / 2, -.5)): b.limb([(x - r, -1.2, p.z), (x, p.y - .55, p.z)], [.17, .14], WD, 8); b.lathe((x - r * .8, -.35, p.z), [(.165, -.06), (.2, -.05), (.2, .05), (.165, .06)], IRON, 9)
        b.beam(V(-W / 2, .0, p.z - .16), V(W / 2, p.y - .8, p.z - .16), .1, .12, WD); b.beam(V(W / 2, .0, p.z + .16), V(-W / 2, p.y - .8, p.z + .16), .1, .12, WD)
    for sz in (-1, 1):
        z = sz * (span / 2 + .3)
        for s in (-1, 1):
            c = V(s * (W / 2 + .35), 0, z)
            for f in range(4): nn = [V(0, 0, -1), V(1, 0, 0), V(0, 0, 1), V(-1, 0, 0)][f]; uu = V(-nn.z, 0, nn.x); stone_run(b, lambda s_, nn=nn, uu=uu: (c + nn * .44 + uu * (s_ - .5) - Y * .3, uu, nn), 0, 1.0, [0, .4, .78, 1.15, 1.55, 1.95, 2.35, 2.7], 9 + f, .07, .3, .6)
            b.box(tuple(c + Y * 1.1), (.86, 2.8, .86), hexc('#6d675f')); b.round_box(tuple(c + Y * 2.5), (1.16, .16, 1.16), .05, light(STONE, .12), 2); b.round_box(tuple(c + Y * 2.65), (.8, .14, .8), .05, light(STONE, .05), 2)
            q = c + Y * 2.72; b.lathe(tuple(q), [(.1, 0), (.17, .03), (.17, .06), (.13, .08)], IRON, 6); b.lathe(tuple(q), [(.13, .08), (.18, .42)], P.Glass, 6); b.lathe(tuple(q), [(.18, .42), (.26, .42), (.25, .46), (.12, .62), (.05, .68), (.05, .74), (0, .8)], IRON, 6); [b.beam(q + D(math.tau * k / 6) * .135 + Y * .08, q + D(math.tau * k / 6) * .19 + Y * .43, .02, .02, IRON) for k in range(6)]
        for r in range(4): stone_run(b, lambda s_: (V(-W / 2 + s_ if sz < 0 else W / 2 - s_, -.6, z - sz * .5), X if sz < 0 else -X, V(0, 0, -sz)), 0, W, [r * .45, r * .45 + .45], 60 + r + sz, .08, .5, 1.0)
def crane(b):
    """A harbour crane: a tarred house that turns on its post, a treadwheel at its side, a jib with a block and a net of goods."""
    for r in range(2): ring_stones(b, 1.15, r * .24, .24 + r * .24, 11, .5, 70 + r)
    b.lathe((0, 0, 0), [(.5, .4), (.42, .5), (.36, 1.5), (.5, 1.62), (.5, 1.7)], WK, 12)
    for k in range(4): a = math.tau * k / 4 + .78; b.sweep([D(a) * .95 + Y * .45, D(a) * .5 + Y * 1.0, D(a) * .36 + Y * 1.4], [.08] * 3, [.08] * 3, WD, 7)
    b.round_box((0, 1.82, .1), (2.1, .2, 2.3), .05, WK, 1)
    for sx in (-1, 1):
        for i in range(8): b.round_box((sx * .8, 2.75, -.75 + .24 * i), (.06, 1.7, .23), .012, shade(hexc('#6b4a38'), .2 * (H(i, sx + 2) - .5)), 1)
        for z in (-.88, 1.05): b.round_box((sx * .8, 2.75, z), (.16, 1.8, .16), .03, WK, 1)
        b.stack.append(b.xf @ Matrix.Translation((sx * 1.12, 2.75, .1)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')); wheel(b, .98, .3, 10, WD, WK); b.pop()
    for i in range(7): b.round_box((-.69 + .23 * i, 2.75, 1.08), (.22, 1.7, .06), .012, shade(hexc('#6b4a38'), .2 * (H(i, 9) - .5)), 1)
    swept(b, 1.12, 3.5, 1.0, -1.25, 1.4, 'shingles', hexc('#8a6a52'), 9, .2)
    j0, j1 = V(0, 2.1, -.7), V(0, 5.7, -3.9)
    for s in (-1, 1): b.sweep([j0 + X * s * .28, j0.lerp(j1, .5) + X * s * .2, j1 + X * s * .1], [.09, .085, .07], [.1, .095, .08], WD, 7); b.sweep([V(s * .5, 4.3, -.2), j0.lerp(j1, .78) + X * s * .14], [.035] * 2, [.035] * 2, WK, 6)
    for t in (.2, .4, .6, .8): p = j0.lerp(j1, t); b.beam(p - X * .26, p + X * .26, .07, .07, WL)
    b.stack.append(b.xf @ Matrix.Translation(j1) @ Matrix.Rotation(math.pi / 2, 4, 'Z')); b.lathe((0, 0, 0), [(0, -.06), (.24, -.06), (.24, -.035), (.18, 0), (.24, .035), (.24, .06), (0, .06)], IRON, 14); b.pop()
    tube(b, [V(0, 3.2, .1), j0.lerp(j1, .6) + Y * .3, j1 + Y * .24], .022, hexc('#b08a5a'), 5); e = j1 + V(0, -2.4, -.24); tube(b, [j1 + V(0, 0, -.24), e], .022, hexc('#b08a5a'), 5)
    b.lathe(tuple(e), [(0, .16), (.06, .14), (.09, .05), (.06, -.05), (0, -.08)], IRON, 8)
    for k in range(4): a = k * math.pi / 2 + .5; tube(b, [e, e - Y * .4 + D(a) * .32, e - Y * .95 + D(a) * .34], .014, hexc('#b08a5a'), 4)
    at_(b, e.x, e.y - 1.0, e.z, .3); crate(b, (0, .0, 0), .62, .62, .5, WL); b.pop()

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('DecorLook', (30, 30, 16), (0.36, 0.55, 0.22), 'Grass')
    SETS = {'mill': ((mill_tower, 0, 0), (mill_cap, 0, 0), (mill_sails, 0, 0)), 'milldoor': ((mill_tower, 0, 0),), 'millback': ((mill_tower, 0, 0), (mill_cap, 0, 0), (mill_sails, 0, 0)), 'barn': ((barn, 0, 0),), 'hut': ((hut, 0, 0),), 'light': ((lighthouse, 0, 0),), 'lamp': ((lighthouse, 0, 0),), 'ship': ((ship, -2.2, 0), (crane, 2.6, .8)), 'bridge': ((bridge, 0, 0),)}
    for fn, x, z in SETS[VIEW]:
        b = FB(); b.stack.append(b.xf @ Matrix.Translation((x, 0, z))); fn(b); b.stack.pop(); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    for o in sc.collection.objects:
        if o.type == 'MESH' and (o.name == 'Grass' or o.name.startswith('Ground')): o.location.z = {'bridge': -1.0, 'ship': -.4}.get(VIEW, 0)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'mill': ((0, 0, 6.4), (8.5, 21, 3.0), 34), 'milldoor': ((0, 2, 2.1), (3.2, 9.8, 2.2), 32), 'millback': ((0, 0, 6.4), (-12, -17, 7.0), 34), 'barn': ((0, 0, 3.3), (8.5, 14.5, 3.6), 32), 'hut': ((0, .4, 1.3), (4.4, 6.0, 2.2), 38), 'light': ((0, 0, 9.4), (9, 26, 5.0), 32), 'lamp': ((0, 0, 16.6), (4.5, 8.5, 18.0), 36), 'ship': ((0, 0, 2.6), (6, 13, 3.6), 36), 'bridge': ((0, 0, 1.6), (12, 9.5, 4.0), 30)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
