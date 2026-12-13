# The Crystal of the Sea and the giant clam it lies in on the sea floor (Scripts/Diving/SeaCrystalMeshes.cs): a six-sided
# spindle of sea-blue crystal with small shards round its foot, held in a cup of coral with three pearls; the clam two
# ribbed shells with a wavy lip, pearly inside, a ruffled mantle along the rim and a cushion in the middle where the
# crystal stands. Game metres, y up, the clam opens along -Z, the crystal stands on y = 0.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/seacrystal.py').read()). It builds its own scene ("SeaCrystal"),
# on sand.
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Deep = hexc('#1f8fb5'); Sea = hexc('#45c8d8'); Pale = hexc('#c9fbf2'); Coral = hexc('#f2806b'); CoralTip = hexc('#ffc2a8'); Pearl = hexc('#fdf3ea')
Shell = hexc('#b9a48e'); ShellDark = hexc('#8f7a6a'); Nacre = hexc('#f6e6ea'); NacreDeep = hexc('#cdb9dc'); Mantle = hexc('#6a4fb0'); MantleTip = hexc('#3fb6c9')

def crystal(b):
    rows = [(0.03, 0.02), (0.075, 0.10), (0.088, 0.17), (0.07, 0.33), (0, 0.46)]
    cols = [Deep, Deep, Sea, Sea, Pale]
    b.turned((0, 0, 0), rows, Sea, 6, 801, lambda i: cols[i], None, 0.12)
    for k in range(5):   # small shards leaning out round the foot
        a = math.tau * k / 5 + 0.5; d = Vector((math.cos(a), 0, math.sin(a))); h = 0.13 + 0.09 * H(811, k)
        foot = d * 0.05 + UP * 0.03; tip = d * (0.12 + 0.05 * H(812, k)) + UP * h
        b.limb([foot, foot.lerp(tip, 0.55), tip], [0.02, 0.026, 0.0], Sea if k % 2 else Deep, 5, 820 + k)
    for k in range(6):   # the coral cup: forked fingers
        a = math.tau * k / 6; d = Vector((math.cos(a), 0, math.sin(a))); side = Vector((-d.z, 0, d.x))
        p0 = d * 0.03 + UP * 0.005; p1 = d * 0.10 + UP * 0.03; p2 = d * (0.125 + 0.02 * H(831, k)) + UP * (0.10 + 0.03 * H(832, k))
        b.limb([p0, p1, p2], [0.022, 0.019, 0.009], Coral, 5, 840 + k, CoralTip, CoralTip)
        s = 1 if k % 2 else -1
        b.limb([p1, p1 + d * 0.025 + side * 0.03 * s + UP * 0.045], [0.014, 0.007], Coral, 5, 850 + k, CoralTip, CoralTip)
    for k in range(3):
        a = math.tau * k / 3 + 0.5; b.lump((math.cos(a) * 0.105, 0.052, math.sin(a) * 0.105), 0.02, Pearl, 860 + k, 1, 0.03)

R, DEEP, RIBS, FAN, THICK = 0.72, 0.26, 4.5, 1.48, 0.035
def valve(u, v, inner):
    """A point of the lower shell: u across the fan (-1..1), v from the hinge (0) to the lip (1)."""
    a = u * FAN; rad = R * v * (1 - 0.14 * u * u)
    rib = math.cos(u * RIBS * math.pi)
    y = -DEEP * math.sin(math.pi * v ** 0.75) * (1 - 0.35 * u * u) + rib * 0.055 * v * v
    n = THICK * (1 - 0.7 * v) if inner else 0
    return Vector((math.sin(a) * rad * 1.12, y + n, -math.cos(a) * rad + 0.06 * v * rib))

def shell(b, seed):
    U, V_ = 18, 6
    for inner in (False, True):
        g = [[valve(i / U * 2 - 1, j / V_, inner) for i in range(U + 1)] for j in range(V_ + 1)]
        for j in range(V_):
            for i in range(U):
                u = (i + 0.5) / U * 2 - 1; v = (j + 0.5) / V_; crest = 0.5 + 0.5 * math.cos(u * RIBS * math.pi)
                col = mix(NacreDeep, Nacre, v) if inner else mix(ShellDark, Shell, 0.25 + 0.75 * crest)
                if not inner and j % 2: col = dark(col, 0.07)   # growth bands
                col = shade(col, (H(seed, j * 41 + i + (900 if inner else 0)) - 0.5) * 0.07)
                b.tri(g[j][i], g[j][i + 1], g[j + 1][i + 1], col); b.tri(g[j][i], g[j + 1][i + 1], g[j + 1][i], col)
    for i in range(U):   # the lip between outside and inside
        u0, u1 = i / U * 2 - 1, (i + 1) / U * 2 - 1
        b.tri(valve(u0, 1, False), valve(u1, 1, False), valve(u1, 1, True), Nacre); b.tri(valve(u0, 1, False), valve(u1, 1, True), valve(u0, 1, True), Nacre)

def mantle(b, seed, vv=0.84):
    """The soft ruffled edge of the animal, just inside the lip."""
    n = 36; inn = []; out = []
    for i in range(n + 1):
        u = (i / n * 2 - 1) * 0.94; ruff = 0.02 * math.sin(i * 2.3)
        p = valve(u, vv, True); q = valve(u, vv - 0.2, True)
        out.append(p + UP * (0.05 + ruff)); inn.append(q + UP * 0.03)
    for i in range(n):
        c = Mantle if i % 2 else light(Mantle, 0.1)
        b.tri(inn[i], inn[i + 1], out[i + 1], c, c, MantleTip); b.tri(inn[i], out[i + 1], out[i], c, MantleTip, MantleTip)

OPEN = math.radians(66); SEAT = (0, -0.14, -0.3)
def clam(b):
    b.stack.append(Matrix.Translation((0, 0.25, 0.3)))
    shell(b, 871); mantle(b, 872)
    b.lump((SEAT[0], SEAT[1] - 0.02, SEAT[2]), (0.16, 0.045, 0.105), light(Mantle, 0.22), 873, 1, 0.06)
    b.stack.append(b.xf @ Matrix.Rotation(OPEN, 4, 'X') @ Matrix.Scale(-1, 4, (0, 1, 0)))
    shell(b, 881); mantle(b, 882)
    b.stack.pop()
    b.limb([(-0.16, 0, 0.0), (0, 0.01, 0.03), (0.16, 0, 0.0)], [0.035, 0.05, 0.035], ShellDark, 6, 883, ShellDark, ShellDark)   # the hinge
    b.stack.pop()

def build():
    sc = sketch_scene('SeaCrystal', (4, 3, 4), (0.75, 0.68, 0.5), 'SeaSand')
    b = FB(); clam(b); b.build('clam', 0, 0, sc)
    b = FB(); b.stack.append(Matrix.Translation((SEAT[0], SEAT[1] + 0.25, SEAT[2] + 0.3))); crystal(b); b.build('crystal_in_clam', 0, 0, sc)
    b = FB(); b.stack.append(Matrix.Scale(2.2, 4)); crystal(b); b.build('crystal_big', 1.7, 0, sc)
    b = FB(); b.capsule((0, 0.35, 0), (0, 1.15, 0), 0.22, hexc('#7fb6e0'), 10); b.sphere((0, 1.5, 0), 0.24, hexc('#f2c9a0'), 8, 12); b.build('figure', -1.6, 0.4, sc)

build()
