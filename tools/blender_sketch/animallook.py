# How the animals look close by: a hide whose surface can be asked for a place on it (Hide.on), and what grows there: locks
# of fur in rows like shingles (fur), feathers (the same leaf, flatter), eyes with an iris, a lid and lashes, horns with
# rings, cloven hooves, a leather collar with a bell. A cow, a highland cow, a goat, a dog and a hen are built from it.
# Ports to Scripts/Ambient/AnimalMeshes.Coat.cs (the helpers) and AnimalMeshes.cs (the animals).
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/animallook.py -- OUT.png VIEW SAMPLES W H   (VIEW: all, cow, highland, goat, dog, hen)
import sys, os, math, random
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'shim.py').read().split("def reset_scene")[0]); exec(open(S + 'faceted.py').read())

def lerp(a, b, t): return a + (b - a) * t
def clamp(v, a=0.0, b=1.0): return max(a, min(b, v))
def spow(v, e): return math.copysign(abs(v) ** e, v)
def H1(i, s=0): return (math.sin(i * 127.1 + s * 311.7) * 43758.5453) % 1.0
Ink = hexc('#2a2320'); White = hexc('#fbf7ee'); Pink = hexc('#f3b2b2'); Dark = hexc('#3a3236'); Gold = hexc('#f2c14e'); Lea = hexc('#7a4a2e')

def grid(b, g, col, wrap=False):
    R = len(g); C = len(g[0]); vs = [p for r in g for p in r]; fs = []
    for i in range(R - 1):
        for j in range(C if wrap else C - 1):
            k = (j + 1) % C; fs.append((i * C + j, i * C + k, (i + 1) * C + k, (i + 1) * C + j))
    b._emit(vs, fs, [col(i, j) if callable(col) else col for i in range(R) for j in range(C)], False)

def smooth(keys, n):
    out = []; m = len(keys)
    for k in range(n + 1):
        u = k / n * (m - 1); i = min(int(u), m - 2); t = u - i; p0, p1, p2, p3 = keys[max(i - 1, 0)], keys[i], keys[i + 1], keys[min(i + 2, m - 1)]
        out.append(tuple(0.5 * (2 * p1[c] + (p2[c] - p0[c]) * t + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * t * t + (3 * p1[c] - p0[c] - 3 * p2[c] + p3[c]) * t ** 3) for c in range(len(p1))))
    return out

class Hide:
    """Rows of (y, z, half width, half depth) swept along z. a: 0 the left side, 0.25 the back, 0.5 the right, 0.75 the belly (whichever way z runs)."""
    def __init__(s, keys, n=2.3, rows=26, bump=None): s.k = smooth(keys, rows); s.n = n; s.rows = rows; s.bump = bump
    def row(s, t):
        u = clamp(t) * s.rows; i = min(int(u), s.rows - 1); f = u - i; return tuple(lerp(s.k[i][c], s.k[i + 1][c], f) for c in range(4))
    def at(s, t, a):
        """t runs a little past its ends (-End .. 1 + End): over the round caps."""
        q = clamp(t); y, z, w, d = s.row(q); an = math.tau * a; k = 1 + (s.bump(q, a) if s.bump else 0); x, h = -spow(math.cos(an), 2 / s.n) * w * k, spow(math.sin(an), 2 / s.n) * d * k
        if t < 0 or t > 1:
            be = math.pi / 2 * min(1, (-t if t < 0 else t - 1) / Hide.End); L = min(w, d) * 0.8 * (1 if (s.k[-1][1] > s.k[0][1]) == (t > 1) else -1); x *= math.cos(be); h *= math.cos(be); z += L * math.sin(be)
        return Vector((x, y + h, z))
    def on(s, t, a):
        """The place, the way out of it, and the way along the hide toward the last row."""
        e = 0.012; p = s.at(t, a); al = s.at(t + e, a) - s.at(t - e, a); ar = s.at(t, a + e) - s.at(t, a - e); n = ar.cross(al)
        c = s.row(t); o = Vector((p.x, p.y - c[0], (p.z - c[1]))); n = n if n.dot(o) > 0 else -n; return p, n.normalized(), al.normalized()
    def build(s, b, col, seg=28):
        ts = [-Hide.End * (1 - i / 4) for i in range(4)] + [i / s.rows for i in range(s.rows + 1)] + [1 + Hide.End * (i + 1) / 4 for i in range(4)]
        grid(b, [[s.at(t, j / seg) for j in range(seg)] for t in ts], lambda i, j: col(clamp(ts[i]), j / seg) if callable(col) else col, True)
Hide.End = 0.16

def leaf(b, p, n, way, ln, w, th, col, tip=None, lift=0.12, bend=0.0, closed=True, root=0.6):
    """A lock of fur: a pointed leaf lying on the skin, its root under it, its tip standing off by lift and turned aside by bend. closed: with an underside, for locks that hang free."""
    s = way.cross(n).normalized(); way = n.cross(s).normalized(); tip = tip or light(col, 0.07); g = []
    for (t, k) in ((0.0, root), (0.32, 1.0), (0.7, 0.74), (1.0, 0.0)):
        c = p + way * (ln * t) + n * (ln * lift * t * t - th * 0.35 * (1 - t)) + s * (bend * ln * t * t); u = (n - way * (lift * t)).normalized(); tk = th * (0.5 + 0.5 * k) * (1 if t < 1 else 0)
        g.append([c - s * w * k, c + u * tk, c + s * w * k] + ([c - u * tk * 0.55] if closed else []))
    grid(b, g, lambda i, j: mix(dark(col, 0.12), tip, (0, 0.35, 0.75, 1)[i]) if j != 3 else dark(col, 0.2), closed)

def fur(b, h, t0, t1, a0, a1, rows, cols, ln, w, col, seed=0, lift=0.12, th=0.3, down=0.35, jitter=0.35, keep=None, back=False):
    """Rows of locks over a part of a hide, each row over the next one's roots, turned from along the hide to downhill by `down`."""
    for r in range(rows):
        for c in range(cols):
            q = r * 31 + c + seed * 977; t = lerp(t0, t1, (r + (H1(q, 1) - 0.5) * jitter) / max(1, rows - 1)); a = lerp(a0, a1, (c + (0.5 if r % 2 else 0) + (H1(q, 2) - 0.5) * jitter) / max(1, cols - 0.5))
            if keep and not keep(t, a): continue
            p, n, al = h.on(t, a); al = -al if back else al; dn = Vector((0, -1, 0)); dn = dn - n * dn.dot(n); way = (al * (1 - down) + dn * down + al.cross(n) * (H1(q, 3) - 0.5) * 0.35)
            if way.length < 1e-3: way = al
            k = 0.8 + 0.4 * H1(q, 4); cc = col(t, a) if callable(col) else col; cc = shade(cc, (H1(q, 5) - 0.5) * 0.09)
            leaf(b, p, n, way.normalized(), ln * k, w * (0.85 + 0.3 * H1(q, 6)), w * th, cc, None, lift * (0.6 + 0.8 * H1(q, 7)), (H1(q, 8) - 0.5) * 0.45, False)

def eye(b, p, n, r, iris, lid, lash=Ink, tall=1.18, slit=False, sleepy=0.25):
    """An eye set in the face at p, looking along n: the dark ball, an iris lit from below, the pupil, two lights; over it a lid with lashes."""
    n = Vector(n).normalized(); s = Vector((0, 1, 0)).cross(n).normalized(); u = n.cross(s).normalized(); p = Vector(p)
    def dome(rx, ry, lift, h, col, cx=0, cy=0, seg=14, rings=3):
        g = []
        for i in range(rings + 1):
            k = math.sin(math.pi / 2 * i / rings); g.append([p + s * (cx + math.cos(math.tau * j / seg) * rx * k) + u * (cy + math.sin(math.tau * j / seg) * ry * k) + n * (lift + h * math.sqrt(max(0, 1 - k * k))) for j in range(seg)])
        grid(b, g, lambda i, j: col(i / rings, math.tau * j / seg) if callable(col) else col, True)
    dome(r, r * tall, -r * 0.05, r * 0.42, Ink)
    dome(r * 0.8, r * tall * 0.82, r * 0.02, r * 0.42, lambda k, a: mix(dark(iris, 0.45), light(iris, 0.25), clamp(0.5 - 0.8 * math.sin(a) * k)))
    dome(r * (0.62 if slit else 0.44), r * (0.2 if slit else 0.52), r * 0.09, r * 0.4, Ink); dome(r * 0.26, r * 0.26, r * 0.42, r * 0.1, White, r * 0.26, r * 0.42, 8, 2); dome(r * 0.12, r * 0.12, r * 0.42, r * 0.06, White, -r * 0.28, -r * 0.32, 6, 1)
    pts = [p + s * (math.cos(math.radians(d)) * r * 1.1) + u * (math.sin(math.radians(d)) * r * tall * (1.1 - sleepy * 0.6 * max(0, math.sin(math.radians(d))))) + n * r * (0.12 + 0.34 * max(0, math.sin(math.radians(d)))) for d in range(-10, 191, 20)]
    m = len(pts); b.sweep(pts, [r * 0.17 * (0.35 + 0.65 * math.sin(math.pi * i / (m - 1))) for i in range(m)], [r * 0.17 * (0.35 + 0.65 * math.sin(math.pi * i / (m - 1))) for i in range(m)], lid, 6)
    pts = [q - u * r * 0.13 + n * r * 0.06 for q in pts[1:-1]]; b.tube(pts, r * 0.055, lash, 5)

def horn(b, path, r0, col, tip, rings=6, seg=9, ridge=0.16, n=16):
    """A horn along a path (smoothed), ringed near its root, its point dark."""
    pts = [Vector(q[:3]) for q in smooth([tuple(p) for p in path], n)]; w = []
    for i in range(n + 1):
        t = i / n; w.append(r0 * (1 - t) ** 0.62 * (1 + (ridge * (1 - t) * (0.5 + 0.5 * math.sin(t * rings * math.tau)) if t < 0.8 else 0)) if i < n else 0.0)
    b.sweep(pts, w, w, col, seg, 2.0, lambda i, j: mix(col, tip, clamp((i / n - 0.5) * 2.4)))

def hoof(b, y0, y1, r, col, z=0.0):
    """Two toes with a cleft between them, a rim where the hair ends."""
    for sx in (-1, 1):
        g = []
        for (t, k) in ((0, 0.8), (0.12, 0.98), (0.6, 1.1), (0.93, 1.16), (1.0, 1.08)):
            y = lerp(y0, y1, t); g.append([Vector((sx * r * 0.5 + spow(math.cos(math.tau * j / 10), 0.8) * r * 0.49 * k, y, z - r * 0.12 * t + spow(math.sin(math.tau * j / 10), 0.8) * r * 1.02 * k)) for j in range(10)])
        g.append([Vector((sx * r * 0.5, y1, z - r * 0.1))] * 10); grid(b, g, lambda i, j: (light(col, 0.16), light(col, 0.05), col, dark(col, 0.1), dark(col, 0.2), dark(col, 0.2))[i], True)

def bell(b, c, n, u, v, r, col, w=0.024, size=0.07):
    """A leather collar round a neck (middle c, axis n) with stitches, a buckle's ring and a brass bell under it."""
    pts = [c + (u * math.cos(math.tau * i / 28) + v * math.sin(math.tau * i / 28)) * r for i in range(28)]
    g = []
    for (dn, dr) in ((-1, 0), (-1, 0.5), (-0.7, 0.62), (0.7, 0.62), (1, 0.5), (1, 0)): g.append([c + (q - c) * (1 + dr * w / r) + n * dn * w for q in pts])
    grid(b, g, col, True)
    for i in range(14):
        q = c + (u * math.cos(math.tau * i / 14) + v * math.sin(math.tau * i / 14)) * (r + w * 0.66)
        for e in (-0.6, 0.6): b.sphere(q + n * w * e, w * 0.14, light(col, 0.5), 3, 5)
    p = c + v * (r + w * 1.2); down = Vector((0, -1, 0)); b.sphere(p, w * 0.45, Gold, 5, 8)
    with b.push(tuple(p + down * size * 0.35)):
        b.lathe((0, 0, 0), [(0.0, 0.1 * size), (0.32 * size, 0.06 * size), (0.5 * size, -0.2 * size), (0.58 * size, -0.62 * size), (0.8 * size, -0.95 * size), (0.82 * size, -1.04 * size), (0.7 * size, -1.02 * size), (0.5 * size, -0.7 * size)], Gold, 14); b.lathe((0, 0, 0), [(0.61 * size, -0.5 * size), (0.67 * size, -0.55 * size), (0.65 * size, -0.62 * size)], dark(Gold, 0.18), 14); b.sphere((0, -1.05 * size, 0), 0.2 * size, dark(Gold, 0.45), 5, 8)

def ear(b, root, out, up, ln, w, col, inner, cup=0.35, droop=0.0, tuft=None):
    """A leaf of an ear from root along out: thick at its foot, cupped forward, its inside pink, tufts of hair in it."""
    out = Vector(out).normalized(); up = Vector(up).normalized(); f = out.cross(up).normalized(); f = f if f.z < 0 else -f; up = f.cross(out).normalized(); up = up if up.y > 0 else -up; root = Vector(root); front, back = [], []
    for i in range(8):
        t = i / 7; k = math.sin(math.pi * clamp(0.16 + 0.84 * t)) ** 0.75 if t < 1 else 0; c = root + out * ln * t - Vector((0, 1, 0)) * droop * ln * t * t
        front.append([c + up * w * k * s_ + f * (cup * w * k * (abs(s_) ** 1.6 - 0.35)) for s_ in (-1, -0.6, 0, 0.6, 1)]); back.append([c + up * w * k * s_ + f * (cup * w * k * (abs(s_) ** 1.6 - 0.35)) - f * w * 0.24 * (1 - s_ * s_) * (1 - 0.5 * t) for s_ in (-1, -0.6, 0, 0.6, 1)])
    grid(b, front, lambda i, j: col if j in (0, 4) else mix(inner, col, 0.75 * clamp((i - 4) / 3)) if j != 2 else dark(inner, 0.1)); grid(b, back, col)
    if tuft:
        for k in range(3): leaf(b, root + out * ln * (0.08 + 0.1 * k) + f * w * 0.12 + up * w * (0.3 - 0.3 * k), f, out, ln * 0.45, w * 0.2, w * 0.12, tuft, None, 0.2, 0.1 * (k - 1))

# ------------------------------------------------------------------ the cow
def cow(b, look=0):
    hl = look == 2; coat = hexc('#c46f2f') if hl else White; spot = Dark if look == 0 else hexc('#8a5a3b') if look == 1 else hexc('#e6a45c'); horn_c = hexc('#ead9a8'); hoofc = hexc('#4a3d3a'); muz = hexc('#eeb0ab') if not hl else hexc('#d99a86')
    rnd = random.Random(look * 7 + 3); patches = [(rnd.uniform(0.08, 0.92), (0.0 if i % 2 == 0 else 0.5) + rnd.uniform(-0.07, 0.13), rnd.uniform(0.1, 0.19), rnd.uniform(0.07, 0.12)) for i in range(6)] + [(0.42, 0.25, 0.16, 0.08)]
    def pat(t, a):
        k = 0
        for (pt, pa, st, sa) in patches:
            da = abs(a % 1 - pa % 1); da = min(da, 1 - da); wob = 0.25 * math.sin(a * 40 + pt * 9) * math.sin(t * 23); k = max(k, clamp((1 - ((t - pt) / st) ** 2 - (da / sa) ** 2 + wob * 0.5) * 6))
        k = k * k * (3 - 2 * k); c = mix(light(coat, 0.05) if 0.64 < a < 0.86 else coat, spot, k if not hl else k * 0.35); return dark(c, 0.06 * clamp((a - 0.6) * 8) * clamp((0.9 - a) * 8))
    # hips, a hollow before them, ribs, a deep brisket
    def bump(t, a):
        hip = 0.055 * math.exp(-((t - 0.86) / 0.07) ** 2 - ((min(abs(a - 0.13), abs(a - 0.37))) / 0.05) ** 2); sh = 0.05 * math.exp(-((t - 0.16) / 0.1) ** 2 - ((min(abs(a - 0.06), abs(a - 0.44))) / 0.09) ** 2)
        hol = -0.05 * math.exp(-((t - 0.68) / 0.07) ** 2 - ((min(abs(a - 0.08), abs(a - 0.42))) / 0.06) ** 2); return hip + sh + hol
    with b.push((0, 0.92, 0)):
        h = Hide([(0.03, -0.44, 0.31, 0.33), (0.0, -0.26, 0.38, 0.4), (-0.04, 0.0, 0.41, 0.425), (-0.04, 0.24, 0.415, 0.425), (0.01, 0.46, 0.33, 0.34)], 2.5, 30, bump); h.build(b, pat, 40)
        b.sweep([(0, -0.18, -0.6), (0, -0.36, -0.52), (0, -0.44, -0.34), (0, -0.42, -0.1)], [0.05, 0.07, 0.07, 0.02], [0.06, 0.07, 0.06, 0.02], coat, 10)                        # the brisket's fold
        if hl:
            fur(b, h, 0.0, 1.1, 0.0, 0.5, 8, 11, 0.27, 0.066, pat, 1, 0.1, 0.3, 0.55); fur(b, h, 0.0, 1.06, -0.13, 0.0, 9, 4, 0.33, 0.06, pat, 2, 0.02, 0.3, 0.85); fur(b, h, 0.0, 1.06, 0.5, 0.63, 9, 4, 0.33, 0.06, pat, 3, 0.02, 0.3, 0.85); fur(b, h, -0.1, 0.03, 0.55, 0.95, 3, 7, 0.26, 0.06, pat, 4, 0.05, 0.3, 0.95)
        else:
            fur(b, h, -0.08, 0.1, 0.6, 0.9, 4, 7, 0.16, 0.042, coat, 1, 0.12, 0.3, 0.9); fur(b, h, 0.3, 0.6, 0.7, 0.8, 4, 3, 0.11, 0.032, dark(coat, 0.05), 4, 0.2, 0.3, 0.3)
            b.ellipsoid((0, -0.42, 0.3), (0.15, 0.1, 0.16), muz, 8, 14)
            for sx in (-1, 1):
                for sz_ in (0.24, 0.35): b.lathe((sx * 0.065, -0.47, sz_), [(0.024, 0.0), (0.026, -0.03), (0.018, -0.055), (0.0, -0.062)], dark(muz, 0.1), 8)
    with b.push((0, 1.0, -0.5)):
        nk = Hide([(-0.04, 0.1, 0.25, 0.28), (0.06, -0.12, 0.22, 0.24), (0.16, -0.3, 0.19, 0.2)], 2.2, 8); nk.build(b, coat, 18)
        if hl: fur(b, nk, 1.0, 0.0, -0.25, 0.75, 4, 14, 0.24, 0.06, coat, 7, 0.06, 0.3, 0.8, back=True)
        def hb(t, a): return 0.05 * math.exp(-((t - 0.2) / 0.16) ** 2) * (1 if 0.1 < a < 0.4 else 0) + 0.06 * math.exp(-((t - 0.9) / 0.1) ** 2 - ((min(abs(a % 1 - 0.0), abs(a - 0.5), abs(a - 1))) / 0.09) ** 2)
        hd = Hide([(0.2, -0.26, 0.2, 0.19), (0.2, -0.4, 0.225, 0.21), (0.15, -0.56, 0.185, 0.16), (0.11, -0.68, 0.175, 0.13), (0.1, -0.745, 0.165, 0.118)], 2.5, 16, hb)
        mask = lambda a: spot if not hl and min(abs(a % 1 - 0.0), abs(a - 0.5), 1 - a % 1) < 0.16 else coat
        hd.build(b, lambda t, a: mix(mask(a) if t < 0.5 else coat, muz, clamp((t - 0.66 - (0.06 if 0.1 < a < 0.4 else 0)) * 14)), 26)
        b.tube([hd.on(0.985 - 0.2 * abs(q - 0.5) * 2 * abs(q - 0.5) * 2, lerp(1.02, 0.48, q))[0] + Vector((0, 0, -0.03 * (1 - abs(q - 0.5) * 2))) for q in [i / 12 for i in range(13)]], 0.0065, dark(muz, 0.42), 5)      # the mouth
        for sx in (-1, 1):
            p, n, al = hd.on(1.055, 0.25 + sx * 0.115); u_ = n.cross(Vector((sx * 0.75, 1, 0))).normalized(); v_ = u_.cross(n).normalized()
            for (rr, lf, cc) in ((0.036, 0.004, dark(muz, 0.12)), (0.027, 0.008, dark(muz, 0.62))): grid(b, [[p + (u_ * math.cos(math.tau * j / 14) * 0.62 + v_ * math.sin(math.tau * j / 14) * (1.0 + 0.25 * math.cos(math.tau * j / 14))) * rr * k + n * lf * (1 - k * k * 0.9) for j in range(14)] for k in (0.01, 0.6, 1.0)], cc, True)
            eye(b, (sx * 0.208, 0.235, -0.45), (sx, 0.12, -0.55), 0.058, hexc('#6b4226'), dark(mask(0.0), 0.12) if not hl else dark(coat, 0.2))
            if hl: horn(b, [(sx * 0.12, 0.36, -0.3), (sx * 0.3, 0.38, -0.31), (sx * 0.46, 0.42, -0.36), (sx * 0.55, 0.56, -0.4), (sx * 0.56, 0.68, -0.38)], 0.05, horn_c, Dark, 6, 10)
            else: horn(b, [(sx * 0.12, 0.35, -0.3), (sx * 0.23, 0.4, -0.31), (sx * 0.28, 0.48, -0.35), (sx * 0.25, 0.57, -0.38)], 0.046, horn_c, Dark, 5, 10)
            ear(b, (sx * 0.2, 0.3 if not hl else 0.27, -0.26), (sx, -0.22, 0.05), (0, 1, 0.15), 0.25, 0.075, spot if not hl else coat, Pink, 0.5, 0.15, White if not hl else light(coat, 0.2))
            if hl:
                for k in range(4): leaf(b, Vector((sx * (0.24 + 0.05 * k), 0.24 - 0.012 * k, -0.26)), Vector((0, 0, -1)), Vector((sx * 0.35, -1, 0)), 0.17, 0.035, 0.02, coat, None, 0.05)
        # the forelock: locks from the poll down the brow (a highland cow's hangs over its eyes)
        tc = spot if not hl else coat
        if hl: fur(b, hd, -0.06, 0.2, 0.1, 0.4, 3, 8, 0.36, 0.045, coat, 11, -0.02, 0.35, 0.0); fur(b, hd, 0.1, 0.72, 0.42, 0.62, 4, 4, 0.15, 0.036, coat, 12, 0.1, 0.3, 0.6); fur(b, hd, 0.1, 0.72, -0.12, 0.08, 4, 4, 0.15, 0.036, coat, 13, 0.1, 0.3, 0.6)
        else: fur(b, hd, -0.1, 0.12, 0.15, 0.35, 3, 6, 0.17, 0.036, tc, 11, 0.14, 0.45, 0.0)
        ax = Vector((0, 0.45, -1)).normalized(); bell(b, Vector((0, 0.05, -0.09)), ax, Vector((1, 0, 0)), Vector((0, -1, -0.45)).normalized(), 0.245, Lea if not hl else hexc('#a8322c'), 0.022, 0.085)
    for i, (hx, hz) in enumerate(((-0.22, -0.44), (0.22, -0.44), (-0.22, 0.44), (0.22, 0.44))):
        with b.push((hx, 0.76, hz)):
            prof = [(0.0, 0.19), (0.1, 0.17), (0.155, 0.06), (0.158, -0.08), (0.13, -0.24), (0.1, -0.33), (0.108, -0.385), (0.112, -0.42), (0.098, -0.46), (0.082, -0.52), (0.082, -0.58), (0.104, -0.635), (0.1, -0.665)]; b.lathe((0, 0, 0), prof, coat, 16, 1.15); hoof(b, -0.65, -0.76, 0.115, hoofc, -0.012)
            lh = [(math.cos(math.tau * k / 9), math.sin(math.tau * k / 9)) for k in range(9)]
            for (cx, cz) in lh: leaf(b, Vector((cx * 0.098, -0.625, cz * 0.108)), Vector((cx, 0.1, cz)).normalized(), Vector((0, -1, 0)), 0.075 if not hl else 0.1, 0.034, 0.016, dark(coat, 0.05), None, 0.3)
            if hl:
                for r in range(4):
                    for (cx, cz) in lh: leaf(b, Vector((cx * (0.15 - 0.02 * r), 0.0 - 0.13 * r, cz * (0.16 - 0.02 * r))), Vector((cx, 0.1, cz)).normalized(), Vector((0, -1, 0)), 0.2, 0.05, 0.02, coat, None, 0.12)
    with b.push((0, 1.12, 0.76)):
        b.sweep([(0, 0.02, -0.08), (0, -0.02, 0.05), (0, -0.3, 0.1), (0, -0.56, 0.1)], [0.038, 0.034, 0.024, 0.02], [0.038, 0.034, 0.024, 0.02], coat, 8)
        for r in range(3):
            for k in range(6): a = math.tau * (k + 0.5 * r) / 6; leaf(b, Vector((math.cos(a) * 0.02, -0.5 - 0.07 * r, 0.1 + math.sin(a) * 0.02)), Vector((math.cos(a), 0.2, math.sin(a))).normalized(), Vector((0, -1, 0)), 0.22 - 0.03 * r, 0.03, 0.02, spot if not hl else coat, None, 0.16, (H1(k, r) - 0.5) * 0.5)

# ------------------------------------------------------------------ the goat
def goat(b):
    coat = hexc('#efe7d6'); under = dark(coat, 0.13); hornc = hexc('#5a4a40')
    with b.push((0, 0.62, 0)):
        h = Hide([(0.02, -0.4, 0.2, 0.25), (0.08, -0.25, 0.26, 0.34), (0.03, 0.0, 0.26, 0.3), (0.0, 0.24, 0.24, 0.27), (0.03, 0.42, 0.17, 0.19)], 2.3, 26); h.build(b, lambda t, a: under if 0.55 < a % 1 < 0.95 else dark(coat, 0.05), 24)
        fur(b, h, -0.02, 1.08, 0.0, 0.5, 8, 10, 0.2, 0.05, coat, 1, 0.1, 0.3, 0.5)
        for a0, a1, sd in ((-0.1, 0.04, 3), (0.46, 0.6, 4)): fur(b, h, 0.0, 1.04, a0, a1, 8, 4, 0.27, 0.05, lambda t, a: coat if H1(int(t * 50), 3) > 0.3 else under, sd, 0.0, 0.3, 0.9)
        fur(b, h, -0.1, 0.08, 0.56, 0.94, 4, 7, 0.24, 0.048, coat, 5, 0.04, 0.3, 0.95)
    with b.push((0, 0.72, -0.33)):
        nk = Hide([(-0.07, 0.1, 0.17, 0.2), (0.06, -0.04, 0.15, 0.17), (0.17, -0.14, 0.125, 0.14)], 2.2, 8); nk.build(b, under, 16); fur(b, nk, 1.0, 0.0, 0.0, 1.0, 4, 12, 0.2, 0.044, coat, 6, 0.06, 0.3, 0.8, back=True)
        hd = Hide([(0.24, -0.1, 0.13, 0.125), (0.235, -0.2, 0.138, 0.128), (0.175, -0.32, 0.1, 0.092), (0.135, -0.41, 0.082, 0.07)], 2.4, 12, lambda t, a: 0.07 * math.exp(-((t - 0.95) / 0.09) ** 2)); hd.build(b, lambda t, a: mix(coat, hexc('#d9b9a6'), clamp((t - 0.8) * 6)), 20)
        b.ellipsoid((0, 0.158, -0.468), (0.046, 0.03, 0.022), hexc('#4a3a3a'), 6, 10)
        for sx in (-1, 1): b.ellipsoid((sx * 0.022, 0.152, -0.486), (0.012, 0.008, 0.008), Ink, 4, 6)
        b.tube([(sx * 0.07, 0.1 + 0.025 * abs(sx) ** 2, -0.47 + 0.09 * abs(sx) ** 1.5) for sx in [i / 5 - 1 for i in range(11)]], 0.0048, hexc('#6a4a44'), 5)
        for r in range(3):
            for k in range(4): leaf(b, Vector(((k - 1.5) * 0.022, 0.085, -0.4 + 0.03 * r)), Vector((0, 0.1, -1)), Vector(((k - 1.5) * 0.12, -1, 0.12)).normalized(), 0.25 - 0.045 * r - 0.02 * abs(k - 1.5), 0.024, 0.02, shade(coat, -0.04 * r), None, 0.05)
        for sx in (-1, 1):
            horn(b, [(sx * 0.055, 0.31, -0.14), (sx * 0.075, 0.46, -0.15), (sx * 0.11, 0.6, -0.06), (sx * 0.15, 0.64, 0.1), (sx * 0.17, 0.57, 0.22)], 0.047, hornc, Dark, 11, 10, 0.3, 30)
            ear(b, (sx * 0.115, 0.27, -0.09), (sx, -0.25, 0.1), (0, 1, 0.2), 0.2, 0.05, coat, Pink, 0.5, 0.2, White); eye(b, (sx * 0.12, 0.248, -0.245), (sx, 0.1, -0.75), 0.042, hexc('#d79a3a'), dark(coat, 0.16), Ink, 1.0, True)
        for k in range(8): q = k / 7 - 0.5; leaf(b, Vector((q * 0.16, 0.345 - 0.1 * abs(q), -0.13)), Vector((q, 0.9, -0.5)).normalized(), Vector((q * 0.6, 0, -1)).normalized(), 0.14 * (0.8 + 0.4 * H1(k)), 0.026, 0.02, coat, None, -0.3, 0.3 * (H1(k, 1) - 0.5))
    for hx, hz in ((-0.15, -0.27), (0.15, -0.27), (-0.15, 0.27), (0.15, 0.27)):
        with b.push((hx, 0.48, hz)):
            b.lathe((0, 0, 0), [(0, 0.12), (0.085, 0.1), (0.11, 0), (0.1, -0.1), (0.066, -0.19), (0.055, -0.24), (0.064, -0.275), (0.05, -0.33), (0.052, -0.36), (0.064, -0.395)], coat, 12); hoof(b, -0.385, -0.48, 0.068, hexc('#4a3d3a'), -0.01)
            for r in range(3):
                for k in range(8): a = math.tau * (k + 0.5 * r) / 8; leaf(b, Vector((math.cos(a) * (0.105 - 0.012 * r), 0.03 - 0.075 * r, math.sin(a) * (0.105 - 0.012 * r))), Vector((math.cos(a), 0.1, math.sin(a))).normalized(), Vector((0, -1, 0)), 0.15, 0.04, 0.018, coat if (k + r) % 3 else under, None, 0.12)
    with b.push((0, 0.75, 0.42)):
        for k in range(7): a = (k - 3) * 0.32; leaf(b, Vector((0, 0.0, 0.0)), Vector((math.sin(a), 0.4, 0.6)).normalized(), Vector((math.sin(a) * 0.7, 0.75, 0.5)).normalized(), 0.17, 0.034, 0.025, coat, None, 0.2)

# ------------------------------------------------------------------ the dog (a husky)
def dog(b, collar=True):
    coat = hexc('#7f848f'); under = White; dk = hexc('#5b5f6a'); nose = hexc('#2f2729')
    def bel(a, lo, hi): k = clamp(min(a % 1 - lo, hi - a % 1) / 0.05); return k * k * (3 - 2 * k)
    with b.push((0, 0.35, 0)):
        h = Hide([(0.03, -0.27, 0.125, 0.14), (0.0, -0.14, 0.165, 0.18), (0.005, 0.03, 0.155, 0.16), (0.03, 0.17, 0.14, 0.142), (0.04, 0.28, 0.115, 0.12)], 2.3, 20); pat = lambda t, a: mix(mix(coat, dk, bel(a, 0.12, 0.38)), under, max(bel(a, 0.53, 0.97), clamp(1 - t / 0.16) * bel(a, 0.44, 1.06 - 0.0)))
        h.build(b, pat, 24); fur(b, h, 0.0, 1.1, -0.02, 0.52, 7, 9, 0.12, 0.034, pat, 1, 0.12, 0.3, 0.3); fur(b, h, 0.05, 1.0, -0.12, 0.0, 6, 3, 0.11, 0.03, pat, 2, 0.08, 0.3, 0.45); fur(b, h, 0.05, 1.0, 0.5, 0.62, 6, 3, 0.11, 0.03, pat, 3, 0.08, 0.3, 0.45)
        fur(b, h, -0.12, 0.14, 0.56, 0.94, 4, 7, 0.14, 0.034, under, 4, 0.12, 0.3, 0.9)
    with b.push((0, 0.42, -0.21)):
        nk = Hide([(-0.05, 0.08, 0.125, 0.13), (0.05, -0.02, 0.115, 0.118), (0.13, -0.09, 0.105, 0.108)], 2.2, 8); nk.build(b, lambda t, a: mix(coat, under, bel(a, 0.55, 0.95)), 18); fur(b, nk, 1.0, 0.0, 0, 1.0, 4, 11, 0.12, 0.032, lambda t, a: under if 0.5 < a % 1 < 1.0 else coat, 6, 0.14, 0.3, 0.5, back=True)
        hd = Hide([(0.215, -0.02, 0.125, 0.12), (0.235, -0.12, 0.165, 0.15), (0.222, -0.23, 0.158, 0.135), (0.19, -0.32, 0.105, 0.088)], 2.35, 14, lambda t, a: 0.035 * math.exp(-((t - 0.72) / 0.12) ** 2 - ((min(abs(a - 0.13), abs(a - 0.37))) / 0.05) ** 2) - 0.05 * math.exp(-((t - 0.8) / 0.12) ** 2 - ((a - 0.25) / 0.045) ** 2))
        def face(t, a):
            m = bel(a, 0.5, 1.0); brow = math.exp(-((t - 0.74) / 0.1) ** 2 - ((min(abs(a - 0.15), abs(a - 0.35))) / 0.035) ** 2); side = clamp((min(abs(a % 1 - 0.0), abs(a - 0.5), 1 - a % 1) < 0.1) * (t - 0.45) * 5); return mix(mix(coat, dk, bel(a, 0.18, 0.32)), under, clamp(max(m, brow * 1.6, side, clamp((t - 0.93) * 20))))
        hd.build(b, face, 26)
        mz = Hide([(0.172, -0.28, 0.098, 0.082), (0.162, -0.38, 0.08, 0.066), (0.158, -0.45, 0.064, 0.054)], 2.3, 8); mz.build(b, lambda t, a: mix(under, dk, 0.35 * bel(a, 0.2, 0.3)), 18); b.ellipsoid((0, 0.192, -0.496), (0.036, 0.026, 0.026), nose, 7, 12); b.ellipsoid((-0.01, 0.206, -0.51), (0.01, 0.005, 0.006), light(nose, 0.45), 4, 6)
        for sx in (-1, 1): b.ellipsoid((sx * 0.018, 0.188, -0.517), (0.009, 0.007, 0.006), Ink, 4, 6)
        b.tube([(0, 0.166, -0.508), (0, 0.142, -0.503)], 0.004, nose, 5)
        for sx in (-1, 1): b.tube([(0, 0.143, -0.503), (sx * 0.022, 0.13, -0.49), (sx * 0.045, 0.132, -0.46), (sx * 0.064, 0.148, -0.42), (sx * 0.075, 0.164, -0.39)], 0.0042, nose, 5)
        b.ellipsoid((0, 0.112, -0.452), (0.027, 0.012, 0.045), hexc('#e2747c'), 6, 10); b.sweep([(0, 0.104, -0.36), (0, 0.1, -0.44), (0, 0.108, -0.468)], [0.05, 0.043, 0.03], [0.018, 0.016, 0.012], under, 10)
        for sx in (-1, 1):
            eye(b, (sx * 0.083, 0.262, -0.318), (sx * 0.42, 0.12, -1), 0.036, hexc('#5fa8d8'), dk, Ink, 1.08); ear(b, (sx * 0.095, 0.325, -0.1), (sx * 0.22, 1, -0.02), (-sx, 0, 0), 0.19, 0.062, dk, Pink, 0.45, 0.0, under)
            for r in range(3):
                for k in range(4): leaf(b, Vector((sx * (0.142 - 0.008 * r), 0.25 - 0.045 * k, -0.2 + 0.05 * r)), Vector((sx, 0, -0.25)).normalized(), Vector((sx * 0.35, -0.55, 0.8)).normalized(), 0.1, 0.027, 0.014, under if k > 0 else coat, None, 0.3)
        for k in range(5): leaf(b, Vector(((k - 2) * 0.024, 0.375, -0.13)), Vector((0, 0.9, -0.4)).normalized(), Vector(((k - 2) * 0.2, 0.3, -1)).normalized(), 0.07, 0.02, 0.014, dk, None, 0.1)
        n = Vector((0, 0.82, -0.57)).normalized(); u = Vector((1, 0, 0)); bell(b, Vector((0, 0.055, -0.025)), n, u, n.cross(u) if n.cross(u).y < 0 else -n.cross(u), 0.128, hexc('#c4473a'), 0.016, 0.034)
    for hx, hz in ((-0.1, -0.19), (0.1, -0.19), (-0.1, 0.19), (0.1, 0.19)):
        with b.push((hx, 0.3, hz)):
            b.lathe((0, 0, 0), [(0, 0.08), (0.055, 0.064), (0.073, 0), (0.064, -0.09), (0.048, -0.165), (0.05, -0.2), (0.052, -0.24)], mix(coat, under, 0.55), 12); b.ellipsoid((0, -0.262, -0.02), (0.062, 0.038, 0.078), under, 8, 12)
            for k in range(4): b.ellipsoid(((k - 1.5) * 0.029, -0.268, -0.083 + 0.012 * abs(k - 1.5)), (0.0165, 0.024, 0.026), under, 6, 8); b.ellipsoid(((k - 1.5) * 0.03, -0.278, -0.108 + 0.012 * abs(k - 1.5)), (0.006, 0.006, 0.01), Dark, 4, 6)
            for k in range(4): leaf(b, Vector(((k - 1.5) * 0.02, -0.05 - 0.03 * k, 0.055)), Vector((0, 0, 1)), Vector((0, -1, 0.1)), 0.08, 0.022, 0.012, under, None, 0.35)
    with b.push((0, 0.45, 0.26)):
        path = [Vector(q) for q in smooth([(0, -0.02, -0.05), (0, 0.06, 0.07), (0, 0.18, 0.1), (0, 0.26, 0.02), (0, 0.22, -0.07)], 16)]; b.sweep(path, [0.035 + 0.02 * math.sin(math.pi * i / 16) for i in range(17)], [0.035 + 0.02 * math.sin(math.pi * i / 16) for i in range(17)], coat, 10)
        for i in range(1, 16):
            t_ = (path[i + 1] - path[i - 1]).normalized(); s = Vector((1, 0, 0)); u = t_.cross(s)
            for k in range(6):
                a = math.tau * (k + 0.5 * (i % 2)) / 6; n = (s * math.cos(a) + u * math.sin(a)).normalized(); leaf(b, path[i] + n * 0.03, n, t_, 0.13, 0.033, 0.016, mix(coat, under, clamp((i - 7) / 5 + 0.7 * (n.dot(Vector((0, 0.2, -1))) > 0.3))), None, 0.22, (H1(i * 7 + k) - 0.5) * 0.4)

# ------------------------------------------------------------------ the hen
def feathers(b, h, t0, t1, a0, a1, rows, cols, ln, w, col, seed=0, lift=0.14):
    """Rows of rounded feathers, each with a paler rim, from tail to neck so the front ones lie over the ones behind."""
    for r in range(rows):
        for c in range(cols):
            t = lerp(t0, t1, r / max(1, rows - 1)); a = lerp(a0, a1, (c + (0.5 if r % 2 else 0)) / max(1, cols - 0.5)); p, n, al = h.on(clamp(t), a); plume(b, p, n, al, ln, w, col(t, a) if callable(col) else col, lift)
def plume(b, p, n, way, ln, w, col, lift=0.14, edge=None):
    s = way.cross(n).normalized(); way = n.cross(s).normalized(); g = []; edge = edge or light(col, 0.2)
    for (t, k) in ((0.0, 0.5), (0.4, 0.95), (0.72, 1.0), (0.92, 0.66), (1.0, 0.16)):
        c = p + way * ln * t + n * (ln * lift * t + 0.002 - 0.004 * (1 - t)); g.append([c + s * w * k * q + n * (w * 0.22 * (1 - q * q)) for q in (-1, -0.55, 0, 0.55, 1)])
    grid(b, g, lambda i, j: edge if i >= 3 or j in (0, 4) else dark(col, 0.12) if j == 2 else shade(col, 0.04 * i - 0.06))
def hen(b, f=hexc('#c9793a')):
    comb = hexc('#d8392f'); leg_ = hexc('#e8a53a'); dk = dark(f, 0.35)
    with b.push((0, 0.29, 0)):
        h = Hide([(0.03, -0.13, 0.085, 0.1), (0.0, -0.06, 0.125, 0.135), (-0.005, 0.03, 0.14, 0.14), (0.03, 0.12, 0.1, 0.1), (0.075, 0.18, 0.05, 0.055)], 2.05, 16); h.build(b, dark(f, 0.1), 20)
        feathers(b, h, 0.86, 0.02, -0.18, 0.68, 7, 13, 0.075, 0.034, lambda t, a: shade(f, 0.12 * (0.5 - abs(a - 0.25)) + 0.05 * (H1(int(a * 99), int(t * 99)) - 0.5)), 1, 0.12)
        for sx in (-1, 1):                          # the wing: three rows of longer feathers on a raised shoulder
            with b.push((sx * 0.128, 0.015, -0.01), axis=(0, 0, 1), deg=sx * 8):
                b.ellipsoid((0, 0.01, 0.0), (0.03, 0.07, 0.1), f, 8, 12)
                for r, (z, y, ln, w, n_) in enumerate(((0.03, -0.045, 0.13, 0.022, 5), (0.0, -0.03, 0.095, 0.022, 5), (-0.045, -0.02, 0.07, 0.024, 4))):
                    for k in range(n_): plume(b, Vector((sx * (0.024 + 0.006 * r), y + k * 0.024, z)), Vector((sx, 0.12, 0)), Vector((0, -0.18 + 0.02 * k, 1)).normalized(), ln * (1 - 0.06 * k), w, dk if r == 0 else shade(f, -0.1 + 0.07 * r), 0.03)
        for k in range(9):                          # the tail: sickles arching up and over
            q = (k - 4) / 4; base = Vector((q * 0.035, 0.09, 0.165)); up_ = 0.24 - 0.05 * abs(q)
            pts = [base, base + Vector((q * 0.03, up_ * 0.5, 0.045)), base + Vector((q * 0.06, up_ * 0.92, 0.1)), base + Vector((q * 0.08, up_, 0.17)), base + Vector((q * 0.09, up_ * 0.86, 0.22))]
            b.sweep(pts, [0.016, 0.026, 0.028, 0.02, 0.0], [0.006, 0.007, 0.007, 0.005, 0.0], dk if k % 2 == 0 else dark(f, 0.2), 6)
    with b.push((0, 0.4, -0.13)):
        nk = Hide([(-0.07, 0.07, 0.085, 0.088), (0.0, 0.01, 0.062, 0.066), (0.065, -0.022, 0.066, 0.066), (0.1, -0.03, 0.045, 0.045)], 2.0, 10); nk.build(b, f, 16); feathers(b, nk, 0.05, 0.62, 0, 1, 1, 1, 0.01, 0.001, f)
        for r in range(4):
            for k in range(11): a = (k + 0.5 * (r % 2)) / 11; p, n, al = nk.on(0.68 - 0.17 * r, a); leaf(b, p, n, -al, 0.07, 0.016, 0.008, light(f, 0.14 - 0.05 * r), light(f, 0.3), 0.22)
        b.sweep([(0, 0.068, -0.085), (0, 0.062, -0.125), (0, 0.046, -0.152)], [0.026, 0.017, 0.0], [0.02, 0.014, 0.0], leg_, 8); b.sweep([(0, 0.05, -0.085), (0, 0.045, -0.125)], [0.018, 0.004], [0.008, 0.003], dark(leg_, 0.2), 8)
        for k in range(5): z = -0.082 + k * 0.026; hh = (0.034, 0.052, 0.06, 0.05, 0.034)[k]; b.sweep([(0, 0.105, z), (0, 0.105 + hh * 0.7, z + 0.002), (0, 0.105 + hh, z + 0.012)], [0.012, 0.011, 0.003], [0.017, 0.013, 0.003], comb, 8)
        for sx in (-1, 1): b.ellipsoid((sx * 0.014, 0.018, -0.088), (0.012, 0.032, 0.013), comb, 7, 8); b.ellipsoid((sx * 0.062, 0.05, -0.035), (0.007, 0.017, 0.012), light(comb, 0.6), 5, 8); b.ellipsoid((sx * 0.052, 0.078, -0.056), (0.014, 0.022, 0.024), mix(f, comb, 0.75), 6, 10); eye(b, (sx * 0.064, 0.082, -0.06), (sx, 0.05, -0.45), 0.0165, hexc('#e08a2a'), mix(f, comb, 0.5), Ink, 1.0)
    for sx in (-1, 1):
        with b.push((sx * 0.055, 0.17, 0.02)):
            b.lathe((0, 0, 0), [(0, 0.05), (0.04, 0.035), (0.046, 0.0), (0.03, -0.035), (0.014, -0.05)], f, 10)
            b.lathe((0, 0, 0), [(0.013, -0.04), (0.011, -0.06), (0.0125, -0.075), (0.0105, -0.09), (0.0125, -0.105), (0.0105, -0.12), (0.013, -0.15), (0, -0.16)], leg_, 8)
            for dx, dz, ln in ((-0.035, -0.055, 1), (0, -0.07, 1), (0.035, -0.055, 1), (0.0, 0.04, 1)): b.sweep([(0, -0.15, 0), (dx * 0.55, -0.153, dz * 0.55), (dx, -0.163, dz)], [0.0115, 0.0105, 0.007], [0.0105, 0.0095, 0.006], leg_, 7); b.sweep([(dx * 0.98, -0.16, dz * 0.98), (dx * 1.32, -0.169, dz * 1.32)], [0.006, 0.0], [0.006, 0.0], Dark, 6)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('AnimalLook', (9, 6, 6), (0.42, 0.62, 0.28), 'Grass'); AT = {'cow': (cow, 0, -2.2, 0), 'highland': (cow, 2, 0.1, 0), 'goat': (goat, None, 1.9, 0.0), 'dog': (dog, None, 1.2, 1.35), 'hen': (hen, None, 0.35, 1.5)}
    for nm, (fn, arg, x, z) in AT.items():
        if VIEW not in ('all', nm): continue
        b = FB()
        with b.push((0, 0, 0), yaw=0): fn(b, arg) if arg is not None else fn(b)
        b.build(nm, 0); print(nm, 'triangles', sum(len(f) - 2 for f in b.f))
        for o in sc.collection.objects:
            if o.type == 'MESH' and o.name.startswith(nm):
                for p in o.data.polygons: p.use_smooth = True
                if VIEW == 'all': o.location.x += x; o.location.y += z; o.rotation_euler.z += 0.62
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'all': ((-0.2, 0.3, 0.55), (0.3, 8.2, 2.4), 62), 'cow': ((0, 0.1, 0.9), (2.4, 4.4, 1.9), 60), 'highland': ((0, 0.1, 0.9), (2.4, 4.4, 1.9), 60), 'goat': ((0, 0.05, 0.75), (1.7, 3.0, 1.4), 60), 'dog': ((0, 0.05, 0.42), (1.1, 2.0, 0.95), 62), 'hen': ((0, 0.0, 0.32), (0.75, 1.1, 0.62), 62)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
