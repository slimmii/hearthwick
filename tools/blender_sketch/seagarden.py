# What grows on the sea floor (Scripts/SeaLife/SeaGardenMeshes.cs): corals (branching, a fan, a brain, a table), tube
# sponges, anemones, kelp, sea grass, rocks, a starfish, an urchin, a shell, and the sea lanterns that glow in the deep.
# Game metres, y up. Tinted parts are white here and coloured per instance in the game (a colour is put in for the look).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/seagarden.py').read()). Its own scene ("SeaGarden"), on sand.
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())
def D(a): return Vector((math.cos(a), 0, math.sin(a)))

def branch(b, c, tip, seed=1):
    """Staghorn: thick fingers forking twice."""
    def fork(p, d, l, r, n, s):
        q = p + d * l; m = p.lerp(q, 0.5) + Vector((H(s, 1) - 0.5, 0, H(s, 2) - 0.5)) * 0.06
        b.limb([p, m, q], [r, r * 0.86, r * (0.72 if n else 0.5)], c, 5, s, None, tip)
        if n == 0: return
        for k in range(2 if n == 1 else 3):
            a = math.tau * (k / (2 if n == 1 else 3)) + H(s, 3) * 6
            fork(q - d * 0.02, (d * 0.75 + D(a) * 0.62 + UP * 0.25).normalized(), l * 0.72, r * 0.74, n - 1, s * 7 + k + 1)
    b.lump((0, 0.02, 0), (0.16, 0.08, 0.16), dark(c, 0.15), seed, 0, 0.2)
    for k in range(4):
        a = math.tau * k / 4 + 0.4
        fork(D(a) * 0.05, (UP + D(a) * 0.55).normalized(), 0.26 + 0.08 * H(seed, k), 0.062, 2 if k % 2 else 1, seed * 100 + k)

def fan(b, c, rim):
    """A sea fan: a flat lattice standing across the current."""
    n = 11
    b.limb([(0, 0, 0), (0.01, 0.14, 0), (0, 0.24, 0)], [0.05, 0.035, 0.03], dark(c, 0.2), 5, 3)
    P = lambda i, t: Vector((math.sin((i / (n - 1) - 0.5) * 2.5) * t * (0.62 + 0.1 * H(i, 5)), 0.2 + math.cos((i / (n - 1) - 0.5) * 2.5) * t * (0.78 + 0.1 * H(i, 5)), 0.05 * math.sin(i * 1.3 + t * 3)))
    for i in range(n): b.limb([P(i, 0.0), P(i, 0.35), P(i, 0.7), P(i, 1)], [0.026, 0.02, 0.016, 0.008], c, 4, 10 + i, None, rim)
    for j in range(1, 10):
        t = j / 9.6
        for i in range(n - 1): b.limb([P(i, t), P(i + 1, min(1, t + 0.07 * (H(i, j) - 0.3)))], [0.011, 0.011], light(c, 0.1), 3, 40 + i * 9 + j)

def brain(b, c, groove):
    b.lump((0, 0.16, 0), (0.42, 0.34, 0.4), c, 21, 2, 0.05, 0.12, None, 0.0, lambda d: groove if math.sin(d.x * 13 + 2.4 * math.sin(d.z * 6)) * math.sin(d.z * 11 + 2 * math.sin(d.y * 7)) > 0.22 else None)

def table(b, c, under):
    b.limb([(0, -0.05, 0), (0.03, 0.18, 0), (0, 0.36, 0)], [0.12, 0.08, 0.13], under, 6, 31)
    b.turned((0, 0.36, 0), [(0.1, -0.02), (0.5, 0.06), (0.62, 0.1), (0.58, 0.13), (0.0, 0.1)], c, 11, 32, lambda i: [under, under, c, light(c, 0.12), c][i], lambda j: 1 + 0.13 * (H(33, j) - 0.5) * 2, 0.0, 0.03)
    for k in range(16):
        a = k * 2.4; r = 0.5 * math.sqrt((k + 0.5) / 16); p = D(a) * r + UP * 0.46
        b.limb([p, p + UP * 0.09 + D(a) * 0.02], [0.045, 0.02], light(c, 0.15), 4, 35 + k, None, light(c, 0.35))

def tubes(b, c):
    for k in range(5):
        a = math.tau * k / 5; h = 0.3 + 0.5 * H(41, k * 3 + 1); r = 0.08 + 0.035 * H(42, k); p = D(a) * 0.15; lean = D(a) * 0.12 * h
        rows = [(r * 0.75, 0), (r * 0.95, h * 0.5), (r * 1.12, h), (r * 0.72, h + 0.005), (r * 0.6, h - 0.1)]
        b.turned(p + lean * 0.5, rows, c, 7, 43 + k, lambda i: [dark(c, 0.15), c, light(c, 0.12), light(c, 0.2), dark(c, 0.45)][i], None, 0.1, 0.04)

def anemone(b, c, tip):
    b.turned((0, 0, 0), [(0.17, 0), (0.13, 0.08), (0.17, 0.17), (0.0, 0.16)], dark(c, 0.25), 9, 51)
    for k in range(26):
        a = k * 2.39996; r = 0.15 * math.sqrt((k + 0.5) / 26); out = 0.35 + 1.2 * r / 0.15
        p = D(a) * r + UP * 0.15; h = 0.2 + 0.05 * H(52, k)
        b.limb([p, p + UP * h * 0.55 + D(a) * 0.05 * out, p + UP * h + D(a) * 0.13 * out], [0.021, 0.019, 0.016], c, 4, 60 + k, None, tip)

def kelp(b, c, h=6.0, seed=70):
    """One plant: three stalks with long leaves, a float at each leaf's foot."""
    for s in range(3):
        a = math.tau * s / 3 + 0.5; foot = D(a) * 0.12; hh = h * (0.72 + 0.28 * H(seed, s)); n = 8
        pts = [foot + UP * hh * i / n + D(a + i * 0.8) * (0.1 + 0.05 * math.sin(i)) for i in range(n + 1)]
        b.limb(pts, [0.03 - 0.0022 * i for i in range(n + 1)], dark(c, 0.22), 4, seed + s)
        m = int(hh / 0.36)
        for k in range(m):
            t = (k + 1) / (m + 0.5); i = min(int(t * n), n - 1); p = pts[i].lerp(pts[i + 1], t * n - i); q = a + k * 2.4
            b.blade(p, p + D(q) * 0.62 * (1.1 - 0.45 * t) + UP * (0.42 + 0.2 * H(seed + s, k)), 0.15, c, -0.2, 3, light(c, 0.22))
            if k % 2 == 0: b.lump(p + D(q) * 0.045, (0.032, 0.045, 0.032), light(c, 0.3), seed + 9 + k, 0, 0.05)
    b.lump((0, 0.02, 0), (0.2, 0.09, 0.2), dark(c, 0.35), seed + 60, 0, 0.3)

def grass(b, c):
    for k in range(13):
        a = k * 2.4; r = 0.2 * math.sqrt(k / 13); h = 0.4 + 0.4 * H(90, k)
        b.blade(D(a) * r, D(a) * (r + 0.12) + UP * h, 0.024, c, 0.1, 2, light(c, 0.25))

def rock(b, seed, weed=None):
    g = hexc('#7f9197')
    b.lump((0, 0.25, 0), (0.75, 0.5, 0.62), g, seed, 1, 0.24, 0.12, (lambda n: hexc('#5f8f6a') if n.y > 0.55 else None) and (lambda n: hexc('#6f9a78') if n.y > 0.62 else g))
    b.lump((0.55, 0.1, 0.25), (0.34, 0.26, 0.3), dark(g, 0.08), seed + 1, 1, 0.22)

def star(b, c):
    for k in range(5):
        a = math.tau * k / 5; b.limb([(0, 0.03, 0), D(a) * 0.09 + UP * 0.03, D(a) * 0.18 + UP * 0.012], [0.05, 0.034, 0.012], c, 5, 100 + k, None, light(c, 0.2))
        for j in range(3): b.lump(D(a) * (0.03 + 0.045 * j) + UP * (0.072 - 0.013 * j), 0.009, light(c, 0.45), 105 + j, 0, 0.0)

def urchin(b, c):
    b.lump((0, 0.06, 0), 0.07, dark(c, 0.3), 110, 1, 0.05)
    for k in range(30):
        y = 1 - 1.5 * (k + 0.5) / 30; r = math.sqrt(max(0, 1 - y * y)); d = D(k * 2.39996) * r + UP * y
        b.limb([Vector((0, 0.06, 0)) + d * 0.06, Vector((0, 0.06, 0)) + d * 0.17], [0.008, 0.001], c, 3, 111 + k)

def lantern(b, c, glow):
    """A sea lantern: stalks that bow over, a glowing bud at each tip."""
    for k in range(4):
        a = math.tau * k / 4 + 0.3; h = 0.5 + 0.55 * H(120, k); p = [D(a) * 0.04, D(a) * 0.1 + UP * h * 0.55, D(a) * 0.2 + UP * h * 0.95, D(a) * 0.33 + UP * h * 0.93]
        b.limb(p, [0.026, 0.02, 0.014, 0.009], c, 5, 121 + k)
        q = p[-1]; b.lump(q - UP * 0.05, (0.055, 0.075, 0.055), glow, 125 + k, 1, 0.06)
        b.petals(q + UP * 0.0, 0.07, 4, light(c, 0.15), None, -0.5)
    for k in range(5): b.blade(D(k * 1.26) * 0.05, D(k * 1.26) * 0.25 + UP * 0.2, 0.035, c, 0.2, 2)

def build():
    sc = sketch_scene('SeaGarden', (7, 5, 7), (0.75, 0.68, 0.5), 'SeaSand')
    def put(f, x, z, *a, **k):
        b = FB(); f(b, *a, **k); b.build(f.__name__, x, z, sc); print(f.__name__, b.tris)
    put(branch, -3.6, 0, hexc('#f2806b'), hexc('#ffd9c8')); put(fan, -2.3, 0, hexc('#9a58c0'), hexc('#e0b0ea')); put(brain, -1.1, 0.1, hexc('#e8b04e'), hexc('#b9803a'))
    put(table, 0.2, 0, hexc('#5cb8a6'), hexc('#3f7f78')); put(tubes, 1.5, 0, hexc('#e8c93e')); put(anemone, 2.5, 0.2, hexc('#e88cc0'), hexc('#fff0f6')); put(grass, 3.4, 0, hexc('#5fae5a'))
    put(rock, -3.0, 1.6, 7); put(star, -1.4, 1.5, hexc('#ee7f3b')); put(urchin, -0.6, 1.5, hexc('#5f4a8f')); put(lantern, 0.6, 1.6, hexc('#2f7f8a'), hexc('#9ffcf0'))
    put(kelp, 5.2, -1.2, hexc('#6f8f3a'))
    b = FB(); b.capsule((0, 0.35, 0), (0, 1.15, 0), 0.22, hexc('#7fb6e0'), 10); b.sphere((0, 1.5, 0), 0.24, hexc('#f2c9a0'), 8, 12); b.build('figure', 2.0, 1.8, sc)
build()
