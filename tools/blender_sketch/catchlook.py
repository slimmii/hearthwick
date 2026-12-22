# The fish one catches and the fish of the shoals made to look made (a gill cover, lips, a gilt eye, pleated fins with spines,
# spots with a pale ring), and the giant clam the Crystal of the Sea lies in (thick folded shells with frills along their
# ribs, barnacles and a starfish on them, a ruffled mantle with eye spots). Game metres, y up, a fish one metre long, its
# nose at z -0.5. Ported to Fishing/FishMeshes.cs and Diving/SeaCrystalMeshes.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/catchlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: fish, clam)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'marketlook.py').read().rsplit('if bpy.app.background:', 1)[0])

# ------------------------------------------------------------------ fish
BODY = [(0.00, .13, .2), (.04, .36, .5), (.10, .62, .78), (.18, .82, .95), (.27, .95, 1.0), (.40, 1.0, .95), (.55, .9, .78), (.70, .68, .56), (.84, .43, .36), (.94, .27, .2), (1.0, .23, .13)]
def body_at(t):
    for a, b_ in zip(BODY, BODY[1:]):
        if t <= b_[0]: f = (t - a[0]) / (b_[0] - a[0]); f = f * f * (3 - 2 * f) * .35 + f * .65; return a[1] + (b_[1] - a[1]) * f, a[2] + (b_[2] - a[2]) * f
    return BODY[-1][1:]
def fin(b, foot, tip, col, edge, web=.72):
    """A fin of rays: from foot[i] to tip[i], the skin between them drawn back, pleated, its rays darker, its edge of another colour."""
    n = len(foot); f = [Vector(p) for p in foot]; t = [Vector(p) for p in tip]
    for i in range(n - 1):
        fm = (f[i] + f[i + 1]) / 2; tm = (t[i] + t[i + 1]) / 2; w = fm + (tm - fm) * web
        for p0, q0 in ((f[i], t[i]), (f[i + 1], t[i + 1])):
            m = p0 + (q0 - p0) * .62; wm = fm + (w - fm) * .66; b.tri(p0, m, fm, dark(col, .1), col, col); b.tri(fm, m, wm, col); b.tri(m, q0, w, edge, dark(edge, .05), edge); b.tri(m, w, wm, edge, edge, col)
def fish(b, deep=.3, wide=.12, fork=.3, sail=.35, whisk=False, back='#5a7040', side='#a8b85a', belly='#f1eecf', fins='#e0553a', mark='#2f3a2a', marks=None):
    back, side, belly, fins, mark = map(hexc, (back, side, belly, fins, mark)); LEN = .78; N, M = 20, 14
    hd = lambda t: deep * .5 * body_at(t)[0]; hw = lambda t: wide * .65 * body_at(t)[1]; Zt = lambda t: -.5 + LEN * t
    def P(t, a): c, s = math.cos(a), math.sin(a); return V(hw(t) * c * (1 - .25 * max(0, s) ** 3), hd(t) * s, Zt(t))
    ts = [0, .03, .07, .12, .17, .215] + [.215 + (1 - .215) * i / (N - 5) for i in range(1, N - 4)]
    def col(i, j):
        t = (ts[i] + ts[i + 1]) / 2; a = math.tau * (j + .5) / M; up = math.sin(a)
        c = mix(side, back, max(0, min(1, (up - .15) / .6))) if up > -.1 else mix(side, belly, max(0, min(1, (-up - .05) / .55)))
        if t < .215: return mix(c, back, .12 if up > 0 else 0)
        c = shade(c, .07 if (i + j) % 2 else -.05)
        if marks == 'bars' and up > -.45 and t < .92 and (t * 6.2) % 1 < .42: c = mix(c, mark, .8)
        if marks == 'line' and .0 < up < .45 and t < .97: c = mix(c, mark, .7)
        return c
    g = [[P(t, math.tau * j / M) for j in range(M)] for t in ts]; grid(b, g, col, True); b._emit(g[0], [tuple(range(M))], dark(belly, .5), False); b._emit(g[-1], [tuple(range(M))], side, False)
    for s in (-1, 1):
        # the gill cover: a plate that stands off behind the cheek, the red under its edge
        E = [V(s * (hw(.2 + .045 * math.cos(a * 1.25)) * math.cos(a) + .006), hd(.2) * math.sin(a) * .98, Zt(.205 + .035 * math.cos(a * 1.25))) for a in [(-1.0 + 1.95 * i / 7) for i in range(8)]]
        b.sweep(E, [.004] + [.0085] * 6 + [.004], [.011] * 8, mix(side, back, .35), 5); b.sweep([p + V(-s * .004, 0, .009) for p in E], [.003] * 8, [.006] * 8, hexc('#b8413a'), 4)
        # the cheek, the eye in a gilt ring
        t = .115; e = V(s * hw(t) * .9, hd(t) * .36, Zt(t)); r = max(.026, min(.034, deep * .11))
        b.lump(tuple(e), (r * .5, r * 1.18, r * 1.18), mix(back, side, .3), 1, 1, 0); b.lump(tuple(e + V(s * r * .22, 0, 0)), (r * .5, r, r), hexc('#f0c860'), 2, 1, 0); b.lump(tuple(e + V(s * r * .45, 0, -r * .05)), (r * .42, r * .66, r * .66), hexc('#1c1a20'), 3, 1, 0); b.lump(tuple(e + V(s * r * .8, r * .3, -r * .25)), r * .18, WHITE, 4, 0, 0)
        # the breast fin, the belly fin
        a0 = V(s * hw(.26) * .97, -hd(.26) * .34, Zt(.255)); fin(b, [a0 + V(0, -.005 * i, .006 * i) for i in range(6)], [a0 + V(s * (.045 + .012 * math.sin(i)), .028 - .026 * i, .15 - .014 * i) for i in range(6)], fins, light(fins, .22))
        a1 = V(s * hw(.45) * .45, -hd(.45) * .9, Zt(.44)); fin(b, [a1 + V(0, 0, .011 * i) for i in range(4)], [a1 + V(s * .022, -.075 + .012 * i, .06 + .022 * i) for i in range(4)], fins, light(fins, .22))
    # lips: a ring round a mouth a little open, the lower jaw set forward
    for sy, zz in ((1, -.006), (-1, -.014)): b.sweep([V(math.cos(a) * hw(0) * 1.05, sy * math.sin(a) * hd(0) * .95 - .004, -.5 + zz + .018 * abs(math.cos(a))) for a in [math.pi * i / 6 for i in range(7)]], [.007] * 7, [.008] * 7, mix(belly, fins, .3) if sy < 0 else mix(side, back, .4), 5)
    # the back fin: spines in front, soft behind; the one before the tail below
    n = 10; F_, T_ = [], []
    for i in range(n): t = .3 + .44 * i / (n - 1); h = sail * deep * (math.sin(math.pi * (.2 + .72 * i / (n - 1))) ** .8) + .012; F_.append(V(0, hd(t) - .008, Zt(t))); T_.append(V(.004 * (-1) ** i, hd(t) + h, Zt(t) + .035 + .05 * i / n))
    fin(b, F_, T_, fins, mix(light(fins, .22), back, .25), .8)
    F_ = [V(0, -hd(.68 + .035 * i) + .006, Zt(.68 + .035 * i)) for i in range(5)]; fin(b, F_, [p + V(0, -.075 + .012 * i, .045 + .012 * i) for i, p in enumerate(F_)], fins, light(fins, .22))
    # the tail
    n = 13; zr = Zt(1) - .015; h = max(deep * .52, .115); F_, T_ = [], []
    for i in range(n): u = -1 + 2 * i / (n - 1); F_.append(V(0, u * hd(1) * .95, zr + .012 * abs(u))); T_.append(V(.007 * math.sin(i * 2.1), h * math.copysign(abs(u) ** .85, u), .5 - fork * .17 * (1 - abs(u) ** 1.3) - (1 - fork) * .05 * u * u))
    fin(b, F_, T_, fins, mix(light(fins, .2), back, .3), .9)
    if marks == 'spots':
        for s in (-1, 1):
            for k in range(15):
                t = .28 + .62 * ((k * .382) % 1); a = -.15 + 1.35 * H(k, 7); p = P(t, a if s > 0 else math.pi - a); n_ = V(s * math.cos(a) / max(.02, hw(t)), math.sin(a) / max(.02, hd(t)), 0).normalized(); u = Z; v = n_.cross(u); r = (.013 + .008 * H(k, 9)); c = p + n_ * .003
                R_ = [c + (u * math.cos(q) + v * math.sin(q)) * r for q in [math.tau * i / 6 for i in range(6)]]; [b.tri(c + n_ * .002, R_[i], R_[(i + 1) % 6], mark, mix(mark, light(side, .4), .55), mix(mark, light(side, .4), .55)) for i in range(6)]
    if whisk:
        for s in (-1, 1):
            b.sweep([V(s * .02, -hd(0) * .3, -.49), V(s * .075, -.03, -.5), V(s * .12, -.075, -.46), V(s * .14, -.085, -.4)], [.007, .006, .004, .002], [.007, .006, .004, .002], mix(back, fins, .3), 5); b.sweep([V(s * .012, -hd(0) * .9, -.485), V(s * .025, -hd(.1) - .02, -.49), V(s * .035, -hd(.1) - .055, -.455)], [.005, .004, .002], [.005, .004, .002], mix(back, fins, .3), 5)
KINDS = [dict(), dict(deep=.4, wide=.16, fork=.65, sail=.45, back='#e8702a', side='#f59a3c', belly='#fbd6a0', fins='#f7b267'), dict(deep=.34, wide=.15, fork=.35, whisk=True, back='#7a6a3a', side='#c9a94e', belly='#f0e2b0', fins='#b0703a'),
    dict(deep=.24, wide=.12, fork=.25, back='#7a5a34', side='#c79a52', belly='#f3e6c2', fins='#d98a4a', mark='#a3342a', marks='spots'), dict(deep=.24, wide=.11, fork=.5, sail=.95, back='#5b6478', side='#a9b0c4', belly='#eef0f4', fins='#8a5a9a', mark='#3d4458', marks='line'),
    dict(deep=.15, wide=.1, fork=.45, sail=.3, back='#4e6240', side='#8fa068', belly='#e9e8cc', fins='#b9884a', mark='#dfe6b8', marks='spots'), dict(deep=.2, wide=.16, fork=.1, sail=.2, whisk=True, back='#3f4248', side='#6a6d72', belly='#d9d6cc', fins='#55585e'),
    dict(deep=.2, wide=.11, fork=.85, sail=.3, back='#1f6a72', side='#b8d8d0', belly='#f6faf6', fins='#5a8088', mark='#17383c', marks='bars'), dict(deep=.42, wide=.13, fork=.7, sail=.45, back='#f2a93a', side='#f8c95a', belly='#fde9a8', fins='#f08a3a', mark='#fff4d0', marks='bars')]
KINDS[0]['marks'] = 'bars'
def fishes(b):
    for k, q in enumerate(KINDS): b.stack.append(b.xf @ Matrix.Translation(((k % 3 - 1) * 1.15, 1.45 - (k // 3) * .56, 0)) @ Matrix.Rotation(math.pi / 2 - .3, 4, 'Y')); fish(b, **q); b.pop()

# ------------------------------------------------------------------ the clam
Shell = hexc('#cbb79e'); ShellDark = hexc('#8d7564'); Nacre = hexc('#f8eaee'); NacreDeep = hexc('#c9b4dc'); Mantle = hexc('#7650c4'); MantleTip = hexc('#38c0cc'); Spot = hexc('#7ff2e0')
R, DEEP, FAN, FOLDS = .72, .27, 1.5, 4.5
def valve(u, v, inner):
    """A point of the lower shell: u across the fan (-1..1), v from the hinge (0) to the lip (1); five deep folds that run out in a zigzag lip."""
    a = u * FAN; f = math.cos(u * FOLDS * math.pi); fold = math.copysign(abs(f) ** .75, f); rad = R * v * (1 - .16 * u * u) * (1 + .075 * fold * v * v)
    y = -DEEP * math.sin(math.pi * v ** .72) * (1 - .35 * u * u) + fold * .075 * v ** 1.6; th = .055 * (1 - .25 * v)
    return V(math.sin(a) * rad * 1.12 + u * .3 * max(0, 1 - v) ** 1.5, y + (th if inner else 0), -math.cos(a) * rad + .05 * (1 - v) ** 2 * (1 - u * u))
def shell(b, seed, dress=True):
    U, W = 45, 9; crest = lambda u: .5 + .5 * math.cos(u * FOLDS * math.pi)
    for inner in (False, True):
        g = [[valve(-1 + 2 * i / U, (j / W) ** .85, inner) for i in range(U + 1)] for j in range(W + 1)]
        def col(j, i): u = -1 + 2 * (i + .5) / U; c = mix(NacreDeep, Nacre, (j / W) * .8 + .3 * crest(u)) if inner else mix(ShellDark, Shell, .15 + .85 * crest(u)); return shade(c, 0 if inner else (.08 if j % 2 else -.06) + .05 * H(seed + j, i))
        grid(b, g, col)
    g = [[valve(-1 + 2 * i / U, 1, k) + V(0, 0, 0) for i in range(U + 1)] for k in (False, True)]; grid(b, g, lambda j, i: light(Nacre, .2))
    if not dress: return
    # frills: rows of raised scales along each rib
    Q = (-1, -.6, -.2, .2, .6, 1)
    for k in range(5):
        u0 = (k - 2) * 2 / FOLDS
        for j in range(6):
            v = .4 + .108 * j; c = valve(u0, v, False); du = (valve(u0 + .02, v, False) - valve(u0 - .02, v, False)).normalized(); dv = (valve(u0, v + .02, False) - valve(u0, v - .02, False)).normalized(); n = du.cross(dv); n = n if n.y < 0 else -n; w = .018 + .05 * v
            A = [c + du * w * q + n * (.004 - .012 * q * q) - dv * .0 for q in Q]; T = [c + du * w * 1.12 * q + n * (.036 + .01 * math.cos(q * 9)) * (.5 + .7 * v) + dv * (.045 - .02 * q * q) for q in Q]
            grid(b, [A, T], shade(light(Shell, .22), .06 * (j % 2)))
def mantle(b, seed):
    n = 63; f = lambda i, v, up: valve((-1 + 2 * i / n) * .95, v, True) + V(0, up, 0); ruf = lambda i: .5 + .5 * math.sin(i * 1.05)
    rows = [[f(i, .55, .012) for i in range(n + 1)], [f(i, .7, .05 + .01 * ruf(i)) for i in range(n + 1)], [f(i, .84, .062 + .02 * ruf(i)) for i in range(n + 1)], [f(i, .95 + .03 * ruf(i), .05 + .035 * ruf(i + 2)) for i in range(n + 1)], [f(i, .985 + .05 * ruf(i), .02 + .03 * ruf(i + 2)) for i in range(n + 1)]]
    cs = [dark(Mantle, .25), Mantle, light(Mantle, .1), MantleTip]
    Band = hexc('#3b7fd0'); grid(b, rows, lambda j, i: shade(mix(cs[j], Band, .55) if i % 5 in (1, 2) and j < 3 else cs[j], .06 if i % 2 else -.04))
    for i in range(2, n, 3): c = (rows[1][i] + rows[2][i]) / 2 + V(0, .012, 0); b.lump(tuple(c), (.012, .006, .012), Spot, i, 0, 0); c = rows[3][i] + V(0, .006, 0); b.lump(tuple(c), (.009, .006, .009), light(MantleTip, .4), i, 0, 0)
def pearl(b, c, r): b.sphere(c, r, hexc('#fff3ea'), 8, 12)
def clam(b, gape=1.15):
    b.stack.append(b.xf @ Matrix.Translation((0, .25, .3)))
    shell(b, 871); mantle(b, 1)
    b.lump((0, -.16, -.3), (.2, .055, .15), light(Mantle, .2), 873, 1, .06); [b.lump((math.sin(a) * .17, -.135 + .01 * (k % 2), -.3 - math.cos(a) * .125), (.045, .03, .045), light(Mantle, .28 + .06 * (k % 2)), k, 1, .05) for k, a in enumerate([math.tau * i / 11 for i in range(11)])]
    for x, z, r in ((.27, -.36, .034), (.32, -.29, .022), (-.29, -.33, .028)): pearl(b, (x, valve(math.atan2(x / 1.12, -z) / FAN, math.hypot(x, z) / R, True).y + r * .8, z), r)
    b.stack.append(b.xf @ Matrix.Rotation(gape, 4, 'X') @ Matrix.Scale(-1, 4, (0, 1, 0))); shell(b, 881); mantle(b, 2)
    # what has settled on her: barnacles, a starfish, a tuft of coral and weed
    def on(u, v): c = valve(u, v, False); du = (valve(u + .02, v, False) - valve(u - .02, v, False)).normalized(); dv = (valve(u, v + .02, False) - valve(u, v - .02, False)).normalized(); n = du.cross(dv); return c, du, dv, (n if n.y < 0 else -n)
    b.pop()
    b.limb([(-.2, 0, .01), (-.08, .015, .045), (.08, .015, .045), (.2, 0, .01)], [.03, .055, .055, .03], ShellDark, 7, 883, ShellDark, ShellDark)
    b.pop()

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('CatchLook', (12, 12, 8), {'fish': (.2, .42, .5)}.get(VIEW, (.72, .64, .46)), 'Ground' + VIEW)
    b = FB(); {'fish': fishes, 'clam': clam}[VIEW](b); b.build(VIEW, 0); print(VIEW, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'fish': ((0, 0, .9), (0, 6, 1.6), 62), 'clam': ((0, 0, .38), (1.0, 2.6, 1.5), 50)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
