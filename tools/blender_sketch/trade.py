# What trading looks like (Scripts/Trade/TradeMeshes.cs): the traders' wagons and the things one picks up to sell. A
# wagon is a little shop on wheels: a bed on two pairs of spoked wheels, a board wall behind, an arched canvas in stripes
# with a scalloped edge, goods on a stepped shelf in front, a shaft to pull it by and a round sign on an iron bracket.
# The grocer's is green, with crates of apples, cabbages and pumpkins (and snow on the canvas: they stand in the north);
# the jeweller's is plum, the shelf draped in velvet, with pearls in scallop shells, a necklace on a stand and scales.
# The finds: a ripe (red) cabbage, a ripe pumpkin, an apple, an oyster on its stone (shut, and gaping with its pearl), and what
# goes into the bag from it: a piece of mother-of-pearl, a pearl. And a coin.
# Game metres, y up, a wagon's front is -Z. It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/trade.py -- out.png grocer|jeweller|finds|field samples width height
import sys, os, math
ARG = sys.argv[sys.argv.index('--') + 1:]
OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'faceted.py').read())
tau = math.tau
def D(a): return Vector((math.cos(a), 0, math.sin(a)))

Wood, WoodD, WoodL, Iron = P.Wood, P.WoodDark, P.WoodLight, P.Iron
CabD = hexc('#4f9a4a')
RedLeaf, RedD, Red, RedL, RedV = hexc('#5f8a78'), hexc('#5d3a78'), hexc('#8e4a94'), hexc('#b76bb0'), hexc('#e3b4d8')
Pump, PumpD, Stem = hexc('#f08a2c'), hexc('#d66a1c'), hexc('#6b8a3a')
AppleR, AppleL, Leaf = hexc('#e0453a'), hexc('#f2b04a'), hexc('#5fae4b')
ShellO, ShellD, NacreA, NacreB, NacreC = hexc('#8f8a92'), hexc('#5f5a68'), hexc('#f6e6ea'), hexc('#bfe3e0'), hexc('#d9c4ea')
PearlC, Gold, GoldD = hexc('#fffaf2'), hexc('#f2c14e'), hexc('#c98f2c')
Rock, Weed = hexc('#7f9197'), hexc('#6f9a78')
Snow = hexc('#f4f8fc')

# ---------------------------------------------------------------- the finds
def cabbage(b, c=(0, 0, 0), s=1.0, seed=1, leaves=True):
    """The ripe one is red, so it stands out between the green ones of its row from across the field (view: field)."""
    b.push(c); b.stack[-1] = b.xf @ Matrix.Scale(s, 4)
    if leaves:
        b.petals((0, 0.02, 0), 0.42, 6, RedLeaf, None, 0.30, 0.2, 1.15)
        b.petals((0, 0.05, 0), 0.34, 6, RedD, None, 0.62, 0.75, 1.15)
    b.petals((0, 0.07, 0), 0.26, 5, Red, None, 1.05, 0.3, 1.2)
    b.lump((0, 0.19, 0), (0.19, 0.17, 0.19), mix(Red, RedL, 0.5), seed, 1, 0.09)
    b.lump((0.01, 0.30, 0), (0.11, 0.07, 0.10), RedV, seed + 1, 0, 0.1)
    b.pop()

def field_cabbage(b, c, seed):
    """One of the field's own (vegetation.py: cabbage)."""
    b.push(c); g, d = hexc('#9ccc65'), hexc('#6fa64a')
    b.petals((0, 0.03, 0), 0.34, 5, d, None, 0.35, seed * 0.7, 1.15); b.petals((0, 0.06, 0), 0.26, 5, light(d, 0.08), None, 0.7, seed * 0.7 + 0.6, 1.1)
    b.lump((0, 0.17, 0), (0.17, 0.15, 0.17), g, seed, 1, 0.12); b.lump((0, 0.27, 0), (0.09, 0.06, 0.09), light(g, 0.12), seed + 1, 0, 0.1)
    b.pop()

def field_pumpkin(b, c, seed):
    """One of the field's own, still green (vegetation.py: pumpkin)."""
    b.push(c); s = (0.85 + 0.35 * H(seed, 5)) * 0.8; g = light(hexc('#6fa03c'), 0.06 * H(seed, 6))
    prof = [(0.0, 0.0), (0.16 * s, 0.01 * s), (0.26 * s, 0.1 * s), (0.27 * s, 0.2 * s), (0.2 * s, 0.3 * s), (0.05 * s, 0.33 * s), (0, 0.31 * s)]
    b.turned((0, 0, 0), prof, g, 10, seed, lambda i: dark(g, 0.1) if i < 2 else g, lambda j: 1 if j % 2 == 0 else 0.86)
    b.limb([(0, 0.3 * s, 0), (0.02, 0.38 * s, 0.01), (0.07, 0.43 * s, 0.03)], [0.04, 0.03, 0.022], Stem, 5, seed)
    for i in range(3): a = i * 2.1 + seed; b.blade(D(a) * 0.2 + UP * 0.02, D(a) * 0.58 + UP * 0.05, 0.15, CabD, 0.3, 2, None, 0.2)
    b.pop()

def field(b):
    """Rows of a field with ripe ones in it: can one see which to go for?"""
    ripe = {(2, 5), (8, 3), (10, 8), (7, 13), (3, 12)}
    for i in range(12):
        for j in range(18):
            at = ((i - 5.5) * 0.95 + 0.1 * H(i * 40 + j, 1), 0, j * 0.7 + 0.1 * H(i * 40 + j, 2))
            if i < 5:   # pumpkins on one side
                if j % 2: continue
                at = ((i - 4.4) * 1.5 - 0.6, 0, j * 0.65)
                pumpkin(b, at, 1.5) if (i, j) in ((3, 4), (1, 8), (4, 12)) else field_pumpkin(b, at, i * 40 + j)
            elif (i, j) in ripe: cabbage(b, at, 1.45)
            else: field_cabbage(b, at, i * 40 + j)

def pumpkin(b, c=(0, 0, 0), s=1.0, seed=3, leaves=True):
    b.push(c); b.stack[-1] = b.xf @ Matrix.Scale(s, 4)
    prof = [(0, 0), (0.18, 0.01), (0.30, 0.10), (0.32, 0.21), (0.25, 0.33), (0.08, 0.37), (0, 0.34)]
    b.turned((0, 0, 0), prof, Pump, 12, seed, lambda i: PumpD if i < 2 else Pump, lambda j: 1 if j % 2 == 0 else 0.86)
    b.limb([(0, 0.33, 0), (0.02, 0.43, 0.01), (0.09, 0.50, 0.03)], [0.05, 0.035, 0.028], Stem, 5, seed, None, light(Stem, 0.3))
    if leaves:
        for i in range(3):
            a = i * 2.1 + 0.4; b.blade(D(a) * 0.22 + UP * 0.02, D(a) * 0.6 + UP * 0.06, 0.16, CabD, 0.3, 2, None, 0.2)
        t = [Vector((0.06, 0.4, 0)) + D(1.2 + k * 0.9) * (0.05 + 0.012 * k) + UP * (0.02 - 0.012 * k) for k in range(8)]
        b.limb(t, [0.012] * 7 + [0.004], Stem, 4, seed)
    b.pop()

def apple(b, c=(0, 0, 0), s=1.0, seed=5):
    b.push(c); b.stack[-1] = b.xf @ Matrix.Scale(s, 4)
    prof = [(0.0, 0.012), (0.045, 0), (0.092, 0.035), (0.105, 0.085), (0.085, 0.135), (0.045, 0.15), (0.0, 0.125)]
    b.turned((0, 0, 0), prof, AppleR, 9, seed, lambda i: mix(AppleR, AppleL, 0.5 if i < 2 else 0.0))
    b.limb([(0, 0.125, 0), (0.008, 0.185, 0.004)], [0.009, 0.012], WoodD, 4, seed)
    b.blade((0.006, 0.16, 0), (0.09, 0.19, 0.03), 0.028, Leaf, 0.2, 2, None, 0.2)
    b.pop()

OR, OFAN = 0.19, 1.45
def ovalve(u, v, inner, seed):
    """A point of an oyster's shell, the hinge at the origin, opening along -Z: rough outside, smooth inside."""
    a = u * OFAN; rad = OR * v * (1.12 - 0.22 * u * u + 0.10 * math.sin(u * 5.1 + 0.8))
    y = -0.062 * math.sin(math.pi * v ** 0.7) * (1 - 0.3 * u * u)
    if inner: y = y * 0.72 + 0.008 * (1 - v)
    else: y += 0.016 * math.sin(v * 17 + u * 3) * v
    return Vector((math.sin(a) * rad, y, -math.cos(a) * rad))
def oshell(b, seed):
    U, V_ = 10, 5
    for inner in (False, True):
        for j in range(V_):
            for i in range(U):
                u = (i + 0.5) / U * 2 - 1; v = (j + 0.5) / V_
                if inner: col = mix(mix(NacreC, NacreA, v), NacreB, 0.5 + 0.5 * math.sin(u * 4 + v * 5))
                else: col = mix(ShellD, ShellO, 0.3 + 0.7 * (j % 2))
                col = shade(col, (H(seed, j * 41 + i + (900 if inner else 0)) - 0.5) * (0.05 if inner else 0.14))
                q = lambda di, dj: ovalve((i + di) / U * 2 - 1, (j + dj) / V_, inner, seed)
                b.tri(q(0, 0), q(1, 0), q(1, 1), col); b.tri(q(0, 0), q(1, 1), q(0, 1), col)
    for i in range(U):
        u0, u1 = i / U * 2 - 1, (i + 1) / U * 2 - 1; p = [ovalve(u0, 1, False, seed), ovalve(u1, 1, False, seed), ovalve(u1, 1, True, seed), ovalve(u0, 1, True, seed)]
        b.tri(p[0], p[1], p[2], NacreA); b.tri(p[0], p[2], p[3], NacreA)

def pearl(b, c, r, seed=9): b.ellipsoid(c, (r, r, r), PearlC, 10, 16)

def oyster(b, c=(0, 0, 0), gape=0.16, with_pearl=False, seed=21):
    """On its stone: the lower shell, the upper one hinged up by `gape` (radians), the soft mantle, the pearl."""
    b.push(c)
    b.lump((0, 0.05, 0.02), (0.27, 0.11, 0.23), Rock, seed, 1, 0.2, 0.12, lambda n: Weed if n.y > 0.75 else Rock)
    b.push((0, 0.205, 0.10), 18)
    oshell(b, seed)
    b.lump((0, -0.028, -0.10), (0.085, 0.018, 0.07), hexc('#e7b9b4'), seed + 4, 1, 0.1)
    if with_pearl: pearl(b, (0.0, 0.012, -0.115), 0.034)
    b.stack.append(b.xf @ Matrix.Translation((0, 0.006, 0)) @ Matrix.Rotation(gape, 4, 'X') @ Matrix.Scale(-1, 4, (0, 1, 0)))
    oshell(b, seed + 1); b.stack.pop(); b.pop(); b.pop()

def nacre(b, c=(0, 0, 0), s=1.0):
    """A piece of mother-of-pearl: an oyster's shell standing on its edge, its pearly side to the front."""
    b.push(c); b.stack[-1] = b.xf @ Matrix.Scale(s, 4) @ Matrix.Rotation(math.pi, 4, 'Y') @ Matrix.Rotation(math.radians(72), 4, 'X')
    oshell(b, 33); b.pop()

def coin(b, c=(0, 0, 0), s=1.0, axis='y'):
    b.push(c); b.stack[-1] = b.xf @ Matrix.Scale(s, 4)
    b.lathe((0, 0, 0), [(0, 0), (0.12, 0), (0.13, 0.008), (0.13, 0.022), (0.12, 0.03), (0.105, 0.03), (0.10, 0.024), (0, 0.024)], Gold, 20)
    for k in range(5): b.blade(Vector((0, 0.026, 0)) + D(tau * k / 5) * 0.012, D(tau * k / 5) * 0.075 + UP * 0.026, 0.016, GoldD, 0.02, 2, GoldD, 0.1)
    b.pop()

# ---------------------------------------------------------------- the wagon
L, BEDY, BACKZ, FRONTZ = 2.5, 0.66, 0.56, -0.5        # its length, the bed's height, the back wall, the front edge
def wheel(b, x, z, r=0.44):
    b.push((x, r, z))
    n = 16; ri = r - 0.095; hz = 0.0425
    for i in range(n):                                                                             # the rim, mitred felloes
        c = Wood if i % 2 else dark(Wood, 0.07); q = lambda k, rr, z: V(math.cos(tau * k / n) * rr, math.sin(tau * k / n) * rr, z)
        for z in (-hz, hz): b.quad(q(i, ri, z), q(i + 1, ri, z), q(i + 1, r, z), q(i, r, z), c)
        b.quad(q(i, r, -hz), q(i + 1, r, -hz), q(i + 1, r, hz), q(i, r, hz), dark(Iron, 0.1)); b.quad(q(i, ri, -hz), q(i + 1, ri, -hz), q(i + 1, ri, hz), q(i, ri, hz), dark(c, 0.15))
    for i in range(7):
        a = tau * i / 7 + 0.2; b.beam((0, 0, 0), (math.cos(a) * (r - 0.06), math.sin(a) * (r - 0.06), 0), 0.05, 0.045, WoodL)
    b.cyl((0, 0, -0.08), (0, 0, 0.08), 0.085, 0.085, WoodD, 10); b.cyl((0, 0, -0.105), (0, 0, -0.08), 0.04, 0.05, Iron, 8)
    b.pop()

def wagon(b, c1, c2, trim, snow=False):
    x1 = L / 2
    for sx in (-1, 1):
        for z in (FRONTZ - 0.06, BACKZ + 0.1): wheel(b, sx * 0.82, z)
        b.beam((sx * 0.82, 0.44, FRONTZ), (sx * 0.82, 0.44, BACKZ + 0.1), 0.08, 0.08, WoodD)
        b.round_box((sx * 0.82, 0.55, 0.03), (0.14, 0.16, 0.9), 0.02, WoodD, 2)
    b.round_box((0, BEDY, 0.03), (L, 0.12, 1.16), 0.035, Wood, 2)                                     # the bed
    for i in range(6):                                                                             # its front, painted boards
        b.round_box((-x1 + L / 12 + i * L / 6, BEDY + 0.17, FRONTZ - 0.035), (L / 6 - 0.012, 0.27, 0.05), 0.015, trim if i % 2 else light(trim, 0.12), 2)
    b.round_box((0, BEDY + 0.33, FRONTZ - 0.04), (L + 0.12, 0.06, 0.14), 0.025, WoodL, 2)            # the counter's lip
    for i in range(8):                                                                             # the back wall
        b.round_box((-x1 + L / 16 + i * L / 8, 1.37, BACKZ), (L / 8 - 0.008, 1.35, 0.05), 0.015, shade(Wood, (H(51, i) - 0.5) * 0.14), 1)
    b.round_box((0, BEDY + 0.2, -0.22), (L - 0.06, 0.3, 0.52), 0.02, Wood, 2)                         # the stepped shelf
    b.round_box((0, BEDY + 0.36, 0.28), (L - 0.06, 0.62, 0.5), 0.02, dark(Wood, 0.08), 2)
    for sx in (-1, 1):                                                                             # the posts and hoops
        b.round_box((sx * (x1 - 0.02), 1.38, FRONTZ + 0.02), (0.1, 1.4, 0.1), 0.03, WoodD, 2)
        b.round_box((sx * (x1 - 0.02), 1.38, BACKZ), (0.1, 1.4, 0.1), 0.03, WoodD, 2)
        b.beam((sx * (x1 - 0.02), 1.05, FRONTZ), (sx * (x1 - 0.02), 1.05, BACKZ), 0.05, 0.09, WoodD)
    # the canvas: an arch over z, striped along x, its front edge low and scalloped
    z0, z1, top, n, arc = FRONTZ - 0.32, BACKZ + 0.16, 0.5, 8, 8
    half = (z1 - z0) / 2; zc = (z0 + z1) / 2; ey = 1.95; sw = (L + 0.3) / n
    def cv(t, o): a = math.pi * t; return (zc - math.cos(a) * (half + o), ey + math.sin(a) * (top + o))
    for i in range(n):
        xa = -(L + 0.3) / 2 + i * sw; xb = xa + sw; col = c1 if i % 2 == 0 else c2
        for k in range(arc):
            (za, ya), (zb, yb) = cv(k / arc, 0.02), cv((k + 1) / arc, 0.02); (zc_, yc), (zd, yd) = cv(k / arc, -0.03), cv((k + 1) / arc, -0.03)
            cc = shade(col, (H(61, i * 9 + k) - 0.5) * 0.04); sag = -0.02
            b.quad(V(xa, ya, za), V(xb, ya, za), V(xb, yb, zb), V(xa, yb, zb), cc); b.quad(V(xa, yc, zc_), V(xb, yc, zc_), V(xb, yd, zd), V(xa, yd, zd), dark(cc, 0.12))
        for zz in (z0 - 0.0, z1 + 0.0):
            b.push(((xa + xb) / 2, ey + 0.01, zz), axis=(0, 0, 1), deg=180); b.ellipsoid((0, 0, 0), (sw / 2, 0.15, 0.028), col, 4, 12, 0.0); b.pop()
    for sx in (-1, 1):                                                                             # the arch's ends
        for k in range(arc):
            (za, ya), (zb, yb) = cv(k / arc, 0.035), cv((k + 1) / arc, 0.035); x = sx * (L + 0.3) / 2
            b.beam((x, ya, za), (x, yb, zb), 0.06, 0.06, WoodL)
    if snow:
        for i in range(9):
            x = -1.2 + i * 0.3; b.lump((x, ey + top + 0.0, zc + (H(71, i) - 0.5) * 0.15), (0.25, 0.1 + 0.04 * H(72, i), 0.40), Snow, 73 + i, 1, 0.14)
    for z in (-0.22, 0.28):                                                                        # the shafts to pull it by
        b.limb([(x1 - 0.1, BEDY, z), (x1 + 0.45, BEDY - 0.18, z * 0.9), (x1 + 1.0, 0.05, z * 0.8)], [0.045, 0.042, 0.036], WoodL, 6, 81, None, WoodL)
    b.beam((x1 + 0.72, 0.33, -0.2), (x1 + 0.72, 0.33, 0.25), 0.05, 0.05, WoodD)

def sign(b, paint, emblem):
    """The round sign on its bracket, at the front's left corner, turned to whoever comes walking."""
    x, z = -L / 2 + 0.0, FRONTZ - 0.03
    b.beam((x, 1.78, z), (x - 0.62, 1.78, z - 0.0), 0.035, 0.035, Iron); b.beam((x, 1.5, z), (x - 0.3, 1.77, z), 0.025, 0.025, Iron)
    for dx in (-0.22, -0.5): b.beam((x + dx, 1.77, z), (x + dx, 1.65, z), 0.014, 0.014, Iron)
    b.push((x - 0.36, 1.42, z)); b.cyl((0, 0, -0.03), (0, 0, 0.03), 0.27, 0.27, WoodD, 18); b.cyl((0, 0, -0.04), (0, 0, 0.04), 0.23, 0.23, paint, 18)
    for s in (-1, 1): b.push((0, 0, 0), 0 if s < 0 else 180); emblem(b); b.pop()
    b.pop()

def crate(b, x, y, z, w=0.62, d=0.4):
    b.round_box((x, y + 0.02, z), (w, 0.04, d), 0.01, WoodL, 1)
    for s in (-1, 1):
        b.round_box((x, y + 0.09, z + s * d / 2), (w, 0.14, 0.03), 0.01, WoodL, 1); b.round_box((x + s * w / 2, y + 0.09, z), (0.03, 0.14, d), 0.01, dark(WoodL, 0.08), 1)

def lantern(b, at):
    x, y, z = at; b.beam((x, y + 0.34, z), (x, y + 0.2, z), 0.014, 0.014, Iron)
    b.cyl((x, y, z), (x, y + 0.03, z), 0.08, 0.08, Iron, 8); b.cyl((x, y + 0.03, z), (x, y + 0.17, z), 0.06, 0.06, P.Glass, 8); b.cyl((x, y + 0.17, z), (x, y + 0.23, z), 0.09, 0.02, Iron, 8)

def grocer(b):
    wagon(b, hexc('#5c9c58'), hexc('#fbf3e0'), hexc('#4f8a56'), True)
    lo, hi = BEDY + 0.35, BEDY + 0.67
    crate(b, -0.82, lo, -0.22); crate(b, 0.02, lo, -0.22); crate(b, 0.84, lo, -0.22)
    for i in range(12): apple(b, (-1.02 + (i % 4) * 0.135 + 0.03 * (i // 8), lo + 0.06 + 0.1 * (i // 8), -0.32 + (i // 4 % 2) * 0.17), 0.78, 101 + i)
    for i in range(3): cabbage(b, (-0.17 + i * 0.19, lo + 0.02, -0.22 + (0.05 if i % 2 else -0.03)), 0.62, 120 + i, False)
    for i in range(8): b.limb([(0.6 + i * 0.065, lo + 0.1, -0.34), (0.6 + i * 0.065, lo + 0.13, -0.14)], [0.026, 0.006], hexc('#f08a3c'), 6, 130 + i, hexc('#f08a3c')); b.blade((0.6 + i * 0.065, lo + 0.1, -0.35), (0.6 + i * 0.065 + 0.02, lo + 0.2, -0.43), 0.022, Leaf, 0.1, 2)
    pumpkin(b, (-0.75, hi, 0.26), 0.85, 141, False); pumpkin(b, (-0.22, hi, 0.3), 0.62, 142, False)
    for i in range(3): b.lathe((0.3 + i * 0.24, hi, 0.28), [(0, 0), (0.085, 0), (0.1, 0.03), (0.1, 0.17), (0.07, 0.2), (0.08, 0.22), (0, 0.23)], [hexc('#f2b640'), hexc('#c0453a'), hexc('#f2b640')][i], 12); b.cyl((0.3 + i * 0.24, hi + 0.21, 0.28), (0.3 + i * 0.24, hi + 0.25, 0.28), 0.085, 0.07, hexc('#fbf3e0'), 10)
    pumpkin(b, (-1.62, 0, -0.35), 1.15, 151, False); pumpkin(b, (-1.98, 0, 0.1), 0.85, 152, False)      # on the ground beside it
    b.lump((1.05, hi + 0.12, 0.28), (0.15, 0.17, 0.14), hexc('#d9c9a0'), 160, 1, 0.08)                  # a sack
    def em(b): b.push((0, -0.12, -0.05)); b.stack[-1] = b.xf @ Matrix.Scale(0.35, 4, (0, 0, 1)); cabbage(b, (0, 0, 0), 0.62, 170, False); b.pop()
    sign(b, hexc('#fbf3e0'), em); lantern(b, (1.0, 1.56, FRONTZ - 0.1))

def necklace(b, x, y, z):
    b.lathe((x, y, z), [(0, 0), (0.1, 0), (0.1, 0.02), (0.035, 0.05), (0.04, 0.1), (0.13, 0.2), (0.12, 0.26), (0.05, 0.31), (0.045, 0.39), (0, 0.4)], hexc('#3a2a55'), 14, 0.6)
    for k in range(13):
        t = k / 12 * 2 - 1; b.sphere((x + t * 0.105, y + 0.17 + 0.12 * t * t, z - 0.078 + 0.045 * abs(t)), 0.019 if abs(t) > 0.1 else 0.028, PearlC, 6, 8)

def scallop(b, x, y, z, r, col):
    n = 10; hinge = V(x, y + 0.01, z + r * 0.8)
    for i in range(n):
        a0, a1 = (i / n - 0.5) * 2.6, ((i + 1) / n - 0.5) * 2.6; f = lambda a, t, k: hinge + V(math.sin(a) * r * t, (0.3 * r * t * t) + (0.008 if k % 2 else 0), -math.cos(a) * r * 1.2 * t)
        for t0, t1 in ((0, 0.6), (0.6, 1)): 
            p = [f(a0, t0, i), f(a1, t0, i + 1), f(a1, t1, i + 1), f(a0, t1, i)]; b.quad(*p, col if i % 2 else light(col, 0.15))

def jeweller(b):
    plum, cream = hexc('#7a4a8c'), hexc('#f6e8d8'); velvet = hexc('#4a2f6b')
    wagon(b, plum, cream, hexc('#6a4080'))
    lo, hi = BEDY + 0.35, BEDY + 0.67
    b.round_box((0, lo + 0.012, -0.24), (2.3, 0.03, 0.54), 0.012, velvet, 1); b.round_box((0, hi + 0.012, 0.28), (2.3, 0.03, 0.46), 0.012, velvet, 1)
    for i in range(9):                                                                                # the velvet hangs over the lip in points
        x = -1.02 + i * 0.255; b.quad(V(x - 0.13, lo + 0.03, FRONTZ - 0.12), V(x + 0.13, lo + 0.03, FRONTZ - 0.12), V(x + 0.02, lo - 0.17, FRONTZ - 0.125), V(x - 0.02, lo - 0.17, FRONTZ - 0.125), velvet); b.sphere((x, lo - 0.18, FRONTZ - 0.125), 0.016, Gold, 5, 8)
    b.round_box((0, lo + 0.02, FRONTZ - 0.04), (2.3, 0.025, 0.17), 0.01, velvet, 1)
    scallop(b, -0.82, lo + 0.03, -0.26, 0.2, hexc('#f7b5a6')); scallop(b, 0.8, lo + 0.03, -0.26, 0.2, hexc('#bfe3e0'))
    for k in range(5): pearl(b, (-0.82 + 0.07 * math.cos(k * 2.4) * (k > 0), lo + 0.075 + 0.02 * (k == 0), -0.29 + 0.07 * math.sin(k * 2.4) * (k > 0)), 0.032)
    for k in range(3): pearl(b, (0.76 + k * 0.05, lo + 0.08, -0.3 + 0.03 * (k % 2)), 0.026)
    nacre(b, (-0.36, lo + 0.03, -0.2), 1.1); nacre(b, (-0.12, lo + 0.03, -0.12), 0.9)
    b.cyl((0.32, lo + 0.03, -0.24), (0.32, lo + 0.05, -0.24), 0.11, 0.09, GoldD, 12); b.beam((0.32, lo + 0.05, -0.24), (0.32, lo + 0.36, -0.24), 0.025, 0.025, Gold); b.beam((0.12, lo + 0.35, -0.24), (0.52, lo + 0.35, -0.24), 0.02, 0.02, Gold)   # scales
    for sx in (-1, 1):
        for q in (-1, 1): b.beam((0.32 + sx * 0.2, lo + 0.35, -0.24), (0.32 + sx * 0.2 + q * 0.07, lo + 0.16, -0.24), 0.007, 0.007, Gold)
        b.lathe((0.32 + sx * 0.2, lo + 0.13, -0.24), [(0, 0), (0.06, 0.01), (0.085, 0.035), (0.075, 0.035), (0, 0.015)], Gold, 12)
    necklace(b, -0.55, hi + 0.03, 0.28); necklace(b, 0.6, hi + 0.03, 0.28)
    b.round_box((0.02, hi + 0.1, 0.28), (0.42, 0.15, 0.26), 0.03, hexc('#8a3f4f'), 2); b.round_box((0.02, hi + 0.2, 0.3), (0.43, 0.07, 0.27), 0.03, hexc('#8a3f4f'), 2); b.round_box((0.02, hi + 0.16, 0.14), (0.06, 0.07, 0.02), 0.008, Gold, 1)
    def em(b):
        g = hexc('#45c8d8'); pts = [(-0.15, 0.05), (-0.085, 0.13), (0.085, 0.13), (0.15, 0.05), (0, -0.15)]; z = -0.05
        c = Vector((0, 0.035, z - 0.045))
        for k in range(5):
            p, q = pts[k], pts[(k + 1) % 5]; b.tri(c, (p[0], p[1], z), (q[0], q[1], z), shade(g, [0.35, 0.55, 0.15, -0.15, -0.05][k]))
    sign(b, hexc('#fbf3e0'), em); lantern(b, (1.0, 1.56, FRONTZ - 0.1))

def figure(b, x, z):
    b.capsule((x, 0.35, z), (x, 0.85, z), 0.2, hexc('#7fb6e0'), 12); b.sphere((x, 1.3, z), 0.28, hexc('#f2c9a0'), 10, 14)

def view(sc, at, eye, lens=50):
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((at[0], -at[2], at[1])), Vector((eye[0], -eye[2], eye[1])); co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()

def build():
    sc = sketch_scene('Trade', (14, 14, 14), {'grocer': (0.86, 0.9, 0.95), 'jeweller': (0.45, 0.38, 0.29), 'field': (0.42, 0.25, 0.11)}.get(VIEW, (0.25, 0.5, 0.16)), 'TradeGround' + VIEW)
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.rotation_euler = (math.radians(48), 0, math.radians(200)); sun.data.energy = 3.2
    b = FB()
    if VIEW in ('grocer', 'jeweller'):
        (grocer if VIEW == 'grocer' else jeweller)(b); b.build(VIEW, 0, 0, sc); print(VIEW, len(b.f), 'faces')
        f = FB(); figure(f, 1.75, -1.0); f.build('figure', 0, 0, sc); view(sc, (0, 1.12, 0), (-2.2, 2.2, -6.0), 46)
    elif VIEW == 'field':
        field(b); b.build('field', 0, 0, sc); view(sc, (0, 0, 4.2), (0, 3.6, -6.5), 34)
    else:
        row = [(lambda b: cabbage(b), -1.9), (lambda b: pumpkin(b), -1.0), (lambda b: apple(b, (0, 0, 0), 1.6), -0.36), (lambda b: oyster(b, (0, 0, 0), 0.14), 0.16), (lambda b: oyster(b, (0, 0, 0), 0.95, True), 0.82),
               (lambda b: nacre(b, (0, 0, 0), 1.2), 1.36), (lambda b: pearl(b, (0, 0.09, 0), 0.09), 1.7), (lambda b: (b.stack.append(Matrix.Translation((0, 0.2, 0)) @ Matrix.Rotation(math.radians(-70), 4, 'X') @ Matrix.Scale(1.5, 4)), coin(b), b.stack.pop()), 2.08)]
        for k, (fn, x) in enumerate(row):
            b = FB(); fn(b); b.build('find%d' % k, -x, 0, sc); print('find', k, len(b.f))
        view(sc, (-0.1, 0.16, 0), (-0.1, 1.35, -4.4), 34)
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True
    sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.35
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
    sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)

build()
