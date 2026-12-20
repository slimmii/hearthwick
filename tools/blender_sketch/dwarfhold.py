# Emberhold, the dwarves' castle in the mountains (Scripts/Dwarves/HoldMeshes.cs mirrors it part for part; where it stands
# and the rock round it: Scripts/World/WorldLayout.Hold.cs): a gatehouse let into the cliff (a great round arch in stepped
# rings, its bronze gate shut under a medallion, pilasters and lit slits beside it, a frieze of chevrons, an attic with an
# anvil and flame carved in it), a paved court with fire bowls and two stone dwarves on guard, and round towers with a
# crown of lit windows standing out of the crags. Game metres, y up, the front looks along -Z (x to the left hand of
# whoever stands before it).
# The ground is the game's own, written by   cd Tests/ModelTest && dotnet run -c Release -- --hold --seed=1207 --ground=FILE
# It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/dwarfhold.py -- out.png front|quarter|far|door|tower|guard samples width height [ground file]
# or, in a live Blender (the MCP), exec it with VIEW (and GROUND) set: it builds the scene "Hold" and renders nothing.
import sys, os, math
ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else None
if ARG: OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); GROUND = ARG[5] if len(ARG) > 5 else None
else: VIEW = globals().get('VIEW', 'quarter'); GROUND = globals().get('GROUND')
S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ---------------------------------------------------------------- colours (Dwarves/HoldMeshes.cs)
Ash, AshD, AshL = hexc('#8a7d75'), hexc('#6c605b'), hexc('#a5978b')        # the dressed stone, its recesses, its mouldings
Deep = hexc('#463e3c')                                                     # the dark of niches and joints
Bronze, BronzeD, BronzeL = hexc('#7b5a3a'), hexc('#57402c'), hexc('#a67c48')
Gold, Iron = hexc('#dba94a'), hexc('#4d4f57')
SnowC, SnowS = hexc('#f2f6fa'), hexc('#d6e2ee')
Lit, Fire, FireC = hexc('#ffab4e'), hexc('#ff9a2e'), hexc('#ffe08a')
GLOWS = (Lit, Fire, FireC)

# ---------------------------------------------------------------- building blocks (mirrored in HoldMeshes.cs)
def taper(b, x, hw0, hw1, zf0, zf1, zb, y0, y1, col, top=None):
    """A battered block: half widths at the foot and the top, its front leaning from zf0 to zf1, its back upright at zb."""
    a = [V(x - hw0, y0, zf0), V(x + hw0, y0, zf0), V(x + hw0, y0, zb), V(x - hw0, y0, zb)]
    c = [V(x - hw1, y1, zf1), V(x + hw1, y1, zf1), V(x + hw1, y1, zb), V(x - hw1, y1, zb)]
    for i in range(4): b.quad(a[i], a[(i + 1) % 4], c[(i + 1) % 4], c[i], col if i != 2 else dark(col, 0.1))
    b.quad(*c, top or col)

def arch_pts(r, spring, n=14):
    """The outline of a round arch on two legs: from the foot on the -x side, over the top, to the foot on the +x side."""
    pts = [(-r, 0.0), (-r, spring * 0.5), (-r, spring)]
    pts += [(-r * math.cos(math.pi * k / n), spring + r * math.sin(math.pi * k / n)) for k in range(1, n)]
    return pts + [(r, spring), (r, spring * 0.5), (r, 0.0)]

def arch_strip(b, ra, za, rb, zb, spring, colour):
    """The band between two arches (the same spring): a ring's face (za == zb) or its soffit (ra == rb). colour(k)."""
    A, B = arch_pts(ra, spring), arch_pts(rb, spring)
    for k in range(len(A) - 1):
        b.quad(V(A[k][0], A[k][1], za), V(A[k + 1][0], A[k + 1][1], za), V(B[k + 1][0], B[k + 1][1], zb), V(B[k][0], B[k][1], zb), colour(k))

def arch_wall(b, r, spring, hw, h, z, col):
    """The wall round an arch: from its outline out to a rectangle (half width hw, height h)."""
    A = arch_pts(r, spring)
    def out(p, k):
        if k <= 2 or k >= len(A) - 3: return (math.copysign(hw, p[0]), p[1])
        dx, dy = p[0], p[1] - spring
        s = min(hw / abs(dx) if abs(dx) > 1e-6 else 1e9, (h - spring) / dy if dy > 1e-6 else 1e9)
        return (dx * s, spring + dy * s)
    O = [out(p, k) for k, p in enumerate(A)]
    for k in range(len(A) - 1):
        a0, a1, o0, o1 = A[k], A[k + 1], O[k], O[k + 1]
        c = shade(col, (H(77, k) - 0.5) * 0.05)
        b.quad(V(*a0, z), V(*a1, z), V(*o1, z), V(*o0, z), c)
        if abs(o0[1] - o1[1]) > 1e-4 and abs(o0[0] - o1[0]) > 1e-4:          # (round the corner of the rectangle)
            b.tri(V(*o0, z), V(*o1, z), V(math.copysign(hw, o0[0] + o1[0]), h, z), c)

def snow_on(b, x0, x1, y, z0, z1, seed, t=0.35):
    """Snow lying on a ledge, its front edge hanging over in drifts."""
    n = max(2, int((x1 - x0) / 1.6)); zs = [z0 - 0.12 - 0.2 * H(seed, i) for i in range(n + 1)]; ds = [0.1 + 0.35 * H(seed, 50 + i) for i in range(n + 1)]
    ts = [t * (0.6 + 0.7 * H(seed, 90 + i)) for i in range(n + 1)]
    for i in range(n):
        xa, xb = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
        a0, a1 = V(xa, y + ts[i], z0 + 0.25), V(xb, y + ts[i + 1], z0 + 0.25)
        f0, f1 = V(xa, y + 0.02, zs[i]), V(xb, y + 0.02, zs[i + 1])
        d0, d1 = V(xa, y - ds[i], zs[i] + 0.1), V(xb, y - ds[i + 1], zs[i + 1] + 0.1)
        b.quad(a0, a1, V(xb, y + ts[i + 1] + 0.1, z1), V(xa, y + ts[i] + 0.1, z1), SnowC)
        b.quad(f0, f1, a1, a0, SnowC); b.quad(d0, d1, f1, f0, SnowS)

def flame(b, x, y, z, s, seed):
    for i in range(6):
        a = math.tau * i / 6 + seed; r = 0.32 * s * (0 if i == 0 else 1)
        hgt = s * (1.25 if i == 0 else 0.6 + 0.4 * H(seed, i))
        c = V(x + math.cos(a) * r, y, z + math.sin(a) * r)
        w = s * 0.26
        ring = [c + V(math.cos(math.tau * j / 4) * w, hgt * 0.28, math.sin(math.tau * j / 4) * w) for j in range(4)]
        tip = c + V(0.05 * s, hgt, 0)
        for j in range(4):
            b.tri(c, ring[j], ring[(j + 1) % 4], FireC); b.tri(ring[j], tip, ring[(j + 1) % 4], Fire if i else FireC)

def bowl(b, x, y, z, s, seed):
    """A fire bowl on a stone foot."""
    b.turned((x, y, z), [(0.62 * s, 0), (0.55 * s, 0.3 * s), (0.3 * s, 0.5 * s), (0.28 * s, 1.1 * s), (0.5 * s, 1.35 * s)], Ash, 8, seed)
    b.turned((x, y, z), [(0.4 * s, 1.35 * s), (0.95 * s, 1.75 * s), (1.02 * s, 1.95 * s), (0.86 * s, 1.95 * s), (0.5 * s, 1.75 * s), (0.0, 1.7 * s)], Iron, 8, seed + 1)
    flame(b, x, y + 1.72 * s, z, 1.25 * s, seed)

# ---------------------------------------------------------------- the gatehouse
Spring, R0, R1, R2 = 10.6, 6.3, 5.4, 4.6          # the arch: where it springs, its rings' radii (R2: the gate itself)
DoorZ = 2.5                                       # the gate's plane, in from the front
HW, BodyH = 13.0, 21.5                            # the front: half its width, and its height to the cornice's foot

def door(b):
    """The gate, shut: two bronze leaves, the lock's wheel over the seam with its bolts run home, a medallion over it."""
    z = DoorZ
    pts = arch_pts(R2, Spring)
    for k in range(len(pts) - 1):                       # (the leaves' ground, from the middle of the seam)
        b.tri(V(0, Spring * 0.6, z), V(*pts[k], z), V(*pts[k + 1], z), Bronze)
    b.tri(V(0, Spring * 0.6, z), V(-R2, 0, z), V(R2, 0, z), Bronze)
    top = Spring - 0.35
    b.box((0, top + 0.2, z - 0.15), (2 * R2, 0.55, 0.4), BronzeL)                             # the lintel over the leaves
    b.box((0, top / 2, z - 0.02), (0.14, top, 0.12), Deep)                                   # the seam
    for s in (-1, 1):
        cx = s * R2 / 2
        b.box((s * (R2 - 0.2), top / 2, z - 0.1), (0.4, top, 0.3), BronzeD); b.box((s * 0.28, top / 2, z - 0.1), (0.36, top, 0.3), BronzeD)
        for y, hh in ((0.35, 0.7), (3.25, 0.42), (7.5, 0.42), (top - 0.2, 0.4)):
            b.box((cx, y, z - 0.12), (R2 - 0.1, hh, 0.32), BronzeD)
            for i in range(5): b.cyl((s * (0.55 + i * 0.86), y, z - 0.26), (s * (0.55 + i * 0.86), y, z - 0.38), 0.12, 0.05, Gold, 6)
        # a panel between the straps: a lozenge, and two runes' strokes that glow after dark
        for y0, y1 in ((0.7, 3.04), (7.71, top - 0.4)):
            m = (y0 + y1) / 2; hh = (y1 - y0) / 2 - 0.25
            q = [V(cx - 1.5, m, z - 0.06), V(cx, m - hh, z - 0.06), V(cx + 1.5, m, z - 0.06), V(cx, m + hh, z - 0.06)]
            for i in range(4): b.tri(q[i], q[(i + 1) % 4], V(cx, m, z - 0.3), shade(BronzeL, -0.06 * (i % 3)))
        for sx in (-0.95, 0.95):
            b.box((cx + s * 0.35 + sx * 0.75, 5.4, z - 0.05), (0.12, 2.9, 0.08), Lit)
            b.beam((cx + s * 0.35 + sx * 0.75, 6.2, z - 0.05), (cx + s * 0.35 + sx * 0.75 - 0.5, 5.7, z - 0.05), 0.12, 0.08, Lit)
            b.beam((cx + s * 0.35 + sx * 0.75, 5.1, z - 0.05), (cx + s * 0.35 + sx * 0.75 + 0.5, 4.6, z - 0.05), 0.12, 0.08, Lit)
        # a ring to knock with, at the height of those who do
        b.cyl((s * 0.28, 1.5, z - 0.24), (s * 0.28, 1.5, z - 0.4), 0.17, 0.13, Gold, 8)
        ring = [V(s * 0.28 + 0.2 * math.sin(math.tau * j / 10), 1.28 - 0.2 * math.cos(math.tau * j / 10), z - 0.4) for j in range(11)]
        b.tube(ring, 0.035, Gold, 5, False)
    # the lock: a wheel over the seam, its bolts run out into the frame on both sides
    y = 5.4
    for s in (-1, 1):
        for dy in (-0.62, 0.62):
            b.box((s * 2.7, y + dy, z - 0.36), (3.8, 0.3, 0.26), Iron)
            b.box((s * (R2 - 0.15), y + dy, z - 0.36), (0.5, 0.62, 0.5), BronzeL)
    b.cyl((0, y, z - 0.1), (0, y, z - 0.55), 1.45, 1.45, BronzeD, 16); b.cyl((0, y, z - 0.5), (0, y, z - 0.68), 1.2, 1.1, BronzeL, 16)
    for k in range(12):
        a = math.tau * k / 12; b.box((math.cos(a) * 1.52, y + math.sin(a) * 1.52, z - 0.33), (0.34, 0.34, 0.4), BronzeD)
    b.cyl((0, y, z - 0.66), (0, y, z - 0.8), 0.5, 0.42, Gold, 8)
    for k in range(6):
        a = math.tau * k / 6; b.beam((math.cos(a) * 0.5, y + math.sin(a) * 0.5, z - 0.7), (math.cos(a) * 1.08, y + math.sin(a) * 1.08, z - 0.7), 0.16, 0.12, BronzeD)
    # the medallion under the arch: rings, rays, a hammer upright in the middle
    my, mr = Spring + 1.95, 1.95
    b.cyl((0, my, z - 0.02), (0, my, z - 0.4), mr, mr, BronzeL, 20); b.cyl((0, my, z - 0.36), (0, my, z - 0.46), mr * 0.82, mr * 0.82, BronzeD, 20)
    for k in range(16):
        a = math.tau * (k + 0.5) / 16; b.beam((math.cos(a) * mr * 0.5, my + math.sin(a) * mr * 0.5, z - 0.46), (math.cos(a) * mr * 0.8, my + math.sin(a) * mr * 0.8, z - 0.46), 0.1, 0.1, Gold)
    b.cyl((0, my, z - 0.42), (0, my, z - 0.54), mr * 0.48, mr * 0.48, Bronze, 12)
    b.box((0, my - 0.1, z - 0.6), (0.18, 1.2, 0.16), Gold); b.box((0, my + 0.42, z - 0.62), (0.95, 0.42, 0.24), Gold)

def gatehouse(b):
    # the wall: piers either side of the arch, the wall round it, the arch's rings stepping in to the gate
    for s in (-1, 1):
        taper(b, s * (HW + 7.4) / 2, (HW - 7.4) / 2 + 0.1, (HW - 7.4) / 2, 0.0, 0.0, 15, -3.0, BodyH, Ash)
        taper(b, s * (HW + 7.2) / 2, (HW - 7.2) / 2 + 0.7, (HW - 7.2) / 2 + 0.6, -1.5, -1.3, 14, -3.0, 1.5, AshD, AshL)       # the plinth
    arch_wall(b, R0, Spring, 7.5, BodyH, 0.0, Ash)
    arch_strip(b, R0, 0.0, R0, 0.85, Spring, lambda k: AshD)
    arch_strip(b, R0, 0.85, R1, 0.85, Spring, lambda k: AshL if k % 2 else Ash)
    arch_strip(b, R1, 0.85, R1, 1.7, Spring, lambda k: AshD)
    arch_strip(b, R1, 1.7, R2, 1.7, Spring, lambda k: Ash if k % 2 else AshL)
    arch_strip(b, R2, 1.7, R2, DoorZ + 0.1, Spring, lambda k: Deep)
    # an outer band of stones round the arch, every other one proud of the wall; a keystone
    A, B = arch_pts(R0 + 0.05, Spring), arch_pts(R0 + 0.95, Spring)
    for k in range(2, len(A) - 3):
        p = 0.34 if k % 2 == 0 else 0.2
        q = [V(*A[k], -p), V(*A[k + 1], -p), V(*B[k + 1], -p), V(*B[k], -p)]; c = AshL if k % 2 == 0 else Ash
        b.quad(*q, c)
        for i in range(4):
            e0, e1 = q[i], q[(i + 1) % 4]; b.quad(e0, e1, V(e1.x, e1.y, 0.02), V(e0.x, e0.y, 0.02), dark(c, 0.12))
    ky = Spring + R0
    taper(b, 0, 0.62, 1.0, -0.75, -0.95, 0.2, ky - 0.35, ky + 1.75, AshL)
    for s in (-1, 1): b.box((s * 0.34, ky + 1.0, -0.95), (0.22, 0.16, 0.1), Deep)                 # (a face in the keystone: brows, a nose, a beard)
    b.box((0, ky + 1.25, -1.0), (1.3, 0.2, 0.2), Ash); b.box((0, ky + 0.8, -1.02), (0.26, 0.5, 0.26), Ash)
    b.tri(V(-0.6, ky + 0.5, -1.0), V(0.6, ky + 0.5, -1.0), V(0, ky - 0.6, -0.9), Ash)
    # pilasters, and tall lit slits in the niches between them
    for s in (-1, 1):
        for x in (8.35, 12.05):
            b.box((s * x, 2.0, -0.62), (2.0, 1.1, 1.3), AshL)
            taper(b, s * x, 0.78, 0.68, -0.95, -0.8, 0.2, 2.5, 17.4, Ash)
            b.box((s * x, 17.75, -0.55), (1.8, 0.7, 1.25), AshL); b.box((s * x, 18.4, -0.65), (2.15, 0.65, 1.5), AshL)
            b.box((s * x, 9.9, -0.95), (1.75, 0.35, 0.35), AshL)
        cx = s * 10.2
        b.box((cx, 10.1, 0.0), (1.9, 15.2, 0.12), AshD)
        for y in (4.6, 9.2, 13.9):
            b.box((cx, y, -0.08), (1.16, 3.0, 0.14), Deep); b.box((cx, y, -0.12), (0.74, 2.5, 0.14), Lit)
            b.box((cx, y, -0.2), (0.1, 2.5, 0.06), Iron); b.box((cx, y + 0.35, -0.2), (0.74, 0.1, 0.06), Iron)
            b.box((cx, y - 1.62, -0.22), (1.5, 0.24, 0.5), AshL)
            b.tri(V(cx - 0.85, y + 1.5, -0.2), V(cx + 0.85, y + 1.5, -0.2), V(cx, y + 2.2, -0.2), AshL)
    # the beam over them, a frieze of chevrons, the cornice with its teeth
    b.box((0, 19.15, -0.15), (2 * HW + 0.9, 0.85, 1.5), AshL)
    b.box((0, 20.6, 0.15), (2 * HW + 0.3, 2.1, 0.8), AshD)
    n = 13
    for i in range(n):
        x = (i - (n - 1) / 2) * 2.02
        a, c, t = V(x - 0.95, 19.7, -0.26), V(x + 0.95, 19.7, -0.26), V(x, 21.35, -0.26)
        m = V(x, 20.15, -0.5); b.tri(a, t, m, AshL); b.tri(t, c, m, Ash); b.tri(a, m, c, AshD)
    for i in range(27): b.box(((i - 13) * 1.02, 21.85, -0.75), (0.55, 0.5, 0.9), Ash)
    b.box((0, 21.9, 5.0), (2 * HW + 1.2, 0.6, 11.2), AshD)
    b.box((0, 22.45, 4.2), (2 * HW + 3.0, 0.55, 12.2), AshL); b.box((0, 22.95, 4.4), (2 * HW + 2.2, 0.5, 12.4), Ash)
    for s in (-1, 1):
        snow_on(b, min(s * 10.6, s * 14.0), max(s * 10.6, s * 14.0), 23.2, -1.75, 9, 11 + s)
    snow_on(b, -10.0, 10.0, 23.2, -1.75, 1.4, 14, 0.3)
    # the attic: steps up to a battered block with the anvil and its flame carved in a panel, a cornice, a low gable
    for s in (-1, 1):
        taper(b, s * 10.4, 1.9, 1.75, 0.1, 0.3, 10, 23.0, 26.2, Ash, SnowC)
        b.box((s * 10.4, 26.35, 5.0), (4.1, 0.4, 10.2), AshL)
        snow_on(b, s * 10.4 - 2.0, s * 10.4 + 2.0, 26.55, -0.1, 9, 21 + s, 0.25)
        bowl(b, s * 10.4, 26.5, 1.9, 1.25, 31 + s)
    taper(b, 0, 8.6, 7.9, 0.9, 1.5, 12, 23.0, 33.0, Ash)
    for s in (-1, 1): taper(b, s * 7.4, 1.25, 1.05, 0.35, 1.0, 11, 23.0, 33.2, AshL)
    b.box((0, 23.7, 0.7), (12.4, 0.9, 0.7), AshL); b.box((0, 32.5, 1.2), (12.8, 0.8, 0.7), AshL)
    b.box((0, 33.5, 6.0), (18.6, 0.6, 12.0), AshL); b.box((0, 34.05, 6.2), (17.4, 0.6, 11.4), Ash)
    for i in range(15): b.box(((i - 7) * 1.18, 33.0, 0.35), (0.6, 0.5, 0.6), Ash)
    snow_on(b, -8.7, 8.7, 34.35, 0.35, 11.5, 15, 0.45)
    for s in (-1, 1): taper(b, s * 8.0, 0.75, 0.1, 0.6, 1.25, 2.1, 34.3, 36.6, AshL)
    # (the relief: a flame over an anvil)
    z = 1.05
    b.box((0, 28.1, 1.5), (11.6, 8.0, 0.2), AshD)
    b.box((0, 25.1, z), (4.6, 0.9, 0.9), AshL); taper(b, 0, 1.15, 0.95, z - 0.4, z - 0.35, z + 0.5, 25.5, 26.9, AshL)
    b.box((0, 27.4, z), (4.2, 1.05, 1.0), AshL)
    b.tri(V(2.1, 27.9, z - 0.5), V(2.1, 26.9, z - 0.5), V(4.0, 27.8, z - 0.2), AshL); b.tri(V(2.1, 27.9, z - 0.5), V(4.0, 27.8, z - 0.2), V(2.1, 27.9, z + 0.4), AshL)
    b.box((-2.5, 27.55, z), (0.9, 0.7, 0.8), AshL)
    for dx, hh, w in ((0, 3.6, 0.85), (-1.15, 2.4, 0.6), (1.15, 2.4, 0.6), (-2.0, 1.4, 0.4), (2.0, 1.4, 0.4)):
        f, l, r, t = V(dx, 28.1, z - 0.3), V(dx - w, 28.2 + hh * 0.35, z + 0.2), V(dx + w, 28.2 + hh * 0.35, z + 0.2), V(dx * 1.12, 28.2 + hh, z + 0.1)
        m = V(dx, 28.2 + hh * 0.38, z - 0.5)
        for p, q in ((f, l), (l, t), (t, r), (r, f)): b.tri(p, q, m, Gold if abs(dx) < 0.1 else AshL)
    door(b)

# ---------------------------------------------------------------- a tower
def tower(b, r, top, foot, seed):
    """A round tower about its axis: its foot `foot` metres down, its walk `top` metres up; a drum of lit windows under a
    crown of merlons, a low snowy cone in it."""
    n = 12; head = top - 4.4 - r * 0.25
    prof = [(r * 1.1, -foot), (r * 1.0, head - 1.6), (r * 1.12, head - 1.1), (r * 1.12, head - 0.7), (r * 1.0, head - 0.6), (r * 1.02, head), (r * 1.26, head + 0.9), (r * 1.26, head + 1.2)]
    b.turned((0, 0, 0), prof, Ash, n, seed, lambda i: (Ash, Ash, AshL, AshL, AshD, AshD, AshL, AshL)[i])
    # courses proud of the shaft, every few metres
    y = head - 6.5; k = 0
    while y > -foot + 2 and k < 5:
        rr = r * (1.1 - 0.1 * (y + foot) / (head - 1.6 + foot)); b.turned((0, 0, 0), [(rr, y - 0.25), (rr + 0.22, y - 0.1), (rr + 0.22, y + 0.25), (rr, y + 0.4)], AshL, n, seed + k); y -= 6.5; k += 1
    d0, d1 = head + 1.2, top - 0.6; ri = r * 1.1
    b.turned((0, 0, 0), [(ri, d0), (ri, d1)], Deep, n, seed)
    for k in range(n):
        a = math.tau * (k + 0.5) / n
        with b.push((0, 0, 0), yaw=-math.degrees(a)):                     # (each face of the drum: a lit window between two piers)
            f = ri * math.cos(math.pi / n)
            b.box((f + 0.02, (d0 + d1) / 2, 0), (0.12, d1 - d0 - 0.7, ri * 0.2), Lit)
            b.box((f + 0.08, (d0 + d1) / 2 + 0.25, 0), (0.08, 0.1, ri * 0.2), Iron)
            for s in (-1, 1): b.box((f + 0.02, (d0 + d1) / 2, s * ri * 0.17), (0.2, d1 - d0, ri * 0.1), AshD)
        a = math.tau * k / n
        with b.push((0, 0, 0), yaw=-math.degrees(a)): b.box((ri + 0.05, (d0 + d1) / 2, 0), (0.5, d1 - d0, ri * 0.16), Ash)
    b.turned((0, 0, 0), [(r * 1.16, d1), (r * 1.34, d1 + 0.35), (r * 1.34, d1 + 0.75), (r * 1.1, d1 + 0.75)], AshL, n, seed + 9)
    b.turned((0, 0, 0), [(r * 1.12, d1 + 0.7), (r * 0.55, d1 + 1.15 + r * 0.16), (0.0, d1 + 1.3 + r * 0.42)], SnowC, n, seed + 10, lambda i: (SnowS, SnowC, SnowC)[i])
    for k in range(n):
        a = math.tau * (k + 0.5) / n
        with b.push((0, 0, 0), yaw=-math.degrees(a)):
            b.box((r * 1.22, d1 + 1.15, 0), (0.45, 0.9, r * 0.36), Ash)
            if H(seed, k) < 0.75: b.box((r * 1.22, d1 + 1.66, 0), (0.5, 0.16, r * 0.38), SnowC)

# ---------------------------------------------------------------- a guard of stone
def guard(b, s, seed):
    """A stone dwarf on guard, seven metres tall on his plinth, his hands on an axe's head before him (s: which way his
    plait falls). He looks along -Z."""
    b.box((0, 0.5, 0), (4.2, 1.6, 3.8), AshD); b.box((0, 1.45, 0), (3.6, 0.5, 3.2), AshL)
    y = 1.7
    for sx in (-1, 1):
        b.box((sx * 0.75, y + 0.35, -0.25), (1.1, 0.7, 1.7), AshD); taper(b, sx * 0.72, 0.55, 0.62, -0.55, -0.6, 0.6, y + 0.6, y + 1.7, Ash)
    taper(b, 0, 1.55, 1.75, -0.85, -0.95, 1.0, y + 1.5, y + 2.6, AshD)                              # the skirt of his mail, his belt, his chest
    b.box((0, y + 2.65, 0.02), (3.5, 0.45, 2.1), AshL); b.box((0, y + 2.65, -1.05), (0.8, 0.65, 0.25), Gold)
    taper(b, 0, 1.6, 1.95, -0.95, -0.9, 1.0, y + 2.85, y + 4.6, Ash)
    for sx in (-1, 1):
        b.lump((sx * 1.95, y + 4.35, 0.0), (0.95, 0.75, 0.95), AshL, seed + sx + 2, 1, 0.06, 0.08)                     # shoulders, arms down to the axe
        b.limb([(sx * 2.15, y + 4.1, -0.1), (sx * 2.05, y + 2.9, -0.75), (sx * 0.45, y + 2.75, -1.75)], [0.55, 0.5, 0.42], Ash, 6, seed)
        b.lump((sx * 0.35, y + 2.75, -1.8), (0.45, 0.42, 0.42), AshL, seed + 5 + sx, 0, 0.05, 0.08)
    # head: a helmet with a nose guard, brows, a beard down to the belt in three plaits
    b.lump((0, y + 5.3, -0.1), (0.95, 0.9, 0.95), Ash, seed + 9, 1, 0.03, 0.06)
    b.turned((0, y, 0), [(1.12, 5.35), (1.12, 5.7), (0.95, 6.1), (0.5, 6.6), (0.0, 7.0)], AshL, 8, seed)
    b.box((0, y + 5.45, -1.1), (0.26, 0.8, 0.3), AshL); b.box((0, y + 5.62, -1.0), (1.5, 0.24, 0.3), AshD)
    for sx in (-1, 1):
        b.beam((sx * 1.0, y + 5.7, 0), (sx * 1.75, y + 6.5, 0.1), 0.4, 0.34, AshL); b.beam((sx * 1.75, y + 6.45, 0.1), (sx * 1.65, y + 7.2, -0.05), 0.26, 0.22, AshL)
    for dx, l, w in ((0, 2.7, 0.72), (-0.72, 2.0, 0.5), (0.72, 2.0, 0.5)):
        z0, t, f = -0.75, y + 5.2, y + 5.2 - l
        p = [V(dx - w, t, z0), V(dx + w, t, z0), V(dx * 0.8 + w * 0.5, f + 0.5, z0 - 0.45), V(dx * 0.8 - w * 0.5, f + 0.5, z0 - 0.45)]; m0, m1 = V(dx, t, z0 - 0.45), V(dx * 0.8, f + 0.5, z0 - 0.85); tip = V(dx * 0.8, f, z0 - 0.5)
        b.quad(p[0], m0, m1, p[3], AshL); b.quad(m0, p[1], p[2], m1, shade(AshL, -0.07)); b.tri(p[3], m1, tip, Ash); b.tri(m1, p[2], tip, AshD)
    # the axe, head down
    b.cyl((0, y + 0.7, -1.95), (0, y + 3.6, -1.85), 0.16, 0.16, AshD, 6); b.box((0, y + 3.65, -1.85), (0.5, 0.35, 0.5), Gold)
    for sx in (-1, 1):
        q = [V(0, y + 0.55, -1.95), V(0, y + 1.35, -1.95), V(sx * 1.35, y + 1.75, -1.95), V(sx * 1.55, y + 0.95, -1.95), V(sx * 1.3, y + 0.12, -1.95)]
        for dz in (-0.14, 0.14):
            for i in range(1, 4): b.tri(q[0] + V(0, 0, dz), q[i] + V(0, 0, dz * 0.4), q[i + 1] + V(0, 0, dz * 0.4), Iron if i != 2 else light(Iron, 0.15))
    snow_on(b, -1.8, 1.8, 1.7, -1.6, 1.5, seed, 0.12)
    for sx in (-1, 1): b.lump((sx * 2.0, y + 5.0, 0.1), (0.7, 0.2, 0.7), SnowC, seed + 20 + sx, 0, 0.1, 0.05)

# ---------------------------------------------------------------- the court and the way up to it
PAVING = 0.06                                     # how high the paving lies over the ground

def court(b):
    """Flagstones before the gate, right up to it in under the arch, a kerb either side, the sill at its outer edge, the two fire bowls."""
    for j in range(13):
        z = -1.2 - j * 2.0; n = 9 if j % 2 else 8
        for i in range(n):
            x = (i - (n - 1) / 2) * 2.35; k = j * 20 + i
            if abs(x) > 10.2 and H(5, k) < 0.3: continue
            t = 0.11 + 0.015 * H(6, k)
            b.box((x, PAVING - t / 2, z), (2.22, t, 1.88), SnowS if H(7, k) < 0.12 else shade(mix(Ash, AshL, H(8, k) * 0.6), (H(9, k) - 0.5) * 0.14))
    b.box((0, PAVING - 0.06, 1.1), (2 * R0 - 0.1, 0.12, 2.9), Ash)
    for s in (-1, 1):
        for j in range(4):
            b.box((s * 14.2, 0.35, -4.0 - j * 6.2), (0.9, 0.9, 5.6), AshD); b.box((s * 14.2, 0.85, -4.0 - j * 6.2), (1.15, 0.22, 5.8), AshL)
            snow_on(b, s * 14.2 - 0.55, s * 14.2 + 0.55, 0.96, -6.8 - j * 6.2, -1.2 - j * 6.2, 60 + j + s, 0.12)
        bowl(b, s * 8.0, 0.0, -4.2, 1.7, 41 + s)
    b.box((0, PAVING - 0.25, -26.6), (29.4, 0.5, 0.8), AshL)

def post(b, seed):
    """A lantern post by the way up to the court: a squat stone pillar with a lamp in its head."""
    b.box((0, 0.1, 0), (0.95, 0.8, 0.95), AshD); taper(b, 0, 0.34, 0.27, -0.34, -0.27, 0.3, 0.4, 2.1, Ash)
    b.box((0, 2.2, 0), (0.85, 0.22, 0.85), AshL); b.box((0, 2.58, 0), (0.46, 0.56, 0.46), Lit)
    for sx in (-1, 1):
        for sz in (-1, 1): b.box((sx * 0.3, 2.58, sz * 0.3), (0.12, 0.56, 0.12), Ash)
    b.box((0, 2.94, 0), (0.92, 0.18, 0.92), AshL); b.turned((0, 3.02, 0), [(0.5, 0), (0.0, 0.45)], SnowC, 4, seed)

def way(b, at):
    """The flagstones of the way up (HoldPlan.Slabs): three or four to a row, worn and askew, one gone here and there, each
    laid on the highest ground under it."""
    z, row = -28.2, 0
    while z > -66.0:
        n = 4 if row % 2 == 0 else 3
        for i in range(n):
            k = row * 8 + i
            if H(k, 1) < 0.12: continue
            w, d = 0.56 + 0.12 * H(k, 2), 0.52 + 0.12 * H(k, 3); x, zz = (i - (n - 1) / 2) * 1.5 + (H(k, 4) - 0.5) * 0.2, z + (H(k, 5) - 0.5) * 0.18
            c = [(x - w, zz - d), (x + w, zz - d), (x + w, zz + d), (x - w, zz + d)]; hs = [at(*q) for q in c]; up = 0
            for v in range(5):
                for u in range(5):
                    tu, tv = u / 4, v / 4; flat = (hs[0] + (hs[1] - hs[0]) * tu) * (1 - tv) + (hs[3] + (hs[2] - hs[3]) * tu) * tv
                    up = max(up, at(x + w * (2 * tu - 1), zz + d * (2 * tv - 1)) - flat)
            q = [V(c[j][0], hs[j] + up + 0.06, c[j][1]) for j in range(4)]; col = shade(mix(Ash, AshL, H(81, k) * 0.6), (H(82, k) - 0.5) * 0.14)
            b.quad(*q, col)
            for j in range(4): b.quad(q[j], q[(j + 1) % 4], q[(j + 1) % 4] + V(0, -0.22, 0), q[j] + V(0, -0.22, 0), dark(col, 0.12))
        z -= 1.45; row += 1

# ---------------------------------------------------------------- where the towers stand (Dwarves/Model/HoldPlan.cs)
# across, in, the radius, how far the walk stands over the highest rock at its foot
TOWERS = [(-19.5, 3.0, 3.6, 9.0), (-33.0, 13.0, 3.0, 6.0), (-34.0, -3.0, 4.0, 9.0), (-54.0, 3.0, 4.2, 10.0), (-67.0, 12.0, 3.4, 8.0), (-50.0, 22.0, 2.8, 5.0),
          (20.0, 4.0, 3.2, 7.0), (36.0, 6.0, 4.2, 9.0), (52.0, 14.0, 3.6, 8.0), (30.0, 34.0, 3.4, 8.0)]

class Ground:
    def __init__(s, path):
        rows = open(path).read().split('\n'); s.n, s.c = int(rows[0].split()[0]), float(rows[0].split()[1])
        s.h = [[float(v) for v in r.split()] for r in rows[1:] if r.strip()]
    def at(s, x, z):
        fx, fz = x / s.c + s.n, z / s.c + s.n; ix, iz = int(math.floor(fx)), int(math.floor(fz)); ix = max(0, min(2 * s.n - 1, ix)); iz = max(0, min(2 * s.n - 1, iz)); tx, tz = fx - ix, fz - iz
        a, b, c, d = s.h[iz][ix], s.h[iz][ix + 1], s.h[iz + 1][ix], s.h[iz + 1][ix + 1]
        return (a + (b - a) * tx) * (1 - tz) + (c + (d - c) * tx) * tz
    def build(s, sc):
        n = 2 * s.n + 1; vs = [((i - s.n) * s.c, -(j - s.n) * s.c, s.h[j][i]) for j in range(n) for i in range(n)]
        fs = []
        for j in range(n - 1):
            for i in range(n - 1): v = j * n + i; fs += [(v, v + n + 1, v + 1), (v, v + n, v + n + 1)]
        me = bpy.data.meshes.new('Ground'); me.from_pydata(vs, [], fs); ob = bpy.data.objects.new('Ground', me); sc.collection.objects.link(ob)
        m = bpy.data.materials.new('HoldGround'); m.use_nodes = True; nt = m.node_tree; bsdf = next(q for q in nt.nodes if q.type == 'BSDF_PRINCIPLED'); bsdf.inputs['Roughness'].default_value = 1
        g = nt.nodes.new('ShaderNodeNewGeometry'); sp = nt.nodes.new('ShaderNodeSeparateXYZ'); nt.links.new(g.outputs['Normal'], sp.inputs[0])
        rmp = nt.nodes.new('ShaderNodeValToRGB'); rmp.color_ramp.elements[0].position = 0.62; rmp.color_ramp.elements[1].position = 0.74
        rmp.color_ramp.elements[0].color = (0.2, 0.19, 0.2, 1); rmp.color_ramp.elements[1].color = (0.85, 0.9, 0.95, 1)
        nt.links.new(sp.outputs[2], rmp.inputs[0]); nt.links.new(rmp.outputs[0], bsdf.inputs['Base Color']); me.materials.append(m)

# ---------------------------------------------------------------- the scene
def glowing(ob, strength):
    """What is lit (the glow colours) lights up."""
    m = bpy.data.materials.get('HoldLit')
    if m is None:
        m = bpy.data.materials.new('HoldLit'); m.use_nodes = True; nt = m.node_tree; bsdf = next(q for q in nt.nodes if q.type == 'BSDF_PRINCIPLED')
        at = nt.nodes.new('ShaderNodeAttribute'); at.attribute_name = 'Col'; nt.links.new(at.outputs['Color'], bsdf.inputs['Base Color']); nt.links.new(at.outputs['Color'], bsdf.inputs['Emission Color']); bsdf.inputs['Emission Strength'].default_value = strength
    ob.data.materials.append(m); cols = [tuple(lin(v) for v in g) for g in GLOWS]; ca = ob.data.color_attributes['Col'].data
    for p in ob.data.polygons:
        c = ca[ob.data.loops[p.loop_start].vertex_index].color
        if any(sum(abs(c[i] - g[i]) for i in range(3)) < 0.02 for g in cols): p.material_index = 1

def build():
    sc = sketch_scene('Hold', (300, 300, 300), (0.8, 0.86, 0.93), 'HoldSnow')
    if GROUND: bpy.data.objects.remove(next(o for o in sc.objects if o.name.startswith('VegGround')))
    G = Ground(GROUND) if GROUND else None
    if G: G.build(sc)
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.data.energy = 3.0; sun.data.color = (1, 0.78, 0.6); sun.rotation_euler = (math.radians(62), 0, math.radians(-48))
    bg = next(q for q in sc.world.node_tree.nodes if q.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.62, 0.55, 0.85, 1); bg.inputs[1].default_value = 0.8
    total = 0
    def put(name, f, x=0, y=0, z=0, yaw=0, show=True):
        nonlocal total
        b = FB(); 
        with b.push((0, 0, 0), yaw=yaw): f(b)
        ob = b.build(name, x, z, sc); ob.location.z = y; glowing(ob, 3.5)
        t = sum(len(p.vertices) - 2 for p in ob.data.polygons); total += t; print('%-12s %6d tris' % (name, t)); return ob
    at = lambda x, z: G.at(x, z) if G else 0.0
    put('gatehouse', gatehouse); put('court', court); put('way', lambda b: way(b, at))
    for s in (-1, 1): put('guard%d' % s, lambda b, s=s: guard(b, s, 70 + s), s * 11.6, 0, -19.0, 0)
    for i, (x, z, r, up) in enumerate(TOWERS):
        hs = [at(x + math.cos(math.tau * k / 12) * r * q, z + math.sin(math.tau * k / 12) * r * q) for k in range(12) for q in (0.5, 1.0)]
        hi, lo = max(hs), min(hs); put('tower%d' % i, lambda b: tower(b, r, up, hi - lo + 2.0, 100 + i * 7), x, hi, z)
    for i in range(4):
        for s in (-1, 1): z = -31.0 - i * 9.0; put('post', lambda b: post(b, i), s * 4.6, at(s * 4.6, z), z)
    f = FB(); f.capsule((1.2, 0.35, -8), (1.2, 1.1, -8), 0.2, hexc('#4f7fd0'), 10); f.sphere((1.2, 1.5, -8), 0.26, hexc('#f2c9a0'), 8, 12); f.build('figure', 0, 0, sc)
    print('in all', total)
    views = {'front': ((0, 15, 0), (0, 6, -62), 30), 'quarter': ((-12, 22, 4), (24, 12, -92), 32), 'far': ((-8, 30, 10), (60, 14, -200), 40), 'door': ((0, 6, 0), (3.5, 2.2, -18), 26),
             'tower': ((-33, at(-33, -2) + 2, -2), (-20, at(-33, -2) + 4, -40), 45), 'guard': ((11.6, 5, -19), (4, 3.5, -34), 35), 'top': ((0, 10, 0), (40, 120, -110), 35)}
    look, eye, lens = views[VIEW]
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; cam.clip_end = 2000; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((look[0], -look[2], look[1])), Vector((eye[0], -eye[2], eye[1]))
    if G and e.z < at(eye[0], eye[2]) + 2: e.z = at(eye[0], eye[2]) + 2
    co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()
    if ARG:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3
        sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.3
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
        sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)

build()
