# The footprints left in the snow (Scripts/World/Footprints.cs): the sole of a shoe pressed into the snow, a flat patch
# just over the ground whose vertex alpha is how deep it is pressed (the game multiplies the snow by a cold shadow that
# much: Shaders/footprint.gdshader). Deepest in the ball and the heel cup, shallower across the waist, fading out at the
# rim; the arch narrows the waist on the inner side (the print is mirrored for the left foot). The sole is the shoe's
# (CharacterParts.BuildFoot): heel z = +0.08, toe -0.16, half width 0.075, -Z ahead.
# The sketch walks a trail of them across white snow (the imprint mixed into the snow colour in place of the blend).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/footprints.py').read()). It builds its own scene ("Footprints").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

SnowC = hexc('#d9dbdc'); Shadow = hexc('#8796b4')
Heel, Toe = 0.08, -0.165
# the half width along the sole (t: 0 toe .. 1 heel): a broad ball, a waist, a rounder heel
WidthKeys = [(0.0, 0.050), (0.12, 0.070), (0.3, 0.076), (0.5, 0.066), (0.64, 0.056), (0.8, 0.060), (0.92, 0.055), (1.0, 0.040)]
# how deep it is pressed along the sole: the toes, the ball, the waist, the heel cup
DepthKeys = [(0.0, 0.5), (0.15, 0.85), (0.32, 0.95), (0.55, 0.5), (0.68, 0.45), (0.85, 1.0), (1.0, 0.8)]
# the arch: the inner side of the waist (negative x before the side's mirror) is pressed in less wide
ArchKeys = [(0.0, 0.0), (0.4, 0.0), (0.62, 0.38), (0.8, 0.0), (1.0, 0.0)]
Rows = [0.0, 0.03, 0.08, 0.15, 0.24, 0.34, 0.45, 0.56, 0.66, 0.76, 0.85, 0.92, 0.97, 1.0]
Across = [(-1.0, 0.0), (-0.62, 1.0), (0.0, 1.0), (0.62, 1.0), (1.0, 0.0)]   # (fraction of the half width, depth factor)

def keyed(keys, t):
    for (t0, v0), (t1, v1) in zip(keys, keys[1:]):
        if t <= t1:
            u = (t - t0) / (t1 - t0); u = u * u * (3 - 2 * u)
            return v0 + (v1 - v0) * u
    return keys[-1][1]

def cap(t):
    # the ends round off: the width falls to nothing at the toe and the heel
    e = min(t, 1 - t) / 0.12
    return 1.0 if e >= 1 else math.sqrt(max(0.0, 1 - (1 - e) ** 2))

def sole():
    """The print's grid: rows from the toe to the heel, five points across each; returns (points, alphas, quads)."""
    pts, al, quads = [], [], []
    for t in Rows:
        z = Toe + (Heel - Toe) * t
        hw = keyed(WidthKeys, t) * cap(t)
        d = keyed(DepthKeys, t) * (0.0 if t in (0.0, 1.0) else 1.0)
        arch = keyed(ArchKeys, t)
        for f, k in Across:
            pts.append((f * hw * (1 - arch if f < 0 else 1), z)); al.append(d * k)
    n = len(Across)
    for r in range(len(Rows) - 1):
        for i in range(n - 1):
            a = r * n + i
            quads.append((a, a + 1, a + n + 1, a + n))
    return pts, al, quads

def footprint(b, at, yaw, side, size=1.0, strength=0.6):
    pts, al, quads = sole()
    c, s = math.cos(yaw), math.sin(yaw)
    def P(i):
        x, z = pts[i]; x *= size * side; z *= size   # (mirrored: the arch on the inner side)
        return Vector((at[0] + x * c + z * s, 0.004, at[1] - x * s + z * c))
    for q in quads:
        cols = [mix(SnowC, Shadow, al[i] * strength) for i in q]
        b.tri(P(q[0]), P(q[1]), P(q[2]), cols[0], cols[1], cols[2])
        b.tri(P(q[0]), P(q[2]), P(q[3]), cols[0], cols[2], cols[3])

def build():
    sc = sketch_scene('Footprints', (3, 3, 3), ground=tuple(lin(v) for v in SnowC), ground_name='SnowGround')
    b = FB()
    # a walk: steps of 0.5 m, the feet 0.085 out from the middle, the trail turning a little
    x, z, yaw = 0.0, 2.0, 0.15
    for i in range(10):
        side = -1 if i % 2 == 0 else 1
        px = x + side * 0.085 * math.cos(yaw); pz = z + side * 0.085 * math.sin(yaw) * -1
        footprint(b, (px, pz), yaw + side * 0.08, side, 1.0, 0.6 * (0.55 + 0.45 * i / 9))   # older ones fainter
        x -= math.sin(yaw) * 0.5; z -= math.cos(yaw) * 0.5; yaw -= 0.04
    b.build('footprints', 0, 0, sc)
    # a pair, three times the size, up close (left, right)
    b = FB(); footprint(b, (1.0, 0.0), 0.0, -1, 3.0); footprint(b, (1.45, 0.0), 0.0, 1, 3.0); b.build('footprint_big', 0, 0, sc)
    # a figure for scale
    b = FB(); b.capsule((0, 0.3, 0), (0, 0.72, 0), 0.2, hexc('#7fb6e0'), 10); b.sphere((0, 0.95, 0), 0.22, hexc('#f2c9a0'), 8, 12); b.build('figure', -0.8, 0.5, sc)

build()
