# The traders' wagons, the gift shops' stalls, the rune stones and the camp made to look made (game metres, y up, fronts at -z):
# a painted vardo under a hooped canvas with a carved crown at each end, on dished wheels with gilt spokes; a stall whose posts
# wear ribbons, its valance fringed, a great parcel under a bow over it; a menhir with a plait of knotwork down its face, a
# stone kerb, ivy, candles before it; a fire with a kettle over it and logs in their bark. Sizes are the game's
# (Trade/TradeMeshes.cs, Friends/GiftMeshes.cs, Runestones/RuneMeshes.cs, Campfire/CampfireMeshes.cs). Headless:
#   blender -b --factory-startup --python tools/blender_sketch/marketlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: wagon, wagonback, shop, stone, camp)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'decorlook.py').read().rsplit('if bpy.app.background:', 1)[0])
F = V(0, 0, -1)
def diamond(b, c, u, n, r, col): v = n.cross(u); b._emit([c + u * r + n * .004, c + v * r * 1.3 + n * .004, c - u * r + n * .004, c - v * r * 1.3 + n * .004], [(0, 1, 2, 3)], col, False)

# ------------------------------------------------------------------ the wagon
L, BED, BACK, FRONT, LO, HI = 2.5, .66, .56, -.5, 1.01, 1.33
def gilt_wheel(b, x, z, paint, side):
    """A dished wheel: painted felloes with a gilt line, turned spokes, a brass cap on its hub; side: which way its face looks (z)."""
    r = .44; b.stack.append(b.xf @ Matrix.Translation((x, r, z)) @ Matrix.Rotation(math.pi / 2 * side, 4, 'X'))
    b.lathe((0, 0, 0), [(r, -.04), (r + .012, -.036), (r + .012, .036), (r, .04)], IRON, 22)
    b.lathe((0, 0, 0), [(r - .09, -.034), (r - .085, -.044), (r, -.044), (r, .044), (r - .085, .044), (r - .09, .034), (r - .09, -.034)], paint, 22)
    b.lathe((0, 0, 0), [(r - .055, .045), (r - .035, .049), (r - .02, .045)], GOLD, 22)
    for k in range(8):
        d = D(math.tau * k / 8 + .2); b.sweep([d * .06 + Y * .05, d * .15 + Y * .045, d * .24 + Y * .02, d * .36], [.02, .034, .018, .024], [.02, .03, .018, .022], paint, 7); b.sweep([d * .185 + Y * .035, d * .215 + Y * .03], [.031] * 2, [.031] * 2, GOLD, 7)
    b.lathe((0, 0, 0), [(.085, -.07), (.1, -.05), (.1, .05), (.085, .08), (.06, .1), (.07, .11), (.055, .15), (.03, .165), (0, .17)], paint, 12); b.lathe((0, 0, 0), [(.071, .105), (.058, .152), (.032, .168), (0, .174)], GOLD, 12)
    b.pop()
def crown(b, x, side, c1, trim, z0, z1, ey, top):
    """The carved board over an end of the canvas: an arch with a scalloped edge, painted scrolls and a sun in it."""
    zc, half = (z0 + z1) / 2, (z1 - z0) / 2; n = 18; P_ = lambda a, o: V(x, ey + math.sin(a) * (top + o), zc - math.cos(a) * (half + o))
    for o0, o1, dx, col in ((-.05, .05, .05, WD), (-.03, .03, .062, trim)):
        g = [[P_(math.pi * k / n, o) + X * side * h for o, h in ((o0, -.03), (o0, dx - .01), ((o0 + o1) / 2, dx), (o1, dx - .01), (o1, -.03))] for k in range(n + 1)]; grid(b, g, col)
    for k in range(n): a = math.pi * (k + .5) / n; b.lump(tuple(P_(a, .055) + X * side * .02), (.035, .035, .035), GOLD if k % 2 else trim, k, 1, 0)
    t = P_(math.pi / 2, .1) + X * side * .03; rosette(b, t + X * side * .04, Z, X * side, .12, GOLD, c1, 10)
    for s in (-1, 1): scroll(b, t + V(side * .02, -.02, s * .2), Z * s, Y, .1, .016, 3.2, -1.2, .02, GOLD); b.lathe(tuple(P_(0 if s < 0 else math.pi, .02) - Y * .02 + X * side * .03), [(0, -.11), (.03, -.08), (.045, -.03), (.02, .01), (.03, .03), (0, .04)], GOLD, 8)
def wagon(b, c1=hexc('#c4553a'), c2=hexc('#fbf0dc'), trim=hexc('#a8452f'), field=hexc('#e9b04a')):
    x1 = L / 2; paint = trim
    for s in (-1, 1):
        for z, sd in ((FRONT - .06, -1), (BACK + .1, 1)): gilt_wheel(b, s * .82, z, light(c1, .1), sd)
        b.cyl((s * .82, .44, FRONT), (s * .82, .44, BACK + .1), .045, .045, IRON, 8)
        # leaf springs under the bed
        for z in (FRONT + .1, BACK - .06):
            for k in range(3): w = .3 - .07 * k; b.sweep([V(s * .82 - w, .6 - .03 * k, z), V(s * .82, .5 - .012 * k, z), V(s * .82 + w, .6 - .03 * k, z)], [.028] * 3, [.009] * 3, IRON, 4)
    b.round_box((0, BED, .03), (L, .12, 1.16), .035, WD, 2)
    # its front: panels in a painted frame, a flower in each, a carved apron below, brackets under the counter
    for i in range(5):
        c = V(-x1 + .25 + i * .5, BED + .175, FRONT - .02); panel(b, c, X, F, .48, .28, paint, field if i % 2 == 0 else light(c1, .25), .05, .035); rosette(b, c + F * .03, X, F, .075, WHITE if i % 2 == 0 else GOLD, c1 if i % 2 == 0 else trim, 8)
        for s in (-1, 1): scroll(b, c + X * s * .13 + F * .03, X * s, Y, .045, .008, 2.6, 1.0, .008, trim if i % 2 == 0 else GOLD)
    m = 20
    for i in range(m): x = -x1 + L * (i + .5) / m; b._emit([V(x - .06, BED - .05, FRONT - .06), V(x + .06, BED - .05, FRONT - .06), V(x + .06, BED - .1, FRONT - .06), V(x, BED - .155, FRONT - .06), V(x - .06, BED - .1, FRONT - .06)], [(0, 1, 2, 3, 4)], (paint, GOLD)[i % 2], False)
    b.round_box((0, BED + .33, FRONT - .05), (L + .16, .06, .17), .025, WL, 2)
    tube(b, [V(-x1 - .06, BED + .29, FRONT - .12), V(x1 + .06, BED + .29, FRONT - .12)], .018, GOLD, 6)
    for x in (-x1 + .02, -.5, .5, x1 - .02): b.sweep([V(x, BED + .28, FRONT - .11), V(x, BED + .2, FRONT - .1), V(x, BED + .1, FRONT - .05)], [.03, .035, .02], [.03, .025, .015], WK, 6)
    # the sides: panels with a diamond; the back: tongued boards, a shuttered window, a rack
    for s in (-1, 1):
        for z0, z1 in ((FRONT + .05, .02), (.06, BACK - .04)): c = V(s * (x1 - .01), BED + .22, (z0 + z1) / 2); panel(b, c, Z * -s, X * s, z1 - z0, .34, paint, light(c1, .25), .05, .03); diamond(b, c + X * s * .025, Z * -s, X * s, .07, GOLD)
    for i in range(12): x = -x1 + .1 + (L - .2) * (i + .5) / 12; b.round_box((x, 1.37, BACK), ((L - .2) / 12 - .006, 1.35, .05), .012, shade(c1, .12 * (H(51, i) - .5)), 1)
    for y in (.8, 1.96): b.round_box((0, y, BACK + .035), (L - .16, .08, .04), .015, paint, 1)
    b.round_box((0, BED + .2, -.22), (L - .06, .3, .52), .02, WD, 2); b.round_box((0, BED + .36, .28), (L - .06, .62, .5), .02, dark(WD, .1), 2)
    # (the step's front in little drawers with brass knobs)
    for i in range(6): x = -x1 + .23 + (L - .46) * i / 5; b.round_box((x, 1.17, .025), (.38, .23, .03), .015, light(WD, .08), 1); b.lump((x, 1.17, 0), (.02,) * 3, GOLD, i, 1, 0)
    n = V(0, 0, 1); window_dress(b, V(0, 1.12, BACK + .03), -X, n, .52, .56, 8, trim, True)
    for s in (-1, 1): panel(b, V(s * .84, 1.4, BACK + .03), -X, n, .5, .84, paint, light(c1, .25), .06, .025); rosette(b, V(s * .84, 1.4, BACK + .06), -X, n, .12, GOLD, WHITE, 8)
    # turned posts with gilt rings, arched braces between
    for s in (-1, 1):
        for z in (FRONT + .02, BACK):
            q = V(s * (x1 - .02), .72, z); b.lathe(tuple(q), [(.05, 0), (.055, .3), (.07, .34), (.04, .4), (.05, .55), (.05, .85), (.04, .98), (.07, 1.04), (.055, 1.1), (.055, 1.36)], WK, 10)
            for y in (.34, 1.04): b.lathe(tuple(q), [(.066, y - .022), (.078, y), (.066, y + .022)], GOLD, 10)
        b.beam(V(s * (x1 - .02), 1.05, FRONT), V(s * (x1 - .02), 1.05, BACK), .05, .09, WK); arch(b, (s * (x1 - .02), 1.72, FRONT + .06), (0, 0, 1), .34, .34, .045, .05, WD); arch(b, (s * (x1 - .06), 1.72, FRONT + .02), (-s, 0, 0), .34, .34, .045, .05, WD)
    # the canvas over its hoops: it bellies between them, a braid along each seam; a deep scalloped valance with a gilt edge and tassels
    z0, z1, top, ey = FRONT - .32, BACK + .16, .5, 1.95; half = (z1 - z0) / 2; zc = (z0 + z1) / 2; W = L + .3; st = 8; arc = 14
    Cv = lambda x, a, o: V(x, ey + math.sin(a) * (top + o), zc - math.cos(a) * (half + o))
    for i in range(st):
        xa, xb = -W / 2 + W * i / st, -W / 2 + W * (i + 1) / st; col = c1 if i % 2 == 0 else c2
        for o, dc in ((.02, 0), (-.01, .25)): grid(b, [[Cv(xa + (xb - xa) * t, math.pi * k / arc, o + .028 * math.sin(math.pi * t)) for t in (0, .33, .67, 1)] for k in range(arc + 1)], dark(col, dc))
    for i in range(st + 1): x = -W / 2 + W * i / st; tube(b, [Cv(x, math.pi * k / arc, .028) for k in range(arc + 1)], .013, GOLD if i % 2 == 0 else trim, 5)
    for z, s in ((z0, -1), (z1, 1)):
        valance(b, (-W / 2, ey + .02, z), (W / 2, ey + .02, z), (0, 0, s), .2, W / 16, c1, c2); tube(b, [V(-W / 2, ey + .02, z + s * .02), V(W / 2, ey + .02, z + s * .02)], .022, GOLD, 6)
        for i in range(17): x = -W / 2 + W * i / 16; b.lathe((x, ey - .16, z + s * .015), [(0, -.09), (.022, -.075), (.016, -.03), (.022, -.01), (.014, .02), (0, .03)], GOLD, 6)
    for s in (-1, 1): crown(b, s * W / 2, s, c1, trim, z0, z1, ey, top)
    # shafts with iron caps, a splinter bar; a step, a lantern on a scrolled hook
    for z in (-.22, .28): b.limb([(x1 - .1, BED, z), (x1 + .45, BED - .18, z * .9), (x1 + 1, .05, z * .8)], [.045, .042, .036], light(c1, .1), 8); b.sweep([V(x1 + .93, .085, z * .81), V(x1 + 1.03, .035, z * .8)], [.042, .038], [.042, .038], IRON, 8)
    b.beam(V(x1 + .72, .33, -.2), V(x1 + .72, .33, .25), .05, .05, WK)
    q = V(1.0, 1.56, FRONT - .1); lantern(b, V(1.0, 1.95, FRONT - .1)) if 'lantern' in globals() else None

# ------------------------------------------------------------------ the gift shop
HL, FZ, BZ = 1.4, -.75, .75
def ribbon_bow(b, c, u, n, s, col):
    """A bow: two loops, two tails, a knot."""
    v = -n.cross(u)
    for q in (-1, 1):
        lp = [c + u * q * s * x + v * s * y + n * s * z for x, y, z in ((.05, 0, .05), (.35, .3, .2), (.72, .36, .22), (.85, .1, .14), (.6, -.1, .08), (.05, -.02, .05))]
        for w, k in ((.16, 0),): b.sweep([Vector(p) for p in lp], [s * x for x in (.05, .13, .17, .16, .13, .05)], [s * .02] * 6, shade(col, .05 * q), 6, up=[n] * 6) if False else b.sweep([Vector(p) for p in lp], [s * x for x in (.03, .05, .06, .06, .05, .03)], [s * x for x in (.05, .13, .17, .16, .13, .05)], shade(col, .05 * q), 7)
        b.sweep([c + n * s * .04, c + u * q * s * .3 - v * s * .4 + n * s * .1, c + u * q * s * .45 - v * s * .85 + n * s * .04], [s * .04, s * .09, s * .11], [s * .02] * 3, dark(col, .08), 6)
    b.lump(tuple(c + n * s * .08), (s * .13,) * 3, light(col, .1), 1, 1, 0)
def shop(b, c1=hexc('#e46f8a'), c2=hexc('#fff3e0')):
    dk, li = WK, WL
    # the counter: a painted front in panels with hearts, corner posts, a carved apron, the top with a lip
    b.round_box((0, .93, FZ + .16), (2 * HL + .1, .07, .5), .03, li, 2); tube(b, [V(-HL - .02, .885, FZ - .06), V(HL + .02, .885, FZ - .06)], .018, GOLD, 6)
    b.box((0, .48, FZ + .34), (2 * HL - .1, .06, .4), WD)
    for i in range(5):
        c = V(-HL + .28 + i * (2 * HL - .56) / 4, .47, FZ); panel(b, c, X, F, .54, .78, light(c1, .12) if i % 2 else c2, c2 if i % 2 else light(c1, .12), .075, .045)
        k = c1 if i % 2 else c2; h = []
        for q in range(17): t = math.tau * q / 16; h.append(c + X * .0095 * 16 * math.sin(t) ** 3 * .75 + Y * .0095 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) * .75 + F * .075)
        [b._emit([c + F * .078, h[i], h[i + 1]], [(0, 1, 2)], k, False) for i in range(16)]
        for s in (-1, 1): scroll(b, c + X * s * .1 + Y * -.2 + F * .025, X * s, Y, .05, .008, 2.8, 1.2, .009, GOLD); scroll(b, c + X * s * .1 + Y * .2 + F * .025, X * s, -Y, .05, .008, 2.8, 1.2, .009, GOLD)
    b.round_box((0, .06, FZ), (2 * HL, .12, .1), .02, dk, 1)
    # posts wound with ribbon, brackets, flowers climbing two of them
    for s in (-1, 1):
        x = s * (HL - .08)
        for z, h in ((FZ + .02, 2.16), (BZ - .08, 2.5)):
            b.lathe((x, 0, z), [(.075, 0), (.075, .12), (.055, .16), (.05, .85), (.07, .9), (.045, .98), (.045, h - .3), (.07, h - .22), (.055, h - .15), (.055, h)], WHITE, 12)
            g = [[V(x, 0, z) + D(a := math.tau * i / 10) * .049 + Y * (1.02 + (h - 1.4) * i / 40 + dy) for i in range(41)] for dy in (0, .075)]; grid(b, g, c1)
        arch(b, (x, 1.72, FZ + .04), (0, 0, 1), .42, .42, .05, .05, dk); arch(b, (x - s * .04, 1.72, FZ + .02), (-s, 0, 0), .42, .42, .05, .05, dk)
        for i in range(6): b.round_box((s * (HL - .06), .5, -.6 + .22 * i), (.04, .78, .21), .012, shade(li, .14 * (H(5, i + s) - .5)), 1)
    # the back: boards, shelves with a scalloped edge on turned brackets, bunches of ribbon on a rod
    for i in range(12): b.round_box((-HL + .08 + (2 * HL - .16) * (i + .5) / 12, 1.24, BZ - .02), ((2 * HL - .16) / 12 - .006, 2.4, .04), .012, shade(mix(c2, WL, .55), .1 * (H(9, i) - .5)), 1)
    for y in (1.15, 1.55):
        b.round_box((0, y, BZ - .16), (2 * HL - .12, .045, .3), .012, WD, 1)
        for i in range(22): x = -HL + .06 + (2 * HL - .12) * (i + .5) / 22; b._emit([V(x + .058 * math.cos(math.pi * k / 6), y - .02 - .05 * math.sin(math.pi * k / 6), BZ - .315) for k in range(7)], [tuple(range(7))], (c2, c1)[i % 2], False)
        for s in (-1, 0, 1): arch(b, (s * (HL - .2), y - .3, BZ - .04), (0, 0, -1), .24, .26, .035, .04, dk)
    tube(b, [V(-.55, 2.02, BZ - .12), V(.55, 2.02, BZ - .12)], .014, GOLD, 6)
    for i in range(6):
        x = -.45 + .18 * i; c = (hexc('#4aa3c8'), c1, GOLD, hexc('#6fae5a'), hexc('#8a6fd0'), WHITE)[i]; b.stack.append(b.xf @ Matrix.Translation((x, 2.02, BZ - .12)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')); b.lathe((0, 0, 0), [(.02, -.05), (.09, -.05), (.09, -.035), (.07, -.03), (.07, .03), (.09, .035), (.09, .05), (.02, .05)], c, 12); b.pop()
        b.sweep([V(x, 1.99, BZ - .19), V(x + .02, 1.86, BZ - .2), V(x - .015, 1.72 - .05 * (i % 2), BZ - .19)], [.03, .03, .03], [.004] * 3, dark(c, .06), 4)
    # the awning: it bellies between its poles, striped, braided; a scalloped, fringed valance; roses along its front
    n = 9; x0 = -HL - .18; W = 2 * HL + .36; za, ya, zb, yb = BZ + .06, 2.58, FZ - .42, 2.14; R = 8
    At = lambda x, t, o=0: V(x, ya + (yb - ya) * t - .09 * math.sin(math.pi * t) + .012 * math.cos((x - x0) / W * n * math.tau) + o, za + (zb - za) * t)
    for i in range(n):
        xa, xb = x0 + W * i / n, x0 + W * (i + 1) / n; col = c1 if i % 2 == 0 else c2
        for o, dc in ((0, 0), (-.02, .22)): grid(b, [[At(xa + (xb - xa) * u, k / R, o + (.02 * math.sin(math.pi * u) if o == 0 else 0)) for u in (0, .33, .67, 1)] for k in range(R + 1)], dark(col, dc))
        if i: tube(b, [At(xa, k / R, .012) for k in range(R + 1)], .009, GOLD, 4)
    valance(b, (x0, yb + .01, zb), (x0 + W, yb + .01, zb), (0, 0, -1), .2, W / 18, c1, c2); tube(b, [V(x0, yb + .01, zb - .02), V(x0 + W, yb + .01, zb - .02)], .026, GOLD, 6)
    for i in range(19): b.lathe((x0 + W * i / 18, yb - .16, zb - .015), [(0, -.08), (.02, -.065), (.014, -.025), (.02, -.01), (0, .02)], GOLD, 6)
    for s in (-1, 1): b.beam(V(s * (HL - .08), 2.14, FZ + .02), V(s * (HL + .1), yb, zb), .045, .045, dk); tube(b, [At(x0 + (W if s > 0 else 0), k / R, .02) for k in range(R + 1)], .028, dk, 6)
    for i in range(26):
        t = (i + .5) / 26; x = x0 + W * t; p = V(x, yb + .06 + .02 * math.sin(i * 2.1), zb - .05); b.lump(tuple(p), (.06, .045, .05), shade((LEAF, LEAFD)[i % 2], .06 * (H(3, i) - .5)), i, 1, .1)
        if i % 2 == 0: blossom(b, p + V(0, .035, -.04), V(.15 * math.sin(i), .55, -1).normalized(), .055, (WHITE, c1, hexc('#f2c14e'))[i // 2 % 3], i)
    # over it a great parcel on a carved shelf, tied with a bow, a heart either side
    q = V(0, yb + .16, zb + .12); b.round_box(tuple(q), (1.0, .06, .42), .02, dk, 1)
    for s in (-1, 1): scroll(b, q + V(s * .62, .05, -.02), X * s, Y, .11, .018, 3.4, -1.2, .02, GOLD); b.beam(q + X * s * .4 - Y * .02, q + X * s * .4 - Y * .16 + Z * .1, .04, .04, dk)
    p = q + Y * .28; b.round_box(tuple(p), (.62, .48, .4), .03, c2, 2)
    for i in range(3): [b._emit([p + V(-.24 + .24 * i + .04 * math.cos(math.tau * k / 8), .16 - .16 * j + .04 * math.sin(math.tau * k / 8), -.206) for k in range(8)], [tuple(range(8))], c1, False) for j in range(3) if i != 1]
    b.box(tuple(p), (.12, .5, .42), c1); b.box(tuple(p + Y * .02), (.64, .11, .43), c1); b.round_box(tuple(p + Y * .2), (.67, .12, .45), .03, light(c2, .1), 2); b.box(tuple(p + Y * .2), (.13, .13, .47), c1)
    ribbon_bow(b, p + Y * .3 - Z * .05, X, F, .42, c1)
    # a lantern, and by its side a crate heaped with parcels
    lantern(b, V(0, 2.04, FZ - .12))
    cx = 1.95; b.stack.append(b.xf @ Matrix.Translation((cx, 0, 0))); crate(b, (0, 0, 0), .62, .52, .42, li); b.pop()
    for x, y, z, s, yaw, pc, rc in ((-.12, .42, -.05, .32, .25, c1, WHITE), (.16, .42, .08, .26, -.35, hexc('#8fd0b8'), GOLD), (.02, .7, 0, .22, .7, GOLD, hexc('#c8453a'))): at_(b, cx + x, y + s * .4, z, yaw); b.round_box((0, 0, 0), (s, s * .8, s), .02, pc, 1); b.box((0, 0, 0), (s * .2, s * .82, s * 1.03), rc); b.box((0, 0, 0), (s * 1.03, s * .82, s * .2), rc); ribbon_bow(b, V(0, s * .42, 0), X, V(0, .5, -.87), s * .55, rc); b.pop()

# ------------------------------------------------------------------ a rune stone
def menhir(b, seed=3):
    H_, W_, T = 3.0, .56, .33; rock = hexc('#9c9a93'); ys = [-.4, 0, .35, .7, 1.05, 1.4, 1.75, 2.1, 2.45]
    def rg(y, i):
        t = max(0, y) / H_; w = W_ * (1 - .3 * t + .08 * math.sin(t * 3.1)) * (1 + (H(seed, 90 + i) - .5) * .06); bk = T * (1 - .25 * t); o = []
        for k, (x, z) in enumerate([(-w * .82, -T), (w * .82, -T), (w * .95, -T * .8), (w, -T * .3), (w * .94, bk * .45), (w * .58, bk), (0, bk * 1.12), (-w * .58, bk), (-w * .94, bk * .45), (-w, -T * .3), (-w * .95, -T * .8)]): j = 1 if k < 2 else 1 + (H(seed, 100 + i * 11 + k) - .5) * .12; o.append(V(x * j, y, z * (j if z > 0 else 1)))
        return o
    g = [rg(y, i) for i, y in enumerate(ys)]
    def col(i, j): c = shade(rock, (H(seed, 300 + i * 13 + j) - .5) * .12); y = ys[i]; c = mix(c, MossD, .75 * max(0, .7 - y) / .7) if j > 0 else c; return mix(c, hexc('#b9bf6a'), .6) if j > 1 and H(seed, 500 + i * 7 + j) < .14 else c
    for i in range(len(g) - 1):
        for j in range(11): j1 = (j + 1) % 11; a, c, d, e = g[i][j], g[i][j1], g[i + 1][j1], g[i + 1][j]; q = col(i, j); b._emit([a, c, d], [(0, 1, 2)], q, False); b._emit([a, d, e], [(0, 1, 2)], shade(q, .03), False)
    top = g[-1]; cap = [V(p.x * .62, H_ - .22 - .12 * (.5 - p.x / W_ * .5) + .06 * H(seed, 700 + k), p.z * .7) for k, p in enumerate(top)]; bs = V(0, H_ + .02, 0)
    for j in range(11): j1 = (j + 1) % 11; b.quad(top[j], top[j1], cap[j1], cap[j], shade(rock, .06 + .06 * (H(4, j) - .5))); b._emit([cap[j], cap[j1], bs], [(0, 1, 2)], mix(rock, MossD, .6) if j in (4, 5, 6) else shade(rock, .1), False)
    # a sunk field for the rune with a raised rim, a plait down either side, a knot under it, a spiral over it
    z = -T; wf = lambda y: W_ * (1 - .3 * y / H_ + .08 * math.sin(y / H_ * 3.1)) * .82
    pale, cut = light(rock, .16), dark(rock, .42)
    for s in (-1, 1):
        n = 46
        for q in (-1, 1):
            pts = [V(s * (wf(.55 + 1.75 * k / n) - .085) + q * .04 * math.sin(k * .55), .55 + 1.75 * k / n, z - .006 - .008 * (1 if math.cos(k * .55) * q > 0 else 0)) for k in range(n + 1)]; b.sweep(pts, [.016] * (n + 1), [.012] * (n + 1), pale if q > 0 else light(rock, .08), 4)
        for d in (.02, .15): b.sweep([V(s * (wf(y) - d), y, z - .002) for y in (.5, 1.1, 1.7, 2.34)], [.007] * 4, [.004] * 4, cut, 4)
    for y in (.5, 2.34): b.sweep([V(-wf(y) + .02, y, z - .002), V(wf(y) - .02, y, z - .002)], [.007] * 2, [.004] * 2, cut, 4)
    for s in (-1, 1): scroll(b, V(s * .1, 2.52, z - .0), X * s, Y, .085, .012, 4.4, 1.2, .012, pale)
    # the rune itself
    for a, c in (((-.18, 1.0), (0, 1.9)), ((0, 1.9), (.18, 1.0)), ((0, 1.9), (0, 1.0))): b.sweep([V(*a, z - .003), V(*c, z - .003)], [.034] * 2, [.004] * 2, hexc('#ffd98a'), 4)
    # a kerb of stones round it, a flag before it, ivy up one side, ferns and flowers, candles, a bowl
    for k in range(13):
        a = math.tau * k / 13; d = D(a)
        if d.z < -.75: continue
        r = 1.0 + .08 * H(6, k); b.lump(tuple(d * r + Y * .06), (.2 + .06 * H(7, k), .13 + .07 * H(8, k), .17), mix(shade(rock, .14 * (H(9, k) - .5)), MossD, .4 if k % 3 == 0 else 0), k, 1, .16)
    for x, zz, w, d in ((-.36, -1.0, .6, .5), (.32, -.98, .62, .54), (0, -1.5, .74, .44), (-.55, -1.46, .3, .36), (.62, -1.48, .34, .4)): b.round_box((x, .01, zz), (w, .08, d), .03, shade(rock, .16 * (H(int(x * 50), 3) - .5)), 2)
    vine(b, lambda s: (V(W_ - .03, 0, .02 + s), V(0, 0, 1), V(1, 0, 0)), 0, .02, 2.3, 9, lambda s, y: abs(s) < .26, .06, 1.0)
    for x, h in ((-.62, .2), (-.5, .13), (-.7, .1)): q = V(x, .05, -.62); b.lathe((x, .05, -.62 - .1 * h * 5 % .2), [(0, 0), (.045, 0), (.04, h), (.03, h + .008), (0, h - .01)], hexc('#f6ecd2'), 9); b.lathe((x, .05 + h, -.62 - .1 * h * 5 % .2), [(0, 0), (.014, .02), (.008, .05), (0, .08)], hexc('#ffc04a'), 6)
    b.lathe((.52, .05, -.72), [(0, .02), (.08, .02), (.15, .07), (.16, .11), (.14, .1), (.1, .06), (0, .05)], hexc('#c96f45'), 14)
    for k in range(7): blossom(b, V(.52, .13, -.72) + D(k * 2.4) * .08, (D(k * 2.4) * .4 + Y).normalized(), .05, (hexc('#e86a8a'), WHITE, hexc('#f2c14e'))[k % 3], k)

# ------------------------------------------------------------------ the camp
def bark_log(b, a, c, r, seed, n=12, cut=hexc('#e3b67c')):
    a, c = Vector(a), Vector(c); ax = (c - a).normalized(); u = ax.cross(Y); u = (X if u.length < .1 else u).normalized(); v = ax.cross(u); g = []
    for i in range(6): t = i / 5; g.append([a.lerp(c, t) + (u * math.cos(q := math.tau * j / n) + v * math.sin(q)) * r * (1 + (.07 if j % 2 else -.03) + .06 * (H(seed + i, j) - .5)) for j in range(n)])
    grid(b, g, lambda i, j: shade(hexc('#7a4f36'), .1 * (j % 2) + .1 * (H(seed, i * 9 + j) - .5)), True)
    for p, s in ((a, -1), (c, 1)):
        for k, q in enumerate((.96, .7, .42, .16)): b._emit([p + ax * s * .004 * (k + 1) + (u * math.cos(math.tau * j / n) + v * math.sin(math.tau * j / n)) * r * q for j in range(n)], [tuple(range(n))], shade(cut, -.1 if k % 2 else .04), False)
def camp(b):
    rock = STONE
    b.lathe((0, 0, 0), [(.62, 0), (.56, .02), (.4, .035), (.2, .06), (0, .065)], hexc('#6b6660'), 14)
    for i in range(12): a = math.tau * i / 12 + .1 * H(1, i); b.lump(tuple(D(a) * .53 + Y * .06), (.13 + .035 * H(4, i), .1 + .05 * H(5, i), .12), mix(shade(rock, .24 * (H(3, i) - .6)), hexc('#3a332c'), .3 * H(8, i)), i, 1, .16)
    for i in range(9): a = math.tau * H(11, i); b.lump(tuple(D(a) * (.72 + .2 * H(12, i)) + Y * .02), (.05, .035, .045), shade(rock, .2 * (H(13, i) - .5)), i + 30, 1, .15)
    bark_log(b, (-.3, .08, -.08), (.3, .08, .06), .055, 7, 8); bark_log(b, (-.06, .09, -.3), (.08, .09, .3), .05, 8, 8)
    for i in range(5): a = math.tau * i / 5 + .4; bark_log(b, tuple(D(a) * .33 + Y * .04), tuple(D(a) * .05 + Y * .5), .045, 20 + i, 8)
    for i in range(7): a = i * .9; b.sweep([D(a) * .12 + Y * .05, D(a) * .1 + Y * .3, D(a + .4) * .06 + Y * (.55 + .2 * H(9, i))], [.07, .08, .004], [.05, .05, .004], (hexc('#ff9a3a'), hexc('#ffd24a'), hexc('#ff7a2a'))[i % 3], 6)
    # forked poles and a bar across the fire, a kettle on its chain
    for s in (-1, 1): b.limb([(.02 * s, 0, s * .82), (0, .6, s * .74), (0, 1.12, s * .7)], [.032, .03, .026], WK, 7); [b.limb([(0, 1.1, s * .7), (q * .09, 1.26, s * .68)], [.024, .014], WK, 6) for q in (-1, 1)]; b.limb([(0, .7, s * .73), (.09, .8, s * .77)], [.014, .005], WK, 5)
    b.limb([(0, 1.17, -.86), (.01, 1.18, 0), (0, 1.16, .84)], [.024, .026, .022], WD, 7)
    for k in range(4): b.sweep([V(0, 1.15 - .05 * k + .03 * math.sin(a), .0) + (X if k % 2 else Z) * .016 * math.cos(a) for a in [math.tau * q / 8 for q in range(9)]], [.006] * 9, [.006] * 9, IRON, 4)
    pipe(b, [(-.13, .87, 0), (-.1, .95, 0), (0, .99, 0), (.1, .95, 0), (.13, .87, 0)], .009, IRON, 10, 5)
    b.lathe((0, .68, 0), [(0, 0), (.1, .005), (.155, .05), (.165, .11), (.13, .18), (.14, .2), (.13, .205), (.11, .19), (0, .17)], IRON, 14); b.lathe((0, .68, 0), [(.08, .2), (.06, .23), (.02, .24), (.025, .26), (0, .275)], light(IRON, .08), 12); b.sweep([V(0, .78, -.15), V(0, .8, -.22), V(0, .87, -.27)], [.028, .02, .014], [.028, .02, .014], IRON, 7)
    # the logs to sit on: bark, a flat split top, moss, a toadstool; mugs, a blanket over one
    for s in (-1, 1):
        at_(b, s * 1.3, 0, 0, math.pi / 2); y = .17; bark_log(b, (-.475, y, 0), (.475, y, 0), .185, 40 + s, 16)
        b.round_box((0, .345, 0), (.86, .03, .22), .012, hexc('#e3b67c'), 1); [b.box((0, .3615, -.06 + .06 * k), (.8, .002, .006), hexc('#c4935a')) for k in range(3)]
        for x in (-.3, .3): b.lump((x, .03, .14 * s), (.08, .05, .07), rock, 5, 1, .15)
        for k in range(5): b.lump((-.4 + .2 * k + .05 * H(6, k), .2 + .1 * H(7, k), .16), (.07, .04, .04), MossD, k, 1, .15)
        b.pop()
if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('MarketLook', (30, 30, 16), (0.36, 0.55, 0.22), 'Grass')
    for fn in ({'wagon': wagon, 'wagonback': wagon, 'shop': shop, 'stone': menhir, 'camp': camp}[VIEW],):
        b = FB(); fn(b); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'wagon': ((0, 0, 1.25), (-2.6, 5.2, 2.2), 42), 'wagonback': ((0, 0, 1.25), (3.4, -4.6, 2.2), 42), 'shop': ((.1, 0, 1.4), (-1.9, 5.8, 2.1), 40), 'stone': ((0, .2, 1.35), (-1.6, 4.6, 1.9), 40), 'camp': ((0, 0, .5), (-1.8, 2.8, 1.7), 40)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
