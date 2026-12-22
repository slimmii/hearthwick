# Emberhold, the dwarves' castle in the mountains (Scripts/Dwarves/HoldMeshes*.cs mirror it part for part; where it stands and
# the rock round it: Scripts/World/WorldLayout.Hold.cs, what stands where: Scripts/Dwarves/Model/HoldPlan.cs): a colossal king
# of stone, enthroned against the mountain. The gate stands shut between his boots, his beard falls over it in locks and a
# plait with bronze rings; his eyes are slits with the forge's light in them; his helmet carries the citadel for a crown, a
# beacon on its keep. The throne is the fortress: its back a wall of windows between two pillars, its arms the ramparts
# either side of the court, on which his hands rest, one round the haft of a hammer, one under a bowl of fire; terraces with
# halls behind battlements for its wings. The court lies high over a gorge, a causeway climbs to it between stone wardens,
# and molten metal runs out of the ends of the throne's arms into the depths. He is a statue, not a giant: blocks and
# joints, cracked, chunks lost, snow on whatever faces up. (What only the game has: snow caps and icicles, HoldSnow.cs, which
# lays them over any mesh; the blind arches of the causeway; the ramp at its foot.)
# Game metres, y over the court, the front looks along -Z (x to the left hand of whoever stands before it).
# The ground is the game's own, written by   cd Tests/ModelTest && dotnet run -c Release -- --hold --seed=1207 --ground=FILE
# It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/dwarfhold.py -- out.png VIEW samples width height [ground file]
# VIEW: way, front, quarter, side, court, up, face, gate, hammer, causeway, warden, crown, wing, far, top. HOLD_SNOW=0 leaves
# the snow off, HOLD_NIGHT=1 shows it after dark.
# or, in a live Blender (the MCP), exec it with VIEW (and GROUND) set: it builds the scene "Hold" and renders nothing.
import sys, os, math
ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else None
if ARG: OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); GROUND = ARG[5] if len(ARG) > 5 else None
else: VIEW = globals().get('VIEW', 'quarter'); GROUND = globals().get('GROUND')
SNOW = os.environ.get('HOLD_SNOW', '1') != '0'; NIGHT = os.environ.get('HOLD_NIGHT', '0') == '1'
S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ---------------------------------------------------------------- colours (Dwarves/HoldMeshes.cs)
Ash, AshD, AshL = hexc('#9a8b7e'), hexc('#756860'), hexc('#b3a496')        # the king's stone, its recesses, its mouldings
Rock, RockD, RockL = hexc('#625956'), hexc('#4a4341'), hexc('#7d736d')      # the fortress's stone, darker
Deep, Joint = hexc('#2f2927'), hexc('#4a413e')                             # the dark of niches; the joints between the blocks
Bronze, BronzeD, BronzeL = hexc('#7b5a3a'), hexc('#57402c'), hexc('#a67c48')
Verd = hexc('#5f8474')                                                     # bronze the weather has got at
Gold, Iron = hexc('#dba94a'), hexc('#4d4f57')
SnowC, SnowS, Ice = hexc('#f2f6fa'), hexc('#d6e2ee'), hexc('#bfe0f2')
Lit, Coal, Fire, FireC = hexc('#ffab4e'), hexc('#ff6a1e'), hexc('#ff9a2e'), hexc('#ffe08a')
GLOWS = (Lit, Coal, Fire, FireC)

# ---------------------------------------------------------------- masonry
def face(b, ps, col, behind):
    """A flat face whose front looks away from `behind` (the snow asks which way it looks)."""
    ps = [Vector(p) for p in ps]; n = (ps[1] - ps[0]).cross(ps[2] - ps[0]) if len(ps) == 3 else (ps[2] - ps[0]).cross(ps[3] - ps[1])
    if n.length < 1e-9: return
    if n.dot(sum(ps, Vector()) / len(ps) - Vector(behind)) < 0: ps.reverse()
    if not hasattr(b, 'out'): b.out = set()
    b.out.add(len(b.f)); b.quad(*ps, col) if len(ps) == 4 else b.face(ps, [col] * 3)

def wall(b, p0, p1, p2, p3, col, seed, course=2.6, block=4.0, joints=True, behind=None):
    """A face of blocks: p0, p1 its foot, p2, p3 its top (p3 over p0). Courses with their blocks set half over each other, no two
    of a tone, one here and there that has lost its face; a dark joint under each course."""
    p0, p1, p2, p3 = map(Vector, (p0, p1, p2, p3)); behind = Vector(behind) if behind is not None else (p0 + p2) / 2 + V(0, 0, 9)
    up = ((p3 - p0).length + (p2 - p1).length) / 2; wide = ((p1 - p0).length + (p2 - p3).length) / 2
    rows = max(1, round(up / course)); n = max(1, round(wide / block))
    at = lambda u, v: (p0 + (p1 - p0) * u) * (1 - v) + (p3 + (p2 - p3) * u) * v
    j = min(0.09, 0.14 / course) if joints and rows > 1 else 0
    for r in range(rows):
        v0, v1 = r / rows, (r + 1) / rows
        if j and r: face(b, (at(0, v0), at(1, v0), at(1, v0 + j / rows), at(0, v0 + j / rows)), Joint, behind); v0 += j / rows
        cuts = [0.0] + [(k + (0.5 if r % 2 else 0.0)) / n for k in range(0 if r % 2 else 1, n)] + [1.0]
        for k in range(len(cuts) - 1):
            h = H(seed + r * 57, k); c = shade(col, (h - 0.5) * 0.2)
            if H(seed + r * 31, k + 400) < 0.05: c = dark(c, 0.24)
            face(b, (at(cuts[k], v0), at(cuts[k + 1], v0), at(cuts[k + 1], v1), at(cuts[k], v1)), c, behind)

def hexa(b, lo, hi, col, seed=0, course=2.6, block=4.0, top=None, joints=True, bottom=False):
    """A block of masonry between two rings of four corners (its foot and its top, going round the same way)."""
    lo = [Vector(p) for p in lo]; hi = [Vector(p) for p in hi]; m = sum(lo + hi, Vector()) / 8
    for i in range(4): wall(b, lo[i], lo[(i + 1) % 4], hi[(i + 1) % 4], hi[i], col, seed + i * 977, course, block, joints, m)
    face(b, hi, top or light(col, 0.08), m)
    if bottom: face(b, lo, dark(col, 0.25), m)

def frus(b, lo, hi, col, seed=0, s=1, **kw):
    """The same between two rectangles (x0, x1, z0, z1, y); s = -1: mirrored in x."""
    r = lambda q: [V(s * q[0], q[4], q[2]), V(s * q[1], q[4], q[2]), V(s * q[1], q[4], q[3]), V(s * q[0], q[4], q[3])]
    hexa(b, r(lo), r(hi), col, seed, **kw)

def plain(b, lo, hi, col, s=1, top=None, bottom=False):
    """A frustum with plain faces: mouldings, bands, small things."""
    r = lambda q: [V(s * q[0], q[4], q[2]), V(s * q[1], q[4], q[2]), V(s * q[1], q[4], q[3]), V(s * q[0], q[4], q[3])]
    lo, hi = r(lo), r(hi); m = sum(lo + hi, Vector()) / 8
    for i in range(4): face(b, (lo[i], lo[(i + 1) % 4], hi[(i + 1) % 4], hi[i]), col if i != 2 else dark(col, 0.1), m)
    face(b, hi, top or light(col, 0.08), m)
    if bottom: face(b, lo, dark(col, 0.25), m)

def tube(b, secs, col, seed, sides=8, bands=(), joint=True):
    """A limb of blocks along sections (middle, half width, half height, the way its top faces, its side): a block to a face,
    a dark joint between two sections. bands: sections that are bronze."""
    R = []
    for p, w, h, u, s in secs:
        p, u, s = Vector(p), Vector(u), Vector(s)
        R.append([p + s * (w * math.cos(math.tau * (j + 0.5) / sides) / math.cos(math.pi / sides)) + u * (h * math.sin(math.tau * (j + 0.5) / sides) / math.cos(math.pi / sides)) for j in range(sides)])
    for i in range(len(R) - 1):
        A, B = R[i], R[i + 1]
        if joint and i: C = [a + (q - a) * 0.05 for a, q in zip(A, B)]
        else: C = A
        for j in range(sides):
            j1 = (j + 1) % sides; base = col if i not in bands else Bronze; c = shade(base, (H(seed + i * 13, j) - 0.5) * 0.18)
            m = Vector(secs[i][0])
            if C is not A: face(b, (A[j], A[j1], C[j1], C[j]), Joint, m)
            face(b, (C[j], C[j1], B[j1], B[j]), c, m)
    for ring, c in ((R[0], dark(col, 0.1)), (R[-1], col)):
        m = sum(ring, Vector()) / sides
        for j in range(sides): b.tri(m, ring[j], ring[(j + 1) % sides], c)

def gem(b, c, w, h, d, col):
    """A lozenge standing out of a face that looks along -Z: its middle, half width, half height, how far out."""
    c = Vector(c); q = [c + V(-w, 0, 0), c + V(0, -h, 0), c + V(w, 0, 0), c + V(0, h, 0)]; t = c + V(0, 0, -d)
    for i in range(4): b.tri(q[i], q[(i + 1) % 4], t, shade(col, (0.1, -0.12, -0.04, 0.16)[i]))

def slit(b, x, y, z, w, h, frame=None, dim=0.3):
    """A tall lit window in a face that looks along -Z: its middle, a frame of stone, a pointed head, an iron bar."""
    f = frame or 0.32 * w
    b.box((x, y, z - 0.1), (w + 2 * f, h + 2 * f, 0.3), RockD); b.box((x, y, z - 0.2), (w, h, 0.2), Lit if H(int(x * 7 + b.xf[0][3] * 3 + b.xf[2][3] * 5), int(y * 3)) >= dim else Deep)
    b.tri(V(x - w / 2 - f, y + h / 2 + f, z - 0.25), V(x + w / 2 + f, y + h / 2 + f, z - 0.25), V(x, y + h / 2 + f + 0.55 * w + f, z - 0.25), RockL)
    b.box((x, y, z - 0.33), (0.13 * w, h, 0.08), Iron); b.box((x, y - h / 2 - f, z - 0.3), (w + 3 * f, 0.7 * f + 0.1, 0.7), RockL)

def merlons(b, x0, z0, x1, z1, y, seed, w=1.3, h=1.7, d=0.9):
    """Battlements along a line: square teeth, one lost here and there."""
    L = math.hypot(x1 - x0, z1 - z0); n = max(1, round(L / (w * 1.75))); yaw = math.degrees(math.atan2(-(z1 - z0), x1 - x0))
    for i in range(n):
        if H(seed, i) < 0.06: continue
        t = (i + 0.5) / n
        with b.push((x0 + (x1 - x0) * t, y, z0 + (z1 - z0) * t), yaw=yaw): b.box((0, h / 2 - 0.05, 0), (w, h * (0.9 + 0.15 * H(seed, i + 50)), d), shade(RockL, (H(seed, i + 90) - 0.5) * 0.16))

def corbels(b, x0, x1, y, z, seed, w=0.9, h=1.3, d=0.9, col=None):
    """A row of steps under a ledge, over a face that looks along -Z."""
    n = max(1, round((x1 - x0) / (w * 2)))
    for i in range(n):
        x = x0 + (x1 - x0) * (i + 0.5) / n
        plain(b, (x - w / 2, x + w / 2, z - 0.1, z + 0.3, y - h), (x - w / 2, x + w / 2, z - d, z + 0.3, y), shade(col or Rock, (H(seed, i) - 0.5) * 0.12))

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

# ---------------------------------------------------------------- the gate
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

# ---------------------------------------------------------------- the king
SIDES = (-1, 1)
GateK = 1.35                                       # the gate is the old one, this much larger
HANDS = (-27.0, 27.0)                              # the hammer's hand (on the right of whoever looks at him) and the ember's

def king_legs(b):
    """His boots either side of the gate, greaves, knees, the skirt of his mail over his lap."""
    for s in SIDES:
        plain(b, (8.9, 19.3, -14.3, 3, -1), (9.0, 19.2, -14.2, 3, 1.2), AshD, s)                                    # the sole
        frus(b, (9.3, 18.9, -13.7, 3, 1.2), (10.0, 18.2, -12.0, 3, 4.6), Ash, 10 + s, s, course=1.7, block=2.4)     # the foot
        frus(b, (9.9, 18.3, -8.8, 3, 4.6), (10.8, 17.4, -4.8, 3, 9.0), Ash, 14 + s, s, course=1.5, block=2.4)       # the instep
        plain(b, (9.0, 19.2, -14.1, -10.6, 1.2), (9.8, 18.4, -12.4, -10.6, 5.0), Bronze, s, top=BronzeL)            # a bronze toe cap
        for i in range(5): x = s * (10.4 + i * 1.85); b.cyl((x, 2.0, -13.8), (x, 2.0, -14.15), 0.24, 0.1, Gold, 6)
        gem(b, (s * 14.1, 3.4, -13.05), 1.6, 1.0, 0.6, BronzeL)
        frus(b, (10.2, 18.0, -4.6, 4, 8.6), (9.2, 19.0, -7.2, 4, 22.6), Ash, 20 + s, s, course=2.3, block=2.6)      # the greave
        hexa(b, [V(s * 12.7, 9.5, -4.4), V(s * 14.1, 9.5, -6.2), V(s * 15.5, 9.5, -4.4), V(s * 14.1, 9.5, -3)],     # its keel
             [V(s * 12.3, 21.2, -7.0), V(s * 14.1, 22.4, -9.4), V(s * 15.9, 21.2, -7.0), V(s * 14.1, 21.2, -5)], AshL, 24 + s, course=2.3, block=9)
        plain(b, (9.9, 18.3, -5.3, 4, 8.8), (9.8, 18.4, -5.6, 4, 10.2), Bronze, s, top=BronzeL)
        plain(b, (9.0, 19.2, -7.6, 4, 20.0), (8.8, 19.4, -8.0, 4, 21.4), Bronze, s, top=BronzeL)
        # the knee: a cap of three steps, a boss on it
        frus(b, (8.6, 19.6, -9.6, 1, 22.0), (9.2, 19.0, -12.6, 1, 25.4), AshL, 30 + s, s, course=1.8, block=3)
        frus(b, (9.2, 19.0, -12.6, 1, 25.4), (10.6, 17.6, -10.2, 3, 29.8), AshL, 34 + s, s, course=1.8, block=3)
        b.cyl((s * 14.1, 25.6, -12.0), (s * 14.1, 25.6, -13.4), 2.3, 1.9, BronzeD, 8); gem(b, (s * 14.1, 25.6, -13.4), 1.3, 1.3, 1.1, Gold)
        # the thigh, plates of mail over it
        frus(b, (9.4, 18.8, -8, 15, 21.5), (9.8, 18.4, -8, 15, 30.0), AshD, 38 + s, s)
        for k in range(3): plain(b, (8.4 - 0.2 * k, 19.8 + 0.2 * k, -5.4 + 4.6 * k, 0.6 + 4.6 * k, 23.4 + 0.9 * k), (9.0 - 0.2 * k, 19.2 + 0.2 * k, -4.4 + 4.6 * k, 1.6 + 4.6 * k, 31.2 + 1.3 * k), shade(Ash, -0.06 * k), s, top=AshL)
    # his robe between the knees, over the arch: folds, a hem with chevrons
    frus(b, (-9.2, 9.2, -1.6, 14, 24.6), (-8.8, 8.8, -3.6, 14, 33.0), AshD, 44, course=2.8, block=2.4)
    plain(b, (-9.4, 9.4, -2.2, 14, 23.4), (-9.4, 9.4, -2.2, 14, 25.0), Bronze, bottom=True)
    for i in range(9): x = (i - 4) * 2.0; b.tri(V(x - 0.9, 23.6, -2.4), V(x + 0.9, 23.6, -2.4), V(x, 24.8, -2.4), Gold)

def king_body(b):
    """His belt, breastplate and collar, the pauldrons in three plates, the upper arms."""
    frus(b, (-18.4, 18.4, 0.6, 26, 30), (-19.0, 19.0, 0.2, 26, 34.4), BronzeD, 50, course=1.6, block=3.2)
    for i in range(-3, 4):
        if i: gem(b, (i * 4.6, 32.2, 0.3), 1.5, 1.5, 0.8, Bronze)
    frus(b, (-18.2, 18.2, 1.6, 26, 34.2), (-25.5, 25.5, -1.6, 26, 52.0), Ash, 54, course=2.9, block=4.2)
    frus(b, (-25.5, 25.5, -1.6, 26, 52.0), (-14, 14, 2.0, 24, 59.5), AshD, 58, course=2.6, block=4)
    for s in SIDES:
        # (the plates overlap, the lowest first; a bronze rim to each)
        for k, (lo, hi) in enumerate((((23.5, 40.0, -7.4, 20, 40.0), (24.5, 38.2, -6.2, 20, 47.2)), ((19.0, 37.6, -7.0, 21, 45.4), (20.0, 34.6, -4.6, 21, 52.6)), ((14.6, 33.2, -5.6, 22, 50.6), (16.4, 28.0, -1.6, 21, 58.6)))):
            frus(b, lo, hi, (Ash, Ash, AshL)[k], 60 + 7 * k + s, s, course=2.4, block=3.4)
            plain(b, (lo[0] - 0.4, lo[1] + 0.5, lo[2] - 0.6, lo[3], lo[4] - 0.7), (lo[0] - 0.3, lo[1] + 0.4, lo[2] - 0.5, lo[3], lo[4] + 0.8), Bronze, s, top=BronzeL, bottom=True)
        for i in range(4): gem(b, (s * (22.6 + i * 3.6), 48.6, -5.9 + 0.05 * i), 0.9, 0.9, 0.7, Gold)
        frus(b, (25.6, 37.6, -3.4, 12, 27.0), (25.6, 38.0, -4.8, 14, 42.0), AshD, 80 + s, s, course=2.8, block=3.4)
        plain(b, (25.2, 38.2, -4.4, 12, 35.0), (25.2, 38.2, -4.7, 12, 37.2), Bronze, s, top=BronzeL, bottom=True)

def king_arms(b):
    """His forearms along the arms of the throne; the right hand round the hammer's haft, the left under a bowl."""
    U, X = (0, 1, 0), (1, 0, 0)
    for s in SIDES:
        x1 = 31.4; x2 = abs(HANDS[0])
        secs = [((s * x1, 31.0, 4.0), 5.6, 5.2, U, X), ((s * (x1 - 0.2), 31.0, 0.6), 5.8, 5.4, U, X), ((s * (x1 - 0.8), 30.9, -3.0), 5.5, 5.1, U, X), ((s * (x1 - 1.6), 30.7, -6.4), 5.1, 4.8, U, X),
                ((s * (x1 - 2.3), 30.6, -9.8), 4.8, 4.5, U, X), ((s * (x1 - 3.1), 30.5, -13.2), 4.4, 4.2, U, X), ((s * (x1 - 3.8), 30.4, -16.6), 4.0, 3.9, U, X), ((s * (x2 + 0.1), 30.4, -20.4), 3.7, 3.6, U, X)]
        tube(b, secs, Ash, 90 + s, 8)
        # the vambrace: bronze at both its ends, a keel along it, the elbow's cop
        for (p, w, h, u, x), (q, w2, h2, _, _) in ((secs[2], secs[3]), (secs[6], secs[7])): tube(b, [(p, w + 0.55, h + 0.55, u, x), (Vector(p).lerp(Vector(q), 0.55), w + 0.45, h + 0.45, u, x)], Bronze, 94)
        hexa(b, [V(s * (x1 - 2.6), 34.9, -5.6), V(s * (x1 + 0.0), 34.9, -5.6), V(s * x2 + s * 1.4, 33.4, -17.6), V(s * x2 - s * 0.6, 33.4, -17.6)],
             [V(s * (x1 - 1.6), 36.9, -5.0), V(s * (x1 - 1.0), 36.9, -5.0), V(s * x2 + s * 0.7, 34.8, -17.8), V(s * x2 + s * 0.1, 34.8, -17.8)], AshL, 97, course=9, block=3)
        frus(b, (24.6, 38.8, -4.6, 6, 26.0), (27.0, 36.6, -6.2, 5, 30.6), AshL, 100 + s, s, course=2.3, block=3)
    # the right fist: its back, four fingers one over the other round the haft, the thumb over them
    x = HANDS[0]
    frus(b, (x - 4.0, x + 4.0, -26.4, -19.8, 26.2), (x - 4.0, x + 4.0, -26.4, -19.8, 35.6), Ash, 110, course=2.4, block=3)
    for k in range(4):
        y = 26.0 + 2.45 * k; w = 0.25 * (k % 2)
        frus(b, (x - 4.7 + w, x + 4.3 - w, -31.0 + w, -26.0, y), (x - 4.6 + w, x + 4.2 - w, -30.7 + w, -26.0, y + 2.25), shade(Ash, 0.05 if k % 2 else -0.03), 114 + k, course=3, block=3.1)
        plain(b, (x + 3.9 - w, x + 5.0 - w, -30.4 + w, -24.4, y + 0.1), (x + 3.9 - w, x + 4.8 - w, -30.2 + w, -24.6, y + 2.1), AshD)
    hexa(b, [V(x - 5.4, 33.0, -27.0), V(x - 3.2, 33.0, -30.9), V(x + 1.0, 35.3, -31.6), V(x + 1.0, 35.3, -27.4)], [V(x - 5.0, 35.8, -26.6), V(x - 3.0, 35.9, -30.6), V(x + 1.0, 37.6, -31.0), V(x + 1.0, 37.6, -27.4)], AshL, 119, course=4, block=2.4)
    # the left hand: the palm open under the bowl, its fingers up round it
    x = HANDS[1]
    frus(b, (x - 4.4, x + 4.4, -31.2, -19.6, 26.2), (x - 5.0, x + 5.0, -32.6, -19.6, 30.4), Ash, 122, course=2.2, block=3)
    for a in (-158, -124, -90, -56, 14):
        c, d = math.cos(math.radians(a)), math.sin(math.radians(a)); cx, cz = x, -26.6; t = V(-d, 0, c) * 1.25
        P = lambda r, y: V(cx + c * r, y, cz + d * r)
        for (r0, y0, r1, y1) in ((4.0, 28.6, 6.9, 31.6), (6.9, 31.6, 7.4, 35.2)):
            hexa(b, [P(r0 - 1.0, y0) - t, P(r0 - 1.0, y0) + t, P(r0 + 1.0, y0 - 1.0) + t, P(r0 + 1.0, y0 - 1.0) - t], [P(r1 - 1.0, y1) - t * 0.9, P(r1 - 1.0, y1) + t * 0.9, P(r1 + 0.9, y1 - 0.3) + t * 0.9, P(r1 + 0.9, y1 - 0.3) - t * 0.9], AshL if y0 > 30 else Ash, 124 + int(a), course=4, block=4)

def ember_bowl(b):
    x = HANDS[1]; b.turned((x, 0, -26.6), [(2.2, 29.8), (4.6, 31.6), (6.0, 34.2), (6.6, 36.4), (6.2, 37.2), (5.6, 36.8), (4.0, 35.6), (0, 35.0)], Bronze, 12, 130, lambda i: (BronzeD, Bronze, Bronze, BronzeL, Gold, BronzeD, Coal, Coal)[i])
    flame(b, x, 35.4, -26.6, 7.4, 3)

def king_hammer(b):
    """The hammer his right hand stands on the throne's arm: a haft bound with bronze, a head of stone, runes in its faces."""
    x = HANDS[0]; z = -27.4
    b.turned((x, 0, z), [(2.6, 23.6), (2.6, 25.4), (1.9, 26.2), (1.8, 49.0)], AshD, 8, 140)
    for y in (37.6, 42.4): b.turned((x, 0, z), [(1.9, y), (2.35, y + 0.3), (2.35, y + 1.3), (1.9, y + 1.6)], Bronze, 8, 141)
    frus(b, (x - 5.0, x + 5.0, z - 3.9, z + 3.9, 47.2), (x - 5.0, x + 5.0, z - 3.9, z + 3.9, 56.4), Ash, 142, course=2.4, block=3.4, bottom=True)
    for s in SIDES:
        S = lambda a, c: tuple(sorted((x + s * a, x + s * c)))
        frus(b, S(4.8, 9.8) + (z - 5.0, z + 5.0, 46.2), S(4.8, 9.8) + (z - 5.0, z + 5.0, 57.4), AshL, 146 + s, course=2.4, block=2.8, bottom=True)
        plain(b, S(4.2, 5.8) + (z - 5.4, z + 5.4, 45.8), S(4.2, 5.8) + (z - 5.4, z + 5.4, 57.8), Bronze, bottom=True, top=BronzeL)
        plain(b, S(9.5, 10.9) + (z - 4.3, z + 4.3, 46.9), S(9.5, 10.9) + (z - 4.3, z + 4.3, 56.7), AshD, bottom=True)
    plain(b, (x - 1.8, x + 1.8, z - 1.8, z + 1.8, 56.4), (x - 1.1, x + 1.1, z - 1.1, z + 1.1, 59.2), Bronze, top=Gold)
    rune(b, (x, 51.8, z - 3.92), 3.0, 'hearth')

# (the runes are the standing stones': tools/blender_sketch/runestones.py, which mirrors Runestones/Model/Runes.cs)
T = open(S + 'runestones.py').read(); T = T[T.index('RUNES = [') + 8:]; RUNES = {r[0]: r[2] for r in eval(T[:T.index('\n]') + 2])}
def rune(b, c, r, k, col=None, w=0.17):
    """A rune cut in a face that looks along -Z, the forge's light in it."""
    c = Vector(c)
    for st in RUNES[k]:                                                             # (+x is on the left hand of whoever reads it)
        for p, q in zip(st, st[1:]): b.beam(c + V(-p[0], p[1] - 2, 0) * (r / 2), c + V(-q[0], q[1] - 2, 0) * (r / 2), w * r, 0.16, col or Lit)

def lock(b, x0, y0, z0, x1, y1, z1, w0, w1, deep, col, seed):
    """A lock of the beard: a keeled strand of blocks from its root to a cut point."""
    n = max(2, round(abs(y0 - y1) / 3.4)); P = []
    for i in range(n + 1):
        t = i / n; w = w0 + (w1 - w0) * t; c = V(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t); P.append((c + V(-w, 0, 0), c + V(0, 0, -deep), c + V(w, 0, 0)))
    for i in range(n):
        (a0, k0, c0), (a1, k1, c1) = P[i], P[i + 1]; g = 0.05
        if i: a0, k0, c0 = a0.lerp(a1, g), k0.lerp(k1, g), c0.lerp(c1, g); m = (P[i][0] + P[i][2]) / 2 + V(0, 0, 2); face(b, (P[i][0], P[i][1], k0, a0), Joint, m); face(b, (P[i][1], P[i][2], c0, k0), Joint, m)
        c = shade(col, (H(seed, i) - 0.5) * 0.16)
        m = (a0 + c1) / 2 + V(0, 0, 2); face(b, (a0, k0, k1, a1), light(c, 0.05), m); face(b, (k0, c0, c1, k1), dark(c, 0.07), m)
    a, k, c = P[-1]; tip = V(x1, y1 - 1.5 * w1, z1 + 0.2); m = (a + c) / 2 + V(0, 0, 2); face(b, (a, k, tip), col, m); face(b, (k, c, tip), dark(col, 0.1), m)

def ring_band(b, x, y, z, r, h, seed):
    """A bronze ring round a plait."""
    b.turned((x, 0, z), [(r * 0.9, y - h / 2), (r * 1.08, y - h * 0.3), (r * 1.08, y + h * 0.3), (r * 0.9, y + h / 2)], Bronze, 8, seed, lambda i: (BronzeD, BronzeL, Bronze, BronzeD)[i])

def plait(b, x0, y0, z0, x1, y1, z1, w, seed, step=2.5):
    """A plait: wedges of stone laid over each other from either side."""
    n = max(2, round(abs(y0 - y1) / step)); h = (y0 - y1) / n
    at = lambda t: V(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, z0 + (z1 - z0) * t)
    for i in range(n + 1):
        t = i / (n + 0.6); s = 1 if i % 2 else -1; W = w * (1 - 0.3 * t); p = at(t)
        # (a lobe: out at the side, down and across under the next one)
        q = [p + V(s * W * 0.25, 0.75 * h, 0.1 * W), p + V(s * W, 0.3 * h, 0.35 * W), p + V(s * W * 0.95, -0.35 * h, 0.35 * W), p + V(-s * W * 0.3, -1.05 * h, 0.0), p + V(-s * W * 0.5, -0.35 * h, -0.2 * W)]
        m = p + V(s * W * 0.25, -0.1 * h, -0.75 * W); col = shade(AshL, (H(seed, i) - 0.5) * 0.16)
        for k in range(5): face(b, (q[k], q[(k + 1) % 5], m), shade(col, (0.08, 0.0, -0.12, -0.2, 0.02)[k]), p + V(0, 0, 4))

def king_head(b):
    """His face under the helmet: a heavy brow, slits of eyes with the forge's light in them, nose, moustache, beard."""
    frus(b, (-11.4, 11.4, -3.4, 22, 54), (-12.6, 12.6, -4.4, 22, 74), Ash, 150, course=2.6, block=3.6)
    # the nose, a band of bronze down from the helmet over it
    plain(b, (-3.9, 3.9, -10.6, -4, 57.4), (-3.5, 3.5, -12.6, -4, 59.0), AshD, bottom=True)
    frus(b, (-3.5, 3.5, -12.6, -4, 59.0), (-1.7, 1.7, -8.4, -4, 68.6), AshL, 154, course=2.4, block=9)
    for s in SIDES:
        # the sockets, dark, and the eyes in them; the cheeks
        b.quad(V(s * 2.4, 63.6, -5.0), V(s * 11.0, 64.4, -4.9), V(s * 11.6, 69.6, -5.0), V(s * 1.6, 67.6, -5.0), Deep)
        b.quad(V(s * 3.4, 64.7, -5.35), V(s * 9.4, 65.9, -5.35), V(s * 9.0, 67.2, -5.35), V(s * 3.8, 66.5, -5.35), Coal)
        b.quad(V(s * 4.6, 65.25, -5.45), V(s * 8.4, 65.95, -5.45), V(s * 8.2, 66.6, -5.45), V(s * 4.8, 66.1, -5.45), Fire)
        hexa(b, [V(s * 3.4, 56.0, -8.6), V(s * 11.6, 55.4, -5.8), V(s * 11.6, 55.4, 0), V(s * 3.4, 56, 0)], [V(s * 2.6, 63.4, -7.0), V(s * 11.2, 64.6, -7.0), V(s * 11.2, 64.6, 0), V(s * 2.6, 63.4, 0)], Ash, 158 + s, course=2.4, block=3.2)
        plain_quad = [V(s * 2.7, 63.2, -7.4), V(s * 11.0, 64.4, -7.6), V(s * 11.0, 65.2, -5.0), V(s * 2.7, 64.0, -5.0)]
        # the brow: a ledge of stone, low at the nose
        hexa(b, [V(s * 0.0, 66.6, -11.2), V(s * 12.4, 69.0, -9.0), V(s * 12.4, 69.6, -3), V(s * 0.0, 67.6, -3)], [V(s * 0.0, 70.2, -10.8), V(s * 13.2, 73.2, -8.8), V(s * 13.2, 73.2, -3), V(s * 0.0, 71.0, -3)], AshL, 162 + s, course=1.9, block=3.2, bottom=True)
        # the moustache: three strands sweeping out from under the nose, the ends turned up in bronze
        for k, (dy, dz, r) in enumerate(((0.0, 0.0, 2.3), (-1.7, 0.7, 1.9))):
            pts = [V(s * 0.9, 57.0 + dy, -11.6 + dz), V(s * 4.4, 55.7 + dy, -13.2 + dz), V(s * 8.4, 53.0 + dy, -13.2 + dz), V(s * 12.4, 50.6 + dy, -11.4 + dz), V(s * 15.8, 50.4 + dy, -9.4 + dz), V(s * 18.0, 52.4 + dy, -8.4 + dz)]
            rr = [r * 0.8, r, r * 0.95, r * 0.8, r * 0.55, r * 0.22]
            if s < 0 and k == 0: pts, rr = pts[:5], [r * 0.8, r, r * 0.95, r * 0.8, r * 0.62]           # (the tip of the one on the right broke off long ago)
            b.limb(pts, rr, AshL if k == 0 else Ash, 6, 166 + 3 * k + s, capA=Ash, capB=AshD, twist=0.0)
            if not (s < 0 and k == 0): ring_band_at(b, pts[4], pts[5], rr[4] * 1.15)
        # the helmet's cheek plates, a bronze edge
        hexa(b, [V(s * 11.4, 52.0, -5.0), V(s * 14.6, 53.6, -3.0), V(s * 14.6, 53.6, 10), V(s * 11.4, 52, 10)], [V(s * 11.8, 73.0, -8.0), V(s * 15.2, 73.0, -6.4), V(s * 15.2, 73.0, 12), V(s * 11.8, 73.0, 12)], AshD, 172 + s, course=2.9, block=4, bottom=True)
        hexa(b, [V(s * 10.6, 51.4, -5.6), V(s * 11.8, 52.0, -5.8), V(s * 11.8, 52, -4), V(s * 10.6, 51.4, -4)], [V(s * 11.0, 72.6, -8.9), V(s * 12.4, 72.6, -8.9), V(s * 12.4, 72.6, -6), V(s * 11.0, 72.6, -6)], Bronze, 176, course=30, block=9)
    plain(b, (-3.2, 3.2, -10.6, -5, 51.6), (-2.6, 2.6, -11.2, -5, 53.6), Ash, bottom=True)

HEAD, HEAD_AT = 1.17, V(0, 50, 6)                  # his head, beard and crown are this much larger, about this point
def headed(f):
    def g(b):
        b.stack.append(b.xf @ Matrix.Translation(HEAD_AT) @ Matrix.Diagonal((HEAD, HEAD, HEAD, 1)) @ Matrix.Translation(-HEAD_AT)); f(b); b.stack.pop()
    return g

def ring_band_at(b, p, q, r):
    """The bronze end of a strand."""
    b.limb([p.lerp(q, 0.1), p.lerp(q, 0.75), q + (q - p) * 0.35], [r, r * 0.75, 0.05], Bronze, 6, 7, capA=BronzeD, twist=0.0)

def king_beard(b):
    """The beard: long locks down over his chest and between his knees, shorter ones over them, a plait with three bronze rings
    down the middle to a clasp over the gate, two plaits at the sides."""
    for i in range(-5, 6):
        a = abs(i); lock(b, i * 2.25, 55 + 1.2 * max(0, a - 2), -7.8 + 0.45 * a, i * 1.5, 27.6 + 2.6 * a, -13.0 + 0.7 * a, 1.6, 1.25, 1.7, Ash if i % 2 else AshD, 180 + i)
    for i in range(-4, 5):
        if i == 0: continue
        a = abs(i); lock(b, i * 2.5, 54, -9.4 + 0.45 * a, i * 2.05, 40.0 + 1.6 * a, -12.6 + 0.6 * a, 1.5, 1.2, 1.6, AshL if i % 2 else Ash, 200 + i)
    plait(b, 0, 52.6, -11.6, 0, 27.6, -15.0, 2.5, 220)
    for y, z in ((45.4, -12.9), (36.6, -14.0), (28.4, -15.0)): ring_band(b, 0, y, z, 2.5, 1.5, 221)
    lock(b, 0, 28.0, -14.4, 0, 25.4, -14.0, 1.9, 1.3, 1.4, AshL, 224); gem(b, (0, 45.4, -15.7), 1.0, 1.0, 0.6, Coal); gem(b, (0, 36.6, -16.8), 1.0, 1.0, 0.6, Coal)
    for s in SIDES:
        plait(b, s * 11.4, 55, -7.6, s * 10.0, 33.4, -10.4, 1.7, 226 + s, 2.2); ring_band(b, s * 10.1, 34.0, -10.4, 1.7, 1.3, 228); lock(b, s * 10.0, 33.6, -10.2, s * 9.8, 31.4, -10.0, 1.3, 0.9, 1.0, AshL, 229)

# ---------------------------------------------------------------- his crown: the citadel
def keep(b, x, z, hw, y0, y1, seed, tiers=2, lit=True, col=None, faces=(0, 1, 3)):
    """A dwarves' tower: square, leaning in, a fin of stone up each corner, tall windows, a ledge and battlements at every tier, a
    stepped roof."""
    col = col or Rock; hgt = y1 - y0; y = y0; w = hw
    for t in range(tiers):
        h = hgt * ((1.0,), (0.62, 0.38), (0.5, 0.3, 0.2))[tiers - 1][t]; w1 = w * 0.92
        frus(b, (x - w, x + w, z - w, z + w, y), (x - w1, x + w1, z - w1, z + w1, y + h), col, seed + t * 11, course=2.2, block=max(1.8, w * 0.7))
        for sx in SIDES:
            for sz in SIDES:
                f = w * 0.2; plain(b, tuple(sorted((x + sx * (w - f), x + sx * (w + 0.5 * f)))) + tuple(sorted((z + sz * (w - f), z + sz * (w + 0.5 * f)))) + (y,), tuple(sorted((x + sx * (w1 - f), x + sx * (w1 + 0.4 * f)))) + tuple(sorted((z + sz * (w1 - f), z + sz * (w1 + 0.4 * f)))) + (y + h * 0.94,), RockL)
        rows = max(1, int((h - 2.4) / 5.0)); wh = min(3.6, (h - 2.2) / rows * 0.66)
        for f in faces:
            with b.push((x, 0, z), yaw=f * 90):
                for r in range(rows):
                    yy = y + 1.4 + (h - 2.4) * (r + 0.5) / rows; k = w + (w1 - w) * (yy - y) / h
                    for wx in ((0,) if k < 4.4 else (-0.4 * k, 0.4 * k)): slit(b, wx, yy, -k, min(1.1, 0.22 * w), wh)
        y += h; o = 0.7 if w < 5 else 1.0
        plain(b, (x - w1 - 0.1, x + w1 + 0.1, z - w1 - 0.1, z + w1 + 0.1, y - 1.0), (x - w1 - o, x + w1 + o, z - w1 - o, z + w1 + o, y), RockD, bottom=True); plain(b, (x - w1 - o, x + w1 + o, z - w1 - o, z + w1 + o, y), (x - w1 - o, x + w1 + o, z - w1 - o, z + w1 + o, y + 0.7), RockL)
        y += 0.7; e = w1 + o - 0.45
        for i, (ax, az, cx, cz) in enumerate(((-e, -e, e, -e), (e, -e, e, e), (e, e, -e, e), (-e, e, -e, -e))): merlons(b, x + ax, z + az, x + cx, z + cz, y, seed + 40 + i + t * 5, 1.0 if w < 5 else 1.3, 1.3 if w < 5 else 1.7, 0.7)
        w = w1 * 0.74
    return y, w

def king_crown(b):
    """The helmet's rim with its runes, a crest over the brow, the dome with bronze ribs, and on it the citadel: a curtain with
    battlements, a keep in the middle with the beacon, four towers about it."""
    frus(b, (-14.6, 14.6, -8.8, 22, 72.6), (-15.0, 15.0, -9.4, 22, 77.4), Bronze, 240, course=5, block=3.6)
    plain(b, (-15.2, 15.2, -9.8, 22, 72.2), (-15.2, 15.2, -9.8, 22, 73.2), BronzeL, bottom=True); plain(b, (-15.6, 15.6, -10.0, 22, 76.8), (-15.6, 15.6, -10.0, 22, 77.8), BronzeL, bottom=True)
    for i in range(-4, 5):
        if abs(i) > 0: rune(b, (i * 3.0 + (0.6 if i > 0 else -0.6), 75.0, -9.55), 1.15, ('rock', 'peak', 'ridge', 'hollow', None, 'rime', 'pine', 'hearth', 'path')[i + 4])
    # the crest: a shield of bronze with the ember on it
    hexa(b, [V(-2.4, 70.6, -11.4), V(2.4, 70.6, -11.4), V(2.4, 70.6, -8), V(-2.4, 70.6, -8)], [V(-3.4, 80.4, -12.0), V(3.4, 80.4, -12.0), V(3.4, 80.4, -8), V(-3.4, 80.4, -8)], BronzeD, 244, course=30, block=30, bottom=True)
    b.tri(V(-3.4, 80.4, -12.0), V(3.4, 80.4, -12.0), V(0, 84.4, -11.6), BronzeD); b.tri(V(-3.4, 80.4, -8), V(3.4, 80.4, -8), V(0, 84.4, -11.6), BronzeD); b.tri(V(-3.4, 80.4, -12), V(-3.4, 80.4, -8), V(0, 84.4, -11.6), BronzeD); b.tri(V(3.4, 80.4, -12), V(3.4, 80.4, -8), V(0, 84.4, -11.6), BronzeD)
    for dx, h, w in ((0, 6.6, 1.5), (-1.7, 4.0, 0.9), (1.7, 4.0, 0.9)):
        f, l, r, t, m = V(dx * 0.6, 73.4, -12.0), V(dx - w, 75.4, -11.9), V(dx + w, 75.4, -11.9), V(dx * 1.2, 73.4 + h, -12.1), V(dx, 75.4, -13.0)
        for p, q in ((f, l), (l, t), (t, r), (r, f)): b.tri(p, q, m, Gold)
    # the dome
    frus(b, (-14.8, 14.8, -8.6, 23, 77.6), (-13.0, 13.0, -6.2, 23, 84.0), AshD, 250, course=2.2, block=3.4)
    for x in (-9.5, -5.2, 5.2, 9.5): hexa(b, [V(x - 0.7, 77.6, -9.3), V(x + 0.7, 77.6, -9.3), V(x + 0.7, 77.6, -8), V(x - 0.7, 77.6, -8)], [V(x * 0.9 - 0.6, 84, -6.9), V(x * 0.9 + 0.6, 84, -6.9), V(x * 0.9 + 0.6, 84, -5.5), V(x * 0.9 - 0.6, 84, -5.5)], Bronze, 254, course=20, block=9)
    # the citadel's curtain
    corbels(b, -15.6, 15.6, 85.6, -6.6, 256, 1.1, 1.8, 1.7)
    for s in SIDES:
        with b.push((0, 0, 0), yaw=-s * 90): corbels(b, -23 if s < 0 else -8, 8 if s < 0 else 23, 85.6, -13.4, 257, 1.1, 1.8, 1.7)
    plain(b, (-13.2, 13.2, -6.4, 23, 83.6), (-13.2, 13.2, -6.4, 23, 85.6), RockD)
    frus(b, (-15.8, 15.8, -8.6, 25, 85.6), (-15.6, 15.6, -8.4, 25, 90.2), Rock, 260, course=2.3, block=3.2, bottom=True)
    for i in range(-4, 5):
        if i % 2 == 0: slit(b, i * 3.0, 87.7, -8.5, 0.8, 1.9)
    e = 15.0; merlons(b, -e, -7.9, e, -7.9, 90.2, 262, 1.5, 2.0, 1.0); merlons(b, e, -7.9, e, 24, 90.2, 263, 1.5, 2.0, 1.0); merlons(b, -e, 24, -e, -7.9, 90.2, 264, 1.5, 2.0, 1.0)
    top, w = keep(b, 0, 9.5, 7.2, 90.0, 121.0, 270, 3)
    for s in SIDES: keep(b, s * 11.6, -2.6, 3.9, 86.0, 104.5 if s > 0 else 107.5, 280 + s * 3, 2); keep(b, s * 11.4, 17, 4.3, 88.0, 112.0 if s < 0 else 109.0, 290 + s * 3, 2)
    b.turned((0, 0, 9.5), [(2.4, top - 0.2), (2.0, top + 1.0), (3.2, top + 2.2), (4.6, top + 3.8), (4.8, top + 4.8), (4.2, top + 4.8), (0, top + 4.2)], Bronze, 10, 300, lambda i: (RockL, RockL, BronzeD, Bronze, BronzeL, Coal, Coal)[i])
    flame(b, 0, top + 4.0, 9.5, 7.6, 5)

# ---------------------------------------------------------------- the throne
COURT_HALF, COURT_DEEP = 20.0, 27.0
def arch_front(b):
    """The wall behind his boots and the gate's arch in it, stepping in to the gate."""
    k = GateK
    with b.push(): b.stack[-1] = b.stack[-1] @ Matrix.Diagonal((k, k, k, 1)); arch_wall(b, R0, Spring, 7.0, 18.2, 0, RockD); arches(b); door(b)
    for i in range(6):                                                             # (dust-dark stone up to the hem of his robe)
        x = (i - 2.5) * 3.1; gem(b, (x, 23.4 if abs(i - 2.5) > 1 else 24, 0), 0.8, 0.8, 0.4, Bronze)

def arches(b):
    arch_strip(b, R0, 0, R0, 0.85, Spring, lambda k: AshD); arch_strip(b, R0, 0.85, R1, 0.85, Spring, lambda k: AshL if k % 2 else Ash)
    arch_strip(b, R1, 0.85, R1, 1.7, Spring, lambda k: AshD); arch_strip(b, R1, 1.7, R2, 1.7, Spring, lambda k: Bronze if k % 2 else BronzeD); arch_strip(b, R2, 1.7, R2, DoorZ + 0.1, Spring, lambda k: Deep)

def throne_back(b):
    """The back of the throne: a wall of windows between two pillars, stepping up to the middle."""
    for s in SIDES:
        for k, (a, c, top) in enumerate(((13, 24.0, 80.0), (24.0, 37.5, 72.0))):
            frus(b, (a, c, 15.0, 30, 0 if k else 24), (a, c, 18.0, 30, top), Rock, 310 + k * 5 + s, s, course=3.0, block=4.5)
            x0, x1 = sorted((s * a, s * c)); z = 17.6
            plain(b, (x0, x1, z - 0.8, 30, top - 2.0), (x0, x1, z - 1.6, 30, top), RockD, bottom=True); plain(b, (x0, x1, z - 1.8, 30, top), (x0, x1, z - 1.8, 30, top + 1.0), RockL, bottom=True); merlons(b, x0, z - 1.3, x1, z - 1.3, top + 1.0, 320 + k, 1.6, 2.2, 1.0)
            for x in ([18.8, 22] if k == 0 else [26.6, 30.4, 34.2]):
                for y in ((63.5, 71.5) if k == 0 else (58.0, 65.6)): slit(b, s * x, y, 15.0 + 3 * y / top - 0.1, 1.3, 4.6)
            for x in ([24.0] if k == 0 else [28.5, 32.3]): hexa(b, [V(s * x - 0.7, 0, 14.0), V(s * x + 0.7, 0, 14.0), V(s * x + 0.7, 0, 18), V(s * x - 0.7, 0, 18)], [V(s * x - 0.6, top - 2, 16.2), V(s * x + 0.6, top - 2, 16.2), V(s * x + 0.6, top - 2, 19), V(s * x - 0.6, top - 2, 19)], RockL, 330, course=3.0, block=9)
        pillar(b, s * 44.0, 18.0, 340 + s, 98.0 if s < 0 else 90.0)

def pillar(b, x, z, seed, top):
    """A pillar of the throne's back: a tower in three tiers, ribs up its faces, rows of windows, a crown of fins with a light in it."""
    y = -6.0; w = 8.2
    for t, h in enumerate((0.5, 0.29, 0.21)):
        hh = (top + 6.0) * h; w1 = w * 0.93
        frus(b, (x - w, x + w, z - w, z + w, y), (x - w1, x + w1, z - w1, z + w1, y + hh), Rock, seed + t * 7, course=2.9, block=3.8)
        for f in range(4):
            with b.push((x, 0, z), yaw=f * 90):
                for rx in (-0.86, -0.34, 0.34, 0.86): hexa(b, [V(rx * w - 0.8, y, -w - 0.9), V(rx * w + 0.8, y, -w - 0.9), V(rx * w + 0.8, y, -w + 0.5), V(rx * w - 0.8, y, -w + 0.5)], [V(rx * w1 - 0.65, y + hh - 1.8, -w1 - 0.6), V(rx * w1 + 0.65, y + hh - 1.8, -w1 - 0.6), V(rx * w1 + 0.65, y + hh - 1.0, -w1 + 0.5), V(rx * w1 - 0.65, y + hh - 1.0, -w1 + 0.5)], RockL, seed + 30 + f, course=2.9, block=9)
                if f == 2: continue
                n = max(1, int((hh - 6) / 7.5))
                for r in range(n):
                    yy = y + hh - 5.4 - r * 7.5
                    if yy < 8: continue
                    k = w + (w1 - w) * (yy - y) / hh; slit(b, 0, yy, -k, 1.35, 4.4)
        y += hh; plain(b, (x - w1, x + w1, z - w1, z + w1, y - 1.6), (x - w1 - 1.4, x + w1 + 1.4, z - w1 - 1.4, z + w1 + 1.4, y), RockD, bottom=True); plain(b, (x - w1 - 1.4, x + w1 + 1.4, z - w1 - 1.4, z + w1 + 1.4, y), (x - w1 - 1.4, x + w1 + 1.4, z - w1 - 1.4, z + w1 + 1.4, y + 1.0), RockL)
        y += 1.0; w = w1 * 0.84
    for sx in SIDES:
        for sz in SIDES: hexa(b, [V(x + sx * w * 0.5, y, z + sz * w * 0.5), V(x + sx * w * 1.1, y, z + sz * w * 0.5), V(x + sx * w * 1.1, y, z + sz * w * 1.1), V(x + sx * w * 0.5, y, z + sz * w * 1.1)], [V(x + sx * w * 0.42, y + 8, z + sz * w * 0.42), V(x + sx * w * 0.6, y + 8, z + sz * w * 0.42), V(x + sx * w * 0.6, y + 8, z + sz * w * 0.6), V(x + sx * w * 0.42, y + 8, z + sz * w * 0.6)], RockL, seed + 60, course=2.4, block=9)
    b.turned((x, 0, z), [(1.8, y), (2.4, y + 1.6), (2.4, y + 4.6), (0.0, y + 8.2)], Lit, 6, seed)
    b.turned((x, 0, z), [(3.4, y + 5.8), (0.0, y + 11.0)], Bronze, 8, seed + 1)

def throne_arm(b, s, foot, at):
    """An arm of the throne: a rampart along the court with the great bastion at its end, a forge's mouth in the bastion's
    front, molten metal running out of its lip."""
    frus(b, (20.5, 37.0, -24, 14, foot), (20.5, 34.6, -24, 14, 22.6), Rock, 360 + s, s, course=2.8, block=4.2)
    plain(b, (20.0, 35.2, -24, 14, 21.6), (19.6, 35.8, -24, 14, 23.4), RockD, s, bottom=True); plain(b, (19.4, 36.0, -24, 14, 23.4), (19.4, 36.0, -24, 14, 24.6), RockL, s)
    # the inner face, over the court: buttresses, tall windows between them, a band of chevrons
    with b.push((s * 20.5, 0, 0), yaw=s * 90):                                      # (looks towards the court; x runs along it)
        for i in range(5):
            x = s * (-1.6 + i * 5.2) if True else 0
            hexa(b, [V(x - 0.9, 0, -1.5), V(x + 0.9, 0, -1.5), V(x + 0.9, 0, 0.3), V(x - 0.9, 0, 0.3)], [V(x - 0.7, 20.4, -0.8), V(x + 0.7, 20.4, -0.8), V(x + 0.7, 21.6, 0.3), V(x - 0.7, 21.6, 0.3)], RockL, 366 + i, course=2.8, block=9)
            if i < 4: slit(b, x + s * 2.6, 13.4, -0.02, 1.2, 6.2); gem(b, (x + s * 2.6, 6.0, 0), 1.2, 1.6, 0.5, Bronze); slit(b, x + s * 2.6, 2.6, -0.02, 0.0, 0.0) if False else None
    # the bastion
    frus(b, (17.8, 39.6, -39.4, -21.6, foot), (18.8, 37.2, -37.2, -21.6, 20.0), Rock, 372 + s, s, course=2.8, block=4.2)
    for x in (18.6, 38.0): hexa(b, [V(s * (x - 1.5), foot, -40.6), V(s * (x + 1.5), foot, -40.6), V(s * (x + 1.5), foot, -36), V(s * (x - 1.5), foot, -36)], [V(s * (x - 1.2), 20, -38.2), V(s * (x + 1.2), 20, -38.2), V(s * (x + 1.2), 20, -35), V(s * (x - 1.2), 20, -35)], RockL, 380, course=2.8, block=9)
    x0, x1 = sorted((s * 17.4, s * 38.6)); corbels(b, x0, x1, 21.8, -37.4, 384, 1.1, 1.8, 1.5)
    for i, yaw in enumerate((90, -90)):
        with b.push((s * 18.8 if yaw * s > 0 else s * 37.4, 0, 0), yaw=yaw): corbels(b, *((22, 38) if yaw < 0 else (-38, -22))[::1], 21.8, 0, 386 + i, 1.1, 1.8, 1.3)
    plain(b, (17.0, 39.0, -39.0, -21.0, 21.8), (17.0, 39.0, -39.0, -21.0, 23.2), RockL, s, bottom=True); plain(b, (17.6, 38.4, -38.4, -21.6, 23.2), (17.6, 38.4, -38.4, -21.6, 25.6), Rock, s)
    for a, c in (((17.8, -38.2), (38.2, -38.2)), ((38.0, -38.2), (38.0, -22)), ((18.0, -38.2), (18.0, -22))): merlons(b, s * a[0], a[1], s * c[0], c[1], 25.6, 390 + s, 1.5, 1.9, 0.9)
    # its front: two rows of windows, a rune, the forge's mouth
    xm = s * 28.4; F = lambda y: -39.4 + 2.2 * (y - foot) / (20 - foot)
    for dx in (-6.4, 6.4): slit(b, xm + dx, 14.6, F(14.6), 1.3, 4.8); slit(b, xm + dx, 5.4, F(5.4), 1.3, 4.8)
    b.cyl((xm, 13.6, F(13.6) + 0.4), (xm, 13.6, F(13.6) - 0.7), 3.7, 3.4, BronzeD, 8); b.cyl((xm, 13.6, F(13.6) - 0.6), (xm, 13.6, F(13.6) - 0.9), 2.9, 2.9, Bronze, 8); rune(b, (xm, 13.6, F(13.6) - 1.0), 2.0, 'rock' if s < 0 else 'peak')
    z = F(0) - 0.05; mouth = [(-3.2, -4.6), (-3.2, 0.6), (-1.7, 3.0), (1.7, 3.0), (3.2, 0.6), (3.2, -4.6)]; big = [(-4.6, -5.6), (-4.6, 1.2), (-2.4, 4.6), (2.4, 4.6), (4.6, 1.2), (4.6, -5.6)]
    for i in range(5):
        a, c, d, e = mouth[i], mouth[i + 1], big[i + 1], big[i]; b.quad(V(xm + a[0], a[1], z - 1.5), V(xm + c[0], c[1], z - 1.5), V(xm + d[0], d[1], z - 1.5), V(xm + e[0], e[1], z - 1.5), BronzeL if i % 2 else Bronze)
        b.quad(V(xm + d[0], d[1], z - 1.5), V(xm + e[0], e[1], z - 1.5), V(xm + e[0], e[1], z + 1), V(xm + d[0], d[1], z + 1), BronzeD); b.quad(V(xm + a[0], a[1], z - 1.5), V(xm + c[0], c[1], z - 1.5), V(xm + c[0], c[1], z), V(xm + a[0], a[1], z), Deep)
        b.tri(V(xm, 0, z - 0.3), V(xm + a[0], a[1], z - 0.3), V(xm + c[0], c[1], z - 0.3), Coal)
    for dx in (-1.6, 0, 1.6): b.box((xm + dx, 0, z - 0.8), (0.36, 6.4, 0.36), Iron)
    plain(b, (xm - 3.6, xm + 3.6, z - 3.4, z + 1, -7.4), (xm - 4.4, xm + 4.4, z - 4.4, z + 1, -4.6), AshL, bottom=True)
    # the metal: over the lip and down into its basin, dug out before the bastion (where the mountain lets it: HoldPlan.Pours)
    top = max(at(s * BASIN[0] + math.cos(k / 16 * math.tau) * BASIN[2], BASIN[1] + math.sin(k / 16 * math.tau) * BASIN[2]) for k in range(16))
    if top > -9.5: return
    lv = top + 1.35; r = BASIN[2]
    P = [(z - 0.35, -4.35, 2.5), (z - 4.0, -4.45, 2.45), (z - 5.2, -5.5, 2.3), (z - 5.5, -7.0, 2.15), (z - 5.85, lv - 0.3, 2.5)]
    for (z0, y0, w0), (z1, y1, w1) in zip(P, P[1:]):
        a = V(xm, y0, z0); c = V(xm, y1, z1); q = V(0, 0, -0.55) if y1 < -5 else V(0, 0.55, 0)
        for sg in SIDES: b.quad(a + V(sg * w0, 0, 0), a + q, c + q, c + V(sg * w1, 0, 0), Coal if sg > 0 else Fire)
    b.turned((s * BASIN[0], 0, BASIN[1]), [(r + 2.4, top - 8), (r + 1.1, top + 1.7), (r, top + 1.8), (r - 0.2, lv), (0, lv + 0.05)], RockD, 12, 396, lambda i: (RockD, RockD, RockL, Coal, Fire)[i], wobble=0.05)
BASIN = (28.4, -47.2, 5.0)                           # its middle, how wide

# ---------------------------------------------------------------- the court, the causeway
def court(b):
    """Flagstones between the arms of the throne, a great rune-ring laid in them, its outer wall over the gorge, bowls."""
    for j in range(12):
        z = -1.6 - j * 2.4; n = 15 if j % 2 else 16
        for i in range(n):
            x = (i - (n - 1) / 2) * 2.56; k = j * 20 + i
            if abs(x) > 8.4 and z > -14.6: continue                                 # (under his boots)
            c = SnowS if H(7, k) < 0.08 else shade(mix(Ash, AshL, H(8, k) * 0.5), (H(9, k) - 0.5) * 0.14); r = math.hypot(x, z + 19.5)
            if 5.2 < r < 7.6: c = mix(BronzeD, Ash, 0.45)
            b.box((x, 0.0, z), (2.44, 0.12, 2.28), c)
    b.box((0, 0, 1.6), (17.0, 0.12, 4.4), Ash)
    for i in range(8):
        a = math.tau * (i + 0.5) / 8
        with b.push((math.cos(a) * 6.4, 0.075, -19.5 + math.sin(a) * 6.4), yaw=-math.degrees(a) - 90):
            for st in RUNES[('hearth', 'rock', 'peak', 'ridge', 'hollow', 'rime', 'path', 'root')[i]]:
                for p, q in zip(st, st[1:]): b.beam(V(-p[0], 0, 2 - p[1]) * 0.47, V(-q[0], 0, 2 - q[1]) * 0.47, 0.17, 0.05, Lit)
    for s in SIDES:
        bowl(b, s * 14.6, 0, -23.6, 2.1, 400 + s)
        plain(b, tuple(sorted((s * 7.6, s * 18.6))) + (-30.6, -29.2, -0.5), tuple(sorted((s * 7.6, s * 18.6))) + (-30.5, -29.3, 1.0), Rock, top=RockL)

def causeway(b, way, at, foot):
    """The causeway: a deck of slabs, parapets, walls with blind arches down into the gorge, piers under the wardens."""
    z0, z1, n = -29.4, -78.0, 27
    for i in range(n):
        za, zb = z0 + (z1 - z0) * i / n, z0 + (z1 - z0) * (i + 1) / n; ya, yb = way(za), way(zb)
        m = 6 if i % 2 else 5
        for j in range(m):
            x0, x1 = -7.4 + 14.8 * j / m, -7.4 + 14.8 * (j + 1) / m; c = SnowS if H(410, i * 8 + j) < 0.07 else shade(mix(Ash, AshL, H(411, i * 8 + j) * 0.5), (H(412, i * 8 + j) - 0.5) * 0.14)
            b.quad(V(x0 + 0.05, ya + 0.1, za - 0.06), V(x1 - 0.05, ya + 0.1, za - 0.06), V(x1 - 0.05, yb + 0.16, zb), V(x0 + 0.05, yb + 0.16, zb), c); b.quad(V(x0 + 0.05, yb + 0.16, zb), V(x1 - 0.05, yb + 0.16, zb), V(x1 - 0.05, yb - 0.1, zb), V(x0 + 0.05, yb - 0.1, zb), dark(c, 0.15))
    for s in SIDES:
        for i in range(4):
            za, zb = z0 + (z1 - z0) * i / 4, z0 + (z1 - z0) * (i + 1) / 4; ya, yb = way(za), way(zb); fa, fb = min(foot(s * 10, za), ya - 1.5), min(foot(s * 10, zb), yb - 1.5)
            wall(b, V(s * (8.6 + 0.07 * (ya - fa)), fa, za), V(s * (8.6 + 0.07 * (yb - fb)), fb, zb), V(s * 8.6, yb + 0.1, zb), V(s * 8.6, ya + 0.1, za), Rock, 420 + i + s, 2.2, 3.4)
            for (xa, xb, h) in ((7.4, 8.9, 1.25),):
                hexa(b, [V(s * xa, ya - 0.3, za), V(s * xb, ya - 0.3, za), V(s * xb, yb - 0.3, zb), V(s * xa, yb - 0.3, zb)], [V(s * xa, ya + h, za), V(s * xb, ya + h, za), V(s * xb, yb + h, zb), V(s * xa, yb + h, zb)], Rock, 430 + i, course=9, block=2.6, top=RockL)
    for i, z in enumerate(WARDENS):
        for s in SIDES:
            y = way(z); f = min(foot(s * 11.5, z - 2.6), foot(s * 11.5, z + 2.6), y - 2) - 1.0
            frus(b, (7.6, 14.6, z - 3.4, z + 3.4, f), (7.9, 13.4, z - 2.7, z + 2.7, y + 0.9), Rock, 440 + i, s, course=2.2, block=2.8)
            plain(b, (7.5, 13.8, z - 3.1, z + 3.1, y + 0.9), (7.5, 13.8, z - 3.1, z + 3.1, y + 1.7), RockL, s, bottom=True)
            with b.push((s * 10.9, y + 1.7, z), yaw=s * 34): warden(b, 450 + i * 2 + s)

WARDENS = (-40.0, -55.0, -70.0)
def warden(b, seed):
    """A stone dwarf on guard, eleven metres tall: a square helmet with a crest, a beard in locks to his belt, both hands on the
    head of an axe grounded before him."""
    for s in SIDES:
        plain(b, (0.35, 2.3, -2.2, 1.0, 0), (0.5, 2.1, -1.5, 1.0, 1.5), AshD, s); frus(b, (0.4, 2.2, -1.3, 1.1, 1.4), (0.3, 2.3, -1.4, 1.2, 3.0), Ash, seed + s, s, course=1.6, block=3)
        frus(b, (1.7, 4.1, -1.8, 1.6, 6.0), (1.7, 3.4, -1.0, 1.3, 8.0), AshL, seed + 2 + s, s, course=1.1, block=2); plain(b, (1.6, 4.2, -1.95, 1.7, 5.8), (1.6, 4.2, -1.95, 1.7, 6.2), Bronze, s, bottom=True)
        b.limb([V(s * 3.1, 6.2, -0.3), V(s * 3.0, 4.6, -1.0), V(s * 0.5, 5.3, -2.7)], [0.95, 0.85, 0.7], Ash, 6, seed + 4 + s, twist=0)
        plain(b, (0.05, 1.0, -3.5, -2.3, 4.7), (0.05, 0.9, -3.4, -2.3, 5.9), AshL, s, bottom=True)
        # brow, eye, cheek plate
        hexa(b, [V(0, 8.55, -2.0), V(s * 1.6, 8.8, -1.8), V(s * 1.6, 8.8, -1), V(0, 8.55, -1)], [V(0, 9.05, -2.0), V(s * 1.7, 9.35, -1.8), V(s * 1.7, 9.35, -1), V(0, 9.05, -1)], AshL, seed, course=9, block=9, bottom=True)
        b.quad(V(s * 0.4, 8.15, -1.63), V(s * 1.3, 8.3, -1.6), V(s * 1.3, 8.85, -1.6), V(s * 0.4, 8.65, -1.63), Deep); plain(b, (1.3, 1.85, -1.5, 1.0, 7.0), (1.35, 1.9, -1.8, 1.0, 9.5), AshD, s, bottom=True)
        b.limb([V(s * 0.1, 7.55, -2.1), V(s * 1.0, 7.2, -2.3), V(s * 1.9, 6.7, -2.0), V(s * 2.3, 7.0, -1.8)], [0.42, 0.46, 0.3, 0.05], AshL, 5, seed + 9, twist=0)
    frus(b, (-2.4, 2.4, -1.6, 1.5, 2.8), (-2.0, 2.0, -1.3, 1.5, 4.4), AshD, seed + 10, course=1.6, block=1.6); plain(b, (-2.2, 2.2, -1.55, 1.6, 4.3), (-2.2, 2.2, -1.55, 1.6, 5.0), Bronze, top=BronzeL)
    frus(b, (-2.0, 2.0, -1.2, 1.5, 4.9), (-2.7, 2.7, -1.4, 1.6, 7.4), Ash, seed + 12, course=1.3, block=1.8)
    frus(b, (-1.35, 1.35, -1.5, 1.2, 7.0), (-1.45, 1.45, -1.6, 1.2, 9.2), Ash, seed + 14, course=3, block=3); plain(b, (-0.42, 0.42, -2.5, -1.4, 7.55), (-0.22, 0.22, -1.9, -1.4, 8.8), AshL, bottom=True)
    for i in range(-2, 3): lock(b, i * 0.52, 7.4, -1.7 + 0.1 * abs(i), i * 0.34, 4.5 + 0.5 * abs(i), -2.3 + 0.12 * abs(i), 0.36, 0.26, 0.4, AshL if i % 2 else Ash, seed + 20 + i)
    frus(b, (-1.95, 1.95, -2.0, 1.5, 9.2), (-1.9, 1.9, -2.0, 1.5, 9.9), Bronze, seed + 15, course=3, block=9, bottom=True); frus(b, (-1.8, 1.8, -1.85, 1.4, 9.9), (-0.9, 0.9, -0.9, 0.8, 11.4), Ash, seed + 16, course=1.4, block=2); plain(b, (-0.2, 0.2, -2.1, 1.6, 9.6), (-0.2, 0.2, -1.1, 1.1, 12.0), BronzeL)
    # the axe, its head on the ground
    b.cyl((0, 0.3, -2.95), (0, 6.2, -2.95), 0.26, 0.24, AshD, 6); b.turned((0, 0, -2.95), [(0.26, 6.0), (0.55, 6.3), (0.0, 7.0)], Bronze, 6, seed)
    for s in SIDES:
        q = [V(0, 0.5, -2.95), V(0, 2.5, -2.95), V(s * 1.7, 3.1, -2.95), V(s * 2.2, 1.6, -2.95), V(s * 1.7, 0.1, -2.95)]
        for dz in (-0.22, 0.22):
            for i in (1, 2, 3): b.tri(q[0] + V(0, 0, dz), q[i] + V(0, 0, dz * (1 if i == 1 else 0.3)), q[i + 1] + V(0, 0, dz * 0.3), AshL if i != 2 else light(AshL, 0.12))

# ---------------------------------------------------------------- the wings
WARDS = ((42.0, 66.0, -2.0, 24.0, 15.0, 1), (42.0, 66.0, -4.0, 24.0, 21.0, -1))       # across (mirrored by the last), in, the level
def rampart(b, x0, z0, x1, z1, foot, y, seed):
    """A stretch of a terrace's wall: battered blocks, buttresses, corbels under battlements, slits."""
    L = math.hypot(x1 - x0, z1 - z0); h = y - foot; bat = min(2.2, h * 0.07)
    with b.push((x0, 0, z0), yaw=math.degrees(math.atan2(-(z1 - z0), x1 - x0))):
        hexa(b, [V(0, foot, -bat), V(L, foot, -bat), V(L, foot, 4.5), V(0, foot, 4.5)], [V(0, y, 0), V(L, y, 0), V(L, y, 4.5), V(0, y, 4.5)], Rock, seed, course=2.6, block=3.8)
        n = max(1, round(L / 7.5))
        for i in range(n + 1):
            x = L * i / n; hexa(b, [V(x - 1.2, foot, -bat - 1.3), V(x + 1.2, foot, -bat - 1.3), V(x + 1.2, foot, 0.5), V(x - 1.2, foot, 0.5)], [V(x - 0.9, y - 1.4, -0.9), V(x + 0.9, y - 1.4, -0.9), V(x + 0.9, y, 0.5), V(x - 0.9, y, 0.5)], RockL, seed + 7 + i, course=2.6, block=9)
        corbels(b, 0, L, y, 0, seed + 20, 0.9, 1.5, 1.2); plain(b, (0, L, -1.3, 4.5, y), (0, L, -1.3, 4.5, y + 0.9), RockL, bottom=True); merlons(b, 0, -0.8, L, -0.8, y + 0.9, seed + 21, 1.4, 1.8, 0.8)
        for i in range(n):
            x = L * (i + 0.5) / n
            for k in range(3):
                yy = y - 5.5 - k * 7.0
                if yy > foot + 6: slit(b, x, yy, -bat * (y - yy) / h, 1.1, 3.8)

def hall(b, x, z, hw, hd, y, wall_h, roof, seed):
    """A hall of the dwarves on a terrace: buttresses, tall windows, a steep roof of stone slabs stepping up to a ridge, gables with
    a rune."""
    frus(b, (x - hw, x + hw, z - hd, z + hd, y), (x - hw + 0.3, x + hw - 0.3, z - hd + 0.3, z + hd - 0.3, y + wall_h), Rock, seed, course=2.2, block=3.2)
    n = max(2, round(hw * 2 / 4.6))
    for i in range(n + 1): xx = x - hw + 2 * hw * i / n; plain(b, (xx - 0.8, xx + 0.8, z - hd - 1.1, z - hd + 0.5, y), (xx - 0.6, xx + 0.6, z - hd - 0.5, z - hd + 0.5, y + wall_h), RockL)
    for i in range(n): slit(b, x - hw + 2 * hw * (i + 0.5) / n, y + wall_h * 0.5, z - hd + 0.1, 1.3, wall_h * 0.6)
    m = 4
    for k in range(m):
        o0 = 1 - k / m; o1 = 1 - (k + 1) / m; y0 = y + wall_h + roof * k / m; c = shade(RockD, 0.05 * (k % 2))
        for sz in SIDES: b.quad(V(x - hw - 0.6, y0 - 0.2, z + sz * (hd * o0 + 0.9)), V(x + hw + 0.6, y0 - 0.2, z + sz * (hd * o0 + 0.9)), V(x + hw + 0.6, y0 + roof / m + 0.3, z + sz * hd * o1), V(x - hw - 0.6, y0 + roof / m + 0.3, z + sz * hd * o1), c); b.quad(V(x - hw - 0.6, y0 - 0.2, z + sz * (hd * o0 + 0.9)), V(x + hw + 0.6, y0 - 0.2, z + sz * (hd * o0 + 0.9)), V(x + hw + 0.6, y0 - 0.2, z + sz * hd * o0), V(x - hw - 0.6, y0 - 0.2, z + sz * hd * o0), Deep)
    for sx in SIDES: b.tri(V(x + sx * (hw + 0.1), y + wall_h, z - hd), V(x + sx * (hw + 0.1), y + wall_h, z + hd), V(x + sx * (hw + 0.1), y + wall_h + roof, z), Rock)

def wings(b, foot):
    for x0, x1, z0, z1, y, s in WARDS:
        f = lambda pts: min(foot(s * q[0], q[1]) for q in pts) - 1.5
        front = f([(x0 + (x1 - x0) * k / 8, z0 - d) for k in range(9) for d in (0.5, 2.5)]); side = f([(x1 + d, z0 + 14 * k / 6) for k in range(7) for d in (0.5, 2.5)])
        a, c = ((x0, z0), (x1, z0)) if s > 0 else ((x1, z0), (x0, z0)); rampart(b, s * a[0], a[1], s * c[0], c[1], front, y, 500 + s)
        if side < y - 3:
            a, c = ((x1, z0), (x1, z0 + 15)) if s > 0 else ((x1, z0 + 15), (x1, z0)); rampart(b, s * a[0], a[1], s * c[0], c[1], side, y, 510 + s)
        plain(b, (x0, x1, z0 + 4, z1, y - 1.2), (x0, x1, z0 + 4, z1, y + 0.05), RockD, s)
        for k in range(36): b.box((s * (x0 + 4 * (k % 6 + 0.5)), y + 0.06, z0 + 4 + (z1 - z0 - 4) / 6 * (k // 6 + 0.5)), (3.88, 0.1, (z1 - z0 - 4) / 6 - 0.12), shade(Ash, (H(690 + s, k) - 0.5) * 0.16))
        keep(b, s * (x1 - 3.5), z0 + 3.5, 6.0, min(front, side), y + (15 if s > 0 else 19), 520 + s, 2, faces=(0, 1, 3))
        hall(b, s * (x0 + 9.8), z0 + 13.5, 7.6, 5.0, y, 9.0, 7.5, 530 + s)


# ---------------------------------------------------------------- the snow (Dwarves/HoldSnow.cs)
def noise2(x, y, seed, cell):
    fx, fy = x / cell, y / cell; ix, iy = math.floor(fx), math.floor(fy); sm = lambda t: t * t * (3 - 2 * t); tx, ty = sm(fx - ix), sm(fy - iy)
    at = lambda i, j: H((i * 7919 + j * 104729) & 0x7FFFFFFF, seed)
    return (at(ix, iy) * (1 - tx) + at(ix + 1, iy) * tx) * (1 - ty) + (at(ix, iy + 1) * (1 - tx) + at(ix + 1, iy + 1) * tx) * ty
def snowed(b, thick, under):
    """Snow on what faces up: the face white, in patches where it leans."""
    glow = set(GLOWS)
    n = len(b.f)
    for fi in range(n):
        f = b.f[fi]; P = [Vector(b.v[i]) for i in f]; nn = (P[1] - P[0]).cross(P[2] - P[0])
        if nn.length < 1e-9: continue
        up = nn.z / nn.length if fi in getattr(b, 'out', ()) else abs(nn.z / nn.length)
        if up < 0.35 or b.c[f[0]] in glow: continue
        c = sum(P, Vector()) / len(P)
        if noise2(c.x, c.y, 77, 5.0) * 0.6 + noise2(c.x + c.z, c.y, 78, 1.7) * 0.4 < 0.75 - up * 0.75 * thick: continue
        for i in f: b.c[i] = mix(b.c[i], SnowC, 0.92)

# ---------------------------------------------------------------- the ground (the game's)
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
        rmp.color_ramp.elements[0].color = (0.33, 0.33, 0.36, 1); rmp.color_ramp.elements[1].color = (0.85, 0.9, 0.95, 1)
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
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.data.energy = 3.4; sun.data.color = (1, 0.92, 0.82); sun.rotation_euler = (math.radians(52), 0, math.radians(-38))
    bg = next(q for q in sc.world.node_tree.nodes if q.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.5, 0.68, 0.95, 1); bg.inputs[1].default_value = 0.75
    if NIGHT: sun.data.energy = 0.25; sun.data.color = (0.6, 0.7, 1); bg.inputs[0].default_value = (0.06, 0.08, 0.2, 1); bg.inputs[1].default_value = 0.5
    total = 0
    at = lambda x, z: G.at(x, z) if G else (0.0 if z > -30 else -18.0)
    foot_y = max(at(k * 0.92, -78) for k in range(-8, 9)); way = lambda z: foot_y * max(0.0, min(1.0, (-z - 29.9) / 48.1))
    low = lambda pts: min(at(*p) for p in pts)
    def put(name, f, snow=1.0):
        nonlocal total
        b = FB(); f(b)
        if SNOW and snow: snowed(b, snow, lambda p: p.y < at(p.x, p.z) - 0.2)
        ob = b.build(name, 0, 0, sc); glowing(ob, 6.0 if NIGHT else 2.0)
        t = sum(len(p.vertices) - 2 for p in ob.data.polygons); total += t; print('%-12s %6d tris' % (name, t)); return ob
    put('legs', king_legs); put('body', king_body); put('arms', king_arms); put('head', headed(king_head)); put('beard', headed(king_beard)); put('crown', headed(king_crown)); put('hammer', king_hammer); put('ember', ember_bowl, 0)
    put('gate', arch_front, 0); put('back', throne_back)
    for s in (-1, 1): put('arm%d' % s, lambda b: throne_arm(b, s, low([(s * x, z) for x in (22, 28, 34, 39) for z in (-41, -36, -30, -20, -10)]) - 1.0, at))
    put('court', court, 0); put('causeway', lambda b: causeway(b, way, at, at), 0.6); put('wings', lambda b: wings(b, at))
    f = FB(); f.capsule((2.2, 0.35, -15), (2.2, 1.1, -15), 0.2, hexc('#4f7fd0'), 10); f.sphere((2.2, 1.5, -15), 0.26, hexc('#f2c9a0'), 8, 12); f.build('figure', 0, 0, sc)
    print('in all', total)
    views = {'way': ((0, 42, 0), (0, way(-100) + 3, -108), 22), 'front': ((0, 44, 0), (0, 30, -190), 34), 'quarter': ((0, 38, 0), (-72, 34, -120), 27), 'side': ((0, 36, 0), (96, 10, -90), 26),
             'court': ((0, 30, 0), (3, 1.9, -29), 16), 'up': ((0, 50, -4), (-6, 1.8, -24), 18), 'face': ((0, 64, 0), (-16, 56, -66), 32), 'gate': ((0, 9, 0), (4, 2.5, -27), 24), 'hammer': ((-27, 44, -26), (-46, 34, -74), 32),
             'causeway': ((0, -4, -44), (26, 8, -92), 28), 'warden': ((10.7, 0, -55), (0, -3, -73), 26), 'crown': ((0, 108, 5), (-50, 112, -64), 32), 'wing': ((54, 18, 0), (50, 6, -66), 30), 'far': ((0, 45, 0), (-60, 30, -330), 45), 'top': ((0, 20, -10), (60, 190, -150), 30)}
    look, eye, lens = views[VIEW]
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; cam.clip_end = 2000; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((look[0], -look[2], look[1])), Vector((eye[0], -eye[2], eye[1]))
    if G and e.z < at(eye[0], eye[2]) + 1.6: e.z = at(eye[0], eye[2]) + 1.6
    co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()
    if ARG:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3
        sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.3
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
        for v in (os.environ.get('HOLD_VIEWS') or VIEW).split(','):
            look, eye, lens = views[v]; cam.lens = lens; a, e = Vector((look[0], -look[2], look[1])), Vector((eye[0], -eye[2], eye[1]))
            if G and e.z < at(eye[0], eye[2]) + 1.6: e.z = at(eye[0], eye[2]) + 1.6
            co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = OUT if v == VIEW else OUT.replace('.png', '_%s.png' % v); bpy.ops.render.render(write_still=True, scene=sc.name)

build()
