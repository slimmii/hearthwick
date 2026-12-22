# What the drowned town and the wrecks are dressed with (game metres, y up, fronts at -z): the fountain with the mermaid
# queen on her shell, fish at its foot, a column with coral leaves for a capital, a figurehead, an anchor on its chain,
# an amphora. Ports to Scripts/SeaLife/SeaRuinMeshes.Dress.cs. Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/ruinlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: fountain, queen, bits)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'seafolk.py').read().rsplit('if bpy.app.background:', 1)[0])
STONE, TRIM, MOSS, BRONZE, WOOD, WOODL = hexc('#9fb0ac'), hexc('#c9d2c8'), hexc('#6fa07e'), hexc('#b98a44'), hexc('#7a5f45'), hexc('#97795a')
MARBLE = hexc('#dbe2d8')
def lathe(b, c, prof, M, col, ripple=lambda a, i: 1.0):
    c = Vector(c); g = [[c + D(math.tau * j / M) * r * ripple(math.tau * j / M, i) + UP * y for j in range(M)] for i, (r, y) in enumerate(prof)]
    surf(b, g, col if callable(col) else (lambda i, j: col), True)

def scallop(b, at, r, col, tilt=0.0, yaw=0.0):
    """A scallop's shell standing on its hinge, its hollow to -z."""
    b.stack.append(b.xf @ Matrix.Translation(at) @ Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Rotation(tilt, 4, 'X')); M = 14; g = []
    for i in range(6):
        t = i / 5; row = []
        for j in range(M + 1): a = (j / M - 0.5) * 2.7; rib = 0.03 * (j % 2) * t; rr = r * t * (1 + rib * 1.5); row.append(V(math.sin(a) * rr, math.cos(a) * rr * 0.95, (0.34 * math.sin(t * 2.0) + rib) * r - 0.18 * r * t * t))
        g.append(row)
    surf(b, g, lambda i, j: shade(col, 0.06 if int(j) % 2 else -0.08)); surf(b, [[p + V(0, 0, 0.05 * r) for p in row] for row in reversed(g)], lambda i, j: shade(col, -0.15))
    b.stack.pop()

def queen(b, m=MARBLE, gold=BRONZE):
    """The mermaid queen, sitting on her rock with her tail round it, a light held up (it is at (0.5, 3.12, -0.25))."""
    def tube(keys, M, col, flat=0.8):
        pts = [Vector(k[0]) for k in keys]; b.sweep(pts, [k[1] for k in keys], [k[1] * (k[2] if len(k) > 2 else flat) for k in keys], col, M)
    # the tail: scales in rows, over the hip and round the rock
    T = [(0, 2.12, 0.12), (0.04, 2.14, -0.1), (0.14, 2.1, -0.36), (0.3, 1.96, -0.58), (0.48, 1.74, -0.66), (0.64, 1.52, -0.56), (0.74, 1.36, -0.34), (0.8, 1.28, -0.08), (0.84, 1.28, 0.14)]; Rr = [0.235, 0.245, 0.24, 0.215, 0.18, 0.145, 0.11, 0.08, 0.05]; n = 28; M = 12; g = []; cc = []
    for i in range(n + 1):
        f = i / n * 8; k = min(int(f), 7); u = f - k; p = Vector(T[k]).lerp(Vector(T[k + 1]), u); r = Rr[k] * (1 - u) + Rr[k + 1] * u; q = Vector(T[min(8, k + 1)]) - Vector(T[k]); tg = q.normalized(); s = tg.cross(UP).normalized() if abs(tg.y) < 0.95 else V(1, 0, 0); w = s.cross(tg)
        g.append([p + (s * math.cos(math.tau * j / M) + w * math.sin(math.tau * j / M)) * r * (1.05 if (i + j) % 2 else 0.97) for j in range(M)])
    surf(b, g, lambda i, j: shade(m, 0.02 if (int(i) + int(j)) % 2 else -0.1), True)
    for s in (-1, 1): b.stack.append(b.xf @ Matrix.Translation((0.85, 1.28, 0.14)) @ Matrix.Rotation(-0.4, 4, 'Y')); ribbon(b, [V(0, 0, 0), V(s * 0.12, 0.16, 0.08), V(s * 0.27, 0.3, 0.1), V(s * 0.46, 0.38, 0.04)], V(s * 0.5, -0.6, 0.1).normalized(), 0.14, 0.2, 0.3, shade(m, -0.05), m, 1); b.stack.pop()
    tube([((0, 2.08, 0.12), 0.235, 0.9), ((0, 2.26, 0.12), 0.185, 0.8), ((0, 2.4, 0.1), 0.165, 0.78), ((0, 2.55, 0.08), 0.195, 0.78), ((0, 2.67, 0.07), 0.215, 0.62), ((0, 2.735, 0.06), 0.13, 0.7), ((0, 2.8, 0.05), 0.066, 1), ((0, 2.88, 0.04), 0.064, 1)], 12, m)
    b.sweep([V(-0.24, 2.2, -0.02), V(0, 2.1, -0.16), V(0.24, 2.2, -0.02)], [0.03] * 3, [0.05] * 3, shade(m, 0.05), 6)       # her girdle
    for s in (-1, 1): scallop(b, (s * 0.085, 2.5, -0.125), 0.105, shade(m, 0.04), -0.15, -0.15 * s)
    # the head: a soft oval with a chin, closed eyes, a nose and a smile
    R_, M = 12, 16; g = []
    for i in range(R_ + 1):
        th = math.pi * i / R_; row = []
        for j in range(M): a = math.tau * j / M; x, y, z = math.sin(th) * math.sin(a), math.cos(th), -math.sin(th) * math.cos(a); jaw = 1 - 0.24 * smooth(0.0, -0.9, y); row.append(V(x * 0.155 * jaw, 3.02 + y * 0.195, 0.03 + z * 0.17 * (jaw * 0.6 + 0.4)))
        g.append(row)
    surf(b, g, lambda i, j: m, True)
    b.sweep([V(0, 3.05, -0.135), V(0, 3.0, -0.165), V(0, 2.985, -0.14)], [0.012, 0.022, 0.012], [0.012, 0.02, 0.01], shade(m, 0.05), 6); b.sweep([V(-0.04, 2.945, -0.128), V(0, 2.935, -0.142), V(0.04, 2.945, -0.128)], [0.007, 0.012, 0.007], [0.007, 0.01, 0.007], shade(m, -0.15), 5)
    for s in (-1, 1): b.sweep([V(s * 0.03, 3.035, -0.138), V(s * 0.062, 3.025, -0.132), V(s * 0.095, 3.04, -0.112)], [0.006, 0.011, 0.005], [0.006, 0.01, 0.005], shade(m, -0.25), 5); b.sweep([V(s * 0.025, 3.08, -0.135), V(s * 0.065, 3.09, -0.13), V(s * 0.105, 3.07, -0.108)], [0.007] * 3, [0.007] * 3, shade(m, -0.1), 5)
    # hair in locks, over her shoulders and down her back
    for k in range(13):
        a = -0.25 + 3.64 * k / 12; o = V(math.cos(a), 0, math.sin(a)); front = k in (0, 12); L = 0.95 + 0.3 * H(9, k)
        p = [V(0, 3.2, 0.05) + o * 0.05, V(0, 3.13, 0.05) + o * 0.165, V(0, 2.95, 0.06) + o * 0.21, V(0, 2.72, 0.08) + o * (0.25 if not front else 0.23), V(0, 2.72 - L * 0.4, 0.12) + o * 0.27 + V(0.03 * math.sin(k * 2), 0, 0), V(0, 2.72 - L * 0.78, 0.14) + o * 0.22 + V(0.07 * math.sin(k * 2 + 1), 0, 0.03)]
        if front: p = [q + V(0, 0, -0.1) if i > 2 else q for i, q in enumerate(p)]
        b.sweep(p, [0.03, 0.05, 0.055, 0.055, 0.045, 0.006], [0.02, 0.032, 0.034, 0.034, 0.028, 0.004], shade(m, -0.08 + 0.1 * (k % 2)), 6)
    lathe(b, (0, 3.13, 0.04), [(0.172, -0.02), (0.18, 0.02), (0.17, 0.05), (0.155, 0.03)], 14, gold)
    for k in range(9):
        a = math.tau * k / 9 - math.pi / 2; o = D(a); h = 0.2 if k else 0.3; p = V(0, 3.16, 0.04) + o * 0.17; b.sweep([p, p + UP * h * 0.6 + o * 0.03, p + UP * h + o * 0.05], [0.026, 0.02, 0.006], [0.018, 0.014, 0.005], gold, 5); b.lump(tuple(p + UP * (h + 0.015) + o * 0.05), (0.02,) * 3, WHITE, k, 0, 0)
        if k % 2: b.sweep([p + UP * h * 0.5 + o * 0.025, p + UP * h * 0.75 + D(a + 0.5) * 0.06], [0.014, 0.004], [0.01, 0.004], gold, 4)
    arm = lambda s, e, w, t: (tube([(s, 0.07, 1), (Vector(s).lerp(Vector(e), 0.5), 0.062, 1), (e, 0.052, 1), (Vector(e).lerp(Vector(w), 0.6), 0.048, 1), (w, 0.034, 1), (t, 0.045, 0.6)], 8, m), b.sweep([Vector(e).lerp(Vector(w), 0.72), Vector(e).lerp(Vector(w), 0.84)], [0.05] * 2, [0.05] * 2, gold, 8))
    arm((-0.2, 2.66, 0.06), (-0.4, 2.42, -0.02), (-0.36, 2.2, -0.26), (-0.33, 2.15, -0.36)); arm((0.2, 2.66, 0.06), (0.43, 2.68, -0.08), (0.49, 2.98, -0.22), (0.5, 3.1, -0.25))
    for k in range(5): a = k * 1.26; b.sweep([V(0.5, 3.08, -0.25) + D(a) * 0.03, V(0.5, 3.16, -0.25) + D(a) * 0.085, V(0.5, 3.23, -0.25) + D(a) * 0.09], [0.014, 0.013, 0.008], [0.014, 0.013, 0.008], m, 5)
    b.turned((0.5, 3.12, -0.25), [(0, 0), (0.09, 0.1), (0.085, 0.24), (0, 0.42)], hexc('#8ff6ee'), 6, 1)

def fish(b, col):
    """A stone fish standing on its chin, its tail up against the pedestal behind it."""
    b.sweep([V(0, 0.1, -0.5), V(0, 0.18, -0.34), V(0, 0.34, -0.14), V(0, 0.62, 0.0), V(0, 0.92, 0.04), V(0, 1.12, -0.04)], [0.07, 0.13, 0.15, 0.12, 0.07, 0.035], [0.08, 0.14, 0.15, 0.1, 0.05, 0.03], col, 10)
    for s in (-1, 1): ribbon(b, [V(0, 1.1, -0.03), V(s * 0.1, 1.24, -0.08), V(s * 0.22, 1.34, -0.16)], V(s * 0.6, -0.7, 0).normalized(), 0.08, 0.1, 0.2, col, light(col, 0.15), 1); b.sphere(V(s * 0.115, 0.27, -0.36), 0.035, shade(col, -0.35), 5, 7); ribbon(b, [V(s * 0.13, 0.3, -0.16), V(s * 0.25, 0.3, -0.1), V(s * 0.34, 0.24, -0.02)], V(0, 1, 0.3).normalized(), 0.07, 0.1, 0.2, shade(col, -0.05), col, 2)
    b.sweep([V(-0.06, 0.1, -0.52), V(0, 0.085, -0.56), V(0.06, 0.1, -0.52)], [0.035] * 3, [0.03] * 3, shade(col, 0.08), 6)

def fountain(b):
    M = 48; lob = lambda a, i: 1 + 0.035 * abs(math.sin(a * 6))
    lathe(b, (0, 0, 0), [(3.0, -1), (3.0, 0.12), (3.12, 0.16), (3.12, 0.26), (2.98, 0.32), (2.96, 0.5), (3.12, 0.56), (3.2, 0.64), (3.12, 0.72), (2.82, 0.72), (2.74, 0.64), (2.68, 0.1), (0, 0.1)], M, lambda i, j: MOSS if i > 11 else TRIM if i in (1.5, 2.5, 6.5, 7.5, 8.5, 9.5) else shade(STONE, -0.06 if int(j) % 4 == 0 else 0), lob)
    for k in range(12): a = math.tau * (k + 0.5) / 12; scallop(b, tuple(D(a) * 3.02 + UP * 0.31), 0.24, TRIM, 0.25, -a - math.pi / 2)
    lathe(b, (0, 0, 0), [(1.0, 0.0), (0.98, 0.16), (0.8, 0.24), (0.56, 0.4), (0.44, 0.75), (0.5, 1.05), (0.7, 1.2), (1.15, 1.42), (1.32, 1.6), (1.26, 1.63), (0.9, 1.5), (0, 1.45)], 24, lambda i, j: shade(TRIM, -0.08 if int(j) % 2 else 0.02), lambda a, i: 1 + (0.05 * abs(math.sin(a * 6)) if i > 6 else 0))
    for k in range(4): b.stack.append(b.xf @ Matrix.Rotation(k * math.pi / 2 + 0.785, 4, 'Y') @ Matrix.Translation((0, 0.08, -0.62))); fish(b, shade(STONE, 0.08)); b.stack.pop()
    b.lump((0.05, 1.72, 0.08), (0.62, 0.42, 0.55), STONE, 702, 2, 0.16); queen(b)

def column(b, seed=1):
    for y, s in ((-0.1, 1.2), (0.12, 1.02)): b.box((0, y, 0), (s, 0.24, s), TRIM)
    lathe(b, (0, 0.24, 0), [(0.5, 0), (0.53, 0.06), (0.5, 0.12), (0.44, 0.15), (0.45, 0.19), (0.43, 0.23)], 20, TRIM); y = 0.47
    for k in range(4): r = 0.41 - 0.014 * k; lathe(b, (0.03 * (H(seed, k) - 0.5), y, 0), [(r * 0.97, 0), (r, 0.03), (r * 0.985, 0.85), (r * 0.95, 0.88)], 24, lambda i, j, k=k: shade(STONE, (H(seed, k + 20) - 0.5) * 0.14 - (0.14 if int(j) % 2 else 0)), lambda a, i: 1 - 0.05 * (0.5 - 0.5 * math.cos(a * 12))); y += 0.88
    lathe(b, (0, y, 0), [(0.37, 0), (0.41, 0.04), (0.37, 0.08), (0.36, 0.2), (0.42, 0.42), (0.5, 0.54)], 16, TRIM)
    for row in (0, 1):
        for k in range(8): a = math.tau * (k + 0.5 * row) / 8; o = D(a); h = 0.3 + 0.2 * row; ribbon(b, [V(0, y + 0.06, 0) + o * 0.36, V(0, y + h * 0.6, 0) + o * 0.42, V(0, y + h, 0) + o * 0.5, V(0, y + h + 0.03, 0) + o * 0.6, V(0, y + h - 0.06, 0) + o * 0.63], UP.cross(o).normalized(), 0.12, -0.25, 0.25, shade(TRIM, -0.1 + 0.08 * row), light(TRIM, 0.2), k)
    b.box((0, y + 0.6, 0), (1.12, 0.14, 1.12), TRIM)

def anchor(b, col=hexc('#5b5750')):
    rust = hexc('#8a5a3c'); b.sweep([V(0, 0.1, 0), V(0, 1.9, 0)], [0.085, 0.06], [0.07, 0.05], col, 8)
    for s in (-1, 1): b.sweep([V(0, 0.08, 0), V(s * 0.35, 0.16, 0), V(s * 0.62, 0.42, 0), V(s * 0.72, 0.72, 0)], [0.09, 0.08, 0.065, 0.03], [0.07, 0.065, 0.055, 0.03], mix(col, rust, 0.4), 8); b.sweep([V(s * 0.5, 0.52, 0), V(s * 0.74, 0.66, 0), V(s * 0.8, 0.86, 0)], [0.05, 0.15, 0.01], [0.03, 0.03, 0.01], rust, 6)
    b.sweep([V(0, 1.72, -0.62), V(0, 1.75, 0), V(0, 1.72, 0.62)], [0.05, 0.085, 0.05], [0.05, 0.085, 0.05], WOODL, 8)
    def link(at, rx, ry, r, B, c): pts = [Vector(at) + (B @ V(math.cos(math.tau * i / 10) * rx, math.sin(math.tau * i / 10) * ry, 0)) for i in range(11)]; b.sweep(pts, [r] * 11, [r] * 11, c, 6)
    link((0, 2.02, 0), 0.14, 0.14, 0.035, Matrix.Identity(3), col)
    p = V(0, 2.2, 0)
    for k in range(11): t = k / 10; q = V(1.9 * t, 2.2 - 2.2 * smooth(0, 0.8, t) + 0.08, -0.5 * t * t); link(q, 0.075, 0.12, 0.024, Matrix.Rotation(1.57 * (k % 2), 3, 'Y') @ Matrix.Rotation(-0.9 if t < 0.8 else 1.5, 3, 'Z'), mix(col, rust, 0.3 + 0.4 * (k % 2)))

def amphora(b, col=hexc('#c07a52')):
    lathe(b, (0, 0, 0), [(0.05, 0), (0.09, 0.04), (0.2, 0.28), (0.25, 0.5), (0.2, 0.7), (0.085, 0.84), (0.075, 0.96), (0.12, 1.02), (0.1, 1.04), (0.05, 0.98)], 14, lambda i, j: shade(col, -0.35) if i in (3.5,) and int(j) % 2 else light(col, 0.2) if i in (2.5, 4.5) else col)
    for s in (-1, 1): b.sweep([V(s * 0.08, 0.95, 0), V(s * 0.22, 0.92, 0), V(s * 0.24, 0.78, 0), V(s * 0.19, 0.69, 0)], [0.022] * 4, [0.03] * 4, col, 6)

def figurehead(b, wood=hexc('#a8794a')):
    """A mermaid leaning out from the stem, her hair blown back along it, gilt left in the folds."""
    b.stack.append(b.xf @ Matrix.Translation((0, -2.02, 0))); queen(b, wood, hexc('#d9a94a')); b.stack.pop()

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('RuinLook', (30, 30, 9), (0.55, 0.6, 0.5), 'Grass')
    def one(nm, x, z, fn, *a): b = FB(); fn(b, *a); b.build(nm, x, z) if z else b.build(nm, x); print(nm, sum(len(f) - 2 for f in b.f), 'triangles')
    if VIEW in ('fountain', 'queen'): one('fountain', 0, 0, fountain)
    else: one('column', -2.2, 0, column); one('anchor', -0.6, 0, anchor); one('amphora', 1.9, 0, amphora)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'fountain': ((0, 0, 1.2), (-3.4, 8.6, 4.2), 40), 'queen': ((0.15, 0, 2.55), (-1.1, 3.6, 3.1), 50), 'bits': ((0, 0, 1.6), (0.6, 8.2, 3.0), 44)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
