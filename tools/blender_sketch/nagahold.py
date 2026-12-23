# Tidecoil, the nagas' fortress under the sea, in its south-east (Scripts/Nagas/NagaMeshes.cs mirrors it part for part;
# where it stands and the island: Scripts/World/WorldLayout.Naga.cs, what stands where: Scripts/Nagas/Model/NagaPlan.cs):
# one stone serpent holds the island. Her seven heads rise out of the cliff with the hood spread behind the great tower,
# whose pearl shines under the middle one; her body lies coiled about the tower's foot, runs down over the walls into the
# reef and comes up again out of the sea as an arch over the avenue, a hump and the tip of a tail. Far down under the water
# the gate stands shut in a second serpent's open jaws, its hood spread over the court; two colossal nagas bar the steps
# with their tridents; stone cobras with glowing pearls in their jaws line the avenue on the reef. Over the court the wards
# step up the island, each walled where the ground falls away (scales, ribs like fangs, slit windows, a serpent's body for
# a railing), tiered towers like lotus buds at their corners, shrines on them. Moss and algae over it all. The serpents are
# statues, not beasts: blocks of the walls' own stone, cracked, horns broken off, their eyes a lit slit.
# (Scripts/Nagas/NagaMeshes.Serpent.cs has the serpents, NagaMoss.cs the moss, Model/GreatSerpent.cs where she lies.)
# Game metres in the castle's frame (x across, to the left hand of whoever stands before the gate; z into the rock; y over
# the sea), the front looks along -Z.
# The ground and the plan are the game's own, written by
#   cd Tests/ModelTest && dotnet run -c Release -- --naga --seed=1207 --ground=FILE --plan=PLAN
# It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/nagahold.py -- out.png VIEW samples width height GROUND PLAN
# VIEW: under the water front, maw, door, guard, avenue, fortress, ward, corner; over it surface, quarter, far, island, keep,
# top, colossus. NAGA_MOSS=0 leaves the moss off.
# or, in a live Blender (the MCP), exec it with VIEW, GROUND and PLAN set: it builds the scene "Naga" and renders nothing.
import sys, os, math, json
ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else None
if ARG: OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4]); GROUND = ARG[5] if len(ARG) > 5 else None; PLAN = ARG[6] if len(ARG) > 6 else None
else: VIEW = globals().get('VIEW', 'quarter'); GROUND = globals().get('GROUND'); PLAN = globals().get('PLAN')
MOSS = os.environ.get('NAGA_MOSS', '1') != '0'; MOSSES = {}
S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ---------------------------------------------------------------- colours (Nagas/NagaMeshes.cs)
Stone, StoneD, StoneL, StoneK = hexc('#6d8184'), hexc('#4d6063'), hexc('#95a7a4'), hexc('#33474a')   # the fortress's stone
Pale, PaleD = hexc('#a7ab9b'), hexc('#868c7d')                              # the paving and the steps
Deep, Wet = hexc('#0f2326'), hexc('#3e5d52')                                # the dark of slits and joints; stone at the foot of things
Verd, VerdD, VerdL = hexc('#3f8a78'), hexc('#2b6556'), hexc('#7dbca3')      # verdigris bronze
Bronze, BronzeD = hexc('#a8904c'), hexc('#6f5f38')                          # tarnished bronze
Scale, ScaleD, ScaleL, ScaleK = hexc('#66787a'), hexc('#526567'), hexc('#7f918e'), hexc('#2c3b3e')   # a serpent's back; the joints
Belly, BellyD = hexc('#a3afa6'), hexc('#8d9b94')                            # the plates under it
Fin, FinD, Web, WebL = hexc('#748683'), hexc('#5a6b6c'), hexc('#44575c'), hexc('#506469')            # fins and spines; the hoods' web
Maw, Tooth = hexc('#364648'), hexc('#a9b2a6')
Lit, Pearl, Fire, FireC = hexc('#9ff5dc'), hexc('#e8fff8'), hexc('#3fe0b0'), hexc('#c8fff0')
Eye, Glim = hexc('#ffc650'), hexc('#8ff0ff')                                # the serpents' eyes; the anemones that glow in the moss
GLOWS = (Lit, Pearl, Fire, FireC, Glim, Eye)

# the moss: lit tops, the body of it, in shade, far down; the algae's film on the stone
MossL, Moss, MossD, MossK, MossDry = hexc('#a3c452'), hexc('#739f40'), hexc('#4d7533'), hexc('#36603a'), hexc('#4f6a2f')   # (MossDry: out of the water)
Weed, Film = hexc('#3f6c4c'), hexc('#56717c')

# ---------------------------------------------------------------- the frame's numbers (World/WorldLayout.Naga.cs)
GROUND_Y, APRON = -34.5, -40.0                    # the court far under the sea, the reef under it
COURT_HALF, COURT_DEEP = 13.0, 14.0
STAIR_HALF, STAIR_SLOPE = 7.5, 0.45
STAIR_FOOT = -COURT_DEEP - 1.5 - (GROUND_Y - APRON) / STAIR_SLOPE
AVENUE_HALF, AVENUE_END = 6.5, -78.0
COBRA_PAIRS, COBRA_APART, COBRA_FIRST, COBRA_H, COBRA_X = 5, 10.5, 4.0, 12.2, 7.3
SKIRT, LOW_WARD, HIGH_WARD = 6.4, -28.0, -6.0      # how deep the wards' walls are; the low wards' level, the high one's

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
    b.turned((x, y, z), [(0.62 * s, 0), (0.55 * s, 0.3 * s), (0.3 * s, 0.5 * s), (0.26 * s, 1.1 * s), (0.45 * s, 1.35 * s)], Stone, 8, seed,
             lambda i: (StoneD, Stone, Stone, StoneL, StoneL)[i])
    b.turned((x, y, z), [(0.4 * s, 1.35 * s), (0.98 * s, 1.72 * s), (1.08 * s, 1.95 * s), (0.9 * s, 1.92 * s), (0.5 * s, 1.75 * s), (0.0, 1.7 * s)], Verd, 10, seed + 1,
             lambda i: (VerdD, Verd, Bronze, VerdL, VerdD, VerdD)[i], ripple=lambda j: 1.0 + 0.07 * (j % 2))
    flame(b, x, y + 1.72 * s, z, 1.25 * s, seed)

def pearl(b, x, y, z, r):
    b.ellipsoid((x, y, z), (r, r, r), Pearl, 6, 10)
def yaw_out(dx, dz):
    """The yaw (degrees) that turns what looks along -Z to look along (dx, dz)."""
    return math.degrees(math.atan2(-dx, -dz))

# ---------------------------------------------------------------- the great serpent: its body
def smooth(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def spline(ctrl, step):
    """A Catmull-Rom curve through control points (position, radius, up), sampled every step(radius) metres or so."""
    P = [(Vector(p), r, Vector(u)) for p, r, u in ctrl]; out = []
    cat = lambda a, b, c, d, t: ((b * 2) + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t * t * t) * 0.5
    for i in range(len(P) - 1):
        a, b, c, d = P[max(0, i - 1)], P[i], P[i + 1], P[min(len(P) - 1, i + 2)]
        n = max(1, round((c[0] - b[0]).length / step((b[1] + c[1]) / 2)))
        for k in range(n):
            t = k / n; out.append((cat(a[0], b[0], c[0], d[0], t), b[1] + (c[1] - b[1]) * t, b[2].lerp(c[2], t)))
    out.append(P[-1]); return out

def body(b, sec, seed, sides=10, fins=0.7, belly=True):
    """A serpent's body along sections (position, radius, up: where its back is), from the tail to the head: a plate to a
    section, each a little wider at its tail end than the next one's head end, so they overlap; bands of paler plates
    under its belly, a fin on every other plate of its back."""
    n = len(sec); R = []
    for i in range(n):
        t = (sec[min(n - 1, i + 1)][0] - sec[max(0, i - 1)][0]).normalized(); u = sec[i][2] - t * sec[i][2].dot(t)
        u = u.normalized() if u.length > 1e-4 else V(0, 1, 0); R.append((sec[i][0], t, u, t.cross(u), sec[i][1]))
    def ring(i, k):
        p, t, u, s, r = R[i]; out = []
        for j in range(sides):
            a = math.tau * (j + 0.5) / sides; c = math.cos(a)
            out.append(p + (u * (c if c > 0 else c * 0.86) + s * math.sin(a)) * r * k)
        return out
    for i in range(n - 1):
        A, B = ring(i, 1.07), ring(i + 1, 0.95)
        for j in range(sides):
            j1 = (j + 1) % sides; c = math.cos(math.tau * (j + 1) / sides)
            # (the belly's plates; the back dark, with a row of paler diamonds down it; the flanks between)
            k = i % 5
            if belly and c < -0.55: col = Belly if i % 2 else BellyD
            elif c > 0.75: col = ScaleL if k in (1, 2) else ScaleD
            elif c > 0.2: col = ScaleL if k == 1 else mix(Scale, ScaleD, 0.4)
            else: col = Scale if k != 3 else mix(Scale, ScaleL, 0.4)
            # (block by block: no two of a colour, one here and there lost its face)
            col = shade(col, (H(seed, i * 31 + j) - 0.5) * 0.2)
            if H(seed + 1, i * 31 + j) < 0.05: col = shade(col, -0.28)
            b.tri(A[j], A[j1], B[j1], col); b.tri(A[j], B[j1], B[j], col)
        if i < n - 2:
            C = ring(i + 1, 1.07)
            for j in range(sides): j1 = (j + 1) % sides; b.tri(B[j], B[j1], C[j1], ScaleK); b.tri(B[j], C[j1], C[j], ScaleK)
        if fins and i % 2 == 0 and R[i][4] > 0.25:
            p, t, u, s, r = R[i]; q = R[i + 1][0]; f0, f1 = p + u * r * 0.9, q + u * r * 0.85; tip = p + u * r * (1.05 + fins) - t * r * 0.55; w = s * r * 0.13
            for sg in (-1, 1): b.tri(f0 + w * sg, f1, tip, Fin); b.tri(f0 + w * sg, tip, f0 - t * r * 0.1, FinD)

# ---------------------------------------------------------------- a naga's head
def horn(b, pts, r0, col, seed, sides=5, broken=0.0):
    """A horn, a fang, a claw: a limb running out to a point. broken: how likely it is broken off, a blunt stump."""
    n = len(pts)
    if H(seed, 907) < broken:
        n = max(2, n - 1); st = [V(*p) for p in pts[:n]]; st[-1] = st[-2].lerp(V(*pts[n - 1]), 0.45 + 0.4 * H(seed, 908))
        return b.limb([tuple(p) for p in st], [r0 * (1 - 0.55 * i / (n - 1)) for i in range(n)], col, sides, seed)
    b.limb(pts, [r0 * (1 - i / (n - 1)) + 0.012 * r0 for i in range(n)], col, sides, seed)

def naga_head(b, s, seed, gape=26.0, jaw=True, frill=True, fine=True, burning=False):
    """A naga's head about its nape, looking along -Z, its jaws open: a skull drawn out to a snout under heavy brows,
    eyes of stone with a slit that glows (burning: they glow whole), fangs, horns swept back, a frill of spines at its cheeks. s: how large, (across, up, along); at 1 it is
    four metres long. Its palate lies at y 0."""
    sx, sy, sz = s if hasattr(s, '__len__') else (s, s, s); S3 = lambda x, y, z: V(x * sx, y * sy, z * sz); m = (sx + sy + sz) / 3
    sec = [(1.2, 0.8, 0.95), (0.35, 1.22, 1.42), (-0.55, 1.2, 1.32), (-1.3, 0.86, 0.86), (-2.1, 0.68, 0.66), (-2.65, 0.5, 0.58), (-2.95, 0.26, 0.3)]
    def ring(z, w, h): return [S3(-w * 0.86, 0, z), S3(-w, h * 0.42, z), S3(-w * 0.62, h * 0.88, z), S3(0, h, z), S3(w * 0.62, h * 0.88, z), S3(w, h * 0.42, z), S3(w * 0.86, 0, z)]
    rs = [ring(*q) for q in sec]
    for i in range(len(rs) - 1):
        for j in range(6):
            col = ScaleD if j in (2, 3) else ScaleL if j in (0, 5) else Scale; col = shade(col, (H(seed, i * 9 + j) - 0.5) * 0.16)
            b.quad(rs[i][j], rs[i][j + 1], rs[i + 1][j + 1], rs[i + 1][j], col)
        b.quad(rs[i][0], rs[i][6], rs[i + 1][6], rs[i + 1][0], Maw)
    for k in (0, -1):
        for j in range(1, 6): b.tri(rs[k][0], rs[k][j], rs[k][j + 1], Scale if k else ScaleD)
    for q in (-1, 1):
        # the brow, the eye under it, the nostril
        # (the brow falls to the snout over the eye's upper half: it glowers)
        br = [S3(q * 0.42, 1.38, 0.35), S3(q * 0.4, 0.98, -1.55), S3(q * 0.98, 0.9, -1.3), S3(q * 1.42, 1.2, -0.45), S3(q * 1.55, 1.42, 0.5)]
        lo = [S3(q * 0.42, 0.78, -1.5), S3(q * 0.94, 0.72, -1.22), S3(q * 1.3, 0.98, -0.42), S3(q * 1.36, 1.1, 0.45)]
        b.tri(br[0], br[1], br[2], Fin); b.tri(br[0], br[2], br[3], Fin); b.tri(br[0], br[3], br[4], Fin)
        for i in range(3): b.quad(br[i + 1], br[i + 2], lo[i + 1], lo[i], FinD)
        b.quad(lo[0], lo[1], lo[2], lo[3], Deep)
        b.ellipsoid(S3(q * 0.95, 0.72, -0.72), (0.3 * sx, 0.23 * sy, 0.46 * sz), Eye if burning else Belly, 5, 8)
        with b.push(tuple(S3(q * 0.95, 0.72, -0.72)), yaw=-q * 38.0): b.ellipsoid((0, 0, 0), ((0.035 if burning else 0.075) * sx, 0.25 * sy, 0.48 * sz), Deep if burning else Eye, 4, 8)
        if fine: b.lump(S3(q * 0.26, 0.6, -2.72), (0.11 * sx, 0.06 * sy, 0.14 * sz), ScaleK, seed + 3, 0, 0.1, 0.0)
        # the fangs, a row of teeth behind them
        horn(b, [S3(q * 0.42, 0.06, -2.5), S3(q * 0.46, -0.62, -2.52), S3(q * 0.42, -1.3, -2.2)], 0.17 * m, Tooth, seed + 5 + q, broken=0.2)
        for k in range(4 if fine else 0): horn(b, [S3(q * (0.6 + 0.12 * k), 0.05, -1.95 + 0.5 * k), S3(q * (0.6 + 0.12 * k), -0.42 + 0.05 * k, -1.88 + 0.5 * k)], 0.1 * m, Tooth, seed + 6 + k, 4)
        # the horns swept back from the brow
        horn(b, [S3(q * 0.72, 1.22, 0.3), S3(q * 1.15, 1.75, 1.2), S3(q * 1.3, 2.35, 2.3), S3(q * 1.1, 2.9, 3.1)], 0.24 * m, StoneL, seed + 12 + q, broken=0.35)
        if frill:
            root = [S3(q * 1.12, 0.9 - 0.42 * k, 0.75 + 0.08 * k) for k in range(4)]
            tip = [S3(q * (1.95 + 0.42 * math.sin(math.pi * (k + 0.7) / 4)), 1.7 - 0.95 * k, 1.75 + 0.1 * k) for k in range(4)]
            for k in range(4):
                horn(b, [root[k], tip[k]], 0.09 * m, StoneL, seed + 20 + k, 4)
                if k < 3: mid = (tip[k] + tip[k + 1]) * 0.5 * 0.86 + (root[k] + root[k + 1]) * 0.5 * 0.14; b.tri(root[k], tip[k], mid, Fin); b.tri(root[k], mid, root[k + 1], FinD); b.tri(root[k + 1], mid, tip[k + 1], Fin)
    # the crest down the middle of the skull
    for k in range(4):
        z = -1.15 + 0.62 * k; h = 0.45 + 0.28 * k; y = (1.02, 1.3, 1.4, 1.2)[k]
        for q in (-1, 1): b.tri(S3(q * 0.1, y, z - 0.3), S3(0, y - 0.05, z + 0.4), S3(0, y + h, z + 0.62), Fin if q < 0 else FinD)
    if jaw:
        with b.push(tuple(S3(0, -0.02, 0.5)), axis=(1, 0, 0), deg=gape):
            jj = [(0.35, 0.92, 0.5), (-0.8, 0.86, 0.42), (-1.9, 0.6, 0.34), (-2.75, 0.42, 0.3), (-3.05, 0.2, 0.16)]
            js = [[S3(-w, 0, z), S3(-w * 0.72, -h, z), S3(w * 0.72, -h, z), S3(w, 0, z)] for z, w, h in jj]
            for i in range(len(js) - 1):
                for j in range(3): b.quad(js[i][j], js[i][j + 1], js[i + 1][j + 1], js[i + 1][j], BellyD if j == 1 else Scale)
                b.quad(js[i][0], js[i][3], js[i + 1][3], js[i + 1][0], Maw)
            b.quad(*js[-1], Scale)
            for q in (-1, 1):
                horn(b, [S3(q * 0.34, 0, -2.72), S3(q * 0.36, 0.7, -2.62)], 0.12 * m, Tooth, seed + 30, 4)
                for k in range(3 if fine else 0): horn(b, [S3(q * (0.52 + 0.12 * k), 0, -2.1 + 0.55 * k), S3(q * (0.52 + 0.12 * k), 0.36, -2.05 + 0.55 * k)], 0.08 * m, Tooth, seed + 31 + k, 4)

# ---------------------------------------------------------------- the great serpent
TOWER_Z = 46.5                                   # the middle of the great tower and of the coils about it
HOOD_Y, HOOD_Z = 33.0, 61.0                      # where the seven necks spread from

def serpent_runs():
    """The great serpent's body, from its tail to its nape, in runs: where one ends it has gone down into the rock or the
    reef, where the next begins it comes up again. The tail's tip in the sea; a hump; the arch over the avenue; and out of
    the reef over the low ward and the walls to its coils about the tower's foot, up out of the cliff behind it."""
    tail = [((-50.5, 15.5, -21), 0.12, (-1, 0.4, 0)), ((-50, 11, -24.5), 0.7, (-1, 0.3, 0)), ((-46, 4, -27), 1.25, (-1, 0.2, 0)), ((-43, -10, -28), 1.6, (-1, 0, 0)), ((-41, -30, -30), 1.9, (-1, 0, 0)), ((-40, -60, -32), 2.0, (-1, 0, 0))]
    hump = [((-46, -62, -40), 2.0, (-1, 0, 0)), ((-46, -25, -42), 2.05, (-1, 0, 0.4)), ((-43.5, -3, -46), 2.1, (-0.6, 0.8, 0.4)), ((-40, 3.2, -52), 2.15, (0, 1, 0)), ((-36.5, -4, -57), 2.2, (0.5, 0.8, -0.4)), ((-34.5, -25, -60), 2.3, (1, 0, -0.4)), ((-34, -62, -61), 2.35, (1, 0, -0.4))]
    arch = []
    for i in range(13):
        a = math.pi * (1 - i / 12); c, s = math.cos(a), math.sin(a)
        arch.append(((26 * math.copysign(abs(c) ** 0.8, c), -46 + 55.5 * s ** 0.8, -50 + 7 * c), 2.45 + 0.25 * i / 12, (c * 1.2, s, 0)))
    arch = [((-26.5, -62, -57), 2.45, (-1, 0, 0))] + arch + [((26.5, -62, -43), 2.7, (1, 0, 0))]
    top = [((36, -56, -25), 2.8, (0.3, 0, -1)), ((34.5, -38, -22.5), 2.85, (0.3, 0, -1)), ((31.5, -20, -13), 2.95, (0.2, 0.5, -0.9)), ((27, -5, 1), 3.05, (0, 0.8, -0.6)), ((21.5, 4.2, 14), 3.15, (0, 1, -0.1)), ((16.8, 2.6, 27), 3.2, (0.1, 1, 0.1)), ((14.4, -1.6, 38), 3.25, (0.5, 1, 0))]
    turn = 24
    for i in range(int(2.25 * turn) + 1):
        a = math.pi / 2 + math.tau * i / turn; f = i / (2.25 * turn); R = 14.2 - 3.4 * f
        top.append(((math.sin(a) * R, -2.7 + 13.2 * f, TOWER_Z - math.cos(a) * R), 3.3, (math.sin(a) * 0.8, 0.8, -math.cos(a) * 0.8)))
    top += [((-1.5, 15, 60.5), 3.5, (0, 0.3, 1)), ((0, 23, 63), 3.8, (0, 0, 1)), ((0, 31, 63), 4.1, (0, 0, 1)), ((0, 38, 61.5), 3.6, (0, 0.2, 1))]
    return tail, hump, arch, top

NECKS = [(-3, 24.0, 2.0), (-2, 28.5, 2.25), (-1, 32.0, 2.5), (0, 33.5, 3.7), (1, 32.0, 2.5), (2, 28.5, 2.25), (3, 24.0, 2.0)]   # (which, how long, how large its head)
SPREAD = math.radians(21.0)                      # between two necks
def hood_at(a, l, lean=0.0):
    """A point of the hood: a the angle from upright, l metres from its root: its rim bent forward, its top leaning over."""
    t = l / 37.0
    return V(math.sin(a) * l, HOOD_Y + math.cos(a) * l * (1 - 0.08 * t * t), HOOD_Z - 5.0 * (a / 1.0) ** 2 * t - 13.0 * t ** 2.4 + lean)

def hood(b):
    """The great serpent's hood: seven necks out of one, spread like a fan, the web between them scalloped, a head on each,
    the middle one the largest; spots like eyes in the web that glow."""
    n = 6 * 4 + 4; a0, a1 = -3.5 * SPREAD, 3.5 * SPREAD; rows = 7
    def reach(a):
        k = a / SPREAD; near = abs(k - round(k)); return max(9.0, 35.5 - 1.05 * abs(k) ** 2.0) * (0.98 - 0.13 * math.sin(math.pi * near)) * (0.72 if abs(k) > 3.3 else 1.0)
    lost = {21: 5.5, 22: 3.6, 6: 2.4}                                       # (what has fallen off its rim)
    G = [[(lambda a, l: (hood_at(a, l, 0.4), hood_at(a, l, 1.7)))(a0 + (a1 - a0) * i / n, 2.0 + (reach(a0 + (a1 - a0) * i / n) - lost.get(i, 0.0) - 2.0) * j / rows) for j in range(rows + 1)] for i in range(n + 1)]
    for i in range(n):
        for j in range(rows):
            for side in (0, 1):
                q = [G[i][j][side], G[i + 1][j][side], G[i + 1][j + 1][side], G[i][j + 1][side]]
                col = (Web if (j + (i // 2)) % 2 else WebL) if side == 0 else ScaleD
                b.quad(*q, shade(col, (H(i * 7 + side, j) - 0.5) * 0.18))
        b.quad(G[i][rows][0], G[i + 1][rows][0], G[i + 1][rows][1], G[i][rows][1], Fin)
        # spines along the rim, longest in the middle between two necks
        if i % 2 == 1 and not any(q in lost for q in (i - 1, i, i + 1)):
            a = a0 + (a1 - a0) * i / n; p = (G[i][rows][0] + G[i][rows][1]) * 0.5; d = V(math.sin(a), math.cos(a), 0); w = (G[i + 1][rows][0] - G[i - 1][rows][0]) * 0.16
            for zz in (-0.5, 0.5): b.tri(p - w, p + w, p + d * (3.4 if i % 4 == 1 else 2.4) + V(0, 0, 1.0), Fin if zz < 0 else FinD)
    for i in (0, n):
        for j in range(rows): b.quad(G[i][j][0], G[i][j + 1][0], G[i][j + 1][1], G[i][j][1], Fin)
    # the cracks, from the rim down
    for fr, run, sd in ((a0 + (a1 - a0) * 21 / n, 22.0, 1), (-0.47, 17.0, 2), (0.2, 12.0, 3), (-1.02, 13.0, 4)):
        def at(k, side):
            t = k / 7; l = reach(fr) - (5.2 if sd == 1 else 0.0) - run * t; return hood_at(fr + ((H(sd, k) - 0.5) * 1.7 + side * (0.6 * (1.0 - t) + 0.05)) / l, l, 0.3)
        for k in range(7): b.quad(at(k, -1), at(k, 1), at(k + 1, 1), at(k + 1, -1), ScaleK)
    # the glowing spots: an eye in the web between two necks
    for k in range(6):
        a = (k - 2.5) * SPREAD; l = reach(a) * 0.74; c = hood_at(a, l, 0.12); d = (hood_at(a, l + 1, 0.12) - c).normalized(); e = V(math.cos(a), -math.sin(a), 0)
        for (ln, wd, col, z) in ((3.4, 1.55, StoneL, 0.0), (2.7, 1.05, Lit, -0.16), (1.9, 0.26, Deep, -0.3)):
            o = V(0, 0, z); pts = [c + d * ln + o, c + d * ln * 0.45 + e * wd * 0.8 + o, c + e * wd + o, c - d * ln * 0.45 + e * wd * 0.8 + o, c - d * ln + o, c - d * ln * 0.45 - e * wd * 0.8 + o, c - e * wd + o, c + d * ln * 0.45 - e * wd * 0.8 + o]
            for q in range(1, 7): b.tri(pts[0], pts[q], pts[q + 1], col)
    for k, L, hs in NECKS:
        a = k * SPREAD; ctrl = []
        for t in (0.0, 0.2, 0.45, 0.7, 0.88, 1.0): ctrl.append((tuple(hood_at(a * (0.35 + 0.65 * min(1.0, t * 1.6)), L * t, -0.6 - 1.4 * t)), 2.6 + (0.6 * hs - 2.6) * t ** 0.7 if k else 3.0 + (0.6 * hs - 3.0) * t ** 0.7, (0, 0.25, 1)))
        s = spline(ctrl, lambda r: 0.95 * r); body(b, s, 500 + k, 8, 0.0)
        end = s[-1][0]
        with b.push(tuple(end + V(0, 0.2 * hs, -0.5 * hs)), yaw=-math.degrees(a) * 0.42):
            with b.push((0, 0, 0), axis=(1, 0, 0), deg=-14 + 4 * abs(k)): naga_head(b, hs, 520 + k, jaw=k != -2)

def great_serpent(b):
    for i, run in enumerate(serpent_runs()): body(b, spline(run, lambda r: 0.8 * r if r > 0.5 else 0.6), 600 + i)
    # the fin at the tail's tip
    p = V(-50.5, 15.5, -21)
    for k in range(5):
        a = math.radians(-50 + 25 * k); d0, d1 = V(math.sin(a), math.cos(a), 0.2 * k), V(math.sin(a + 0.36), math.cos(a + 0.36), 0.2 * k); L = 5.0 - 0.7 * abs(k - 2)
        horn(b, [tuple(p - V(0, 1.2, 0)), tuple(p + d0 * L)], 0.22, StoneL, 640 + k, 4); b.tri(p - V(0, 1.2, 0), p + d0 * L * 0.92, p + d1 * L * 0.7, Fin)

# ---------------------------------------------------------------- the towers
def eye_slit(b, w, h, frame=0.24, big=False, light=None):
    """A window like a serpent's pupil, the middle of its foot at the origin, looking along -Z: pointed above and below,
    a bronze rim, the light in it (a great one has the pupil in it)."""
    def pts(ww, hh, y): return [V(0, y, 0), V(ww * 0.36, y + hh * 0.2, 0), V(ww * 0.5, y + hh * 0.5, 0), V(ww * 0.36, y + hh * 0.8, 0), V(0, y + hh, 0), V(-ww * 0.36, y + hh * 0.8, 0), V(-ww * 0.5, y + hh * 0.5, 0), V(-ww * 0.36, y + hh * 0.2, 0)]
    for (ww, hh, y, z, c) in ((w + 2 * frame, h + 3 * frame, -1.5 * frame, -0.06, Bronze), (w, h, 0, -0.12, light or Lit)) + (((w * 0.24, h * 0.8, h * 0.1, -0.2, Deep),) if big else ()):
        q = [p + V(0, 0, z) for p in pts(ww, hh, y)]
        for k in range(1, 7): b.tri(q[0], q[k], q[k + 1], c)

def antefix(b, w, h):
    """An upturned fin on a ledge, about the middle of its foot, looking along -Z: a little hood, leaning out."""
    p = [V(-w / 2, 0, 0), V(-w * 0.62, h * 0.5, -h * 0.14), V(0, h, -h * 0.42), V(w * 0.62, h * 0.5, -h * 0.14), V(w / 2, 0, 0)]; back = V(0, h * 0.2, w * 0.35)
    for k in range(4): b.tri(p[k], p[k + 1], V(0, h * 0.35, -h * 0.2), BronzeD if k in (0, 3) else Bronze); b.tri(p[k], p[k + 1], back, StoneD)

def naga_tower(b, r, foot, base, top, seed, tiers=5, sides=16, pearl_r=0.0, windows=3, lean=1.0):
    """A temple tower (NagaTower) about its axis (heights over the sea): a battered foot to over the ground, a drum with slit windows,
    tiers drawing in like a lotus bud, each a drum under a ledge of upturned fins, petals at the top round a pearl."""
    rip = lambda j: 1.0 if j % 2 else 0.9
    body_top = base + max(2.0, (top - base) * 0.34)
    b.turned((0, 0, 0), [(r * 1.28, foot), (r * 1.12, base + 0.8), (r * 1.18, base + 1.0), (r * 1.18, base + 1.5), (r, base + 1.8), (r * 0.97, body_top)], Stone, sides, seed, lambda i: (StoneK, StoneD, StoneL, StoneL, Stone, Stone)[i], rip)
    # the slits round the drum
    nw = 8; k = 0; y = base + 2.8; wh = min(5.0, r * 0.75)
    while y + wh < body_top - 0.4 and k < windows:
        for j in range(nw):
            if (j + k) % 2 and nw > 6: continue
            a = math.tau * (j + 0.25) / nw
            with b.push((math.cos(a) * r * 0.955, y, math.sin(a) * r * 0.955), yaw=yaw_out(math.cos(a), math.sin(a))): eye_slit(b, wh * 0.26, wh, 0.05 * r)
        y += wh * 1.35; k += 1
    H_ = top - body_top; hs = [1.0 * 0.87 ** i for i in range(tiers)]; tot = sum(hs); y = body_top
    for i in range(tiers):
        h = H_ * hs[i] / tot; f = (y - body_top) / H_; f1 = (y + h - body_top) / H_
        R0_, R1_ = r * (1.0 - 0.74 * f ** 1.7), r * (1.0 - 0.74 * f1 ** 1.7)
        b.turned((0, 0, 0), [(R0_ * 0.97, y), (R0_ * 1.2, y + h * 0.1), (R0_ * 1.22, y + h * 0.22), (R0_ * 0.95, y + h * 0.3), (R1_ * 0.98, y + h)], Stone, sides, seed + 10 + i, lambda q: (StoneD, StoneL, ScaleL, StoneD, Stone)[q], rip)
        na = 8
        for j in range(na):
            a = math.tau * (j + 0.25) / na; q = R0_ * 1.12
            with b.push((math.cos(a) * q, y + h * 0.22, math.sin(a) * q), yaw=yaw_out(math.cos(a), math.sin(a))): antefix(b, R0_ * 0.62, h * 0.52)
            if h > 2.4 and R0_ > 2.0 and j % 2 == i % 2:
                q2 = (R0_ * 0.95 + R1_) * 0.5 * 0.945
                with b.push((math.cos(a) * (q2 + 0.05), y + h * 0.4, math.sin(a) * (q2 + 0.05)), yaw=yaw_out(math.cos(a), math.sin(a))): eye_slit(b, h * 0.15, h * 0.5, 0.035 * r)
        y += h
    # the bud: two rounds of petals about the pearl
    pr = pearl_r or r * 0.2; R1_ = r * 0.26
    b.turned((0, 0, 0), [(R1_ * 1.0, top), (R1_ * 1.5, top + pr * 0.5), (R1_ * 0.9, top + pr * 0.8)], StoneL, 12, seed + 30)
    for rnd in range(2):
        for j in range(8):
            a = math.tau * (j + 0.5 * rnd) / 8; o = V(math.cos(a), 0, math.sin(a)); t = V(-math.sin(a), 0, math.cos(a)); w = pr * 0.5; k0 = R1_ * 0.8; oy = top + pr * 0.4
            p0, p1, tip = o * k0 + V(0, oy, 0), o * (pr * (1.45 + 0.35 * rnd)) + V(0, oy + pr * (1.0 - 0.3 * rnd), 0), o * (pr * (1.15 + 0.95 * rnd)) + V(0, oy + pr * (2.2 - 0.9 * rnd), 0)
            col = Bronze if rnd else ScaleL
            b.tri(p0, p1 - t * w, p1 + t * w, dark(col, 0.12)); b.tri(p1 - t * w, tip, p1 + t * w, col)
    pearl(b, 0, top + pr * 1.75, 0, pr)

def rail(b, x0, x1, y, z, r, seed):
    """A serpent's body for a railing, along x, on posts."""
    n = max(2, round((x1 - x0) / 1.1)); sec = [(V(x0 + (x1 - x0) * i / n, y, z), r, V(0, 1, 0)) for i in range(n + 1)]
    body(b, sec, seed, 6, 0.0, False)

def ward_wall(b, L, foot, y, high, seed):
    """A stretch of a ward's wall, its face looking along -Z from x 0 to L, from its foot to the ward's level y: solid back
    SKIRT (its top is the walk), leaning in from a dark foot, a frieze of hanging scales under a ledge, a serpent's body on
    posts for a railing, a fang of stone up its middle that bends out over it, slit windows either side in rows over the
    ground before it (high)."""
    e, w = 0.06, y + 0.05; h = y - foot; bat = min(1.5, h * 0.09)
    b.quad(V(0, foot, -bat), V(L, foot, -bat), V(L, foot + h * 0.3, -bat * 0.55), V(0, foot + h * 0.3, -bat * 0.55), StoneD)
    b.quad(V(0, foot + h * 0.3, -bat * 0.55), V(L, foot + h * 0.3, -bat * 0.55), V(L, w, 0), V(0, w, 0), Stone)
    b.quad(V(0, w, 0), V(L, w, 0), V(L, w, SKIRT), V(0, w, SKIRT), Stone)
    for x in (e, L - e): b.quad(V(x, foot, -bat), V(x, w, 0), V(x, w, SKIRT), V(x, foot, SKIRT), Stone)
    b.box((L / 2, y - 0.1, -0.2), (L, 0.45, 0.7), StoneL)
    m = max(3, round(L / 1.05))
    for i in range(m):
        for row in range(2):
            x = (i + 0.5 + 0.5 * row) * L / m
            if x > L - 0.3: continue
            yy = y - 0.5 - row * 0.62; b.tri(V(x - 0.5 * L / m, yy + 0.2, -0.34), V(x + 0.5 * L / m, yy + 0.2, -0.34), V(x, yy - 0.95, -0.46), ScaleL if (i + row) % 2 else Scale)
    for i in range(3): b.box(((i + 0.5) * L / 3, w + 0.35, 0.1), (0.5, 0.8, 0.5), StoneD)
    rail(b, 0, L, w + 1.0, 0.1, 0.42, seed)
    horn(b, [(L / 2, foot, -bat - 0.3), (L / 2, foot + h * 0.5, -bat * 0.5 - 0.5), (L / 2, y - 0.4, -0.7), (L / 2, y + 2.0, -1.1), (L / 2, y + 3.6, -2.4)], 1.0 if h > 8 else 0.7, StoneL, seed + 1, 5)
    if y - high > 6.0:
        row = y - 5.6
        while row > high + 1.2:
            for x in (L * 0.22, L * 0.78):
                with b.push((x, row, -0.62)): eye_slit(b, 0.95, 3.3)
            row -= 6.0

def shrine(b, hl, hd, wall, roof, seed):
    """A shrine on a ward about its middle, its floor at y 0, its front looking along -Z: ribs between its bays, a slit
    window in each, a vault of three ribbed swells of scales that comes to a ridge with fins like a serpent's back, a great
    eye in the gable at either end."""
    b.box((0, (wall - 1) / 2, 0), (2 * hl, wall + 1, 2 * hd), Stone); b.box((0, 0.35, 0), (2 * hl + 0.9, 0.7, 2 * hd + 0.9), StoneK); b.box((0, wall - 0.1, 0), (2 * hl + 0.8, 0.4, 2 * hd + 0.8), StoneL)
    nb = max(2, round(2 * hl / 3.4)); bw = 2 * hl / nb
    for i in range(nb + 1): horn(b, [(-hl + i * bw, 0, -hd - 0.5), (-hl + i * bw, wall * 0.7, -hd - 0.35), (-hl + i * bw, wall + 0.9, -hd - 0.9)], 0.5, StoneL, seed + i, 5)
    for i in range(nb):
        with b.push((-hl + (i + 0.5) * bw, 1.3, -hd - 0.02)): eye_slit(b, 1.25, wall - 2.4)
    prof = [(1.0, 0.0), (1.1, 0.1), (1.03, 0.3), (0.84, 0.34), (0.88, 0.44), (0.72, 0.62), (0.5, 0.66), (0.5, 0.76), (0.22, 0.93), (0.0, 1.0)]
    cols = (StoneD, ScaleD, StoneD, Scale, ScaleL, StoneD, Scale, ScaleL, ScaleD)
    nx = nb * 2
    for i in range(len(prof) - 1):
        (a0, t0), (a1, t1) = prof[i], prof[i + 1]
        for s in (-1, 1):
            for k in range(nx):
                x0, x1 = -hl - 0.3 + (2 * hl + 0.6) * k / nx, -hl - 0.3 + (2 * hl + 0.6) * (k + 1) / nx; p = 1.0 if k % 2 else 0.95
                b.quad(V(x0, wall + roof * t0, s * hd * a0 * p), V(x1, wall + roof * t0, s * hd * a0 * p), V(x1, wall + roof * t1, s * hd * a1 * p), V(x0, wall + roof * t1, s * hd * a1 * p), shade(cols[i], (H(seed + k, i) - 0.5) * 0.08))
    for s in (-1, 1):
        x = s * (hl + 0.32); P = [V(x, wall + roof * t, hd * a * 1.04) for a, t in prof] + [V(x, wall + roof * t, -hd * a * 1.04) for a, t in reversed(prof[:-1])]
        for k in range(len(P) - 1): b.tri(V(x, wall, 0), P[k], P[k + 1], StoneD)
        with b.push((s * (hl + 0.36), wall + roof * 0.3, 0), yaw=yaw_out(s, 0)):
            with b.push((0, 0, 0), axis=(0, 0, 1), deg=90): 
                with b.push((0, -hd * 0.62, 0)): eye_slit(b, hd * 0.55, hd * 1.24, 0.2, True)
        with b.push((s * hl, 1.2, 0), yaw=yaw_out(s, 0)): eye_slit(b, 1.3, wall - 2.2)
    for k in range(nx):
        x = -hl + 2 * hl * (k + 0.5) / nx
        for zz in (-0.12, 0.12): b.tri(V(x - 0.45, wall + roof - 0.1, zz), V(x + 0.45, wall + roof - 0.1, zz), V(x + 0.5, wall + roof + 1.3, 0), Fin)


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
            for i in range(4): b.cyl((s * (0.6 + i * 0.86), y, z - 0.26), (s * (0.6 + i * 0.86), y, z - 0.36), 0.11, 0.05, Bronze, 6)
        # a panel of scales between the straps
        for row in range(4):
            for j in range(3 - row % 2):
                px, py = cx + (j - (2 - row % 2) / 2) * 0.9, 7.6 + row * 0.36
                b.tri(V(px - 0.42, py + 0.2, z - 0.08), V(px + 0.42, py + 0.2, z - 0.08), V(px, py - 0.25, z - 0.16), VerdL if (row + j) % 2 else Verd)
        # the knocker: a serpent's head on the leaf, a ring in its jaws
        with b.push((s * 0.85, 1.95, z - 0.35)): naga_head(b, 0.2, 40 + s, 12.0, fine=False)
        ring = [V(s * 0.85 + 0.24 * math.sin(math.tau * j / 12), 1.97 - 0.24 - 0.24 * math.cos(math.tau * j / 12), z - 0.62) for j in range(13)]
        b.tube(ring, 0.045, Bronze, 5, False)
    # the serpent coiled over the seam: a spiral of gold, its head looking out of the middle
    y = 5.2; path = []
    for i in range(46):
        t = i / 45; a = t * 2.6 * math.tau; r = 1.45 - 1.1 * t
        path.append((math.cos(a) * r, y + math.sin(a) * r, z - 0.32 - 0.12 * t))
    b.limb(path, [0.2 - 0.1 * i / 45 for i in range(46)], Bronze, 5, 3)
    b.cyl((0, y, z - 0.08), (0, y, z - 0.3), 1.8, 1.8, VerdD, 16)

# ---------------------------------------------------------------- the gate: a serpent's open jaws
MAW_Y, MAW = 13.9, (5.7, 5.0, 3.5)               # the palate over the court; how large the head over the gate is
def gate_hood(b):
    """The hood spread behind the head over the gate: a shell of web between ribs, spines round its rim, eyes in it."""
    n, rows = 28, 5; c = V(0, 13.0, 0)
    def at(a, t, z=0.0):
        rx, ry = 6.6 + (22.5 - 6.6) * t, 3.0 + (19.5 - 3.0) * t; k = 1.0 - 0.055 * (0.5 - 0.5 * math.cos(a / math.radians(16.4) * math.tau)) * t
        return c + V(math.sin(a) * rx * k, math.cos(a) * ry * k, -0.3 - 2.6 * (t ** 2) * (0.35 + 0.65 * math.sin(a) ** 2) + z)
    a0, a1 = math.radians(-115), math.radians(115); A = [a0 + (a1 - a0) * i / n for i in range(n + 1)]
    for i in range(n):
        for j in range(rows):
            t0, t1 = j / rows, (j + 1) / rows
            for z in (0.0, 1.1): b.quad(at(A[i], t0, z), at(A[i + 1], t0, z), at(A[i + 1], t1, z), at(A[i], t1, z), shade((Web if (i // 2 + j) % 2 else WebL) if z == 0 else ScaleD, (H(i, j) - 0.5) * 0.18))
        b.quad(at(A[i], 1), at(A[i + 1], 1), at(A[i + 1], 1, 1.1), at(A[i], 1, 1.1), Fin)
    for i in range(15):
        a = a0 + (a1 - a0) * i / 14; ps = [at(a, t, -0.25) for t in (0.0, 0.35, 0.7, 1.0)]; tip = at(a, 1.0, 0) + V(math.sin(a), math.cos(a), -0.5) * (3.6 if i % 2 else 2.4)
        b.limb(ps + [tip], [0.75, 0.6, 0.5, 0.4, 0.04], ScaleL if i % 2 else Bronze, 5, 700 + i)
    for i in range(14):
        a = a0 + (a1 - a0) * (i + 0.5) / 14
        if abs(a) > 1.75: continue
        p = at(a, 0.74, -0.12)
        with b.push(tuple(p), axis=(0, 0, 1), deg=-math.degrees(a)):
            with b.push((0, -1.5, 0)): eye_slit(b, 1.25, 3.0, 0.2, True)

def gatehouse(b):
    for s in (-1, 1):
        taper(b, s * (HW + 0.9 + R0) / 2, (HW + 0.9 - R0) / 2, (HW + 0.6 - R0) / 2, -1.9, -1.6, 10, -2.0, 1.0, StoneK, StoneD)
        taper(b, s * (HW + 5.6) / 2, (HW - 5.6) / 2 + 0.1, (HW - 5.6) / 2, 0.0, 0.0, 10, -2.0, BodyH, Stone)
    arch_wall(b, R0, Spring, 5.6, BodyH, 0.0, Maw)
    arch_strip(b, R0, 0.0, R0, 0.7, Spring, lambda k: StoneK)
    arch_strip(b, R0, 0.7, R1, 0.7, Spring, lambda k: StoneL if k % 2 else Stone)
    arch_strip(b, R1, 0.7, R1, 1.4, Spring, lambda k: StoneK)
    arch_strip(b, R1, 1.4, R2, 1.4, Spring, lambda k: Bronze if k % 2 else BronzeD)
    arch_strip(b, R2, 1.4, R2, DoorZ + 0.1, Spring, lambda k: Deep)
    b.box((0, BodyH + 0.6, 4.5), (2 * HW + 1.0, 1.2, 9.6), StoneD)
    for s in (-1, 1): b.box((s * (HW + 0.6), (-2.0 + LOW_WARD - GROUND_Y) / 2, 4.6), (1.2, LOW_WARD - GROUND_Y + 2.0, 10.8), Stone)
    gate_hood(b)
    # the head: its palate over the gate, its fangs before it
    with b.push((0, MAW_Y, 0.6)): naga_head(b, MAW, 800, jaw=False, frill=False, burning=True)
    sx, sy, sz = MAW
    for s in (-1, 1):
        horn(b, [(s * 3.9, MAW_Y + 0.4, 0.6 - 2.35 * sz), (s * 4.5, MAW_Y - 3.6, 0.2 - 2.4 * sz), (s * 4.35, MAW_Y - 7.2, 1.4 - 2.3 * sz), (s * 3.9, MAW_Y - 9.6, 2.9 - 2.3 * sz)], 1.05, Tooth, 810 + s, 7)
        for k in range(3): horn(b, [(s * (5.0 + 0.5 * k), MAW_Y + 0.3, -5.2 + 2.0 * k), (s * (5.3 + 0.45 * k), MAW_Y - 2.4 + 0.3 * k, -5.0 + 2.0 * k), (s * (5.2 + 0.45 * k), MAW_Y - 4.2 + 0.6 * k, -4.3 + 2.0 * k)], 0.62, Tooth, 815 + k, 6)
        # the jaw's hinge and the lower jaw along either side of the way in, its teeth
        jaw = [(6.3, 2.0, 0.6), (6.6, 2.2, -3.0), (6.7, 1.9, -6.4), (6.2, 1.5, -9.2)]
        b.limb([(s * 7.0, 13.5, 0.0), (s * 7.6, 8.5, 0.4), (s * 7.2, 3.6, 0.2), (s * 6.8, 1.0, -0.8)], [1.6, 1.5, 1.4, 1.5], Scale, 7, 820 + s)
        for k in range(3):
            (x0, h0, z0), (x1, h1, z1) = jaw[k], jaw[k + 1]
            q = [V(s * x0, 0, z0), V(s * x1, 0, z1), V(s * (x1 + 0.2), h1, z1), V(s * (x0 + 0.2), h0, z0)]; o = [p + V(s * 1.9, -0.0, 0) for p in q]
            b.quad(*q, Maw); b.quad(q[3], q[2], o[2] - V(0, 0.5, 0), o[3] - V(0, 0.5, 0), ScaleL); b.quad(o[0], o[1], o[2] - V(0, 0.5, 0), o[3] - V(0, 0.5, 0), Scale)
        b.quad(V(s * 6.2, 0, -9.2), V(s * 8.1, 0, -9.2), V(s * 8.1, 1.0, -9.2), V(s * 6.4, 1.5, -9.2), Scale)
        for k, (z, h) in enumerate(((-8.4, 4.6), (-6.2, 2.6), (-4.2, 2.2), (-2.4, 1.9))): horn(b, [(s * 7.1, 1.3, z), (s * 7.0, 1.3 + h * 0.6, z + 0.1), (s * 6.7, 1.3 + h, z + 0.7)], 0.62 if k == 0 else 0.42, Tooth, 830 + k, 6)
    door(b)

GUARD_Y = -33.0                                  # the top of the guardians' bastions
def bastion(b, r, foot, y, seed):
    b.turned((0, 0, 0), [(r * 1.22, foot), (r * 1.06, y - 1.4), (r * 1.14, y - 1.1), (r * 1.14, y - 0.3), (r, y), (0, y)], Stone, 12, seed, lambda i: (StoneK, StoneD, StoneL, StoneL, Stone, Stone)[i])

# ---------------------------------------------------------------- the two colossal guardians
def cobra_hood(b, y0, y1, w, z, seed, eyes=True):
    """A single cobra's hood about its neck (x 0), looking along -Z: from y0 up to y1, w half as wide, its rim curling
    forward, ribs over it, two eyes in it."""
    n, m = 8, 6; prof = lambda t: math.sin(math.pi * min(1.0, 0.08 + t * 0.92) ** 0.8) ** 0.75
    def at(i, j, back=0.0):
        t = i / n; u = -1 + 2 * j / m; ww = max(0.12, w * prof(t)); return V(u * ww, y0 + (y1 - y0) * t, z - 0.34 * ww * u * u + back)
    for i in range(n):
        for j in range(m):
            b.quad(at(i, j), at(i, j + 1), at(i + 1, j + 1), at(i + 1, j), (Belly if i % 2 else BellyD) if j in (2, 3) else (Web if (i + j) % 2 else WebL))
            b.quad(at(i, j, 0.12 * w), at(i, j + 1, 0.12 * w), at(i + 1, j + 1, 0.12 * w), at(i + 1, j, 0.12 * w), shade(ScaleD, (H(seed + i, j) - 0.5) * 0.18))
        for j in (0, m): b.quad(at(i, j), at(i + 1, j), at(i + 1, j, 0.12 * w), at(i, j, 0.12 * w), Fin)
    if eyes:
        h = (y1 - y0) * 0.24
        for s in (-1, 1):
            with b.push(tuple(V(s * w * 0.62, y0 + (y1 - y0) * 0.5, z - 0.34 * w * 0.4 - 0.04 * w))): eye_slit(b, h * 0.5, h, 0.03 * w, True, Belly)

def guardian(b, s, seed):
    """A stone naga some fifteen metres tall about the middle of her coils, looking along -Z: her tail wound twice under
    her, a cobra's hood and head over a breastplate of scales; both hands on a trident of bronze that she holds down slanting
    across the way in (s: the side she stands on: 1 on +x), so that the two of them bar it."""
    sec = []
    for i in range(45):
        t = i / 44; a = s * (t * 2.15 * math.tau) + 0.4; r = 3.3 - 1.5 * t ** 1.6; q = 0.35 + 0.95 * min(1, t * 5); sec.append((V(math.cos(a) * r, 0.8 * q + 2.6 * smooth(0.36, 1.0, t), math.sin(a) * r), q, V(math.cos(a) * 0.7, 1, math.sin(a) * 0.7)))
    body(b, sec, seed, 8, 0.45)
    up = spline([((math.cos(0.4) * 0.8, 3.4, 0.9), 1.25, (0, 0, 1)), ((0, 5.0, 0.5), 1.2, (0, 0, 1)), ((0, 6.6, 0.1), 1.1, (0, 0, 1)), ((0, 7.8, 0), 1.25, (0, 0, 1))], lambda r: 0.8 * r); body(b, up, seed + 1, 8, 0.0)
    # the trunk, the breastplate, the shoulders' plates
    b.turned((0, 0, 0), [(1.15, 7.2), (1.3, 7.9), (1.95, 9.6), (2.05, 10.6), (1.2, 11.4), (0.8, 11.8)], ScaleL, 8, seed + 2, lambda i: (StoneL, Scale, StoneL, StoneD, ScaleL, ScaleL)[i])
    for row in range(3):
        for j in range(4 - row % 2):
            x = (j - (3 - row % 2) / 2) * 0.85; y = 10.4 - row * 0.75; zz = -1.95 + row * 0.12 + abs(x) * 0.32; b.tri(V(x - 0.48, y, zz), V(x + 0.48, y, zz), V(x, y - 1.05, zz - 0.16), StoneL if (row + j) % 2 else StoneD)
    for q in (-1, 1):
        for k in range(3): b.lump((q * (2.05 + 0.32 * k), 11.0 - 0.52 * k, 0), (1.05 - 0.1 * k, 0.5, 1.0 - 0.08 * k), StoneL if k % 2 else StoneD, seed + 4 + k + q, 0, 0.06, 0.05)
        horn(b, [(q * 2.4, 11.3, 0.2), (q * 3.2, 12.3, 0.4), (q * 3.5, 13.4, 0.2)], 0.3, StoneL, seed + 9 + q, broken=0.4)
    # the trident across the way: from behind her outer hip up over the steps
    foot, tip = V(s * 4.6, 3.6, -2.7), V(-s * 17.0, 14.6, -3.1); d = (tip - foot).normalized(); n = V(-d.y, d.x, 0)
    b.limb([tuple(foot), tuple(foot.lerp(tip, 0.5)), tuple(tip)], [0.3, 0.3, 0.26], BronzeD, 7, seed + 12); horn(b, [tuple(foot), tuple(foot - d * 1.6)], 0.42, Bronze, seed + 13)
    for t in (0.18, 0.36, 0.7): p = foot.lerp(tip, t); b.cyl(tuple(p - d * 0.3), tuple(p + d * 0.3), 0.45, 0.45, Bronze, 7)
    b.beam(tuple(tip - n * 1.7), tuple(tip + n * 1.7), 0.5, 0.5, Bronze)
    for k in (-1, 0, 1):
        r0 = tip + n * 1.6 * k; horn(b, [tuple(r0), tuple(r0 + d * 1.6 + n * 0.25 * k), tuple(r0 + d * (4.4 if k == 0 else 3.4) - n * 0.15 * k)], 0.34, Bronze, seed + 14 + k)
    # the arms, each hand closed on the shaft
    for q, t in ((s, 0.12), (-s, 0.27)):
        h = foot.lerp(tip, t); sh = V(q * 2.4, 10.4, 0); el = (sh + h) * 0.5 + V(q * 1.2, -1.0, 0.2)
        b.limb([tuple(sh), tuple(el), tuple(h + V(0, 0, 0.2))], [0.8, 0.66, 0.5], Scale, 7, seed + 20 + q); b.lump(tuple(h), (0.68, 0.62, 0.66), ScaleL, seed + 22 + q, 0, 0.05, 0.05)
        m = el.lerp(h, 0.55); e = (h - el).normalized(); b.cyl(tuple(m - e * 0.55), tuple(m + e * 0.45), 0.76, 0.66, StoneL, 7)
    # the neck, the hood, the head bowed to whoever comes
    body(b, spline([((0, 11.0, 0.15), 0.95, (0, 0, 1)), ((0, 12.8, 0.3), 0.9, (0, 0, 1)), ((0, 14.2, -0.1), 0.85, (0, 0.3, 1))], lambda r: 0.8 * r), seed + 3, 8, 0.0)
    cobra_hood(b, 10.6, 17.0, 3.9, 0.35, seed + 30)
    with b.push((0, 14.3, -0.7), axis=(1, 0, 0), deg=-20): naga_head(b, 0.95, seed + 31, 20.0)

# ---------------------------------------------------------------- the court, the steps
PAVING = 0.06

def court(b):
    """Flagstones before the gate and in under the arch, a coiled serpent laid in them, low walls along the quay's edge
    either side of the steps, the great fire bowls."""
    for j in range(8):
        z = -0.9 - j * 1.85; n = 11 if j % 2 else 10
        for i in range(n):
            x = (i - (n - 1) / 2) * 2.4; k = j * 20 + i; t = 0.12 + 0.015 * H(6, k)
            b.box((x, GROUND_Y + PAVING - t / 2, z), (2.3, t, 1.75), shade(mix(Pale, PaleD, H(8, k) * 0.5), (H(9, k) - 0.5) * 0.1))
    b.box((0, GROUND_Y + PAVING - 0.06, 1.0), (2 * R0 - 0.1, 0.12, 2.6), PaleD)
    # the serpent in the paving: a spiral of dark tiles, its head at the outer end looking at the gate
    cz, y = -7.2, GROUND_Y + PAVING + 0.005; th = 0.0; r = 0.5; i = 0
    while r < 4.4:
        a = th; p = V(math.cos(a) * r, y, cz + math.sin(a) * r); tg = V(-math.sin(a), 0, math.cos(a)) * 0.2; nr = V(math.cos(a), 0, math.sin(a)) * 0.17 * (0.6 + 0.4 * r / 4.4)
        b.quad(p - tg - nr, p + tg - nr, p + tg + nr, p - tg + nr, ScaleL if i % 4 == 0 else Scale)
        th += 0.44 / r; r = 0.5 + 0.62 * th / math.tau; i += 1
    hp = V(math.cos(th) * r, y, cz + math.sin(th) * r)
    b.quad(hp + V(-0.45, 0, -0.35), hp + V(0.45, 0, -0.35), hp + V(0.3, 0, 0.45), hp + V(-0.3, 0, 0.45), Bronze)
    for s in (-1, 1):
        x0, x1 = STAIR_HALF + 1.3, COURT_HALF
        b.box((s * (x0 + x1) / 2, GROUND_Y + 0.45, -COURT_DEEP + 0.1), (x1 - x0, 0.9, 0.8), Stone); b.box((s * (x0 + x1) / 2, GROUND_Y + 0.98, -COURT_DEEP + 0.1), (x1 - x0 + 0.2, 0.2, 1.05), StoneL)
        bowl(b, s * 10.6, GROUND_Y, -11.0, 1.9, 51 + s); bowl(b, s * 10.9, GROUND_Y, -3.6, 1.5, 41 + s)

def steps(b):
    """The steps down from the quay to the reef, a serpent lying along either side of them on posts, reared at the top,
    her tail curled at the foot."""
    z, y = -COURT_DEEP - 1.5, GROUND_Y
    b.box((0, GROUND_Y + PAVING - 0.3, -COURT_DEEP - 1.12), (2 * STAIR_HALF, 0.6, 0.76), Pale)
    rise = 0.3; tread = rise / STAIR_SLOPE; k = 0
    # (each tread's top at the higher end of its run, so the slope under the steps never pokes through)
    while y > APRON + 0.01:
        b.box((0, y - 0.5 + PAVING, z - tread / 2), (2 * STAIR_HALF, 1.0, tread), shade(Pale, (H(3, k) - 0.5) * 0.06)); z -= tread; y = max(APRON, y - rise); k += 1
    for s in (-1, 1):
        x = s * (STAIR_HALF + 0.65); zq = -COURT_DEEP - 1.5; at = lambda zz: max(APRON, GROUND_Y - (zq - zz) * STAIR_SLOPE)
        ctrl = [((x + s * 1.6, APRON + 0.6, STAIR_FOOT - 2.2), 0.08, (0, 1, 0)), ((x + s * 1.4, APRON + 0.7, STAIR_FOOT - 3.6), 0.25, (0, 1, 0)), ((x, APRON + 0.9, STAIR_FOOT - 3.4), 0.42, (0, 1, 0)), ((x, APRON + 1.1, STAIR_FOOT - 0.5), 0.52, (0, 1, 0))]
        ctrl += [((x, at(zz) + 1.15, zz), 0.56, (0, 1, 0.3)) for zz in (STAIR_FOOT + 3.0, zq - 4.0, zq - 0.6)] + [((x, GROUND_Y + 2.4, -COURT_DEEP + 0.5), 0.56, (0, 0.4, 1)), ((x, GROUND_Y + 4.6, -COURT_DEEP + 0.3), 0.52, (0, 0, 1)), ((x, GROUND_Y + 5.9, -COURT_DEEP - 0.3), 0.46, (0, 0.5, 1))]
        body(b, spline(ctrl, lambda r: max(0.45, 0.95 * r)), 20 + s, 7, 0.5)
        for zz in (zq - 2.5 - i * 3.2 for i in range(4)): b.box((x, at(zz) + 0.3, zz), (0.8, 1.0, 0.8), StoneD)
        with b.push((x, 0, -COURT_DEEP - 0.1)): cobra_hood(b, GROUND_Y + 2.9, GROUND_Y + 6.9, 1.75, 0.35, 30 + s, False)
        with b.push((x, GROUND_Y + 5.9, -COURT_DEEP - 0.7), axis=(1, 0, 0), deg=-12): naga_head(b, 0.5, 60 + s, 22.0, fine=False)

# ---------------------------------------------------------------- the avenue: its cobras and flagstones, on the reef
def cobra(b, seed):
    """A stone cobra on a plinth on the reef (its foot at the origin, COBRA_H tall, all of it under the water), reared
    over its coils, its hood spread, its head bowed over whoever passes along -Z, a glowing pearl in its jaws."""
    b.box((0, 0.35, 0), (5.0, 0.9, 5.0), Wet); b.box((0, 1.0, 0), (4.4, 0.5, 4.4), StoneD); b.box((0, 1.35, 0), (4.6, 0.25, 4.6), StoneL)
    sec = []
    for i in range(27):
        t = i / 26; a = t * 1.7 * math.tau + 0.9; r = 1.75 - 0.75 * t; q = 0.16 + 0.5 * min(1, t * 4); sec.append((V(math.cos(a) * r, 1.42 + 0.8 * q + 1.25 * smooth(0.45, 1.0, t), math.sin(a) * r), q, V(math.cos(a) * 0.7, 1, math.sin(a) * 0.7)))
    e = sec[-1][0]
    body(b, sec, seed, 7, 0.4)
    body(b, spline([(tuple(e), 0.66, (0, 0.6, 1)), ((0, 4.6, 0.75), 0.68, (0, 0, 1)), ((0, 7.0, 0.7), 0.66, (0, 0, 1)), ((0, 9.4, 0.35), 0.62, (0, 0, 1)), ((0, 10.9, -0.35), 0.56, (0, 0.5, 1))], lambda r: 0.95 * r), seed + 1, 7, 0.0)
    cobra_hood(b, 5.2, 12.0, 2.7, 0.55, seed + 2)
    with b.push((0, 11.0, -0.9), axis=(1, 0, 0), deg=-24):
        naga_head(b, 0.68, seed + 3, 24.0, fine=False); pearl(b, 0, -0.62, -1.75, 0.42)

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


# ---------------------------------------------------------------- moss and algae over it all (NagaMeshes.Overgrow)
def noise2(x, y, seed, cell=3.0):
    """A smooth value noise, 0..1, on a lattice of cell metres."""
    fx, fy = x / cell, y / cell; ix, iy = math.floor(fx), math.floor(fy); tx, ty = smooth(0, 1, fx - ix), smooth(0, 1, fy - iy)
    h = lambda i, j: H((i * 7919 + j * 104729) & 0x7FFFFFFF, seed)
    a, b, c, d = h(ix, iy), h(ix + 1, iy), h(ix, iy + 1), h(ix + 1, iy + 1)
    return (a + (b - a) * tx) * (1 - ty) + (c + (d - c) * tx) * ty

def weathered(src, y0):
    """The stone with the sea on it (heights over the sea from y0): darker and greener the deeper it lies, a band of weed at
    the waterline; a coat of moss on what faces up, in patches as large as a room, and algae in runs down what is steep."""
    glow = set(GLOWS); up = [0.0] * len(src.v)
    for f in src.f:
        P = [Vector(src.v[i]) for i in f]; n = (P[1] - P[0]).cross(P[2] - P[0])
        for i in f: up[i] = n.z / n.length if n.length > 1e-9 else 0.0
    for i, c in enumerate(src.c):
        if c in glow: continue
        x, y, z = src.v[i][0], src.v[i][2], -src.v[i][1]; h = y0 + y
        coat = smooth(0.3, 0.75, up[i]) * smooth(0.36, 0.62, 0.7 * noise2(x + 0.4 * y, z - 0.4 * y, 77, 4.6) + 0.3 * noise2(x, z, 78, 1.3))
        run = smooth(0.55, 0.1, abs(up[i])) * smooth(0.5, 0.78, 0.75 * noise2(x * 1.3 + z * 1.1, y * 0.14, 79, 1.5) + 0.25 * noise2(x - z, y, 80, 2.4))
        c = mix(c, mix(MossD, MossDry, smooth(-1.0, 3.0, h)), max(0.8 * coat, 0.62 * run))
        c = mix(c, mix(dark(c, 0.35), Film, 0.35), smooth(0.0, -32.0, h) * 0.75)
        c = mix(c, Weed, 0.55 * smooth(-2.2, -0.8, h) * smooth(1.4, 0.2, h))
        src.c[i] = c

def overgrow(src, dst, y0, seed, thick=1.0, walked=False, under=None, wide=1.6):
    """Moss and algae over what src built (heights over the sea from y0): cushions on what faces up, the thickest along
    its rims, and hanging from the rims down the faces under them in ragged curtains; none over what is lit, less over the
    sea, a glowing anemone here and there. No two cushions stand in one cell (wide metres), so it costs what the surface is
    large, not how finely it is made. (walked: the court, the steps, the avenue: a few patches. under(p): in the ground.)"""
    glow = set(GLOWS) | {Eye, Tooth}
    key = lambda p: (round(p.x * 50), round(p.y * 50), round(p.z * 50))
    F, edges, lit = [], {}, []
    for f in src.f:
        P = [Vector((src.v[i][0], src.v[i][2], -src.v[i][1])) for i in f]
        if src.c[f[0]] in glow:
            lit.append((Vector((min(p.x for p in P), min(p.y for p in P), min(p.z for p in P))), Vector((max(p.x for p in P), max(p.y for p in P), max(p.z for p in P))))); continue
        n = (P[1] - P[0]).cross(P[2] - P[0]) if len(P) == 3 else (P[2] - P[0]).cross(P[3] - P[1])
        if n.length < 2e-4: continue
        area = n.length / 2; n.normalize(); F.append((P, n, area, sum(P, V(0, 0, 0)) / len(P)))
        for k in range(len(P)): edges.setdefault(tuple(sorted((key(P[k]), key(P[(k + 1) % len(P)])))), []).append(len(F) - 1)
    boxes = {}
    for lo, hi in lit:
        for ix in range(int(math.floor(lo.x - 0.5) // 2), int(math.floor(hi.x + 0.5) // 2) + 1):
            for iy in range(int(math.floor(lo.y - 0.5) // 2), int(math.floor(hi.y + 0.5) // 2) + 1):
                for iz in range(int(math.floor(lo.z - 0.5) // 2), int(math.floor(hi.z + 0.5) // 2) + 1): boxes.setdefault((ix, iy, iz), []).append((lo, hi))
    def by_lit(p, r):
        return any(lo.x - r < p.x < hi.x + r and lo.y - r < p.y < hi.y + r and lo.z - r < p.z < hi.z + r for lo, hi in boxes.get((int(p.x // 2), int(p.y // 2), int(p.z // 2)), ()))
    dry = lambda h: 1.0 - 0.5 * smooth(-0.5, 5.0, h)                      # (how much of it grows at a height)
    def colour(h, k, up):
        col = mix(MossL, Moss, H(seed, k + 1)) if up else mix(Moss, MossD, H(seed, k + 2))
        if H(seed, k + 3) < 0.16: col = Weed
        col = mix(col, MossDry, 0.62 * smooth(-1.0, 3.0, h))
        return mix(col, MossK, 0.5 * smooth(-8.0, -36.0, h))
    taken, hung = set(), set(); cell = lambda p, c: (math.floor(p.x / c), math.floor(p.y / c), math.floor(p.z / c)); k = 0
    def cushion(p, n, r):
        nonlocal k
        k += 1; c = cell(p, wide)
        if c in taken or H(seed, k) > dry(y0 + p.y) or by_lit(p, r * 0.7) or (under and under(p)): return False
        taken.add(c); ax = V(0, 1, 0).cross(n); ang = math.degrees(math.acos(max(-1.0, min(1.0, n.y))))
        with dst.push(tuple(p), axis=tuple(ax) if ax.length > 1e-6 else None, deg=ang):
            dst.lump((0, r * 0.04, 0), (r * 1.2, r * 0.42, r), colour(y0 + p.y, k, True), seed + k, detail=0, rough=0.25, shd=0.14, buried=lambda q: q.y < 0.0)
        if H(seed, k + 7) < 0.02 and y0 + p.y < -3: dst.lump(tuple(p + n * r * 0.55), (0.14, 0.14, 0.14), Glim, k, detail=0, rough=0.1, shd=0.0)
        return True
    def curtain(p, e, out, w, fall):
        """A ragged tongue of weed down a face from its rim at p: e along the rim, out off the face."""
        nonlocal k
        k += 1; c = cell(p, wide * 0.72)
        if c in hung or (under and under(p)) or H(seed, k + 5) > dry(y0 + p.y): return
        rows = 3 if fall > 1.4 else 2; ps = []
        for i in range(rows + 1):
            t = i / rows; q = p - V(0, fall * t, 0) + e * ((H(seed, k * 5 + i) - 0.5) * 0.35 * t); ww = w * (1.0 - 0.75 * t ** 1.5) * (0.85 + 0.3 * H(seed, k * 5 + i + 60)); bulge = 0.06 + 0.2 * w * math.sin(math.pi * min(1.0, 0.25 + t * 0.7))
            if by_lit(q, ww): break
            ps.append((q - e * ww + out * 0.03, q + out * bulge, q + e * ww + out * 0.03, colour(y0 + q.y, k + i, i == 0)))
        if len(ps) < 2: return
        hung.add(c)
        for (a0, m0, b0, c0), (a1, m1, b1, c1) in zip(ps, ps[1:]):
            c_ = mix(c0, c1, 0.5); dst.quad(a0, m0, m1, a1, c_); dst.quad(m0, b0, b1, m1, dark(c_, 0.12))
        a1, m1, b1, c1 = ps[-1]; dst.tri(a1, m1, b1, dark(c1, 0.1))
        tip = m1 - V(0, 0.5 * w, 0) - out * 0.05; dst.tri(a1, m1, tip, c1); dst.tri(m1, b1, tip, dark(c1, 0.12))
    for fi, (P, n, area, c) in enumerate(F):
        if abs(n.y) < 0.42 or area < 0.08: continue
        most = 1.05 * math.sqrt(area) + 0.08                                    # (no cushion much larger than what it lies on)
        down = up = False; nbs = []
        for j in range(len(P)):
            a, b = P[j], P[(j + 1) % len(P)]; nb = [g for g in edges[tuple(sorted((key(a), key(b))))] if g != fi]; nbs.append(nb)
            for g in nb:
                if F[g][3].y < (a.y + b.y) / 2 - 0.01: down = True
                elif F[g][3].y > (a.y + b.y) / 2 + 0.01: up = True
        if up and not down: continue                                            # (a face that looks down)
        if n.y < 0: n = -n
        for j in range(len(P)):
            a, b = P[j], P[(j + 1) % len(P)]; L = (b - a).length
            if L < 0.12 or abs(b.y - a.y) > 0.8 * L: continue
            if any(abs(F[g][1].dot(n)) > 0.8 for g in nbs[j]): continue           # (the face goes on)
            out = (a + b) / 2 - c; out.y = 0
            if out.length < 1e-6: continue
            out.normalize(); e = (b - a).normalized(); wall = any(abs(F[g][1].y) < 0.6 and F[g][3].y < (a.y + b.y) / 2 - 0.05 for g in nbs[j]); m = max(1, round(L / 1.1))
            hang = max([3.0 * ((a.y + b.y) / 2 - F[g][3].y) for g in nbs[j] if abs(F[g][1].y) < 0.6] + [0.0]); flush = bool(under and under((a + b) / 2 + out * 0.8 - V(0, 0.3, 0)))   # (level with the ground: no rim)
            for q in range(m):
                p = a + (b - a) * ((q + 0.2 + 0.6 * H(seed + fi, j * 7 + q)) / m); th = noise2(p.x + p.z * 0.7, p.y + p.z * 0.3, seed + 21, 3.4)
                if th < (0.7 if walked else 0.66 if flush else 0.62 - 0.3 * thick): continue
                r = min(most, (0.42 + 0.56 * H(seed, fi * 3 + q)) * (0.8 + 0.5 * th)); cushion(p - out * r * 0.3, n, r)
                if wall and not walked and noise2(p.x - p.z, p.y * 0.2, seed + 22, 1.9) > 0.62 - 0.27 * thick: curtain(p, e, out, min(most * 0.8, 0.4 + 0.42 * H(seed, fi + q)), min(0.6 + 1.6 * hang, 0.7 + 3.6 * noise2(p.x + p.z, p.y * 0.2, seed + 23, 1.5) ** 1.5))
        if area > 0.6:
            cnt = area * (0.03 if walked else 0.22) * thick; mm = int(cnt) + (1 if H(seed, fi) < cnt - int(cnt) else 0)
            for q in range(mm):
                r1, r2 = H(seed + fi, 2 * q + 1), H(seed + fi, 2 * q + 2); A, B, C = (P[0], P[1], P[2]) if len(P) == 3 or H(seed + fi, 2 * q + 3) < 0.5 else (P[0], P[2], P[3])
                if r1 + r2 > 1: r1, r2 = 1 - r1, 1 - r2
                p = A + (B - A) * r1 + (C - A) * r2
                if noise2(p.x, p.z, seed + 24, 3.2) > (0.62 if walked else 0.45): cushion(p, n, 0.45 + 0.5 * H(seed, fi + q * 3))
    return len(taken), len(hung)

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

def murk(sc, density=0.018):
    """The sea seen from under it: a blue-green haze over everything under the surface."""
    me = bpy.data.meshes.new('Murk'); h = 300
    vs = [(x, y, z) for z in (-80, -0.02) for y in (-h, h) for x in (-h, h)]
    me.from_pydata(vs, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)])
    ob = bpy.data.objects.new('Murk', me); sc.collection.objects.link(ob)
    m = bpy.data.materials.new('NagaMurk'); m.use_nodes = True; nt = m.node_tree
    for q in list(nt.nodes):
        if q.type == 'BSDF_PRINCIPLED': nt.nodes.remove(q)
    out = next(q for q in nt.nodes if q.type == 'OUTPUT_MATERIAL'); vol = nt.nodes.new('ShaderNodeVolumePrincipled')
    vol.inputs['Color'].default_value = (0.1, 0.55, 0.55, 1); vol.inputs['Density'].default_value = density
    nt.links.new(vol.outputs[0], out.inputs['Volume']); me.materials.append(m)

UNDER = ('front', 'maw', 'door', 'guard', 'avenue', 'fortress', 'ward', 'corner')

def build():
    sc = sketch_scene('Naga', (300, 300, 300), (0.2, 0.35, 0.4), 'NagaFloor')
    if GROUND: bpy.data.objects.remove(next(o for o in sc.objects if o.name.startswith('VegGround')))
    G = Ground(GROUND) if GROUND else None
    PL = json.load(open(PLAN)) if PLAN else None
    if G: G.build(sc)
    if VIEW not in UNDER: sea(sc)
    else: murk(sc, 0.007 if VIEW == 'fortress' else 0.018)
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.data.energy = 3.2; sun.data.color = (1, 0.92, 0.82); sun.rotation_euler = (math.radians(55), 0, math.radians(-40))
    bg = next(q for q in sc.world.node_tree.nodes if q.type == 'BACKGROUND'); bg.inputs[0].default_value = (0.55, 0.75, 0.95, 1); bg.inputs[1].default_value = 0.9
    if VIEW in UNDER: bg.inputs[0].default_value = (0.08, 0.35, 0.4, 1); sun.data.energy = 2.0
    total = 0
    mossed = 0
    def put(name, f, x=0, y=0, z=0, yaw=0):
        nonlocal total, mossed
        b = FB()
        with b.push((0, 0, 0), yaw=yaw): f(b)
        weathered(b, y)
        ob = b.build(name, x, z, sc); ob.location.z = y; glowing(ob, 4.0)
        t = sum(len(p.vertices) - 2 for p in ob.data.polygons); total += t
        if MOSS:
            m = FB(); overgrow(b, m, y, 900 + len(name) * 13 + int(x * 7 + z * 3), {'serpent': 0.6, 'hood': 0.6, 'cobra': 0.6, 'guardian': 0.5, 'great': 0.8, 'tower': 0.8}.get(name.rstrip('0123456789-'), 1.0), name in ('court', 'steps', 'avenue'),
                         (lambda p: y + p.y < G.at(x + p.x * math.cos(math.radians(yaw)) + p.z * math.sin(math.radians(yaw)), z - p.x * math.sin(math.radians(yaw)) + p.z * math.cos(math.radians(yaw))) - 0.15) if G and name not in ('court', 'steps', 'avenue') else None, {'serpent': 1.9, 'hood': 1.8, 'great': 1.9}.get(name, 1.6))
            if m.f:
                mo = m.build(name + '_moss', x, z, sc); mo.location.z = y; glowing(mo, 4.0); mt = len(m.f); mossed += mt; total += mt
                MOSSES[name.rstrip('0123456789-')] = MOSSES.get(name.rstrip('0123456789-'), 0) + mt
        print('%-12s %6d tris' % (name, t)); return ob
    at = lambda x, z: G.at(x, z) if G else (GROUND_Y if z > -COURT_DEEP else APRON)
    put('gatehouse', gatehouse, 0, GROUND_Y, 0); put('court', court); put('steps', steps); put('avenue', lambda b: avenue(b, at))
    for s in (-1, 1): put('guardian%d' % s, lambda b, s=s: (bastion(b, 5.2, (PL['guards'][(s + 1) // 2] if PL else -40.6) - GUARD_Y, 0.0, 70), guardian(b, s, 70 + s)), s * 14.6, GUARD_Y, -20.5)
    for i in range(COBRA_PAIRS):
        for s in (-1, 1):
            z = STAIR_FOOT - COBRA_FIRST - i * COBRA_APART; put('cobra', lambda b: cobra(b, 200 + i * 2 + s), s * COBRA_X, at(s * COBRA_X, z), z, s * 68)
    put('serpent', great_serpent); put('hood', hood)
    put('great', lambda b: naga_tower(b, 7.4, HIGH_WARD - 2, HIGH_WARD, 40.0, 300, 7, 16, 2.6), 0, 0, TOWER_Z)
    if PL:
        for i, (x, z, r, foot, base, top, tiers) in enumerate(PL['towers']): put('tower%d' % i, lambda b: naga_tower(b, r, foot, base, top, 100 + i * 40, tiers), x, 0, z)
        for i, (x0, z0, x1, z1, nx, nz, foot, y, high) in enumerate(PL['walls']):
            put('wall%d' % i, lambda b: ward_wall(b, math.hypot(x1 - x0, z1 - z0), foot, y, high, 400 + i), x0, 0, z0, yaw_out(nx, nz))
        for i, (x, z, hl, hd, y, wall, roof) in enumerate(PL['shrines']): put('shrine%d' % i, lambda b: shrine(b, hl, hd, wall, roof, 500 + i), x, y, z)
    # (a diver before the gate, for the size)
    f = FB(); f.capsule((2.0, GROUND_Y + 1.35, -8), (2.0, GROUND_Y + 2.1, -8), 0.2, hexc('#4f7fd0'), 10); f.sphere((2.0, GROUND_Y + 2.5, -8), 0.26, hexc('#f2c9a0'), 8, 12); f.build('figure', 0, 0, sc)
    print('moss', mossed, 'in all', total, sorted(MOSSES.items(), key=lambda kv: -kv[1]))
    G_ = GROUND_Y
    views = {'front': ((0, G_ + 7, 0), (0, G_ + 5.5, -42), 26), 'door': ((0, G_ + 4.5, 0), (4.5, G_ + 3.0, -17), 24),
             'guard': ((9.6, G_ + 4, -9), (3, G_ + 3.5, -22), 32), 'avenue': ((0, APRON + 6, -40), (12, APRON + 4, -84), 24),
             'fortress': ((0, -20, 20), (-14, APRON + 6, -95), 26), 'ward': ((-28, -24, 8), (-6, -22, -14), 30),
             'surface': ((0, 24, 30), (16, 3, -120), 26), 'quarter': ((0, 12, 24), (95, 40, -125), 28), 'far': ((0, 26, 40), (130, 18, -330), 45),
             'maw': ((0, G_ + 11, 0), (4, G_ + 2, -33), 20), 'colossus': ((0, 34, 50), (-46, 20, -40), 24),
             'island': ((0, 10, 20), (-120, 62, -90), 28), 'corner': ((-14, -30, -16), (-4, -26, -36), 30), 'keep': ((0, 14, 46), (-40, 8, 4), 30), 'top': ((0, 0, 20), (60, 160, -140), 28)}
    look, eye, lens = views[VIEW]
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; cam.clip_end = 3000; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((look[0], -look[2], look[1])), Vector((eye[0], -eye[2], eye[1]))
    co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()
    if ARG:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
        sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.2
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
        sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)

if not globals().get('NAGA_LIB'): build()          # (nereids.py execs this file for its helpers, the ground and the views)
