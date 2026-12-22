# The sea room's furniture and its roof of shells made to look made (game metres, y up, fronts at -z): a clam bed under a woven
# blanket of kelp with pearls along its headboard, a pearl held up by coral, a shelf with a wreck's finds on it, a clam chest
# ajar on its pearls, a table with a star of mother-of-pearl let into it, a sponge with a cushion, a rug like a sand dollar, a
# dressing table under a great scallop, a lantern of jellyfish; a ridge that is a crest of fans, pearls hung along the eaves,
# corals grown on the slope. Ported to Building/PropMeshes.Sea.cs and Building/BuildingMesher.Sea.cs, .SeaWalls.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/searoomlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: props, roof)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'marketlook.py').read().rsplit('if bpy.app.background:', 1)[0])
Lilac, Pink, CreamS, PearlC, SpongeC_, SpongeD, Coral, CoralP, RockS, PaleS = map(hexc, ('#c9a3e6', '#f7b5a6', '#ffe6cf', '#fffaf2', '#f2c94c', '#b9862a', '#f0755c', '#f7a48f', '#5f807f', '#eadfce'))
NB = list(map(hexc, ('#f6c9dd', '#bfe9e3', '#d6c6f4', '#fbe6d0'))); KelpC, KelpT, Gilt = hexc('#4fa38f'), hexc('#a8d08a'), hexc('#e3b54e')
def nacre(y, s): t = .5 + .5 * math.sin(y * 2.1 + s * .8 + .9 * math.sin(s * 1.6 + y * .7)); u = .5 + .5 * math.sin(y * 1.3 - s * 1.1 + 2); return mix(mix(NB[0], NB[1], t), mix(NB[2], NB[3], t), u)
def pearl(b, c, r): b.sphere(tuple(c), r, PearlC, 5, 8)
def scal(b, hinge, up, out, r, col, ribs=9, spread=2.4, cup=.2, th=.025, nu=None, nv=5, beads=0.0, back=True):
    """A scallop: every rib a ridge, growth lines, its edge scalloped, mother-of-pearl behind; beads: pearls on its rib ends."""
    hinge, up, out = Vector(hinge), Vector(up).normalized(), Vector(out).normalized(); side = up.cross(out).normalized(); nu = nu or ribs * 2
    def P(i, j):
        u, v = i / nu, j / nv; a = (u - .5) * spread; rib = 1 if i % 2 else -1; rr = r * (.1 + .9 * v) * (1 + (.045 * rib * v * v))
        return hinge + side * math.sin(a) * rr + up * math.cos(a) * rr + out * (cup * r * math.sin(math.pi * min(1, v * .9)) * math.cos(a * .6) + .035 * r * rib * v)
    g = [[P(i, j) for i in range(nu + 1)] for j in range(nv + 1)]
    def c(j, i): k = mix(dark(col, .06), light(col, .42), .25 + .5 * ((i // 1) % 2)); k = mix(k, light(col, .6), .35 * (j / nv) ** 2); return dark(k, .1) if j in (2, 4) else k
    grid(b, g, c); 
    if back: grid(b, [[p - out * th for p in reversed(row)] for row in g], lambda j, i: nacre(j * .5, i * .3))
    for i in range(nu): b._emit([g[-1][i], g[-1][i + 1], g[-1][i + 1] - out * th, g[-1][i] - out * th], [(0, 1, 2, 3)], light(col, .5), False)
    for s in (-1, 1): b.lump(tuple(hinge + side * s * r * .1 + up * r * .07), (r * .13, r * .09, r * .06), dark(col, .1), 3 + s, 1, .05)
    if beads:
        for i in range(1, nu, 2): pearl(b, g[-1][i] + out * .01, beads)
def star(b, p, n, r, col, seed=0, arms=5):
    n = Vector(n).normalized(); x = n.orthogonal().normalized(); y = n.cross(x)
    for k in range(arms):
        a = math.tau * k / arms + seed; d = x * math.cos(a) + y * math.sin(a); b.sweep([p, p + d * r * .55 + n * r * .06, p + d * r], [r * .3, r * .19, r * .03], [r * .16, r * .12, r * .03], col, 6)
        for q in (.25, .45, .65): b.lump(tuple(p + d * r * q + n * r * .16), r * .045, light(col, .45), k, 0, 0)
def twig(b, path, r, col, tip=CoralP, seed=0, n=4):
    """A branch of coral with short side twigs, pale at the tips."""
    P = [Vector(p) for p in path]; b.limb(P, r, col, 7, seed)
    for i in range(n):
        t = (i + .7) / n * (len(P) - 1); k = min(int(t), len(P) - 2); q = P[k].lerp(P[k + 1], t - k); w = (P[k + 1] - P[k]).normalized(); a = i * 2.4 + seed; u = w.orthogonal().normalized(); o = u * math.cos(a) + w.cross(u) * math.sin(a); R_ = r[k] * .6
        m = q + o * R_ * 2.6 + w * R_ * 1.6; e = m + o * R_ * 1.2 + w * R_ * 2.8; b.limb([q, m, e], [R_, R_ * .8, R_ * .5], col, 5, i, None, tip); b.lump(tuple(e), R_ * .62, tip, i, 0, 0)
        if i % 2: e2 = m + o * R_ * 2.4 + w * R_ * .8; b.limb([m, e2], [R_ * .7, R_ * .45], col, 5, i); b.lump(tuple(e2), R_ * .55, tip, i, 0, 0)
def barnacles(b, p, n, seed, k=4):
    n = Vector(n).normalized(); x = n.orthogonal().normalized(); y = n.cross(x)
    for i in range(k): a = i * 2.4 + seed; q = Vector(p) + (x * math.cos(a) + y * math.sin(a)) * (.035 * math.sqrt(i)); r = .018 + .012 * H(seed, i); b.limb([tuple(q), tuple(q + n * r * 1.4)], [r, r * .55], hexc('#ece5d6'), 6, i, None, hexc('#7a6f66'))
def whelk(b, p, way, up, ln, col):
    """A pointed snail shell: whorls that narrow to the tip."""
    way, up = Vector(way).normalized(), Vector(up).normalized(); path, rs = [], []; n = 11; s_ = way.cross(up)
    for i in range(n): t = i / (n - 1); path.append(Vector(p) + way * ln * t); rs.append(ln * .3 * (1 - t) ** .85 * (1.12 if i % 2 else .86) + .003)
    b.sweep(path, rs, rs, col, 9); b.lump(tuple(Vector(p) - way * ln * .02 + up * ln * .06), (ln * .13, ln * .1, ln * .17), hexc('#f7b5a6'), 2, 1, 0)

def bowl(b, c, rx, rz, h, n, col, wave, th):
    def F(i, j, off=0):
        a = math.tau * i / (n * 8); v = j / 8; w = math.cos(a * n); s = math.sin(v * math.pi / 2); return V(c[0] + math.sin(a) * (rx + off) * s * (1 + .06 * w * v), c[1] + h * v ** 1.8 + wave * w * v ** 3 - off * (1 - v), c[2] + math.cos(a) * (rz + off) * s * (1 + .06 * w * v))
    M = n * 8; g = [[F(i, j) for i in range(M + 1)] for j in range(9)]; o = [[F(i, j, th) for i in range(M + 1)] for j in range(9)]
    grid(b, g, lambda j, i: nacre(j * .25, i * .1)); grid(b, [r[::-1] for r in o], lambda j, i: dark(mix(col, light(col, .4), .5 + .5 * math.cos(math.tau * (M - i) / 8)), .12 if j in (3, 5) else 0))
    b.tube([g[-1][i].lerp(o[-1][i], .5) + Y * .01 for i in range(M + 1)], th * .75, light(col, .55), 6)
def clam_bed(b):
    for x in (-.8, .8):
        for z in (-.8, .8): b.lump((x, .08, z), (.2, .13, .2), Coral, int(x * 10 + z * 3) + 40, 2, .12); [b.lump((x + .13 * math.cos(k * 1.7), .1 + .05 * H(k, 3), z + .13 * math.sin(k * 1.7)), .055, CoralP, k, 1, .05) for k in range(5)]
    bowl(b, (0, .06, 0), 1.3, 1.25, .5, 9, Lilac, .06, .05); b.lump((0, .5, .05), (1.04, .15, 1.02), SpongeC_, 11, 3, .04)
    # a blanket woven of kelp: leaves in rows over the mattress, a folded top edge, a fringe
    nx, nz = 14, 12; g = []
    for j in range(nz + 1):
        z = .22 - 1.16 * j / nz; row = []
        for i in range(nx + 1): u = -1 + 2 * i / nx; x = u * 1.0; e = max(0, abs(u) - .82) / .18; f = max(0, j / nz - .85) / .15; row.append(V(x, .665 + .02 * math.sin(i * 1.3) * math.sin(j * .9) - .13 * e * e - .12 * f * f, z))
        g.append(row)
    grid(b, g, lambda j, i: shade(KelpC, (.1 if (i + j) % 2 else -.06)) if j > 1 else CreamS)
    for i in range(nx): x = -1 + 2 * (i + .5) / nx; p = V(x * .98, .55, -.95); b.tri(p + X * .055, p - X * .055, p + V(0, -.13, -.06), KelpT if i % 2 else KelpC)
    for k in range(3):
        for i in range(4): x = -.66 + .44 * i + .22 * (k % 2) - .11; z = -.12 - .27 * k; scal(b, (x, .69, z + .06), (0, 0, -1), (0, 1, 0), .13, (Pink, CreamS, Lilac)[(i + k) % 3], 5, 2.2, .18, .01, 10, 2, 0, False)
    b.sweep([V(-1.0, .67, .23), V(0, .695, .24), V(1.0, .67, .23)], [.035] * 3, [.03] * 3, CreamS, 8)
    for x in (-.44, .44): b.stack.append(b.xf @ Matrix.Translation((x, .74, .62)) @ Matrix.Rotation(-.35, 4, 'X') @ Matrix.Rotation(-math.pi / 2, 4, 'X')); cushion(b, (0, 0, 0), .74, .42, .2, hexc('#fbeef0') if x < 0 else hexc('#e4f3f4'), 8, Gilt); b.pop()
    b.lump((0, .82, .5), (.13, .13, .13), PearlC, 3, 2, 0)
    # the headboard: a great scallop, a pearl on every rib, a sprig of coral with a lit pearl on each side
    scal(b, (0, .36, 1.18), (0, .97, .24), (0, .24, -.97), 1.55, Lilac, 13, 2.2, .1, .06, 26, 8, .055); star(b, V(0, .98, 1.17), (0, .24, -.97), .2, Coral, .3)
    for s in (-1, 1): twig(b, [(s * 1.12, .35, 1.05), (s * 1.24, .85, 1.02), (s * 1.18, 1.25, .92)], [.065, .05, .035], Coral, seed=s + 2, n=6); b.sphere((s * 1.18, 1.36, .9), .09, hexc('#ffe9b0'), 6, 10); barnacles(b, (s * .9, .42, -.86), (s * .6, .2, -.8), 3 + s)
def pearl_lamp(b):
    b.lump((0, .07, 0), (.27, .11, .25), RockS, 5, 2, .12); twig(b, [(0, .1, 0), (.06, .55, .02), (-.05, 1.0, 0), (0, 1.24, .02)], [.075, .06, .052, .045], Coral, seed=1, n=9)
    for k in range(5): a = math.tau * k / 5 + .3; b.limb([(0, 1.2, .02), (math.cos(a) * .13, 1.27, math.sin(a) * .13), (math.cos(a) * .2, 1.42, math.sin(a) * .2), (math.cos(a) * .17, 1.56, math.sin(a) * .17)], [.03, .028, .02, .01], Coral, 6, k, None, CoralP)
    b.sphere((0, 1.46, -.01), .16, PearlC, 10, 14); scal(b, (0, 1.3, .16), (0, 1, .2), (0, .2, -1), .5, CreamS, 11, 2.4, .1, .025, 22, 5, .02)
    scal(b, (-.17, .1, -.14), (-.5, .8, -.1), (-.3, .2, -1), .15, Pink, 7); star(b, V(.15, .16, -.12), (.4, .8, -.5), .12, hexc('#f2c14e')); whelk(b, (.08, .1, -.24), (1, .1, .1), Y, .2, CreamS)
    for k in range(3): a = k * 2.1; ribbon_leaf(b, V(math.cos(a) * .16, .1, math.sin(a) * .14), V(math.cos(a), 0, math.sin(a)), .5 + .12 * k, KelpC, KelpT)
def ribbon_leaf(b, p, o, h, col, tip):
    P = [p + Y * h * t + o * (.05 + .16 * t * t) + o.cross(Y) * .035 * math.sin(t * 6) for t in (0, .25, .5, .75, 1)]; w = [.02, .038, .036, .025, .003]; s_ = o.cross(Y).normalized(); g = [[q - s_ * a, q + o * .012, q + s_ * a] for q, a in zip(P, w)]; grid(b, g, lambda j, i: mix(col, tip, j / 3 * .8), both=True)
def coral_shelf(b):
    z0 = .2; coral = hexc('#e8806f')
    for s in (-1, 1): twig(b, [(s * .57, 0, .18 + z0), (s * .53, .7, .2 + z0), (s * .59, 1.4, .18 + z0), (s * .54, 2.05, .16 + z0)], [.085, .072, .062, .04], coral, seed=s + 3, n=11); b.lump((s * .57, .05, .16 + z0), (.14, .08, .13), RockS, s + 5, 1, .15)
    for i, y in enumerate((.35, .95, 1.55)):
        b.round_box((0, y, .05 + z0), (1.3, .085, .54), .035, PaleS, 2); b.round_box((0, y + .035, .05 + z0), (1.34, .03, .58), .014, light(PaleS, .25), 1)
        for k in range(9): scal(b, (-.56 + .14 * k, y + .03, -.235 + z0), (0, -1, 0), (0, 0, -1), .085, (Lilac, Pink, CreamS)[(k + i) % 3], 5, 2.3, .16, .008, 10, 2, 0, False)
        for s in (-1, 1): b.limb([(s * .55, y - .2, .17 + z0), (s * .46, y - .07, .02 + z0), (s * .5, y - .03, -.14 + z0)], [.035, .03, .02], coral, 6, i, None, CoralP)
    y = .41; glass = hexc('#76c9b4')
    b.lathe((-.42, y, .06 + z0), [(0, 0), (.085, .005), (.1, .05), (.095, .16), (.04, .24), (.033, .3), (.045, .315), (0, .315)], glass, 14); b.lathe((-.42, y + .3, .06 + z0), [(.03, 0), (.034, .05), (0, .055)], hexc('#c8915e'), 8); b.sweep([V(-.45, y + .07, 0 + z0), V(-.39, y + .16, 0 + z0)], [.02] * 2, [.02] * 2, CreamS, 6)
    whelk(b, (-.08, y + .06, .04 + z0), (-1, .15, -.3), Y, .3, hexc('#f1c9a0')); b.lathe((.32, y, .03 + z0), [(0, 0), (.06, 0), (.03, .03), (.03, .08), (.12, .13), (.13, .17), (.11, .165), (0, .12)], Gilt, 14); [pearl(b, (.32 + .05 * math.cos(a), y + .175, .03 + z0 + .05 * math.sin(a)), .032) for a in (0, 1.6, 3.1, 4.7)]; pearl(b, (.32, y + .21, .03 + z0), .034)
    y = 1.01; scal(b, (.3, y, .16 + z0), (0, 1, .15), (0, .15, -1), .28, Pink, 9, 2.4, .2, .02, 18, 4, .014); nautilus(b, V(-.3, y + .15, .06 + z0), .15); b.lathe((.02, y, -.05 + z0), [(0, 0), (.05, 0), (.065, .04), (.05, .1), (.055, .11), (0, .1)], hexc('#8fb6e8'), 12); [ribbon_leaf(b, V(.02, y + .08, -.05 + z0), D(a), .16, hexc('#e88cc0'), CreamS) for a in (.4, 2.4, 4.6)]
    y = 1.61; b.lathe((-.36, y, .06 + z0), [(0, 0), (.05, 0), (.045, .02), (.11, .12), (.115, .18), (.05, .27), (.045, .33), (.065, .345), (0, .345)], hexc('#d98a5a'), 14); [b.sweep([V(-.36 + s * .045, y + .31, .06 + z0), V(-.36 + s * .13, y + .29, .06 + z0), V(-.36 + s * .115, y + .18, .06 + z0)], [.012] * 3, [.014] * 3, hexc('#d98a5a'), 5) for s in (-1, 1)]
    star(b, V(.02, y + .03, -.02 + z0), (0, 1, 0), .15, Coral, .5); b.lump((.36, y + .12, .06 + z0), (.17, .14, .15), hexc('#c97fd0'), 12, 2, .1); [b.lump((.36 + .13 * math.cos(k * 2.4) * math.sin(k + 1), y + .14 + .08 * math.sin(k), .06 + z0 + .12 * math.sin(k * 2.4)), .03, hexc('#e9b6ee'), k, 0, 0) for k in range(9)]
def nautilus(b, c, r):
    P, R_ = [], []
    for i in range(27): t = i / 26; a = -.6 + t * math.tau * 1.55; q = r * (1 - .78 * t); P.append(c + V(math.cos(a) * q * .58, math.sin(a) * q * .58, 0)); R_.append(q * .46)
    m = len(P); b.sweep(P, R_, [x * 1.05 for x in R_], CreamS, 10)
    for i in range(1, 9): p, q = P[i * 2], R_[i * 2]; w = (P[i * 2 + 1] - P[i * 2 - 1]).normalized(); o = (p - c).normalized(); b.sweep([p + (o * math.cos(a) + Z * math.sin(a)) * q * 1.03 for a in (-1.1, -.55, 0, .55, 1.1)], [q * .2] * 5, [.006] * 5, hexc('#c46a4a'), 4)
def clam_chest(b):
    z0 = .2; [b.lump((x, .07, z + z0), (.1, .09, .1), CoralP, int(x * 10 + z * 7) + 3, 1, .1) for x, z in ((-.32, -.16), (.32, -.16), (-.2, .2), (.2, .2))]
    def valve(sg, tip):
        b.stack.append(b.xf @ Matrix.Translation((0, .34, .32 + z0)) @ Matrix.Rotation(tip, 4, 'X') @ Matrix.Translation((0, 0, -.32)))
        N_ = 11; M = N_ * 6; F = lambda i, j, k: (lambda a, v: (lambda w, r: V(math.sin(a) * .54 * k * r * (1 + .05 * w * v), sg * .25 * k * math.cos(v * math.pi / 2) + .02 * w * v ** 3, math.cos(a) * .36 * k * r * (1 + .05 * w * v)))(math.cos(a * N_), math.sin(v * math.pi / 2)))(math.tau * i / M, j / 8)
        col = Lilac if sg > 0 else dark(Lilac, .1); o = [[F(i, j, 1) for i in range(M + 1)] for j in range(9)]; n = [[F(i, j, .93) for i in range(M + 1)] for j in range(9)]
        grid(b, o if sg > 0 else [r[::-1] for r in o], lambda j, i: dark(mix(col, light(col, .5), .5 + .5 * math.cos(math.tau * i / 6)), .14 if j in (4, 6) else 0)); grid(b, n if sg < 0 else [r[::-1] for r in n], lambda j, i: nacre(j * .3, i * .1)); b.tube([o[-1][i].lerp(n[-1][i], .5) for i in range(M + 1)], .018, light(col, .55), 5)
        if sg > 0: [b.sweep([F(M / math.tau * (s * a), 8 * (1 - q), 1.03) for q in (0, .2, .4, .6, .8, .95)], [.035] * 6, [.012] * 6, Gilt, 4) for s, a in ((1, 2.6), (-1, 2.6))]; star(b, V(-.2, .2, -.08), (-.3, 1, -.3), .13, Coral); barnacles(b, (.27, .17, .02), (.4, 1, 0), 4, 5)
        b.pop()
    valve(-1, 0); valve(1, .42)
    for i in range(26): a = i * 2.4; r = math.sqrt(i / 26); pearl(b, (math.cos(a) * .4 * r, .3 + .07 * (1 - r) + .02 * H(i, 2), z0 - .02 + math.sin(a) * .25 * r), .04 + .015 * H(i, 1))
    b.lathe((.2, .33, -.1 + z0), [(0, 0), (.04, 0), (.02, .03), (.05, .07), (.055, .12), (0, .1)], Gilt, 10); b.lump((-.16, .37, -.14 + z0), (.04, .035, .04), hexc('#5fc4d8'), 1, 1, .02); b.lump((.04, .38, -.17 + z0), (.035, .03, .035), hexc('#e86a8a'), 2, 1, .02); pearl(b, (0, .35, -.4 + z0), .06)
def rock_table(b):
    coral = hexc('#8fbf9c'); b.lump((0, .3, 0), (.27, .36, .27), coral, 17, 3, .04, paint=lambda d: dark(coral, .22) if math.sin(d.x * 13 + 2.4 * math.sin(d.z * 6)) * math.sin(d.y * 11) > .25 else None)
    [b.limb([(math.cos(a) * .24, .02, math.sin(a) * .24), (math.cos(a) * .3, .16 + .06 * H(k, 1), math.sin(a) * .3)], [.045, .055], (Coral, Lilac, hexc('#f2c14e'))[k % 3], 8, k, None, dark(Coral, .4)) for k, a in enumerate([i * .9 for i in range(7)])]
    N_ = 30; R_ = lambda a: .6 + .035 * math.sin(a * 3 + 1) + .02 * math.sin(a * 7); prof = [(.62, .62), (.93, .635), (1.0, .68), (1.0, .725), (.95, .755), (.86, .75), (.84, .762)]; g = [[V(math.cos(a) * R_(a) * k, y, math.sin(a) * R_(a) * k) for a in [math.tau * i / N_ for i in range(N_)]] for k, y in prof]; tc = hexc('#d9c7ae')
    grid(b, g, lambda j, i: shade(tc, (-.22, -.1, .02, .12, -.12, .1)[j] + .05 * (H(i, 3) - .5)), True); b._emit([p for p in g[-1]], [tuple(range(N_))[::-1]], light(tc, .15), False); b._emit([p for p in g[0]], [tuple(range(N_))], dark(tc, .25), False)
    for k in range(16):
        a0, a1 = math.tau * k / 16, math.tau * (k + 1) / 16; r0, r1 = (.4, .2) if k % 2 else (.2, .4); q = Y * .765; b.tri(q, D(a1) * r1 + q, D(a0) * r0 + q, nacre(k * .4, k)); 
    b.tube([D(math.tau * i / 28) * .44 + Y * .765 for i in range(29)], .012, Gilt, 5)
    scal(b, (.1, .775, .22), (0, .1, -1), (0, 1, .1), .24, CreamS, 9, 2.6, .3, .015, 18, 4); [pearl(b, (.1 + .055 * math.cos(k * 2.1), .845, .1 + .055 * math.sin(k * 2.1)), .042) for k in range(3)]; whelk(b, (-.3, .8, -.12), (.6, .1, .8), Y, .17, Pink)
    b.lathe((-.2, .765, .28), [(0, 0), (.045, 0), (.02, .02), (.02, .06), (.06, .1), (.065, .15), (.055, .15), (0, .1)], hexc('#8fd6e0'), 12)
def sponge_pouf(b):
    c = hexc('#ef9a5b'); M = 32; prof = [(.2, 0), (.27, .05), (.305, .16), (.3, .3), (.27, .385), (.235, .4)]; g = [[V(math.cos(a) * r * k, y, math.sin(a) * r * k) for a, k in [(math.tau * i / M, 1.07 if i % 4 in (1, 2) else .95) for i in range(M)]] for r, y in prof]; grid(b, g, lambda j, i: shade(c, (.12 if i % 4 == 1 else -.14 if i % 4 == 3 else 0) + .05 * j), True)
    for k in range(18): a = math.tau * (k // 2 * 4 + 1.5) / M; b.lump((math.cos(a) * .31, .1 + .17 * (k % 2) + .05 * H(k, 1), math.sin(a) * .31), (.018, .026, .018), dark(c, .45), k, 0, 0)
    b.stack.append(b.xf @ Matrix.Translation((0, .42, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X')); b.lathe((0, 0, 0), [(0, 0)], c, 3) if False else None; b.pop()
    seg = 24; cp = [(.0, .37), (.25, .385), (.285, .425), (.26, .47), (.15, .495), (.04, .49), (0, .478)]; cc = [KelpC, KelpC, light(KelpC, .2), KelpC, KelpC, KelpC, Gilt]
    g = [[V(math.cos(a) * r * (1 + (.03 if i % 3 == 0 else 0)), y - (.012 if i % 3 == 0 and r > .1 else 0), math.sin(a) * r) for i, a in [(i, math.tau * i / seg) for i in range(seg)]] for r, y in cp]; grid(b, g, lambda j, i: shade(KelpC if (i // 3) % 2 else CreamS, .04), True); b.tube([D(math.tau * i / 24) * .288 + Y * .425 for i in range(25)], .014, Gilt, 5); pearl(b, (0, .49, 0), .03)
def sand_dollar(b):
    c = hexc('#f1d9bd'); M = 60; R_ = lambda a: 1.25 * (1 - .09 * max(0, math.cos(a * 5 + math.pi)) ** 14); rows = [(1.0, 0), (1.0, .02), (.965, .035), (.9, .03), (.55, .032), (.0, .036)]
    g = [[V(math.cos(a) * R_(a) * k, y, math.sin(a) * R_(a) * k) for a in [math.tau * i / M - math.pi / 2 for i in range(M)]] for k, y in rows]; grid(b, g, lambda j, i: (dark(c, .2), light(c, .3), dark(c, .12), c, light(c, .1))[j], True)
    for k in range(5):
        a = math.tau * k / 5 - math.pi / 2; d, s = D(a), D(a + math.pi / 2); pts = lambda w, l0, l1: [d * (l0 + (l1 - l0) * t) + s * w * math.sin(math.pi * t) ** .8 + Y * .045 for t in [i / 8 for i in range(9)]]; A, B_ = pts(.2, .14, .84), pts(-.2, .14, .84)
        for i in range(8): b._emit([A[i], A[i + 1], B_[i + 1], B_[i]], [(0, 1, 2, 3)], shade((Pink, Lilac, hexc('#9fd6cf'), hexc('#f2c97a'), Pink)[k], .06 * (i % 2)), False)
        for P in (A, B_): b.sweep([p + Y * .002 for p in P], [.016] * 9, [.008] * 9, light(c, .55), 4)
        a2 = a + math.pi / 5; [b.lump(tuple(D(a2) * (.45 + .14 * j) + Y * .042), (.045 - .006 * j, .01, .045 - .006 * j), dark(c, .3), j, 1, 0) for j in range(4)]
    star(b, V(0, .045, 0), (0, 1, 0), .14, Coral, .31)
def shell_mirror(b):
    z0 = .2; [twig(b, [(x, 0, z + z0), (x * 1.05, .25, z + z0), (x * .97, .48, z + z0)], [.055, .045, .05], Coral, seed=int(x * 4) + k, n=3) for k, z in enumerate((-.08, .26)) for x in (-.52, .52)]
    b.round_box((0, .55, .1 + z0), (1.24, .15, .5), .04, PaleS, 2); b.round_box((0, .635, .1 + z0), (1.32, .035, .56), .016, light(PaleS, .3), 1)
    for s in (-1, 0, 1): b.round_box((s * .38, .55, -.155 + z0), (.34, .1, .02), .008, nacre(s, 1.3), 1); scal(b, (s * .38, .575, -.17 + z0), (0, -1, 0), (0, 0, -1), .055, Gilt, 5, 2.3, .25, .006, 10, 2, 0, False)
    scal(b, (0, .62, .36 + z0), (0, 1, .04), (0, .04, -1), 1.05, hexc('#f7c6d4'), 13, 2.35, .06, .05, 26, 7, .038); c = V(0, 1.16, .28 + z0)
    N_ = 32; O = [c + V(math.cos(a) * .34, math.sin(a) * .38, 0) for a in [math.tau * i / N_ for i in range(N_ + 1)]]; b._emit([p for p in O[:-1]], [tuple(range(N_))], hexc('#cfeaf2'), False); b.tube(O, .035, Gilt, 7); [pearl(b, c + V(math.cos(a) * .4, math.sin(a) * .44, -.01), .034) for a in [math.tau * i / 20 for i in range(20)]]
    b._emit([c + V(-.2, -.1, -.012), c + V(-.13, -.17, -.012), c + V(.16, .2, -.012), c + V(.09, .25, -.012)], [(0, 1, 2, 3)], hexc('#eefafc'), False); star(b, c + V(0, .47, -.03), (0, 0, -1), .13, Coral, .31)
    b.lathe((-.42, .652, .02 + z0), [(0, 0), (.05, 0), (.07, .05), (.045, .1), (.02, .115), (.02, .14), (.035, .15), (0, .18)], Lilac, 12); b.lathe((-.26, .652, .1 + z0), [(0, 0), (.035, 0), (.045, .06), (.02, .1), (.03, .12), (0, .14)], hexc('#8fd6e0'), 12); [pearl(b, (.2 + .13 * math.cos(a), .665, -.01 + z0 + .07 * math.sin(a)), .02) for a in [math.tau * i / 14 for i in range(14)]]; scal(b, (.44, .655, .16 + z0), (0, .35, -1), (0, 1, .3), .15, CreamS, 7, 2.4, .3, .01, 14, 3)
def jelly_lantern(b):
    b.lump((0, .06, 0), (.25, .1, .23), RockS, 6, 2, .12); stalk = hexc('#5d8f4a'); P = [(-.2, .05, 0), (-.15, .8, 0), (-.23, 1.5, 0), (-.15, 1.95, 0), (.05, 2.12, 0), (.25, 2.03, 0)]; b.limb(P, [.055, .048, .042, .036, .03, .022], stalk, 7)
    for i in range(7): t = .18 + .24 * i; s = 1 if i % 2 else -1; q = V(-.18, .2 + .24 * i, 0); ribbon_leaf(b, q, V(-s * .8, 0, .6 if i % 3 else -.6).normalized(), .3 + .03 * i, stalk, KelpT)
    c = V(.25, 1.6, 0); cage = hexc('#f7c6a0'); b.sweep([V(.25, 2.04, 0), c + Y * .34], [.01] * 2, [.01] * 2, dark(stalk, .3), 5); scal(b, c + V(0, .29, 0), (0, 1, 0), (0, 0, -1), .1, cage, 7); b.lathe(tuple(c), [(0, .37), (.05, .36), (.13, .31), (.15, .29), (.12, .285)], cage, 14); b.lathe(tuple(c), [(.12, -.29), (.15, -.3), (.1, -.34), (.03, -.37), (0, -.4)], cage, 14); pearl(b, c - Y * .42, .03)
    for k in range(8): a = math.tau * k / 8; b.sweep([c + V(math.cos(a) * (.12 + .18 * math.cos((t - .5) * math.pi)), .3 * math.sin((t - .5) * math.pi), math.sin(a) * (.12 + .18 * math.cos((t - .5) * math.pi))) for t in [i / 8 for i in range(9)]], [.011] * 9, [.011] * 9, cage, 5)
    for k, (p, col) in enumerate(zip((V(-.08, .08, .02), V(.1, -.03, -.05), V(0, -.13, .1)), map(hexc, ('#ff9ad5', '#9ef0ff', '#d8a8ff')))):
        q = c + p; b.lathe(tuple(q), [(0, .065), (.045, .055), (.072, .02), (.078, -.012), (.06, -.005), (0, .01)], col, 12); [b.sweep([q + D(math.tau * j / 5) * .045, q + D(math.tau * j / 5 + .3) * .055 - Y * .08, q + D(math.tau * j / 5) * .03 - Y * .16], [.007, .009, .002], [.004, .005, .002], light(col, .3), 4) for j in range(5)]
    star(b, V(.14, .13, -.13), (.3, 1, -.5), .1, Coral); barnacles(b, (-.05, .14, -.17), (0, .7, -1), 5)

def roof(b):
    """A slope of shells 4 by 2.6 m: each row's scallops ribbed, the ridge a crest of fans with pearls between, pearls in swags under the eave, corals grown on it."""
    col = hexc('#f0c9a8'); th = .5; e = lambda x, t: V(x, 2.0 + 1.9 * t, -2.2 + 2.2 * t); n = V(0, 2.2, -1.9).normalized(); up = V(0, 1.9, 2.2).normalized(); pal = [col, light(col, .2), mix(col, CreamS, .5), mix(col, Pink, .4), mix(col, Lilac, .3)]; rows = 6
    b._emit([e(-2.2, 0), e(2.2, 0), e(2.2, 1), e(-2.2, 1)], [(0, 1, 2, 3)], dark(col, .4), False)
    for k in range(rows):
        for i in range(-4, 4):
            x = i * .56 + (.28 if k % 2 else 0) + .28; top = e(x, (k + 1.35) / rows) + n * .04; scal(b, top, -up + n * (.1 + .06 * H(k, i + 9)), n, .66 * (1 + .06 * (H(k * 7, i + 9) - .5)), pal[int(H(k * 31, i + 40) * 5) % 5], 7, 1.5, .1, .05, 14, 3, 0, False)
    for i in range(9): x = -2.0 + .5 * i; big = i % 2 == 0; scal(b, e(x, 1) + Y * .1, Y, (0, 0, -1), .42 if big else .27, Lilac if big else Pink, 9 if big else 7, 2.2, .16, .03, None, 4, .024 if big else 0)
    b.sweep([e(-2.3, 1) + Y * .08, e(2.3, 1) + Y * .08], [.17] * 2, [.15] * 2, dark(col, .1), 10); [pearl(b, e(-1.75 + .5 * i, 1) + V(0, .1, -.18), .07) for i in range(8)]
    b.sweep([e(-2.3, 0) + n * .1, e(2.3, 0) + n * .1], [.13] * 2, [.12] * 2, dark(col, .1), 10)
    for s in range(5):
        for i in range(9): t = i / 8; pearl(b, e(-2.2 + .88 * (s + t), 0) + V(0, -.05 - .16 * math.sin(math.pi * t), -.1), .03 if i % 8 else .05)
        whelk(b, e(-2.2 + .88 * s, 0) + V(0, -.06, -.1), (0, -1, 0), (0, 0, -1), .24, CreamS)
    for x, t, k in ((-1.4, .35, 0), (.7, .6, 1), (1.7, .2, 2)): p = e(x, t) + n * .1; [twig(b, [p, p + (n + X * .5 * math.cos(a) + up * .5 * math.sin(a)) * .2, p + (n + X * .7 * math.cos(a) + up * .7 * math.sin(a)) * .36], [.045, .036, .02], (Coral, hexc('#c97fd0'), hexc('#f2c14e'))[k], seed=k, n=3) for a in (0, 2.1, 4.2)]
    star(b, e(-.4, .3) + n * .16, n, .22, Coral, .4)
if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('SeaRoomLook', (40, 40, 20), (.62, .66, .55), 'SeaFloor')
    if VIEW == 'roof': b = FB(); roof(b); b.build('roof', 0); print('roof', sum(len(f) - 2 for f in b.f), 'triangles')
    else:
        for fn, x, z in ((clam_bed, -3.4, 1.2), (shell_mirror, -.9, 1.6), (coral_shelf, 1.0, 1.6), (pearl_lamp, 2.4, 1.4), (jelly_lantern, 3.5, 1.2), (clam_chest, -1.6, -.6), (rock_table, 0, -.4), (sponge_pouf, 1.1, -.7), (sand_dollar, 2.8, -.9)):
            b = FB(); fn(b); b.build(fn.__name__, x, z); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'props': ((0, 0, .6), (0, 7.6, 3.6), 36), 'roof': ((0, 0, 2.8), (-1.6, 6.6, 4.6), 38)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
