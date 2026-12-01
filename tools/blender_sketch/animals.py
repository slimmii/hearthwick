# Farm animal sketches (game metres, y up, front -Z): cows, sheep, pigs, chickens and ducks, smooth and rounded like
# the characters. Each animal
# is a few parts (body, head, leg, tail) that the game hangs on nodes and animates; here they are put together standing
# still. Ports to Scripts/Ambient/AnimalMeshes.cs part by part.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/animals.py').read()). It builds its own scene ("Animals").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Ink = hexc('#2a2320'); White = hexc('#fbf7ee'); Pink = hexc('#f3b2b2'); Dark = hexc('#3a3236'); Orange = hexc('#f2a23a'); Red = hexc('#e0453a')

def eye(b, p, r, seed):
    b.lump(p, r, Ink, seed, 0, 0.04, 0.0)
    b.lump((p[0] * 1.05, p[1] + r * 0.45, p[2] - r * 0.55), r * 0.36, White, seed + 1, 0, 0.0, 0.0)

def ear(b, root, tip, w, col):
    b.blade(root, tip, w, col, 0.12, 1, dark(col, 0.04), 0.5)

# ---------------------------------------------------------------- cow: smooth and rounded like the characters and the horse
# (body at y 0.92; the head hangs on a neck pivot inside the chest at +(0, 0.08, -0.5); hips (+-0.22, -0.16, +-0.44); tail (0, 0.2, 0.76))
def smooth(keys, n):
    """Catmull-Rom through rows of numbers: n + 1 rows."""
    out = []; m = len(keys)
    for k in range(n + 1):
        u = k / n * (m - 1); i = min(int(u), m - 2); t = u - i
        p0 = keys[max(i - 1, 0)]; p1 = keys[i]; p2 = keys[i + 1]; p3 = keys[min(i + 2, m - 1)]
        out.append(tuple(0.5 * (2 * p1[c] + (p2[c] - p0[c]) * t + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * t * t + (3 * p1[c] - p0[c] - 3 * p2[c] + p3[c]) * t ** 3) for c in range(len(p1))))
    return out

def cow(look=0):
    coat = hexc('#b9733f') if look == 2 else White
    spot = Dark if look == 0 else hexc('#8a5a3b') if look == 1 else hexc('#f1e1c8')
    horn = hexc('#f4e3b0'); hoof = hexc('#4a3d3a'); muzzle = hexc('#f6bcbc')
    rnd = random.Random(look * 7 + 3)
    # patches: (along the body 0..1, around it 0..1 (0 left side, 0.25 back, 0.5 right side), size along, size around)
    patches = [(rnd.uniform(0.08, 0.92), (0.0 if i % 2 == 0 else 0.5) + rnd.uniform(-0.07, 0.13), rnd.uniform(0.1, 0.19), rnd.uniform(0.07, 0.12)) for i in range(6)] + [(0.42, 0.25, 0.16, 0.08)]
    N = 30; SEG = 32
    def body_col(i, j):
        t = i / N; a = j / SEG; k = 0.0
        for (pt, pa, st, sa) in patches:
            da = abs(a - pa); da = min(da, 1 - da)
            k = max(k, min(1.0, max(0.0, (1.0 - ((t - pt) / st) ** 2 - (da / sa) ** 2) * 4.0)))   # a soft edge, one quad wide
        return mix(light(coat, 0.06) if 0.66 < a < 0.84 else coat, spot, k * k * (3 - 2 * k))
    def body(b):
        k = smooth([(0.03, -0.44, 0.31, 0.33), (0.0, -0.26, 0.38, 0.4), (-0.04, 0.0, 0.41, 0.425), (-0.04, 0.24, 0.415, 0.425), (0.01, 0.46, 0.33, 0.34)], N)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], coat, SEG, 2.5, body_col)
        b.ellipsoid((0, -0.42, 0.3), (0.15, 0.1, 0.16), muzzle, 6, 12)                       # udder
        for sx in (-1, 1): b.ellipsoid((sx * 0.06, -0.51, 0.3), (0.022, 0.035, 0.022), dark(muzzle, 0.12), 4, 6)
    def head(b):
        # the neck, from inside the chest up to the poll
        b.sweep([(0, -0.04, 0.1), (0, 0.06, -0.12), (0, 0.16, -0.3)], [0.25, 0.22, 0.19], [0.28, 0.24, 0.2], coat, 14, 2.2)
        # the head: a broad forehead, round cheeks, a wide soft muzzle
        k = smooth([(0.2, -0.26, 0.2, 0.19), (0.2, -0.4, 0.225, 0.21), (0.15, -0.56, 0.19, 0.165), (0.11, -0.68, 0.18, 0.13), (0.1, -0.74, 0.17, 0.12)], 10)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], coat, 18, 2.5,
                lambda i, j: muzzle if i >= 7 else spot if i <= 4 and 2 <= j <= 7 else coat)
        for sx in (-1, 1):
            b.ellipsoid((sx * 0.075, 0.115, -0.862), (0.03, 0.022, 0.014), dark(muzzle, 0.4), 4, 8)        # nostrils
            b.ellipsoid((sx * 0.205, 0.235, -0.45), (0.022, 0.062, 0.052), Ink, 6, 10)                      # eyes
            b.sphere((sx * 0.222, 0.258, -0.47), 0.017, White, 4, 6)
            b.sweep([(sx * 0.12, 0.36, -0.3), (sx * 0.23, 0.42, -0.31), (sx * 0.28, 0.5, -0.33), (sx * 0.27, 0.57, -0.35)], [0.045, 0.04, 0.028, 0.0], [0.045, 0.04, 0.028, 0.0], horn, 8)
            with b.push((sx * 0.21, 0.29, -0.25), axis=(0, 0, 1), deg=sx * -18):                              # ears: a leaf, pink inside
                b.ellipsoid((sx * 0.1, 0, 0), (0.12, 0.035, 0.07), coat, 6, 10)
                b.ellipsoid((sx * 0.1, 0, -0.035), (0.08, 0.02, 0.045), muzzle, 5, 8)
        b.sweep([(0, 0.37, -0.25), (0, 0.41, -0.33), (0, 0.37, -0.42)], [0.09, 0.11, 0.05], [0.04, 0.05, 0.025], spot if look != 2 else hexc('#8a5a3b'), 10)   # forelock
    def leg(b):
        b.lathe((0, 0, 0), [(0.0, 0.19), (0.1, 0.17), (0.155, 0.06), (0.16, -0.08), (0.135, -0.24), (0.108, -0.36), (0.112, -0.42), (0.095, -0.5), (0.092, -0.58), (0.108, -0.64), (0.106, -0.665)], coat, 14, 1.15)
        b.lathe((0, 0, 0), [(0.1, -0.65), (0.125, -0.665), (0.14, -0.75), (0.134, -0.76), (0.0, -0.76)], hoof, 14, 1.15)
    def tail(b):
        b.sweep([(0, 0.02, -0.08), (0, -0.02, 0.05), (0, -0.3, 0.1), (0, -0.56, 0.1)], [0.035, 0.032, 0.024, 0.02], [0.035, 0.032, 0.024, 0.02], coat, 8)
        b.sweep([(0, -0.52, 0.1), (0, -0.64, 0.105), (0, -0.8, 0.09)], [0.035, 0.065, 0.0], [0.035, 0.065, 0.0], hexc('#8a5a3b') if look == 2 else spot, 8)
    hips = [(-0.22, -0.16, -0.44), (0.22, -0.16, -0.44), (-0.22, -0.16, 0.44), (0.22, -0.16, 0.44)]
    return [((0, 0.92, 0), body), ((0, 1.0, -0.5), head), ((0, 1.12, 0.76), tail)] + [((h[0], 0.92 + h[1], h[2]), leg) for h in hips]

def patch_k(patches, t, a):
    """How much a point (along 0..1, around 0..1) is inside one of the soft edged patches."""
    k = 0.0
    for (pt, pa, st, sa) in patches:
        da = abs(a - pa); da = min(da, 1 - da)
        k = max(k, min(1.0, max(0.0, (1.0 - ((t - pt) / st) ** 2 - (da / sa) ** 2) * 4.0)))
    return k * k * (3 - 2 * k)

def eyes(b, x, y, z, r):
    """Round ink eyes with a glint, like the characters'."""
    for sx in (-1, 1):
        b.ellipsoid((sx * x, y, z), (r * 0.55, r * 1.25, r), Ink, 6, 10)
        b.sphere((sx * (x + r * 0.42), y + r * 0.5, z - r * 0.45), r * 0.34, White, 4, 6)

# ---------------------------------------------------------------- sheep (body at y 0.54; head +(0, 0.13, -0.42); hips (+-0.17, -0.1, +-0.25))
def sheep():
    wool = hexc('#f6f2e6'); face = hexc('#4a3f42'); nose = hexc('#2f2729')
    def body(b):
        b.ellipsoid((0, 0, 0), (0.35, 0.32, 0.47), wool, 10, 16)
        # the fleece: even rows of round puffs around the barrel (none under the belly), a few along the back
        for zi in range(5):
            z = -0.36 + zi * 0.18; fat = 1.0 - 0.28 * abs(zi - 2) / 2
            for k in range(7):
                a = math.radians(-35 + k * 41.7 + (zi % 2) * 20)
                b.sphere((math.cos(a) * 0.25 * fat, math.sin(a) * 0.21 * fat + 0.02, z), 0.165 if (k + zi) % 2 else 0.15, dark(wool, 0.025) if (k + zi) % 3 == 0 else wool, 7, 10)
        b.sphere((0, 0.0, -0.4), 0.2, wool, 7, 10); b.sphere((0, 0.02, 0.4), 0.2, wool, 7, 10)   # chest and rump
        b.ellipsoid((0, 0.06, 0.56), (0.07, 0.09, 0.07), wool, 6, 8)                             # tail
    def head(b):
        b.sphere((0, -0.02, 0.12), 0.19, wool, 7, 10)                                            # woolly neck, into the body
        # a short round face, wider at the cheeks
        b.sweep([(0, 0.02, 0.0), (0, 0.0, -0.11), (0, -0.045, -0.2)], [0.15, 0.15, 0.115], [0.155, 0.15, 0.1], face, 14, 2.2)
        b.ellipsoid((0, -0.075, -0.3), (0.045, 0.028, 0.02), nose, 5, 8)                         # nose
        b.ellipsoid((0, 0.15, 0.0), (0.16, 0.11, 0.14), wool, 7, 10)                             # a woolly cap with a tuft
        b.sphere((0, 0.2, -0.08), 0.085, wool, 6, 8)
        for sx in (-1, 1):
            with b.push((sx * 0.14, 0.04, -0.06), axis=(0, 0, 1), deg=sx * -28):                  # ears: drooping leaves, pink inside
                b.ellipsoid((sx * 0.09, 0, 0), (0.11, 0.032, 0.058), face, 6, 8)
                b.ellipsoid((sx * 0.1, 0, -0.03), (0.07, 0.018, 0.034), Pink, 5, 8)
            b.sphere((sx * 0.098, 0.045, -0.165), 0.043, White, 6, 8)                            # big round eyes
            b.sphere((sx * 0.105, 0.042, -0.19), 0.026, Ink, 5, 8)
            b.sphere((sx * 0.115, 0.055, -0.208), 0.008, White, 3, 4)
    def leg(b):
        b.lathe((0, 0, 0), [(0.0, 0.1), (0.065, 0.08), (0.085, 0.0), (0.075, -0.14), (0.064, -0.28), (0.064, -0.375)], face, 10)
        b.lathe((0, 0, 0), [(0.062, -0.365), (0.074, -0.375), (0.08, -0.432), (0.0, -0.44)], nose, 10)
    hips = [(-0.17, -0.1, -0.25), (0.17, -0.1, -0.25), (-0.17, -0.1, 0.25), (0.17, -0.1, 0.25)]
    return [((0, 0.54, 0), body), ((0, 0.67, -0.42), head)] + [((h[0], 0.54 + h[1], h[2]), leg) for h in hips]

# ---------------------------------------------------------------- pig (body at y 0.42; head +(0, 0.05, -0.4); tail +(0, 0.1, 0.5); hips (+-0.16, -0.1, +-0.25))
def pig(look=0):
    pink = hexc('#f6b3b5'); skin = {2: hexc('#dc8b55'), 3: hexc('#3d3539')}.get(look, pink)
    snout = {2: hexc('#eba27c'), 3: hexc('#f2a3ab')}.get(look, hexc('#f39aa4')); spot = hexc('#3d3539'); trotter = hexc('#5e4a46')
    rnd = random.Random(17)
    patches = [(rnd.uniform(0.1, 0.9), (0.0 if i % 2 == 0 else 0.5) + rnd.uniform(-0.05, 0.15), rnd.uniform(0.09, 0.15), rnd.uniform(0.055, 0.095)) for i in range(7)] if look == 1 else []
    N = 40; SEG = 44
    def body_col(i, j):
        t = i / N
        if look == 3:                                                   # a pink saddle over the shoulders
            k = min(1.0, max(0.0, (1.0 - abs(t - 0.3) / 0.13) * 4.0)); return mix(skin, pink, k * k * (3 - 2 * k))
        return mix(skin, spot, patch_k(patches, t, j / SEG))
    def body(b):
        k = smooth([(0.0, -0.24, 0.25, 0.25), (0.0, -0.1, 0.3, 0.285), (-0.01, 0.1, 0.31, 0.29), (0.0, 0.26, 0.26, 0.26)], N)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], skin, SEG, 2.3, body_col)
    def head(b):
        b.sweep([(0, 0.0, 0.08), (0, 0.02, -0.06), (0, 0.0, -0.2)], [0.22, 0.215, 0.16], [0.21, 0.205, 0.15], skin, 14, 2.3)
        b.cyl((0, -0.025, -0.26), (0, -0.03, -0.375), 0.1, 0.092, snout, 14)                     # the snout: a flat disc on a short stub
        b.cyl((0, -0.03, -0.375), (0, -0.03, -0.385), 0.092, 0.08, light(snout, 0.08), 14)
        for sx in (-1, 1):
            b.ellipsoid((sx * 0.034, -0.03, -0.386), (0.016, 0.026, 0.008), dark(snout, 0.45), 4, 6)
            with b.push((sx * 0.13, 0.15, -0.04), axis=(1, 0, 0), deg=-50):                         # ears flopping forward
                b.ellipsoid((0, 0.07, 0), (0.07, 0.1, 0.022), skin if look == 3 else dark(skin, 0.06), 6, 8)
        eyes(b, 0.135, 0.07, -0.2, 0.034)
    def leg(b):
        b.lathe((0, 0, 0), [(0.0, 0.09), (0.06, 0.07), (0.084, 0.0), (0.08, -0.1), (0.068, -0.2), (0.066, -0.27)], skin, 10)
        b.lathe((0, 0, 0), [(0.064, -0.26), (0.074, -0.27), (0.078, -0.315), (0.0, -0.32)], trotter, 10)
    def tail(b):
        curl = []
        for i in range(13):
            t = i / 12; a = t * math.tau * 1.6
            curl.append((math.sin(a) * 0.04 * (1 - t * 0.3), (1 - math.cos(a)) * 0.035 + t * 0.03 - 0.02, t * 0.1 - 0.04))
        b.tube(curl, 0.017, skin, 6)
    hips = [(-0.16, -0.1, -0.25), (0.16, -0.1, -0.25), (-0.16, -0.1, 0.25), (0.16, -0.1, 0.25)]
    return [((0, 0.42, 0), body), ((0, 0.47, -0.4), head), ((0, 0.52, 0.5), tail)] + [((h[0], 0.42 + h[1], h[2]), leg) for h in hips]

# ---------------------------------------------------------------- chicken (body at y 0.22; head +(0, 0.12, -0.14); legs (+-0.055, -0.08, 0.01))
def chicken(f=White):
    def body(b):
        b.sweep([(0, 0.0, -0.08), (0, -0.01, 0.02), (0, 0.04, 0.13)], [0.12, 0.15, 0.09], [0.13, 0.145, 0.09], f, 12, 2.0)
        for sx in (-1, 1): b.ellipsoid((sx * 0.135, 0.01, 0.03), (0.035, 0.085, 0.13), dark(f, 0.08), 6, 8)      # wings
        for i in range(3):                                                                         # the tail: three feathers fanned up
            x = (i - 1) * 0.05
            b.sweep([(x * 0.5, 0.06, 0.15), (x, 0.17, 0.22), (x * 1.3, 0.27 - abs(i - 1) * 0.04, 0.26)], [0.04, 0.045, 0.0], [0.022, 0.022, 0.0], dark(f, 0.12) if i == 1 else dark(f, 0.04), 8)
    def head(b):
        b.sweep([(0, -0.07, 0.07), (0, 0.0, 0.01), (0, 0.06, -0.02)], [0.085, 0.07, 0.085], [0.085, 0.07, 0.085], f, 10)     # neck and head in one
        b.cyl((0, 0.06, -0.09), (0, 0.045, -0.18), 0.036, 0.0, Orange, 8)
        for i in range(3): b.ellipsoid((0, 0.15 + (0.02 if i == 1 else 0), -0.055 + i * 0.04), (0.018, 0.036, 0.03), Red, 5, 8)
        b.ellipsoid((0, -0.005, -0.09), (0.016, 0.036, 0.016), Red, 5, 6)
        for sx in (-1, 1):
            b.sphere((sx * 0.076, 0.085, -0.055), 0.019, Ink, 5, 6); b.sphere((sx * 0.086, 0.094, -0.064), 0.007, White, 3, 4)
    def leg(b):
        b.cyl((0, 0, 0), (0, -0.13, 0), 0.015, 0.012, Orange, 6)
        for k in (-1, 0, 1): b.cyl((0, -0.13, 0), (k * 0.035, -0.139, -0.06), 0.011, 0.005, Orange, 5)
        b.cyl((0, -0.13, 0), (0, -0.139, 0.03), 0.01, 0.005, Orange, 5)
    return [((0, 0.22, 0), body), ((0, 0.34, -0.14), head), ((-0.055, 0.14, 0.01), leg), ((0.055, 0.14, 0.01), leg)]

# ---------------------------------------------------------------- duck (afloat: body at the water line; head +(0, 0.16, -0.16))
def duck(look=0):
    bodyC = [hexc('#b9b3a6'), hexc('#a77a52'), White, hexc('#f6d743')][look]; headC = [hexc('#2f7d4a'), hexc('#8a6040'), White, hexc('#f6d743')][look]
    def body(b):
        # a boat of a body, the tail swept up to a point; the drake's breast chestnut
        b.sweep([(0, 0.05, -0.14), (0, 0.04, 0.0), (0, 0.06, 0.14), (0, 0.13, 0.25), (0, 0.19, 0.31)], [0.11, 0.15, 0.125, 0.06, 0.0], [0.1, 0.11, 0.09, 0.04, 0.0], bodyC, 14, 2.2,
                (lambda i, j: hexc('#8a4a3a') if i == 0 else bodyC) if look == 0 else None)
        for sx in (-1, 1): b.ellipsoid((sx * 0.125, 0.085, 0.04), (0.035, 0.06, 0.15), hexc('#7a6a5a') if look == 0 else dark(bodyC, 0.1), 6, 8)
    def head(b):
        b.sweep([(0, -0.1, 0.04), (0, -0.02, 0.01), (0, 0.05, 0.0)], [0.065, 0.052, 0.082], [0.065, 0.052, 0.082], headC, 10, 2.0,
                (lambda i, j: White if i == 1 else headC) if look == 0 else None)                  # neck and head in one (the drake's white collar)
        b.sweep([(0, 0.035, -0.06), (0, 0.03, -0.13), (0, 0.028, -0.16)], [0.036, 0.042, 0.036], [0.02, 0.014, 0.012], Orange, 8, 2.4)   # a flat bill
        for sx in (-1, 1):
            b.sphere((sx * 0.07, 0.075, -0.035), 0.017, Ink, 5, 6); b.sphere((sx * 0.078, 0.083, -0.043), 0.006, White, 3, 4)
    return [((0, 0.0, 0), body), ((0, 0.16, -0.16), head)]

def assemble(name, parts, x, z, sc):
    b = FB()
    for off, fn in parts:
        with b.push(off): fn(b)
    b.build(name, x, z, sc)
    return f'{name} {b.tris}t'

def build_animals():
    sc = sketch_scene('Animals', (14, 8, 8)); out = []
    row = [('cow_black', cow(0)), ('cow_brown', cow(1)), ('cow_ginger', cow(2)), ('sheep', sheep()), ('pig_pink', pig(0)), ('pig_spotted', pig(1)), ('pig_ginger', pig(2)), ('pig_saddle', pig(3))]
    x = -8.4
    for n, p in row: out.append(assemble(n, p, x, 0, sc)); x += 2.4
    small = [('chicken_white', chicken(White)), ('chicken_brown', chicken(hexc('#c98b4a'))), ('chicken_black', chicken(hexc('#3a3236'))), ('duck_drake', duck(0)), ('duck_hen', duck(1)), ('duck_white', duck(2)), ('duckling', duck(3))]
    x = -3.0
    for n, p in small: out.append(assemble(n, p, x, 3, sc)); x += 1.0
    print(', '.join(out))

build_animals()
