# Tidecoil, the nagas' castle under the sea, in a rock in its south-east (Scripts/Nagas/NagaMeshes.cs mirrors it part for
# part; where it stands and the rock round it: Scripts/World/WorldLayout.Naga.cs, what stands where:
# Scripts/Nagas/Model/NagaPlan.cs): far down under the water a gatehouse let into the cliff over a terrace (a pointed arch
# in stepped rings, its verdigris gate shut under a coiled serpent, a fan of seven serpents' heads over it, turrets with
# round lit windows, a frieze of scales), a paved court with a coiled serpent
# in it, sea-green fire bowls and two stone nagas on guard, steps down to the reef between two serpents' bodies, an avenue
# of flagstones on the reef between pillars a serpent coils up with a glowing pearl in its jaws; out of the sea the crags
# with round towers on them under roofs of scales; round lit windows in the rock, over the water and under it. Game metres
# in the castle's frame (x across, to the left hand of whoever stands before the gate; z into the rock; y over the sea),
# the front looks along -Z.
# The ground is the game's own, written by   cd Tests/ModelTest && dotnet run -c Release -- --naga --seed=1207 --ground=FILE
# It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/nagahold.py -- out.png VIEW samples width height [ground file]
# VIEW: under the water front, door, guard, avenue, window; over it surface, quarter, far, tower, top.
# or, in a live Blender (the MCP), exec it with VIEW (and GROUND) set: it builds the scene "Naga" and renders nothing.
import sys, os, math
ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else None
if ARG: OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); GROUND = ARG[5] if len(ARG) > 5 else None
else: VIEW = globals().get('VIEW', 'quarter'); GROUND = globals().get('GROUND')
S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ---------------------------------------------------------------- colours (Nagas/NagaMeshes.cs)
Jade, JadeD, JadeL = hexc('#6f9c8c'), hexc('#4d7568'), hexc('#9cc4b1')     # the castle's sea stone, its recesses, its mouldings
Pale, PaleD = hexc('#ddd5b8'), hexc('#b9b194')                              # the paving and the steps
Deep = hexc('#1f3a37')                                                      # the dark of niches and joints
Wet = hexc('#3e5d52')                                                       # weathered stone at the foot of things
Verd, VerdD, VerdL = hexc('#3f8a78'), hexc('#2b6556'), hexc('#7dbca3')      # verdigris bronze
Gold, GoldD = hexc('#d8b04c'), hexc('#a8822f')
Scale, ScaleD, ScaleL = hexc('#2f7d86'), hexc('#215c66'), hexc('#62b3ae')   # glazed tiles like scales
Lit, Pearl, Fire, FireC = hexc('#9ff5dc'), hexc('#e8fff8'), hexc('#3fe0b0'), hexc('#c8fff0')
GLOWS = (Lit, Pearl, Fire, FireC)

# ---------------------------------------------------------------- the frame's numbers (World/WorldLayout.Naga.cs)
GROUND_Y, APRON = -34.5, -40.0                    # the court far under the sea, the reef under it
COURT_HALF, COURT_DEEP = 13.0, 14.0
STAIR_HALF, STAIR_SLOPE = 7.5, 0.45
STAIR_FOOT = -COURT_DEEP - 1.5 - (GROUND_Y - APRON) / STAIR_SLOPE
AVENUE_HALF, AVENUE_END = 6.5, -78.0
ROCK_BACK = 34.0
PERCHES = [(-5, 44, 4.4, 13), (14, 18, 3.4, 9), (-15, 17, 3.2, 8), (-35, 22, 3.8, 9), (35, 26, 4.0, 10), (-26, -3, 3.0, 7), (26, -1, 3.2, 7),
           (8, 66, 3.6, 9), (-46, -22, 2.6, 6), (48, -12, 2.4, 6), (54, 50, 2.8, 7)]
WINDOW_LEVELS = (5.0, -9.0, -20.0, -31.0)          # the round windows in the rock: a row over the water, three under it
PILLAR_PAIRS, PILLAR_APART, PILLAR_FIRST, PILLAR_H = 5, 10.5, 4.0, 12.2

# ---------------------------------------------------------------- building blocks (mirrored in NagaMeshes.cs)
def taper(b, x, hw0, hw1, zf0, zf1, zb, y0, y1, col, top=None):
    """A battered block: half widths at the foot and the top, its front leaning from zf0 to zf1, its back upright at zb."""
    a = [V(x - hw0, y0, zf0), V(x + hw0, y0, zf0), V(x + hw0, y0, zb), V(x - hw0, y0, zb)]
    c = [V(x - hw1, y1, zf1), V(x + hw1, y1, zf1), V(x + hw1, y1, zb), V(x - hw1, y1, zb)]
    for i in range(4): b.quad(a[i], a[(i + 1) % 4], c[(i + 1) % 4], c[i], col if i != 2 else dark(col, 0.1))
    b.quad(*c, top or col)

def arch_pts(r, spring, n=8):
    """A pointed arch on two legs: from the foot on the -x side, up and over the point, to the foot on the +x side. Each
    side is an arc about a point 0.3 r past the middle, so the point stands about 1.27 r over the springing."""
    c = 0.3 * r; R = r + c; t1 = math.acos(c / R)
    left = [(c - R * math.cos(t1 * k / n), spring + R * math.sin(t1 * k / n)) for k in range(n + 1)]
    left[-1] = (0.0, left[-1][1])
    pts = [(-r, 0.0), (-r, spring * 0.5)] + left
    return pts + [(-x, y) for (x, y) in reversed(left[:-1])] + [(r, spring * 0.5), (r, 0.0)]

def arch_strip(b, ra, za, rb, zb, spring, colour):
    """The band between two arches of the same springing: a ring's face (za == zb) or its soffit (ra == rb). colour(k)."""
    A, B = arch_pts(ra, spring), arch_pts(rb, spring)
    for k in range(len(A) - 1):
        b.quad(V(A[k][0], A[k][1], za), V(A[k + 1][0], A[k + 1][1], za), V(B[k + 1][0], B[k + 1][1], zb), V(B[k][0], B[k][1], zb), colour(k))

def arch_wall(b, r, spring, hw, h, z, col):
    """The wall round an arch: from its outline out to a rectangle (half width hw, height h)."""
    A = arch_pts(r, spring)
    def out(p, k):
        if k <= 1 or k >= len(A) - 2: return (math.copysign(hw, p[0]), p[1])
        dx, dy = p[0], p[1] - spring
        s = min(hw / abs(dx) if abs(dx) > 1e-6 else 1e9, (h - spring) / dy if dy > 1e-6 else 1e9)
        return (dx * s, spring + dy * s)
    O = [out(p, k) for k, p in enumerate(A)]
    for k in range(len(A) - 1):
        a0, a1, o0, o1 = A[k], A[k + 1], O[k], O[k + 1]
        c = shade(col, (H(77, k) - 0.5) * 0.05)
        b.quad(V(*a0, z), V(*a1, z), V(*o1, z), V(*o0, z), c)
        if abs(o0[1] - o1[1]) > 1e-4 and abs(o0[0] - o1[0]) > 1e-4:
            b.tri(V(*o0, z), V(*o1, z), V(math.copysign(hw, o0[0] + o1[0]), h, z), c)

def flame(b, x, y, z, s, seed):
    """Sea-green flames: tongues round a middle one."""
    for i in range(6):
        a = math.tau * i / 6 + seed; r = 0.32 * s * (0 if i == 0 else 1)
        hgt = s * (1.25 if i == 0 else 0.6 + 0.4 * H(seed, i))
        c = V(x + math.cos(a) * r, y, z + math.sin(a) * r); w = s * 0.26
        ring = [c + V(math.cos(math.tau * j / 4) * w, hgt * 0.28, math.sin(math.tau * j / 4) * w) for j in range(4)]
        tip = c + V(0.05 * s, hgt, 0)
        for j in range(4):
            b.tri(c, ring[j], ring[(j + 1) % 4], FireC); b.tri(ring[j], tip, ring[(j + 1) % 4], Fire if i else FireC)

def bowl(b, x, y, z, s, seed):
    """A fire bowl: a shell of verdigris on a fluted stone foot, sea-green fire in it."""
    b.turned((x, y, z), [(0.62 * s, 0), (0.55 * s, 0.3 * s), (0.3 * s, 0.5 * s), (0.26 * s, 1.1 * s), (0.45 * s, 1.35 * s)], Jade, 8, seed,
             lambda i: (JadeD, Jade, Jade, JadeL, JadeL)[i])
    b.turned((x, y, z), [(0.4 * s, 1.35 * s), (0.98 * s, 1.72 * s), (1.08 * s, 1.95 * s), (0.9 * s, 1.92 * s), (0.5 * s, 1.75 * s), (0.0, 1.7 * s)], Verd, 10, seed + 1,
             lambda i: (VerdD, Verd, Gold, VerdL, VerdD, VerdD)[i], ripple=lambda j: 1.0 + 0.07 * (j % 2))
    flame(b, x, y + 1.72 * s, z, 1.25 * s, seed)

def pearl(b, x, y, z, r):
    b.ellipsoid((x, y, z), (r, r, r), Pearl, 6, 10)

def serpent_head(b, s, seed, eyes=Lit):
    """A serpent's head with its hood spread, about the origin: the neck comes in along -y, the snout looks along -Z."""
    b.ellipsoid((0, 0.05 * s, 0.12 * s), (0.62 * s, 0.86 * s, 0.13 * s), Jade, 5, 10)                 # the hood
    b.ellipsoid((0, 0.05 * s, 0.03 * s), (0.42 * s, 0.62 * s, 0.07 * s), JadeL, 4, 10)               # its paler front
    b.ellipsoid((0, 0.32 * s, -0.22 * s), (0.27 * s, 0.21 * s, 0.48 * s), JadeL, 5, 8)              # the head, the snout forward
    for sx in (-1, 1): b.ellipsoid((sx * 0.17 * s, 0.4 * s, -0.42 * s), (0.06 * s, 0.06 * s, 0.06 * s), eyes, 3, 6)
    b.beam((0, 0.24 * s, -0.66 * s), (0, 0.24 * s, -0.72 * s), 0.3 * s, 0.05 * s, Deep)            # (the mouth's line)

def hood_fan(b, n, L, s, seed, spread=1.15):
    """A fan of n serpents' heads rising out of one body, about the origin and facing -Z: L how far the heads stand out
    from its root, s how big they are. The middle head is the largest."""
    k = 12
    for i in range(k):                                                                                 # (the web between the necks)
        a0, a1 = (-1 + 2 * i / k) * spread, (-1 + 2 * (i + 1) / k) * spread
        p0, p1 = V(math.sin(a0) * L * 0.8, math.cos(a0) * L * 0.8, 0.14), V(math.sin(a1) * L * 0.8, math.cos(a1) * L * 0.8, 0.14)
        b.tri(V(0, 0, 0.14), p0, p1, JadeD); b.tri(V(0, 0, 0.36), p1 + V(0, 0, 0.22), p0 + V(0, 0, 0.22), JadeD)
        b.quad(p0, p0 + V(0, 0, 0.22), p1 + V(0, 0, 0.22), p1, GoldD)
    for i in range(n):
        a = (-1 + 2 * i / (n - 1)) * spread; mid = 1.0 - abs(i - (n - 1) / 2) / ((n - 1) / 2)
        hs = s * (0.82 + 0.3 * mid); l = L * (0.9 + 0.12 * mid)
        tip = V(math.sin(a) * l, math.cos(a) * l, 0)
        b.limb([(math.sin(a) * 0.2 * L, math.cos(a) * 0.2 * L, 0.05), (math.sin(a) * 0.6 * l, math.cos(a) * 0.6 * l, -0.05), tip - V(math.sin(a), math.cos(a), 0) * hs * 0.4],
               [0.28 * hs, 0.24 * hs, 0.22 * hs], Jade, 6, seed + i)
        with b.push(tuple(tip), axis=(0, 0, 1), deg=-math.degrees(a)): serpent_head(b, hs, seed + i)

# ---------------------------------------------------------------- the gatehouse
Spring, R0, R1, R2 = 8.0, 5.0, 4.4, 3.85       # the arch: where it springs, its rings (R2: the gate itself)
DoorZ = 2.2                                     # the gate's plane, in from the front
HW, BodyH = 12.0, 17.0                          # the front: half its width, its height to the frieze

def door(b):
    """The gate, shut: two verdigris leaves under the arch's point, a serpent coiled over the seam, a ring to knock with
    in the jaws of a serpent's head on each leaf."""
    z = DoorZ; pts = arch_pts(R2, Spring)
    for k in range(len(pts) - 1): b.tri(V(0, Spring * 0.6, z), V(*pts[k], z), V(*pts[k + 1], z), Verd)
    b.tri(V(0, Spring * 0.6, z), V(-R2, 0, z), V(R2, 0, z), Verd)
    top = Spring + 1.27 * R2
    b.box((0, top / 2, z - 0.02), (0.14, top, 0.12), Deep)                                       # the seam
    for s in (-1, 1):
        cx = s * R2 / 2
        b.box((s * (R2 - 0.18), Spring / 2, z - 0.1), (0.36, Spring, 0.26), VerdD); b.box((s * 0.26, top * 0.47, z - 0.1), (0.32, top * 0.94, 0.26), VerdD)
        for y in (0.3, 3.4, 6.9):
            b.box((cx, y, z - 0.12), (R2 - 0.1, 0.34, 0.3), VerdD)
            for i in range(4): b.cyl((s * (0.6 + i * 0.86), y, z - 0.26), (s * (0.6 + i * 0.86), y, z - 0.36), 0.11, 0.05, Gold, 6)
        # a panel of scales between the straps
        for row in range(4):
            for j in range(3 - row % 2):
                px, py = cx + (j - (2 - row % 2) / 2) * 0.9, 7.6 + row * 0.36
                b.tri(V(px - 0.42, py + 0.2, z - 0.08), V(px + 0.42, py + 0.2, z - 0.08), V(px, py - 0.25, z - 0.16), VerdL if (row + j) % 2 else Verd)
        # the knocker: a serpent's head on the leaf, a ring in its jaws
        with b.push((s * 0.85, 2.05, z - 0.25)): serpent_head(b, 0.55, 40 + s, Gold)
        ring = [V(s * 0.85 + 0.24 * math.sin(math.tau * j / 12), 1.97 - 0.24 - 0.24 * math.cos(math.tau * j / 12), z - 0.62) for j in range(13)]
        b.tube(ring, 0.045, Gold, 5, False)
    # the serpent coiled over the seam: a spiral of gold, its head looking out of the middle
    y = 5.2; path = []
    for i in range(46):
        t = i / 45; a = t * 2.6 * math.tau; r = 1.45 - 1.1 * t
        path.append((math.cos(a) * r, y + math.sin(a) * r, z - 0.32 - 0.12 * t))
    b.limb(path, [0.2 - 0.1 * i / 45 for i in range(46)], Gold, 5, 3)
    b.cyl((0, y, z - 0.08), (0, y, z - 0.3), 1.8, 1.8, VerdD, 16)

def turret(b, s):
    """A turret beside the gate: battered, a column of round lit windows, a cap of scales with a pearl on it."""
    x = s * 9.2
    taper(b, x, 2.6, 2.3, -1.4, -1.1, 8, -1.0, BodyH + 3.0, Jade)
    for y in (4.2, 9.2, 14.2):
        b.cyl((x, y, -1.2), (x, y, -1.5), 0.95, 0.95, Gold, 12); b.cyl((x, y, -1.15), (x, y, -1.56), 0.72, 0.72, Lit, 12)
        for k in range(2): b.beam((x - 0.72 * (1 - k), y - 0.72 * k, -1.58), (x + 0.72 * (1 - k), y + 0.72 * k, -1.58), 0.08, 0.08, GoldD)
        b.box((x, y - 1.25, -1.45), (2.2, 0.25, 0.6), JadeL)
    for i in range(4): b.box((x, 2.2 + i * 5.0 - 0.05, -1.25), (4.9, 0.18, 0.3), JadeD)     # (courses)
    top = BodyH + 3.0
    b.box((x, top + 0.2, 3.0), (5.0, 0.4, 9.0), JadeL)
    scale_roof(b, (x, top + 0.4, -0.4), 2.2, 4.6, 10, 5, 70 + s)

def scale_roof(b, c, r, h, n, rows, seed):
    """An ogee roof of tiles like a serpent's scales: n to a course, each course half a tile round from the one under it,
    swelling out and drawing in to a gold stem with a pearl."""
    c = Vector(c)
    def prof(t):                               # the roof's radius and height at t (0: its eaves, 1: its point)
        return r * (1.08 + 0.32 * math.sin(math.pi * min(1, t * 1.6)) - 1.0 * t ** 1.4) if t < 1 else 0.0, h * t
    for i in range(rows):
        t0, t1 = i / rows, (i + 1.35) / rows
        (ra, ya), (rb, yb) = prof(t0), prof(min(t1, 1.0))
        for j in range(n):
            a = math.tau * (j + 0.5 * (i % 2)) / n; w = math.pi / n * 1.02
            top0 = c + V(math.cos(a - w) * rb, yb, math.sin(a - w) * rb); top1 = c + V(math.cos(a + w) * rb, yb, math.sin(a + w) * rb)
            lo0 = c + V(math.cos(a - w) * ra * 1.02, ya + 0.15 * h / rows, math.sin(a - w) * ra * 1.02); lo1 = c + V(math.cos(a + w) * ra * 1.02, ya + 0.15 * h / rows, math.sin(a + w) * ra * 1.02)
            tip = c + V(math.cos(a) * ra * 1.06, ya - 0.08 * h / rows, math.sin(a) * ra * 1.06)
            col = shade(ScaleL if (i + j) % 3 == 0 else Scale, (H(seed, i * 31 + j) - 0.5) * 0.08)
            b.tri(top0, top1, lo1, col); b.tri(top0, lo1, lo0, col); b.tri(lo0, lo1, tip, light(col, 0.1))
    b.turned(tuple(c), [(r * 1.05, -0.05), (r * 0.95, 0.2)], ScaleD, n, seed)                     # (the eaves' underside)
    b.cyl(tuple(c + V(0, h * 0.9, 0)), tuple(c + V(0, h + 0.9, 0)), 0.14, 0.08, Gold, 6)
    pearl(b, c.x, c.y + h + 1.1, c.z, 0.3)

def gatehouse(b):
    # the plinth on the quay either side of the arch, the wall over it, the arch's rings stepping in to the gate
    for s in (-1, 1):
        taper(b, s * (HW + 0.9 + R0) / 2, (HW + 0.9 - R0) / 2, (HW + 0.6 - R0) / 2, -1.9, -1.6, 10, -2.0, 1.0, JadeD, JadeL)
        taper(b, s * (HW + 5.6) / 2, (HW - 5.6) / 2 + 0.1, (HW - 5.6) / 2, 0.0, 0.0, 10, -2.0, BodyH, Jade)
    arch_wall(b, R0, Spring, 5.6, BodyH, 0.0, Jade)
    arch_strip(b, R0, 0.0, R0, 0.7, Spring, lambda k: JadeD)
    arch_strip(b, R0, 0.7, R1, 0.7, Spring, lambda k: JadeL if k % 2 else Jade)
    arch_strip(b, R1, 0.7, R1, 1.4, Spring, lambda k: JadeD)
    arch_strip(b, R1, 1.4, R2, 1.4, Spring, lambda k: Gold if k % 2 else GoldD)
    arch_strip(b, R2, 1.4, R2, DoorZ + 0.1, Spring, lambda k: Deep)
    # a band of stones round the arch, every other one proud, up to the point where the fan stands
    A, B = arch_pts(R0 + 0.05, Spring), arch_pts(R0 + 0.85, Spring)
    for k in range(1, len(A) - 2):
        p = 0.3 if k % 2 == 0 else 0.18
        q = [V(*A[k], -p), V(*A[k + 1], -p), V(*B[k + 1], -p), V(*B[k], -p)]; c = JadeL if k % 2 == 0 else Jade
        b.quad(*q, c)
        for i in range(4):
            e0, e1 = q[i], q[(i + 1) % 4]; b.quad(e0, e1, V(e1.x, e1.y, 0.02), V(e0.x, e0.y, 0.02), dark(c, 0.12))
    # the fan of seven heads over the arch's point
    apex = Spring + 1.27 * (R0 + 0.85)
    with b.push((0, apex - 1.4, -0.5)): hood_fan(b, 7, 3.4, 1.25, 11)
    # the turrets either side, the frieze of scales between them, the cornice
    for s in (-1, 1): turret(b, s)
    for i in range(15):
        for row in range(2):
            x = (i - 7 + 0.5 * row) * 0.92; y = BodyH - 0.55 - row * 0.5
            b.tri(V(x - 0.48, y + 0.3, -0.25), V(x + 0.48, y + 0.3, -0.25), V(x, y - 0.4, -0.4), ScaleL if (i + row) % 2 else Scale)
    b.box((0, BodyH + 0.2, 0.1), (2 * HW - 4.6, 0.5, 1.2), JadeL)
    b.box((0, BodyH + 0.6, 4.5), (2 * HW - 4.0, 0.5, 9.2), Jade)
    # the attic: a stepped tower crown over the middle, each step narrower, a pearl on its point
    y = BodyH + 0.85
    for i, (hw, hh) in enumerate(((5.6, 1.6), (4.4, 1.4), (3.3, 1.2), (2.3, 1.0), (1.4, 0.9))):
        taper(b, 0, hw, hw - 0.25, 0.4 + i * 0.5, 0.6 + i * 0.5, 8 - i * 0.6, y, y + hh, Jade if i % 2 == 0 else JadeL, JadeL)
        for sx in (-1, 1): b.tri(V(sx * (hw - 0.1), y + hh, 0.4 + i * 0.5), V(sx * (hw - 0.9), y + hh, 0.4 + i * 0.5), V(sx * (hw - 0.5), y + hh + 0.9, 0.5 + i * 0.5), GoldD)
        y += hh
    scale_roof(b, (0, y, 3.2), 1.3, 3.2, 8, 4, 90)
    door(b)

# ---------------------------------------------------------------- a stone naga on guard
def guard(b, s, seed):
    """A stone naga, seven and a half metres on her plinth: a tail coiled under her, her hood spread behind her head, a
    trident upright in one hand (s: which side), the other on her heart. She looks along -Z."""
    b.box((0, 0.5, 0), (3.8, 1.2, 3.8), JadeD); b.box((0, 1.2, 0), (3.4, 0.3, 3.4), JadeL)
    path = []
    for i in range(40):
        t = i / 39; a = -s * t * 2.1 * math.tau + 1.2; r = 1.45 - 0.5 * t
        path.append((math.cos(a) * r, 1.75 + t * 1.25 + 0.1 * math.sin(t * 9), math.sin(a) * r))
    b.limb(path + [(0.0, 3.4, 0.1)], [0.6 - 0.18 * i / 39 for i in range(40)] + [0.42], Jade, 7, seed)
    tail = [(math.cos(1.2) * 1.45, 1.75, math.sin(1.2) * 1.45), (s * 1.1, 1.6, -1.2), (s * 0.2, 1.65, -1.7), (-s * 0.3, 1.9, -1.55)]
    b.limb(tail, [0.6, 0.42, 0.25, 0.05], Jade, 6, seed + 1)
    y = 3.4
    b.limb([(0, y - 0.3, 0.1), (0, y + 0.6, 0.0), (0, y + 1.6, -0.05)], [0.45, 0.5, 0.75], JadeL, 7, seed + 2)
    b.lump((0, y + 1.8, -0.05), (1.0, 0.75, 0.6), JadeL, seed + 3, 1, 0.05, 0.06)                     # the chest
    b.box((0, y + 1.0, -0.4), (1.05, 0.22, 0.2), Gold)                                                 # a girdle
    for sx in (-1, 1):
        b.lump((sx * 1.05, y + 2.2, 0.0), (0.5, 0.45, 0.45), JadeL, seed + 4 + sx, 1, 0.04, 0.06)
    # the arm with the trident, the other hand on the heart
    b.limb([(s * 1.15, y + 2.1, 0.0), (s * 1.55, y + 1.3, -0.15), (s * 1.6, y + 1.55, -0.65)], [0.3, 0.26, 0.22], JadeL, 6, seed + 5)
    b.lump((s * 1.6, y + 1.55, -0.72), (0.24, 0.28, 0.24), JadeL, seed + 6, 0, 0.05, 0.06)
    b.limb([(-s * 1.15, y + 2.1, 0.0), (-s * 1.3, y + 1.3, -0.25), (-s * 0.35, y + 1.8, -0.62)], [0.3, 0.26, 0.22], JadeL, 6, seed + 7)
    b.cyl((s * 1.6, 1.35, -0.75), (s * 1.6, y + 4.8, -0.75), 0.09, 0.09, JadeD, 6)
    ty = y + 4.8
    b.box((s * 1.6, ty, -0.75), (1.1, 0.16, 0.16), Gold)
    for dx in (-0.5, 0.0, 0.5):
        b.cyl((s * 1.6 + dx, ty, -0.75), (s * 1.6 + dx, ty + (0.95 if dx == 0 else 0.7), -0.75), 0.07, 0.01, Gold, 5)
    # the head, the hood behind it, a crown
    b.limb([(0, y + 2.3, 0.0), (0, y + 2.7, -0.05)], [0.24, 0.24], JadeL, 6, seed + 8)
    b.lump((0, y + 3.05, -0.1), (0.36, 0.42, 0.38), JadeL, seed + 9, 1, 0.03, 0.05)
    b.ellipsoid((0, y + 3.0, 0.32), (1.2, 1.35, 0.2), Jade, 5, 12)
    b.ellipsoid((0, y + 3.0, 0.24), (0.9, 1.05, 0.12), JadeL, 4, 12)
    b.turned((0, y + 3.36, -0.1), [(0.34, 0), (0.4, 0.3), (0.2, 0.42), (0.0, 0.7)], Gold, 6, seed)
    for sx in (-1, 1): b.ellipsoid((sx * 0.14, y + 3.1, -0.44), (0.05, 0.04, 0.03), Deep, 3, 5)

# ---------------------------------------------------------------- the court, the steps, the balustrades
PAVING = 0.06

def court(b):
    """Flagstones before the gate and in under the arch, a coiled serpent laid in them, low walls along the sides and the
    quay's edge, the fire bowls."""
    for j in range(8):
        z = -0.9 - j * 1.85; n = 11 if j % 2 else 10
        for i in range(n):
            x = (i - (n - 1) / 2) * 2.4; k = j * 20 + i
            t = 0.12 + 0.015 * H(6, k)
            b.box((x, GROUND_Y + PAVING - t / 2, z), (2.3, t, 1.75), shade(mix(Pale, PaleD, H(8, k) * 0.5), (H(9, k) - 0.5) * 0.1))
    b.box((0, GROUND_Y + PAVING - 0.06, 1.0), (2 * R0 - 0.1, 0.12, 2.6), PaleD)
    # the serpent in the paving: a spiral of dark tiles, its head at the outer end looking at the gate
    cz, y = -7.2, GROUND_Y + PAVING + 0.005; th = 0.0; r = 0.5; i = 0
    while r < 4.4:
        a = th; p = V(math.cos(a) * r, y, cz + math.sin(a) * r); tg = V(-math.sin(a), 0, math.cos(a)) * 0.2; nr = V(math.cos(a), 0, math.sin(a)) * 0.17 * (0.6 + 0.4 * r / 4.4)
        b.quad(p - tg - nr, p + tg - nr, p + tg + nr, p - tg + nr, ScaleL if i % 4 == 0 else Scale)
        th += 0.44 / r; r = 0.5 + 0.62 * th / math.tau; i += 1
    hp = V(math.cos(th) * r, y, cz + math.sin(th) * r)
    b.quad(hp + V(-0.45, 0, -0.35), hp + V(0.45, 0, -0.35), hp + V(0.3, 0, 0.45), hp + V(-0.3, 0, 0.45), Gold)
    # the walls along the court's sides, and along the quay's edge either side of the steps
    for s in (-1, 1):
        b.box((s * (COURT_HALF + 0.4), GROUND_Y + 0.45, -6.8), (0.8, 0.9, 14.4), Jade); b.box((s * (COURT_HALF + 0.4), GROUND_Y + 0.98, -6.8), (1.05, 0.2, 14.6), JadeL)
        x0, x1 = STAIR_HALF + 1.3, COURT_HALF + 0.8
        b.box((s * (x0 + x1) / 2, GROUND_Y + 0.45, -COURT_DEEP + 0.1), (x1 - x0, 0.9, 0.8), Jade); b.box((s * (x0 + x1) / 2, GROUND_Y + 0.98, -COURT_DEEP + 0.1), (x1 - x0 + 0.2, 0.2, 1.05), JadeL)
        for j in range(5): b.ellipsoid((s * (COURT_HALF + 0.4), GROUND_Y + 1.25, -1.0 - j * 3.3), (0.22, 0.22, 0.22), JadeL, 4, 8)
        bowl(b, s * 5.0, GROUND_Y, -3.4, 1.5, 41 + s)
        bowl(b, s * 11.2, GROUND_Y, -12.4, 1.2, 51 + s)

def steps(b):
    """The steps down from the quay into the sea and on down to the reef, a serpent lying along either side of them, its
    hood of five heads raised at the top, its body going down under the water."""
    z, y = -COURT_DEEP - 1.5, GROUND_Y
    b.box((0, GROUND_Y + PAVING - 0.3, -COURT_DEEP - 0.75), (2 * STAIR_HALF, 0.6, 1.5), Pale)
    rise = 0.3; tread = rise / STAIR_SLOPE; k = 0
    # (each tread's top at the higher end of its run, so the slope under the steps never pokes through)
    while y > APRON + 0.01:
        col = Pale
        b.box((0, y - 0.5 + PAVING, z - tread / 2), (2 * STAIR_HALF, 1.0, tread), shade(col, (H(3, k) - 0.5) * 0.06))
        z -= tread; y = max(APRON, y - rise); k += 1
    for s in (-1, 1):
        x = s * (STAIR_HALF + 0.65)
        # the body on low posts, from the head down the side of the steps under the water
        top, foot = (x, GROUND_Y + 1.25, -COURT_DEEP - 0.4), (x, APRON + 1.0, STAIR_FOOT - 1.5)
        path = [top] + [(x, GROUND_Y + 1.0 - (zz - (-COURT_DEEP - 1.5)) * -STAIR_SLOPE + 0.0, zz) for zz in [(-COURT_DEEP - 1.5) - i * 2.0 for i in range(1, 9)]] + [foot]
        path = [(p[0], max(APRON + 1.0, p[1]), p[2]) for p in path]
        b.limb(path, [0.42] * (len(path) - 1) + [0.3], Jade, 7, 20 + s)
        for zz in [(-COURT_DEEP - 2.5) - i * 3.0 for i in range(6)]:
            yy = max(APRON, GROUND_Y - (-COURT_DEEP - 1.5 - zz) * STAIR_SLOPE)
            b.box((x, yy + 0.35, zz), (0.7, 0.9, 0.7), JadeD)
        b.limb([(x, APRON + 1.0, STAIR_FOOT - 1.5), (x + s * 0.4, APRON + 0.7, STAIR_FOOT - 3.0), (x + s * 0.2, APRON + 0.5, STAIR_FOOT - 4.0)], [0.3, 0.2, 0.04], Jade, 6, 30 + s)
        b.box((x, GROUND_Y + 0.6, -COURT_DEEP - 0.4), (1.5, 1.2, 1.5), JadeD)
        with b.push((x, GROUND_Y + 1.2, -COURT_DEEP - 0.5)): hood_fan(b, 5, 2.0, 0.85, 60 + s, 1.0)

# ---------------------------------------------------------------- the avenue: its pillars and flagstones, on the reef
def pillar(b, seed):
    """A pillar on the reef (its foot at the origin, PILLAR_H tall, all of it under the water), a serpent coiling up it
    with a pearl in its jaws over the capital. Its foot, where the sand has worn it, is darker."""
    tide = 2.4
    b.box((0, 0.45, 0), (2.1, 0.9, 2.1), Wet); b.box((0, 1.0, 0), (1.8, 0.3, 1.8), Wet)
    b.cyl((0, 1.1, 0), (0, tide, 0), 0.78, 0.74, Wet, 10); b.cyl((0, tide, 0), (0, PILLAR_H - 2.2, 0), 0.74, 0.7, Jade, 10)
    b.turned((0, 0, 0), [(0.75, tide - 0.35), (0.86, tide - 0.2), (0.86, tide + 0.05), (0.74, tide + 0.2)], JadeD, 10, seed)
    b.turned((0, 0, 0), [(0.7, PILLAR_H - 2.2), (1.05, PILLAR_H - 1.6), (1.2, PILLAR_H - 1.35), (1.2, PILLAR_H - 1.05), (0.9, PILLAR_H - 1.0)], JadeL, 10, seed + 1,
             lambda i: (Jade, JadeL, Gold, GoldD, JadeL)[i])
    path = []
    for i in range(64):
        t = i / 63; a = t * 3.25 * math.tau; y = 1.4 + t * (PILLAR_H - 3.7)
        path.append((math.cos(a) * 0.98, y, math.sin(a) * 0.98))
    path += [(0.0, PILLAR_H - 0.9, 0.35), (0.0, PILLAR_H - 0.2, 0.15)]
    rs = [0.12 + 0.2 * min(1.0, i / 12) for i in range(64)] + [0.3, 0.28]
    b.limb(path, rs, Verd, 6, seed + 2)
    with b.push((0, PILLAR_H - 0.05, 0.0), axis=(1, 0, 0), deg=-8): serpent_head(b, 0.8, seed + 3)
    pearl(b, 0, PILLAR_H + 0.02, -0.78, 0.3)

def avenue(b, at):
    """The flagstones on the reef (NagaPlan.Slabs): four or three to a row, a little askew, one gone here and there and
    more of them further out, each laid on the highest ground under it."""
    z, row = STAIR_FOOT - 0.9, 0
    while z > AVENUE_END + 1.0:
        n = 4 if row % 2 == 0 else 3
        for i in range(n):
            k = row * 8 + i
            if H(k, 1) < 0.1 + 0.25 * max(0.0, min(1.0, (STAIR_FOOT - 30.0 - z) / 30.0)): continue
            w, d = 0.62 + 0.1 * H(k, 2), 0.58 + 0.1 * H(k, 3); x, zz = (i - (n - 1) / 2) * 1.6 + (H(k, 4) - 0.5) * 0.2, z + (H(k, 5) - 0.5) * 0.18
            y = max(at(x - w, zz - d), at(x + w, zz - d), at(x - w, zz + d), at(x + w, zz + d))
            col = shade(mix(Pale, Wet, 0.2 + 0.3 * H(81, k)), (H(82, k) - 0.5) * 0.1)
            with b.push((x, y, zz), yaw=math.degrees((H(k, 6) - 0.5) * 0.12)): b.box((0, 0.0, 0), (2 * w, 0.24, 2 * d), col)
        z -= 1.55; row += 1

# ---------------------------------------------------------------- a tower
def tower(b, r, top, foot, seed):
    """A round tower about its axis: its foot `foot` metres down, its walk `top` metres up; a drum of round lit windows
    under a gallery, a roof of scales over it."""
    n = 10; head = top - 2.8
    b.turned((0, 0, 0), [(r * 1.12, -foot), (r * 1.0, head - 0.6), (r * 1.08, head - 0.3), (r * 1.08, head)], Jade, n, seed, lambda i: (JadeD, Jade, JadeL, JadeL)[i])
    y = head - 4.2; k = 0
    while y > -foot + 1.5 and k < 4:
        b.turned((0, 0, 0), [(r * 1.03, y - 0.2), (r * 1.1, y - 0.1), (r * 1.1, y + 0.15), (r * 1.03, y + 0.25)], JadeL, n, seed + k); y -= 4.2; k += 1
    b.turned((0, 0, 0), [(r * 1.0, head), (r * 1.0, top)], Jade, n, seed + 5)
    for k in range(n // 2):
        a = math.tau * (k + 0.25) / (n // 2)
        with b.push((0, 0, 0), yaw=-math.degrees(a)):
            f = r * 0.99; wy = (head + top) / 2
            b.cyl((f - 0.05, wy, 0), (f + 0.22, wy, 0), r * 0.25, r * 0.25, Gold, 10); b.cyl((f, wy, 0), (f + 0.25, wy, 0), r * 0.19, r * 0.19, Lit, 10)
    # the gallery: a ring out on corbels, a parapet of scallops
    b.turned((0, 0, 0), [(r * 1.0, top - 0.3), (r * 1.3, top), (r * 1.3, top + 0.3), (r * 1.22, top + 0.3)], JadeL, n, seed + 6)
    for k in range(2 * n):
        a = math.tau * k / (2 * n); c = V(math.cos(a) * r * 1.26, top + 0.3, math.sin(a) * r * 1.26); t = V(-math.sin(a), 0, math.cos(a)) * r * 0.3
        b.quad(c - t, c + t, c + t + V(0, 0.45, 0), c - t + V(0, 0.45, 0), Jade); b.tri(c - t + V(0, 0.45, 0), c + t + V(0, 0.45, 0), c + V(0, 0.8, 0), JadeL)
    b.turned((0, 0, 0), [(r * 1.0, top + 0.3), (r * 0.92, top + 1.6)], JadeD, n, seed + 7)
    scale_roof(b, (0, top + 1.5, 0), r * 0.95, r * 1.7 + 2.0, n, 5, seed + 8)

def porthole(b, rr, seed):
    """A round window let into the rock: a stone ring, a gold rim and bars, the light behind them. It looks along -Z."""
    b.cyl((0, 0, 0.6), (0, 0, -0.15), rr + 0.55, rr + 0.5, JadeD, 12)
    b.cyl((0, 0, -0.1), (0, 0, -0.3), rr + 0.18, rr + 0.16, Gold, 12)
    b.cyl((0, 0, 0.0), (0, 0, -0.18), rr, rr, Lit, 12)
    for k in range(3): b.beam((math.cos(math.pi * k / 3) * rr, math.sin(math.pi * k / 3) * rr, -0.24), (-math.cos(math.pi * k / 3) * rr, -math.sin(math.pi * k / 3) * rr, -0.24), 0.08, 0.08, GoldD)

# ---------------------------------------------------------------- the ground (the game's) and the sea
class Ground:
    def __init__(s, path):
        rows = open(path).read().split('\n'); h = rows[0].split(); s.n, s.c, s.mid = int(h[0]), float(h[1]), float(h[3])
        s.h = [[float(v) for v in r.split()] for r in rows[1:] if r.strip()]
    def at(s, x, z):
        fx, fz = x / s.c + s.n, (z - s.mid) / s.c + s.n; ix, iz = int(math.floor(fx)), int(math.floor(fz)); ix = max(0, min(2 * s.n - 1, ix)); iz = max(0, min(2 * s.n - 1, iz)); tx, tz = fx - ix, fz - iz
        a, b, c, d = s.h[iz][ix], s.h[iz][ix + 1], s.h[iz + 1][ix], s.h[iz + 1][ix + 1]
        return (a + (b - a) * tx) * (1 - tz) + (c + (d - c) * tx) * tz
    def build(s, sc):
        n = 2 * s.n + 1; vs = [((i - s.n) * s.c, -(s.mid + (j - s.n) * s.c), s.h[j][i]) for j in range(n) for i in range(n)]
        fs = []
        for j in range(n - 1):
            for i in range(n - 1): v = j * n + i; fs += [(v, v + n + 1, v + 1), (v, v + n, v + n + 1)]
        me = bpy.data.meshes.new('Ground'); me.from_pydata(vs, [], fs); ob = bpy.data.objects.new('Ground', me); sc.collection.objects.link(ob)
        m = bpy.data.materials.new('NagaGround'); m.use_nodes = True; nt = m.node_tree; bsdf = next(q for q in nt.nodes if q.type == 'BSDF_PRINCIPLED'); bsdf.inputs['Roughness'].default_value = 1
        # (rock, and sand and weed on the reef and the deep, by height)
        g = nt.nodes.new('ShaderNodeNewGeometry'); sp = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(g.outputs['Position'], sp.inputs[0])
        rmp = nt.nodes.new('ShaderNodeMapRange'); rmp.inputs[1].default_value = APRON - 1.0; rmp.inputs[2].default_value = APRON + 3.0; nt.links.new(sp.outputs[2], rmp.inputs[0])
        cr = nt.nodes.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].color = (0.42, 0.45, 0.3, 1); cr.color_ramp.elements[1].color = (0.33, 0.31, 0.3, 1)
        nt.links.new(rmp.outputs[0], cr.inputs[0]); nt.links.new(cr.outputs[0], bsdf.inputs['Base Color']); me.materials.append(m)

def sea(sc):
    me = bpy.data.meshes.new('Sea'); me.from_pydata([(-400, -400, 0), (400, -400, 0), (400, 400, 0), (-400, 400, 0)], [], [(0, 1, 2, 3)])
    ob = bpy.data.objects.new('Sea', me); sc.collection.objects.link(ob)
    m = bpy.data.materials.new('NagaSea'); m.use_nodes = True; bsdf = next(q for q in m.node_tree.nodes if q.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (0.1, 0.45, 0.5, 1); bsdf.inputs['Roughness'].default_value = 0.08; bsdf.inputs['IOR'].default_value = 1.33
    bsdf.inputs['Transmission Weight'].default_value = 0.9
    me.materials.append(m); return ob

# ---------------------------------------------------------------- the scene
def glowing(ob, strength):
    """What is lit (the glow colours) lights up."""
    m = bpy.data.materials.get('NagaLit')
    if m is None:
        m = bpy.data.materials.new('NagaLit'); m.use_nodes = True; nt = m.node_tree; bsdf = next(q for q in nt.nodes if q.type == 'BSDF_PRINCIPLED')
        at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; nt.links.new(at.outputs['Color'], bsdf.inputs['Base Color']); nt.links.new(at.outputs['Color'], bsdf.inputs['Emission Color']); bsdf.inputs['Emission Strength'].default_value = strength
    ob.data.materials.append(m); cols = [tuple(lin(v) for v in g) for g in GLOWS]; ca = ob.data.color_attributes['Col'].data
    for p in ob.data.polygons:
        c = ca[ob.data.loops[p.loop_start].vertex_index].color
        if any(sum(abs(c[i] - g[i]) for i in range(3)) < 0.02 for g in cols): p.material_index = 1

def windows(at):
    """Where the round windows are let into the rock (NagaPlan): at each of WINDOW_LEVELS, out from the rock's middle until
    the ground is under the window's height, on faces that stand up, round the sides and the back (not by the court and
    the avenue, nor by a tower), some way apart."""
    out = []
    for wy in WINDOW_LEVELS:
        for k in range(40):
            a = math.tau * (k + 0.5) / 40; sx, sz = math.sin(a), math.cos(a)
            if sz < -0.55: continue
            r = 0
            t = 6.0
            while t < 100:
                if at(sx * t, ROCK_BACK + sz * t) < wy - 1.4: r = t; break
                t += 0.5
            if r <= 0: continue
            x, z = sx * (r - 0.6), ROCK_BACK + sz * (r - 0.6)
            if at(sx * (r - 4), ROCK_BACK + sz * (r - 4)) < wy + 3.5: continue
            dx, dz = max(0.0, abs(x) - COURT_HALF), max(0.0, AVENUE_END - z, z - 2.0)
            if math.hypot(dx, dz) < 12: continue
            if any(math.hypot(x - px, z - pz) < pr + 4 for (px, pz, pr, _) in PERCHES): continue
            if any((o[0] - x) ** 2 + (o[1] - wy) ** 2 * 2 + (o[2] - z) ** 2 < 16 * 16 for o in out): continue
            out.append((x, wy, z, math.atan2(-sx, -sz), 0.75 + 0.25 * H(k, 7)))
    return out

def murk(sc):
    """The sea seen from under it: a blue-green haze over everything under the surface."""
    me = bpy.data.meshes.new('Murk'); h = 300
    vs = [(x, y, z) for z in (-80, -0.02) for y in (-h, h) for x in (-h, h)]
    me.from_pydata(vs, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
    ob = bpy.data.objects.new('Murk', me); sc.collection.objects.link(ob)
    m = bpy.data.materials.new('NagaMurk'); m.use_nodes = True; nt = m.node_tree
    for q in list(nt.nodes):
        if q.type == 'BSDF_PRINCIPLED': nt.nodes.remove(q)
    out = next(q for q in nt.nodes if q.type == 'OUTPUT_MATERIAL'); vol = nt.nodes.new('ShaderNodeVolumePrincipled')
    vol.inputs['Color'].default_value = (0.1, 0.55, 0.55, 1); vol.inputs['Density'].default_value = 0.018
    nt.links.new(vol.outputs[0], out.inputs['Volume']); me.materials.append(m)

UNDER = ('front', 'door', 'guard', 'avenue', 'window')

def build():
    sc = sketch_scene('Naga', (300, 300, 300), (0.2, 0.35, 0.4), 'NagaFloor')
    if GROUND: bpy.data.objects.remove(next(o for o in sc.objects if o.name.startswith('VegGround')))
    G = Ground(GROUND) if GROUND else None
    if G: G.build(sc)
    if VIEW not in UNDER: sea(sc)
    else: murk(sc)
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.data.energy = 3.2; sun.data.color = (1, 0.92, 0.82); sun.rotation_euler = (math.radians(55), 0, math.radians(-40))
    bg = next(q for q in sc.world.node_tree.nodes if q.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.55, 0.75, 0.95, 1); bg.inputs[1].default_value = 0.9
    if VIEW in UNDER: bg.inputs[0].default_value = (0.08, 0.35, 0.4, 1); sun.data.energy = 2.0
    total = 0
    def put(name, f, x=0, y=0, z=0, yaw=0):
        nonlocal total
        b = FB()
        with b.push((0, 0, 0), yaw=yaw): f(b)
        ob = b.build(name, x, z, sc); ob.location.z = y; glowing(ob, 4.0)
        t = sum(len(p.vertices) - 2 for p in ob.data.polygons); total += t; print('%-12s %6d tris' % (name, t)); return ob
    at = lambda x, z: G.at(x, z) if G else (GROUND_Y if z > -COURT_DEEP else APRON)
    put('gatehouse', gatehouse, 0, GROUND_Y, 0); put('court', court); put('steps', steps); put('avenue', lambda b: avenue(b, at))
    for s in (-1, 1): put('guard%d' % s, lambda b, s=s: guard(b, s, 70 + s), s * 9.6, GROUND_Y, -9.0)
    for i in range(PILLAR_PAIRS):
        for s in (-1, 1):
            z = STAIR_FOOT - PILLAR_FIRST - i * PILLAR_APART; put('pillar', lambda b: pillar(b, 200 + i * 2 + s), s * AVENUE_HALF, at(s * AVENUE_HALF, z), z)
    for i, (x, z, r, up) in enumerate(PERCHES):
        hs = [at(x + math.cos(math.tau * k / 24) * r * q, z + math.sin(math.tau * k / 24) * r * q) for k in range(24) for q in (0.5, 0.8, 1.05)]
        hi, lo = max(hs), min(hs); put('tower%d' % i, lambda b: tower(b, r, up, hi - lo + 2.0, 100 + i * 7), x, hi, z)
    if G:
        for i, (x, y, z, yaw, rr) in enumerate(windows(at)): put('window%d' % i, lambda b: porthole(b, rr, i), x, y, z, math.degrees(yaw))
    # (a diver before the gate, for the size)
    f = FB(); f.capsule((2.0, GROUND_Y + 1.35, -8), (2.0, GROUND_Y + 2.1, -8), 0.2, hexc('#4f7fd0'), 10); f.sphere((2.0, GROUND_Y + 2.5, -8), 0.26, hexc('#f2c9a0'), 8, 12); f.build('figure', 0, 0, sc)
    print('in all', total)
    G_ = GROUND_Y
    views = {'front': ((0, G_ + 7, 0), (0, G_ + 5.5, -42), 26), 'door': ((0, G_ + 4.5, 0), (4.5, G_ + 3.0, -17), 24),
             'guard': ((9.6, G_ + 4, -9), (3, G_ + 3.5, -22), 32), 'avenue': ((0, APRON + 6, -40), (12, APRON + 4, -84), 24),
             'window': ((-40, -14, 40), (-80, -12, 6), 28),
             'surface': ((0, 8, 20), (20, 2.5, -95), 30), 'quarter': ((0, 4, 14), (75, 30, -90), 30), 'far': ((0, 22, 30), (130, 18, -330), 45),
             'tower': ((-35, 40, 22), (-5, 34, -30), 40), 'top': ((0, 0, 10), (60, 150, -140), 28)}
    look, eye, lens = views[VIEW]
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; cam.clip_end = 3000; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((look[0], -look[2], look[1])), Vector((eye[0], -eye[2], eye[1]))
    co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()
    if ARG:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
        sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.2
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
        sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)

build()
