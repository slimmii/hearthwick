# Farm animal sketches (game metres, y up, front -Z): cows, sheep, pigs, chickens and ducks, the wild dogs and the mountain
# goats (on white ground in a scene of their own, "Goat"), the polar bears of the caves ("PolarBear") and the dolphins of the sea ("Dolphin"), smooth and rounded like the characters. Each animal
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

# ---------------------------------------------------------------- dog (body at y 0.35; the head hangs on a neck pivot inside the chest at +(0, 0.07, -0.21);
# hips (+-0.1, -0.05, +-0.19); tail +(0, 0.1, 0.26); a tamed one wears a collar, a part of its own on the head's pivot)
# look: 0 a tan mutt, 1 black and tan, 2 white with brown patches, 3 a grey husky (pricked ears, a curled tail), 4 chocolate, 5 golden
DOG_LOOKS = [
    # coat, under (belly, chest, muzzle, paws), ears, patches, ears' kind, tail's kind
    ('#c98b4a', '#f4e6cc', '#8a5a3a', None, 'flop', 'plume'),
    ('#3a3236', '#c98b4a', '#2f2729', None, 'flop', 'whip'),
    ('#fbf7ee', '#fbf7ee', '#8a5a3a', '#8a5a3a', 'flop', 'whip'),
    ('#8a8d96', '#fbf7ee', '#6f727c', None, 'point', 'curl'),
    ('#6b4630', '#7d5438', '#553623', None, 'flop', 'whip'),
    ('#e2b060', '#f6e3b4', '#c98b4a', None, 'flop', 'plume'),
]
DOG_BODY_Y = 0.35
def dog(look=0, collar=False):
    coat, under, earc, patch, ears, tailk = DOG_LOOKS[look]
    coat = hexc(coat); under = hexc(under); earc = hexc(earc); patch = hexc(patch) if patch else None
    nose = hexc('#2f2729'); red = hexc('#c4473a'); gold = hexc('#f2c14e')
    husky = look == 3
    rnd = random.Random(look * 5 + 11)
    patches = [(rnd.uniform(0.1, 0.9), (0.0 if i % 2 == 0 else 0.5) + rnd.uniform(-0.05, 0.16), rnd.uniform(0.12, 0.2), rnd.uniform(0.08, 0.13)) for i in range(5)] if patch else []
    N = 24; SEG = 24
    def belly(a, lo=0.6, hi=0.9):
        """How much a point around the body (0..1, 0.75 underneath) is on the pale underside (a soft edge)."""
        k = min(1.0, max(0.0, min(a - lo, hi - a) / 0.05)); return k * k * (3 - 2 * k)
    def body_col(i, j):
        t = i / N; a = j / SEG
        c = mix(coat, patch, patch_k(patches, t, a)) if patch else coat
        k = belly(a, 0.52, 0.98) if husky else belly(a)
        if t < 0.25: k = max(k, belly(a, 0.5, 1.0) * (1 - t / 0.25))                    # a bib on the chest
        return mix(c, under, k)
    def body(b):
        k = smooth([(0.03, -0.27, 0.125, 0.14), (0.0, -0.14, 0.165, 0.18), (0.005, 0.03, 0.158, 0.165), (0.03, 0.17, 0.142, 0.145), (0.04, 0.28, 0.115, 0.12)], N)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], coat, SEG, 2.3, body_col)
    def head(b):
        # the neck, from inside the chest up to the skull (the husky's white throat)
        b.sweep([(0, -0.05, 0.08), (0, 0.05, -0.02), (0, 0.13, -0.09)], [0.125, 0.115, 0.105], [0.13, 0.118, 0.108], coat, 14, 2.2,
                (lambda i, j: mix(coat, under, belly(j / 14, 0.55, 0.95))) if husky else None)
        # a big round skull, the cheeks full, narrowing to the muzzle
        k = smooth([(0.21, -0.02, 0.125, 0.12), (0.23, -0.13, 0.168, 0.155), (0.22, -0.24, 0.16, 0.14), (0.19, -0.32, 0.11, 0.092)], 10)
        def skull_col(i, j):
            a = j / 18
            if husky: return mix(coat, under, max(belly(a, 0.5, 1.0), 1.0 if i >= 8 else 0.0))          # a white face under a grey cap
            if patch: return patch if (i <= 6 and 1 <= j <= 6) else coat                                # a patch over one eye
            return coat
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], coat, 18, 2.4, skull_col)
        # the muzzle: short and soft, the nose a dark button on its tip
        b.sweep([(0, 0.172, -0.29), (0, 0.16, -0.39), (0, 0.155, -0.455)], [0.095, 0.084, 0.07], [0.08, 0.068, 0.058], under, 14, 2.3)
        b.ellipsoid((0, 0.186, -0.502), (0.037, 0.028, 0.026), nose, 6, 10)
        eyes(b, 0.086, 0.262, -0.318, 0.036)
        if look == 1:                                                                    # tan brows
            for sx in (-1, 1): b.sphere((sx * 0.078, 0.322, -0.305), 0.021, under, 5, 8)
        for sx in (-1, 1):
            if ears == 'flop':                                                           # ears hanging down beside the cheeks
                with b.push((sx * 0.13, 0.33, -0.12), axis=(0, 0, 1), deg=sx * -72):
                    b.ellipsoid((sx * 0.09, 0, 0), (0.115, 0.032, 0.078), earc, 6, 10)
            else:                                                                        # pricked ears, pink inside
                b.sweep([(sx * 0.095, 0.32, -0.1), (sx * 0.115, 0.42, -0.105), (sx * 0.125, 0.5, -0.11)], [0.062, 0.045, 0.0], [0.032, 0.024, 0.0], earc, 8)
                b.sweep([(sx * 0.098, 0.345, -0.128), (sx * 0.114, 0.415, -0.128), (sx * 0.12, 0.465, -0.128)], [0.036, 0.026, 0.0], [0.012, 0.01, 0.0], Pink, 6)
    def collar_part(b):
        # (round the neck, at right angles to it; a gold tag hangs in front)
        c = Vector((0, 0.055, -0.025)); n = Vector((0, 0.82, -0.57)).normalized(); u = Vector((1, 0, 0)); v = n.cross(u)
        b.tube([c + (u * math.cos(math.tau * i / 16) + v * math.sin(math.tau * i / 16)) * 0.124 for i in range(17)], 0.021, red, 6, False)
        b.sphere(c + v * 0.142 + Vector((0, -0.012, 0)), 0.027, gold, 5, 8)
    def leg(b):
        b.lathe((0, 0, 0), [(0.0, 0.08), (0.055, 0.064), (0.073, 0.0), (0.066, -0.09), (0.055, -0.17), (0.053, -0.24)], coat, 10)
        b.ellipsoid((0, -0.262, -0.02), (0.065, 0.04, 0.082), under, 6, 10)              # the paw
    def tail(b):
        if tailk == 'curl':                                                               # bushy, curled up over the back
            b.sweep([(0, -0.02, -0.05), (0, 0.06, 0.07), (0, 0.18, 0.1), (0, 0.26, 0.02), (0, 0.22, -0.07)], [0.045, 0.06, 0.066, 0.056, 0.03], [0.045, 0.06, 0.066, 0.056, 0.03], coat, 10, 2.0,
                    lambda i, j: under if i >= 3 else coat)
        else:
            w = [0.038, 0.052, 0.05, 0.03] if tailk == 'plume' else [0.032, 0.03, 0.025, 0.017]
            b.sweep([(0, -0.02, -0.05), (0, 0.04, 0.07), (0, 0.13, 0.14), (0, 0.23, 0.16)], w, w, coat, 8, 2.0,
                    (lambda i, j: under if i >= 2 else coat) if tailk == 'plume' else None)
    hips = [(-0.1, -0.05, -0.19), (0.1, -0.05, -0.19), (-0.1, -0.05, 0.19), (0.1, -0.05, 0.19)]
    Y = DOG_BODY_Y
    parts = [((0, Y, 0), body), ((0, Y + 0.07, -0.21), head), ((0, Y + 0.1, 0.26), tail)] + [((h[0], Y + h[1], h[2]), leg) for h in hips]
    if collar: parts.insert(2, ((0, Y + 0.07, -0.21), collar_part))
    return parts

# ---------------------------------------------------------------- mountain goat (body at y 0.62; the head hangs on a neck pivot inside the chest at
# +(0, 0.1, -0.33); hips (+-0.15, -0.14, +-0.27); tail +(0, 0.13, 0.42)): white and shaggy, a hump over the shoulders, a
# beard, short dark horns swept back, dark hooves. A kid is the same goat smaller, with buds for horns and no beard.
GOAT_BODY_Y = 0.62
def goat(kid=False):
    coat = hexc('#ebe3d0'); under = dark(coat, 0.09); horn = hexc('#3a3236'); hoof = hexc('#4a3d3a'); nose = hexc('#2f2729')
    N = 26; SEG = 26
    def body(b):
        # a deep chest and a hump over the shoulders, slimmer behind; the coat a shade darker under the belly
        k = smooth([(0.02, -0.4, 0.2, 0.25), (0.08, -0.25, 0.27, 0.35), (0.03, 0.0, 0.27, 0.31), (0.0, 0.24, 0.25, 0.28), (0.03, 0.42, 0.17, 0.19)], N)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], coat, SEG, 2.3, lambda i, j: under if 0.62 < j / SEG < 0.88 else coat)
        # shaggy: the coat hangs down over the belly in a scalloped skirt, longest at the chest
        for i in range(6):
            t = i / 5; z = -0.3 + t * 0.6
            for sx in (-1, 1):
                b.ellipsoid((sx * (0.185 - 0.02 * t), -0.15 - 0.03 * (1 - t), z), (0.09, 0.15 - 0.05 * t, 0.095), coat if i % 2 else under, 6, 10)
        b.sweep([(0, -0.16, -0.36), (0, -0.3, -0.34), (0, -0.4, -0.3)], [0.13, 0.1, 0.0], [0.1, 0.08, 0.0], coat, 8)       # the chest's bib
    def head(b):
        # the neck, from inside the chest up to the poll, shaggy in front
        b.sweep([(0, -0.07, 0.1), (0, 0.06, -0.04), (0, 0.17, -0.14)], [0.17, 0.15, 0.125], [0.2, 0.17, 0.14], coat, 14, 2.2)
        # a long face, broad between the eyes, narrowing to the muzzle
        k = smooth([(0.23, -0.1, 0.125, 0.12), (0.22, -0.2, 0.13, 0.12), (0.17, -0.31, 0.1, 0.09), (0.125, -0.4, 0.078, 0.066)], 9)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], coat, 16, 2.4)
        b.ellipsoid((0, 0.14, -0.455), (0.04, 0.028, 0.022), nose, 5, 8)                                    # nose
        if not kid:
            b.sweep([(0, 0.08, -0.37), (0, -0.03, -0.36), (0, -0.15, -0.33)], [0.045, 0.05, 0.0], [0.04, 0.045, 0.0], coat, 8)   # the beard
        for sx in (-1, 1):
            if kid:                                                                                         # buds
                b.sweep([(sx * 0.055, 0.31, -0.13), (sx * 0.06, 0.37, -0.12)], [0.024, 0.0], [0.024, 0.0], horn, 7)
            else:                                                                                           # horns: up and swept back to a point
                b.sweep([(sx * 0.055, 0.31, -0.14), (sx * 0.065, 0.42, -0.13), (sx * 0.078, 0.51, -0.08), (sx * 0.09, 0.56, 0.0)], [0.034, 0.03, 0.022, 0.0], [0.034, 0.03, 0.022, 0.0], horn, 8)
            with b.push((sx * 0.115, 0.27, -0.09), axis=(0, 0, 1), deg=sx * -12):                            # ears: leaves held out to the sides, pink inside
                b.ellipsoid((sx * 0.08, 0, 0), (0.095, 0.03, 0.05), coat, 6, 8)
                b.ellipsoid((sx * 0.085, 0, -0.028), (0.06, 0.016, 0.03), Pink, 5, 8)
        eyes(b, 0.114, 0.235, -0.25, 0.04)
    def leg(b):
        # sturdy, with shaggy breeches at the top; cloven hooves (two toes)
        b.lathe((0, 0, 0), [(0.0, 0.12), (0.085, 0.1), (0.115, 0.0), (0.11, -0.1), (0.075, -0.2), (0.058, -0.3), (0.056, -0.385)], coat, 12)
        for sx in (-1, 1):
            b.lathe((sx * 0.028, 0, -0.012), [(0.04, -0.375), (0.05, -0.39), (0.054, -0.47), (0.0, -0.48)], hoof, 8, 1.35)
    def tail(b):
        b.sweep([(0, -0.03, -0.05), (0, 0.04, 0.03), (0, 0.12, 0.05)], [0.05, 0.055, 0.0], [0.04, 0.045, 0.0], coat, 8)
    hips = [(-0.15, -0.14, -0.27), (0.15, -0.14, -0.27), (-0.15, -0.14, 0.27), (0.15, -0.14, 0.27)]
    Y = GOAT_BODY_Y
    def big_head(b):
        # (the head a little bigger than life, like the other animals')
        with b.push((0, 0, 0)):
            b.stack[-1] = b.stack[-1] @ Matrix.Scale(1.14, 4); head(b)
    return [((0, Y, 0), body), ((0, Y + 0.1, -0.33), big_head), ((0, Y + 0.13, 0.42), tail)] + [((h[0], Y + h[1], h[2]), leg) for h in hips]

# ---------------------------------------------------------------- polar bear (body at y 0.8; the head hangs on a neck pivot inside the chest at
# +(0, 0.04, -0.56); hips (+-0.22, -0.2, -0.38) and (+-0.23, -0.18, 0.4); tail +(0, 0.1, 0.62)): the bear of the caves. Long and
# heavy, the rump a little higher than the shoulders, a long low neck and a small head with a straight snout, round little
# ears, a black nose; thick legs on broad paws with dark claws. Cream white, a shade warmer underneath. A cub is the same
# bear drawn at 0.46, its head bigger for its body (BEAR_CUB_HEAD) and rounder in the snout.
BEAR_BODY_Y = 0.8
BEAR_HEAD = 1.12; BEAR_CUB_HEAD = 1.4
def polar_bear(cub=False):
    coat = hexc('#f2ecdc'); under = hexc('#e3d8c0'); nose = hexc('#262022'); claw = hexc('#3b3230'); inner = hexc('#cbbfae')
    N = 30; SEG = 28
    def body(b):
        # the shoulders, the long back rising to the rump, the coat warmer under the belly
        k = smooth([(0.0, -0.64, 0.25, 0.29), (0.02, -0.44, 0.36, 0.4), (0.03, -0.12, 0.38, 0.41), (0.07, 0.2, 0.385, 0.42), (0.09, 0.44, 0.33, 0.37), (0.07, 0.62, 0.17, 0.2)], N)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], coat, SEG, 2.2, lambda i, j: under if 0.6 < j / SEG < 0.9 else coat)
        # a thick ruff of fur over the shoulders, and the haunches
        for sx in (-1, 1):
            b.ellipsoid((sx * 0.17, -0.02, -0.4), (0.19, 0.3, 0.25), coat, 8, 12)
            b.ellipsoid((sx * 0.17, -0.03, 0.38), (0.2, 0.31, 0.27), coat, 8, 12)
    def head(b):
        # the long neck, low out of the chest
        b.sweep([(0, -0.04, 0.16), (0, 0.04, -0.06), (0, 0.1, -0.24)], [0.25, 0.21, 0.17], [0.28, 0.23, 0.18], coat, 16, 2.2)
        # the skull: flat on top, narrowing straight to the snout (a cub's shorter and rounder)
        snout = 0.82 if cub else 1.0
        k = smooth([(0.13, -0.22, 0.165, 0.16), (0.15, -0.34, 0.18, 0.165), (0.13, -0.44, 0.14, 0.13),
                    (0.1, -0.44 - 0.1 * snout, 0.1, 0.09), (0.09, -0.44 - 0.17 * snout, 0.072, 0.066)], 10)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], coat, 18, 2.4, lambda i, j: under if i >= 8 and 0.55 < j / 18 < 0.95 else coat)
        z = -0.44 - 0.17 * snout
        b.ellipsoid((0, 0.112, z - 0.02), (0.045, 0.034, 0.03), nose, 6, 10)                       # the nose
        b.sweep([(0, 0.055, z + 0.04), (0, 0.045, z + 0.1)], [0.03, 0.0], [0.012, 0.0], nose, 6)        # the mouth's line
        eyes(b, 0.088, 0.205, -0.42, 0.028)
        for sx in (-1, 1):                                                                          # small round ears
            with b.push((sx * 0.12, 0.27, -0.28), axis=(0, 0, 1), deg=sx * -20):
                b.ellipsoid((0, 0.03, 0), (0.05, 0.045, 0.028), coat, 6, 10)
                b.ellipsoid((0, 0.03, -0.012), (0.03, 0.028, 0.016), inner, 5, 8)
    def leg(b):
        # a thick leg, its round top inside the body, on a broad paw with four dark claws
        b.lathe((0, 0, 0), [(0.0, 0.16), (0.13, 0.13), (0.165, 0.0), (0.15, -0.16), (0.122, -0.32), (0.112, -0.42), (0.125, -0.49)], coat, 14)
        b.ellipsoid((0, -0.52, -0.045), (0.135, 0.085, 0.17), coat, 8, 12)
        for i in range(4):
            x = (i - 1.5) * 0.052
            b.ellipsoid((x, -0.55, -0.205), (0.018, 0.018, 0.03), claw, 4, 6)
    def tail(b):
        b.ellipsoid((0, 0, 0.02), (0.06, 0.06, 0.07), coat, 6, 10)
    hips = [(-0.22, -0.2, -0.38), (0.22, -0.2, -0.38), (-0.23, -0.18, 0.4), (0.23, -0.18, 0.4)]
    Y = BEAR_BODY_Y; hs = BEAR_CUB_HEAD if cub else BEAR_HEAD
    def scaled_head(b):
        with b.push((0, 0, 0)):
            b.stack[-1] = b.stack[-1] @ Matrix.Scale(hs, 4); head(b)
    return [((0, Y, 0), body), ((0, Y + 0.04, -0.56), scaled_head), ((0, Y + 0.1, 0.62), tail)] + [((h[0], Y + h[1], h[2]), leg) for h in hips]

def build_bears():
    """The polar bears, on white ground in a scene of their own ("PolarBear"): a bear, her cub (drawn at 0.46), an ice block."""
    sc = sketch_scene('PolarBear', (5, 4, 4), (0.86, 0.9, 0.95), 'SnowGround'); out = []
    out.append(assemble('polar_bear', polar_bear(), -0.8, 0, sc))
    cub = assemble_ob('polar_bear_cub', polar_bear(True), 1.2, 0.3, sc); cub[0].scale = (0.46, 0.46, 0.46); out.append(cub[1])
    b = FB(); b.lump((0, 0.25, 0), (0.6, 0.35, 0.5), hexc('#b4d6e8'), 7, 1, 0.2, 0.08); b.build('bear_ice', 0.6, -1.5, sc)
    print(', '.join(out))

def build_goats():
    """The mountain goats, on white ground in a scene of their own ("Goat"): a billy, a nanny's kid (the same parts at 0.58)."""
    sc = sketch_scene('Goat', (5, 4, 4), (0.86, 0.9, 0.95), 'SnowGround'); out = []
    out.append(assemble('goat', goat(), -0.9, 0, sc))
    kid = assemble_ob('goat_kid', goat(True), 0.7, 0, sc); kid[0].scale = (0.58, 0.58, 0.58); out.append(kid[1])
    # a grey rock to stand it against
    b = FB(); b.lump((0, 0.3, 0), (0.9, 0.5, 0.7), hexc('#8d8a86'), 5, 1, 0.2, 0.1); b.build('goat_rock', 0.2, -1.6, sc)
    print(', '.join(out))

# ---------------------------------------------------------------- dolphin (the body's origin is the waterline: it swims with the
# back and the fin out of the water; the head hangs on a pivot at +(0, 0, -0.4), the tail at +(0, 0, 0.35), both inside the
# body): a friendly bottlenose of the sea off the coast. A round melon of a forehead over a short beak with a smile, a fin on
# the back that leans back, flippers, a tail stock that is narrow and tall, round flukes. Blue-grey on the back, pale
# under. A calf is the same dolphin drawn at 0.6 (DOLPHIN_CALF).
DOLPHIN_CALF = 0.6
def dolphin():
    back = hexc('#6f8ea8'); belly = hexc('#e4ebee'); fin = dark(back, 0.08); mouth = hexc('#3f4f5e')
    N = 22; SEG = 26
    def col(j): return belly if 0.56 < j / SEG < 0.94 else back
    def body(b):
        k = smooth([(0.0, -0.3, 0.26, 0.26), (0.0, -0.1, 0.27, 0.27), (0.0, 0.1, 0.26, 0.265), (-0.01, 0.42, 0.17, 0.19)], N)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], back, SEG, 2.1, lambda i, j: col(j))
        # the fin on the back, leaning back
        with b.push((0, 0.22, 0.02), axis=(1, 0, 0), deg=-40):
            b.ellipsoid((0, 0.1, 0), (0.035, 0.2, 0.11), fin, 8, 12)
        # flippers, held out and back
        for sx in (-1, 1):
            with b.push((sx * 0.21, -0.13, -0.22), axis=(0, 1, 0), deg=sx * -40):
                with b.push((0, 0, 0), axis=(0, 0, 1), deg=sx * 42):
                    b.ellipsoid((sx * 0.09, 0, 0.02), (0.13, 0.028, 0.065), fin, 6, 10)
        b.ellipsoid((0, 0.255, -0.3), (0.025, 0.012, 0.018), mouth, 4, 8)                          # the blowhole
    def head(b):
        # the melon (a round forehead), then the short beak
        k = smooth([(0.0, 0.12, 0.235, 0.235), (0.012, 0.0, 0.245, 0.245), (0.0, -0.12, 0.2, 0.19), (-0.05, -0.22, 0.1, 0.08), (-0.065, -0.36, 0.065, 0.05)], 12)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], back, SEG, 2.2, lambda i, j: belly if (0.56 < j / SEG < 0.94) or (i >= 10 and 0.5 < j / SEG) else back)
        # the smile, from the tip of the beak curving up toward the eye
        for sx in (-1, 1):
            b.tube([(sx * 0.062, -0.075, -0.33), (sx * 0.085, -0.072, -0.24), (sx * 0.14, -0.05, -0.17), (sx * 0.175, -0.015, -0.135)], 0.007, mouth, 5)
        eyes(b, 0.2, 0.035, -0.09, 0.03)
    def tail(b):
        # the tail stock, narrow and tall, then two round flukes swept back
        k = smooth([(0.0, -0.05, 0.17, 0.19), (0.0, 0.22, 0.11, 0.14), (0.0, 0.46, 0.055, 0.085), (0.0, 0.6, 0.035, 0.05)], 12)
        b.sweep([(0, r[0], r[1]) for r in k], [r[2] for r in k], [r[3] for r in k], back, SEG, 2.1, lambda i, j: col(j))
        for sx in (-1, 1):
            with b.push((sx * 0.02, 0, 0.6), axis=(0, 1, 0), deg=sx * 30):
                b.ellipsoid((sx * 0.15, 0, 0.03), (0.17, 0.026, 0.085), fin, 6, 12)
    return [((0, 0, 0), body), ((0, 0, -0.4), head), ((0, 0, 0.35), tail)]

def build_dolphins():
    """The dolphins, on sea-blue ground in a scene of their own ("Dolphin"): a grown one lifted out of the water, a calf
    (the same parts at 0.6), and one at the waterline as it swims."""
    sc = sketch_scene('Dolphin', (5, 4, 4), (0.24, 0.55, 0.66), 'SeaGround'); out = []
    d = assemble_ob('dolphin', dolphin(), -1.0, 0, sc); d[0].location.z = 0.3; out.append(d[1])
    calf = assemble_ob('dolphin_calf', dolphin(), 0.9, 0.4, sc); calf[0].scale = (DOLPHIN_CALF,) * 3; calf[0].location.z = 0.2; out.append(calf[1])
    swim = assemble_ob('dolphin_swim', dolphin(), 0.0, -1.8, sc); out.append(swim[1])
    print(', '.join(out))

def assemble_ob(name, parts, x, z, sc):
    b = FB()
    for off, fn in parts:
        with b.push(off): fn(b)
    return b.build(name, x, z, sc), f'{name} {b.tris}t'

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
    dogs = [('dog_mutt', dog(0)), ('dog_black_tan', dog(1, True)), ('dog_patched', dog(2)), ('dog_husky', dog(3, True)), ('dog_chocolate', dog(4)), ('dog_golden', dog(5, True))]
    x = -4.0
    for n, p in dogs: out.append(assemble(n, p, x, 7, sc)); x += 1.6
    print(', '.join(out))

# exec with GOAT_ONLY = True set beforehand to build only the goats' scene, BEAR_ONLY = True only the polar bears',
# DOLPHIN_ONLY = True only the dolphins'
_only = [k for k in ('GOAT_ONLY', 'BEAR_ONLY', 'DOLPHIN_ONLY') if globals().get(k)]
if not _only: build_animals()
if not _only or 'GOAT_ONLY' in _only: build_goats()
if not _only or 'BEAR_ONLY' in _only: build_bears()
if not _only or 'DOLPHIN_ONLY' in _only: build_dolphins()
