# The dwarves of Emberhold's halls: the game's own people (the same large soft head, eyes, locks: charlook.py), but sturdy: a
# head shorter, half as wide again, barrel-chested on short legs in great boots, thick arms and big hands, a broad jaw and a
# big nose. The men wear their beards (a plait, a fork, a spade, a stubbly round one), the women thick plaits of hair, both
# with rings of gold in them. Game metres, y up, facing -z. A design sketch: nothing in Scripts/ mirrors it yet.
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/dwarffolk.py -- OUT.png VIEW SAMPLES W H
#   (VIEW: pair, back, side, faces, folk (six of them and a villager for scale); several, comma separated: OUT_<view>.png)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'charlook.py').read().rsplit('if bpy.app.background:', 1)[0])
HUMAN_TK = TK; JAW = 0.12
def sx(y): t = clamp(y / B, -1, 1); return 1 + 0.02 * t - (JAW * t * t if t < 0 else 0)
GOLD, GOLDL, STEEL, STEELD, BRONZE = hexc('#e0a83c'), hexc('#f6cf6e'), hexc('#8d939d'), hexc('#5d626c'), hexc('#a8733e')
LEA, LEAD, LEAL = hexc('#7a4b2c'), hexc('#56341f'), hexc('#a3693d'); FUR, FURL = hexc('#8a6a4c'), hexc('#c9ab84'); LINEN = hexc('#efe3c6')
SKINS = [hexc('#efb68e'), hexc('#d99a6c'), hexc('#f4c8a4'), hexc('#a86a42'), hexc('#7d4a2e')]

# the trunk: (height over the hips, half width, half depth, squareness)
MAN = ((-0.085, 0.07, 0.06, 2.2), (-0.07, 0.15, 0.12, 2.4), (-0.03, 0.195, 0.155, 2.5), (0.05, 0.24, 0.2, 2.5), (0.13, 0.25, 0.208, 2.5), (0.22, 0.272, 0.2, 2.6), (0.285, 0.275, 0.182, 2.6), (0.325, 0.235, 0.15, 2.4), (0.35, 0.14, 0.112, 2.2), (0.372, 0.1, 0.09, 2.0), (0.445, 0.095, 0.088, 2.0))
WOMAN = ((-0.085, 0.07, 0.06, 2.2), (-0.07, 0.15, 0.12, 2.4), (-0.03, 0.195, 0.155, 2.5), (0.05, 0.215, 0.175, 2.4), (0.12, 0.197, 0.158, 2.4), (0.2, 0.216, 0.176, 2.5), (0.27, 0.218, 0.165, 2.5), (0.318, 0.188, 0.135, 2.4), (0.35, 0.12, 0.1, 2.2), (0.372, 0.082, 0.078, 2.0), (0.445, 0.078, 0.076, 2.0))
HIP, HEAD = 0.31, 0.612          # the hips over the floor, the head's middle over the hips

def curve(P_, n=14):
    """A smooth line through the points."""
    P_ = [Vector(p) for p in P_]; Q = [P_[0] * 2 - P_[1]] + P_ + [P_[-1] * 2 - P_[-2]]; o = []; m = len(P_) - 1
    for i in range(n + 1):
        u = min(i / n * m, m - 1e-6); k = int(u); t = u - k; a, b_, c, d = Q[k:k + 4]
        o.append(0.5 * ((2 * b_) + (c - a) * t + (2 * a - 5 * b_ + 4 * c - d) * t * t + (3 * b_ - a - 3 * c + d) * t ** 3))
    return o
def strand(b, P_, w, d, col, n=14, up=None, taper=0.55, root=0.75):
    """A thick lock of hair through the points: full in the middle, a pointed tip, darker down its grooves."""
    p = curve(P_, n); ws = []; ds = []
    for i in range(n + 1):
        t = i / n; k = lerp(root, 1, clamp(t / 0.25)) if t < 0.25 else (1 if t < taper else max(0.03, math.cos((t - taper) / (1 - taper) * math.pi / 2) ** 0.8)); ws.append(w * k); ds.append(d * k)
    g = []; m = len(p); S_ = 10
    for i in range(m):
        t = (p[min(m - 1, i + 1)] - p[max(0, i - 1)]).normalized(); u = Vector(up) if up else Vector((p[i].x, 0, p[i].z)); u = (u - t * u.dot(t)); u = u.normalized() if u.length > 1e-5 else Vector((0, 0, -1)); s = t.cross(u)
        g.append([p[i] + s * math.cos(math.tau * k / S_) * ws[i] + u * math.sin(math.tau * k / S_) * ds[i] * (1.12 if k % 5 == 2 or k % 5 == 3 else 0.92) for k in range(S_)])
    grid(b, g, lambda i, j: shade(col, 0.12 * math.sin(math.tau * j / S_) - 0.12 * i / m + 0.05 * math.sin(j * 2.5)), True)
def plait(b, P_, w, col, n=9, ring_at=(), tuft=0.07):
    """Three strands plaited along the points, a ring of gold where it says (0..1), a tuft under the last."""
    p = curve(P_, 40); L_ = sum((p[i + 1] - p[i]).length for i in range(40))
    def at(t): u = clamp(t) * 39.999; k = int(u); return p[k].lerp(p[k + 1], u - k), (p[k + 1] - p[k]).normalized()
    for k in range(n):
        t = (k + 0.5) / n; q, d = at(t); f = Vector((0, 0, -1)); f = (f - d * f.dot(d)).normalized(); s = d.cross(f); q2 = w * (1 - 0.32 * t); st = L_ / n
        for sg in (-1, 1):
            o = q + d * (st * 0.5 * (sg > 0)); a = o + s * sg * q2 * 0.95 - d * st * 0.55 - f * q2 * 0.1; m = o + s * sg * q2 * 0.42 + f * q2 * 0.62; e = o - s * sg * q2 * 0.35 + d * st * 0.62 + f * q2 * 0.25
            c = curve((a, m, e), 7); cs = [0.45, 0.75, 0.95, 1, 1, 0.9, 0.7, 0.4]; b.sweep(c, [q2 * 0.56 * v for v in cs], [q2 * 0.5 * v for v in cs], shade(col, 0.05 * sg + 0.05 * math.sin(k * 2.1)), 9)
        b.sphere(q, q2 * 0.72, dark(col, 0.28), 6, 9)
    e, d = at(1.0); r = w * 0.62
    for k in range(6):
        a = math.tau * k / 6; o = Vector((math.cos(a), 0, math.sin(a))) * r * 0.5; strand(b, (e - d * 0.02 + o * 0.7, e + d * tuft * 0.5 + o * 1.35, e + d * tuft + o * 0.5), r * 0.5, r * 0.42, shade(col, 0.08 * (k % 2) - 0.03), 7)
    for t in ring_at:
        q, d = at(t); k = 1 - 0.32 * t; band(b, q, d, w * k * 1.3, 0.044)
def band(b, q, d, r, h):
    """A ring of gold round a plait, its rims raised, a rune's stroke on it."""
    d = Vector(d).normalized(); x = d.cross(Vector((0, 0, 1))).normalized() if abs(d.z) < 0.9 else Vector((1, 0, 0)); y = d.cross(x); g = []
    for s, k in ((-0.5, 0.86), (-0.5, 1.1), (-0.3, 1.13), (-0.26, 1.03), (0.26, 1.03), (0.3, 1.13), (0.5, 1.1), (0.5, 0.86)): g.append([q + d * h * s + (x * math.cos(math.tau * j / 18) + y * math.sin(math.tau * j / 18)) * r * k for j in range(18)])
    grid(b, g, lambda i, j: GOLDL if i in (1, 2, 5, 6) else dark(GOLD, 0.08), True)

# ------------------------------------------------------------------ the face
def nose(b, skin, k=1.0):
    p, n = front(0, -0.062); c = mix(skin, hexc('#e06a50'), 0.26); b.ellipsoid(p + n * 0.012, (0.043 * k, 0.036 * k, 0.04 * k), c, 14, 18); p1, n1 = front(0, 0.0); b.sweep([p1 + n1 * -0.004, p + n * 0.012 + Vector((0, 0.02, 0))], [0.014 * k, 0.026 * k], [0.012 * k, 0.026 * k], mix(skin, c, 0.5), 10)
    for s in (-1, 1): p, n = front(s * 0.034 * k, -0.074); b.ellipsoid(p + n * 0.006, (0.021 * k, 0.018 * k, 0.021 * k), c, 9, 12)
def ears(b, skin, ring_=True):
    for s in (-1, 1):
        p, n = at_dir((s, -0.03, 0.14)); b.ellipsoid(p, (0.032, 0.062, 0.042), skin, 12, 16); b.ellipsoid(p + n * 0.02 + Vector((0, 0.002, -0.01)), (0.012, 0.038, 0.024), dark(skin, 0.16), 8, 12)
        if ring_: b.tube([p + Vector((s * 0.018, -0.062 + 0.02 * math.cos(a), 0.018 * math.sin(a))) for a in (math.tau * i / 12 for i in range(13))], 0.005, GOLD, 6, False)
def brows(b, col, w=0.02, y=0.092, angle=0.0):
    for s in (-1, 1):
        for k in range(4):
            t = k / 3; x0 = 0.05 + 0.1 * t * 0.8; p0, n0 = front(s * (x0 - 0.016), y + angle * (t - 0.5) + 0.012 * math.sin(math.pi * t) - 0.006); p1, n1 = front(s * (x0 + 0.045), y + angle * (t - 0.2) + 0.012 * math.sin(math.pi * min(1, t + 0.3)) - 0.004 * k)
            strand(b, (p0 + n0 * 0.006, p0.lerp(p1, 0.5) + n0 * 0.02, p1 + n1 * 0.007), w * (1 - 0.12 * k), 0.012, shade(col, 0.05 * (k % 2) - 0.02), 8, tuple(n0))
def freckles(b, skin):
    for k in range(14): s = 1 if k % 2 else -1; decal(b, (s * (0.05 + 0.13 * H1(k, 3)), -0.05 - 0.045 * H1(k, 4)), 0.0048, 0.0042, 0.0012, dark(mix(skin, hexc('#b5562c'), 0.45), 0.05), 0.0004, 8, 2)
def face(b, look):
    skin = look['skin']; w = look['sex'] == 'f'
    head(b, skin); ears(b, skin); nose(b, skin, 0.76 if w else 1.0)
    for s in (-1, 1):
        if look.get('stone'): decal(b, (s * EX, EY), 0.046, 0.05, 0.0, skin, 0.016); stroke(b, [(s * EX + 0.046 * math.cos(math.radians(a)), EY - 0.012 + 0.03 * math.sin(math.radians(a))) for a in range(200, 341, 14)], lambda t: 0.007, 0.016, dark(skin, 0.3), 0.008); continue
        eye(b, s, look['iris'], skin, hexc('#2a1a14') if w else dark(skin, 0.45), 0.039 if not w else 0.044, 0.05 if not w else 0.061); decal(b, (s * 0.175, -0.085), 0.046, 0.03, 0.0004, lambda r, a: mix(hexc('#ee7a66'), skin, r ** 1.4), 0.001)
    brows(b, look.get('brow', dark(look['hair'], 0.15)), 0.0135 if w else 0.021, 0.098 if w else 0.088, 0.0 if w else 0.004)
    if w:
        lip = hexc('#9c3b3a'); stroke(b, [(lerp(-0.055, 0.055, i / 12), -0.132 - 0.03 * math.sin(math.pi * i / 12)) for i in range(13)], lambda t: 0.0068 * (0.55 + 0.45 * math.sin(math.pi * t)), 0.005, lip)
        for s in (-1, 1): stroke(b, [(s * 0.057, -0.123), (s * 0.063, -0.13), (s * 0.062, -0.139)], lambda t: 0.0034, 0.003, dark(skin, 0.25))
        if look.get('freckles'): freckles(b, skin)

# ------------------------------------------------------------------ beards and hair (in the head's own frame)
def moustache(b, col, size=1.0, beads=True):
    for s in (-1, 1):
        for k, (dy, w) in enumerate(((0.0, 0.033), (0.012, 0.025), (-0.014, 0.026))):
            P_ = []
            for x, y, o in ((0.008, -0.103, 0.022), (0.06, -0.112, 0.048), (0.118, -0.138, 0.058), (0.155, -0.172, 0.068)): p, n = front(s * x * (0.92 + 0.16 * size), y + dy * (0.4 + x * 6)); P_.append(p + n * o)
            P_.append(P_[-1] + Vector((s * (0.042 + 0.006 * k), -0.018 - 0.012 * k, -0.012))); P_.append(P_[-1] + Vector((s * 0.03, 0.03 - 0.008 * k, 0.0))); P_.append(P_[-1] + Vector((s * -0.006, 0.03, 0.004)))
            strand(b, P_, w * size, 0.024 * size, shade(col, 0.07 - 0.05 * k), 16, None, 0.62, 0.6)
def beard(b, col, kind='plait'):
    """Thick locks from the cheeks and the lip down over the jaw, in layers over a full shape; what hangs is by its kind."""
    ln = {'plait': 0.13, 'fork': 0.12, 'spade': 0.26, 'round': 0.045}[kind]
    # the shape under it: a shell that leaves the cheeks and hangs before the chest
    R, N = 15, 36; g = []
    for i in range(R + 1):
        v = i / R; row = []
        for j in range(N + 1):
            u = j / N * 2 - 1; a = u * 1.72; top = lerp(-0.175, -0.01, sm3(abs(u), 0.3, 0.98)); low = -0.262; y = lerp(top, low, min(1, v / 0.55))
            if abs(a) < 1.35: p, n = front(math.sin(a) * A * 0.985, y)
            else: p, n = at_dir((math.sin(a) * 1.0, y / 0.27, -math.cos(a)))
            q = p + n * (0.008 + 0.055 * math.sin(math.pi * 0.5 * min(1, v / 0.4)))
            if v > 0.55: h = (v - 0.55) / 0.45; k = math.cos(u * math.pi / 2) ** 0.6; q = q + Vector((-q.x * (0.42 if kind != 'spade' else 0.3) * h * h, -(0.03 + ln * k) * h, (0.03 if kind != 'round' else 0.06) * h * h))
            row.append(q)
        g.append(row)
    grid(b, g, lambda i, j: dark(col, 0.24)); grid(b, [[Vector((p.x * 0.8, p.y, p.z * 0.4)) for p in g[-1]], g[-1]], lambda i, j: dark(col, 0.35))
    for row, (m, y0, y1, w) in enumerate(((17, -0.2, -0.04, 0.036), (15, -0.135, 0.0, 0.037), (12, -0.1, 0.03, 0.034))):
        for k in range(m):
            u = (k + 0.5 * (1 + (H1(k, row) - 0.5) * 0.5)) / m * 2 - 1; h = H1(k, 20 + row)
            a = u * 1.62; top = lerp(-0.2 + 0.012 * row, -0.02, sm3(abs(u), 0.3, 1.0)); x = math.sin(a) * A * 0.98
            P0 = front(x, top) if abs(a) < 1.3 else at_dir((math.sin(a), top / 0.27, -math.cos(a))); P1 = front(x * 0.98, (top - 0.262) / 2) if abs(a) < 1.3 else at_dir((math.sin(a), (top - 0.22) / 0.54, -math.cos(a))); lo = -0.25
            P2 = front(x * 0.9, lo); o = 0.052 + 0.012 * row; reach = (0.035 + (ln * (0.95 if kind == 'spade' else 0.62)) * math.cos(u * math.pi / 2) ** 0.7) * (0.8 + 0.4 * h) * (1.0 - 0.14 * row)
            q2 = P2[0] + P2[1] * 0.02; q2.z = min(q2.z, -0.16 * math.cos(a) - 0.05); q2 = q2 + Vector((0, 0, -0.035)); tip = q2 + Vector((-q2.x * (0.3 if kind == 'spade' else 0.45), -reach - 0.03, 0.012))
            strand(b, (P0[0] + P0[1] * 0.004, P1[0] + P1[1] * o, q2, tip), w * (0.9 + 0.25 * h), 0.026, shade(col, 0.11 * (h - 0.4) + 0.025 * row), 13)
    z = -0.262
    if kind == 'plait': plait(b, ((0, -0.265, z + 0.0), (0, -0.33, z - 0.03), (0.004, -0.42, z - 0.028), (0.0, -0.515, z - 0.01)), 0.062, light(col, 0.03), 6, (0.1, 0.86), 0.075)
    elif kind == 'fork':
        for s in (-1, 1): plait(b, ((s * 0.075, -0.255, z + 0.02), (s * 0.095, -0.33, z - 0.02), (s * 0.12, -0.41, z - 0.005), (s * 0.128, -0.48, z + 0.025)), 0.047, light(col, 0.03), 6, (0.12, 0.88), 0.06)
    elif kind == 'spade': 
        for s, x in ((-1, 0.05), (1, 0.05)): band(b, Vector((s * 0.12, -0.33, z - 0.03)), (0, 1, 0.1), 0.026, 0.028)
def sm3(x, a, b_): t = clamp((x - a) / (b_ - a)); return t * t * (3 - 2 * t)
def mane(b, col, long_=0.1, tilt=0.35):
    """A man's hair: thick locks swept back from the brow over the ears down to the collar."""
    g = []
    for i in range(20):
        row = []
        for j in range(64): ph = math.tau * j / 64; a = abs((ph + math.pi) % math.tau - math.pi); edge = lerp(0.98, 1.95, clamp((a - 0.6) / 1.0)); p, n = at_dir(over(ph, max(0.001, edge * i / 19), tilt)); row.append(p + n * lerp(0.05, 0.012, i / 19))
        g.append(row)
    grid(b, g, lambda i, j: dark(col, 0.22), True)
    for r, (m, w) in enumerate(((20, 0.055), (15, 0.052), (9, 0.045))):
        for k in range(m):
            ph = math.tau * (k + 0.5 * (r % 2)) / m + (H1(k, r) - 0.5) * 0.12; a = abs((ph + math.pi) % math.tau - math.pi); edge = lerp(1.0, 2.05, clamp((a - 0.55) / 0.95)) - 0.22 * r; s = 1 if math.sin(ph) > 0 else -1
            lock(b, ph, 0.08 + 0.1 * r, edge + (H1(k, 7 + r) - 0.5) * 0.12, w, 0.023, 0.045 + 0.007 * r, 0.03 + 0.006 * r, s * 0.4 * (a < 1.4), shade(col, (H1(k, 9 + r) - 0.45) * 0.17), 0.05 * long_ / 0.1 * H1(k, 12 + r) * (a > 1.3), 13, tilt)
def tresses(b, col, front_=True, crown_=True):
    """A woman's hair: parted in the middle, combed down to the sides, two thick plaits brought forward over the shoulders, a
    small one laid round the head for a crown."""
    g = []
    for i in range(20):
        row = []
        for j in range(64): ph = math.tau * j / 64; a = abs((ph + math.pi) % math.tau - math.pi); edge = lerp(0.88, 2.15, sm3(a, 0.25, 1.35)); p, n = at_dir(over(ph, max(0.001, edge * i / 19), 0.3)); row.append(p + n * lerp(0.05, 0.012, i / 19))
        g.append(row)
    grid(b, g, lambda i, j: dark(col, 0.2), True)
    for s in (-1, 1):
        for k in range(9):                       # from the parting over the brow and the ear
            t = k / 8; d0 = Vector((s * 0.05, 0.95 - 0.32 * (1 - t) ** 1.5, -0.62 + 1.15 * t)); d1 = Vector((s * (0.62 + 0.2 * t), 0.72 - 0.1 * t, -0.62 + 1.0 * t)); d2 = Vector((s * 0.98, 0.08, -0.34 + 0.62 * t)); d3 = Vector((s * 0.93, -0.52, 0.0 + 0.36 * t)); P_ = []
            for d, o in ((d0, 0.042), (d1, 0.054), (d2, 0.044), (d3, 0.028)): p, n = at_dir(d); P_.append(p + n * (o + 0.006 * (k % 2)))
            strand(b, P_, 0.05, 0.022, shade(col, (H1(k, 5) - 0.42) * 0.17), 15, None, 0.8, 0.12)
        for r in range(2):
            for k in range(8):                   # and down the back, each lock drawn round to the plait
                t = (k + 0.5 * r) / 8; P_ = []
                for d, o in (((s * 0.02, 0.9 - 1.15 * t, 0.35 + 0.65 * min(1, t * 2.2)), 0.03), ((s * 0.38, 0.72 - 1.15 * t, 0.62 + 0.3 * t), 0.05 + 0.008 * r), ((s * 0.8, 0.18 - 0.75 * t, 0.62), 0.05 + 0.008 * r), ((s * 0.92, -0.42 - 0.2 * t, 0.26), 0.03)): p, n = at_dir(d); P_.append(p + n * o)
                strand(b, P_, 0.058, 0.024, shade(col, (H1(k, 15 + r) - 0.42) * 0.17), 14, None, 0.85, 0.12)
        ph0, _ = at_dir((s * 0.9, -0.5, 0.12))
        plait(b, (ph0 + Vector((s * 0.03, 0.03, 0.0)), Vector((s * 0.262, -0.235, -0.03)), Vector((s * 0.222, -0.33, -0.185)), Vector((s * 0.165, -0.44, -0.248)), Vector((s * 0.15, -0.545, -0.235))), 0.064, light(col, 0.02), 9, (0.2, 0.93), 0.085)
    if crown_:
        P_ = []
        for k in range(13): a = math.pi * (k / 12); p, n = at_dir((math.cos(a) * 1.0, 0.12 + 0.86 * math.sin(a), -0.62 * math.sin(a) + 0.12)); P_.append(p + n * 0.066)
        for i in range(24):
            u = i / 24 * 12; k = int(u); q = P_[k].lerp(P_[min(12, k + 1)], u - k); d = (P_[min(12, k + 1)] - P_[k]).normalized(); n = q.normalized(); s_ = d.cross(n); sg = 1 if i % 2 else -1
            b.sweep(curve((q + s_ * sg * 0.034 - d * 0.03, q + s_ * sg * 0.012 + n * 0.022, q - s_ * sg * 0.02 + d * 0.036 + n * 0.004), 6), [0.012, 0.019, 0.022, 0.022, 0.021, 0.018, 0.011], [0.011, 0.017, 0.02, 0.02, 0.019, 0.016, 0.01], shade(col, 0.09 * (i % 2) + 0.02), 8)
def bun(b, col):
    p, n = at_dir((0, 0.75, 0.72))
    for k in range(9): a = math.tau * k / 9; x = Vector((math.cos(a), math.sin(a) * 0.7, -math.sin(a) * 0.7)); strand(b, (p + x * 0.1, p + x * 0.085 + n * 0.09, p + n * 0.13 + x * 0.015), 0.045, 0.034, shade(col, 0.12 * (k % 2) - 0.03), 9, tuple(n), 0.7)
    b.tube([p + n * 0.02 + Vector((math.cos(a), math.sin(a) * 0.7, -math.sin(a) * 0.7)) * 0.105 for a in (math.tau * i / 20 for i in range(21))], 0.013, GOLD, 8, False)

# ------------------------------------------------------------------ what they wear on the head
def hring(y, a, off): 
    k = max(0, 1 - (abs(y) / B) ** M) ** (E / M); ax, cz = A * sx(y), C * sz(y); sa, ca = math.sin(a), -math.cos(a); r = (k / (abs(sa / ax) ** E + abs(ca / cz) ** E)) ** (1 / E); return Vector((sa * (r + off), y, ca * (r + off)))
def helm(b, metal=STEEL, trim=GOLD, gem_=hexc('#c8402f'), lamp_=False):
    """A round helmet: a dome of plates between ribs, a riveted band, a nose guard; a miner's has a lantern on it."""
    y0 = 0.135; g = []; R = 14; N = 48
    for i in range(R + 1):
        t = i / R * math.pi / 2; row = []
        for j in range(N): p = hring(y0, math.tau * j / N, 0.075); row.append(Vector((p.x * math.cos(t) ** 0.86, y0 + math.sin(t) ** 1.12 * 0.3, p.z * math.cos(t) ** 0.86)))
        g.append(row)
    grid(b, g, lambda i, j: shade(metal, 0.08 * math.sin(j * 0.5) + 0.05 * (H1(j // 6, i // 4) - 0.5)), True)
    for q in (0, 12, 24, 36):
        P_ = [g[i][q] + Vector((g[i][q].x, 0.12, g[i][q].z)).normalized() * 0.006 for i in range(R + 1)]; b.sweep(P_, [0.03 - 0.012 * i / R for i in range(R + 1)], [0.012] * (R + 1), trim, 8, 3.2)
        for i in (3, 6, 9): b.sphere(P_[i] + Vector((g[i][q].x, 0.12, g[i][q].z)).normalized() * 0.012, 0.008, light(trim, 0.35), 5, 8)
    for off, y1, y2, c in ((0.082, 0.105, 0.165, trim),):
        prof = ((-0.02, y1), (off, y1 - 0.004), (off + 0.008, y1 + 0.008), (off + 0.002, y1 + 0.014), (off + 0.002, y2 - 0.014), (off + 0.008, y2 - 0.008), (off, y2), (0.03, y2)); grid(b, [[hring(clamp(y, -0.26, 0.26), math.tau * j / N, o) for j in range(N)] for o, y in prof], lambda i, j: light(c, 0.15) if i in (1, 2, 5, 6) else dark(c, 0.1), True)
        for j in range(16):
            if j: p = hring(0.135, math.tau * j / 16, off + 0.004); b.sphere(p, 0.0085, light(metal, 0.3), 5, 8)
    b.lathe((0, y0 + 0.285, 0), [(0.05, 0.0), (0.054, 0.012), (0.03, 0.026), (0.022, 0.034), (0.034, 0.05), (0.03, 0.066), (0.0, 0.08)], trim, 16)
    if lamp_:
        p = hring(0.14, 0, 0.09); p = Vector((0, 0.21, p.z + 0.012)); b.cyl(p + Vector((0, 0, 0.03)), p + Vector((0, 0, -0.035)), 0.05, 0.056, trim, 16); b.ellipsoid(p + Vector((0, 0, -0.036)), (0.042, 0.042, 0.02), hexc('#ffe7a3'), 8, 14)
    else:
        p = hring(0.135, 0, 0.09); q, n = front(0, 0.045); b.sweep([p, (p + q) / 2 + Vector((0, 0, -0.03)), q + n * 0.03], [0.026, 0.02, 0.013], [0.01, 0.01, 0.008], trim, 8, 3); b.lump(tuple(p + Vector((0, 0.004, -0.014))), (0.027, 0.03, 0.017), gem_, 3, 1, 0.0)
def circlet(b, gem_=hexc('#3fb0a0')):
    f = lambda a: 0.135 + 0.02 * math.cos(a) * 0 + 0.05 * abs(math.sin(a)) ** 2; P_ = [hring(f(a), a, 0.05 + 0.034 * abs(math.sin(a)) ** 0.6 + 0.02 * (math.cos(a) < 0)) for a in (math.tau * i / 48 for i in range(49))]; b.tube(P_, 0.0105, GOLD, 8, False)
    for i in range(-3, 4): a = i * 0.17; p = hring(f(a), a, 0.058 + 0.034 * abs(math.sin(a)) ** 0.6); b.lump(tuple(p + Vector((0, 0.012 if i else 0.004, 0))), ((0.017, 0.022, 0.012) if i else (0.027, 0.033, 0.016)), gem_ if i % 2 == 0 else GOLDL, 5 + i, 1, 0.0)
def kerchief(b, col, dots=LINEN):
    g = []; R = 13; N = 64
    for i in range(R + 1):
        row = []
        for j in range(N): ph = math.tau * j / N; a = abs((ph + math.pi) % math.tau - math.pi); edge = lerp(0.86, 1.85, sm3(a, 0.3, 1.6)); p, n = at_dir(over(ph, max(0.001, edge * i / R), 0.3)); row.append(p + n * (0.094 + 0.004 * math.sin(ph * 9) * i / R - (0.01 if i == R else 0)))
        g.append(row)
    grid(b, g, lambda i, j: shade(col, 0.05 * math.sin(math.tau * j / N * 9)) if i < R - 1 else light(col, 0.35), True)
    for k in range(34):
        ph = k * 2.4; th = 0.3 + 1.0 * H1(k, 2); a = abs((ph + math.pi) % math.tau - math.pi)
        if th > lerp(0.86, 1.85, sm3(a, 0.3, 1.6)) - 0.12: continue
        p, n = at_dir(over(ph, th, 0.3)); u = n.orthogonal().normalized(); v = n.cross(u); b._emit([p + n * 0.0985 + (u * math.cos(math.tau * q / 9) + v * math.sin(math.tau * q / 9)) * 0.013 for q in range(9)], [tuple(range(9))], dots, False)
    p, n = at_dir((0, -0.32, 1))
    for s in (-1, 1): b.sweep(curve((p + n * 0.08, p + n * 0.12 + Vector((s * 0.05, 0.02, 0)), p + n * 0.12 + Vector((s * 0.1, -0.05, 0))), 6), [0.014, 0.022, 0.03, 0.034, 0.034, 0.03, 0.016], [0.01] * 7, col, 8)

# ------------------------------------------------------------------ the body
def fur_collar(b, y, r, col, m=22, ln=0.075, rows=2, drop=0.0):
    """A thick fur over the shoulders: tufts over tufts."""
    for q in range(rows):
        for k in range(m):
            a = math.tau * (k + 0.5 * (q % 2)) / m + (H1(k, q) - 0.5) * 0.1; h = H1(k, 4 + q); p = tp(y - 0.0 + 0.012 * q, a, r * 0.3); o = Vector((p.x, 0, p.z)).normalized(); wide = 1 + 0.35 * abs(math.sin(a)); d = ln * (0.85 + 0.35 * h) * wide * (1 - 0.18 * q)
            strand(b, (p + Vector((0, 0.012, 0)) - o * 0.02, p + o * d * 0.55 + Vector((0, 0.018, 0)), p + o * d * 0.98 + Vector((0, -0.03 - drop, 0)), p + o * d * 1.02 + Vector((0, -0.07 - drop, 0))), 0.034, 0.02, shade(col, (h - 0.5) * 0.24 + 0.08 * q), 9, tuple(o + Vector((0, 0.8, 0))), 0.5)
def big_belt(b, y, h, col, gem_=None):
    g = [[tp(y + h * v, math.tau * j / 60, 0.016 * math.sqrt(max(0, 1 - (2 * abs(v)) ** 6)) + 0.004) for j in range(60)] for v in (-0.5, -0.44, -0.25, 0, 0.25, 0.44, 0.5)]; grid(b, g, lambda i, j: col, True)
    for s in (-1, 1): ring(b, y + s * h * 0.38, 0.021, 0.0028, light(col, 0.35))
    for j in range(5, 32): 
        a = math.tau * j / 36; p = tp(y, a, 0.019); b.sphere(p, 0.0085, GOLD, 5, 8)
    z = tp(y, 0, 0.018).z; w = h * 0.92
    b.round_box((0, y, z - 0.004), (w * 1.5, h * 1.42, 0.026), 0.011, GOLD); b.round_box((0, y, z - 0.012), (w * 1.18, h * 1.08, 0.022), 0.008, dark(GOLD, 0.32))
    # an anvil on it
    for c, s_ in (((0, y + h * 0.2, z - 0.022), (w * 0.86, h * 0.24, 0.014)), ((0, y + h * 0.0, z - 0.022), (w * 0.34, h * 0.26, 0.012)), ((0, y - h * 0.24, z - 0.022), (w * 0.62, h * 0.18, 0.014))): b.round_box(c, s_, 0.004, GOLDL, 2)
def apron(b, y0, y1, w, col, trim, hang):
    """A leather or linen front, from the chest down over the skirt; hang(y) is how far before the body it falls."""
    g = []; R = 16; N = 14
    for i in range(R + 1):
        t = i / R; y = lerp(y0, y1, t); ww = w * (0.62 + 0.38 * sm3(t, 0.05, 0.5)); row = []
        for j in range(N + 1): u = j / N * 2 - 1; p = tp(max(-0.03, y), u * ww, 0.014 + hang(y)); row.append(Vector((p.x * (1 + 0.05 * max(0, -y) * 4), y - 0.012 * (1 - u * u) * (i == R), p.z)))
        g.append(row)
    grid(b, g, lambda i, j: trim if i in (0, R - 1) or j in (0, N - 1) else shade(col, 0.05 * math.sin(j * 1.7) - 0.05 * i / R)); edge = g[0] + [r[-1] for r in g[1:]] + g[-1][::-1][1:] + [r[0] for r in g[::-1][1:]]; b.tube(edge, 0.006, dark(trim, 0.1), 6, False); return g
def knot_band(b, pts, w, col, off=0.004):
    """An interlaced band along a line of points: two threads that cross, gold beads in the eyes."""
    n = len(pts) - 1; U = Vector((0, 1, 0))
    for sg in (-1, 1): b.tube([p + U * sg * w * 0.38 * math.sin(i * math.pi / 3) + Vector((p.x, 0, p.z)).normalized() * (off + 0.002 * math.cos(i * math.pi / 3) * sg) for i, p in enumerate(pts)], w * 0.12, col, 5, False)
    for i in range(1, n, 3): b.sphere(pts[i] + Vector((pts[i].x, 0, pts[i].z)).normalized() * off, w * 0.1, GOLDL, 4, 6)
def arm(b, s, look, skin, sleeve, pitch=0.0, elbow=12.0, out=14.0, hold=None):
    """A thick arm: a rounded shoulder, a full sleeve gathered over a bracer of leather and bronze, a big hand. pitch: raised forward."""
    w = look['sex'] == 'f'; X_ = (0.292 if not w else 0.236); k = 1.12 if not w else 0.95
    with b.push((s * X_, 0.262, 0.0)):
        with b.push((0, 0, 0), axis=(1, 0, 0), deg=pitch):
            with b.push((0, 0, 0), axis=(0, 0, 1), deg=s * out):
                b.sphere((0, 0, 0), 0.092 * k, sleeve, 12, 18); b.lathe((0, 0, 0), [(0.092 * k, 0.0), (0.096 * k, -0.04), (0.09 * k, -0.075), (0.096 * k, -0.1), (0.088 * k, -0.13), (0.07 * k, -0.15)], sleeve, 20)
                if look.get('pauldron'):
                    for i, (r, y) in enumerate(((0.112, 0.012), (0.115, -0.03))): b.ellipsoid((s * 0.008, y, 0), (r * k, 0.085 * k, r * k), shade(look['pauldron'], -0.1 * i), 10, 18, 0.05); b.ring((s * 0.008, y + 0.005, 0), r * k, 0.0075, GOLD, 20)
                with b.push((0, -0.135, 0), axis=(1, 0, 0), deg=elbow):
                    b.sphere((0, 0, 0), 0.08 * k, sleeve, 10, 16); b.capsule((0, 0, 0), (0, -0.05, 0), 0.07 * k, sleeve, 14); b.lathe((0, 0, 0), [(0.075 * k, 0.0), (0.079 * k, -0.018), (0.07 * k, -0.035)], sleeve, 18)
                    if look.get('bare'): b.lathe((0, 0, 0), [(0.066 * k, -0.02), (0.072 * k, -0.06), (0.06 * k, -0.13)], skin, 18)
                    else:
                        b.lathe((0, 0, 0), [(0.06 * k, -0.02), (0.083 * k, -0.026), (0.085 * k, -0.036), (0.079 * k, -0.045), (0.072 * k, -0.108), (0.079 * k, -0.114), (0.08 * k, -0.126), (0.06 * k, -0.13)], look.get('bracer', LEA), 22)
                        for y, r in ((-0.034, 0.085), (-0.12, 0.08)): b.ring((0, y, 0), r * k, 0.0052, GOLD, 22)
                        for i in range(3): b.tube([(math.sin(a) * 0.081 * k, -0.055 - 0.02 * i + 0.007 * math.sin(a * 4), -math.cos(a) * 0.081 * k) for a in (math.tau * q / 24 for q in range(25))], 0.0036, dark(look.get('bracer', LEA), 0.35), 5, False)
                    with b.push((0, -0.128, 0)):
                        b.stack.append(b.xf @ Matrix.Scale(1.55 * (1 if not w else 0.86), 4)); fist(b, skin, s) if hold else hand(b, skin, s); b.stack.pop()
                        if hold: hold(b, s)
def fist(b, c, side):
    b.round_box((0, -0.04, -0.002), (0.056, 0.062, 0.078), 0.024, c, 3)
    for k in range(4): z = -0.03 + k * 0.02; b.capsule((side * 0.016, -0.066, z), (-side * 0.026, -0.058, z), 0.0128, c, 8); b.capsule((-side * 0.028, -0.058, z), (-side * 0.026, -0.034, z), 0.0118, c, 8)
    b.capsule((-side * 0.02, -0.02, -0.036), (-side * 0.034, -0.05, -0.03), 0.0135, c, 8)
def hammer(b, s, ln=0.56):
    """A smith's hammer, its haft along the fist."""
    with b.push((-s * 0.006, -0.07, 0)):
        b.cyl((0, 0, 0.2), (0, 0, -ln + 0.12), 0.017, 0.019, LEAL, 10); b.cyl((0, 0, 0.13), (0, 0, 0.21), 0.022, 0.022, LEAD, 10); b.sphere((0, 0, 0.215), 0.025, GOLD, 6, 10); z = -ln + 0.1
        b.round_box((0, 0.0, z), (0.1, 0.2, 0.1), 0.016, STEEL); b.round_box((0, 0.112, z), (0.125, 0.045, 0.125), 0.012, STEELD); b.round_box((0, -0.112, z), (0.125, 0.045, 0.125), 0.012, STEELD); b.round_box((0, 0, z), (0.112, 0.055, 0.112), 0.008, GOLD)
def pick(b, s, ln=0.62):
    with b.push((-s * 0.006, -0.07, 0)):
        b.cyl((0, 0, 0.24), (0, 0, -ln + 0.2), 0.016, 0.02, LEAL, 10); z = -ln + 0.22; P_ = [Vector((0, 0.24 * u, z + 0.07 * u * u)) for u in (-1, -0.6, -0.2, 0.2, 0.6, 1)]; b.sweep(P_, [0.006, 0.02, 0.028, 0.028, 0.02, 0.006], [0.008, 0.022, 0.03, 0.03, 0.022, 0.008], STEEL, 8, 3); b.round_box((0, 0, z), (0.07, 0.075, 0.08), 0.012, BRONZE)
def tankard(b, s):
    with b.push((-s * 0.03, -0.06, -0.075), axis=(1, 0, 0), deg=0):
        b.stack.append(b.xf @ Matrix.Rotation(math.radians(80), 4, 'X')); b.lathe((0, 0, 0), [(0, -0.075), (0.058, -0.075), (0.062, -0.06), (0.054, 0.06), (0.058, 0.075), (0.048, 0.075), (0.046, 0.05), (0, 0.05)], LEAL, 14)
        for y in (-0.05, 0.045): b.lathe((0, 0, 0), [(0.056, y - 0.01), (0.064, y - 0.008), (0.064, y + 0.008), (0.054, y + 0.01)], GOLD, 14)
        for k in range(8): a = k * 2.4; b.sphere((0.026 * math.cos(a), 0.078, 0.026 * math.sin(a)), 0.021, P.White, 6, 8)
        b.stack.pop()
def great_boot(b, s, col, cuff, k=1.3, swing=0.0):
    """charlook's boot, larger, with a cap of iron on its toe and fur round its top."""
    with b.push((0, 0, 0), axis=(1, 0, 0), deg=swing):
        b.stack.append(b.xf @ Matrix.Diagonal((k * 1.08, 1.0, k * 1.02, 1))); boot(b, col, s)
        g = []
        for i in range(8):
            t = i / 7; z = lerp(-0.118, -0.17, math.sin(t * math.pi / 2)); r = 0.077 * math.cos(t * math.pi / 2) ** 0.6; g.append([Vector((math.cos(a) * r, 0.008 + max(0, math.sin(a)) * 0.07 * (0.45 + 0.55 * math.cos(t * math.pi / 2)), z)) for a in (math.pi * j / 16 for j in range(17))])
        grid(b, g, lambda i, j: shade(STEELD, 0.05 * math.sin(j))); 
        for j in range(1, 8): a = math.pi * j / 8; b.sphere((math.cos(a) * 0.08, 0.01 + math.sin(a) * 0.072, -0.12), 0.006, GOLD, 4, 6)
        b.stack.pop()
        for q in range(2):
            for j in range(14): a = math.tau * (j + 0.5 * q) / 14; o = Vector((math.cos(a), 0, math.sin(a))); strand(b, (o * 0.08 + Vector((0, 0.178 + 0.01 * q, 0)), o * 0.112 + Vector((0, 0.176, 0)), o * 0.116 + Vector((0, 0.128 - 0.012 * H1(j, q), 0))), 0.026, 0.017, shade(cuff, (H1(j, 5 + q) - 0.5) * 0.24), 7, tuple(o + Vector((0, 0.6, 0))), 0.5)

def dwarf(b, look, arms=((0, 14, 14, None), (0, 14, 14, None)), stride=0.0):
    """One of them, standing at the origin, facing -z. arms: (pitch, elbow, out, held) for the left (x < 0) and the right."""
    global TK, JAW
    w = look['sex'] == 'f'; keep_ = TK, JAW; TK = WOMAN if w else MAN; JAW = 0.075 if w else 0.035; skin = look['skin']; main, second = look['main'], look['second']; hipx = 0.118
    with b.push((0, HIP, 0)):
        torso(b, main, look['pants'])
        if w: g = skirt(b, 0.055, -0.165, 1.28, main, 11, 0.045, second)
        else: g = skirt(b, 0.055, -0.115, 1.2, main, 9, 0.04, second)
        if look.get('vest'):          # a jerkin of leather or scales, open down the front, studded
            v = look['vest']; g = [[tp(lerp(0.03, 0.33, i / 14), lerp(0.24, math.tau - 0.24, j / 60), 0.012) for j in range(61)] for i in range(15)]; grid(b, g, lambda i, j: shade(v, 0.07 * ((i + j // 3) % 2) - 0.03))
            for e in (0, 60): b.tube([r[e] + Vector((0, 0, -0.002)) for r in g], 0.0075, dark(v, 0.25), 6)
            for i in range(2, 14, 3):
                for j in range(3, 60, 6): p = g[i][j]; b.sphere(p + Vector((p.x, 0, p.z)).normalized() * 0.003, 0.0065, GOLD, 4, 7)
        if look.get('apron'): ap = apron(b, 0.26 if not w else 0.27, -0.1 if not w else -0.15, 0.62, look['apron'], look.get('apron_trim', dark(look['apron'], 0.2)), lambda y: 0.02 + 0.42 * max(0, 0.05 - y)); knot_band(b, [ap[13][j] for j in range(1, 14)], 0.026, look.get('knot', GOLD), 0.006)
        big_belt(b, 0.062, 0.062 if not w else 0.052, look.get('belt', LEAD))
        # what hangs from the belt: a pouch, keys or a small mallet
        with b.push(tp(0.03, 1.2, 0.035), yaw=-68): b.round_box((0, -0.03, 0), (0.09, 0.09, 0.05), 0.02, LEA); b.round_box((0, -0.008, -0.004), (0.096, 0.055, 0.054), 0.015, dark(LEA, 0.18)); b.sphere((0, -0.034, -0.034), 0.0095, GOLD, 6, 10)
        if look.get('collar'): fur_collar(b, 0.305 if not w else 0.3, 0.05, look['collar'], 26, 0.115 if not w else 0.092, 3)
        else: ring(b, 0.342, 0.012, 0.02, second)
        b.cyl((0, 0.3, 0), (0, 0.42, 0), 0.098 if not w else 0.08, 0.095 if not w else 0.078, skin, 16)
        for s, (pitch, elbow, out, hold) in zip((-1, 1), arms): arm(b, s, look, skin, look.get('sleeve', second), pitch, elbow, out, hold)
        with b.push((0, HEAD, -0.012)):
            face(b, look); h = look['hair']; hat = look.get('hat')
            if w: 
                if look.get('do') == 'bun': tresses_short(b, h); bun(b, h)
                else: tresses(b, h, True, hat is None or hat == 'circlet')
            elif look.get('bald'): fringe(b, h)
            else: mane(b, h)
            if not w: beard(b, h, look['beard']); moustache(b, light(h, 0.05), look.get('tache', 1.0))
            if hat == 'helm': helm(b, look.get('metal', STEEL), GOLD, look.get('gem', hexc('#c8402f')))
            elif hat == 'miner': helm(b, look.get('metal', BRONZE), STEELD, lamp_=True)
            elif hat == 'circlet': circlet(b, look.get('gem', hexc('#3fb0a0')))
            elif hat == 'kerchief': kerchief(b, look.get('hatc', main))
    for s in (-1, 1):
        with b.push((s * hipx, HIP, 0), axis=(1, 0, 0), deg=s * stride):
            b.lathe((0, 0, 0), [(0.1, 0.02), (0.112, -0.03), (0.108, -0.07), (0.092, -0.12)], look['pants'], 18)
            with b.push((0, -HIP + 0.012, 0)): great_boot(b, s, look.get('boots', LEA), look.get('cuff', FUR))
    TK, JAW = keep_
def tresses_short(b, col):
    for s in (-1, 1): pass
    mane(b, col, 0.02, 0.3)
def fringe(b, col):
    """A bald crown, thick locks round the sides and the back."""
    for r in range(3):
        for k in range(17): ph = lerp(1.15, math.tau - 1.15, k / 16) + (H1(k, r) - 0.5) * 0.1; lock(b, ph, 1.12 + 0.12 * r, 2.0 + 0.1 * H1(k, 3) - 0.1 * r, 0.05, 0.026, 0.02, 0.045, 0.0, shade(col, (H1(k, 8 + r) - 0.45) * 0.17), 0.05 * H1(k, 6), 11, 0.35)

LOOKS = {
    'smith': dict(sex='m', skin=SKINS[0], hair=hexc('#b4531f'), iris=hexc('#5a7f8c'), beard='plait', main=hexc('#2f5d6b'), second=hexc('#d9a441'), sleeve=hexc('#2f5d6b'), pants=hexc('#4a3a30'), vest=hexc('#6d4527'), collar=FUR, hat='helm'),
    'brewer': dict(sex='f', skin=SKINS[2], hair=hexc('#c9702b'), iris=hexc('#4f8a57'), freckles=True, main=hexc('#9c3a34'), second=hexc('#e3b04b'), sleeve=LINEN, pants=hexc('#5a3a2c'), apron=hexc('#3f5a4c'), apron_trim=hexc('#e3b04b'), knot=GOLDL, collar=FURL, cuff=FURL, hat='circlet'),
    'miner': dict(sex='m', skin=SKINS[1], hair=hexc('#3a2a22'), iris=hexc('#6b4a2a'), beard='fork', main=hexc('#b5722c'), second=hexc('#efe0ba'), sleeve=hexc('#efe0ba'), pants=hexc('#3f4650'), vest=hexc('#4d5560'), hat='miner', metal=BRONZE),
    'elder': dict(sex='m', skin=SKINS[2], hair=hexc('#e9e6df'), iris=hexc('#5b7fb0'), beard='spade', bald=True, tache=1.12, main=hexc('#54407c'), second=hexc('#e0b04a'), pants=hexc('#3a3040'), collar=hexc('#d8d2c4'), cuff=hexc('#d8d2c4')),
    'warden': dict(sex='f', skin=SKINS[3], hair=hexc('#2b2026'), iris=hexc('#8a5a2a'), main=hexc('#5b6f3c'), second=hexc('#d8a23c'), sleeve=hexc('#5b6f3c'), pants=hexc('#443a30'), vest=hexc('#7f8792'), pauldron=STEEL, collar=None, hat='helm', gem=hexc('#3a9bd0')),
    'baker': dict(sex='f', skin=SKINS[0], hair=hexc('#e0b15a'), iris=hexc('#4f86a8'), freckles=True, main=hexc('#3f6f94'), second=LINEN, sleeve=LINEN, pants=hexc('#4a3a30'), apron=hexc('#efe3c6'), apron_trim=hexc('#c8503c'), knot=hexc('#c8503c'), hat='kerchief', hatc=hexc('#c8503c'), bare=True),
}
def folk_material(name='Toon'):
    m = bpy.data.materials.get(name)
    if m: b_ = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b_.inputs['Roughness'].default_value = 0.62
def smooth_all(sc):
    for o in sc.collection.objects:
        if o.type == 'MESH':
            for p in o.data.polygons: p.use_smooth = True
def gpu(sc):
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
        for d in pr.devices: d.use = d.type == 'OPTIX'
        sc.cycles.device = 'GPU'
    except Exception as e: print('no gpu:', e)

if bpy.app.background and globals().get('FOLK_MAIN', True):
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); VS = VIEW.split(',')
    sc = sketch_scene('DwarfFolk', (14, 14, 14), (0.30, 0.265, 0.235), 'Hall'); O = {}
    def put(name, x, yaw=0, fn=None, **kw):
        b = FB(); (fn or (lambda q: dwarf(q, LOOKS[name], **kw)))(b); o = b.build(name, 0, 0, sc) if False else b.build(name, x); o.rotation_euler = (0, 0, math.radians(yaw)); O[name] = o; print(name, sum(len(f) - 2 for f in b.f), 'triangles'); return o
    six = 'folk' in VS
    put('smith', -0.46, 6, arms=((-8, 26, 16, None), (-22, 44, 20, lambda b, s: hammer(b, s, 0.5)))); put('brewer', 0.46, -6, arms=((6, 78, 14, tankard), (-4, 22, 15, None)))
    if six:
        O['smith'].location.x = -0.5; O['brewer'].location.x = 0.5
        put('miner', -1.55, 8, arms=((0, 18, 15, None), (2, 58, 18, pick)), stride=0); put('elder', 1.55, -6, arms=((0, 26, 14, None), (0, 26, 14, None))); put('warden', -2.6, 12, arms=((0, 14, 15, None), (0, 14, 15, None))); put('baker', 2.6, -10, arms=((0, 30, 14, None), (0, 30, 14, None)))
        put('villager', 3.75, -14, person)
    folk_material(); smooth_all(sc)
    sun = next(o for o in sc.collection.objects if o.type == 'LIGHT'); sun.data.energy = 2.3; sun.data.color = (1, 0.9, 0.76); sun.data.angle = 0.2; sun.rotation_euler = (math.radians(48), 0, math.radians(-32 + 180 * 0))
    def area(at, to, col, e, size): l = bpy.data.lights.new('A', 'AREA'); l.energy = e; l.color = col; l.size = size; o = bpy.data.objects.new('A', l); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    area((-3.4, -2.2, 2.6), (0, 0, 0.7), (1.0, 0.55, 0.24), 130, 1.6); area((3.2, -2.4, 2.8), (0, 0, 0.7), (0.62, 0.8, 1.0), 45, 2.4); area((2.6, 3.4, 3.0), (0, 0, 0.8), (1.0, 0.72, 0.42), 150, 1.8)
    bg = next(n for n in sc.world.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.36, 0.33, 0.33, 1); bg.inputs[1].default_value = 0.8
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    sc.render.engine = 'CYCLES'; gpu(sc); sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
    for v in VS:
        # (Blender: x, -z, y; they face +y here)
        at, frm, ln = {'pair': ((0, 0, 0.68), (0.25, 4.4, 1.0), 62), 'back': ((0, 0, 0.68), (-0.6, -4.4, 1.25), 62), 'side': ((0, 0, 0.62), (4.2, 1.4, 1.0), 72), 'faces': ((0, 0, 0.86), (0.1, 3.3, 1.0), 88), 'folk': ((0.6, 0, 0.66), (0.6, 8.6, 1.7), 42)}[v]
        co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln; sc.render.filepath = OUT if len(VS) == 1 else OUT.replace('.png', '_%s.png' % v); bpy.ops.render.render(write_still=True, scene=sc.name)
