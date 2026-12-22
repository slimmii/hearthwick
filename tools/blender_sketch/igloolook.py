# The igloo made to look made (game metres, y up, front -Z): cut blocks of snow with worn edges, now and then one of clear
# blue ice; the tunnel's mouth an arch of ice with a snowflake cut in its keystone, icicles, a garland of fir and antlers over
# it, a woven curtain drawn aside; ice windows in frames of ice; pennants round the dome and a pennon on top; lanterns of
# snowballs, snowshoes and a shovel by the door. Ported to Building/BuildingMesher.Igloo.cs and .IglooLook.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/igloolook.py -- OUT.png VIEW SAMPLES W H   (VIEW: igloo, mouth)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'marketlook.py').read().rsplit('if bpy.app.background:', 1)[0])
G = {'__file__': S + 'igloo.py'}
exec(open(S + 'igloo.py').read().rsplit('def igloo(', 1)[0], G)
adir, atan_, se, dome_at, radius_at, arch, in_passage, dome_h, h01 = (G[k] for k in ('adir', 'atan_', 'se', 'dome_at', 'radius_at', 'arch', 'in_passage', 'dome_h', 'hash01'))
Sh, TunW, TunH, TunT, TunL, Found = G['Shell'], G['TunW'], G['TunH'], G['TunT'], G['TunL'], .25
Core, Blue, Cold, IceC, IceD = hexc('#eef4fa'), hexc('#c3d8ea'), hexc('#8fb0cc'), hexc('#a9dcf2'), hexc('#5fa9d0')
Snow_ = hexc('#f6f9fc'); Red, Teal, Yel = hexc('#d9553f'), hexc('#3fa7b8'), hexc('#f2c14e')

def block(b, P, u0, u1, v0, v1, seed, nu, keep=None, rise=.05, ice=None):
    """A cut block on P(u, v) -> (point, normal): its edges worn down to the mortar, its face a little askew."""
    f = h01(seed, 5); clear = h01(seed, 9) < .07 if ice is None else ice
    top, low = (light(IceC, .25), mix(IceC, IceD, .5)) if clear else (mix(Core, Blue, .35 * f), mix(Core, Blue, .45 + .4 * f))
    fu = [0, .09] + [.09 + .82 * i / nu for i in range(1, nu)] + [.91, 1]; fv = [0, .13, .87, 1]; a = (h01(seed, 6) - .5) * .03; c = (h01(seed, 7) - .5) * .03
    gu, gv = (u1 - u0) * .025, (v1 - v0) * .035; g = []
    for j, y in enumerate(fv):
        row = []
        for i, x in enumerate(fu):
            p, n = P(u0 + gu + (u1 - u0 - 2 * gu) * x, v0 + gv + (v1 - v0 - 2 * gv) * y); inside = 0 < i < len(fu) - 1 and 0 < j < 3
            row.append(p + n * ((rise * (.75 + .5 * f) + a * (x - .5) * 2 + c * (y - .5) * 2) if inside else -.004))
        g.append(row)
    for j in range(3):
        for i in range(len(fu) - 1):
            q = [g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]]
            if keep and not keep((q[0] + q[2]) / 2): continue
            b._emit(q, [(0, 1, 2, 3)], low if j == 0 else light(top, .3) if j == 2 else mix(low, top, .75), False)

def flake(b, c, u, n, r, col, d=.016):
    v = n.cross(u)
    for k in range(6):
        a = math.tau * k / 6; w = u * math.cos(a) + v * math.sin(a); s = n.cross(w); b.sweep([c, c + w * r], [r * .075, r * .05], [d, d], col, 4)
        for q, l in ((.45, .34), (.72, .22)):
            for e in (-1, 1): b.sweep([c + w * r * q, c + w * r * (q + l * .6) + s * e * r * l * .8], [r * .05, r * .02], [d, d * .6], col, 4)

def pennants(b, pts, n, hang=.26, cols=(Red, Yel, Teal, Snow_)):
    b.sweep(pts, [.012] * len(pts), [.012] * len(pts), hexc('#8a6a48'), 4)
    for i in range(n):
        t = (i + .5) / n * (len(pts) - 1); k = min(int(t), len(pts) - 2); p = pts[k] + (pts[k + 1] - pts[k]) * (t - k); w = (pts[k + 1] - pts[k]).normalized(); o = V(p.x, 0, p.z).normalized() * .035
        c = cols[i % len(cols)]; a, d, tip = p - w * .1, p + w * .1, p - Y * hang + o * .3
        b.tri(a + o * .2, d + o * .2, tip, c); b.tri(a + o * .2 - Y * .055 + w * .02, d + o * .2 - Y * .055 - w * .02, p - Y * .1 + o * .5, light(c, .45))

def fir(b, path, n, seed, r=.1):
    """A garland of fir: short twigs of needles round a path, with red berries and a few cones."""
    for i in range(n):
        t = (i + .5) / n * (len(path) - 1); k = min(int(t), len(path) - 2); p = path[k] + (path[k + 1] - path[k]) * (t - k); w = (path[k + 1] - path[k]).normalized(); a = H(seed, i) * math.tau
        u = w.orthogonal().normalized(); o = u * math.cos(a) + w.cross(u) * math.sin(a); d = (w * (.9 if i % 2 else -.9) + o).normalized(); s = d.cross(o).normalized(); c = shade(hexc('#3f7a4a'), .3 * (H(seed, i + 50) - .4))
        for q in (-1, 0, 1): b.tri(p - s * .012, p + s * .012, p + d * r * (1.6 if q == 0 else 1.2) + s * q * r * .8, c if q else light(c, .12))
        if i % 5 == 2: b.lump(tuple(p + o * .07), .03, Red, i, 1, 0)

def curtain(b, x0, x1, y1, y0, z, at, col, stripe):
    """A woven curtain in folds from (x0, y1) drawn aside to x1 at its waist."""
    n, m = 12, 7; g = []
    for j in range(m + 1):
        t = j / m; pinch = 1 - .55 * math.exp(-((t - .55) / .22) ** 2); row = []
        for i in range(n + 1): u = i / n; x = x0 + (x1 - x0) * u * pinch; row.append(at(x, y1 + (y0 - y1) * t, z + .035 * math.cos(math.pi * i)))
        g.append(row)
    grid(b, g, lambda j, i: shade(stripe if j in (1, 5) else col, .08 if i % 2 else -.06), both=True)

def snow_lantern(b, p, k=1.0):
    """A cone of snowballs with a candle in it."""
    r = .085 * k
    for row, (n, R) in enumerate(((8, .2), (7, .165), (5, .115), (3, .06))):
        for i in range(n):
            if row < 2 and i == 0: continue
            a = math.tau * (i + .5 * (row % 2)) / n; b.lump((p[0] + math.sin(a) * R * k, p[1] + r * .8 + row * r * 1.45, p[2] - math.cos(a) * R * k), r, mix(Snow_, Blue, .25 * H(i, row)), i + row * 9, 1, .05)
    b.lump((p[0], p[1] + r * .8 + 4 * r * 1.38, p[2]), r * .8, Snow_, 3, 1, .05); b.lump((p[0], p[1] + .13, p[2]), (.055, .11, .055), hexc('#ffc45a'), 4, 1, 0)

def snowshoe(b, p, u, up, s=1.0):
    n = up.cross(u).normalized(); O = [p + u * (math.sin(a) * .13 * s * (1 + .15 * math.cos(a))) + up * ((.36 - .36 * math.cos(a)) * s) for a in [math.tau * i / 16 for i in range(17)]]
    b.sweep(O, [.016] * 17, [.016] * 17, WD, 5); b.sweep([p + up * .02, p - up * .22 * s], [.018, .008], [.018, .008], WD, 5)
    for k in range(4): y = (.16 + .14 * k) * s; w = .115 * s; b.sweep([p + up * y - u * w, p + up * y + u * w], [.006] * 2, [.006] * 2, hexc('#d8c39a'), 3)
    for e in (-1, 1): [b.sweep([p + up * (.1 + .12 * k) * s - u * e * .1 * s, p + up * (.24 + .12 * k) * s + u * e * .1 * s], [.005] * 2, [.005] * 2, hexc('#d8c39a'), 3) for k in range(4)]

def antlers(b, p, u, n, s):
    for e in (-1, 1):
        P = [p, p + u * e * .16 * s + Y * .06 * s, p + u * e * .34 * s + Y * .22 * s + n * .04, p + u * e * .38 * s + Y * .5 * s + n * .1, p + u * e * .3 * s + Y * .7 * s + n * .12]; b.limb(P, [.03 * s, .03 * s, .026 * s, .02 * s, .008 * s], hexc('#e9d9b8'), 7)
        for k, (q, w, h) in enumerate(((1, .06, .2), (2, .2, .14), (3, .16, .12))): b.limb([P[q], P[q] + u * e * w * s + Y * h * s * .6 + n * .03, P[q] + u * e * w * s * 1.1 + Y * h * s * 1.3 + n * .04], [.022 * s, .015 * s, .004 * s], hexc('#e9d9b8'), 6)

def igloo(b, R=3, windows=(3, 15), seed=1):
    rm = R * 1.5; h = Sh / 2; slots = G['slots'](R); da0 = math.tau / slots; doors = [0.0]; wins = [k * da0 for k in windows]
    keep = lambda p: not in_passage(rm, p, doors)
    def win_hole(p):
        a = math.atan2(p.x, -p.z); return any(abs((a - w + math.pi) % math.tau - math.pi) * rm < .52 and 1.12 < p.y < 2.32 for w in wins)
    def outer(a, t):
        p = dome_at(rm, t, a, h); n = (dome_at(rm, t + 1e-3, a, h) - dome_at(rm, t - 1e-3, a, h)).cross(atan_(a)).normalized(); return p, (n if n.dot(p) > 0 else -n)
    prof = [dome_at(rm, math.pi / 2 * i / 200, 0, h) for i in range(201)]; ln = [0.0]
    for i in range(1, 201): ln.append(ln[-1] + (prof[i] - prof[i - 1]).length)
    rows = max(3, round(ln[-1] / .42))
    def t_at(f): L_ = f * ln[-1]; i = next((i for i in range(1, 201) if ln[i] >= L_), 200); return math.pi / 2 * (i - 1 + (L_ - ln[i - 1]) / max(1e-6, ln[i] - ln[i - 1])) / 200
    for k in range(rows - 1):
        t0, t1 = t_at(k / rows), t_at((k + 1) / rows); rr = (rm + h) * se((t0 + t1) / 2)[0]; n = max(5, round(math.tau * rr / .7)); da = math.tau / n
        for i in range(n): a0 = (da / 2 if k % 2 else 0) + i * da; block(b, outer, a0, a0 + da, t0, t1, seed * 700 + k * 61 + i, max(2, round(da * rr / .28)), lambda p: keep(p) and not win_hole(p))
    seg = 48
    for j in range(20):
        for i in range(seg):
            q = [dome_at(rm, math.pi / 2 * jj / 20, math.tau * ii / seg, h - .015) for jj, ii in ((j, i), (j, i + 1), (j + 1, i + 1), (j + 1, i))]
            if keep((q[0] + q[2]) / 2): b._emit(q, [(0, 1, 2, 3)], Cold, False)
    # the cap: a snowy crown of stones round the vent, a carved pole with a pennon
    top = dome_at(rm, math.pi / 2, 0, h); tc = t_at((rows - 1) / rows)
    b.lathe(tuple(top), [(rm * se(tc)[0] * 1.02, -.02), (.5, .06), (.36, .1), (.24, .09), (.2, -.05)], Snow_, 20)
    for i in range(9): a = math.tau * i / 9; b.lump(tuple(top + adir(a) * .3 + Y * .1), (.11, .09, .11), shade(hexc('#8d97a0'), .2 * (H(3, i) - .5)), i, 1, .12)
    pole = top + V(.34, 0, .1); b.limb([pole, pole + Y * .7, pole + Y * 1.35], [.035, .03, .024], WD, 8); [b.lathe(tuple(pole + Y * y), [(.03, 0), (.05, .02), (.03, .05)], GOLD, 10) for y in (.35, 1.3)]; b.lump(tuple(pole + Y * 1.42), .05, GOLD, 2, 1, 0)
    g = [[pole + Y * (1.26 - .34 * (j / 3) * (1 - .3 * i / 6)) + V(.62 * i / 6, -.05 * math.sin(i * .8) - .05 * i / 6, .05 * math.sin(i * 1.1)) for j in range(4)] for i in range(7)]; grid(b, g, lambda i, j: Red if j != 1 else hexc('#fbf0dc'), both=True)
    # the pennants, in swags round the dome over the doors
    tp = next(t for t in [math.pi / 2 * i / 200 for i in range(200)] if dome_at(rm, t, 0, h).y > 2.95); m = 7
    for s_ in range(m):
        a0, a1 = math.tau * s_ / m + .22, math.tau * (s_ + 1) / m + .22; pts = [dome_at(rm, tp - .1 * math.sin(math.pi * q / 8) / 1.0, a0 + (a1 - a0) * q / 8, h + .09) for q in range(9)]; pennants(b, pts, 9); p = pts[0]; b.limb([p - V(p.x, 0, p.z).normalized() * .14, p + V(p.x, 0, p.z).normalized() * .05 + Y * .03], [.02, .024], WD, 6)
    for a in wins: window(b, rm, a)
    mouth(b, rm)
    # drifts: a bank of snow swept up against the foot
    M = 60; prev = None
    for i in range(M + 1):
        a = math.tau * i / M; away = min(1, max(0, (abs((a + math.pi) % math.tau - math.pi) * rm - 1.05) / .5)); r0 = rm + h; hh = (.2 + .2 * abs(math.sin(a * 2.5 + seed)) + .1 * math.sin(a * 7)) * away; ww = (.55 + .3 * abs(math.sin(a * 1.5 + 1)) + .12 * math.sin(a * 9)) * away
        q = [adir(a) * (r0 - .05) + Y * hh, adir(a) * (r0 + ww * .3) + Y * hh * .82, adir(a) * (r0 + ww * .7) + Y * hh * .3, adir(a) * (r0 + ww * 1.1 + .02) - Y * .02]
        if prev and away > 0: [b._emit([prev[j], q[j], q[j + 1], prev[j + 1]], [(0, 1, 2, 3)], mix(Snow_, Blue, .06 * j), True) for j in range(3)]
        prev = q

def window(b, rm, a):
    """A pane of ice in a frame of ice blocks, stars of frost on it, snow on its sill."""
    h = Sh / 2; y0, y1 = 1.2, 2.25; ym = (y0 + y1) / 2; hh = (y1 - y0) / 2; W = .425; c = adir(a) * radius_at(rm, ym, h); n = adir(a); u = atan_(a)
    tilt = (adir(a) * radius_at(rm, y1, h) + Y * y1 - adir(a) * radius_at(rm, y0, h) - Y * y0).normalized(); n = u.cross(tilt); n = n if n.dot(adir(a)) > 0 else -n; C = c + Y * ym
    f = lambda x, y: C + u * x + tilt * y
    b._emit([f(x, y) + n * .02 for x, y in ((-W, -hh), (W, -hh), (W, hh), (-W, hh))], [(0, 1, 2, 3)], hexc('#ffe2a0'), False)
    K = 14
    for i in range(K):
        t = (i + .5) / K * 4; s_, q = int(t), (t % 1) * 2 - 1; x, y = ((q * W, -hh), (W, q * hh), (-q * W, hh), (-W, -q * hh))[s_]; L_ = (W if s_ % 2 == 0 else hh) * 2 / (K / 4) * .5
        w, v = (u, tilt) if s_ % 2 == 0 else (tilt, u); pillow(b, f(x, y) - w * L_ * .95 - v * .085 , w, v, n, L_ * 1.9, .17, .1 + .03 * H(i, 3), shade(mix(IceC, IceD, .25 * H(i, 4)), 0), i)
    for x in (-W / 3, W / 3): b.sweep([f(x, -hh) + n * .03, f(x, hh) + n * .03], [.016] * 2, [.02] * 2, light(IceC, .3), 4)
    b.sweep([f(-W, .02) + n * .03, f(W, .02) + n * .03], [.016] * 2, [.02] * 2, light(IceC, .3), 4); flake(b, f(0, .02) + n * .05, u, n, .2, Snow_)
    b.lump(tuple(f(0, -hh - .06) + n * .12), (.52, .08, .13), Snow_, 5, 2, .06)

def mouth(b, rm):
    h = Sh / 2; s1 = rm + h + TunL; d = adir(0); x_ = atan_(0); at = lambda x, y, s: x_ * x + d * s + Y * y; nt = 14
    for j in range(nt):
        ta, tb = math.pi * j / nt, math.pi * (j + 1) / nt; (xa, ya), (xb, yb) = arch(ta, TunW + TunT, TunH + TunT), arch(tb, TunW + TunT, TunH + TunT)
        sa, sb = (math.sqrt(max(0, radius_at(rm, y) ** 2 - x * x)) for x, y in ((xa, ya), (xb, yb)))
        def P(u, v): x, y, s0 = xa + (xb - xa) * u, ya + (yb - ya) * u, sa + (sb - sa) * u; return at(x, y, s0 + (s1 - .3 - s0) * v), ((x_ * x + Y * y).normalized() if y > .05 else x_ * math.copysign(1, x))
        for k in range(3): block(b, P, 0, 1, k / 3, (k + 1) / 3, j * 17 + k * 5 + 900, 1)
        b._emit([at(xa * .985, ya * .985, sa), at(xb * .985, yb * .985, sb), at(xb * .985, yb * .985, s1), at(xa * .985, ya * .985, s1)], [(0, 1, 2, 3)], Cold, False)
        (ia, ja), (ib, jb) = arch(ta, TunW, TunH), arch(tb, TunW, TunH); b._emit([at(ia, ja, rm - h), at(ib, jb, rm - h), at(ib, jb, s1), at(ia, ja, s1)], [(0, 1, 2, 3)], mix(Core, Blue, .3), True)
    # the arch of ice: eleven stones and a keystone, each a wedge standing proud, clear and milky by turns
    K = 13
    for i in range(K):
        key = i == K // 2; g_ = .012; t0, t1 = math.pi * i / K + g_, math.pi * (i + 1) / K - g_; o = TunT + (.2 if key else .07); z0, z1 = s1 - .3, s1 + (.1 if key else .04 + .02 * (i % 2))
        A = [arch(t, TunW - .01, TunH - .01) for t in (t0, t1)]; B_ = [arch(t, TunW + o, TunH + o) for t in (t0, t1)]; c = light(IceC, .35) if key else mix(IceC, IceD, .3) if i % 2 else light(IceC, .15)
        F0 = [at(*A[0], z1), at(*B_[0], z1), at(*B_[1], z1), at(*A[1], z1)]; F1 = [at(*A[0], z0), at(*B_[0], z0), at(*B_[1], z0), at(*A[1], z0)]; m = sum(F0, V(0, 0, 0)) / 4; I_ = [p + (m - p) * .13 + d * .03 for p in F0]
        b._emit(I_, [(0, 1, 2, 3)], light(c, .2), False)
        for q in range(4): r = (q + 1) % 4; b._emit([F0[q], F0[r], I_[r], I_[q]], [(0, 1, 2, 3)], light(c, .4) if q in (1, 2) else dark(c, .05), False); b._emit([F1[q], F1[r], F0[r], F0[q]], [(0, 1, 2, 3)], dark(c, .08), False)
    flake(b, at(0, TunH + .22, s1 + .145), x_, d, .17, hexc('#ffffff'), .02)
    # snow lying on it, icicles under it, the garland and the antlers over it
    for i in range(7): t = math.pi * (.24 + .52 * i / 6); x, y = arch(t, TunW + TunT + .07, TunH + TunT + .07); b.lump(tuple(at(x, y + .02, s1 - .12)), (.2, .07, .22), Snow_, i, 1, .08)
    for i in range(11):
        t = math.pi * (.2 + .6 * i / 10); x, y = arch(t, TunW, TunH); L_ = .1 + .2 * H(i, 8)
        if abs(i - 5) > 0: b.limb([tuple(at(x, y + .03, s1 - .02)), tuple(at(x, y - L_ * .5, s1 - .02)), tuple(at(x, y - L_, s1 - .02))], [.032, .018, .003], light(IceC, .3), 5)
    fir(b, [at(*arch(math.pi * (.06 + .88 * i / 20), TunW + TunT + .16, TunH + TunT + .14), s1 - .06) for i in range(21)], 120, 4, .1)
    antlers(b, at(0, TunH + TunT + .2, s1 - .05), x_, d, .95)
    # the rod, the curtain drawn aside, its tie
    b.limb([at(-TunW * .93, TunH * .87, s1 - .22), at(TunW * .93, TunH * .87, s1 - .22)], [.028, .028], WD, 7)
    curtain(b, -TunW * .97, -.12, TunH * .87, .14, 0, lambda x, y, z: at(x, y, s1 - .22 + z), hexc('#c4553a'), hexc('#f2e5c4')); b.sweep([at(-TunW * .98, 1.0, s1 - .16), at(-.5, .97, s1 - .13), at(-.36, 1.02, s1 - .2)], [.03] * 3, [.02] * 3, GOLD, 5)
    # what stands by it
    for s_ in (-1, 1): snow_lantern(b, tuple(at(s_ * (TunW + TunT + .5), 0, s1 + .1)))
    b.stack.append(b.xf); up = (Y * 1 - x_ * -.0 + V(0, 0, .12)).normalized()
    for k in range(2): snowshoe(b, at(TunW + TunT + .16, .28, s1 - .75 - .34 * k) , d, (Y - x_ * .22).normalized(), 1.05)
    b.pop()
    sp = at(-(TunW + TunT + .3), 0, s1 - .8); b.limb([sp + V(-.1, .2, 0), sp + V(.12, 1.25, 0)], [.022, .02], WD, 7); b.limb([sp + V(.12, 1.25, -.09), sp + V(.12, 1.25, .09)], [.022, .022], WD, 6); g = [[sp + V(-.1 - .035 * j + .02 * abs(i - 2), .27 - .12 * j, -.13 + .065 * i) for i in range(5)] for j in range(4)]; grid(b, g, lambda j, i: hexc('#7d8790'), both=True)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('IglooLook', (40, 40, 20), (.72, .8, .9), 'SnowGround')
    b = FB(); igloo(b); b.build('igloo', 0); print('igloo', sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'igloo': ((0, 0, 1.8), (-6.5, 12.5, 4.2), 40), 'mouth': ((0, 6, 1.6), (-2.2, 11.2, 2.2), 40)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
