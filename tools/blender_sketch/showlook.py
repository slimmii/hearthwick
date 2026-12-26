# The furniture to show things off on (game metres, y up, fronts at -z, the wall at z = +0.7): a trophy board with laurels
# round a painted shield, a fluted marble plinth with a tasselled cushion, a long shelf of three carved niches, a glass case
# on a panelled foot with a brass roof, and a treasure cabinet lined with velvet, six places under a crown; and the padlock one buys for a chest. Each place is
# marked by a stand-in stone; where they are is SPOTS (PropMeshes.Show.cs has the same). Ports to
# Scripts/Building/PropMeshes.Show.cs. Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/showlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: all, small, case, cabinet, lock)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'proplook.py').read().rsplit('if bpy.app.background:', 1)[0])
BACK = 0.7
MARBLE, MARBLED, VELVET, VELVETD, NIGHT = hexc('#efe9df'), hexc('#d3cabb'), hexc('#a5344a'), hexc('#7d2438'), hexc('#2f3f73')
F, R_ = V(0, 0, -1), V(1, 0, 0)
SPOTS = {'board': [(0, 1.17, 0.5)], 'plinth': [(0, 1.09, 0)], 'shelf': [(-0.92, 1.29, 0.46), (0, 1.29, 0.46), (0.92, 1.29, 0.46)], 'case': [(0, 0.99, 0)],
         'cabinet': [(x, y, 0.42) for y in (0.9, 1.44) for x in (-0.84, 0, 0.84)]}

def name_plate(b, c, w=0.26, h=0.075):
    """A brass plate with a name on it, held by two rivets."""
    c = Vector(c); b.round_box(tuple(c), (w, h, 0.014), 0.006, GOLD, 1); box3(b, c + F * 0.009, R_, F, w - 0.03, h - 0.026, 0.004, light(GOLD, 0.35))
    for s in (-1, 1): rivet(b, tuple(c + V(s * (w / 2 - 0.012), 0, -0.007)), (0, 0, -1), 0.007, dark(GOLD, 0.25))
def tassel(b, p, s=1.0):
    p = Vector(p); b.sphere(tuple(p), 0.02 * s, GOLD, 5, 8); b.lathe(tuple(p - Y * 0.09 * s), [(0.026 * s, 0), (0.022 * s, 0.03 * s), (0.01 * s, 0.075 * s)], light(GOLD, 0.15), 8)
def pillow_on(b, c, w, h, col=VELVET, tassels=True):
    cushion(b, c, w, h, w, col, 8, GOLD); c = Vector(c)
    if tassels:
        for sx in (-1, 1):
            for sz in (-1, 1): tassel(b, c + V(sx * w * 0.47, -0.005, sz * w * 0.47))
def laurel(b, foot, side, h, seed):
    """Half a wreath: a bowed twig with leaves in pairs and a few gold berries."""
    f = Vector(foot); keys = [f + V(side * (0.03 + 0.41 * math.sin(math.pi * (0.06 + 0.74 * t))), h * t, 0) for t in (0, .2, .4, .6, .8, 1)]
    pipe(b, [tuple(k) for k in keys], 0.011, dark(GOLD, 0.25), 12, 5); q = smooth3([tuple(k) for k in keys], 9)
    for i in range(1, 10):
        p = Vector(q[i]); d = (Vector(q[i]) - Vector(q[i - 1])).normalized(); o = d.cross(F)
        for s in (-1, 1):
            way = (d * 0.75 + o * s * 0.7).normalized(); L = 0.125 - 0.005 * i; m = p + way * L * 0.5 + F * 0.02; w = way.cross(F) * L * 0.23
            for e in (-1, 1): b._emit([p, m, m + w * e - F * 0.012, p + way * L], [(0, 1, 2), (1, 3, 2)], shade((LEAFD, LEAF)[(i + (s > 0)) % 2], 0.08 * e), False)
        if i % 3 == 1: b.sphere(tuple(p + F * 0.025), 0.018, GOLD, 5, 7)

# ------------------------------------------------------------------ the trophy board
def board(b, paint=hexc('#3f6fa8')):
    z = BACK - 0.02; y0 = 1.42
    out = [(-0.36, 0.42), (-0.2, 0.40), (0, 0.47), (0.2, 0.40), (0.36, 0.42), (0.385, 0.1), (0.33, -0.17), (0.2, -0.36), (0, -0.48), (-0.2, -0.36), (-0.33, -0.17), (-0.385, 0.1)]
    for k, d0, d1, col in ((1.0, 0, 0.045, WK), (0.92, 0.04, 0.065, GOLD), (0.86, 0.06, 0.072, paint)): plate(b, [(x * k, y0 + y * k) for x, y in out], z - d1, z - d0, col)
    for x in (-0.18, 0, 0.18): box3(b, V(x, y0 + 0.02, z - 0.074), R_, F, 0.012, 0.52 - abs(x) * 0.5, 0.005, light(paint, 0.16))
    rosette(b, (0, y0 + 0.31, z - 0.075), R_, F, 0.075, WHITE)
    for s in (-1, 1): laurel(b, (0, y0 - 0.53, z - 0.035), s, 0.98, s)
    b.lathe((0, y0 - 0.55, z - 0.07), [(0.0, 0), (0.045, 0.02), (0.05, 0.05), (0.03, 0.08), (0, 0.09)], GOLD, 10)
    # the shelf it stands on: a half round on a carved corbel
    n = 14; g = [V(math.cos(math.pi * i / n) * 0.27, 0, -math.sin(math.pi * i / n) * 0.3) for i in range(n + 1)]
    for r, ya, yb, col in ((1.0, 1.125, 1.165, WL), (0.86, 1.09, 1.125, WK)):
        for i in range(n): a, c = g[i] * r, g[i + 1] * r; o = V(0, 0, z - 0.06); b.quad(o + a + Y * ya, o + c + Y * ya, o + c + Y * yb, o + a + Y * yb, col)
        b._emit([V(0, yb, z - 0.06) + p * r for p in g], [tuple(range(n + 1))], light(col, 0.06), False); b._emit([V(0, ya, z - 0.06) + p * r for p in g], [tuple(range(n + 1))], dark(col, 0.2), False)
    b.lathe((0, 1.0, z - 0.1), [(0.0, -0.1), (0.05, -0.07), (0.075, 0), (0.12, 0.06), (0.17, 0.09)], WD, 12, 0.7)
    name_plate(b, (0, 1.0, z - 0.2)); b.box((0, 1.0, z - 0.17), (0.05, 0.05, 0.06), WK)

# ------------------------------------------------------------------ the plinth
def plinth(b, col=VELVET):
    b.round_box((0, 0.05, 0), (0.72, 0.1, 0.72), 0.02, MARBLED, 2); b.round_box((0, 0.13, 0), (0.62, 0.07, 0.62), 0.025, MARBLE, 2)
    b.lathe((0, 0.16, 0), [(0.285, 0), (0.3, 0.025), (0.285, 0.055), (0.25, 0.065), (0.245, 0.085), (0.262, 0.1), (0.24, 0.12)], MARBLE, 28)
    # the shaft, fluted: twelve hollows, their ends rounded
    M = 48; rows = [(0.28, 0.236, 0), (0.33, 0.232, 0.6), (0.36, 0.23, 1), (0.66, 0.214, 1), (0.69, 0.213, 0.6), (0.74, 0.212, 0)]; g = []
    for y, r, k in rows: g.append([V(math.cos(math.tau * j / M) * (r - 0.02 * k * max(0, math.sin(math.tau * j / 4)) ), y, math.sin(math.tau * j / M) * (r - 0.02 * k * max(0, math.sin(math.tau * j / 4)))) for j in range(M)])
    for i, (y, r, k) in enumerate(rows): g[i] = [V(math.cos(math.tau * j / M), 0, math.sin(math.tau * j / M)) * (r - 0.022 * k * (0, .8, 1, .8)[j % 4]) + Y * y for j in range(M)]
    grid(b, g, lambda i, j: MARBLE if j % 4 in (0, 3) else MARBLED, True)
    b.lathe((0, 0.74, 0), [(0.212, 0), (0.232, 0.012), (0.232, 0.03), (0.214, 0.04), (0.216, 0.055), (0.29, 0.11), (0.3, 0.13), (0.29, 0.14)], MARBLE, 28)
    b.lathe((0, 0.752, 0), [(0.234, 0), (0.24, 0.009), (0.234, 0.018)], GOLD, 28)
    for k in range(12): a = math.tau * (k + 0.5) / 12; b.sphere((math.cos(a) * 0.262, 0.825, math.sin(a) * 0.262), 0.024, WHITE, 5, 8)
    b.round_box((0, 0.905, 0), (0.66, 0.055, 0.66), 0.016, MARBLE, 2); b.round_box((0, 0.944, 0), (0.6, 0.03, 0.6), 0.012, MARBLED, 1)
    pillow_on(b, (0, 1.01, 0), 0.5, 0.14, col); name_plate(b, (0, 0.52, -0.245)); b.box((0, 0.52, -0.225), (0.2, 0.05, 0.03), dark(GOLD, 0.2))

# ------------------------------------------------------------------ the shelf of three niches
def shelf(b, wood=WD, paint=hexc('#5fa38f')):
    z = BACK - 0.02; w = 2.76; y0 = 1.2
    b.round_box((0, y0 + 0.02, z - 0.23), (w, 0.055, 0.46), 0.016, WL, 2); b.round_box((0, y0 - 0.03, z - 0.21), (w - 0.1, 0.045, 0.4), 0.012, WK, 1)
    b.beam((-w / 2 + 0.06, y0 + 0.0, z - 0.463), (w / 2 - 0.06, y0 + 0.0, z - 0.463), 0.012, 0.012, GOLD)
    for i, x in enumerate((-0.92, 0, 0.92)):
        hw, top = 0.42, 0.42; n = 10
        arc = [(x + hw * math.cos(math.pi * k / n), y0 + 0.05 + top + 0.2 * math.sin(math.pi * k / n)) for k in range(n + 1)]
        plate(b, [(x + hw, y0 + 0.045)] + arc + [(x - hw, y0 + 0.045)], z - 0.03, z, paint if i != 1 else hexc('#b5503c'))
        for k in range(n): b.beam((arc[k][0], arc[k][1], z - 0.03), (arc[k + 1][0], arc[k + 1][1], z - 0.03), 0.05, 0.06, WL)
        rosette(b, (x, y0 + 0.05 + top + 0.2, z - 0.072), R_, F, 0.066, WHITE); b.lathe((x, y0 + 0.045 + top + 0.15, z - 0.04), [(0, 0)], WL, 3) if False else None
        b.round_box((x, y0 + 0.062, z - 0.24), (0.34, 0.03, 0.3), 0.01, WK, 1); cushion(b, (x, y0 + 0.085, z - 0.24), 0.3, 0.05, 0.26, VELVET, 6, None)
        name_plate(b, (x, y0 - 0.028, z - 0.418), 0.24, 0.05)
    for x in (-1.36, -0.46, 0.46, 1.36): turned(b, (x * 0.985, y0 + 0.045, z - 0.05), 0.46, 0.036, WL, 10, GOLD)
    for x in (-1.15, 0, 1.15):   # brackets: a scroll under the board
        plate2 = [(0, 0), (0.36, 0), (0.33, -0.06), (0.2, -0.1), (0.12, -0.2), (0.07, -0.33), (0, -0.36)]
        for s in (-1, 1): b._emit([V(x + s * 0.03, y0 - 0.05 + yy, z - zz) for zz, yy in plate2], [tuple(range(7))], WD, False)
        for i in range(7): (za, ya), (zb, yb) = plate2[i], plate2[(i + 1) % 7]; b.quad(V(x - 0.03, y0 - 0.05 + ya, z - za), V(x + 0.03, y0 - 0.05 + ya, z - za), V(x + 0.03, y0 - 0.05 + yb, z - zb), V(x - 0.03, y0 - 0.05 + yb, z - zb), WK)
        for s in (-1, 1): scroll(b, V(x + s * 0.034, y0 - 0.14, z - 0.1), V(0, 0, -1), Y, 0.055, 0.015, 0.4, 1.3, 0.011, GOLD)

# ------------------------------------------------------------------ the glass case
def case(b, paint=hexc('#2f5f6f'), glass=True):
    w = 0.92; h0 = 0.76
    for sx in (-1, 1):
        for sz in (-1, 1): b.lathe((sx * 0.4, 0, sz * 0.4), [(0.03, 0), (0.062, 0.02), (0.07, 0.05), (0.05, 0.085), (0.03, 0.1)], WK, 10)
    b.round_box((0, 0.125, 0), (w + 0.04, 0.06, w + 0.04), 0.02, WK, 2); b.box((0, 0.42, 0), (w - 0.1, 0.56, w - 0.1), WD)
    for a in range(4):
        n = V(math.sin(a * math.pi / 2), 0, -math.cos(a * math.pi / 2)); u = V(math.cos(a * math.pi / 2), 0, math.sin(a * math.pi / 2))
        for s in (-1, 1): panel(b, n * (w / 2 - 0.05) + u * s * 0.19 + Y * 0.42, u, n, 0.35, 0.5, WL, paint, 0.05, 0.026)
        rosette(b, n * (w / 2 - 0.028) + u * 0.19 + Y * 0.42, u, n, 0.085, GOLD, WHITE); rosette(b, n * (w / 2 - 0.028) - u * 0.19 + Y * 0.42, u, n, 0.085, GOLD, WHITE)
    for sx in (-1, 1):
        for sz in (-1, 1): turned(b, (sx * 0.415, 0.15, sz * 0.415), 0.56, 0.036, WL, 10)
    b.round_box((0, h0 - 0.02, 0), (w + 0.06, 0.06, w + 0.06), 0.02, WK, 2); b.round_box((0, h0 + 0.02, 0), (w, 0.03, w), 0.01, GOLD, 1)
    # inside: a stepped velvet stand
    b.round_box((0, h0 + 0.055, 0), (0.7, 0.05, 0.7), 0.014, NIGHT, 1); b.round_box((0, h0 + 0.1, 0), (0.5, 0.05, 0.5), 0.014, light(NIGHT, 0.1), 1); cushion(b, (0, h0 + 0.16, 0), 0.38, 0.1, 0.38, VELVET, 8, GOLD)
    H_ = 1.56; q = 0.39
    for sx in (-1, 1):
        for sz in (-1, 1): b.lathe((sx * q, h0 + 0.03, sz * q), [(0.03, 0), (0.03, 0.03), (0.017, 0.045), (0.015, 0.4), (0.02, 0.41), (0.015, 0.42), (0.015, H_ - h0 - 0.1), (0.028, H_ - h0 - 0.08), (0.028, H_ - h0 - 0.03)], GOLD, 10)
    for y in (H_,):
        for a in range(4): n = V(math.sin(a * math.pi / 2), 0, -math.cos(a * math.pi / 2)); u = V(math.cos(a * math.pi / 2), 0, math.sin(a * math.pi / 2)); b.beam(tuple(n * q - u * (q + 0.03) + Y * y), tuple(n * q + u * (q + 0.03) + Y * y), 0.045, 0.045, GOLD)
    # the roof: four curved ribs of brass to a finial, glass between
    prof = [(q, H_ + 0.01), (q * 0.93, H_ + 0.09), (q * 0.7, H_ + 0.17), (q * 0.38, H_ + 0.225), (0.05, H_ + 0.25)]
    for sx in (-1, 1):
        for sz in (-1, 1): b.sweep([V(sx * r, y, sz * r) for r, y in prof], [0.03] * 5, [0.03] * 5, GOLD, 6)
    b.lathe((0, H_ + 0.235, 0), [(0.075, 0), (0.08, 0.02), (0.05, 0.035), (0.03, 0.06), (0.055, 0.1), (0.05, 0.13), (0.02, 0.15), (0.012, 0.2), (0, 0.23)], GOLD, 12)
    for a in range(4):
        n = V(math.sin(a * math.pi / 2), 0, -math.cos(a * math.pi / 2)); u = V(math.cos(a * math.pi / 2), 0, math.sin(a * math.pi / 2))
        scroll(b, n * (q + 0.012) + Y * (H_ - 0.07) - u * 0.3, u, -Y, 0.055, 0.012, 0, 1.2, 0.008, GOLD); scroll(b, n * (q + 0.012) + Y * (H_ - 0.07) + u * 0.3, -u, -Y, 0.055, 0.012, 0, 1.2, 0.008, GOLD)
    name_plate(b, (0, h0 - 0.02, -w / 2 - 0.036), 0.3, 0.05)

# ------------------------------------------------------------------ the treasure cabinet
def cabinet(b, wood=hexc('#7d4a32'), lining=NIGHT):
    w, d = 2.72, 0.52; zc = BACK - d / 2; fz = zc - d / 2; dk, li = dark(wood, 0.28), light(wood, 0.14)
    for x in (-1.27, -0.42, 0.42, 1.27):
        for sz in (-1, 1): b.lathe((x, 0, zc + sz * 0.19), [(0.03, 0), (0.065, 0.02), (0.075, 0.05), (0.05, 0.09), (0.035, 0.1)], dk, 10)
    b.round_box((0, 0.125, zc), (w + 0.06, 0.06, d + 0.06), 0.02, dk, 2); b.box((0, 0.46, zc), (w, 0.62, d), wood)
    for i, x in enumerate((-0.88, 0, 0.88)):
        panel(b, (x, 0.36, fz - 0.002), R_, F, 0.8, 0.38, li, hexc('#2f3f73') if i != 1 else hexc('#a5344a'), 0.055, 0.03); rosette(b, (x, 0.36, fz - 0.03), R_, F, 0.1, GOLD, WHITE)
        b.round_box((x, 0.665, fz - 0.008), (0.78, 0.15, 0.03), 0.012, li, 1)
        for s in (-1, 1): b.sphere((x + s * 0.24, 0.665, fz - 0.04), 0.024, GOLD, 6, 9)
        name_plate(b, (x, 0.665, fz - 0.03), 0.26, 0.06)
    b.round_box((0, 0.795, zc - 0.015), (w + 0.1, 0.05, d + 0.08), 0.018, light(wood, 0.22), 2)
    # the upper part, open: velvet behind, sides, two boards, turned columns between the bays
    yb, yt = 0.82, 1.92
    b.box((0, (yb + yt) / 2, BACK - 0.02), (w - 0.06, yt - yb, 0.03), lining)
    for i in range(27):   # (tufted: buttons in a net)
        x = (i % 9 - 4) * 0.3 + (0.15 if (i // 9) % 2 else 0); y = 1.0 + (i // 9) * 0.32
        if abs(x) < 1.28: b.sphere((x, y, BACK - 0.037), 0.016, GOLD, 4, 7)
    for s in (-1, 1): b.box((s * (w / 2 - 0.04), (yb + yt) / 2, zc + 0.03), (0.07, yt - yb, d - 0.08), wood)
    b.round_box((0, 1.4, zc + 0.02), (w - 0.08, 0.045, d - 0.08), 0.012, li, 1); b.beam((-w / 2 + 0.08, 1.4, fz + 0.052), (w / 2 - 0.08, 1.4, fz + 0.052), 0.014, 0.014, GOLD)
    for x in (-1.3, -0.42, 0.42, 1.3): turned(b, (x, yb, fz + 0.045), yt - yb, 0.04, li, 12)
    for x in (-0.86, 0, 0.86):
        for s in (-1, 1): arch(b, (x + s * 0.4, 1.68, fz + 0.045), (-s, 0, 0), 0.4, 0.2, 0.04, 0.05, li)
        for y in (yb + 0.02, 1.43): b.round_box((x * 0.977, y + 0.012, 0.42), (0.36, 0.03, 0.3), 0.01, dk, 1); cushion(b, (x * 0.977, y + 0.036, 0.42), 0.32, 0.05, 0.26, VELVET, 6)
    # a cornice of three mouldings, teeth under it, and a crown on its crest
    for y, o, h, c in ((1.945, 0.05, 0.05, dk), (1.985, 0.1, 0.035, li), (2.02, 0.16, 0.04, dk)): b.round_box((0, y, zc - o * 0.3), (w + o, h, d + o * 0.6), 0.012, c, 1)
    for i in range(28): b.box((-1.31 + i * 0.097, 1.93, fz - 0.03), (0.045, 0.035, 0.03), li)
    crest(b, 1.5, 2.04, 2.08, fz - 0.02, fz + 0.04, wood, 0.2)
    c = V(0, 2.16, fz - 0.03)
    b.lathe(tuple(c - F * 0.02), [(0.1, 0), (0.105, 0.015), (0.1, 0.03)], GOLD, 14, 0.4)
    for k in range(5): x = (k - 2) * 0.045; b._emit([c + V(x - 0.022, 0.028, -0.02), c + V(x + 0.022, 0.028, -0.02), c + V(x * 1.25, 0.12 - abs(k - 2) * 0.012, -0.025)], [(0, 1, 2)], GOLD, False); b.sphere(tuple(c + V(x * 1.25, 0.128 - abs(k - 2) * 0.012, -0.025)), 0.012, (VELVET, WHITE)[k % 2], 4, 7)
    for s in (-1, 1): turned(b, (s * 1.32, 2.04, fz + 0.03), 0.12, 0.045, li, 10, GOLD)

# ------------------------------------------------------------------ the padlock one buys for a chest
LOCKBODY = [(-0.045, 0), (0.045, 0), (0.082, -0.022), (0.092, -0.07), (0.075, -0.125), (0.04, -0.158), (0, -0.17), (-0.04, -0.158), (-0.075, -0.125), (-0.092, -0.07), (-0.082, -0.022)]
def padlock(b, shut=True):
    """Hangs from the origin (the staple its shackle goes through), its face to -z: dark iron with a brass face; open, the body has dropped off one leg and swung aside."""
    top = 0.014; leg = 0.048; drop = -0.075 if shut else -0.125
    pipe(b, [(-leg, drop - 0.03, 0), (-leg, -0.045, 0), (-leg * 0.72, top - 0.016, 0), (0, top, 0), (leg * 0.72, top - 0.016, 0), (leg, -0.045, 0), (leg, -0.08, 0)], 0.0135, light(IRON, 0.35), 18, 8)
    m = Matrix.Translation((0, drop, 0)) if shut else Matrix.Translation((-leg, drop, 0)) @ Matrix.Rotation(math.radians(-24), 4, 'Z') @ Matrix.Translation((leg, 0, 0))
    b.stack.append(b.xf @ m)
    plate(b, LOCKBODY, -0.03, 0.026, IRON); mid = V(0, -0.082, 0)
    for k, z, c in ((0.8, -0.036, GOLD), (0.66, -0.040, light(GOLD, 0.25))): plate(b, [(x * k, mid.y + (y - mid.y) * k) for x, y in LOCKBODY], z, -0.028, c)
    b.lathe((0, 0, 0), [(0, 0)], IRON, 3) if False else None
    hole = [(0.016 * math.cos(math.tau * i / 8), -0.066 + 0.016 * math.sin(math.tau * i / 8)) for i in range(8)]
    plate(b, hole, -0.0425, -0.038, hexc('#2b2320')); plate(b, [(-0.006, -0.07), (0.006, -0.07), (0.012, -0.112), (-0.012, -0.112)], -0.0428, -0.038, hexc('#2b2320'))
    for x, y in ((-0.058, -0.038), (0.058, -0.038), (0, -0.142)): rivet(b, (x, y, -0.036), (0, 0, -1), 0.0085, dark(GOLD, 0.2))
    for x in (-leg, leg): b.lathe((x, -0.004, 0), [(0.022, 0), (0.022, 0.012), (0.016, 0.016)], GOLD, 10)
    b.stack.pop()
def lock_view(b):
    for x, shut in ((-0.2, True), (0.2, False)):
        b.stack.append(b.xf @ Matrix.Translation((x, 0.55, 0.2))); padlock(b, shut); b.stack.pop()
        b.box((x, 0.5, 0.29), (0.34, 0.5, 0.1), WD); box3(b, V(x, 0.55, 0.23), R_, F, 0.1, 0.16, 0.02, GOLD)
        pipe(b, [(x, 0.575, 0.225), (x, 0.57, 0.185), (x, 0.545, 0.18), (x, 0.535, 0.225)], 0.009, GOLD, 8, 6)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('ShowLook', (14, 14, 9), (0.62, 0.47, 0.33), 'Grass')
    ALL = {'board': (board, -3.4), 'plinth': (plinth, -2.3), 'shelf': (shelf, -0.3), 'case': (case, 1.85), 'cabinet': (cabinet, 4.0), 'lock': (lock_view, 0)}
    KEEP = {'all': tuple(ALL)[:5], 'lock': ('lock',), 'small': ('board', 'plinth', 'shelf'), 'case': ('case',), 'cabinet': ('cabinet',)}[VIEW]
    wl = FB(); wl.box((0.6, 1.5, BACK + 0.05), (13, 3, 0.1), hexc('#e8dcc0')); wl.build('wall', 0)
    for nm in KEEP:
        fn, x = ALL[nm]; b = FB(); b.stack.append(b.xf @ Matrix.Translation((x, 0, 0))); fn(b)
        n = sum(len(f) - 2 for f in b.f)
        for i, p in enumerate(SPOTS.get(nm, ())): b.lump((p[0], p[1] + 0.12, p[2]), (0.1, 0.13, 0.1), (hexc('#e0455a'), hexc('#4fb07a'), hexc('#5f8fe8'), hexc('#f2b53e'), hexc('#a46ad0'), hexc('#e8e4f4'))[i % 6], i + 3, 1, 0.2)
        b.stack.pop(); b.build(nm, 0); print(nm, n, 'triangles')
        if nm == 'case':
            g = FB(); q = 0.385
            for s in (-1, 1): g.quad(V(x - q, .8, s * q), V(x + q, .8, s * q), V(x + q, 1.55, s * q), V(x - q, 1.55, s * q), WHITE); g.quad(V(x + s * q, .8, -q), V(x + s * q, .8, q), V(x + s * q, 1.55, q), V(x + s * q, 1.55, -q), WHITE)
            g.build('glass', 0); ob = [o for o in bpy.data.objects if o.name.startswith('glass')][0]; m = bpy.data.materials.new('glass'); m.use_nodes = True
            bs = next(k for k in m.node_tree.nodes if k.type == 'BSDF_PRINCIPLED'); bs.inputs['Alpha'].default_value = 0.14; bs.inputs['Roughness'].default_value = 0.05; ob.data.materials.clear(); ob.data.materials.append(m)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'lock': ((0, -0.2, 0.47), (0.25, 1.1, 0.72), 45), 'all': ((0.6, 0, 1.0), (0.6, 9.6, 2.3), 38), 'small': ((-1.5, 0, 1.1), (-1.9, 5.6, 2.0), 40), 'case': ((1.85, 0, 0.95), (3.3, 3.6, 2.0), 45), 'cabinet': ((4.0, 0, 1.1), (3.1, 5.0, 2.0), 45)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
