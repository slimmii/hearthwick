# How the trees look close by: single leaves in sprigs all over the clouds of a crown, conifers of separate boughs with
# toothed edges and snow lying along them, trunks with bark in ridges, knots, moss and shelf mushrooms, roots that
# grip the ground. Ports to Scripts/World/NatureMeshes.Leaves.cs (vegetation.py has the plants' shapes themselves).
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/treelook.py -- OUT.png VIEW SAMPLES W H   (VIEW: green, trunk, north, bush)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'vegetation.py').read().rsplit("# exec with NORTH_ONLY", 1)[0])

def tone(c, v): return tuple(min(1, max(0, x)) for x in (c[0] * v[0], c[1] * v[1], c[2] * v[2]))
def warm(v): return (v * (1.0 + 0.10 * (v - 0.8)), v, v * (1.0 - 0.45 * (v - 0.8)))      # a light leaf is yellower, a dark one bluer

def sprig(b, p, n, size, leaf, v, seed, leaves=3, slim=0.42):
    """Leaves fanned out from one point p of a cloud whose surface looks along n: each two faces folded along its rib. They
    hang down over the cloud as tiles do over a roof, a little off it; on its top they spread to all sides."""
    n = Vector(n).normalized(); fall = -UP + n * n.y; steep = fall.length
    yaw = H(seed, 1) * math.tau; loose = n.cross(Vector((math.cos(yaw), 0.3, math.sin(yaw)))).normalized()
    dn = (fall + loose * max(0, 0.75 - steep) * 1.4).normalized(); t1 = n.cross(dn)
    for k in range(leaves):
        a = (k - (leaves - 1) / 2) * 1.0 + (H(seed, 10 + k) - 0.5) * 0.7
        out = dn * math.cos(a) + t1 * math.sin(a)
        d = (n * (0.18 + 0.34 * H(seed, 20 + k)) + out).normalized(); ln = size * (0.8 + 0.45 * H(seed, 30 + k))
        side = d.cross(n).normalized(); up = side.cross(d)
        if up.dot(n) < 0: up = -up
        w = ln * slim; mid = p + d * ln * 0.45; tip = p + d * ln - n * ln * 0.1
        vv = v * (0.88 + 0.24 * H(seed, 40 + k)); c = leaf(vv * 1.05); c2 = leaf(vv * 0.9)
        b.tri(p, mid + side * w - up * w * 0.3, tip, c); b.tri(p, tip, mid - side * w - up * w * 0.3, c2)

def leafy(b, lumps, leaf, seed, per=30, size=0.34, slim=0.42, leaves=3):
    """Sprigs all over a crown's clouds, but not where one lies in another, nor on what looks straight down. Dark below and
    inside, light above."""
    lo = min(c[1] - r[1] for c, r, _ in lumps); hi = max(c[1] + r[1] for c, r, _ in lumps); k = 0
    for i, (c, r, v) in enumerate(lumps):
        c = Vector(c); area = (r[0] * r[1] + r[1] * r[2] + r[0] * r[2]) / 3; m = max(6, round(per * area)); off = H(seed, i) * math.tau
        for j in range(m):
            y = 1 - 2 * (j + 0.5) / m
            if y < -0.72: continue
            a = off + j * 2.39996; q = math.sqrt(1 - y * y); n = Vector((math.cos(a) * q, y, math.sin(a) * q))
            p = c + Vector((n.x * r[0], n.y * r[1], n.z * r[2])) * 0.93
            if any(o != i and Vector(((p.x - oc[0]) / or_[0], (p.y - oc[1]) / or_[1], (p.z - oc[2]) / or_[2])).length < 0.94 for o, (oc, or_, _) in enumerate(lumps)): continue
            nn = Vector((n.x / r[0], n.y / r[1], n.z / r[2])).normalized()
            h = (p.y - lo) / (hi - lo); vv = 0.66 + 0.2 * h + 0.2 * max(-0.3, nn.y)
            sprig(b, p, nn, size, leaf, vv, seed * 1000 + i * 100 + j, leaves, slim); k += 1
    return k

def crown2(b, lumps, leaf, seed, per=30, size=0.34, rough=0.17, slim=0.42):
    """The clouds, darker (they are the shade between the leaves), and the leaves on them."""
    lo = min(c[1] - r[1] for c, r, _ in lumps); hi = max(c[1] + r[1] for c, r, _ in lumps)
    for i, (c, r, v) in enumerate(lumps):
        b.lump(c, [x * 0.97 for x in r], leaf(0.6 + 0.24 * (c[1] - lo) / (hi - lo)), seed * 100 + i, 1, rough, shd=0.16)
    leafy(b, lumps, leaf, seed, per, size, slim)

def ridges(b, path, rs, col, seed, n=7):
    """Strips of bark standing out along a trunk, and the dark grooves they leave."""
    path = [Vector(p) for p in path]
    for k in range(n):
        a = math.tau * k / n + H(seed, k) * 0.5; pts = []; rr = []
        i0 = 0 if H(seed, 50 + k) < 0.7 else 1
        for i in range(i0, len(path) - 1):
            aa = a + i * 0.35; pts.append(path[i] + Vector((math.cos(aa), 0, math.sin(aa))) * rs[i] * 0.9); rr.append(rs[i] * 0.3)
        if len(pts) > 1:
            rr[-1] = 0.0; b.limb(pts, rr, shade(col, (H(seed, 80 + k) - 0.6) * 0.22), 4, seed + k)

def roots2(b, r0, n, seed, col, reach=0.75):
    """Roots that leave the trunk high, bend over the ground and go in."""
    for i in range(n):
        a = math.tau * i / n + H(seed, 300 + i) * 0.7; d = Vector((math.cos(a), 0, math.sin(a))); s = Vector((-d.z, 0, d.x)) * (H(seed, 320 + i) - 0.5) * 0.7
        ln = reach * (0.75 + 0.5 * H(seed, 340 + i))
        b.limb([d * r0 * 0.45 + UP * 0.75, d * (r0 + 0.1) + UP * 0.28, d * (r0 + ln * 0.55) + s * 0.4 + UP * 0.1, d * (r0 + ln) + s + UP * -0.12], [r0 * 0.4, r0 * 0.42, r0 * 0.26, 0.02], shade(col, (H(seed, 360 + i) - 0.5) * 0.1), 6, seed + i)

def knot(b, p, d, r, col):
    """A knot hole in a trunk: a ring of bark round a dark hollow."""
    d = Vector(d).normalized(); u = UP.cross(d).normalized(); w = d.cross(u); n = 7
    ring = [(Vector(p) + (u * math.cos(math.tau * i / n) * r * 0.8 + w * math.sin(math.tau * i / n) * r * 1.2) + d * 0.02) for i in range(n)]
    for i in range(n): b.limb([ring[i], ring[(i + 1) % n]], [r * 0.3, r * 0.3], shade(col, 0.08), 4, 5 + i)
    c = Vector(p) + d * 0.015
    for i in range(n): b.tri(c, ring[i], ring[(i + 1) % n], dark(col, 0.65))

def moss_on(b, at, seed, col=Moss, k=3):
    for i in range(k):
        p, r = at[i % len(at)]; p = Vector(p) + Vector((H(seed, i) - 0.5, 0, H(seed, 9 + i) - 0.5)) * r * 0.6
        b.lump(p, (r, r * 0.42, r * 0.85), shade(col, (H(seed, 20 + i) - 0.5) * 0.2), seed * 10 + i, 1, 0.22)

def shelf(b, p, d, r, col):
    """A bracket mushroom on the bark: half a disc, pale at its rim."""
    d = Vector(d).normalized(); u = UP.cross(d).normalized(); n = 6; p = Vector(p)
    rim = [p + (u * math.cos(math.pi * i / n) + d * math.sin(math.pi * i / n) * 0.9) * r for i in range(n + 1)]
    for i in range(n):
        b.tri(p + UP * r * 0.42, rim[i], rim[i + 1], col, light(col, 0.35), light(col, 0.35)); b.tri(p - UP * r * 0.1, rim[i], rim[i + 1], light(col, 0.55))

def oak2(b, leaf, fruit=None):
    bark = P.Wood; path = [(0, -0.3, 0), (0.05, 0.55, 0.02), (-0.09, 1.35, -0.03), (0.0, 2.1, 0.04), (0.05, 3.3, 0)]; rs = [0.4, 0.29, 0.25, 0.23, 0.1]
    b.limb(path, rs, dark(bark, 0.12), 8, 1); ridges(b, path, rs, bark, 31, 7); roots2(b, 0.3, 5, 11, dark(bark, 0.04))
    b.limb([(-0.06, 1.65, 0), (0.42, 2.15, 0.1), (0.75, 2.4, 0.28), (1.2, 2.95, 0.42)], [0.15, 0.12, 0.09, 0.05], bark, 6, 2)
    b.limb([(0, 1.85, 0), (-0.42, 2.25, -0.16), (-0.7, 2.6, -0.2), (-1.05, 3.05, -0.32)], [0.14, 0.1, 0.08, 0.05], bark, 6, 3)
    b.limb([(0.72, 2.38, 0.27), (0.85, 2.45, 0.6), (0.8, 2.75, 0.95)], [0.05, 0.035, 0.0], bark, 4, 4)
    knot(b, (-0.02, 1.25, -0.245), (0.05, 0.05, -1), 0.1, bark)
    moss_on(b, [((-0.2, 0.42, 0.18), 0.17), ((-0.34, 0.2, 0.3), 0.16), ((-0.13, 0.85, 0.2), 0.12), ((0.45, 2.27, 0.12), 0.13)], 5, k=4)
    shelf(b, (0.24, 1.0, 0.1), (1, 0, 0.35), 0.15, hexc('#d99a55')); shelf(b, (0.2, 1.22, 0.14), (1, 0, 0.6), 0.1, hexc('#d99a55'))
    lumps = [((0, 3.75, 0), (1.7, 1.15, 1.6), 0.88), ((1.2, 3.05, 0.45), (1.15, 0.82, 1.05), 0.78), ((-1.15, 3.15, -0.35), (1.2, 0.85, 1.1), 0.84),
             ((0.15, 4.65, -0.15), (1.1, 0.78, 1.0), 1.0), ((-0.25, 3.2, 1.15), (1.0, 0.72, 0.9), 0.8), ((0.3, 3.3, -1.2), (0.95, 0.7, 0.9), 0.92)]
    crown2(b, lumps, leaf, 21, 44, 0.44)
    if fruit:
        rnd = random.Random(6)
        for i in range(14):
            c, r, _ = lumps[rnd.randrange(len(lumps))]; a = rnd.uniform(0, math.tau); el = rnd.uniform(-0.6, 0.4)
            p = Vector(c) + Vector((math.cos(a) * math.cos(el) * r[0], math.sin(el) * r[1], math.sin(a) * math.cos(el) * r[2])) * 1.08
            b.lump(p, 0.14, fruit, 400 + i, 1, 0.05); b.lump(p + Vector((0.05, 0.06, 0.05)), 0.05, light(fruit, 0.4), 500 + i, 0, 0.05); b.limb([p + UP * 0.1, p + UP * 0.22], [0.015, 0.012], BarkDark, 3)

def poplar2(b, leaf):
    bark = dark(P.Wood, 0.06); path = [(0, -0.3, 0), (0.03, 0.8, 0), (0, 1.9, 0.02), (0, 2.4, 0)]; rs = [0.29, 0.21, 0.16, 0.1]
    b.limb(path, rs, dark(bark, 0.1), 7, 5); ridges(b, path, rs, bark, 33, 6); roots2(b, 0.22, 4, 12, dark(bark, 0.05), 0.55)
    ws = [0.85, 1.08, 1.12, 1.02, 0.9, 0.76, 0.6, 0.42]; lumps = []
    for i, w in enumerate(ws):
        a = i * 2.4; d = 0.26 * w
        lumps.append(((math.cos(a) * d, 1.75 + i * 0.6, math.sin(a) * d), (w * 0.82, 0.6, w * 0.82), 0.8 + 0.2 * i / 7))
    crown2(b, lumps, leaf, 22, 52, 0.38, 0.15, 0.4)

def umbrella2(b, leaf):
    bark = P.Wood; path = [(0, -0.3, 0), (0.12, 0.45, 0.02), (0.18, 1.1, 0), (0.05, 1.95, 0.05)]; rs = [0.36, 0.26, 0.23, 0.2]
    b.limb(path, rs, dark(bark, 0.12), 8, 6); ridges(b, path, rs, bark, 35, 6); roots2(b, 0.27, 5, 13, dark(bark, 0.05))
    forks = [[(0.05, 1.9, 0.05), (0.6, 2.6, 0.2), (0.75, 2.95, 0.15), (0.9, 3.5, 0.25)], [(0.05, 1.9, 0.05), (-0.5, 2.4, -0.2), (-0.72, 2.75, -0.22), (-1.0, 3.05, -0.3)], [(0.05, 1.9, 0.05), (0.05, 2.7, -0.12), (-0.1, 3.4, -0.1), (-0.08, 4.2, -0.05)]]
    for i, f in enumerate(forks): b.limb(f, [0.17, 0.12, 0.09, 0.05], bark, 6, 7 + i)
    knot(b, (0.17, 1.05, -0.225), (0.1, 0, -1), 0.09, bark)
    moss_on(b, [((-0.1, 0.4, 0.2), 0.16), ((0.0, 0.8, 0.2), 0.12), ((0.3, 2.25, 0.15), 0.12)], 6)
    lumps = [((0.9, 3.75, 0.25), (1.55, 0.62, 1.35), 0.9), ((-1.0, 3.25, -0.3), (1.35, 0.56, 1.2), 0.8), ((-0.1, 4.55, -0.05), (1.45, 0.64, 1.3), 1.0),
             ((0.2, 2.95, 1.0), (0.9, 0.45, 0.85), 0.78), ((-0.3, 3.95, 0.95), (0.8, 0.42, 0.75), 0.92)]
    crown2(b, lumps, leaf, 23, 46, 0.4, 0.2)

def birch2(b, leaf):
    path = [(0, -0.3, 0), (0.05, 1.2, 0), (-0.04, 2.6, 0.03), (0.06, 3.9, 0), (0.03, 4.9, 0)]; rs = [0.2, 0.15, 0.12, 0.08, 0.04]
    b.limb(path, rs, Birch, 8, 8); roots2(b, 0.14, 4, 14, mix(Birch, BirchMark, 0.35), 0.4)
    # the bark: dark eyes and peeling curls
    for i in range(15):
        y = 0.12 + i * 0.27 + (H(41, i) - 0.5) * 0.16; a = H(42, i) * math.tau; k = min(3, int(y / 1.3)); t = max(0, min(1, (y - path[k][1]) / (path[k + 1][1] - path[k][1])))
        c = Vector(path[k]).lerp(Vector(path[k + 1]), t); r = rs[k] + (rs[k + 1] - rs[k]) * t; w = 0.35 + 0.5 * H(43, i); hh = 0.018 + 0.03 * H(44, i)
        q = [c + Vector((math.cos(a + (j - 1.5) * w * 0.66), 0, math.sin(a + (j - 1.5) * w * 0.66))) * (r * 1.02 + 0.004) for j in range(4)]
        for j, (h0, h1) in enumerate(((0.0, 1.0), (1.0, 1.0), (1.0, 0.0))):
            b.face([q[j] - UP * hh * h0, q[j + 1] - UP * hh * h1, q[j + 1] + UP * hh * h1, q[j] + UP * hh * h0], [BirchMark] * 4)
    for pts, s in (([(0, 2.4, 0), (0.3, 2.95, 0.1), (0.7, 3.6, 0.2)], 9), ([(0, 2.8, 0), (-0.28, 3.3, -0.08), (-0.65, 3.85, -0.25)], 10), ([(0.02, 2.2, 0), (0.05, 2.7, -0.35), (0.1, 3.2, -0.62)], 12), ([(0, 2.1, 0), (-0.12, 2.6, 0.32), (-0.2, 3.0, 0.6)], 13)):
        b.limb(pts, [0.06, 0.04, 0.0], light(BirchMark, 0.25), 4, s)
    lumps = [((0.05, 4.7, 0), (0.85, 0.95, 0.8), 1.0), ((0.72, 3.75, 0.2), (0.72, 0.62, 0.68), 0.86), ((-0.68, 4.0, -0.25), (0.7, 0.65, 0.68), 0.92),
             ((0.1, 3.35, -0.65), (0.62, 0.52, 0.6), 0.8), ((-0.2, 3.1, 0.62), (0.6, 0.5, 0.58), 0.84)]
    crown2(b, lumps, leaf, 24, 70, 0.32, 0.18, 0.42)

def bough(b, at, a, ln, w, drop, lift, top, low, seed, snow=None):
    """A conifer's bough from the trunk at height `at`, along angle a: a rib that sinks by drop and turns up again at its
    end, and toothed fronds hanging from both its sides. snow: a strip of it lying along the rib."""
    d = Vector((math.cos(a), 0, math.sin(a))); s = Vector((-d.z, 0, d.x))
    def rib(t): return d * ln * t + UP * (at - drop * t ** 1.3 + lift * t * t * t)
    ts = (0.0, 0.3, 0.55, 0.78, 1.0); ws = (0.55, 1.0, 0.9, 0.6); col = lambda t: mix(top, low, min(1, t * 1.0))
    for i in range(4):
        p0, p1 = rib(ts[i]), rib(ts[i + 1])
        for sd in (-1, 1):
            j = (H(seed, i * 2 + (sd > 0)) - 0.5) * 0.25
            t = ts[i + 1] + 0.05 + 0.1 * H(seed, 20 + i * 2 + (sd > 0)); tooth = rib(min(1.02, t)) + s * sd * w * ws[i] * (1 + j) - UP * (w * 0.42 * ws[i])
            c0, c1 = col(ts[i]), col(ts[i + 1]); lowc = mix(low, dark(low, 0.12), H(seed, 40 + i))
            if sd < 0: c0, c1, lowc = dark(c0, 0.07), dark(c1, 0.07), dark(lowc, 0.05)
            b.tri(p0, tooth, p1, c0, lowc, c1)
    if snow:
        k = 0.62 + 0.3 * H(seed, 60); q = [rib(t * k) + UP * 0.05 for t in (0.02, 0.35, 0.7, 1.0)]; hw = (0.42, 0.5, 0.36, 0.0)
        for i in range(3):
            for sd in (-1, 1):
                e0 = q[i] + s * sd * w * hw[i] - UP * w * 0.12; e1 = q[i + 1] + s * sd * w * hw[i + 1] - UP * w * 0.12
                b.tri(q[i], e0, q[i + 1], snow, SnowEdge, snow)
                if hw[i + 1] > 0: b.tri(e0, e1, q[i + 1], SnowEdge, SnowEdge, snow)

def conifer(b, leaf, y0, y1, r0, r1, rows, per0, seed, snow=False, drop=0.34, power=1.0, vlo=0.6, vhi=1.0, wide=0.36):
    """Whorls of boughs from y0 (reaching r0) up to y1, fewer and shorter the higher, and a leader on top."""
    for i in range(rows):
        t = i / (rows - 1); y = y0 + (y1 - y0) * (t ** 0.92); r = r1 + (r0 - r1) * (1 - t) ** power; n = max(4, round(per0 * (1 - 0.5 * t))); v = vlo + (vhi - vlo) * t
        for k in range(n):
            q = seed * 100 + i * 12 + k; a = math.tau * (k + 0.5 * (i % 2)) / n + (H(q, 1) - 0.5) * 0.35; ln = r * (0.86 + 0.26 * H(q, 2))
            bough(b, y + (H(q, 3) - 0.5) * 0.14, a, ln, ln * wide * (1.15 if n < 7 else 1), ln * drop * (1.25 - 0.4 * t), ln * 0.12, leaf(v + 0.02 + 0.08 * H(q, 4)), leaf(v * 0.74), q, Snow if snow else None)
    b.turned((0, y1, 0), [(r1 * 0.55, -0.35), (r1 * 0.42, 0.0), (0.0, r1 * 1.5 + 0.35)], Snow if snow else leaf(vhi), 5, seed)

def fir2(b, leaf, snow=False):
    path = [(0, -0.3, 0), (0, 0.6, 0), (0, 1.5, 0)]; rs = [0.31, 0.22, 0.17]
    b.limb(path, rs, dark(P.WoodDark, 0.05), 7, 14); ridges(b, path, rs, P.WoodDark, 36, 5); roots2(b, 0.22, 4, 15, P.WoodDark, 0.5)
    conifer(b, leaf, 1.4, 5.45, 2.0, 0.34, 8, 11, 3, snow, drop=0.42, wide=0.42)

def spruce2(b, leaf, snow=True):
    path = [(0, -0.3, 0), (0.02, 0.7, 0), (0, 1.5, 0)]; rs = [0.27, 0.19, 0.15]
    b.limb(path, rs, BarkCold, 7, 16); roots2(b, 0.18, 4, 17, BarkCold, 0.42)
    conifer(b, leaf, 1.35, 7.7, 1.5, 0.24, 11, 10, 4, snow, drop=0.6, vlo=0.58, vhi=0.96, wide=0.46)

def pine2(b, leaf, snow=False):
    bark = hexc('#a5694a'); path = [(0, -0.3, 0), (0.05, 2.5, 0.02), (-0.04, 5.2, 0), (0.02, 7.6, 0.02), (0, 8.9, 0)]; rs = [0.29, 0.2, 0.15, 0.09, 0.0]
    b.limb(path, rs, dark(bark, 0.08), 7, 15); ridges(b, path[:4], rs, light(bark, 0.04), 37, 5); roots2(b, 0.2, 4, 18, dark(bark, 0.05), 0.5)
    for i in range(6):
        y = 1.5 + i * 0.62; a = H(38, i) * math.tau; d = Vector((math.cos(a), 0, math.sin(a))); b.limb([d * 0.12 + UP * y, d * (0.4 + 0.3 * H(39, i)) + UP * (y + 0.12 + 0.2 * H(40, i))], [0.05, 0.0], bark, 4, 40 + i)
    conifer(b, leaf, 4.9, 8.4, 1.3, 0.3, 8, 10, 5, snow, drop=0.4, power=0.8, vlo=0.66, vhi=1.0, wide=0.46)

def bush2(b, col, seed, dots=None, snow=False):
    """The low bush of vegetation.py with leaves on its clumps, and roses, berries or snow."""
    rnd = random.Random(seed); clumps = []; n = 6
    for i in range(n):
        a = math.tau * i / n + rnd.uniform(-0.2, 0.2); d = rnd.uniform(0.38, 0.48); r = rnd.uniform(0.32, 0.4); clumps.append(((math.cos(a) * d, r * 0.72, math.sin(a) * d), (r, r * 0.92, r), 0.8))
    for i in range(3):
        a = math.tau * i / 3 + rnd.uniform(0.2, 0.7); d = rnd.uniform(0.14, 0.2); r = rnd.uniform(0.27, 0.33); clumps.append(((math.cos(a) * d, 0.52 + rnd.uniform(-0.03, 0.04), math.sin(a) * d), (r, r * 0.88, r), 1.0))
    leaf = lambda v: tuple(min(1, x * v * 1.08) for x in col)
    crown2(b, clumps, leaf, seed + 40, 170, 0.21, 0.2, 0.48)
    if snow:
        for i in range(n, len(clumps)): c, r, _ = clumps[i]; b.lump(Vector(c) + UP * 0.1, (r[0] * 0.95, r[1] * 0.72, r[2] * 0.95), Snow, seed * 60 + i, 1, 0.16)
    if dots:
        for i, (c, r, _) in enumerate(clumps):
            for k in range(3):
                a = rnd.uniform(0, math.tau); el = rnd.uniform(0.0, 1.1); d = Vector((math.cos(a) * math.cos(el), math.sin(el), math.sin(a) * math.cos(el)))
                p = Vector(c) + Vector((d.x * r[0], d.y * r[1], d.z * r[2])) * 1.16
                if dots == 'rose':
                    for j in range(5):
                        aa = math.tau * j / 5 + k; t0 = d.cross(UP).normalized(); t1 = d.cross(t0); q = (t0 * math.cos(aa) + t1 * math.sin(aa)); q2 = (t0 * math.cos(aa + 1.1) + t1 * math.sin(aa + 1.1))
                        b.tri(p, p + q * 0.075 + d * 0.03, p + q2 * 0.075 + d * 0.03, hexc('#f3a6b8') if j % 2 else hexc('#f7bccb'))
                    b.lump(p + d * 0.02, 0.026, Gold, i * 5 + k, 0, 0.05)
                else: b.lump(p, 0.05, shade(dots, rnd.uniform(-0.1, 0.12)), i * 5 + k, 0, 0.05)

def gradient(t): return lambda v: tone(t, warm(v))

if __name__ == '__main__' or True:
    ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['', 'green', '32', '1280', '720']
    OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    north = VIEW == 'north'
    sc = sketch_scene('TreeLook', (60, 40, 40), (0.86, 0.9, 0.95) if north else (0.2, 0.45, 0.13), 'TreeSnow' if north else 'TreeGrass')
    G1, G2, PK, OR, FI, BI, AP = [hexc(h) for h in ('#5fb04a', '#79c255', '#f5b3c8', '#ec9a3e', '#3f8a4e', '#b4d468', '#62b34c')]
    rows = {'green': [('oak', lambda b: oak2(b, gradient(G1))), ('umbrella', lambda b: umbrella2(b, gradient(PK))), ('poplar', lambda b: poplar2(b, gradient(G2))), ('birch', lambda b: birch2(b, gradient(BI))),
                      ('fir', lambda b: fir2(b, gradient(FI))), ('pine', lambda b: pine2(b, gradient(hexc('#4f9a52')))), ('apple', lambda b: oak2(b, gradient(AP), Red))],
            'north': [('spruce', lambda b: spruce2(b, gradient(hexc('#3f8a5c')))), ('fir', lambda b: fir2(b, gradient(hexc('#3a8050')), True)), ('pine', lambda b: pine2(b, gradient(hexc('#448a52')), True)), ('birch', lambda b: birch2(b, gradient(hexc('#e6eff6')))), ('spruce2', lambda b: spruce2(b, gradient(hexc('#4a9463'))))],
            'bush': [('bush', lambda b: bush2(b, hexc('#55994b'), 1)), ('berry', lambda b: bush2(b, hexc('#4b8c49'), 3, hexc('#d9334a'))), ('rose', lambda b: bush2(b, hexc('#68a653'), 5, 'rose')), ('snowbush', lambda b: bush2(b, hexc('#35743f'), 3, hexc('#d9334a'), True))]}
    rows['trunk'] = rows['green'][:2]
    gap = {'green': 5.2, 'north': 5.0, 'bush': 2.2, 'trunk': 5.2}[VIEW]; names = []
    for i, (name, fn) in enumerate(rows[VIEW]):
        b = FB(); fn(b)
        # (the game always draws the simple far version inside the near one)
        inner = FB(); far = {'fir': fir, 'pine': pine_tall, 'spruce': spruce, 'spruce2': spruce}.get(name)
        if far: far(inner, gradient(hexc('#3f8a4e')), True, north); o = inner.build(name + '_far', (i - (len(rows[VIEW]) - 1) / 2) * gap, 0, sc); o.scale = (0.97, 0.97, 0.97)
        b.build(name, (i - (len(rows[VIEW]) - 1) / 2) * gap, 0, sc); names.append(f'{name} {b.tris}')
    print('TRIS', ', '.join(names))
    cam = bpy.data.cameras.new('Cam'); cam.lens = 40; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm = {'green': ((0, 3.4, 0), (0, 4.4, -36)), 'north': ((0, 3.6, 0), (0, 4.0, -29)), 'bush': ((0, 0.4, 0), (0, 1.6, -7.6)), 'trunk': ((-2.4, 1.6, 0), (-3.4, 1.6, -7.0))}[VIEW]
    co.location = (frm[0], -frm[2], frm[1]); dr = Vector((at[0] - frm[0], -(at[2] - frm[2]), at[1] - frm[1])); co.rotation_euler = dr.to_track_quat('-Z', 'Y').to_euler()
    for o in sc.collection.objects:
        if o.type == 'LIGHT': o.rotation_euler = (math.radians(48), 0, math.radians(150))
    if OUT:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
