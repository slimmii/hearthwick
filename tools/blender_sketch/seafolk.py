# The sea's creatures close by (game metres, y up, facing -z): a turtle with raised scutes, a manta with chevrons and gills,
# a humpback with a pleated throat, a jellyfish in lappets and frills, an octopus with a web and curled arms, a sea horse
# in its armour. Ports to Scripts/SeaLife/SeaCreatureMeshes.cs. Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/seafolk.py -- OUT.png VIEW SAMPLES W H   (VIEW: turtle, ray, whale, small)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'sealook.py').read().rsplit('if bpy.app.background:', 1)[0])
INK = hexc('#2a2320'); WHITE = hexc('#fbf7ee')
clamp = lambda x, a=0.0, b=1.0: max(a, min(b, x))
def smooth(a, b, x): t = clamp((x - a) / (b - a)); return t * t * (3 - 2 * t)
def surf(b, g, col, wrap=False):
    """A grid of points; col(i, j) at a face's middle."""
    for i in range(len(g) - 1):
        C_ = len(g[0])
        for j in range(C_ if wrap else C_ - 1): j1 = (j + 1) % C_; b.quad(g[i][j], g[i][j1], g[i + 1][j1], g[i + 1][j], col(i + 0.5, j + 0.5))
def eye(b, p, r, s, out=1.0):
    b.sphere(p, r, INK, 7, 10); b.sphere(p + V(s * r * 0.6 * out, r * 0.45, -r * 0.5), r * 0.34, WHITE, 5, 6)

SKIN, SHELL, PLASTRON = hexc('#7fae6a'), hexc('#6d4c2c'), hexc('#efe0b0')
def scutes():
    c = [(0, z) for z in (-0.72, -0.4, -0.02, 0.36, 0.7)]
    return c + [(s * x, z) for s in (-1, 1) for x, z in ((0.5, -0.56), (0.62, -0.18), (0.6, 0.22), (0.44, 0.58))]
def turtle(b):
    SC = scutes(); R_, M = 18, 44; g = []; info = []
    for i in range(R_ + 1):
        rho = i / R_; row = []; inf = []
        for j in range(M):
            a = math.tau * j / M; o = V(math.sin(a), 0, -math.cos(a)); u, v = o.x * rho, o.z * rho; k = 1 - 0.12 * max(0, o.z) ** 2 + 0.05 * abs(o.x)
            q = sorted(math.hypot(u - x, (v - z) * 0.95) for x, z in SC); gap = q[1] - q[0]; edge = rho > 0.83; m = 22
            if edge: f = (j * m / M) % 1.0; gap = min(min(f, 1 - f) * 0.5, abs(rho - 0.83) * 1.6); near = abs(rho - 0.93)
            else: gap = min(gap, (0.83 - rho) * 1.6); near = q[0]
            h = 0.25 * (1 - rho ** 2.4) + (0.022 * smooth(0.0, 0.09, gap)) * (1 if not edge else 0.6)
            r = 1 + (0.05 * math.sin(math.pi * ((j * m / M) % 1.0)) * (rho > 0.9) + 0.05 * smooth(0.8, 1.0, rho))
            row.append(V(o.x * rho * 0.46 * r * k, 0.02 + h, o.z * rho * 0.58 * r * k)); inf.append((gap, near, a))
        g.append(row); info.append(inf)
    def col(i, j):
        i, j = int(i), int(j) % M; gap, near, a = info[i][j]; streak = 0.5 + 0.5 * math.sin(a * 23 + near * 40)
        c = mix(hexc('#d9a24e'), hexc('#8a5f33'), clamp(near * 3.4)); c = shade(c, 0.1 * (streak - 0.5)); return mix(SHELL, c, smooth(0.01, 0.06, gap))
    surf(b, g, col, True)
    und = [[V(p.x * k, y, p.z * k) for p in g[-1]] for k, y in ((1.0, 0.02), (0.93, -0.02), (0.72, -0.1), (0.35, -0.125), (0.0, -0.125))]
    surf(b, und, lambda i, j: SHELL if i < 1 else shade(PLASTRON, -0.1 if int(j) % 11 == 0 or abs(i - 2.5) < 0.1 else 0), True)
    def spots(d, sd): return 0.5 + 0.5 * math.sin(d.x * 21 + 2 * math.sin(d.z * 13 + sd)) * math.sin(d.z * 19 + 2 * math.sin(d.y * 15 + sd))
    def skin(p, sd, up): c = mix(hexc('#e4e6b4'), SKIN if up > -0.2 else mix(SKIN, PLASTRON, 0.6), clamp(spots(p * 1.0, sd) * 2.2)); return c
    # neck and head: a beak, heavy lids, spots with pale lines between them
    keys = [(-0.42, 0.02, 0.13, 0.1), (-0.54, 0.05, 0.12, 0.1), (-0.66, 0.09, 0.11, 0.1), (-0.76, 0.115, 0.125, 0.115), (-0.85, 0.12, 0.125, 0.11), (-0.93, 0.105, 0.095, 0.085), (-0.985, 0.08, 0.05, 0.05), (-1.01, 0.06, 0.0, 0.0)]
    g = [[V(math.sin(math.tau * j / 16) * w, y + math.cos(math.tau * j / 16) * h, z) for j in range(16)] for z, y, w, h in keys]
    surf(b, g, lambda i, j: skin((g[int(i)][int(j) % 16]), 1.0, math.cos(math.tau * j / 16)) if i < 5 else shade(hexc('#c9b878'), -0.1 * (i - 5)), True)
    for s in (-1, 1):
        eye(b, V(s * 0.108, 0.145, -0.865), 0.034, s); b.sweep([V(s * 0.1, 0.18, -0.91), V(s * 0.13, 0.187, -0.865), V(s * 0.112, 0.18, -0.82)], [0.016] * 3, [0.012] * 3, shade(SKIN, -0.12), 5)
        b.sweep([V(s * 0.045, 0.07, -0.985), V(s * 0.09, 0.075, -0.93), V(s * 0.115, 0.095, -0.85)], [0.006] * 3, [0.006] * 3, shade(SKIN, -0.45), 4)
        for front in (True, False):
            L, W, N_ = (0.68, 0.125, 9) if front else (0.32, 0.1, 6); J = V(s * 0.36, 0.02, -0.36) if front else V(s * 0.3, 0, 0.42); prof = [(0.75, 0), (1.0, 0.12), (0.98, 0.3), (0.86, 0.5), (0.66, 0.68), (0.45, 0.84), (0.24, 0.95), (0, 1.0)]
            rows = []
            for i in range(N_ + 1):
                t = i / N_; f = t * 7; k = min(int(f), 6); w = W * (prof[k][0] * (1 - f + k) + prof[k + 1][0] * (f - k)); c = J + V(s * L * (t - 0.12 * t * t), 0.03 * math.sin(t * 3), L * ((0.62 * t * t if front else 0.75 * t) - 0.02)); d = V(-(0.0 + (0.9 * t if front else 0.6)) * s, 0, 1).normalized(); th = 0.034 * (1 - 0.8 * t)
                rows.append([c + d * w * x + UP * y * th for x, y in ((-1, 0), (-0.8, 0.95), (-0.3, 1.0), (0.4, 0.55), (1.0, 0.0), (0.4, -0.5), (-0.3, -0.9), (-0.8, -0.9))])
            surf(b, rows, lambda i, j, rows=rows: mix(skin(rows[int(i)][int(j) % 8] * 0.8, 3.0, 1 if j < 4 else -1), hexc('#e8e2b0'), 0.5 if j > 7 or j < 0.6 else 0), True)
    b.sweep([V(0, 0.0, 0.5), V(0, 0.01, 0.62), V(0, -0.01, 0.74)], [0.055, 0.03, 0.004], [0.04, 0.02, 0.004], SKIN, 6)
    for k, (x, z) in enumerate(((0.18, 0.22), (0.24, 0.3), (-0.22, -0.2))): b.turned((x, 0.235 - 0.4 * (x * x + z * z), z), [(0.034, -0.01), (0.022, 0.022), (0.012, 0.012)], hexc('#d9d2c0'), 6, k)

def ray(b):
    back, belly = hexc('#33507f'), hexc('#eef2f4'); N_, M = 11, 12
    for s in (-1, 1):
        def At(i, j, up):
            t = i / N_; lead = -0.62 + 0.10 * t + 0.5 * t ** 2.4; trail = 0.56 - 0.62 * t ** 0.75 + 0.62 * t ** 3.4 + 0.02 * math.sin(t * 20) * (1 - t); c = j / M; th = (0.15 * (1 - t) ** 0.9 + 0.012 * (1 - t)) * math.sin(math.pi * clamp(c * 0.92 + 0.07)) ** 0.75
            return V(s * t * 1.25, up * th * (1.0 if up > 0 else 0.7) + 0.07 * t * t, lead + (trail - lead) * c)
        for up in (1, -1):
            g = [[At(i, j, up) for j in range(M + 1)] for i in range(N_ + 1)]
            def col(i, j):
                t, c = i / N_, j / M
                if up > 0:
                    k = back; chev = smooth(0.09, 0.03, abs(c - (0.22 + 0.34 * abs(t - 0.24)))) * (0.08 < t < 0.5); k = mix(k, hexc('#c4d6ea'), 0.85 * chev); k = mix(k, hexc('#20345c'), 0.5 * smooth(0.6, 1.0, c)); return mix(k, hexc('#dfe8f2'), 0.8 * smooth(0.9, 1.0, t))
                k = belly; spot = math.sin(t * 40 + c * 13) * math.sin(c * 34 + t * 9) > 0.72 and 0.1 < c < 0.7 and t < 0.45; k = mix(k, hexc('#8d9cb4'), 0.9 if spot else 0); return mix(k, hexc('#6f86ac'), smooth(0.82, 1.0, c) * 0.8 + 0.7 * smooth(0.85, 1.0, t))
            surf(b, g, col)
        for k in range(5): z = -0.3 + 0.085 * k; b.sweep([V(s * 0.07, -0.1 + 0.004 * k, z), V(s * 0.15, -0.103 + 0.004 * k, z - 0.012), V(s * 0.23, -0.085 + 0.004 * k, z + 0.01)], [0.008, 0.012, 0.005], [0.006, 0.01, 0.004], hexc('#5d6f92'), 4)
        # the horns: broad fins rolled forward
        P_ = [V(s * 0.2, 0.0, -0.56), V(s * 0.235, 0.0, -0.7), V(s * 0.22, -0.02, -0.82), V(s * 0.16, -0.05, -0.92)]; b.sweep(P_, [0.028, 0.026, 0.022, 0.008], [0.085, 0.08, 0.065, 0.02], back, 8)
        eye(b, V(s * 0.265, 0.035, -0.54), 0.034, s); b.lump((s * 0.245, 0.03, -0.52), (0.05, 0.05, 0.075), back, 1, 1, 0.04)
    b.sweep([V(-0.17, -0.025, -0.6), V(0, -0.045, -0.625), V(0.17, -0.025, -0.6)], [0.02] * 3, [0.03] * 3, hexc('#22304c'), 6)
    b.sweep([V(0, 0.03, 0.44), V(0, 0.04, 0.8), V(0, 0.02, 1.3), V(0, 0.05, 2.1)], [0.05, 0.026, 0.014, 0.003], [0.045, 0.024, 0.014, 0.003], back, 6)
    f = [V(0, 0.05, 0.4), V(0, 0.17, 0.56), V(0, 0.16, 0.64), V(0, 0.06, 0.62)]; b.quad(f[0], f[1], f[2], f[3], back); b.quad(f[3], f[2], f[1], f[0], back)

WBACK, WBELLY = hexc('#3f6488'), hexc('#e6ecee')
WK = [(-5.45, 0.2, 0.16, -0.16), (-5.25, 0.55, 0.42, -0.14), (-4.8, 1.0, 0.82, -0.1), (-4.1, 1.32, 1.14, -0.05), (-3.2, 1.52, 1.36, 0.0), (-2.2, 1.6, 1.47, 0.02), (-1.1, 1.56, 1.46, 0.03), (0.0, 1.4, 1.35, 0.06), (1.0, 1.17, 1.17, 0.1), (1.9, 0.92, 0.96, 0.15), (2.7, 0.68, 0.76, 0.19), (3.4, 0.47, 0.57, 0.23), (4.0, 0.32, 0.4, 0.25), (4.5, 0.24, 0.24, 0.26)]
def whale(b):
    N_ = 36; g = []
    def lerpk(t):
        f = t * (len(WK) - 1); i = min(int(f), len(WK) - 2); return [WK[i][q] * (1 - f + i) + WK[i + 1][q] * (f - i) for q in range(4)]
    R_ = 26
    for i in range(R_ + 1):
        z, w, h, y = lerpk(i / R_); row = []
        for j in range(N_):
            a = math.tau * j / N_; c = math.cos(a); th = smooth(0.35, 0.75, c) * smooth(0.9, -0.6, z); groove = 1 - 0.028 * th * (j % 2)
            hump = 0.0 if c > -0.94 else 0.05 * math.sin(z * 6) * smooth(1.6, 2.2, z)
            row.append(V(math.sin(a) * w * groove, y - c * (h * (0.86 if c > 0 else 1.0)) * groove + hump, z))
        g.append(row)
    def col(i, j):
        z = lerpk(i / R_)[0]; a = math.tau * j / N_; c = math.cos(a); jaw = 0.18 + 0.16 * smooth(-4.8, -2.4, z) + 0.3 * smooth(0.4, 3.4, z); k = smooth(jaw - 0.09, jaw + 0.13 + 0.12 * math.sin(z * 3.1 + math.sin(a * 5)), c)
        cc = mix(shade(WBACK, 0.07 * math.sin(z * 2.2 + 3 * math.sin(a * 2)) - 0.12 * smooth(-0.6, -1, c)), WBELLY, k); th = smooth(0.35, 0.7, c) * smooth(0.8, -0.5, z); return shade(cc, -0.26 * th if int(j) % 2 else 0)
    surf(b, g, col, True); 
    for j in range(N_): b.quad(V(0, -0.16, -5.52), g[0][j], g[0][(j + 1) % N_], V(0, -0.16, -5.52), col(0, j))
    for s in (-1, 1):
        P_ = [V(s * x, y, z) for x, y, z in ((0.22, -0.16, -5.42), (0.82, -0.17, -5.0), (1.2, -0.24, -4.4), (1.42, -0.42, -3.7), (1.5, -0.36, -3.3), (1.53, -0.2, -3.05))]; b.sweep(P_, [0.04, 0.045, 0.045, 0.045, 0.04, 0.02], [0.05, 0.06, 0.06, 0.06, 0.05, 0.02], shade(WBACK, -0.32), 6)
        b.lump((s * 1.5, 0.02, -3.05), (0.1, 0.16, 0.2), shade(WBACK, 0.1), 1, 1, 0.04); eye(b, V(s * 1.58, 0.0, -3.1), 0.085, s)
        for k in range(11):   # tubercles along the jaw and the brow
            t = k / 10; z = -5.2 + 2.3 * t; w = lerpk(clamp((k * 0.52 + 0.7) / 13)); a = 1.75 + (0.35 if k % 2 else 0); p = V(s * math.sin(a) * w[1], w[3] - math.cos(a) * w[2], w[0]); b.lump(tuple(p), (0.07, 0.07, 0.07), shade(WBACK, 0.14), k, 0, 0.1)
        # the long fin: scalloped in front, white beneath
        J = V(s * 1.3, -0.65, -2.0); rows = []; M_ = 11
        for i in range(M_ + 1):
            t = i / M_; c = J + V(s * 2.5 * t, -0.28 * math.sin(t * 2.4), 1.35 * t * t + 0.1 * t); w = 0.42 * (0.7 + 0.5 * math.sin(math.pi * min(1, t * 0.8 + 0.2))) * (1 - t ** 5) + 0.02; bump = 0.055 * (i % 2) * (t > 0.15); th = 0.13 * (1 - 0.75 * t); d = V(-0.55 * t * s, 0, 1).normalized()
            rows.append([c + d * (x * w - (bump if x < -0.7 else 0)) + UP * y * th for x, y in ((-1, 0), (-0.6, 0.9), (0.1, 0.8), (1.0, 0.0), (0.1, -0.7), (-0.6, -0.9))])
        surf(b, rows, lambda i, j: mix(WBACK, WBELLY, 0.75 if j > 3 else 0.25 * (i % 2 < 1 and j < 1)), True)
        for c_ in ((0.75, 0.25, -4.9), (1.62, -0.75, -2.6), (0.6, 1.2, -2.4)):
            for k in range(6): d = D(k * 2.4) * 0.09 * math.sqrt(k); r = 0.05 + 0.04 * H(k, int(c_[0] * 9)); n_ = V(c_[0], c_[1], 0).normalized(); u_ = V(0, 0, 1); w_ = n_.cross(u_); p = V(s * c_[0], c_[1], c_[2]) + V(s * (w_ * d.x).x, (w_ * d.x).y, d.z); b.lump(tuple(p), (r, r, r), hexc('#d9d2c0'), k, 0, 0.12)
        # fluke
        F = V(0, 0.26, 4.4); K = 10
        for up in (1, -1):
            rows = []
            for i in range(K + 1):
                t = i / K; x = 1.95 * t; lead = 0.0 + 0.95 * t ** 1.25 + 0.05 * math.sin(t * 3); trail = 0.72 + 0.5 * t ** 2.2 - 0.3 * math.exp(-t * 14) + 0.035 * (i % 2) * (t < 0.95); trail = max(trail, lead); rows.append([F + V(s * x, up * 0.13 * (1 - t) ** 0.8 * math.sin(math.pi * clamp(q * 0.9 + 0.08)) + 0.12 * t * t, lead + (trail - lead) * q) for q in (0, 0.2, 0.5, 0.8, 1)])
            surf(b, rows, lambda i, j, up=up: WBACK if up > 0 else mix(WBELLY, WBACK, clamp(0.9 * smooth(3.0, 4.0, j) + 0.7 * smooth(8, 10, i) + (0.4 if math.sin(i * 3 + j * 5) > 0.6 else 0))))
    f = [(0.0, 1.32, 0.55), (0.0, 1.62, 1.2), (0.0, 1.86, 1.85), (0.0, 1.7, 2.0), (0.0, 1.3, 2.05), (0.0, 1.0, 2.2)]
    b.sweep([V(0, 1.2, 0.3), V(0, 1.42, 1.0), V(0, 1.72, 1.7), V(0, 1.72, 2.0)], [0.24, 0.17, 0.06, 0.01], [0.3, 0.24, 0.16, 0.02], WBACK, 8)
    for s in (-1, 1): b.sweep([V(s * 0.05, 1.4, -3.0), V(s * 0.1, 1.42, -2.8), V(s * 0.05, 1.45, -2.62)], [0.035, 0.05, 0.03], [0.03, 0.04, 0.03], shade(WBACK, -0.4), 6)

def jelly(b, c=hexc('#f2a8e0')):
    M = 24; prof = [(0, 0.27), (0.08, 0.262), (0.155, 0.23), (0.215, 0.17), (0.25, 0.09), (0.262, 0.02), (0.25, -0.03)]
    g = [[D(math.tau * j / M) * r * (1 + (0.035 if j % 3 == 1 else 0) * i / 6) + UP * (y - (0.03 * (0.5 + 0.5 * math.cos(math.tau * j / 3)) if i == 6 else 0)) for j in range(M)] for i, (r, y) in enumerate(prof)]
    surf(b, g, lambda i, j: shade(c, 0.35 if i < 1.6 else 0.0 if int(j) % 3 else -0.18), True)
    for k in range(4):
        a = math.tau * k / 4; m = D(a) * 0.095 + UP * 0.13; b.sweep([m + D(a + q) * 0.05 + UP * 0.02 * math.cos(q) for q in (-2.4, -1.4, -0.4, 0.4, 1.4, 2.4)], [0.014] * 6, [0.014] * 6, light(c, 0.6), 5)
        pts = [D(a + 0.35 * t * 6) * (0.05 + 0.05 * t) + UP * (0.1 - 0.95 * t) for t in [i / 9 for i in range(10)]]; ribbon(b, pts, D(a + 1.57), 0.075, 0.2, 1.1, light(c, 0.3), light(c, 0.6), k)
    for k in range(16): a = math.tau * k / 16; l = 0.75 + 0.55 * H(272, k); b.sweep([D(a) * 0.245 - UP * 0.03, D(a) * 0.27 - UP * l * 0.35, D(a + 0.2) * 0.21 - UP * l * 0.7, D(a + 0.5) * 0.25 - UP * l], [0.008, 0.006, 0.005, 0.001], [0.008, 0.006, 0.005, 0.001], shade(c, -0.1), 3)

OSKIN, OPALE = hexc('#e07a5a'), hexc('#f7c9b0')
def octopus(b):
    def mott(d, sd=0.0): return math.sin(d.x * 17 + 2 * math.sin(d.y * 11 + sd)) * math.sin(d.y * 15 + 2 * math.sin(d.z * 13 + sd))
    R_, M = 16, 22; g = []; t_ = []
    for i in range(R_ + 1):
        th = math.pi * i / R_; row = []; tr = []
        for j in range(M):
            a = math.tau * j / M; d = V(math.sin(th) * math.sin(a), math.cos(th), -math.sin(th) * math.cos(a)); y = d.y; w = mott(d); k = 1 + 0.035 * clamp(w * 3, 0, 1)
            sw = 0.62 + 0.38 * smooth(-0.75, 0.25, y); row.append(V(d.x * 0.29 * sw * k, 0.5 + y * 0.4 * k, 0.1 * smooth(-0.6, 0.6, y) + d.z * 0.31 * sw * k)); tr.append(w)
        g.append(row); t_.append(tr)
    surf(b, g, lambda i, j: mix(shade(OSKIN, -0.14 * (i / R_)), shade(OSKIN, 0.22), clamp(t_[int(i)][int(j) % M] * 2.5)), True)
    # the web between the arms, and the arms: two rows of suckers, the tips curled
    M = 32; rows = []
    for r, y in ((0.13, 0.3), (0.2, 0.2), (0.3, 0.12), (0.4, 0.06), (0.46, 0.03)):
        rows.append([D(math.tau * j / M + 0.2) * r * (1 - 0.32 * ((r - 0.13) / 0.33) * (0.5 - 0.5 * math.cos(j / M * 8 * math.tau))) + UP * y * (1 + 0.3 * math.cos(j / M * 8 * math.tau)) for j in range(M)])
    surf(b, rows, lambda i, j: shade(OSKIN, 0.05 if int(j) % 4 in (0, 3) else -0.12), True)
    for k in range(8):
        a = math.tau * k / 8 + 0.2; sd = 300 + k * 7; L = 0.75 + 0.45 * H(sd, 1); w = (H(sd, 2) - 0.5) * 0.9; o, q = D(a), D(a + 1.5708); pts = []; r = []; n = 16
        for i in range(n + 1):
            t = i / n; s_ = min(1, t / 0.72); x = 0.1 + L * s_ * 0.9; y = 0.17 * (1 - s_) ** 2 + 0.045; z = w * s_ * s_ * 0.6
            p = o * x + q * z + UP * y
            if t > 0.72: u = (t - 0.72) / 0.28 * 5.2; rr = 0.1 * (1 - 0.55 * (t - 0.72) / 0.28); p = o * (0.1 + L * 0.9 + math.sin(u) * rr) + q * (w * 0.6 + 0.02 * u * (1 if w > 0 else -1)) + UP * (0.045 + 0.1 - math.cos(u) * rr)
            pts.append(p); r.append(0.105 * (1 - t) ** 0.8 + 0.006)
        b.sweep(pts, r, r, OSKIN, 8)
        for i in range(2, 13):
            tg = (pts[min(n, i + 1)] - pts[i - 1]).normalized(); sd_ = UP.cross(tg).normalized(); dn = tg.cross(sd_).normalized(); dn = -dn if dn.y > 0 and i < 12 else dn
            for s in (-1, 1): b.turned(tuple(pts[i] + sd_ * s * r[i] * 0.72 - UP * r[i] * 0.5), [(r[i] * 0.34, -0.004), (r[i] * 0.3, 0.012), (r[i] * 0.12, 0.004)], OPALE, 6, i)
    for s in (-1, 1):
        b.lump((s * 0.15, 0.4, -0.16), (0.095, 0.1, 0.09), shade(OSKIN, 0.08), 283, 1, 0.03); b.sphere(V(s * 0.17, 0.41, -0.215), 0.058, hexc('#f6e7b8'), 7, 10); b.sweep([V(s * 0.17 - 0.03, 0.408, -0.262), V(s * 0.17, 0.4, -0.27), V(s * 0.17 + 0.03, 0.408, -0.262)], [0.014, 0.02, 0.014], [0.012, 0.012, 0.012], INK, 6); b.sphere(V(s * 0.17 + 0.012, 0.432, -0.262), 0.012, WHITE, 5, 6)
        b.sweep([V(s * 0.1, 0.468, -0.21), V(s * 0.17, 0.485, -0.235), V(s * 0.235, 0.462, -0.19)], [0.02] * 3, [0.014] * 3, shade(OSKIN, -0.1), 6)
    b.sweep([V(0.12, 0.3, -0.12), V(0.17, 0.28, -0.2), V(0.18, 0.29, -0.25)], [0.045, 0.036, 0.04], [0.045, 0.036, 0.04], shade(OSKIN, 0.1), 8)

def seahorse(b, c=hexc('#f2c14e')):
    pale = light(c, 0.35); keys = []
    for i in range(27):   # the neck's foot down the body to the curled tail: (point, radius)
        t = i / 26
        if t < 0.46: s = t / 0.46; p = V(0, 0.315 - 0.235 * s, 0.012 + 0.052 * math.sin(s * 3.0) - 0.03 * math.sin(s * 6.0)); r = 0.024 + 0.03 * math.sin(math.pi * clamp(s * 0.92 + 0.02)) ** 1.3
        else: s = (t - 0.46) / 0.54; a = s * 7.4; rr = 0.05 * (1 - 0.72 * s); p = V(0, 0.08 - 0.085 * min(1, s * 2.2) + (math.cos(a) - 1) * rr * 0.4 if s < 0.0 else 0.08 - 0.05 * min(1, s * 3) - math.sin(min(a, 9)) * rr, 0.02 - (1 - math.cos(a)) * rr * 0.8); r = 0.026 * (1 - 0.86 * s)
        keys.append((p, r))
    M = 8; g = []
    for i, (p, r) in enumerate(keys):
        tg = (keys[min(26, i + 1)][0] - keys[max(0, i - 1)][0]).normalized(); u = V(1, 0, 0); n_ = tg.cross(u).normalized(); k = 1.14 if i % 2 == 0 else 0.9
        g.append([p + u * math.cos(math.tau * j / M) * r * 0.82 * (k if j % 2 == 0 else 1) + n_ * math.sin(math.tau * j / M) * r * (k if j % 2 == 0 else 1) for j in range(M)])
    surf(b, g, lambda i, j: shade(pale if 3 < j < 8 and False else c, 0.12 if int(i) % 2 == 0 else -0.14), True)
    b.lump((0, 0.352, -0.012), (0.033, 0.038, 0.044), c, 292, 1, 0.03); b.sweep([V(0, 0.348, -0.045), V(0, 0.338, -0.09), V(0, 0.33, -0.118), V(0, 0.329, -0.126)], [0.017, 0.0115, 0.013, 0.018], [0.019, 0.013, 0.015, 0.02], pale, 8)
    for s in (-1, 1):
        eye(b, V(s * 0.029, 0.362, -0.03), 0.0115, s); ribbon(b, [V(s * 0.024, 0.33, 0.012), V(s * 0.042, 0.335, 0.026), V(s * 0.055, 0.335, 0.042)], UP, 0.018, 0.1, 0.4, pale, WHITE, 1)
        for k in range(3): b.sweep([V(s * 0.02, 0.38, -0.028 + 0.016 * k), V(s * 0.028, 0.396, -0.03 + 0.018 * k)], [0.006, 0.001], [0.006, 0.001], pale, 4)
    for k in range(5): a = math.tau * k / 5; b.sweep([V(0, 0.385, -0.004), V(0.018 * math.cos(a), 0.415, -0.004 + 0.018 * math.sin(a)), V(0.026 * math.cos(a), 0.428, -0.004 + 0.026 * math.sin(a))], [0.008, 0.006, 0.001], [0.008, 0.006, 0.001], pale, 4)
    for k in range(6): p, r = keys[2 + k * 2]; b.sweep([p + V(0, 0, r * 0.95), p + V(0, 0.008, r + 0.016)], [0.007, 0.001], [0.007, 0.001], pale, 4)
    ribbon(b, [V(0, 0.15, 0.09), V(0, 0.185, 0.128), V(0, 0.22, 0.125), V(0, 0.245, 0.09)], V(0, 0, 1), 0.032, 0.0, 0.4, pale, WHITE, 2)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('SeaFolk', (40, 40, 9), (0.35, 0.52, 0.6), 'Grass')
    def one(nm, x, z, y, s, yaw, fn): b = FB(); b.stack.append(Matrix.Translation((0, y, 0)) @ Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Scale(s, 4)); fn(b); b.stack.pop(); b.build(nm, x, z) if z else b.build(nm, x); print(nm, sum(len(f) - 2 for f in b.f), 'triangles')
    if VIEW == 'turtle': one('turtle', -0.75, 0, 0.8, 1, 0.6, turtle); one('turtle2', 0.95, 0, 0.9, 1, 2.6, lambda b: (b.stack.append(b.xf @ Matrix.Rotation(0.75, 4, 'X')), turtle(b), b.stack.pop()))
    elif VIEW == 'ray': one('ray', -1.4, 0, 1.0, 1, 0.5, lambda b: (b.stack.append(b.xf @ Matrix.Rotation(0.5, 4, 'X')), ray(b), b.stack.pop())); one('ray2', 1.5, 0, 1.4, 1, 0.3, lambda b: (b.stack.append(b.xf @ Matrix.Rotation(-0.9, 4, 'X')), ray(b), b.stack.pop()))
    elif VIEW == 'whale': one('whale', 0, 0, 3.2, 1, 1.0, whale)
    else: one('jelly', -1.1, 0, 1.05, 1, 0, jelly); one('octopus', 0.1, 0, 0, 1, 0.5, octopus); one('seahorse', 1.25, 0, 0.15, 2.4, 0.8, seahorse)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'turtle': ((0.1, 0, 0.85), (0.3, -4.2, 2.6), 46), 'ray': ((0, 0, 1.2), (0, -6.6, 2.6), 42), 'whale': ((0, 0, 2.9), (-4.5, -12, 2.8), 34), 'small': ((0.1, 0, 0.6), (0.2, -4.2, 1.5), 48)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
