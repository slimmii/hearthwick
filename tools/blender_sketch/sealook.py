# The sea floor's garden close by (game metres, y up): kelp with ruffled fronds on floats, staghorn, plate corals in whorls,
# a brain coral with its winding grooves, ribbed tube sponges, a sea fan that branches, soft coral trees, anemones, sea
# grass, boulders the reef has grown over, and bommies: whole gardens on one rock. Ports to Scripts/SeaLife/
# SeaGardenMeshes.cs and SeaGardenMeshes.Reef.cs.
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/sealook.py -- OUT.png VIEW SAMPLES W H   (VIEW: garden, bommie, kelp)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'trainlook.py').read().rsplit('if bpy.app.background:', 1)[0])
UP = V(0, 1, 0)
def D(a): return V(math.cos(a), 0, math.sin(a))
CORAL = [hexc(c) for c in ('#f2806b', '#f5a25a', '#e85f86', '#c86fd0', '#6f8fe8', '#f2c65a')]
FAN = [hexc(c) for c in ('#9a58c0', '#e0567a', '#f09a4a', '#5a7fd8')]; SOFT = [hexc(c) for c in ('#e88cc0', '#7fd0a8', '#f0b070', '#a88cf0')]
Pale = hexc('#fff0e4'); RockC = hexc('#7f8f97'); Pink = hexc('#b07f96'); Weed = hexc('#6f9a58'); WeedD = hexc('#4b7a4a')

def ribbon(b, pts, side, w, cup, ruffle, col, tip, seed, edge=None):
    """A leaf along pts: two halves folded on its rib, its edges ruffled; both sides are seen."""
    n = len(pts) - 1; rows = []
    for i, p in enumerate(pts):
        t = i / n; ww = w * min(1, 1.9 * math.sin(math.pi * min(1, t * 0.86 + 0.1)) ** 0.8) if t < 1 else 0; tg = (Vector(pts[min(n, i + 1)]) - Vector(pts[max(0, i - 1)])).normalized(); up = side.cross(tg).normalized()
        r0, r1 = (math.sin(i * 2.3 + seed) * ruffle * ww), (math.sin(i * 2.1 + seed * 1.7 + 2) * ruffle * ww)
        rows.append((Vector(p) - side * ww + up * (cup * ww + r0), Vector(p), Vector(p) + side * ww + up * (cup * ww + r1)))
    for i in range(n):
        c0 = mix(col, tip, i / n); 
        for j in (0, 1):
            q = [rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]]; c = shade(c0, 0.07 if j else -0.07)
            b.quad(*q, c)
def frond_pts(foot, out, ln, lift, droop, n):
    """A leaf's line: out and up from its foot, then hanging over."""
    return [Vector(foot) + out * ln * math.sin(t * 1.35) * 0.86 + UP * ln * (lift * t - droop * t * t) for t in (i / n for i in range(n + 1))]

def kelp(b, seed, h=6.0, col=hexc('#5c8f3c')):
    """Giant kelp: three stalks winding up round each other, long blades on floats that hang over and trail, a crown of them at the top."""
    tip = hexc('#b4bc58')
    for s in range(3):
        a = math.tau * s / 3 + 0.5; hh = h * (0.68 + 0.32 * H(seed, s)); n = 10; P_ = []
        for i in range(n + 1): t = i / n; P_.append(D(a) * (0.1 + 0.1 * t) + UP * hh * t + D(a + t * 6.5) * (0.17 * math.sin(t * 3)))
        r = [0.034 * (1 - 0.72 * i / n) for i in range(n + 1)]; b.sweep(P_, r, r, dark(col, 0.3), 4)
        m = round(hh / 0.3)
        for k in range(m):
            t = (k + 1.2) / (m + 0.4); f = t * n; i = min(int(f), n - 1); p = P_[i].lerp(P_[i + 1], f - i); q = a + k * 2.4; o = D(q); ln = (1.45 - 0.35 * t) * (0.75 + 0.4 * H(seed + s, k)) * (0.6 if k < 2 else 1)
            c = shade(col, (H(seed + 9, k + s * 40) - 0.5) * 0.24)
            b.lump(tuple(p + o * 0.08 + UP * 0.04), (0.036, 0.055, 0.036), mix(col, tip, 0.6), k, -1, 0); ribbon(b, frond_pts(p + o * 0.1 + UP * 0.07, o, ln, 0.75, 1.25 - 0.75 * t, 4), UP.cross(o).normalized(), 0.13, 0.25, 0.4, c, tip, k + s)
        for k in range(5): o = D(k * 1.26 + s); ribbon(b, frond_pts(P_[-1], o, 1.35, 0.8, 0.5, 4), UP.cross(o).normalized(), 0.12, 0.25, 0.4, mix(col, tip, 0.5), light(tip, 0.15), k)
    for k in range(9): o = D(k * 0.7 + 0.2); b.sweep([UP * 0.13, o * 0.18 + UP * 0.09, o * 0.34 - UP * 0.04], [0.034, 0.028, 0.012], [0.034, 0.028, 0.012], dark(col, 0.4), 3)

def staghorn(b, seed, col, s=1.0):
    def fork(p, d, l, r, n, sd):
        q = p + d * l; m = p.lerp(q, 0.5) + V(H(sd, 1) - 0.5, 0, H(sd, 2) - 0.5) * 0.07 * s
        rr = [r, r * 0.88, r * (0.76 if n else 0.55)]; b.sweep([p, m, q], rr, rr, shade(col, (H(sd, 4) - 0.5) * 0.12), 5)
        if n == 0:
            b.lump(tuple(q + d * r * 0.2), (r * 0.66,) * 3, Pale, 1, -1, 0); return
        for k in range(2 if n == 1 else 3): a = math.tau * k / (2 if n == 1 else 3) + H(sd, 3) * 6; fork(q - d * 0.02 * s, (d * 0.7 + D(a) * 0.62 + UP * 0.3).normalized(), l * 0.72, r * 0.76, n - 1, sd * 7 + k + 1)
    b.lump((0, 0.02 * s, 0), (0.2 * s, 0.1 * s, 0.2 * s), dark(col, 0.15), seed, 0, 0.2)
    for k in range(5): a = math.tau * k / 5 + 0.4; fork(D(a) * 0.05 * s, (UP + D(a) * 0.62).normalized(), (0.22 + 0.1 * H(seed, k)) * s, 0.058 * s, 2 if k % 2 else 1, seed * 100 + k)

def plates(b, seed, col, s=1.0):
    """Plate coral: thin saucers of wavy rims, one over the other round a foot."""
    b.sweep([V(0, -0.05, 0), V(0.03, 0.3, 0.02) * s, V(0, 0.75, 0) * s], [0.16 * s, 0.1 * s, 0.08 * s], [0.16 * s, 0.1 * s, 0.08 * s], dark(col, 0.35), 7)
    for k in range(5):
        a = k * 2.2 + seed; r = (0.62 - 0.085 * k) * s; c = D(a) * r * 0.32 + UP * (0.16 + 0.15 * k) * s; M = 18; rows = []
        for (rr, y) in ((0.12, -0.06), (0.55, -0.01), (0.9, 0.055), (1.0, 0.09), (0.95, 0.105), (0.55, 0.035), (0.0, 0.0)):
            rows.append([c + D(math.tau * j / M) * r * rr * (1 + 0.12 * math.sin(j * 1.7 + k) * rr) + UP * (y * 1.6 + 0.045 * rr * rr * math.sin(math.tau * j / M * 4 + k)) * s for j in range(M)])
        for i in range(len(rows) - 1):
            cc = dark(col, 0.35) if i < 2 else Pale if i in (2, 3) else shade(col, 0.04)
            for j in range(M): b.quad(rows[i][j], rows[i][(j + 1) % M], rows[i + 1][(j + 1) % M], rows[i + 1][j], cc if i != 5 or j % 2 else shade(col, -0.1))

def brain(b, seed, col, s=1.0):
    R_, M = 14, 26; g = []
    for i in range(R_ + 1):
        row = []
        for j in range(M):
            th = i / R_ * 1.75; a = math.tau * j / M; d = V(math.sin(th) * math.cos(a), math.cos(th), math.sin(th) * math.sin(a))
            m = math.sin(d.x * 11 + 2.6 * math.sin(d.z * 5 + seed)) * math.sin(d.z * 10 + 2.2 * math.sin(d.y * 6 + d.x * 4)); k = 1 + 0.055 * (1 if m > 0.1 else -1 if m < -0.1 else m * 10)
            row.append((V(d.x * 0.44, d.y * 0.36 + 0.02, d.z * 0.42) * s * k, m))
        g.append(row)
    for i in range(R_):
        for j in range(M):
            q = [g[i][j], g[i][(j + 1) % M], g[i + 1][(j + 1) % M], g[i + 1][j]]; m = sum(x[1] for x in q) / 4
            b.quad(*[x[0] for x in q], shade(col, 0.1 if m > 0.1 else -0.28 if m < -0.1 else -0.08))

def tubes(b, seed, col, s=1.0, n=6):
    for k in range(n):
        a = math.tau * k / n + H(seed, k) * 0.6; h = (0.32 + 0.62 * H(seed + 1, k)) * s; r = (0.085 + 0.04 * H(seed + 2, k)) * s; f = D(a) * 0.13 * s; lean = D(a) * h * 0.22; M = 10; rows = []
        for (t, q) in ((0, 0.7), (0.3, 0.95), (0.55, 0.88), (0.8, 1.05), (0.96, 1.3), (1.0, 1.22), (0.94, 0.95), (0.6, 0.6)): rows.append([f + lean * t * t + UP * h * t + D(math.tau * j / M) * r * q * (1.06 if j % 2 else 0.94) for j in range(M)])
        for i in range(7):
            for j in range(M): b.quad(rows[i][j], rows[i][(j + 1) % M], rows[i + 1][(j + 1) % M], rows[i + 1][j], light(col, 0.35) if i == 4 else dark(col, 0.6) if i > 4 else shade(col, -0.18 + 0.07 * i + (0.05 if j % 2 else 0)))

def fan(b, seed, col, s=1.0):
    """A sea fan: it forks and forks again in one plane until it fills its outline, bent a little by the current."""
    bend = lambda x, y: V(x * s, y * s, (0.1 * math.sin(y * 2.2) - 0.16 * x * x) * s)
    def grow(x, y, a, l, r, n, sd):
        if n < 0: return
        x1, y1 = x + math.sin(a) * l, y + math.cos(a) * l; m = ((x + x1) / 2 + 0.02 * (H(sd, 1) - 0.5), (y + y1) / 2)
        b.sweep([bend(x, y), bend(x1, y1)], [r * s, r * 0.76 * s], [r * s, r * 0.76 * s], shade(col, (H(sd, 2) - 0.5) * 0.14 + 0.06 * (4 - n)), 3)
        k = 3 if n != 1 else 4
        for i in range(k): u = (i - (k - 1) / 2); grow(x1, y1, a * 0.86 + u * (0.62 if k == 2 else 0.5) + 0.14 * (H(sd, 5 + i) - 0.5), l * (0.83 + 0.12 * H(sd, 8 + i)), r * 0.74, n - 1, sd * 3 + i + 1)
    b.lump((0, 0.02 * s, 0), (0.1 * s, 0.06 * s, 0.1 * s), dark(col, 0.3), seed, 0, 0.2); grow(0, 0, 0, 0.24, 0.036, 4, seed)

def soft_tree(b, seed, col, s=1.0):
    """A soft coral: a thick pale stem, arms that end in heads of knobs."""
    stem = mix(col, hexc('#fff6ee'), 0.6)
    b.sweep([V(0, -0.04, 0) * s, V(0.02, 0.22, 0) * s, V(-0.01, 0.46, 0.01) * s, V(0, 0.6, 0) * s], [0.1 * s, 0.075 * s, 0.065 * s, 0.04 * s], [0.1 * s, 0.075 * s, 0.065 * s, 0.04 * s], stem, 8)
    for k in range(8):
        a = k * 2.4 + seed; y = (0.26 + 0.05 * k) * s; o = D(a); l = (0.27 - 0.018 * k) * s; q = V(0, y, 0) + o * l + UP * 0.13 * s; b.sweep([V(0, y, 0), V(0, y, 0) + o * l * 0.6 + UP * 0.03 * s, q], [0.034 * s, 0.028 * s, 0.022 * s], [0.034 * s, 0.028 * s, 0.022 * s], stem, 5)
        for j in range(6): d = D(j * 1.05 + k) * 0.055 * s * (0 if j == 5 else 1) + UP * (0.03 + 0.035 * (j == 5)) * s; b.lump(tuple(q + d), (0.05 * s,) * 3, shade(col, (H(seed + k, j) - 0.5) * 0.2), seed + j, 0, 0.15)
    for j in range(7): d = D(j * 1.05) * 0.06 * s * (0 if j == 6 else 1); b.lump(tuple(V(0, 0.68 + 0.04 * (j == 6), 0) * s + d), (0.06 * s,) * 3, shade(col, (H(seed + 20, j) - 0.5) * 0.2), seed + j, 0, 0.15)

def anemone(b, seed, col, s=1.0):
    M = 12; rows = [[D(math.tau * j / M) * r * s * (1.05 if j % 2 else 0.95) + UP * y * s for j in range(M)] for r, y in ((0.2, -0.03), (0.15, 0.05), (0.145, 0.12), (0.2, 0.19), (0.17, 0.2), (0.0, 0.165))]
    for i in range(5):
        for j in range(M): b.quad(rows[i][j], rows[i][(j + 1) % M], rows[i + 1][(j + 1) % M], rows[i + 1][j], dark(col, 0.32 if j % 2 else 0.18) if i < 3 else light(col, 0.3))
    for k in range(26):
        a = k * 2.39996; r = 0.17 * math.sqrt((k + 1) / 26); o = 0.3 + 1.5 * r / 0.17; h = 0.2 + 0.07 * H(seed, k); p = D(a) * r + UP * 0.18; pts = [p, p + UP * h * 0.55 + D(a) * 0.05 * o, p + UP * h * 0.95 + D(a + 0.25) * 0.12 * o, p + UP * h * (1.02 - 0.12 * o) + D(a + 0.4) * 0.17 * o]
        b.sweep([q * s for q in pts], [x * s for x in (0.02, 0.018, 0.014, 0.012)], [x * s for x in (0.02, 0.018, 0.014, 0.012)], shade(col, (H(seed + 1, k) - 0.5) * 0.16), 3); b.sphere(pts[3] * s, 0.02 * s, light(col, 0.55), 2, 4)

def sea_grass(b, seed, col):
    for k in range(20):
        a = k * 2.4; r = 0.24 * math.sqrt(k / 20); h = 0.45 + 0.5 * H(seed, k); o = D(a + H(seed + 1, k)); f = D(a) * r; pts = [f + UP * h * t + o * 0.16 * t * t + o.cross(UP) * 0.03 * math.sin(t * 5 + k) for t in (0, 0.35, 0.7, 1)]
        ribbon(b, pts, UP.cross(o).normalized(), 0.022, 0.2, 0.0, shade(col, (H(seed + 2, k) - 0.5) * 0.2), light(col, 0.25), k)

def wave3(d, sd): return math.sin(d.x * 3.1 + sd * 1.7) * math.sin(d.z * 3.7 + sd * 0.9 + d.y * 2.1) + 0.5 * math.sin(d.x * 6.3 + d.y * 5.1 + sd) * math.sin(d.z * 7.1 - sd * 2.0)
def reef(b, c, r, seed, col=RockC, R_=12, M=22, ledge=3.0):
    """Reef rock: a mound that stands out in ledges and falls back under them, crusted pink and lilac, weed lying on what faces up."""
    g = []; tint = []; c = Vector(c)
    for i in range(R_ + 1):
        y = 1 - 1.35 * (i / R_) ** 1.25; q = math.sqrt(max(0, 1 - max(y, 0) ** 2.4)); row = []; tr = []
        for j in range(M):
            a = math.tau * j / M + 0.12 * (i % 2); d = V(math.cos(a), y, math.sin(a)); w = wave3(d, seed); s_ = ((y * ledge + 0.35 * w + H(seed, 3)) % 1.0); k = 1 + 0.12 * w + (0.15 * (s_ - 0.5) if i > 0 else 0)
            row.append(c + V(d.x * q * r[0] * k, y * r[1] * (1 + 0.1 * w), d.z * q * r[2] * k)); tr.append((s_, wave3(d * 1.3, seed + 5), H(seed + i, j)))
        g.append(row); tint.append(tr)
    for i in range(R_):
        for j in range(M):
            j1 = (j + 1) % M; q = [g[i][j], g[i][j1], g[i + 1][j1], g[i + 1][j]]; nn = (q[2] - q[0]).cross(q[3] - q[1]); ny = abs(nn.y) / max(1e-6, nn.length); s_, w, h = tint[i][j]
            cc = shade(col, (s_ - 0.65) * 0.5 + (h - 0.5) * 0.08); cc = mix(cc, Pink, max(0, min(1, (w - 0.1) * 2.2)) * 0.85); cc = mix(cc, hexc('#8d78b0'), max(0, min(1, (-w - 0.45) * 2.4)) * 0.8); cc = mix(cc, shade(Weed, (h - 0.5) * 0.3), max(0, min(1, (ny - 0.62) * 4)) * 0.9)
            b.quad(*q, cc)
def tuft(b, p, s, seed):
    for j in range(7): o = D(j * 0.9 + seed); ribbon(b, [Vector(p), Vector(p) + (o * 0.05 + UP * 0.13) * s, Vector(p) + (o * 0.16 + UP * 0.2) * s, Vector(p) + (o * 0.28 + UP * 0.17) * s], UP.cross(o).normalized(), 0.032 * s, 0.2, 0.1, WeedD, Weed, j)
def rock(b, seed, s=1.0, dress=True):
    """A boulder in ledges, grown over."""
    reef(b, (0, 0.12 * s, 0), (0.74 * s, 0.6 * s, 0.6 * s), seed, RockC, 9, 16, 2.2); reef(b, (0.55 * s, 0.02 * s, 0.26 * s), (0.38 * s, 0.34 * s, 0.33 * s), seed + 1, dark(RockC, 0.08), 6, 11, 1.6)
    if not dress: return
    for k in range(3): tuft(b, (D(k * 2.1 + seed) * 0.33 + UP * 0.6) * s, 0.9 * s, k)

def at_(b, p, yaw=0.0, tilt=(0, 0, 0), s=1.0): b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Rotation(yaw, 4, 'Y') @ (Matrix.Rotation(Vector(tilt).length, 4, Vector(tilt)) if Vector(tilt).length > 0 else Matrix.Identity(4)) @ Matrix.Scale(s, 4))
def bommie(b, seed, deep=False):
    """A garden on one rock: a mound in ledges, corals of every kind each at its own height, weed hanging from the ledges."""
    reef(b, (0, 0.1, 0), (1.5, 1.35, 1.3), seed, RockC, 14, 26, 3.0); reef(b, (0.32, 0.9, 0.05), (0.85, 1.25, 0.75), seed + 1, light(RockC, 0.05), 10, 18, 2.6); reef(b, (-1.35, 0.0, 0.55), (0.75, 0.75, 0.7), seed + 2, dark(RockC, 0.06), 8, 15, 2.0); reef(b, (1.35, 0.0, -0.65), (0.7, 0.85, 0.65), seed + 3, RockC, 8, 15, 2.0)
    def put(p, tilt, fn, *a): at_(b, V(*p), H(seed, len(b.v)) * 6, tilt); fn(b, *a); b.stack.pop()
    put((0.3, 2.1, 0.05), (0, 0, 0), staghorn, seed, CORAL[seed % 6], 1.35); put((1.05, 1.25, 0.6), (0.18, 0, -0.22), plates, seed, CORAL[(seed + 1) % 6], 0.85); put((-0.75, 1.0, 0.75), (0.4, 0, 0.3), brain, seed, hexc('#8fbf6a'), 1.0); put((-0.6, 1.15, -0.5), (-0.2, 0, 0.3), tubes, seed, hexc('#f0cf40'), 1.1)
    put((1.4, 0.8, -0.7), (-0.1, 0, -0.15), soft_tree, seed, SOFT[seed % 4], 1.15); put((-0.1, 1.05, -0.95), (-0.4, 0, 0), fan, seed, FAN[seed % 4], 1.15); put((-1.4, 0.68, 0.6), (0.1, 0, 0.12), anemone, seed, SOFT[(seed + 1) % 4], 1.2); put((0.15, 0.75, 1.3), (0.3, 0, 0), plates, seed + 2, CORAL[(seed + 3) % 6], 0.6)
    for k in range(6): a = k * 1.05 + 0.6; tuft(b, D(a) * (1.1 + 0.2 * (k % 2)) + UP * (0.75 + 0.12 * (k % 3)), 1.3, k)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('SeaLook', (14, 14, 9), (0.62, 0.58, 0.42), 'Grass')
    def one(nm, x, z, fn, *a): b = FB(); fn(b, *a); b.build(nm, x, z) if z else b.build(nm, x); print(nm, sum(len(f) - 2 for f in b.f), 'triangles')
    if VIEW == 'bommie': one('bommie', 0, 0, bommie, 5)
    elif VIEW == 'kelp': one('kelp', 0, 0, kelp, 70)
    else:
        for i, (nm, fn, a) in enumerate((('staghorn', staghorn, (1, CORAL[0])), ('plates', plates, (2, CORAL[5])), ('brain', brain, (1, hexc('#e8b04e'))), ('tubes', tubes, (3, hexc('#f0cf40'))), ('fan', fan, (1, FAN[0])), ('soft', soft_tree, (2, SOFT[0])), ('anemone', anemone, (1, SOFT[1])), ('grass', sea_grass, (4, hexc('#6cb45a'))), ('rock', rock, (7,)))): one(nm, (i % 5 - 2) * 1.5, (i // 5) * 1.7 - 0.8, fn, *a)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'garden': ((0, 0.2, 0.2), (0.6, -7.5, 4.2), 40), 'bommie': ((0, 0, 1.2), (3.6, -6.0, 3.0), 42), 'kelp': ((0, 0, 3), (2.6, -8, 2.6), 36)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
