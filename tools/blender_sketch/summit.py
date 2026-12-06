# The summit cairn (game metres, y up): what stands on every peak of the mountains, a heap of flat stones under snow
# with a pole in it and a pennant. Ports to World/Summits.cs (Summits.Cairn). The sketch stands it on white ground with
# a figure for scale, in every pennant colour.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/summit.py').read()). It builds its own scene ("Summit").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Stone = hexc('#a7a59f'); Snow = hexc('#f4f7fa')
PoleH = 2.7
Pennants = [hexc('#d9553f'), hexc('#f2c14e'), hexc('#3b97b3'), hexc('#7a5ac8'), hexc('#3f9a5a'), hexc('#e07a3a')]

def cairn(b, seed=1, pennant=Pennants[0]):
    rnd = random.Random(seed)
    snow_on = lambda st: (lambda fn: Snow if fn.y > 0.62 else st)
    # the heap: flat stones, each smaller than the one under it and a little off its middle
    y = 0.0
    for i, (r, h) in enumerate(((0.7, 0.2), (0.58, 0.18), (0.47, 0.17), (0.37, 0.15), (0.27, 0.13))):
        st = light(Stone, rnd.uniform(0, 0.05)) if i % 2 else dark(Stone, rnd.uniform(0.02, 0.1))
        ox, oz = rnd.uniform(-0.06, 0.06), rnd.uniform(-0.06, 0.06)
        b.lump((ox, y + h, oz), (r, h, r * rnd.uniform(0.82, 1.0)), st, seed * 17 + i, 0 if i > 3 else 1, 0.12, 0.1, snow_on(st), 0.62)
        y += h * 1.7
    # stones fallen from it, lying round its foot
    for i in range(4):
        a = i * 1.7 + rnd.uniform(0, 0.6); d = rnd.uniform(0.8, 1.02); r = rnd.uniform(0.16, 0.26)
        st = dark(Stone, rnd.uniform(0, 0.1))
        b.lump((math.cos(a) * d, r * 0.5, math.sin(a) * d), (r, r * 0.7, r * 0.85), st, seed * 17 + 10 + i, 0, 0.2, 0.1, snow_on(st))
    # the pole stands in the heap, leaning a little; a knob on top
    lean = (0.1, 0.05)
    top = (lean[0], PoleH, lean[1])
    b.limb([(0, 0.9, 0), (lean[0] * 0.5, PoleH * 0.55, lean[1] * 0.5), top], [0.045, 0.04, 0.032], dark(P.Wood, 0.1), 6, seed)
    b.lump((top[0], top[1] + 0.03, top[2]), (0.06, 0.06, 0.06), hexc('#f2c14e'), seed + 3, 0, 0.05, 0.1)
    # the pennant: a long triangle with a notch, blown out to +x, sagging
    y0, y1 = PoleH - 0.06, PoleH - 0.56
    a0 = (top[0], y0, top[2]); a1 = (top[0], y1, top[2])
    m0 = (top[0] + 0.55, y0 - 0.12, top[2] + 0.1); m1 = (top[0] + 0.55, y1 + 0.02, top[2] + 0.1)
    t0 = (top[0] + 1.12, y0 - 0.3, top[2] - 0.04); t1 = (top[0] + 1.12, y1 + 0.02, top[2] - 0.04); notch = (top[0] + 0.9, (y0 + y1) * 0.5 - 0.1, top[2] + 0.02)
    dk = dark(pennant, 0.15)
    for (p, q, r3) in ((a0, a1, m1), (a0, m1, m0), (m0, m1, notch), (m0, notch, t0), (m1, t1, notch)):
        b.tri(p, q, r3, pennant); b.tri(p, r3, q, dk)
    # two prayer rags lower down the pole
    for i, c in enumerate((Pennants[(Pennants.index(pennant) + 2) % len(Pennants)], Pennants[(Pennants.index(pennant) + 4) % len(Pennants)])):
        yy = 2.0 - i * 0.3; px = lean[0] * yy / PoleH; pz = lean[1] * yy / PoleH
        p0 = (px, yy, pz); p1 = (px, yy - 0.2, pz); p2 = (px + 0.34, yy - 0.16 - 0.04 * i, pz + 0.05)
        b.tri(p0, p1, p2, c); b.tri(p0, p2, p1, dark(c, 0.15))

def figure(b):
    b.capsule((0, 0.3, 0), (0, 0.95, 0), 0.24, hexc('#7fb6e0'), 10)
    b.sphere((0, 1.2, 0), 0.25, hexc('#f2c9a0'), 8, 12)

def build():
    sc = sketch_scene('Summit', (12, 6, 6), (0.86, 0.9, 0.95), 'SnowGround')
    for i, col in enumerate(Pennants):
        b = FB(); cairn(b, i + 1, col); b.build(f'cairn_{i}', -7.5 + i * 3, 0, sc)
        if i == 0: print(f'cairn {b.tris}t')
    b = FB(); figure(b); b.build('figure', -6.2, 0.6, sc)

build()
