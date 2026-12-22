# How people look close by: locks of hair laid over the shell and strays, an eye with a lid, a rim and light in its iris,
# hands with fingers, boots with a welt, laces and straps, cloth that falls in folds and has seams, a trimmed hem and an
# embroidered band. Ports to Scripts/Characters/CharacterParts.Detail.cs (and the parts it dresses).
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/charlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: person, face, hand, boot, back)
import sys, os, math, random
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'shim.py').read().split("def reset_scene")[0]); exec(open(S + 'faceted.py').read())

def lerp(a, b, t): return a + (b - a) * t
def clamp(v, a=0.0, b=1.0): return max(a, min(b, v))
def spow(v, e): return math.copysign(abs(v) ** e, v)
def H1(i, s=0): return (math.sin(i * 127.1 + s * 311.7) * 43758.5453) % 1.0
def grid(b, g, col, wrap=False):
    R = len(g); C = len(g[0]); vs = [p for r in g for p in r]; fs = []
    for i in range(R - 1):
        for j in range(C if wrap else C - 1):
            k = (j + 1) % C; fs.append((i * C + j, i * C + k, (i + 1) * C + k, (i + 1) * C + j))
    cc = [col(i, j) if callable(col) else col for i in range(R) for j in range(C)]
    b._emit(vs, fs, cc, False)

# ------------------------------------------------------------------ the head
A, B, C = 0.29, 0.27, 0.26; E, M = 2.7, 2.5
def sx(y): t = clamp(y / B, -1, 1); return 1 + 0.02 * t - (0.12 * t * t if t < 0 else 0)
def sz(y): t = clamp(y / B, -1, 1); return 1 - (0.06 * t * t if t < 0 else 0)
def at_dir(d):
    d = Vector(d).normalized(); g = (abs(d.x) / A) ** E + (abs(d.z) / C) ** E
    s = ((g ** (M / E) if g > 0 else 0) + (abs(d.y) / B) ** M) ** (-1 / M); q = d * s
    n = Vector((spow(q.x / A, E - 1) / A, spow(q.y / B, M - 1) / B, spow(q.z / C, E - 1) / C)).normalized()
    return Vector((q.x * sx(q.y), q.y, q.z * sz(q.y))), n
def front(x, y):
    k = max(0, 1 - (abs(y) / B) ** M) ** (E / M); r = max(0, k - abs(x / sx(y) / A) ** E); q = Vector((x, y, -C * r ** (1 / E) * sz(y)))
    n = Vector((spow(q.x / A, E - 1) / A, spow(q.y / B, M - 1) / B, spow(q.z / C, E - 1) / C)).normalized(); return q, n
def head(b, skin):
    g = []
    for i in range(31):
        th = math.pi * i / 30; g.append([at_dir((math.sin(th) * math.sin(math.tau * j / 48) + 1e-6, math.cos(th), -math.sin(th) * math.cos(math.tau * j / 48)))[0] for j in range(48)])
    grid(b, g, lambda i, j: skin, True)

def decal(b, c, rx, ry, lift, col, dome=0.0, n=28, rings=5, shape=None):
    """An oval lying on the face, its middle raised by dome."""
    g = []
    for i in range(rings + 1):
        r = math.sin(math.pi / 2 * i / rings); row = []
        for j in range(n):
            a = math.tau * j / n; k = shape(a) if shape else 1; q = (c[0] + math.cos(a) * rx * r * k, c[1] + math.sin(a) * ry * r * k); p, nn = front(*q)
            row.append(p + nn * (lift + dome * math.sqrt(max(0, 1 - r * r))))
        g.append(row)
    grid(b, g, (lambda i, j: col(math.sin(math.pi / 2 * i / rings), math.tau * j / n)) if callable(col) else (lambda i, j: col), True)

def stroke(b, pts, w, h, col, lift=0.0):
    n = len(pts); P3 = []; W = []; D_ = []
    for i, q in enumerate(pts):
        p, nn = front(*q); P3.append(p + nn * lift); W.append(w(i / (n - 1))); D_.append(h * min(1, w(i / (n - 1)) / max(1e-6, w(0.5))))
    b.tube_var(P3, W, D_, col)
def tube_var(b, path, w, d, col, seg=8):
    """An oval tube whose flat side lies on the head."""
    n = len(path); g = []
    for i, p in enumerate(path):
        t = (path[min(n - 1, i + 1)] - path[max(0, i - 1)]).normalized(); up = p.normalized(); up = (up - t * up.dot(t)).normalized(); s = t.cross(up)
        g.append([p + s * math.cos(math.tau * k / seg) * w[i] + up * math.sin(math.tau * k / seg) * d[i] for k in range(seg)])
    grid(b, g, col if callable(col) else (lambda i, j: col), True)
MB.tube_var = tube_var

EX, EY = 0.108, -0.014
def eye(b, s, iris, skin, lash, rx=0.044, ry=0.062):
    """Dark rim, an iris that is lit from below with rays in it, a pupil, two lights; over it the lid: a fold of skin and the lash line."""
    c = (s * EX, EY); up, dn = dark(iris, 0.45), light(iris, 0.35)
    decal(b, c, rx, ry, 0.0, dark(iris, 0.72), 0.0075)
    def ic(r, a):
        t = clamp(0.5 - math.sin(a) * r * 0.75); k = mix(up, dn, t); return light(k, 0.12 * max(0, math.sin(a * 9)) * r) if r < 0.95 else dark(k, 0.35)
    decal(b, (c[0], c[1] - ry * 0.04), rx * 0.84, ry * 0.87, 0.0012, ic, 0.0075, n=36, rings=6)
    decal(b, (c[0], c[1] + ry * 0.05), rx * 0.42, ry * 0.46, 0.0026, dark(iris, 0.86), 0.0075)
    decal(b, (c[0] + rx * 0.3, c[1] + ry * 0.38), rx * 0.34, ry * 0.27, 0.0052, P.White, 0.005); decal(b, (c[0] - rx * 0.34, c[1] - ry * 0.42), rx * 0.17, rx * 0.17, 0.0046, P.White, 0.005)
    # the lid's fold and the lashes
    arc = lambda k, dy, a0=165, a1=15: [(c[0] + s * rx * k * math.cos(math.radians(lerp(a0, a1, i / 14))), c[1] + dy + ry * k * math.sin(math.radians(lerp(a0, a1, i / 14)))) for i in range(15)]
    stroke(b, arc(1.12, 0.007), lambda t: 0.0085 * math.sin(math.pi * clamp(t, 0.02, 0.98)) ** 0.5, 0.0075, dark(skin, 0.07))
    up_ = arc(1.03, 0.0, 168, 8); up_.append((up_[-1][0] + s * 0.011, up_[-1][1] + 0.008)); stroke(b, up_, lambda t: 0.0028 + 0.0045 * t * (1 if t < 0.92 else 0.25), 0.006, lash, 0.0018)

# ------------------------------------------------------------------ hair
def over(phi, th, tilt=0.3):
    d = Vector((math.sin(th) * math.sin(phi), math.cos(th), -math.sin(th) * math.cos(phi)))
    return Vector((d.x, d.y * math.cos(tilt) - d.z * math.sin(tilt), d.y * math.sin(tilt) + d.z * math.cos(tilt)))
def lock(b, phi, th0, th1, w, d, off0, off1, sweep, col, flick=0.0, n=12, tilt=0.35):
    """A strand of hair over the head from near the crown to its edge: it lies on the shell, turns aside by sweep and its tip stands off by flick."""
    pts, ws, ds = [], [], []
    for i in range(n + 1):
        t = i / n; p, nn = at_dir(over(phi + sweep * t * t, lerp(th0, th1, t), tilt)); pts.append(p + nn * (lerp(off0, off1, t) + flick * max(0, t - 0.72) ** 2 * 12))
        k = math.sin(math.pi * 0.5 * min(1, t / 0.35)) ** 0.7 if t < 0.35 else max(0.0, math.cos((t - 0.35) / 0.65 * math.pi / 2)) ** 0.62; k = max(k, 0.03); ws.append(w * k); ds.append(d * k)
    b.tube_var(pts, ws, ds, lambda i, j: shade(col, 0.10 * math.sin(math.tau * j / 8) - 0.10 * i / n + 0.04), 8)
def hair_short(b, col):
    # what the shell gives in the game: a cap with an edge
    g = []
    for i in range(20):
        row = []
        for j in range(64):
            ph = math.tau * j / 64; a = abs((ph + math.pi) % math.tau - math.pi); edge = lerp(1.05, 1.75, clamp((a - 0.5) / 1.4)); p, n = at_dir(over(ph, max(0.001, edge * i / 19), 0.35)); row.append(p + n * lerp(0.05, 0.014, i / 19))
        g.append(row)
    grid(b, g, lambda i, j: dark(col, 0.18), True)
    for k in range(22):          # round the edge, one layer
        ph = math.tau * k / 22 + (H1(k) - 0.5) * 0.12; a = abs((ph + math.pi) % math.tau - math.pi); edge = lerp(1.16, 1.86, clamp((a - 0.45) / 1.4))
        lock(b, ph, 0.25 + 0.2 * H1(k, 2), edge + (H1(k, 1) - 0.5) * 0.12, 0.052, 0.02, 0.046, 0.02, (H1(k, 3) - 0.35) * 0.35, shade(col, (H1(k, 4) - 0.5) * 0.12), 0.012 * H1(k, 5))
    for k in range(13):          # and over it, longer ones from the crown
        ph = math.tau * k / 13 + 0.2 + (H1(k, 7) - 0.5) * 0.2; a = abs((ph + math.pi) % math.tau - math.pi); edge = lerp(0.98, 1.6, clamp((a - 0.45) / 1.4))
        lock(b, ph, 0.02, edge + (H1(k, 8) - 0.5) * 0.2, 0.05, 0.02, 0.055, 0.036, (H1(k, 9) - 0.3) * 0.5, shade(col, 0.03 + (H1(k, 10) - 0.5) * 0.14), 0.02 * H1(k, 11))
    for k, (ph, ln) in enumerate(((0.6, 0.5), (2.4, 0.45), (3.6, 0.55), (4.9, 0.4))): lock(b, ph, 0.0, ln, 0.02, 0.012, 0.055, 0.09, 0.5, light(col, 0.05), 0.05)

# ------------------------------------------------------------------ a hand, a boot
def hand(b, c, side):
    """A soft palm, four fingers a little bent, their tips round, and a thumb."""
    b.round_box((0, -0.038, -0.002), (0.05, 0.062, 0.078), 0.022, c, 3)
    for k in range(4):
        z = -0.031 + k * 0.0205; ln = (0.044, 0.051, 0.049, 0.038)[k]; r = (0.0118, 0.0122, 0.0118, 0.0106)[k]
        p0 = Vector((side * 0.002, -0.056, z)); p1 = p0 + Vector((-side * 0.004, -ln * 0.55, -0.001)); p2 = p0 + Vector((-side * 0.015, -ln, -0.001))
        b.capsule(p0, p1, r, c, 8); b.capsule(p1, p2, r * 0.94, c, 8)
    r0 = Vector((-side * 0.01, -0.022, -0.026)); r1 = r0 + Vector((-side * 0.007, -0.016, -0.024)); r2 = r1 + Vector((-side * 0.004, -0.024, -0.006))
    b.capsule(r0, r1, 0.0145, c, 8); b.capsule(r1, r2, 0.0125, c, 8)

def boot(b, col, side):
    sole = P.WoodDark; dk = dark(col, 0.2)
    def loft(y0, y1, hw, z0, z1, cc, nn=2.4, rows=16, cols=18):
        g = []
        for i in range(rows + 1):
            t = i / rows; z = lerp(z0, z1, t); e0 = clamp(t / 0.16); e1 = clamp((1 - t) / 0.3); k = math.sqrt(1 - (1 - e0) ** 2) * math.sqrt(1 - (1 - e1) ** 2)
            w = hw(z) * k; a0, a1 = y0(z), y1(z); yc = (a0 + a1) / 2; hh = (a1 - a0) / 2 * lerp(0.15, 1, math.sqrt(k))
            g.append([Vector((spow(math.cos(math.tau * j / cols), 2 / nn) * w, yc + spow(math.sin(math.tau * j / cols), 2 / nn) * hh, z)) for j in range(cols)])
        grid(b, g, cc, True); return g
    toe, heel = -0.155, 0.07
    top = lambda z: lerp(0.072, 0.118, clamp((clamp((z - toe) / (heel - toe)) - 0.25) / 0.45)) - 0.004 * max(0, math.sin((z + 0.03) * 190)) * (1 if -0.075 < z < -0.005 else 0)
    loft(lambda z: 0.0, lambda z: 0.02, lambda z: 0.077, heel + 0.008, toe - 0.012, sole, 4)                                   # the sole, its heel, and the welt sewn round it
    loft(lambda z: -0.012, lambda z: 0.006, lambda z: 0.07, heel + 0.006, 0.012, dark(sole, 0.2), 4, 8)
    n = 26
    for k in range(n):
        a = math.tau * k / n; z = lerp(heel, toe, 0.5 - 0.5 * math.cos(a)); 
    loft(lambda z: 0.012, top, lambda z: 0.069 * (lerp(1, 0.88, z / heel) if z > 0 else 1), heel, toe, col)
    # a toe cap and a heel cap, each with a row of stitches
    loft(lambda z: 0.012, lambda z: top(z) + 0.004, lambda z: 0.0725, -0.092, toe - 0.003, dk, 2.4, 10); loft(lambda z: 0.012, lambda z: 0.082, lambda z: 0.0655, heel + 0.004, 0.022, dk, 2.6, 8)
    # the tongue, eyelets, laces crossed and tied in a bow
    for i in range(3):
        z = -0.022 - i * 0.022; y = top(z)
        for s in (-1, 1):
            b.tube([(s * 0.026, y - 0.002, z), (0, y + 0.006, z - 0.011), (-s * 0.026, y - 0.004, z - 0.022)], 0.0036, light(col, 0.5), 5); b.sphere((s * 0.028, y - 0.004, z), 0.0055, P.Gold, 4, 8)
    y = top(-0.018) + 0.008
    for s in (-1, 1):
        b.tube([(0, y, -0.016), (s * 0.02, y + 0.008, -0.026), (s * 0.034, y - 0.002, -0.016), (s * 0.018, y + 0.004, -0.008), (0, y, -0.016)], 0.0034, light(col, 0.5), 5); b.tube([(0, y, -0.016), (s * 0.018, y - 0.004, -0.034), (s * 0.026, y - 0.018, -0.045)], 0.0032, light(col, 0.5), 5)
    # the shaft in soft creases, a strap with a buckle, a cuff turned down with a scalloped edge
    prof = [(0.06, 0.07), (0.071, 0.1), (0.067, 0.113), (0.073, 0.128), (0.069, 0.142), (0.074, 0.158), (0.073, 0.175)]; b.lathe((0, 0, 0), prof, col, 20)
    b.lathe((0, 0, 0), [(0.073, 0.118), (0.08, 0.121), (0.08, 0.137), (0.073, 0.14)], dk, 20); b.tube([(side * 0.077 + 0, 0.118, -0.012), (side * 0.0835, 0.118, 0.01), (side * 0.0835, 0.14, 0.01), (side * 0.0835, 0.14, -0.012), (side * 0.0835, 0.118, -0.012)], 0.003, P.Gold, 5)
    cuff = []
    for i, (r, y) in enumerate(((0.072, 0.176), (0.082, 0.182), (0.088, 0.172), (0.09, 0.156), (0.089, 0.148), (0.078, 0.15))):
        cuff.append([Vector((math.cos(math.tau * j / 40) * r, y - (0.008 * abs(math.sin(math.tau * j / 40 * 5)) if 2 <= i <= 4 else 0), math.sin(math.tau * j / 40) * r)) for j in range(40)])
    grid(b, cuff, lambda i, j: light(col, 0.16 if i < 3 else 0.05), True)

# ------------------------------------------------------------------ the body and its clothes
TK = ((-0.085, 0.051, 0.045, 2.2), (-0.07, 0.126, 0.0975, 2.3), (-0.035, 0.158, 0.119, 2.4), (0.03, 0.1615, 0.121, 2.4), (0.12, 0.153, 0.116, 2.4), (0.24, 0.1615, 0.125, 2.5), (0.33, 0.163, 0.121, 2.5), (0.385, 0.15, 0.1075, 2.4), (0.416, 0.105, 0.08, 2.2), (0.434, 0.061, 0.0525, 2.0), (0.445, 0.058, 0.056, 2.0))
def tat(y):
    if y <= TK[0][0]: return TK[0][1:]
    for i in range(len(TK) - 1):
        if y <= TK[i + 1][0]: t = (y - TK[i][0]) / (TK[i + 1][0] - TK[i][0]); return tuple(lerp(TK[i][m], TK[i + 1][m], t) for m in (1, 2, 3))
    return TK[-1][1:]
def tp(y, a, off=0.0):
    rx, rz, n = tat(y); return Vector(((rx + off) * spow(math.sin(a), 2 / n), y, -(rz + off) * spow(math.cos(a), 2 / n)))
def folds(y, a, k=1.0):
    """How cloth lies on the body: gathered over the belt, drawn from the armpits to the waist."""
    s = abs(math.sin(a)); belt = max(0, 1 - abs(y - 0.115) / 0.055) * (0.5 + 0.5 * math.sin(a * 11 + 2 * math.sin(a * 3))) * 0.007
    drag = max(0, 1 - abs((y - 0.27) - (s - 0.6) * 0.16) / 0.03) * 0.0045 * s ** 3 + max(0, 1 - abs((y - 0.215) - (s - 0.7) * 0.2) / 0.026) * 0.004 * s ** 2
    return (belt + drag) * k
def torso(b, top, pants):
    g = []; ys = [lerp(-0.085, 0.445, i / 40) for i in range(41)]
    for y in ys: g.append([tp(y, math.tau * j / 72, folds(y, math.tau * j / 72)) for j in range(72)])
    grid(b, g, lambda i, j: pants if ys[i] < 0.02 else shade(top, 14 * folds(ys[i], math.tau * j / 72) - 0.05), True)
def skirt(b, top, bot, flare, col, pleats, depth, hemc):
    g = []; R = 14; N = 96; rx0, rz0, n0 = tat(top)
    def pl(a): return math.cos(pleats * a + 0.8 * math.sin(a * 2 + 1)) * 0.7 + 0.3 * math.cos(pleats * 2 * a + 1.3 * math.sin(3 * a))
    for i in range(R + 1):
        t = i / R; y = lerp(top, bot, t); k = 1 + (flare - 1) * t ** 1.25; bx, bz, _ = tat(y); rx = max(bx + 0.006, rx0 * k); rz = max(bz + 0.006, rz0 * k)
        g.append([Vector((rx * (1 + depth * (0.25 + 0.75 * t) * pl(math.tau * j / N)) * spow(math.sin(math.tau * j / N), 1), y, -rz * (1 + depth * (0.25 + 0.75 * t) * pl(math.tau * j / N)) * math.cos(math.tau * j / N))) for j in range(N)])
    grid(b, g, lambda i, j: hemc if i >= R - 1 else shade(col, 0.11 * pl(math.tau * j / N) - 0.05), True); hem = g[-1] + [g[-1][0]]; b.tube(hem, 0.006, dark(hemc, 0.12), 6, False); up = g[-3] + [g[-3][0]]
    # the band's embroidery: a row of diamonds between two threads
    for j in range(0, N, 3):
        a, c_ = g[-2][j], g[-1][j]; m = (a + c_) / 2; o = Vector((m.x, 0, m.z)).normalized(); t_ = (g[-1][(j + 1) % N] - g[-1][j - 1]).normalized(); u = (a - c_).normalized(); r = (a - c_).length * 0.34; m = m + o * 0.0035
        for s0, s1 in ((t_, u), (u, -t_), (-t_, -u), (-u, t_)): b._emit([m + o * 0.002, m + s0 * r * 0.8, m + s1 * r * 0.8], [(0, 1, 2)], P.Gold if j % 2 == 0 else light(col, 0.5), False)
    b.tube([p + Vector((p.x, 0, p.z)).normalized() * 0.002 for p in (g[-2] + [g[-2][0]])], 0.0032, P.Gold, 5, False); return g
def ring(b, y, off, r, col, y1=None, n=56): b.tube([tp(y + (y1(math.tau * i / n) if y1 else 0), math.tau * i / n, off) for i in range(n + 1)], r, col, 6, False)
def belt(b, y, h, col, off=0.012):
    g = [[tp(y + h * v, math.tau * j / 56, off * math.sqrt(max(0, 1 - (2 * abs(v)) ** 4)) + 0.002) for j in range(56)] for v in (-0.5, -0.42, -0.2, 0.2, 0.42, 0.5)]; grid(b, g, lambda i, j: col, True)
    for s in (-1, 1): ring(b, y + s * h * 0.32, off + 0.003, 0.0014, light(col, 0.45))
    z = tp(y, 0, off).z - 0.004                                                                                                 # the buckle, its tongue, the end hanging down
    pts = [(math.copysign(h * 0.55, c), y + math.copysign(h * 0.6, s_), z) for c, s_ in ((1, 1), (-1, 1), (-1, -1), (1, -1), (1, 1))]; b.tube(pts, 0.0052, P.Gold, 6); b.tube([(-h * 0.5, y, z - 0.002), (h * 0.5, y, z - 0.005)], 0.0035, light(P.Gold, 0.2), 5)
    b.sweep([Vector((-h * 0.8, y, z + 0.002)), Vector((-h * 1.15, y - 0.01, z - 0.008)), Vector((-h * 1.3, y - 0.05, z - 0.016)), Vector((-h * 1.38, y - 0.105, z - 0.022))], [0.014, 0.014, 0.014, 0.011], [0.004] * 4, dark(col, 0.08), 8, 4)
def person(b):
    skin = hexc('#f0c09a'); hairc = hexc('#8a4a26'); main = hexc('#3f7d5a'); trim = hexc('#f0dfb4'); pants = hexc('#6b4a35'); lea = P.WoodDark
    with b.push((0, 0.42, 0)):
        torso(b, main, pants); skirt(b, 0.07, -0.16, 1.34, main, 11, 0.055, trim); belt(b, 0.075, 0.04, lea); b.cyl((0, 0.39, 0), (0, 0.48, 0), 0.056, 0.054, skin, 14)
        # a yoke over the shoulders with a stitched edge, a collar open over the linen, a neckerchief
        g = [[tp(lerp(0.355, 0.436, v), math.tau * j / 60, 0.006 * (1 if v > 0 else -0.3)) for j in range(60)] for v in (0, 0.03, 0.4, 0.75, 1.0)]; grid(b, g, lambda i, j: dark(main, 0.13), True); ring(b, 0.361, 0.007, 0.0015, light(main, 0.5))
        for s in (-1, 1):
            q = [tp(0.436, s * 0.1, 0.012), tp(0.434, s * 1.2, 0.02), tp(0.408, s * 0.95, 0.024), tp(0.385, s * 0.42, 0.02)]; b._emit(q + [p + Vector((0, -0.004, 0.006)) for p in q], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 3, 7, 4), (3, 2, 6, 7), (2, 1, 5, 6)], trim, False)
        for i in range(4): p = tp(0.355 - i * 0.055, 0, 0.004); b.cyl(p, p + Vector((0, 0, -0.006)), 0.0085, 0.0085, P.Gold, 12); b.cyl(p + Vector((0, 0, -0.004)), p + Vector((0, 0, -0.008)), 0.004, 0.004, lea, 8)
        b.tube([tp(y, 0.0, 0.002) for y in (0.38, 0.3, 0.2, 0.11)], 0.0022, dark(main, 0.35), 5)
        # a pouch with a flap
        with b.push(tp(0.045, 1.05, 0.03), yaw=-58):
            b.round_box((0, -0.03, 0), (0.07, 0.07, 0.036), 0.015, lea); b.round_box((0, -0.012, -0.004), (0.076, 0.044, 0.038), 0.012, dark(lea, 0.18)); b.sphere((0, -0.03, -0.025), 0.007, P.Gold, 6, 10)
            for s in (-1, 1): b.box((s * 0.02, 0.022, 0), (0.012, 0.03, 0.03), dark(lea, 0.25))
        with b.push((0, 0.42 + 0.27 + 0.02, 0)):
            head(b, skin); hair_short(b, hairc)
            for s in (-1, 1):
                eye(b, s, hexc('#4f86a8'), skin, hexc('#2a1a14')); stroke(b, [(s * (0.066 + 0.02 * i), 0.09 + 0.012 * math.sin(math.pi * i / 4)) for i in range(5)], lambda t: 0.0095 * (1 - 0.45 * t), 0.006, dark(hairc, 0.35)); decal(b, (s * 0.17, -0.09), 0.044, 0.028, 0.0004, lambda r, a: mix(hexc('#f58a7c'), skin, r ** 1.5), 0.001)
                p, n = at_dir((s, -0.02, 0.12)); b.ellipsoid(p, (0.028, 0.05, 0.034), skin, 10, 14); b.ellipsoid(p + n * 0.016 + Vector((0, 0, -0.008)), (0.012, 0.03, 0.02), dark(skin, 0.14), 8, 12)
            p, n = front(0, -0.068); b.ellipsoid(p + n * 0.002, (0.024, 0.019, 0.018), mix(skin, hexc('#e8806a'), 0.18), 10, 14); stroke(b, [(lerp(-0.045, 0.045, i / 12), -0.122 - 0.026 * math.sin(math.pi * i / 12)) for i in range(13)], lambda t: 0.0058 * (0.6 + 0.4 * math.sin(math.pi * t)), 0.004, hexc('#7a2f35'))
            for s in (-1, 1): stroke(b, [(s * 0.047, -0.115), (s * 0.052, -0.121), (s * 0.052, -0.128)], lambda t: 0.003, 0.003, dark(skin, 0.25))
        for s in (-1, 1):
            with b.push((s * 0.185, 0.375, 0), axis=(0, 0, 1), deg=s * 12):
                b.sphere((0, 0, 0), 0.056, main, 10, 16); prof = [(0.055, 0.0), (0.054, -0.04), (0.058, -0.075), (0.052, -0.09), (0.057, -0.105), (0.05, -0.122), (0.054, -0.14), (0.047, -0.17), (0.05, -0.2), (0.045, -0.21)]; b.lathe((0, 0, 0), prof, main, 18)
                b.lathe((0, 0, 0), [(0.046, -0.196), (0.057, -0.2), (0.06, -0.212), (0.06, -0.232), (0.055, -0.24), (0.044, -0.24)], trim, 20); b.tube([(math.cos(math.tau * i / 20) * 0.0605, -0.206, math.sin(math.tau * i / 20) * 0.0605) for i in range(21)], 0.002, P.Gold, 5, False); b.sphere((s * 0.0605, -0.222, 0), 0.006, P.Gold, 6, 8)
                with b.push((0, -0.237, 0)): hand(b, skin, s)
    for s in (-1, 1):
        with b.push((s * 0.085, 0.012, 0)):
            b.lathe((0, 0, 0), [(0.06, 0.16), (0.068, 0.2), (0.064, 0.218), (0.07, 0.235), (0.066, 0.25), (0.072, 0.3), (0.072, 0.42)], pants, 16); boot(b, hexc('#8a5a34'), s)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('CharLook', (6, 6, 6), (0.85, 0.8, 0.68), 'Sand')
    b = FB(); person(b); b.build('Person', 0)
    for o in sc.collection.objects:
        if o.type == 'MESH' and o.name.startswith('Person'):
            for p in o.data.polygons: p.use_smooth = True
    print('triangles', sum(len(f) - 2 for f in b.f))
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'person': ((0, 0, 0.68), (1.1, 3.6, 1.15), 70), 'face': ((0, 0, 1.13), (0.5, 2.1, 1.25), 85), 'hand': ((-0.24, 0, 0.55), (0.5, 1.6, 0.7), 120), 'boot': ((0, 0.02, 0.12), (0.7, 1.4, 0.75), 90), 'back': ((0, 0, 0.7), (-1.4, -3.4, 1.4), 70)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
