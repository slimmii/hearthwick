# What stands out in the country made to look made (game metres, y up, fronts at -z): the railway's stone viaduct (arches with
# their voussoirs, piers with cutwaters, buttresses with medallions, a corbelled parapet, lanterns, ivy) and its cast iron
# bridge (rings in the spandrels, a balustrade of saltires, stone abutments), the dry stone wall round a field, the fields'
# plants (lavender, pumpkins, cabbages, beans, lettuce), the cairn on a summit with its lines of flags,
# and what lies and grows in the wild (boulders, logs, stumps, ferns, flowers). Sizes are the
# game's (Railway/RailBridgeMeshes.cs, World/NatureMeshes.cs, World/WorldDecor.Summits.cs). Headless:
#   blender -b --factory-startup --python tools/blender_sketch/fieldlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: viaduct, iron, wall, crops, cairn, wild)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'marketlook.py').read().rsplit('if bpy.app.background:', 1)[0])
MORTAR = hexc('#8b8175'); PALE = hexc('#c9c0ae'); ASH = [hexc('#b9ae9b'), hexc('#a79d8c'), hexc('#c4b9a5'), hexc('#ada595'), hexc('#9d978c')]; HEMP = hexc('#c9ab78'); SNOWC = hexc('#f4f8fc')
def spiral(c, u, v, r, turns, n=22): return [Vector(c) + (Vector(u) * math.cos(a) + Vector(v) * math.sin(a)) * r * (1 - .86 * i / n) for i, a in ((i, math.tau * turns * i / n) for i in range(n + 1))]
def cap_stone(b, c, w, h, d, col, r=.03): b.round_box(tuple(c), (w, h, d), r, col, 1)

# ------------------------------------------------------------------ the viaduct: rails at y 0, along z, 3.1 wide
HW, DECK, RING, PIER = 1.5, -.5, .46, 1.7
def viaduct(b, bays=2, L=10.0, foot=-11.0, water=-10.2):
    R = (L - PIER) / 2; crown = -1.42; spring = crown - R; z0 = -bays * L / 2
    for k in range(bays):
        zc = z0 + (k + .5) * L; n = 17
        P_ = lambda a, r, x: V(x, spring + math.sin(a) * r, zc - math.cos(a) * r)
        # the barrel, the ring of voussoirs on either face with its keystone, the spandrels' stones over it
        grid(b, [[P_(math.pi * i / 20, R, x) for x in (-HW, 0, HW)] for i in range(21)], lambda i, j: shade(ASH[1], -.12 if i % 2 else -.05), both=True)
        for s in (-1, 1):
            for i in range(n):
                a0, a1 = math.pi * (i + .03) / n, math.pi * (i + .97) / n; key = i == n // 2; r1 = R + RING * (1.35 if key else 1.12 if i % 2 else 1); o = .12 if key else .06; c = shade(ASH[int(H(k + 5, i) * 5) % 5], .12 if key else .06 * H(k, i))
                F_ = [P_(a, r, s * (HW + o)) for a, r in ((a0, R - .02), (a1, R - .02), (a1, r1), (a0, r1))]; B_ = [P_(a, r, s * (HW - .3)) for a, r in ((a0, R - .02), (a1, R - .02), (a1, r1), (a0, r1))]
                b._emit(F_, [(0, 1, 2, 3)], c, False); [b.quad(F_[q], F_[(q + 1) % 4], B_[(q + 1) % 4], B_[q], dark(c, .12)) for q in range(4)]
            b.lump((s * (HW + .15), spring + R + .28, zc), (.1, .17, .15), light(PALE, .1), k, 1, .05, box=.3)
            y = spring - .2
            while y < DECK - .05:
                y1 = min(DECK, y + .48); ym = max(0, y + .24 - spring); ex = R + RING * .9; w = math.sqrt(max(0, ex * ex - ym * ym)); half = L / 2 - PIER * .5 * 0
                for q in (-1, 1):
                    if half - w > .15:
                        at = (lambda t, q=q, w=w: (V(s * (HW - .02), 0, zc + (-half + t if q < 0 else w + t)) if True else 0, Z, V(s, 0, 0)))
                        stone_run(b, at, 0, half - w, [y, y1], int(k * 31 + y * 7 + q * 3 + s * 100), .06, .55, 1.15, ASH, .22)
                y = y1
            b._emit([V(s * (HW - .04), y_, zc + z_) for y_, z_ in ((DECK, -L / 2), (DECK, L / 2))] + [P_(math.pi - math.pi * i / 20, R + .1, s * (HW - .04)) for i in range(21)], [tuple(range(23))], MORTAR, False)
    for k in range(bays + 1):
        z = z0 + k * L; end = k in (0, bays)
        # the pier: courses of ashlar that widen downward, a moulded impost, cutwaters in the river, moss at the waterline
        y = foot; r_ = 0
        while y < spring - .3:
            y1 = min(spring - .3, y + .52); bat = 1 + .02 * (spring - y); hx, hz = HW * bat + .03, PIER / 2 * bat
            for (u, n_, w, o) in ((Z, X, hz, hx), (-Z, -X, hz, hx), (-X, Z, hx, hz), (X, -Z, hx, hz)):
                stone_run(b, lambda t, u=u, n_=n_, w=w, o=o: (n_ * (o - .04) + V(0, 0, z) + u * (t - w), u, n_), 0, 2 * w, [y, y1], k * 97 + r_ * 5 + int(n_.x * 3 + n_.z * 7), .07, .6, 1.2, ASH, .75 if y < water + 1.2 else .15)
            b.box((0, (y + y1) / 2, z), (2 * hx - .1, y1 - y, 2 * hz - .1), MORTAR); y = y1; r_ += 1
        for h, o in ((-.3, .06), (-.14, .14), (.0, .08)): cap_stone(b, (0, spring + h + .07, z), 2 * HW + 2 * o + .1, .15, PIER + 2 * o, shade(PALE, -.06 + .3 * o), .04)
        for s in (-1, 1):
            bw = lambda y_: HW * (1 + .02 * (spring - y_))
            ys = [foot, water + .2, water + 1.2]
            for i in range(5):
                y0, y1 = foot + i * (ys[2] - foot) / 5, foot + (i + 1) * (ys[2] - foot) / 5; c = shade(mix(ASH[i % 5], MossD, .45 if y0 < water + .6 else .15), .0)
                for q in (-1, 1): A, T = V(s * bw(y0), y0 + .015, z + q * PIER * .56), V(s * (bw(y0) + 1.15), y0 + .015, z); up = Y * (y1 - y0 - .03); b.quad(A, T, T + up, A + up, shade(c, .06 * q)); 
            y0 = ys[2]; T = V(s * (bw(y0) + 1.22), y0, z); top = V(s * (bw(y0) - .05), y0 + 1.0, z)
            for q in (-1, 1): A = V(s * bw(y0), y0, z + q * PIER * .6); b.tri(A, T, top, shade(PALE, .05 * q), shade(PALE, .05 * q), light(PALE, .1)); b.tri(A - Y * .14, T - Y * .14, T, PALE); b.tri(A - Y * .14, T, A, PALE)
            # a buttress up the spandrel with a medallion, corbels, a gabled pillar with a lantern on it
            for i in range(9): y_ = spring + .15 + i * (DECK - spring - .15) / 9; h = (DECK - spring - .15) / 9; b.round_box((s * (HW + .1), y_ + h / 2, z), (.3, h - .02, (.95 if i % 2 else .8)), .03, shade(ASH[(i + k) % 5], .06), 1)
            c = V(s * (HW + .27), -2.35, z); b.sweep([c + (Z * math.cos(a) + Y * math.sin(a)) * .36 for a in [math.tau * i / 20 for i in range(21)]], [.06] * 21, [.05] * 21, light(PALE, .1), 6); rosette(b, c, Z, V(s, 0, 0), .3, light(PALE, .16), GOLD, 8)
            b.round_box((s * (HW + .1), .05, z), (.62, 1.25, .8), .05, shade(ASH[2], .05), 1); b.round_box((s * (HW + .1), .74, z), (.78, .14, .96), .05, light(PALE, .1), 1)
            if k % 2 == 1 or end: at_(b, s * (HW + .1), .81, z); lamp_head(b); b.pop()
            else: b.lathe((s * (HW + .1), .81, z), [(.16, 0), (.1, .06), (.1, .1), (.2, .2), (.22, .3), (.15, .42), (.05, .5), (0, .55)], light(PALE, .06), 12)
    # a string course on corbels, the parapet pierced with quatrefoils, its coping
    N_ = int(bays * L / .5)
    for s in (-1, 1):
        for i in range(N_): z = z0 + (i + .5) * .5; b.round_box((s * (HW + .1), DECK + .02, z), (.26, .22, .2), .04, shade(PALE, .08 * (H(i, 2) - .5)), 1)
        for i in range(N_ // 2): z = z0 + i + .5; cap_stone(b, (s * (HW + .1), DECK + .19, z), .38, .14, .985, shade(PALE, .1 * (H(i, 4) - .5) + .05)); cap_stone(b, (s * (HW + .04), .02, z), .2, .5, .98, shade(ASH[int(H(i, 5) * 5) % 5], .04)); cap_stone(b, (s * (HW + .04), .33, z), .34, .13, .985, shade(PALE, .1 * (H(i, 7) - .5) + .08))
    b.box((0, DECK + .1, 0), (2 * HW, .3, bays * L), dark(MORTAR, .1))
    # ivy up a pier and hanging from the parapet
    z = z0 + bays // 2 * L; vine(b, lambda t: (V(HW + .16, foot + 1.6, z + t), Z, X), -.2, .02, 9.5, 5, lambda s_, y_: abs(s_) < 1.0, .1, 1.0)
    for i in range(6): z = z0 + 1.7 + i * 3.1; hang(b, V(HW + .3, DECK + .3, z), X, 1.0 + .8 * H(i, 8), i); hang(b, V(-HW - .3, DECK + .3, z), -X, 1.0 + .8 * H(i, 9), i + 9)
def hang(b, p, n, ln, seed):
    """Ivy trailing down from an edge."""
    for q in range(4):
        u = Z * (.16 * (q - 1.5)); l_ = ln * (.55 + .5 * H(seed, q)); m = int(l_ / .09)
        for i in range(m): t = i / m; o = p + u + Z * .05 * math.sin(i * 1.7 + q) - Y * l_ * t + n * (.04 + .05 * H(seed + q, i)); leaf(b, o, (Z * (1 if i % 2 else -1) * .8 - Y).normalized(), n, .15 * (1.1 - .4 * t), LC[int(H(seed + q, i + 50) * 4) % 4])
def lamp_head(b):
    q = V(0, 0, 0); b.lathe(tuple(q), [(.14, 0), (.09, .05), (.05, .1), (.05, .22), (.12, .28), (.12, .32)], IRON, 8); b.lathe(tuple(q), [(.1, .32), (.15, .62)], P.Glass, 6); b.lathe(tuple(q), [(.15, .62), (.23, .62), (.21, .67), (.1, .8), (.04, .85), (.05, .9), (0, .96)], IRON, 6); [b.beam(q + D(math.tau * k / 6) * .11 + Y * .32, q + D(math.tau * k / 6) * .16 + Y * .63, .018, .018, IRON) for k in range(6)]

# ------------------------------------------------------------------ the iron bridge
def iron(b, L=12.0, foot=-5.0, water=-4.2, paint=hexc('#2f6b5c')):
    trim = GOLD; h = L / 2; rise = 2.2; y0 = -3.0; hz = h - .9
    ya = lambda z: y0 + rise * (1 - (z / hz) ** 2)
    for s in (-1, 1):
        x = s * 1.5; zs = [-hz + 2 * hz * i / 24 for i in range(25)]
        b.sweep([V(x, ya(z), z) for z in zs], [.2] * 25, [.13] * 25, paint, 4, 2); b.sweep([V(x, ya(z) + .13, z) for z in zs], [.13] * 25, [.03] * 25, light(paint, .12), 4, 2)
        b.round_box((x, -.42, 0), (.24, .2, L), .03, paint, 1); b.round_box((x, -.3, 0), (.36, .07, L), .02, light(paint, .15), 1)
        # rings between the arch and the beam, smaller toward the crown, rosettes in the big ones
        for q in (-1, 1):
            z = hz - .02
            for _ in range(7):
                r = .1
                for _i in range(30): r = (-.52 - ya(max(0, z - r))) / 2 - .06 if False else r
                gap = lambda r: (-.52 - ya(z - r) - .13)
                r = .02
                while 2 * r < gap(r) and r < .8: r += .01
                if r < .09: break
                c = V(x, -.52 - r, q * (z - r)); b.sweep([c + (Z * math.cos(a) + Y * math.sin(a)) * (r - .035) for a in [math.tau * i / 18 for i in range(19)]], [.05] * 19, [.07] * 19, paint, 5)
                if r > .25: rosette(b, c + X * s * .04, Z, V(s, 0, 0), r * .42, trim, REDC, 8); [b.beam(c + (Z * math.cos(a) + Y * math.sin(a)) * r * .3, c + (Z * math.cos(a) + Y * math.sin(a)) * (r - .05), .035, .05, paint) for a in [math.tau * (i + .5) / 4 for i in range(4)]]
                z -= 2 * r
        c = V(x + s * .13, -.72, 0); shield(b, c, s, paint)
        # the balustrade: posts with balls, saltires in rings, a round rail
        m = 8
        for i in range(m + 1):
            z = -h + L * i / m; b.lathe((s * 1.62, -.28, z), [(.07, 0), (.05, .08), (.035, .14), (.035, .55), (.055, .6), (.035, .66), (.035, 1.16), (.06, 1.2), (.05, 1.24), (.07, 1.3), (.05, 1.37), (0, 1.39)], paint, 8); b.sphere((s * 1.62, 1.08, z), .055, trim, 6, 8)
            if i < m:
                z1 = z + L / m; cc = V(s * 1.62, .3, (z + z1) / 2); b.sweep([V(s * 1.62, .92, z), V(s * 1.62, .92, z1)], [.05] * 2, [.045] * 2, light(paint, .1), 6); b.beam(V(s * 1.62, -.16, z), V(s * 1.62, -.16, z1), .04, .05, paint)
                for a_, b_ in ((V(s * 1.62, -.14, z), V(s * 1.62, .9, z1)), (V(s * 1.62, .9, z), V(s * 1.62, -.14, z1))): b.beam(a_, b_, .03, .03, paint)
                b.sweep([cc + Y * .08 + (Z * math.cos(a) + Y * math.sin(a)) * .2 for a in [math.tau * i_ / 14 for i_ in range(15)]], [.03] * 15, [.03] * 15, trim, 5)
        for z in (-hz * .5, 0, hz * .5): b.beam(V(-1.5, ya(z) + .1, z), V(1.5, ya(z) + .1, z), .08, .1, dark(paint, .1))
    for i in range(int(L / .3)): b.round_box((0, -.26, -h + .15 + .3 * i), (2.9, .08, .27), .015, shade(WD, .2 * (H(i, 1) - .5)), 1)
    # abutments: battered stone with quoins, a moulding, a pillar at each corner with a lantern
    for q in (-1, 1):
        for r in range(9):
            y = foot + r * .5; y1 = min(y + .5, -.45); o = .03 * (9 - r)
            for u, n_, w, d_ in ((X * q, V(0, 0, -q), 1.85 + o, .9 + o), (Z, X, .9 + o, 1.85 + o), (-Z, -X, .9 + o, 1.85 + o)): stone_run(b, lambda t, u=u, n_=n_, w=w, d_=d_: (V(0, 0, q * h) + n_ * (d_ - .03) + u * (t - w), u, n_), 0, 2 * w, [y, y1], r * 7 + q + int(n_.x * 5), .07, .5, 1.0, ASH, .8 if y < water + .6 else .2)
        b.box((0, (foot - .45) / 2, q * h), (3.6, -.45 - foot, 1.7), MORTAR); cap_stone(b, (0, -.4, q * h), 4.1, .2, 2.05, light(PALE, .05), .05)
        for s in (-1, 1):
            c = V(s * 1.8, 0, q * h); b.round_box(tuple(c + Y * .25), (.55, 1.2, .75), .05, ASH[2], 1); b.round_box(tuple(c + Y * -.25), (.7, .22, .9), .05, light(PALE, .05), 1); b.round_box(tuple(c + Y * .9), (.72, .14, .92), .05, light(PALE, .1), 1); at_(b, c.x, .96, c.z); lamp_head(b); b.pop(); rosette(b, c + V(s * .29, .3, 0), Z, V(s, 0, 0), .2, light(PALE, .1), GOLD, 8)
def shield(b, c, s, col):
    p = [(-.2, .24), (.2, .24), (.21, .02), (.12, -.18), (0, -.28), (-.12, -.18), (-.21, .02)]; pts = [c + Z * z + Y * y for z, y in p]; b._emit([q + X * s * .05 for q in pts], [tuple(range(7))], REDC, False); b.sweep([q + X * s * .04 for q in pts + pts[:1]], [.04] * 8, [.04] * 8, GOLD, 5); gear(b, c + X * s * .07, s)
def gear(b, c, s): b.sweep([c + (Z * math.cos(a) + Y * math.sin(a)) * .085 for a in [math.tau * i / 14 for i in range(15)]], [.03] * 15, [.025] * 15, GOLD, 5); [b.beam(c, c + (Z * math.cos(a) + Y * math.sin(a)) * .085, .015, .015, GOLD) for a in [math.tau * i / 6 for i in range(6)]]

# ------------------------------------------------------------------ the wall round a field (1.5 m runs)
def wall_run(b, seed, snow=False):
    y = 0
    for r, (h, d) in enumerate(((.27, .6), (.23, .53), (.21, .46))):
        x = -.75 + (.0 if r % 2 else .12) * 0; k = 0
        while x < .74:
            w = min(.26 + .3 * H(seed + r * 9, k), .75 - x); w = .75 - x if .75 - x - w < .14 else w; sd = seed * 50 + r * 11 + k; c = shade(Greys[int(H(sd, 1) * 5) % 5], .16 * (H(sd, 2) - .5)); c = mix(c, MossD, .4) if H(sd, 3) < .22 else c
            b.lump((x + w / 2, y + h / 2, .03 * (H(sd, 4) - .5)), (w * .56, h * .58, d * .5), c, sd, 1, .09, box=.72); x += w; k += 1
        y += h
    x = -.75; k = 0
    while x < .74:   # the coping: stones on edge, leaning together
        w = min(.13 + .09 * H(seed + 70, k), .75 - x); sd = seed * 70 + k; h = .2 + .07 * H(sd, 1); c = shade(Greys[int(H(sd, 2) * 5) % 5], .16 * (H(sd, 3) - .5) + .04); b.lump((x + w / 2 + .02, y + h * .42, .02 * (H(sd, 4) - .5)), (w * .56, h * .6, .27), mix(c, SNOWC, .9) if snow else c, sd, 1, .1, box=.6); x += w; k += 1
    for i in range(3 if not snow else 0): p = V(-.6 + 1.2 * H(seed, 60 + i), .66 - .3 * H(seed, 63 + i), -.27); moss_tuft(b, p, -Z, .09, seed + i)
def wall(b):
    for i in range(4): at_(b, -2.25 + 1.5 * i, 0, 0); wall_run(b, i % 2 + 1); b.pop()
    for i in range(18): x = -3 + 6 * H(3, i); [b.blade((x + .05 * k, 0, -.34 - .1 * H(4, i)), (x + .1 * k - .05, .22 + .2 * H(5, i + k), -.42 - .1 * H(4, i)), .03, LC[k], .1, 2) for k in range(3)]

# ------------------------------------------------------------------ crops
def leafy(b, q, o, up, ln, w, col, vein, curl=.25, frill=0.0, n=3, m=4, seed=0):
    """A leaf from q outward along o, rising by up, its sides cupped, its tip curling out; a pale midrib."""
    s = o.cross(Y).normalized(); g = []
    for i in range(n + 1):
        t = i / n; c = q + o * ln * t * (1 - .1 * t) + Y * (up * math.sin(t * 1.9) * ln - curl * ln * t ** 3); wd = w * (.25 + .95 * math.sin(math.pi * min(1, .12 + t * .8)) ** .8) * (1 if t < 1 else .75); row = []
        for j in range(m + 1): v = 2 * j / m - 1; row.append(c + s * v * wd + (Y - o * .3) * (abs(v) ** 1.6 * wd * .45 + frill * w * ((-1) ** (i + j)) * (abs(v) > .9)))
        g.append(row)
    grid(b, g, lambda i, j: vein if j in (m // 2 - 1, m // 2) and i == 0 else shade(col, .1 * i / n - .05 + (.05 if j % 2 else -.02)), both=True)
def lavender(b, seed=1):
    LEAFG, PUR = hexc('#7f9a72'), [hexc('#9a7ad8'), hexc('#8a66cc'), hexc('#b39ae6')]
    for i in range(16): a = i * 2.4; b.blade(tuple(D(a) * .06), tuple(D(a) * (.3 + .08 * H(1, i)) + Y * (.2 + .12 * H(2, i))), .028, shade(LEAFG, .2 * (H(3, i) - .5)), .1, 2)
    for i in range(24):
        a = i * 2.4 + .3; d = math.sqrt((i + .5) / 24); p = D(a) * d * .16 + Y * .1; t = D(a) * (d * .42) + Y * (.62 - .16 * d * d + .08 * H(4, i)); b.limb([p, p.lerp(t, .6) + Y * .05, t], [.007, .006, .005], LEAFG, 3); w = (t - p).normalized(); c = PUR[i % 3]
        b.limb([t - w * .02, t + w * .03, t + w * .1, t + w * .17, t + w * .2], [.012, .03, .034, .02, .0], c, 5, i, twist=.6)
        b.limb([t - w * .075, t - w * .05, t - w * .025], [.0, .02, .0], light(c, .1), 4)
def pumpkinplant(b, seed=1):
    col = hexc('#5f8f3f'); rib = 10; prof = [(0, .012), (.12, 0), (.22, .05), (.27, .15), (.25, .25), (.16, .315), (.06, .31), (0, .27)]
    g = [[D(math.tau * j / (rib * 2)) * r * (1.05 if j % 2 else .9) + Y * y for j in range(rib * 2)] for r, y in prof]; grid(b, g, lambda i, j: mix(light(col, .16), dark(col, .12), .85 if j % 4 < 2 else .15) if i < 6 else light(col, .1), True)
    b.limb([(0, .28, 0), (.02, .36, .01), (.08, .41, .03)], [.05, .032, .036], hexc('#8a9a4a'), 6)
    vinep = [V(.05, .39, .03), V(.24, .3, .16), V(.34, .06, .2), V(.5, .03, .06), V(.52, .03, -.22), V(.3, .03, -.42), V(-.04, .03, -.46), V(-.34, .04, -.38)]; tube(b, vinep, .014, hexc('#6b8a3a'), 5)
    for i, (x, z, h, r, a) in enumerate(((.46, .3, .3, .23, .5), (.58, -.14, .34, .2, -.3), (.1, -.52, .3, .22, -1.6), (-.4, -.36, .34, .25, -2.4), (-.42, .22, .26, .2, 2.7))): lobed(b, V(x, .03, z), h, r, a, shade(LEAFD, .12 * (i % 3) - .02), i)
    blossom(b, V(.3, .16, -.4), (V(.3, 1, -.4)).normalized(), .11, hexc('#f6b83c'), 3); b.sweep([V(.5, .04, .06)] + [V(.56 + .035 * math.cos(t), .1 + .022 * t, .08 + .035 * math.sin(t)) for t in [i * .9 for i in range(12)]], [.006] * 13, [.006] * 13, hexc('#8fb04a'), 4)
def lobed(b, p, h, r, a, col, seed):
    """A squash's leaf: five lobes on a stalk, folded along its veins."""
    o = D(a); c = p + Y * h + o * .06; b.limb([p, p.lerp(c, .6) - o * .03, c], [.014, .011, .01], hexc('#7f9a4a'), 4); n = (Y + o * .35).normalized(); u = o - n * o.dot(n); u = u.normalized(); v = n.cross(u)
    pts = []
    for i in range(11): t = -2.75 + 5.5 * i / 10; q = r * ((1.0, .72)[i % 2] if 0 < i < 10 else .5) * (1.1 - .1 * abs(t)); pts.append(c + (u * math.cos(t) + v * math.sin(t)) * q + n * (-.12 * r if i % 2 == 0 else .1 * r))
    for i in range(10): b.tri(c, pts[i], pts[i + 1], light(col, .25), shade(col, .06 if i % 2 else -.04)); b.tri(c, pts[i + 1], pts[i], dark(col, .05), dark(col, .15))
def cabbageplant(b, seed=1):
    dk, md, lt = hexc('#4f8a5a'), hexc('#7ab567'), hexc('#c3e08c')
    for k in range(6): a = k * math.tau / 6 + .2; leafy(b, D(a) * .05 + Y * .02, D(a), .28, .36, .17, shade(dk, .06 * (k % 3) - .04), light(md, .3), .22, .1, seed=k)
    for k in range(5): a = k * math.tau / 5 + .6; leafy(b, D(a) * .05 + Y * .05, D(a), .62, .27, .16, shade(md, .06 * (k % 2)), light(lt, .2), .12, .06, seed=k)
    b.lump((0, .19, 0), (.15, .14, .15), lt, seed, 1, .05)
    for k in range(3): a = k * 2.1; g = [[V(0, .19, 0) + (D(a + (j / 4 - .5) * 1.9) * math.cos(e) + Y * math.sin(e)) * (.157 + .012 * (j == 4)) for j in range(5)] for e in (-.2, .3, .8, 1.25)]; grid(b, g, lambda i, j, k=k: shade(lt, .05 * k - .03 * (j % 2)), both=True)
def beans(b, seed=1):
    top = V(0, 1.82, 0); col = [hexc('#5fa04a'), hexc('#78b656'), hexc('#4c8a42')]
    for i in range(3):
        a = i * math.tau / 3 + .3; f = D(a) * .4 - Y * .05; t = top - D(a) * .07 + Y * .12; b.limb([f, t], [.026, .019], WL, 6, i)
        w = lambda t_: f.lerp(t, t_) + (D(a + 1.57) * math.cos(t_ * 19 + i) + D(a) * math.sin(t_ * 19 + i)) * .045; tube(b, [w(.04 + .9 * k / 30) for k in range(31)], .009, hexc('#6a9a4a'), 4)
        for k in range(17):
            q = .06 + .9 * k / 17; o = D(a + k * 2.4 + i); p = w(q); r = .2 * (1.1 - .45 * q)
            for m_ in (-.75, 0, .75): d = (D(a + k * 2.4 + i + m_) - Y * .25).normalized(); leaf(b, p + o * .03, d, (Y * .75 + o * .7).normalized(), r * (1 if m_ == 0 else .8), col[(k + int(m_ * 2)) % 3])
            if k % 3 == 1: [b.limb([p + o * .06 + V(.02 * z, 0, .02 * z), p + o * (.08 + .015 * z) - Y * .1, p + o * (.06 + .02 * z) - Y * .21], [.008, .014, .004], hexc('#9cc65a'), 4) for z in (0, 1)]
            if k % 4 == 2: [blossom(b, p + o * .11 + Y * (.05 * z), o, .035, REDC, z) for z in range(3)]
    for k in range(3): tube(b, [top + Y * (.02 * k - .02) + D(t) * .05 for t in [math.tau * i / 8 for i in range(9)]], .012, HEMP, 5)
def lettuce(b, seed=1):
    for i, red in enumerate((False, True, False)):
        p = V((i - 1) * .33, .02, .03 * math.sin(i * 2)); c0, c1 = (hexc('#8fc24e'), hexc('#c9e87c')) if not red else (hexc('#8a3f4a'), hexc('#b9d06a'))
        for k in range(6): a = k * math.tau / 6 + i; leafy(b, p + D(a) * .02, D(a), .5, .17, .085, c0, light(c1, .3), .2, .3, 2, 4)
        for k in range(5): a = k * math.tau / 5 + .5 + i; leafy(b, p + D(a) * .015 + Y * .03, D(a), 1.0, .11, .07, mix(c0, c1, .6), light(c1, .2), .15, .3, 2, 4)
        b.lump(tuple(p + Y * .09), (.045, .05, .045), light(c1, .1), i, 1, .1)
def crops(b):
    for i, f in enumerate((lavender, lavender, lavender, pumpkinplant, cabbageplant, lettuce, beans)): at_(b, (-2.35, -1.75, -2.05, -.95, .1, 1.05, 2.2)[i], 0, (0, .1, .6, 0, .1, .3, -.3)[i], i * .9); f(b); b.pop()

# ------------------------------------------------------------------ the cairn on a summit
FLAGS = [hexc('#d9553f'), hexc('#f2c14e'), hexc('#3b97b3'), hexc('#fbf4e4'), hexc('#3f9a5a')]
def cairn(b, seed=1, pen=0):
    y = 0; slabs = ((.74, .13), (.66, .1), (.62, .13), (.54, .09), (.5, .12), (.41, .1), (.36, .11), (.28, .09), (.22, .1))
    for i, (r, h) in enumerate(slabs):
        c = shade(Greys[int(H(seed, i) * 5) % 5], .14 * (H(seed, i + 20) - .5)); o = V(.09 * (H(seed, i + 40) - .5), 0, .09 * (H(seed, i + 60) - .5)); M = 9; g = []
        for q, yy in ((0, 0), (.93, 0), (1, h * .3), (1, h * 1.2), (.9, h * 1.55), (0, h * 1.6)): g.append([o + D(math.tau * j / M + i) * r * q * (.82 + .34 * H(seed * 7 + i, j)) + Y * (y + yy + .02 * H(i, j)) for j in range(M)])
        grid(b, g, lambda a, j, c=c: SNOWC if a >= 3 and (i > 6 or H(i + seed, j) < .75) and i % 1 == 0 else shade(c, .05 * (j % 2)), True); y += h * 1.5
    for i in range(6): a = i * 1.07 + .4; r = .13 + .1 * H(seed + 3, i); b.lump(tuple(D(a) * (.85 + .25 * H(seed + 4, i)) + Y * r * .45), (r, r * .7, r * .85), Greys[i % 5], i, 1, .2, color_at=lambda n, c=Greys[i % 5]: SNOWC if n[1] > .6 else c)
    # the pole: bound where it stands in the heap, a ram's horns and a gilt sun on it, a bell
    top = V(.1, 2.75, .05); b.limb([(0, .9, 0), tuple(V(0, .9, 0).lerp(top, .55) + V(-.02, 0, 0)), tuple(top)], [.055, .046, .036], WD, 8); [b.lathe((.1 * yy / 2.75, yy, .05 * yy / 2.75), [(.058, -.03), (.066, 0), (.058, .03)], BRASSC, 9) for yy in (1.5, 2.1)]
    [tube(b, [V(.05, 1.28 + .035 * k, .02) + D(t) * .064 for t in [math.tau * i / 9 for i in range(10)]], .018, HEMP, 5) for k in range(4)]
    s0 = top + Y * .2; b.sphere(tuple(s0), .11, GOLD, 8, 12); [b.sweep([s0 + (X * math.cos(a) + Y * math.sin(a)) * .1, s0 + (X * math.cos(a) + Y * math.sin(a)) * (.27 if k % 2 == 0 else .2)], [.035, .004], [.02, .004], GOLD, 4) for k, a in enumerate([math.tau * i / 12 for i in range(12)])]; b.cyl(tuple(top), tuple(top + Y * .1), .045, .05, GOLD, 8)
    for s in (-1, 1): p = [top + V(0, -.16, 0) + V(s * (.05 + .3 * math.sin(t * .8)) , .13 * math.sin(t * 1.6) - .05 * t, .04 * t) for t in [i / 9 * 2.5 for i in range(10)]]; b.sweep(p, [.05 * (1 - i / 10.5) for i in range(10)], [.05 * (1 - i / 10.5) for i in range(10)], hexc('#e6d6b4'), 7)
    # the pennant: a swallow-tail of cloth that ripples, a peak and a sun sewn on it
    c = FLAGS[pen]; L_, y0 = 1.25, 2.5; g = [[V(.1 + L_ * u, y0 - .22 + (.24 - .1 * u) * v - .12 * u * u + .03 * math.sin(7 * u), .05 + .1 * math.sin(6 * u) * (.3 + u)) for v in (-1, -.35, .35, 1)] for u in [i / 10 for i in range(11)]]; tail = [V(.1 + L_ * 1.2, y0 - .22 + .17 * v - .16, .1) for v in (-1, 1)]; notch = g[10][1].lerp(g[10][2], .5) - X * .12
    grid(b, g, lambda i, j: light(FLAGS[1], .1) if j != 1 and i < 10 and False else (c if j == 1 else dark(c, .1)), both=True)
    # lines of flags from the pole to stones round about
    for k in range(4):
        a = .5 + k * 1.57; e = D(a) * 2.5 + Y * .1; q0 = V(.09, 2.2, .04); b.lump(tuple(e), (.2, .14, .17), Greys[k], k, 1, .2, color_at=lambda n: SNOWC if n[1] > .55 else Greys[1]); at = lambda t: q0.lerp(e, t) - Y * .5 * t * (1 - t); tube(b, [at(i / 14) for i in range(15)], .009, HEMP, 4); d = (e - q0); d.y = 0; d.normalize()
        for i in range(9):
            p, q = at(.07 + .1 * i), at(.07 + .1 * i + .075); col = FLAGS[(i + k) % 5]; w = V(.05 * math.sin(i * 2 + k), 0, .05 * math.cos(i * 3)); g = [[p - Y * .2 * t + w * t * t, p.lerp(q, .5) - Y * .2 * t + w * t * .4, q - Y * .2 * t + w * t * t] for t in (0, .5, 1)]; grid(b, g, col, both=True)
    # a carved stone leaning on it with the peak's own sign, a lantern somebody left
    at_(b, -.1, 0, -.86); b.stack.append(b.xf @ Matrix.Rotation(-.2, 4, 'X')); b.round_box((0, .3, 0), (.5, .64, .12), .05, Greys[0], 2); b.sweep([V(-.15, .2, -.066), V(-.03, .43, -.066), V(.03, .34, -.066), V(.08, .41, -.066), V(.17, .2, -.066)], [.03] * 5, [.012] * 5, light(Greys[0], .4), 4); b.sphere((.13, .47, -.06), .03, GOLD, 5, 8); b.pop(); b.pop()
    at_(b, .72, 0, -.62); lamp_head(b); b.pop()
BRASSC = hexc('#e0ad3e')

# ------------------------------------------------------------------ what grows and lies about in the wild
def mound(b, c, r, h, layers, seed, col, moss=0.0, n=10, dip=.22):
    """A boulder of bedded rock: its beds dip one way, each weathered back from the one below here and there (elsewhere the face runs
    on), its edges worn, its top broken into facets, its ledges lighter or under moss."""
    c = Vector(c); th = H(seed, 90) * 6.28; back = [0.0] * n; rings = []; ys = [-.14]
    for k in range(layers): ys.append(ys[-1] + (h + .14) * (.6 + .8 * H(seed + 7, k)) / layers)
    ys = [-.14 + (y + .14) * (h + .14) / (ys[-1] + .14) for y in ys]
    def P_(j, y, bk, o=0.0):
        a = math.tau * (j + .7 * (H(seed + 2, j) - .5)) / n; q = (.8 + .34 * H(seed, j)) * (1 - bk) * (1 - .16 * max(0, y) / h) + o; x, z = math.cos(a) * r[0] * q, math.sin(a) * r[1] * q
        return c + V(x, y + dip * (x * math.cos(th) + z * math.sin(th)) * min(1, max(0, y + .14) / h * 1.4), z)
    for k in range(layers):
        nxt = [min(.62, back[j] + (0 if H(seed + 11 * k, j) < .45 else .1 + .2 * H(seed + 13 * k, j))) for j in range(n)]; last = k == layers - 1; cc = shade(col, (.05, -.07, .03, -.03)[(k + seed) % 4]); y0, y1 = ys[k], ys[k + 1]; w = min(.05, (y1 - y0) * .3)
        for j in range(n):
            i = (j + 1) % n; f = shade(cc, .1 * (H(seed + k, j + 50) - .5)); b.quad(P_(j, y0, back[j]), P_(i, y0, back[i]), P_(i, y1 - w, back[i]), P_(j, y1 - w, back[j]), f); g = mix(MossL, MossD, .5 * H(seed + 5, j)) if H(seed + 3, j + k * 3) < moss else light(cc, .2)
            E, F_ = P_(j, y1, back[j] + .05), P_(i, y1, back[i] + .05); b.quad(P_(j, y1 - w, back[j]), P_(i, y1 - w, back[i]), F_, E, light(f, .16))
            if not last: G, K_ = P_(j, y1 + .0, max(nxt[j], back[j] + .05)), P_(i, y1, max(nxt[i], back[i] + .05)); b.quad(E, F_, K_, G, g)
            else: m = P_(0, h * 1.12, 1) + V(.18 * r[0] * (H(seed, 60) - .5), 0, .18 * r[1] * (H(seed, 61) - .5)); b.tri(E, F_, m, shade(g, .1 * (H(seed + 9, j) - .5)))
        back = [max(nxt[j], back[j] + .05) for j in range(n)]
def frond(b, p, o, ln, rise, col, pairs=6):
    p = Vector(p); s = o.cross(Y); at = lambda t: p + o * ln * t * (1 - .15 * t) + Y * (rise * math.sin(t * 2.3) * .9)
    for k in range(pairs):
        t0, t1 = .12 + .8 * k / pairs, .12 + .8 * (k + .85) / pairs; w = ln * .34 * math.sin(math.pi * min(1, .25 + .75 * (1 - k / pairs))) ; a, m = at(t0), at(t1)
        for q in (-1, 1): b.tri(a, m, at(t0 + .13) + s * q * w - Y * .05 * w * 4 * .3, shade(col, .06 * q + .03 * k - .05))
    b.tri(at(.88) + s * .015, at(.88) - s * .015, at(1.02), light(col, .15)); b.blade(tuple(p), tuple(at(.9)), .012, dark(col, .25), .3, 2)
def ferns(b, seed=1):
    for i in range(8): a = i * 2.4 + seed; frond(b, V(0, .02, 0), D(a), .5 + .25 * H(seed, i), .3 + .16 * H(seed + 1, i), shade(hexc('#5cae52'), .14 * (H(seed + 2, i) - .5)))
    for i in range(2): a = 1 + i * 2.6; q = D(a) * .07; tube(b, [q, q + Y * .22] + spiral(q + Y * .27 + D(a) * .0, D(a) * -1, Y, .05, 1.1, 9), .012, hexc('#8fc060'), 4)
def stemmed(b, n, r, seed, hmin, hmax, head):
    for i in range(n): a = i * 2.4 + seed; p = D(a) * r * math.sqrt((i + .5) / n); t = p + V(.1 * (H(seed, i) - .5), hmin + (hmax - hmin) * H(seed + 1, i), .1 * (H(seed + 2, i) - .5)); b.blade(tuple(p), tuple(t), .012, LEAFD, .05, 1); head(b, t, i); b.blade(tuple(p), tuple(p + D(a + 1) * .13 + Y * (t.y * .5)), .03, LEAF, .25, 2)
def daisies(b, seed=1, col=WHITE):
    def head(b, t, i):
        n_ = V(.3 * math.sin(i * 2), 1, .3 * math.cos(i * 3)).normalized(); u = n_.cross(Z).normalized(); v = n_.cross(u)
        for k in range(9): a = math.tau * k / 9 + i; d = u * math.cos(a) + v * math.sin(a); s = n_.cross(d); r = .105; b.quad(t + d * r * .2, t + d * r * .85 - s * r * .27 + n_ * .012, t + d * r * 1.05 + n_ * .004, t + d * r * .85 + s * r * .27 + n_ * .012, shade(col, -.05 if k % 2 else 0))
        b.lump(tuple(t + n_ * .012), (.036, .026, .036), GOLD, i, 1, 0)
    stemmed(b, 11, .55, seed, .28, .5, head)
def lupins(b, seed=1, col=hexc('#9a7fd6')):
    def head(b, t, i):
        for k in range(6):
            r = .06 * (1 - k / 7); y = -.05 + k * .052
            for j in range(5): a = math.tau * j / 5 + k * .63; d = D(a); s = D(a + 1.57); q = t + Y * y; b.tri(q + Y * .045 + d * r * .3, q + d * r * 1.25 - s * r * .55 - Y * .008, q + d * r * 1.25 + s * r * .55 - Y * .008, light(col, .05 * k), shade(col, -.06), shade(col, -.02))
        b.limb([t + Y * .24, t + Y * .33], [.016, 0], light(col, .3), 4)
    stemmed(b, 8, .5, seed, .42, .66, head)
    for i in range(5): a = i * 2.4 + 1; q = D(a) * .34 + Y * .13; [b.tri(q, q + D(a + m * .7) * .13 + D(a + m * .7 + 1.57) * .025 + Y * .02, q + D(a + m * .7) * .13 - D(a + m * .7 + 1.57) * .025 + Y * .02, LEAFD, LEAF, LEAF) for m in range(9)]
def poppies(b, seed=1, col=hexc('#e8483a')):
    def head(b, t, i):
        n_ = V(.35 * math.sin(i * 2), 1, .35 * math.cos(i * 3)).normalized(); u = n_.cross(Z).normalized(); v = n_.cross(u)
        for k in range(4):
            a = math.tau * k / 4 + i; f = lambda da, r, h: t + (u * math.cos(a + da) + v * math.sin(a + da)) * r + n_ * h; r = .1 if k % 2 else .092
            g = [[f(-.5, .012, 0), f(0, .012, 0), f(.5, .012, 0)], [f(-.85, r * .8, .045), f(0, r * .75, .035), f(.85, r * .8, .045)], [f(-.55, r * 1.1, .085), f(0, r * 1.22, .075), f(.55, r * 1.1, .085)]]; grid(b, g, lambda i_, j: shade(col, (-.3, .0, .1)[i_] - .05 * (k % 2)), both=True)
        b.lump(tuple(t + n_ * .025), (.024, .026, .024), hexc('#3a4a2a'), i, 1, 0)
    stemmed(b, 9, .55, seed, .26, .46, head)
def big_log(b, ln=3.0, r=.3):
    n, m = 14, 7; bark = hexc('#8a5a3a'); ax = lambda x: V(x, r * .84 + .03 * math.sin(x * 2), .04 * math.sin(x * 1.7))
    g = [[ax(-ln / 2 + ln * i / (m - 1)) + (Y * math.cos(math.tau * j / n) + Z * math.sin(math.tau * j / n)) * r * (1.05 if j % 2 else .9) * (1 - .1 * i / (m - 1)) * (1 + .05 * H(i, j)) for j in range(n)] for i in range(m)]; grid(b, g, lambda i, j: shade(bark, (.1 if j % 2 else -.2) + .06 * H(i, j + 9)), True)
    for e, x in ((-1, -ln / 2), (1, ln / 2)):
        q = ax(x); R_ = r * (.95 if e < 0 else .86); rings = [(1, hexc('#c89058')), (.86, hexc('#e8c08a')), (.62, hexc('#d9a868')), (.36, hexc('#c08548') if e > 0 else hexc('#3a2418'))]
        for k, (w, c) in enumerate(rings): b._emit([q + X * e * (.004 * k + .006) + (Y * math.cos(math.tau * j / n) + Z * math.sin(math.tau * j / n)) * R_ * w for j in range(n)], [tuple(range(n))], c, False)
    b.limb([(.4, r * 1.3, .05), (.62, r * 2.2, -.12), (.7, r * 2.9, -.2)], [.09, .065, .05], bark, 7); b.limb([(-.7, r * 1.0, .2), (-.8, r * 1.2, .5)], [.07, .055], bark, 7)
    for i in range(9): x = -1.3 + 2.6 * H(4, i); b.lump(tuple(ax(x) + V(0, r * .93, .16 * (H(5, i) - .5))), (.2 + .12 * H(6, i), .05, .13), (Moss, MossD, MossL)[i % 3], i, 1, .2)
    for i in range(4):   # shelves of fungus
        x = -.25 + .17 * i; y = r * (.9 + .18 * (i % 2)); c = V(x, y, -r * .93); g = [[c + V(math.cos(a) * w, h, -abs(math.sin(a)) * w * .8) for a in [math.pi * j / 6 for j in range(7)]] for w, h in ((.085, -.012), (.095, .004), (.07, .022), (0, .028))]; grid(b, g, lambda i_, j: (hexc('#f2dcb0'), hexc('#e8a24e'), hexc('#c96f34'), hexc('#a8552a'))[i_], both=True)
    for i, (x, z) in enumerate(((-1.1, -.42), (1.05, .42), (.2, .45))): [frond(b, V(x, .02, z), D(k * 1.5 + i), .34, .22, shade(hexc('#5cae52'), .05 * k), 5) for k in range(4)]
    for i, (x, z, h, c) in enumerate(((1.2, -.42, .13, REDC), (1.34, -.34, .08, REDC), (-1.35, .4, .1, hexc('#c98b4a')))): toadstool(b, V(x, 0, z), h, c, i)
def toadstool(b, p, h, col, seed):
    r = h * .85; b.lathe(tuple(p), [(r * .4, 0), (r * .27, h * .4), (r * .26, h * .95)], hexc('#fbf3e2'), 8); b.lathe(tuple(p + Y * h), [(r * .26, -.02 * 1), (r * .9, -r * .12), (r, 0), (r * .92, r * .3), (r * .6, r * .6), (0, r * .74)], col, 12); b.lathe(tuple(p + Y * h), [(r * .24, -r * .02), (r * .88, -r * .13)], hexc('#f6e2c0'), 12)
    for k in range(6): a = k * 2.4 + seed; q = r * (.25 + .5 * H(seed, k)); b.lump(tuple(p + D(a) * q + Y * (h + r * .74 * math.sqrt(max(0, 1 - (q / r) ** 2)))), (r * .12, r * .06, r * .12), WHITE, k, 1, 0)
def big_stump(b, h=.46):
    n = 16; bark = hexc('#8a5a3a'); root = lambda a: max(0, math.cos(a * 5)) ** 2
    g = [[D(math.tau * j / n) * (r0 + rt * root(math.tau * j / n) + (.018 if j % 2 else -.012)) + Y * y for j in range(n)] for y, r0, rt in ((-.06, .42, .34), (.05, .38, .2), (.16, .355, .08), (.3, .34, .03), (h, .335, .02))]; grid(b, g, lambda i, j: shade(bark, (.08 if j % 2 else -.18) + (-.1 if i == 0 else 0)), True)
    for k, (w, c) in enumerate(((1, hexc('#b57a44')), (.9, hexc('#e8c08a')), (.68, hexc('#d9a868')), (.5, hexc('#ecca98')), (.28, hexc('#c98f52')))): b._emit([D(math.tau * j / n) * .345 * w + Y * (h + .003 * k) for j in reversed(range(n))], [tuple(range(n))], c, False)
    b._emit([V(.02, h + .02, .03), V(.31, h + .02, .1), V(.32, h + .02, .06)], [(0, 1, 2)], hexc('#6b4129'), False)
    for i in range(6): a = 2.4 + i * .5; b.lump(tuple(D(a) * (.3 if i % 2 else .37) + Y * (h if i % 2 else .1 + .1 * H(1, i))), (.11, .05, .1), (Moss, MossD, MossL)[i % 3], i, 1, .2)
    for k in range(5): frond(b, D(3.4) * .42, D(k * 1.26), .3, .2, shade(hexc('#5cae52'), .04 * k), 5)
    toadstool(b, V(.36, 0, -.36), .13, REDC, 1); toadstool(b, V(.47, 0, -.26), .08, REDC, 2); q = V(-.1, h, .1); b.blade(tuple(q), tuple(q + Y * .2), .008, LEAFD, .02, 1); [leaf(b, q + Y * (.12 + .04 * k), (D(k * 2.2) + Y * .5).normalized(), Y, .09, LC[k % 4]) for k in range(5)]
def boulders(b, seed=1, moss=0.0): c = hexc('#a49c90') if seed % 2 else hexc('#9297a0'); mound(b, (0, 0, 0), (.74, .6), .66 + .14 * (seed % 2), 3, seed, c, moss); mound(b, (.66, 0, -.38), (.36, .32), .3, 2, seed + 5, shade(c, .06), moss, 8); b.lump((-.72, .06, -.3), (.17, .12, .14), light(c, .08), seed, 1, .2); b.lump((.2, .05, -.72), (.12, .09, .1), c, seed + 1, 1, .2)
def mossrock(b): boulders(b, 3, .72); [frond(b, V(-.62, .02, -.42), D(k * 1.26), .36, .24, shade(hexc('#5cae52'), .04 * k), 5) for k in range(5)]; [frond(b, V(.3, .5, .1), D(k * 1.6), .24, .16, shade(hexc('#5cae52'), .04 * k), 4) for k in range(4)]
def wild(b):
    for f, x, z in ((lambda b: boulders(b, 1), -3.4, 1.4), (lambda b: boulders(b, 2), -1.4, 1.5), (mossrock, .7, 1.5), (big_stump, 2.6, 1.3), (big_log, -2.2, -.3), (daisies, .3, -.3), (lupins, 1.7, -.3), (poppies, 3.0, -.3), (ferns, -.9, -1.3)): at_(b, x, 0, z); f(b); b.pop()

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('FieldLook', (60, 60, 20), {'viaduct': (.24, .55, .62), 'iron': (.24, .55, .62), 'cairn': (.93, .95, .98), 'crops': (.42, .28, .18)}.get(VIEW, (.36, .55, .22)), 'Ground' + VIEW)
    fn, up = {'viaduct': (viaduct, 10.2), 'iron': (iron, 4.2), 'wall': (wall, 0), 'crops': (crops, 0), 'cairn': (cairn, 0), 'wild': (wild, 0)}[VIEW]
    b = FB(); b.stack.append(b.xf @ Matrix.Translation((0, up, 0))); fn(b); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'viaduct': ((0, 0, 6), (22, 13, 8), 32), 'iron': ((0, 0, 3.2), (11, 7, 6), 36), 'wall': ((0, 0, .4), (-1.5, 4.2, 1.5), 40), 'crops': ((0, 0, .5), (0, 5, 2.4), 40), 'cairn': ((0, 0, 1.3), (-1.6, 6, 2.4), 36), 'wild': ((-.1, .1, .3), (.6, 7.5, 3.6), 40)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
