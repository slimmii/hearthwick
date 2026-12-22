# What stands in a garden, on a green and in a yard, made to look made (game metres, y up, fronts at -z). Garden: a skep of
# coiled straw on its stump, a scarecrow in a patched coat, an arch of lattice under roses, a pond with a frog on a lily,
# a flower bed in a wattle edging. Yard: a painted hen house, a tent of striped cloth, a signpost, a campfire under a
# kettle, a shrine, a notice board. Ports to Scripts/Building/PropMeshes.Garden.cs and PropMeshes.Village.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/yardlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: garden, yard, farm)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'cablelook.py').read().rsplit('if bpy.app.background:', 1)[0])
blossom = flower      # (the house's: a flower of five petals looking along ax)
exec(open(S + 'proplook.py').read().rsplit('if bpy.app.background:', 1)[0])
LC = [hexc('#4f9440'), hexc('#6cb04e'), hexc('#3c7c3c'), hexc('#86bf58')]; ROSE = [hexc('#f3a0b4'), hexc('#fbe9e2'), hexc('#e0546a')]; SOIL = hexc('#6e4c33')

def rope(b, pts, r, col, seg=5): pts = [Vector(p) for p in pts]; b.sweep(pts, [r] * len(pts), [r] * len(pts), col, seg)
def leaves_at(b, p, r, n, seed, size=0.09):
    b.lump(tuple(p), (r * .8, r * .7, r * .8), dark(LEAFD, .15), seed, 0, .2)
    for i in range(n):
        a = i * 2.4 + seed; el = 1.35 - 2.0 * i / n; d = (D(a) * math.cos(el) + Y * math.sin(el)).normalized(); leaf(b, Vector(p) + d * r * .85, (D(a) - Y * .5).normalized(), d, size * (.8 + .5 * H(seed, i)), LC[int(H(seed + 1, i) * 4) % 4])
def rose_at(b, p, d, r, col, seed): blossom(b, p, d, r, dark(col, .1), seed); blossom(b, Vector(p) + d * r * .25, d, r * .66, col, seed + 1); blossom(b, Vector(p) + d * r * .45, d, r * .38, light(col, .15), seed + 2)

def beehive(b):
    b.lathe((0, 0, 0), [(0.36, 0), (0.3, 0.07), (0.28, 0.24), (0, 0.24)], hexc('#6b4a34'), 14)
    b.lathe((0, 0, 0), [(0, .24), (.4, .24), (.42, .255), (.42, .275), (.4, .29), (0, .29)], WL, 18)
    prof = lambda t: (0.33 * math.sqrt(max(0, 1 - (t * 0.99) ** 2.4)), 0.31 + 0.64 * t)
    turns, per = 9, 16; pts = []
    for i in range(turns * per + 1):
        t = i / (turns * per); r, y = prof(t); pts.append(D(math.tau * i / per) * r + Y * y)
    b.sweep(pts, [0.043] * len(pts), [0.04] * len(pts), STRAW, 6)
    for k in range(9):       # the bramble binding the coils together
        a = math.tau * k / 9; b.sweep([D(a + .25 * t) * (prof(t)[0] + .036) + Y * prof(t)[1] for t in (0, .2, .4, .6, .8, .95)], [.007] * 6, [.007] * 6, hexc('#8a5a3a'), 4)
    b.sphere((0, .97, 0), .05, dark(STRAW, .1), 6, 8)
    pts = [V(.1 * math.cos(math.pi * i / 6), .3 + .11 * math.sin(math.pi * i / 6), -.36) for i in range(7)]; b._emit(pts + [V(-.1, .3, -.36)], [tuple(range(7))], hexc('#2a1d18'), False); b.sweep(pts, [.02] * 7, [.02] * 7, dark(STRAW, .15), 6)
def scarecrow(b, coat=hexc('#5678a8')):
    b.sweep([V(0, 0, .02), V(.02, .7, 0), V(0, 1.35, 0)], [.05, .045, .04], [.05, .045, .04], WK, 7); b.sweep([V(-.68, 1.1, 0), V(0, 1.14, 0), V(.68, 1.13, 0)], [.036, .042, .036], [.036, .042, .036], WK, 6)
    ring = lambda y, w, d, k=0: [V(math.cos(math.tau * j / 14) * w * (1 + k * (.5 if j % 2 else -.5)), y + (k * .12 if j % 2 else 0), math.sin(math.tau * j / 14) * d * (1 + k * (.5 if j % 2 else -.5))) for j in range(14)]
    grid(b, [ring(.6, .31, .23, .16), ring(.76, .27, .19, .06), ring(.86, .22, .155), ring(1.0, .24, .16), ring(1.14, .2, .13), ring(1.22, .09, .08)], coat, True); rope(b, [D(math.tau * i / 14) * V(1, 1, .72).x * .235 * 1 + V(0, .85, 0) for i in range(15)], .018, hexc('#b08a5a'))
    for s in (-1, 1):
        b.sweep([V(s * .14, 1.13, 0), V(s * .34, 1.12, 0), V(s * .56, 1.09, 0)], [.085, .08, .1], [.1, .095, .12], coat, 9)
        for k in range(9): a = k * 2.4; b.blade((s * .53, 1.09, 0), (s * (.72 + .08 * H(3, k)), 1.09 + .09 * math.sin(a), .09 * math.cos(a)), .014, STRAW)
    for k in range(16): a = math.tau * k / 16; b.blade(tuple(D(a) * V(.2, 0, .15).x + Y * .64), tuple(D(a) * (.26 + .06 * H(4, k)) + Y * (.42 + .08 * H(5, k))), .016, STRAW)
    b.lump((0, 1.42, 0), (.205, .225, .2), hexc('#e8d7ab'), 3, 2, .035); b.lathe((0, 0, 0), [(.13, 1.2), (.09, 1.235), (.13, 1.27)], hexc('#b08a5a'), 10)
    for s in (-1, 1): rosette(b, (s * .08, 1.46, -.19), (1, 0, 0), V(s * .25, .1, -1).normalized(), .035, hexc('#3a3236'), hexc('#f7f1e6'), 5)
    b.sweep([V(-.1, 1.36, -.178), V(-.05, 1.325, -.195), V(.05, 1.325, -.195), V(.1, 1.36, -.178)], [.006] * 4, [.006] * 4, hexc('#3a3236'), 4); b.sweep([V(0, 1.42, -.19), V(0, 1.405, -.27), V(0, 1.385, -.33)], [.034, .024, .004], [.034, .024, .004], hexc('#f08a2a'), 7)
    g = []
    for r, y in ((.45, 1.52), (.4, 1.565), (.2, 1.585), (.185, 1.68), (.13, 1.79), (.05, 1.85), (0, 1.86)): g.append([D(math.tau * j / 16) * (r * (1 + (.1 * H(6, j) if r > .3 else 0))) + Y * (y - (.07 * abs(math.cos(math.tau * j / 16)) if r > .3 else 0)) + V(.03 * (y - 1.5) * 4, 0, 0) for j in range(16)])
    grid(b, g, lambda i, j: shade(hexc('#d8ae55'), .05 * (j % 2)), True, True); b.lathe((0, 0, 0), [(.207, 1.59), (.2, 1.65)], hexc('#b5503c'), 14); rosette(b, (.09, 1.63, -.19), (1, 0, 0), V(.4, .1, -1).normalized(), .06, WHITE)
    c = V(.45, 1.24, 0); b.sweep([c + V(-.0, -.03, .17), c + V(0, 0, .06), c + V(0, .03, -.03), c + V(0, .09, -.085)], [.02, .05, .058, .035], [.008, .045, .055, .035], hexc('#33303c'), 8); b.sphere(tuple(c + V(0, .12, -.1)), .043, hexc('#33303c'), 7, 9); b.sweep([c + V(0, .12, -.135), c + V(0, .105, -.2)], [.018, .003], [.016, .003], GOLD, 5)
def rose_arch(b):
    W, TOP = .62, 1.55
    A = lambda t: V(math.cos(math.pi * t) * W, TOP + math.sin(math.pi * t) * W, 0)
    for z in (-.15, .15):
        for s in (-1, 1): b.round_box((s * W, TOP / 2, z), (.075, TOP, .06), .02, WHITE, 1); b.lathe((s * W, 0, z), [(.075, 0), (.07, .06), (.05, .09)], light(STONE, .1), 8)
        b.sweep([A(i / 14) + V(0, 0, z) for i in range(15)], [.032] * 15, [.03] * 15, WHITE, 6)
    for s in (-1, 1):
        for k in range(5): y = .2 + k * .27; b.sweep([V(s * W, y, -.15), V(s * W, y + .27, .15)], [.012] * 2, [.016] * 2, dark(WHITE, .06), 4); b.sweep([V(s * W, y + .27, -.15), V(s * W, y, .15)], [.012] * 2, [.016] * 2, dark(WHITE, .03), 4)
    for k in range(1, 9): p = A(k / 9); b.sweep([p + V(0, 0, -.2), p + V(0, 0, .2)], [.016] * 2, [.02] * 2, dark(WHITE, .04), 4)
    for s in (-1, 1):       # two old stems wound up the posts and over
        pts = [V(s * W + .07 * math.sin(i * 1.3), i * .16, .14 * math.cos(i * 1.3)) for i in range(11)]; b.sweep(pts, [.034 - .002 * i for i in range(11)], [.034 - .002 * i for i in range(11)], hexc('#8a5a3a'), 6)
    n = 0
    for k in range(30):
        t = k / 29; 
        if t < .27: p = V(W, .3 + t / .27 * 1.2, 0)
        elif t > .73: p = V(-W, .3 + (1 - t) / .27 * 1.2, 0)
        else: p = A((t - .27) / .46)
        p = p + V((H(7, k) - .5) * .1, (H(8, k) - .5) * .06, (H(9, k) - .5) * .2); r = .12 + .07 * H(10, k) + (.04 if .27 < t < .73 else 0); leaves_at(b, p, r, 16, k, .1)
        for q in range(2 + k % 2): a = q * 2.1 + k; d = (D(a) * V(1, 0, 1).x + Y * .25 + V(0, 0, -.6 if q == 0 else 0)).normalized(); rose_at(b, p + d * r * 1.02, d, .052 + .02 * H(11, k + q), ROSE[(k + q) % 3], k)
def frog(b, p, s, yaw=0.0):
    g = hexc('#7cb342'); p = Vector(p); F = lambda x, y, z: p + (Matrix.Rotation(yaw, 3, 'Y') @ V(x, y, z)) * s
    b.sweep([F(0, .1, .3), F(0, .22, .1), F(0, .3, -.15), F(0, .28, -.36)], [.1 * s, .24 * s, .23 * s, .1 * s], [.06 * s, .16 * s, .15 * s, .08 * s], g, 9)
    for q in (-1, 1): b.sphere(tuple(F(q * .13, .45, -.2)), .075 * s, light(g, .1), 6, 8); b.sphere(tuple(F(q * .15, .46, -.255)), .042 * s, hexc('#1f1a1e'), 5, 6); b.sweep([F(q * .16, .16, .2), F(q * .36, .22, .0), F(q * .3, .04, .1), F(q * .42, .02, -.12)], [.09 * s, .075 * s, .05 * s, .06 * s], [.08 * s, .07 * s, .04 * s, .015 * s], dark(g, .06), 6); b.sweep([F(q * .14, .24, -.16), F(q * .22, .1, -.24), F(q * .24, .02, -.36)], [.05 * s, .035 * s, .05 * s], [.05 * s, .035 * s, .012 * s], g, 5)
def pond(b):
    E = lambda a, r=1.0: V(math.cos(a) * 1.06 * r, 0, math.sin(a) * .92 * r)
    b._emit([E(math.tau * j / 28) + Y * .06 for j in range(28)], [tuple(range(28))], hexc('#4fb3c4'), False); b._emit([E(math.tau * j / 24, .68) + Y * .064 for j in range(24)], [tuple(range(24))], hexc('#3f9fb6'), False)
    for i in range(17): a = math.tau * i / 17 + .1 * H(1, i); p = E(a, 1.09 + .05 * H(2, i)); b.lump((p.x, .05, p.z), (.13 + .09 * H(3, i), .09 + .08 * H(4, i), .13 + .07 * H(5, i)), mix(Greys[i % 5], MossD, .35 if H(6, i) < .35 else 0), i, 1, .2, box=.35)
    for x, z, r, k in ((-.35, -.2, .2, 0), (.3, .22, .16, 1), (.5, -.3, .14, 2), (-.1, .42, .12, 3)):
        n = 12; pts = [V(x, .074, z)] + [V(x + math.cos(.3 + 5.7 * j / n + k) * r, .072 + .012 * (j % 2), z + math.sin(.3 + 5.7 * j / n + k) * r) for j in range(n + 1)]
        for j in range(1, n + 1): b._emit([pts[0], pts[j], pts[j + 1]], [(0, 1, 2)], shade(hexc('#5aa844'), .08 * (j % 2)), False)
    for ring_, (n, r, el) in enumerate(((8, .13, .35), (7, .1, .8), (5, .06, 1.2))):
        for j in range(n): d = D(math.tau * j / n + ring_ * .4); b.blade((-.35, .085, -.2), tuple(V(-.35, .085, -.2) + (d * math.cos(el) + Y * math.sin(el)) * r), .035, light(hexc('#f08fb0'), .1 * ring_), .1)
    b.sphere((-.35, .12, -.2), .025, GOLD, 5, 7); frog(b, (.31, .08, .2), .3, .5)
    for i in range(9):
        p = V(.78 + .3 * (H(12, i) - .5), .03, -.62 + .3 * (H(13, i) - .5)); h = .5 + .35 * H(14, i); b.blade(tuple(p), tuple(p + V(.12 * (H(15, i) - .5), h, .12 * (H(16, i) - .5))), .022, LC[i % 4], .1)
        if i % 3 == 0: b.sweep([p, p + Y * (h + .1)], [.009] * 2, [.009] * 2, LEAFD, 4); b.sweep([p + Y * (h - .05), p + Y * (h - .02), p + Y * (h + .09), p + Y * (h + .12)], [.012, .03, .03, .01], [.012, .03, .03, .01], hexc('#7a4a2e'), 7)
def flowerbed(b):
    b.lump((0, .06, 0), (.56, .12, .56), SOIL, 4, 2, .06, box=.8); n = 5
    for sd in range(4):
        rot = Matrix.Rotation(sd * math.pi / 2, 3, 'Y')
        for k in range(n): x = -.57 + 1.14 * k / n; q = rot @ V(x, 0, -.57); b.sweep([q, q + Y * (.2 + .03 * H(sd, k))], [.024, .02], [.024, .02], WD, 6)
        for r in range(4): b.sweep([rot @ V(-.57 + 1.14 * i / 10, .035 + .042 * r, -.57 + (.026 * (1 if (i // 1 + 2 * r) % 4 in (0, 1) else -1))) for i in range(11)], [.022] * 11, [.02] * 11, shade(hexc('#a8794c'), .12 * (H(sd, 9 + r) - .5)), 5)
    cols = (WHITE, hexc('#e86a8a'), hexc('#f2c14e'), hexc('#7d8fe0'), hexc('#e2543f'), hexc('#b98be0'))
    for i in range(20): a = i * 2.4; r = .46 * math.sqrt((i + .5) / 20); flower(b, D(a) * r + Y * .12, .16 + .2 * H(20, i) + .08 * (1 - r / .46), cols[(i * 5) % 6], i)
    for i in range(9): a = i * 2.4 + 1; leaves_at(b, D(a) * .4 * math.sqrt((i + .5) / 9) + Y * .15, .09, 7, i, .07)

def striped_side(b, A, B, top, n, c0, c1, sag, rows=5):
    """A side of a tent's roof: n stripes of cloth from the eave A-B up to the top, sagging between."""
    out = (A + B) * .5 - V(top.x, A.y, top.z); out = out.normalized()
    P_ = lambda u, t: (lambda q: q + (Y * -sag - out * sag * .35) * (4 * t * (1 - t)) + out * (.05 * math.sin(math.pi * ((u * n) % 1)) * (1 - t)))(A.lerp(B, u).lerp(top, t))
    for i in range(n):
        g = [[P_((i + j / 3) / n - (1e-6 if j == 3 else 0), t / (rows - 1)) for j in range(4)] for t in range(rows)]; grid(b, g, c0 if i % 2 == 0 else c1, False, True)
def tent(b, c1=hexc('#4f6bd8'), c2=WHITE):
    h, eave, apex = 1.35, 2.05, 2.95
    for sx in (-1, 1):
        for sz in (-1, 1): b.lathe((sx * h, 0, sz * h), [(.1, 0), (.1, .08), (.065, .12), (.055, 1.0), (.075, 1.04), (.055, 1.08), (.05, eave), (.075, eave + .05), (.06, eave + .13), (0, eave + .17)], WK, 9); 
    b.lathe((0, 0, 0), [(.05, eave), (.045, apex), (.09, apex + .02), (.1, apex + .09), (.04, apex + .15), (.02, apex + .3), (0, apex + .32)], GOLD, 9)
    e = h + .12; cs = [V(-e, eave, -e), V(e, eave, -e), V(e, eave, e), V(-e, eave, e)]
    for i in range(4):
        A, B = cs[i], cs[(i + 1) % 4]; striped_side(b, A, B, V(0, apex, 0), 8, c1, c2, .13); n = ((A + B) * .5 - V(0, eave, 0)).normalized(); valance(b, A + n * .02, B + n * .02, n, .22, (B - A).length / 8, c2, c1)
    b.sweep([V(0, apex + .28, 0), V(.12, apex + .3, .02), V(.26, apex + .24, -.02), V(.4, apex + .27, .03)], [.012] * 4, [.09, .075, .05, .004], c1, 6)
def coop(b, wood=hexc('#5fa38f'), roof=hexc('#d9553f')):
    cx = -.35
    for sx in (-1, 1):
        for sz in (-1, 1): b.limb([(cx + sx * .62, 0, sz * .44), (cx + sx * .56, .5, sz * .38)], [.06, .055], WK, 6)
    b.round_box((cx, .46, 0), (1.42, .07, 1.02), .02, WK, 1)
    for k in range(7):
        w = 1.26 / 7
        for sz in (-1, 1): b.round_box((cx - .63 + w * (k + .5), .82, sz * .43), (w - .008, .7, .04), .012, shade(wood, .1 * (H(k, 1) - .5)), 1)
    for sx in (-1, 1): b._emit([V(cx + sx * .62, .48, -.42), V(cx + sx * .62, .48, .42), V(cx + sx * .62, 1.16, .42), V(cx + sx * .62, 1.5, 0), V(cx + sx * .62, 1.16, -.42)], [tuple(range(5))], dark(wood, .06), False)
    for sx in (-1, 1):
        for sz in (-1, 1): b.round_box((cx + sx * .63, .82, sz * .44), (.07, .76, .07), .015, WHITE, 1)
    with_yaw = Matrix.Rotation(math.pi / 2, 4, 'Y'); b.stack.append(b.xf @ Matrix.Translation((cx, 0, 0)) @ with_yaw); swept(b, .6, 1.1, .46, -.82, .82, 'rooftiles', roof, 7, .1); b.stack.pop()
    for q in (0,): pts = [V(cx + .3 + .13 * math.cos(math.pi * i / 8), .72 + .15 * math.sin(math.pi * i / 8), -.456) for i in range(9)] + [V(cx + .17, .52, -.456), V(cx + .43, .52, -.456)]; b._emit(pts, [tuple(range(11))], hexc('#33262a'), False); b.sweep([pts[10]] + pts[:9] + [pts[9]], [.022] * 11, [.022] * 11, WHITE, 5)
    b.stack.append(b.xf @ Matrix.Translation((cx + .3, .27, -.76)) @ Matrix.Rotation(math.radians(36), 4, 'X'))
    b.round_box((0, 0, 0), (.3, .03, .78), .01, WL, 1)
    for i in range(5): b.round_box((0, .024, -.3 + i * .15), (.3, .025, .035), .008, WK, 1)
    b.stack.pop(); b.round_box((cx - .3, .86, -.47), (.3, .3, .04), .01, WHITE, 1); b.round_box((cx - .3, .86, -.485), (.23, .23, .03), .01, hexc('#33262a'), 1); rosette(b, (cx - .3, 1.12, -.46), (1, 0, 0), (0, 0, -1), .07, hexc('#e86a8a'))
    for k in range(3): b.sweep([V(cx - .42 + .12 * k, .73, -.505), V(cx - .42 + .12 * k, .99, -.505)], [.008] * 2, [.008] * 2, IRON, 4)
def shrine(b):
    b.round_box((0, .09, 0), (.66, .18, .66), .05, STONE, 2); b.round_box((0, .24, 0), (.48, .14, .48), .04, light(STONE, .08), 2); b.lathe((0, 0, 0), [(.12, .31), (.1, .36), (.085, .6), (.11, .64), (.085, .68), (.08, 1.15), (.15, 1.27), (.17, 1.31)], WD, 8)
    b.round_box((0, 1.34, 0), (.54, .06, .44), .015, WK, 1); b.round_box((0, 1.6, .19), (.46, .48, .04), .01, hexc('#4a6fa5'), 1)
    for s in (-1, 1): b.lathe((s * .21, 0, -.14), [(.03, 1.37), (.018, 1.42), (.02, 1.6), (.016, 1.76), (.03, 1.8)], GOLD, 7); b.round_box((s * .225, 1.6, .06), (.03, .48, .28), .008, WD, 1)
    swept(b, .33, 1.8, .36, -.28, .28, 'rooftiles', hexc('#4f6bd8'), 5, .1)
    b.lathe((0, 0, 0), [(.02, 2.2), (.045, 2.24), (.02, 2.29), (.012, 2.38), (0, 2.4)], GOLD, 7); b.sweep([V(-.05, 2.33, 0), V(.05, 2.33, 0)], [.011] * 2, [.011] * 2, GOLD, 5)
    b.sweep([V(0, 1.37, .05), V(0, 1.47, .05), V(0, 1.58, .05), V(0, 1.63, .05)], [.085, .07, .065, .03], [.06, .055, .05, .03], hexc('#7fa8d8'), 9); b.sphere((0, 1.68, .04), .045, hexc('#f4e6c8'), 7, 9); b.sweep([V(-.05, 1.64, .06), V(-.05, 1.71, .07), V(0, 1.745, .06), V(.05, 1.71, .07), V(.05, 1.64, .06)], [.016] * 5, [.03] * 5, WHITE, 6)
    for k in range(12): a = math.tau * k / 12; b.sweep([V(0, 1.7, .1) + V(math.cos(a), math.sin(a), 0) * .075, V(0, 1.7, .1) + V(math.cos(a), math.sin(a), 0) * (.12 if k % 2 else .15)], [.008, .002], [.008, .002], GOLD, 4)
    for k in range(9): a = k * .7; flower(b, D(a) * (.38 + .1 * H(1, k)), .16 + .14 * H(2, k), (WHITE, hexc('#e86a8a'), hexc('#f2c14e'), hexc('#7d8fe0'))[k % 4], k)
def signpost(b):
    b.limb([(0, 0, 0), (.02, .7, .01), (-.01, 1.4, 0), (.01, 2.0, 0)], [.115, .09, .085, .07], WD, 8); b.lathe((0, 0, 0), [(.085, 1.94), (.11, 1.97), (.11, 2.01), (.05, 2.04), (.07, 2.1), (.05, 2.17), (0, 2.19)], WK, 8)
    for y, yaw, c, L in ((1.66, 20, WL, .82), (1.34, 165, hexc('#5fa38f'), .76), (1.02, -62, hexc('#e8a33a'), .7)):
        b.stack.append(b.xf @ Matrix.Translation((0, y, 0)) @ Matrix.Rotation(math.radians(yaw), 4, 'Y') @ Matrix.Translation((0, 0, -.12)))
        O = [(-.16, -.12), (-.12, 0), (-.17, .125), (L - .2, .14), (L - .17, .19), (L, .0), (L - .17, -.19), (L - .2, -.13)]; plate(b, O, -.03, .03, c); plate(b, [(x * .93 + .012, y_ * .76) for x, y_ in O], -.036, -.03, light(c, .22))
        b.sweep([V(-.02, -.02, -.04), V(.12, .03, -.04), V(.24, -.015, -.04), V(.38, .02, -.04), V(L - .3, 0, -.04)], [.004] * 5, [.013] * 5, dark(WK, .3), 4)
        for q in (-.02,): rivet(b, V(q, .07, -.04), V(0, 0, -1), .022, IRON); rivet(b, V(q, -.075, -.04), V(0, 0, -1), .022, IRON)
        b.stack.pop()
    for i in range(6): a = i * 1.1; p = D(a) * (.17 + .06 * H(2, i)); b.lump(tuple(p + Y * .04), (.1, .08, .09), Greys[i % 5], i, 1, .2)
    for i in range(4): a = i * 1.7 + .4; flower(b, D(a) * .28, .2 + .1 * H(3, i), (WHITE, hexc('#f2c14e'))[i % 2], i)
    c = V(.3, 1.87, -.12); 

def straw_fringe(b, y, r, n, ln, seed, col=STRAW, out=.05):
    for k in range(n): a = math.tau * (k + .5 * H(seed, k)) / n; b.blade(tuple(D(a) * r + Y * y), tuple(D(a + .1 * (H(seed + 1, k) - .5)) * (r + out + .05 * H(seed + 2, k)) + Y * (y - ln * (.6 + .7 * H(seed + 3, k)))), .02, shade(col, .16 * (H(seed + 4, k) - .5)))
def haystack(b):
    prof = [(0.5, 0), (.63, .1), (.7, .42), (.66, .66), (.6, .78), (.44, 1.06), (.24, 1.34), (.08, 1.56), (0, 1.6)]
    g = [[D(math.tau * j / 22) * (r * (1 + .035 * math.sin(j * 2.3 + i) + (.03 if j % 2 else -.01))) + Y * y for j in range(22)] for i, (r, y) in enumerate(prof)]
    grid(b, g, lambda i, j: shade(STRAW, .12 * (H(i, j) - .55)), True)
    for y, r, n, ln, sd in ((.2, .64, 26, .2, 1), (.45, .7, 28, .22, 5), (.72, .66, 26, .2, 9), (1.02, .49, 20, .2, 13), (1.3, .29, 13, .2, 17), (1.5, .14, 8, .17, 21)): straw_fringe(b, y, r, n, ln, sd)
    b.limb([(0, 1.4, 0), (.01, 1.86, 0)], [.03, .022], WK, 6); b.lathe((0, 0, 0), [(.1, 1.5), (.07, 1.6), (.09, 1.62)], hexc('#b08a5a'), 9)
    for k in range(4): a = math.tau * k / 4 + .4; rope(b, [Y * 1.6 + D(a) * .06, D(a) * .5 + Y * 1.0, D(a) * .72 + Y * .55, D(a) * .72 + Y * .36], .012, hexc('#b08a5a'), 4); b.lump(tuple(D(a) * .74 + Y * .32), (.06, .065, .05), Greys[k], k, 1, .15)
    f, t = V(.78, 0, -.55), V(.4, 1.35, -.3); b.sweep([f, f.lerp(t, .5), t], [.022] * 3, [.022] * 3, WL, 6); d = (t - f).normalized(); s = V(.6, 0, .8)
    for q in (-1, 0, 1): b.sweep([t, t + s * .1 * q + d * .06, t + s * .115 * q + d * .3], [.014, .013, .003], [.014, .013, .003], IRON, 5)
def stook(b):
    for i in range(6):
        a = math.tau * i / 6 + .2 * H(1, i); f, w, t = D(a) * .36, D(a) * .13 + Y * .66, D(a + .2) * .2 + Y * 1.02
        g = []
        for p, r in ((f, .13), (f.lerp(w, .5), .1), (w, .062), (w.lerp(t, .5), .1), (t, .13)): g.append([p + (D(math.tau * j / 10) * r * (1.1 if j % 2 else .88)) for j in range(10)])
        grid(b, g, lambda q, j: shade(STRAW, -.1 if j % 2 == 0 else .06), True); b.lathe(tuple(w - Y * 0), [(.072, -.03), (.08, 0), (.072, .03)], hexc('#b5503c'), 9)
        for k in range(11): q = D(k * 2.4) * (.115 * math.sqrt((k + .5) / 11)); e = t + q; o = (q * 1.3 + D(a) * .08) ; b.blade(tuple(e - Y * .05), tuple(e + o + Y * .12), .007, STRAW); b.lump(tuple(e + o * 1.1 + Y * .16), (.02, .06, .02), shade(GOLD, .1 * H(i, k)), k, 0, .1)
    for k in range(6): a = k * 1.05 + .5; flower(b, D(a) * .44, .2 + .1 * H(5, k), (hexc('#e2543f'), hexc('#5b78d8'))[k % 2], k)
def sty(b, wood=hexc('#b5503c')):
    hw, hd = 1.25, 1.0
    for sx in (-1, 1):
        for sz, h in ((-1, 1.5), (1, 1.1)): b.limb([(sx * hw, 0, sz * hd), (sx * hw, h, sz * hd)], [.11, .09], WK, 7)
        for k in range(8): z = -hd + (k + .5) * .25; h = 1.36 - .4 * (z + hd) / 2; b.round_box((sx * hw, h / 2 + .03, z), (.05, h, .24), .012, shade(wood, .14 * (H(k, 3 + sx) - .5)), 1)
        for y in (.32, .82): b.round_box((sx * (hw + .035), y, 0), (.03, .09, 1.9), .01, WHITE, 1)
    for k in range(10): x = -hw + (k + .5) * .25; b.round_box((x, .52, hd), (.24, 1.0, .05), .012, shade(wood, .14 * (H(k, 9) - .5)), 1)
    b.sweep([V(-hw - .1, 1.42, -hd - .02), V(0, 1.47, -hd - .02), V(hw + .1, 1.42, -hd - .02)], [.05] * 3, [.07] * 3, WK, 6)
    for s in (-1, 1): b.sweep([V(s * hw, 1.02, -hd), V(s * (hw - .1), 1.24, -hd), V(s * (hw - .36), 1.4, -hd)], [.035] * 3, [.045] * 3, WD, 6)
    # a thick thatch, combed, its eave cut in scallops
    rows = 5
    for r in range(rows):
        t0, t1 = r / rows, (r + 1) / rows; z0, z1 = 1.3 - 2.6 * t0, 1.3 - 2.6 * t1 ; y0, y1 = 1.03 + .5 * t0, 1.03 + .5 * t1
        for k in range(11): x = -1.48 + 2.96 * (k + .5) / 11; h = .012 * H(r, k); b._emit([V(x - .14, y0 + .17 + h, z0 + .06 - .07 * 0), V(x, y0 + .15 + h, z0 + .13), V(x + .14, y0 + .17 + h, z0 + .06), V(x + .14, y1 + .15, z1 - .03), V(x - .14, y1 + .15, z1 - .03), V(x - .14, y0 + .06, z0 + .05), V(x, y0 + .04, z0 + .11), V(x + .14, y0 + .06, z0 + .05)], [(0, 1, 2, 3, 4), (0, 1, 6, 5), (1, 2, 7, 6)], shade(STRAW, .16 * (H(r, k + 7) - .6)), False)
    b._emit([V(-1.5, 1.03, 1.35), V(1.5, 1.03, 1.35), V(1.5, 1.53, -1.32), V(-1.5, 1.53, -1.32)], [(0, 1, 2, 3)], dark(STRAW, .45), False)
    b.sweep([V(-1.52, 1.66, -1.33), V(-.7, 1.7, -1.35), V(0, 1.68, -1.34), V(.7, 1.7, -1.35), V(1.52, 1.66, -1.33)], [.09] * 5, [.1] * 5, dark(STRAW, .08), 8)
    for k in range(9): x = -1.36 + k * .34; rope(b, [V(x, 1.79, -1.34), V(x + .05, 1.74, -1.44), V(x + .02, 1.6, -1.44)], .012, hexc('#8a5a3a'), 4)
    # a low front board, a trefoil of a pig over the door, straw
    for y in (.13, .33): b.round_box((-hw * .5, y, -hd), (hw, .17, .05), .015, shade(WL, .1 * (y - .2)), 1)
    b.round_box((-.02, .22, -hd - .02), (.09, .46, .09), .02, WK, 1); P = V(.45, 1.2, -1.1); pk = hexc('#f0a8a8')
    rope(b, [V(.2, 1.42, -1.05), V(.2, 1.3, -1.08)], .008, IRON); rope(b, [V(.7, 1.42, -1.05), V(.7, 1.3, -1.08)], .008, IRON); b.round_box(tuple(P), (.66, .3, .04), .02, WHITE, 1)
    b.lump(tuple(P + V(-.02, .01, -.025)), (.15, .09, .03), pk, 1, 2, .02); b.lump(tuple(P + V(.15, .03, -.03)), (.075, .07, .03), pk, 2, 2, .02); b.lump(tuple(P + V(.21, .02, -.045)), (.03, .035, .02), dark(pk, .12), 3, 1, 0)
    for x in (-.11, -.05, .04, .1): b.round_box(tuple(P + V(x, -.09, -.025)), (.035, .07, .02), .006, dark(pk, .08), 1)
    b.sweep([P + V(-.17, .03, -.03), P + V(-.21, .07, -.03), P + V(-.23, .03, -.03), P + V(-.2, .02, -.03)], [.008] * 4, [.008] * 4, pk, 4)
    for k in range(60): a = k * 2.4; q = math.sqrt((k + .5) / 60); c = V(math.cos(a) * q * 1.05, .02 + .1 * (1 - q), .15 + math.sin(a) * q * .75); b.blade(tuple(c), tuple(c + D(a * 3) * .2 + Y * .05), .014, shade(STRAW, .2 * (H(k, 2) - .5)))
def barrow(b, wood=hexc('#5fa38f')):
    b.stack.append(b.xf @ Matrix.Translation((0, .24, -.55)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')); wheel(b, .25, .07, 8, WD); b.stack.pop()
    for s in (-1, 1):
        b.sweep([V(s * .1, .24, -.6), V(s * .2, .36, -.1), V(s * .28, .47, .45), V(s * .32, .58, .8), V(s * .33, .6, 1.0)], [.035, .04, .036, .03, .036], [.035, .042, .036, .03, .036], WD, 7)
        b.sweep([V(s * .25, .44, .3), V(s * .3, .2, .4), V(s * .33, 0, .44)], [.036, .03, .045], [.036, .03, .045], WK, 6)
    g = lambda s, t, y: V(s * (.24 + .16 * t), .36 + .33 * t + y, 0)
    for s in (-1, 1): b._emit([V(s * .24, .36, -.28), V(s * .24, .36, .36), V(s * .4, .68, .5), V(s * .4, .74, -.46)], [(0, 1, 2, 3)], wood, False); b._emit([V(s * .225, .37, -.27), V(s * .225, .37, .35), V(s * .385, .68, .49), V(s * .385, .74, -.45)], [(3, 2, 1, 0)], dark(wood, .15), False); b.sweep([V(s * .4, .74, -.46), V(s * .4, .69, 0), V(s * .4, .68, .5)], [.022] * 3, [.03] * 3, WK, 6)
    b._emit([V(-.24, .36, -.28), V(.24, .36, -.28), V(.4, .74, -.46), V(-.4, .74, -.46)], [(0, 1, 2, 3)], light(wood, .05), False); b.sweep([V(-.42, .74, -.46), V(0, .8, -.47), V(.42, .74, -.46)], [.022] * 3, [.03] * 3, WK, 6); b._emit([V(-.24, .36, .36), V(.24, .36, .36), V(.4, .68, .5), V(-.4, .68, .5)], [(0, 1, 2, 3)], wood, False)
    rosette(b, (0, .57, -.385), (1, 0, 0), V(0, .3, -1).normalized(), .09, WHITE); b.lump((0, .66, .02), (.33, .12, .42), SOIL, 3, 2, .1)
    for k, (x, z, c) in enumerate(((-.15, -.2, '#e86a8a'), (.13, -.12, '#f2c14e'), (-.05, .1, '#f7f3ea'), (.18, .2, '#7d8fe0'), (-.2, .25, '#e2543f'))): leaves_at(b, V(x, .76, z), .1, 12, k, .08); flower(b, V(x, .74, z), .26 + .06 * H(k, 1), hexc(c), k, .075)
def boat(b, hull=hexc('#4f6bd8')):
    N_ = 17
    def rib(t, k):   # t: bow 0 .. stern 1; k: keel 0 .. gunwale 1
        z = -1.42 + 2.84 * t; w = .6 * (math.sin(math.pi * min(1, .06 + t * .74)) ** .62); top = .46 + .16 * (1 - t) ** 3 + .05 * t ** 3; keel = .02 + .24 * (1 - t) ** 5 + .06 * t ** 4
        return w * (k ** .62) * (.55 + .45 * k ** .5), keel + (top - keel) * k ** 1.35, z
    for s in (-1, 1):
        for q in range(4):
            k0, k1 = q / 4, (q + 1) / 4; g = []
            for i in range(N_):
                t = i / (N_ - 1); x0, y0, z = rib(t, k0); x1, y1, _ = rib(t, k1); g.append([V(s * (x0 + (.018 if q else 0)), y0 - (.012 if q else 0), z), V(s * x1, y1, z)])
            b_c = hull if q < 3 else WHITE; grid(b, g, shade(b_c, .05 * (q % 2)), False, True)
            g2 = [[p[0] * 1 - V(s * .035, 0, 0), p[1] - V(s * .035, 0, 0)] for p in g]; grid(b, g2, shade(WL, -.06 * q), False, True)
        b.sweep([V(s * rib(i / 16, 1)[0], rib(i / 16, 1)[1] + .01, rib(i / 16, 1)[2]) for i in range(17)], [.04] * 17, [.028] * 17, WK, 6)
    x, y, z = rib(1, 1); b._emit([V(-x, y, z), V(x, y, z)] + [V(rib(1, k)[0], rib(1, k)[1], z) for k in (.75, .5, .25)] + [V(0, rib(1, 0)[1], z)] + [V(-rib(1, k)[0], rib(1, k)[1], z) for k in (.25, .5, .75)], [tuple(range(9))], hull, False)
    b.sweep([V(0, .05, -1.2), V(0, .2, -1.4), V(0, .45, -1.5), V(0, .72, -1.52)], [.03] * 4, [.045] * 4, WK, 6); b.sphere((0, .75, -1.52), .05, GOLD, 6, 8)
    for z_, w in ((-.55, .95), (.2, 1.1), (.95, .95)): b.round_box((0, .37, z_), (w, .045, .24), .012, WL, 1)
    for i in range(5): t = .2 + i * .15; pts = [V(s * (rib(t, k)[0] - .045), rib(t, k)[1] + .01, rib(t, k)[2]) for s, k in ((-1, .95), (-1, .6), (-1, .25), (1, .25), (1, .6), (1, .95))]; b.sweep(pts, [.016] * 6, [.024] * 6, WD, 5)
    for s in (-1, 1): b.sweep([V(s * .33, .46, -1.05), V(s * .28, .47, -.2), V(s * .26, .5, .95)], [.02] * 3, [.02] * 3, WL, 6); b.round_box((s * .335, .46, -1.2), (.13, .025, .42), .01, hexc('#d9553f'), 1)
    for k in range(3): rope(b, [V(0, .23 + .03 * k, -.98) + D(math.tau * j / 12) * (.12 - .015 * k) for j in range(13)], .017, hexc('#c8a878'), 5)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('YardLook', (14, 14, 9), (0.36, 0.55, 0.22), 'Grass')
    SETS = {'garden': ((beehive, -3.1, .3), (scarecrow, -1.9, -.1), (rose_arch, -.2, .2), (pond, 1.9, .3), (flowerbed, -.9, -1.7)), 'yard': ((tent, -2.6, .4), (coop, .5, .1), (shrine, 1.7, .2), (signpost, 2.9, 0)), 'farm': ((haystack, -3.4, .4), (stook, -1.9, -.5), (sty, -.2, .7), (barrow, 1.5, -.9), (boat, 2.9, .2))}
    for fn, x, z in SETS[VIEW]:
        b = FB(); b.stack.append(b.xf @ Matrix.Translation((x, 0, z))); fn(b); b.stack.pop(); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'garden': ((-0.55, 0, .85), (0.3, 7.6, 3.0), 44), 'yard': ((-0.1, 0, 1.2), (1.2, 8.6, 3.1), 42), 'farm': ((-0.2, 0, .7), (.6, 8.6, 4.2), 42)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
