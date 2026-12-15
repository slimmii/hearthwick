# What trading looks like (Scripts/Trade/TradeMeshes.cs): the traders' wagons and the things one picks up to sell. A
# wagon is a little shop on wheels: a bed on two pairs of spoked wheels, a board wall behind, an arched canvas in stripes
# with a scalloped edge, goods on a stepped shelf in front, a shaft to pull it by and a round sign on an iron bracket.
# The grocer's is green, with crates of apples, cabbages and pumpkins (and snow on the canvas: they stand in the north);
# the jeweller's is plum, the shelf draped in velvet, with pearls in scallop shells, a necklace on a stand and scales.
# The finds: a ripe (red) cabbage, a ripe pumpkin, an apple, an oyster on its stone (shut, and gaping with its pearl), and what
# goes into the bag from it: a piece of mother-of-pearl, a pearl. And a coin. Then what is found elsewhere (view wild: as it
# stands in the world; more: as it goes into the bag): beans, honey, lavender, blackberries, mushrooms, cockles, a black
# pearl in its clam, winterberries, a glow crystal, edelweiss; and the innkeeper's, the ship's merchant's and the
# apothecary's wagon.
# Game metres, y up, a wagon's front is -Z. It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/trade.py -- out.png grocer|jeweller|innkeeper|merchant|apothecary|finds|more|wild|field|notice samples width height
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


# ---------------------------------------------------------------- the finds of step two
BeanPod, BeanCream, BeanLeaf = hexc('#d8456f'), hexc('#f6d9c8'), hexc('#4f9a4a')
Honey_, HoneyD, Crock, CrockD, Comb = hexc('#f5a91e'), hexc('#d9820f'), hexc('#c98a5a'), hexc('#8f5a3a'), hexc('#ffd257')
LavA, LavB, LavLeaf, Ribbon = hexc('#6a3fd0'), hexc('#b58cf2'), hexc('#8fae92'), hexc('#e0453a')
Cane, BrLeaf, BrLeafL, BerryK, BerryP, BerryR = hexc('#8a4a4a'), hexc('#3d7a3f'), hexc('#5a9a4b'), hexc('#2e1f45'), hexc('#54366e'), hexc('#c93a52')
Chant, ChantD, ChantL = hexc('#f7a823'), hexc('#dd7f16'), hexc('#ffd071')
CockA, CockB, CockC = hexc('#fff3e2'), hexc('#d9744a'), hexc('#f2b48c')
ClamO, ClamI, ClamLip, BPearl, BPearlG, BPearlM = hexc('#8c8794'), hexc('#efe3ee'), hexc('#5a53c4'), hexc('#3b3f55'), hexc('#4f8f86'), hexc('#8a5a8e')
Twig, WBerry, WBerryL = hexc('#5f4538'), hexc('#f0402c'), hexc('#ff7a4a')
Amber, AmberL, AmberD = hexc('#ffb52e'), hexc('#ffe9a0'), hexc('#f07f1e')
Wool, WoolD, EdLeaf, EdHeart, Moss = hexc('#ffffff'), hexc('#d8e2d6'), hexc('#8fb08a'), hexc('#f2c33c'), hexc('#5f8f55')

def pod(b, a, c, seed, w=0.02):
    """A speckled bean pod hanging from a: pink with cream flecks, its beans showing as bumps."""
    a, c = Vector(a), Vector(c); m = (a + c) * 0.5 + Vector((0.012, 0, 0.01))
    b.limb([a, a.lerp(m, 0.5), m, m.lerp(c, 0.55), c], [0.006, w, w * 1.1, w, 0.004], BeanPod, 5, seed)
    for k in range(3): b.lump(a.lerp(c, 0.25 + 0.24 * k) + Vector((0.004, 0, -w * 0.75)), (w * 0.62, w * 0.8, w * 0.5), BeanCream, seed * 7 + k, 0, 0.1)

def beans_grown(b, c=(0, 0, 0)):
    """A ripe one between the field's poles: poles like the others', but hung from top to bottom with fat pink pods, and
    still in flower at the top, over the heads of the others: one sees it from the field's edge."""
    b.push(c); top = Vector((0, 1.82, 0))
    for i in range(3):
        a = i * tau / 3 + 0.3; foot = D(a) * 0.36 - UP * 0.05; b.limb([foot, top + D(a) * -0.06 + UP * 0.12], [0.027, 0.02], WoodL, 4, i)
        for k in range(4):
            p = foot.lerp(top, (k + 0.45) / 4.4); b.lump(p, 0.115, shade(BeanLeaf, 0.12 * H(6, i * 4 + k)), 300 + i * 4 + k, 0, 0.22)
        for k in range(5):
            for s in (-1, 1):
                q = foot.lerp(top, 0.24 + 0.155 * k + (0.07 if s > 0 else 0)); o = D(a + s * (0.55 + 0.1 * k)) * 0.15
                pod(b, q + o, q + o * 1.35 - UP * 0.30, 320 + i * 10 + k * 2 + (s > 0), 0.036)
    b.turned(top, [(0.05, 0.0), (0.05, 0.05)], P.Rope, 5, 1)
    for i in range(9):
        a = i * 2.4; r = 0.15 * math.sqrt((i + 0.5) / 9); b.lump(top + D(a) * r + UP * (0.25 - 0.9 * r), 0.062, BeanPod if i % 3 else light(BeanPod, 0.35), 345 + i, 0, 0.16)
    b.pop()
def beans(b, c=(0, 0, 0)):
    """Picked: a handful of pods, tied."""
    b.push(c)
    for i in range(7):
        a = (i - 3) * 0.17; f = Vector((0.03 * (i - 3) * 0.6, 0.155, 0.012 * (i % 2))); pod(b, f, f + Vector((math.sin(a) * 0.24, -0.15 + 0.012 * abs(i - 3), 0.02 * (i % 2))), 340 + i, 0.019)
        b.limb([f, f + Vector((-math.sin(a) * 0.05, 0.06, 0))], [0.006, 0.005], Stem, 4, i)
    b.round_box((0, 0.165, 0.006), (0.14, 0.018, 0.045), 0.008, P.Rope, 1); b.blade((0.02, 0.19, 0), (0.12, 0.24, 0.02), 0.035, BeanLeaf, 0.2, 2); b.blade((-0.02, 0.19, 0), (-0.11, 0.25, 0.0), 0.032, light(BeanLeaf, 0.1), 0.2, 2)
    b.pop()

def honey(b, c=(0, 0, 0)):
    """A crock of honey, run over its rim, a piece of comb in it and the dipper."""
    b.push(c)
    b.lathe((0, 0, 0), [(0, 0), (0.095, 0), (0.135, 0.04), (0.15, 0.1), (0.135, 0.165), (0.11, 0.19), (0.12, 0.205), (0.12, 0.222), (0.1, 0.222), (0.095, 0.2), (0, 0.2)], Crock, 14)
    b.cyl((0, 0.145, 0), (0, 0.155, 0), 0.146, 0.142, CrockD, 14)
    b.cyl((0, 0.19, 0), (0, 0.214, 0), 0.1, 0.1, Honey_, 14)
    for i, (a, l) in enumerate([(-1.9, 0.10), (-1.35, 0.14), (-0.8, 0.07), (1.2, 0.11), (2.3, 0.08)]):
        d = D(a); b.limb([d * 0.095 + UP * 0.222, d * 0.124 + UP * 0.218, d * 0.145 + UP * (0.18 - l * 0.4), d * 0.152 + UP * (0.18 - l)], [0.02, 0.022, 0.018, 0.02], Honey_, 6, 350 + i, None, Honey_)
    b.push((-0.035, 0.2, 0.02), 12); b.stack[-1] = b.xf @ Matrix.Rotation(math.radians(16), 4, 'Z')                                   # the comb, upright in it
    for r in range(4):
        for q in range(3):
            x = (q - 1) * 0.046 + (0.023 if r % 2 else 0); y = 0.02 + r * 0.04
            if r == 3 and q == 2: continue
            b.cyl((x, y, -0.018), (x, y, 0.018), 0.026, 0.026, Comb if (r + q) % 2 else Honey_, 6); b.cyl((x, y, -0.021), (x, y, -0.017), 0.016, 0.016, HoneyD, 6)
    b.pop()
    b.limb([(0.04, 0.2, -0.02), (0.1, 0.37, -0.05)], [0.01, 0.012], WoodL, 5, 360, None, WoodL)
    b.pop()

def lav_spike(b, foot, top, seed, s=1.0):
    foot, top = Vector(foot), Vector(top); b.limb([foot, top], [0.008 * s, 0.006 * s], LavLeaf, 4, seed)
    d = (top - foot).normalized()
    for k in range(4): b.lump(top + d * 0.034 * s * k, (0.026 * s * (1 - 0.13 * k), 0.022 * s, 0.026 * s * (1 - 0.13 * k)), mix(LavA, LavB, k / 3), seed * 5 + k, 0, 0.18)
def lavender_grown(b, c=(0, 0, 0)):
    """In full bloom: half as tall again as its row, deep violet with pale tips."""
    b.push(c); b.lump((0, 0.14, 0), (0.30, 0.2, 0.30), LavLeaf, 370, 1, 0.16)
    for i in range(26):
        a = i * 2.39996; r = 0.26 * math.sqrt((i + 0.5) / 26); f = D(a) * r * 0.6 + UP * 0.24; lav_spike(b, f, D(a) * (r * 1.45) + UP * (0.64 - 0.55 * r + 0.07 * H(9, i)), 380 + i, 1.35)
    b.pop()
def lavender(b, c=(0, 0, 0)):
    b.push(c)
    for i in range(11):
        a = i * 2.4; r = 0.055 * math.sqrt((i + 0.5) / 11); d = D(a) * r; lav_spike(b, d * 0.9 + UP * 0.0, d * 1.7 + UP * (0.2 + 0.035 * H(10, i)), 410 + i, 0.95)
    b.cyl((0, 0.10, 0), (0, 0.125, 0), 0.062, 0.062, Ribbon, 10); b.blade((0.03, 0.115, -0.055), (0.11, 0.06, -0.08), 0.018, Ribbon, 0.2, 2); b.blade((0.01, 0.115, -0.058), (0.05, 0.02, -0.09), 0.018, Ribbon, 0.1, 2)
    b.pop()

def blackberry(b, c, r, seed, ripe=True, near=False):
    """One berry: a lump in dark and lighter beads, nearly black (a red one is not ripe yet); a heap of beads when looked
    at closely."""
    c = Vector(c); col = BerryK if ripe else BerryR; hi = BerryP if ripe else light(BerryR, 0.2)
    if not near: b.lump(c, (r, r * 1.2, r), col, seed, 1, 0.14, 0.2, None, 0.0, lambda q: hi if H(seed, int((q.x + 1) * 3.4) * 31 + int((q.y + 1) * 3.4) * 7 + int((q.z + 1) * 3.4)) > 0.55 else col); return
    for k in range(9):
        y = 1 - 2 * (k + 0.5) / 9; rr = math.sqrt(max(0, 1 - y * y)); a = k * 2.4; b.lump(c + Vector((math.cos(a) * rr, y * 1.15, math.sin(a) * rr)) * r * 0.6, r * 0.52, mix(col, hi, 0.5 + 0.5 * y), seed * 11 + k, 0, 0.08)
def bramble(b, c=(0, 0, 0)):
    """The bush that always stands there: arching canes over a dark mound."""
    b.push(c)
    for i in range(6):
        a = i * tau / 6 + 0.3 * H(11, i); r = 0.40 + 0.08 * H(12, i); b.lump(D(a) * r + UP * 0.26, (0.40, 0.30, 0.40), shade(BrLeaf, 0.1 * H(13, i) - 0.03), 430 + i, 1, 0.24)
    b.lump((0.05, 0.5, 0), (0.46, 0.30, 0.44), light(BrLeaf, 0.07), 437, 1, 0.24)
    for i in range(8):
        a = i * tau / 8 + 0.25; d = D(a); o = D(a + 0.35)
        b.limb([d * 0.12 + UP * 0.45, d * 0.36 + UP * (0.84 + 0.08 * H(14, i)), o * 0.70 + UP * (0.70 + 0.08 * H(15, i)), o * 0.92 + UP * 0.34], [0.018, 0.015, 0.012, 0.006], Cane, 4, 440 + i)
        for k, (t, y) in enumerate([(0.36, 0.86), (0.58, 0.78), (0.78, 0.56)]):
            q = d.lerp(o, t) * t + UP * y; s = 0.19
            for u in (-1, 0, 1): b.blade(q, q + (D(a + u * 1.1) * s) + UP * (0.02 if u else 0.07), 0.07, BrLeafL if k % 2 else BrLeaf, 0.15, 2)
    b.pop()
def berry_spray(b, c=(0, 0, 0), yaw=0):
    """Berries on the bush's side, looking out along -Z: what one picks."""
    b.push(c, yaw); n = 13
    for i in range(n):
        a = i * 2.4; r = 0.23 * math.sqrt((i + 0.5) / n); x, y = math.cos(a) * r * 1.15, math.sin(a) * r; blackberry(b, (x, y, 0.35 * r * r * 4 - 0.02 * H(16, i)), 0.052, 450 + i, i % 5 != 3)
    for i in range(5): a = i * 1.26 + 0.5; b.blade(V(math.cos(a) * 0.12, math.sin(a) * 0.12, 0.04), V(math.cos(a) * 0.33, math.sin(a) * 0.3, 0.02), 0.075, BrLeafL, 0.12, 2)
    b.pop()
def blackberries(b, c=(0, 0, 0)):
    """Picked: a heap of them on a leaf or two."""
    b.push(c)
    for i in range(5): b.blade((0, 0.012, 0), D(i * tau / 5 + 0.3) * 0.17 + UP * 0.03, 0.062, BrLeafL if i % 2 else BrLeaf, 0.12, 2)
    for i, (x, y, z) in enumerate([(-0.05, 0.05, -0.03), (0.05, 0.05, -0.035), (0, 0.05, 0.05), (0.085, 0.05, 0.045), (-0.085, 0.05, 0.04), (0.0, 0.115, 0.0), (0.0, 0.05, -0.1)]): blackberry(b, (x, y, z), 0.047, 480 + i, True, True)
    b.pop()

def chanterelle(b, c, s, seed, lean=0.0):
    """A golden trumpet, its rim turned up and wavy."""
    b.push(c, seed * 47 % 360); b.stack[-1] = b.xf @ Matrix.Rotation(lean, 4, 'X') @ Matrix.Scale(s, 4)
    n = 12; rip = lambda j: 1 + 0.10 * math.sin(j * tau / n * 3 + seed)
    b.turned((0, 0, 0), [(0.0, 0.0), (0.032, 0.0), (0.030, 0.07), (0.044, 0.12), (0.085, 0.165), (0.125, 0.19)], Chant, n, seed, lambda i: ChantL if i < 2 else ChantD if i < 4 else Chant, rip)
    b.turned((0, 0, 0), [(0.125, 0.19), (0.095, 0.188), (0.045, 0.165), (0, 0.135)], Chant, n, seed + 1, lambda i: [Chant, light(Chant, 0.12), ChantD, dark(ChantD, 0.15)][i], rip)
    b.pop()
def mushrooms(b, c=(0, 0, 0)):
    b.push(c); chanterelle(b, (0, 0, 0), 1.25, 1); chanterelle(b, (0.14, 0, 0.05), 0.85, 2, 0.15); chanterelle(b, (-0.12, 0, 0.07), 0.7, 3, -0.1); b.pop()

def cockle(b, c=(0, 0, 0), s=1.0):
    """Two ribbed halves shut, banded cream and rust, leaning on its hinge."""
    b.push(c); b.stack[-1] = b.xf @ Matrix.Scale(s, 4) @ Matrix.Translation((0, 0.075, 0)) @ Matrix.Rotation(math.radians(-58), 4, 'X'); n, m = 18, 6
    for side in (1, -1):
        def q(i, j):
            a = (i / n - 0.5) * 3.9; t = j / m; r = 0.115 * t * (1.0 - 0.07 * abs(math.sin(a / 2))); rib = 0.006 * (1 if i % 2 else -1) * t
            return Vector((math.sin(a) * (r + rib), side * 0.066 * math.sqrt(max(0, 1 - t * t)) * (1 + 0.1 * (i % 2)), -math.cos(a) * (r + rib) + 0.045))
        for i in range(n):
            for j in range(m):
                col = [CockC, CockA, CockB, CockA, CockB, CockA][j]; col = shade(col, 0.04 if i % 2 else -0.05)
                b.tri(q(i, j), q(i + 1, j), q(i + 1, j + 1), col); b.tri(q(i, j), q(i + 1, j + 1), q(i, j + 1), col)
    b.lump((0, 0, 0.055), (0.045, 0.05, 0.02), CockB, 500, 0, 0.1); b.pop()

def clam_valve(b, seed):
    """Half of a great clam, the hinge at the origin, opening along -Z: five folds, a blue lip."""
    n, m, R = 20, 5, 0.46
    def q(i, j, inner):
        u = i / n * 2 - 1; a = u * 1.5; t = j / m; w = math.cos(u * math.pi * 2.5); r = R * t * (1 + 0.09 * w * t) * (1 - 0.1 * u * u)
        y = -0.17 * math.sin(math.pi * min(1, t ** 0.75 * 0.93)) + 0.055 * w * t * t * (1 if inner else 0.8) + (0.02 if inner else 0)
        return Vector((math.sin(a) * r, y, -math.cos(a) * r))
    for inner in (False, True):
        for i in range(n):
            for j in range(m):
                col = (ClamLip if j == m - 1 else mix(ClamI, ClamLip, 0.25 if j == m - 2 else 0)) if inner else shade(ClamO, 0.1 * (j % 2))
                b.quad(q(i, j, inner), q(i + 1, j, inner), q(i + 1, j + 1, inner), q(i, j + 1, inner), shade(col, (H(seed, i * 9 + j) - 0.5) * 0.06))
    for i in range(n): b.quad(q(i, m, False), q(i + 1, m, False), q(i + 1, m, True), q(i, m, True), light(ClamLip, 0.15))
def black_pearl(b, c, r):
    c = Vector(c); v, t = ico(3)
    for k in range(0, len(t), 3):
        ps = [v[t[k + i]] for i in range(3)]; nn = (ps[0] + ps[1] + ps[2]).normalized(); col = mix(mix(BPearl, BPearlG if nn.x > 0 else BPearlM, 0.15 + 0.5 * abs(nn.x)), (0.9, 0.95, 1.0), max(0, nn.y - 0.55) * 0.9)
        b.tri(*[c + p * r for p in ps], col)
def clam(b, c=(0, 0, 0), gape=0.62, with_pearl=True):
    b.push(c); b.lump((0, 0.04, 0.0), (0.5, 0.1, 0.42), Rock, 510, 1, 0.2, 0.12, lambda n: Weed if n.y > 0.8 else Rock)
    b.push((0, 0.25, 0.22)); clam_valve(b, 511); b.lump((0, -0.06, -0.2), (0.2, 0.05, 0.15), hexc('#9c7fd0'), 512, 1, 0.1)
    if with_pearl: black_pearl(b, (0, 0.055, -0.30), 0.085)
    b.stack.append(b.xf @ Matrix.Rotation(gape, 4, 'X') @ Matrix.Scale(-1, 4, (0, 1, 0))); clam_valve(b, 513); b.stack.pop(); b.pop(); b.pop()

def winterberry_bush(b, c=(0, 0, 0)):
    """Always there: bare upright twigs out of the snow."""
    b.push(c)
    for i in range(9):
        a = i * 2.4; r = 0.05 + 0.035 * i; h = 0.95 + 0.25 * H(17, i) - 0.03 * i; f = D(a) * r * 0.4; t = D(a) * r * 1.3 + UP * h; m = f.lerp(t, 0.5) + D(a) * 0.04
        b.limb([f, m, t], [0.02, 0.014, 0.006], Twig, 4, 520 + i)
        for k in (0, 1): q = m.lerp(t, 0.2 + 0.4 * k); b.limb([q, q + D(a + (1 if k else -1) * 1.1) * 0.15 + UP * 0.15], [0.01, 0.005], Twig, 4, 540 + i * 2 + k)
    b.lump((0, 0.02, 0), (0.42, 0.09, 0.40), Snow, 560, 1, 0.14); b.pop()
def winter_spray(b, c=(0, 0, 0), yaw=0):
    """Berries thick on the twigs of one side (out along -Z): what one picks."""
    b.push(c, yaw)
    for j, (x, lean) in enumerate([(-0.17, -0.12), (0.0, 0.02), (0.17, 0.14)]):
        f = Vector((x * 0.5, -0.30, 0.05)); t = Vector((x + lean, 0.30, -0.02)); b.limb([f, f.lerp(t, 0.5), t], [0.012, 0.01, 0.005], Twig, 4, 570 + j)
        for k in range(9):
            q = f.lerp(t, 0.22 + 0.095 * k) + D(k * 2.4 + j) * 0.035; b.lump(q, 0.034, mix(WBerry, WBerryL, H(18, j * 9 + k)), 580 + j * 9 + k, 0, 0.05)
        b.lump(t + UP * 0.02, (0.045, 0.025, 0.045), Snow, 610 + j, 0, 0.1)
    b.pop()
def winterberries(b, c=(0, 0, 0)):
    b.push(c)
    for j, (x, z) in enumerate([(-0.085, 0.0), (0.0, -0.02), (0.085, 0.01)]):
        f, t = Vector((x * 0.15, 0, 0)), Vector((x, 0.27 + 0.03 * (j == 1), z)); b.limb([f, f.lerp(t, 0.5) + Vector((x * 0.1, 0, 0)), t], [0.009, 0.008, 0.004], Twig, 4, 620 + j)
        for k in range(7): b.lump(f.lerp(t, 0.42 + 0.09 * k) + D(k * 2.4 + j) * 0.024, 0.024, mix(WBerry, WBerryL, H(19, j * 7 + k)), 630 + j * 7 + k, 0, 0.05)
    b.round_box((0, 0.055, 0), (0.05, 0.022, 0.03), 0.008, P.Rope, 1); b.pop()

def prism(b, foot, axis, r, ln, seed):
    """A six-sided crystal with a pointed tip."""
    f = Vector(foot); ax = Vector(axis).normalized(); x = ax.cross(Vector((0.3, 0.1, 1))).normalized(); y = ax.cross(x); ring = lambda t, rr: [f + ax * t + (x * math.cos(tau * i / 6) + y * math.sin(tau * i / 6)) * rr for i in range(6)]
    lo, hi = ring(0, r * 0.85), ring(ln * 0.74, r); tip = f + ax * ln
    for i in range(6):
        j = (i + 1) % 6; c = [Amber, AmberL, Amber, AmberD, Amber, AmberL][i]
        b.quad(lo[i], lo[j], hi[j], hi[i], c); b.tri(hi[i], hi[j], tip, light(c, 0.25))
def glow_crystal(b, c=(0, 0, 0)):
    b.push(c); b.lump((0, 0.03, 0), (0.15, 0.055, 0.12), hexc('#5b6478'), 650, 1, 0.2)
    prism(b, (0, 0.04, 0), (0.05, 1, -0.02), 0.052, 0.30, 1); prism(b, (0.055, 0.04, 0.01), (0.55, 1, 0.1), 0.036, 0.20, 2); prism(b, (-0.055, 0.04, 0.0), (-0.5, 1, -0.1), 0.038, 0.22, 3); prism(b, (0.0, 0.04, -0.06), (0.1, 0.8, -0.7), 0.028, 0.14, 4); b.pop()

def edel_star(b, c, r, seed, tilt=(0, 0)):
    """The woolly star: long petals under short ones, yellow buttons in the middle."""
    b.push(c); b.stack[-1] = b.xf @ Matrix.Rotation(tilt[0], 4, 'X') @ Matrix.Rotation(tilt[1], 4, 'Z')
    for i in range(7): b.blade(D(i * tau / 7 + seed) * r * 0.12, D(i * tau / 7 + seed) * r * (1 if i % 2 else 0.85) + UP * r * 0.08, r * 0.2, WoolD, 0.1, 2, Wool)
    for i in range(5): b.blade(D(i * tau / 5 + seed + 0.4) * r * 0.1 + UP * r * 0.08, D(i * tau / 5 + seed + 0.4) * r * 0.55 + UP * r * 0.2, r * 0.17, Wool, 0.1, 2)
    b.lump((0, r * 0.17, 0), r * 0.15, EdHeart, seed * 3, 0, 0.1)
    for i in range(5): b.lump(D(i * tau / 5) * r * 0.22 + UP * r * 0.14, r * 0.1, EdHeart, seed * 5 + i, 0, 0.1)
    b.pop()
def edelweiss_grown(b, c=(0, 0, 0)):
    """On its cushion of moss on a stone, so the white stars show against snow and rock."""
    b.push(c); b.lump((0, 0.03, 0), (0.30, 0.10, 0.26), Rock, 660, 1, 0.2); b.lump((0, 0.09, 0), (0.25, 0.085, 0.21), Moss, 661, 1, 0.16)
    for i, (x, z, h) in enumerate([(0, 0, 0.17), (0.13, 0.05, 0.12), (-0.13, 0.04, 0.13), (0.06, -0.12, 0.10), (-0.07, -0.11, 0.11)]):
        f = Vector((x * 0.8, 0.13, z * 0.8)); t = Vector((x * 1.2, 0.13 + h, z * 1.2)); b.limb([f, t], [0.012, 0.01], EdLeaf, 4, 670 + i)
        for k in range(3): b.blade(f, f + D(k * 2.1 + i) * 0.1 + UP * 0.05, 0.022, EdLeaf, 0.2, 2)
        edel_star(b, t, 0.105 if i else 0.125, i + 1, (-0.5 - z * 2, x * 1.8))
    b.pop()
def edelweiss(b, c=(0, 0, 0)):
    b.push(c)
    for i, (x, h, r) in enumerate([(0, 0.25, 0.085), (0.085, 0.17, 0.068), (-0.085, 0.18, 0.068)]):
        t = Vector((x, h, -0.01)); b.limb([(x * 0.15, 0, 0), (x * 0.6, h * 0.6, 0.0), t], [0.008, 0.008, 0.007], EdLeaf, 4, 680 + i); edel_star(b, t, r, i + 1, (-1.1, 0)); b.blade((x * 0.3, h * 0.35, 0), (x * 0.3 + (0.07 if i != 2 else -0.07), h * 0.35 + 0.05, 0), 0.018, EdLeaf, 0.2, 2)
    b.round_box((0, 0.05, 0), (0.045, 0.018, 0.03), 0.006, Ribbon, 1); b.pop()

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

def mug(b, x, y, z, yaw=0):
    b.push((x, y, z), yaw); b.lathe((0, 0, 0), [(0, 0), (0.05, 0), (0.054, 0.1), (0.044, 0.1), (0.042, 0.07), (0, 0.07)], hexc('#d8a45a'), 10); b.cyl((0, 0.085, 0), (0, 0.115, 0), 0.046, 0.04, hexc('#fff7e2'), 10)
    for k in range(4): a0, a1 = -1.2 + k * 0.6, -0.6 + k * 0.6; b.beam((0.05 + math.cos(a0) * 0.03, 0.05 + math.sin(a0) * 0.032, 0), (0.05 + math.cos(a1) * 0.03, 0.05 + math.sin(a1) * 0.032, 0), 0.012, 0.012, hexc('#b98545'))
    b.pop()
def keg(b, x, y, z, r=0.17, ln=0.34):
    """A little barrel on its side, its tap to the front."""
    b.push((x, y + r, z)); b.stack[-1] = b.xf @ Matrix.Rotation(math.radians(-90), 4, 'X')
    b.lathe((0, 0, 0), [(0, -ln / 2), (r * 0.82, -ln / 2), (r, 0), (r * 0.82, ln / 2), (0, ln / 2)], Wood, 14, 0.4)
    for t in (-0.3, 0.3): b.cyl((0, t * ln - 0.012, 0), (0, t * ln + 0.012, 0), r * 0.95, r * 0.95, Iron, 14)
    b.pop(); b.cyl((x, y + r * 0.6, z - ln / 2 - 0.07), (x, y + r * 0.6, z - ln / 2), 0.016, 0.016, Gold, 8); b.cyl((x, y + r * 0.6, z - ln / 2 - 0.05), (x, y + r * 0.6 + 0.06, z - ln / 2 - 0.05), 0.01, 0.018, Gold, 6)
def loaf(b, x, y, z, seed, yaw=0):
    b.push((x, y, z), yaw); b.lump((0, 0.05, 0), (0.15, 0.065, 0.08), hexc('#d9964a'), seed, 1, 0.05); [b.round_box((-0.06 + 0.06 * k, 0.108, 0), (0.014, 0.014, 0.08), 0.005, hexc('#f6dfae'), 1) for k in range(3)]; b.pop()
def innkeeper(b):
    """Russet and cream: a keg with its tap, mugs, loaves, a stew pot, a string of onions."""
    wagon(b, hexc('#c4553a'), hexc('#fbf0dc'), hexc('#a8452f')); lo, hi = BEDY + 0.35, BEDY + 0.67
    keg(b, -0.78, hi + 0.02, 0.26, 0.2, 0.4); keg(b, -0.28, hi + 0.02, 0.3, 0.16, 0.34)
    for i, (x, z) in enumerate([(-0.95, -0.28), (-0.8, -0.2), (-0.64, -0.3), (-0.48, -0.2)]): mug(b, x, lo, z, i * 40 - 30)
    b.lathe((0.0, lo, -0.22), [(0, 0.02), (0.11, 0.02), (0.17, 0.08), (0.17, 0.17), (0.145, 0.2), (0.16, 0.22), (0.15, 0.225), (0.13, 0.19), (0, 0.19)], Iron, 14); b.cyl((0, lo + 0.17, -0.22), (0, lo + 0.195, -0.22), 0.135, 0.135, hexc('#c9702e'), 14)
    for i in range(5): b.lump((math.cos(i * 2.4) * 0.07, lo + 0.2, -0.22 + math.sin(i * 2.4) * 0.07), 0.022, [hexc('#f08a3c'), Leaf, hexc('#f6e2a8')][i % 3], 700 + i, 0, 0.1)
    b.limb([(0.04, lo + 0.2, -0.22), (0.15, lo + 0.42, -0.2)], [0.012, 0.014], WoodL, 5, 706)
    for i, (x, y, z) in enumerate([(0.45, lo, -0.3), (0.45, lo, -0.12), (0.72, lo, -0.22), (0.58, lo + 0.1, -0.21)]): loaf(b, x, y, z, 710 + i, 12 * i)
    b.lathe((0.22, hi, 0.28), [(0, 0), (0.15, 0), (0.15, 0.1), (0, 0.1)], hexc('#f2cd5c'), 16); b.tri((0.22, hi + 0.102, 0.28), (0.37, hi + 0.102, 0.28), (0.33, hi + 0.102, 0.18), hexc('#fff0b0'))              # a cheese
    for i in range(3): b.lathe((0.56 + i * 0.22, hi, 0.28), [(0, 0), (0.06, 0), (0.065, 0.02), (0.065, 0.15), (0.025, 0.21), (0.025, 0.27), (0, 0.27)], [hexc('#4f8a56'), hexc('#8a3f4f'), hexc('#4f8a56')][i], 10)
    for i in range(6): b.lump((1.12, 1.74 - i * 0.075, FRONTZ + 0.02 + 0.03 * (i % 2)), (0.05, 0.048, 0.05), hexc('#d98a4a'), 720 + i, 0, 0.06)                              # onions
    def em(b): b.push((-0.02, -0.11, -0.05)); b.stack[-1] = b.xf @ Matrix.Scale(2.1, 4) @ Matrix.Scale(0.35, 4, (0, 0, 1)); mug(b, 0, 0, 0); b.pop()
    sign(b, hexc('#fbf3e0'), em); lantern(b, (1.0, 1.56, FRONTZ - 0.1))

def rope_coil(b, x, y, z, r=0.13):
    for k in range(3):
        pts = [(x + math.cos(tau * i / 12) * (r - 0.012 * k), y + 0.025 + 0.042 * k, z + math.sin(tau * i / 12) * (r - 0.012 * k)) for i in range(13)]; b.limb(pts, [0.024] * 13, P.Rope, 5, 730 + k)
def merchant(b):
    """Navy and white: rope, spices in open sacks, a spyglass, a bottled light, a little ship, an anchor on the sign."""
    wagon(b, hexc('#35608f'), hexc('#f8f6f0'), hexc('#2c4f7a')); lo, hi = BEDY + 0.35, BEDY + 0.67
    for i, (x, col) in enumerate([(-0.95, hexc('#e0a12e')), (-0.66, hexc('#b8412e')), (-0.37, hexc('#7a8f3a'))]):
        b.lathe((x, lo, -0.22), [(0, 0), (0.11, 0), (0.14, 0.06), (0.125, 0.15), (0.14, 0.185), (0.12, 0.18), (0, 0.17)], hexc('#d9c9a0'), 12, 0.5); b.lathe((x, lo + 0.16, -0.22), [(0.12, 0), (0.06, 0.06), (0, 0.085)], col, 10, 0.4)
    rope_coil(b, 0.02, lo, -0.24); b.limb([(0.28, lo + 0.05, -0.34), (0.42, lo + 0.06, -0.28), (0.44, lo + 0.06, -0.272), (0.6, lo + 0.065, -0.2)], [0.032, 0.032, 0.042, 0.042], Gold, 10, 740, GoldD, GoldD)
    crate(b, 0.9, lo, -0.22, 0.44, 0.4)
    for i in range(5): b.lump((0.78 + 0.12 * (i % 3), lo + 0.1 + 0.05 * (i // 3), -0.3 + 0.13 * (i // 3 + i % 2)), (0.07, 0.06, 0.07), hexc('#f2a03c'), 745 + i, 1, 0.04)                                  # oranges
    b.push((-0.55, hi + 0.12, 0.27)); b.lathe((0, -0.12, 0), [(0, 0), (0.16, 0), (0.16, 0.03), (0, 0.03)], WoodD, 12); hull = hexc('#a8643a')                                                          # a model ship
    b.lump((0, -0.02, 0), (0.24, 0.06, 0.07), hull, 750, 1, 0.04); b.round_box((0, 0.025, 0), (0.42, 0.02, 0.1), 0.008, light(hull, 0.2), 1)
    for x, h in ((-0.09, 0.2), (0.08, 0.26)):
        b.beam((x, 0.03, 0), (x, 0.06 + h, 0), 0.014, 0.014, WoodD); b.quad(V(x - 0.075, 0.06, -0.02), V(x + 0.075, 0.06, -0.02), V(x + 0.055, 0.03 + h, 0.0), V(x - 0.055, 0.03 + h, 0.0), hexc('#fdf8ec'))
    b.pop()
    for i, x in enumerate((0.02, 0.28)): b.lathe((x, hi, 0.28), [(0, 0), (0.08, 0), (0.095, 0.05), (0.08, 0.13), (0.035, 0.17), (0.035, 0.23), (0, 0.23)], [hexc('#4aa3a0'), hexc('#7fb6e0')][i], 12)
    b.round_box((0.78, hi + 0.12, 0.28), (0.5, 0.2, 0.3), 0.02, hexc('#7a4f36'), 1); b.lathe((0.78, hi + 0.22, 0.28), [(0, 0), (0, 0)], WoodD, 8)                                                   # a sea chest
    b.push((0.78, hi + 0.22, 0.28), axis=(0, 0, 1), deg=90); b.cyl((0, -0.25, 0), (0, 0.25, 0), 0.15, 0.15, hexc('#8a5a3c'), 12); b.pop(); b.round_box((0.78, hi + 0.2, 0.125), (0.07, 0.08, 0.02), 0.008, Gold, 1)
    for x in (0.6, 0.96): b.round_box((x, hi + 0.12, 0.126), (0.035, 0.2, 0.012), 0.004, Iron, 1)
    def em(b):
        c = hexc('#2c4f7a'); z = -0.052; b.beam((0, 0.12, z), (0, -0.13, z), 0.035, 0.02, c); b.beam((-0.07, 0.06, z), (0.07, 0.06, z), 0.028, 0.02, c)
        for k in range(8): a0, a1 = math.pi * (1.1 + 0.1 * k), math.pi * (1.1 + 0.1 * (k + 1)); b.beam((math.cos(a0) * 0.125, -0.01 + math.sin(a0) * 0.125, z), (math.cos(a1) * 0.125, -0.01 + math.sin(a1) * 0.125, z), 0.032, 0.02, c)
        b.cyl((0, 0.14, z - 0.01), (0, 0.14, z + 0.01), 0.03, 0.03, c, 10)
    sign(b, hexc('#fbf3e0'), em); lantern(b, (1.0, 1.56, FRONTZ - 0.1))

def apothecary(b):
    """Sage and cream: jars of every colour, a mortar, bunches of herbs hung to dry, a leaf on the sign."""
    wagon(b, hexc('#6fa58c'), hexc('#f7f3e4'), hexc('#4f8673')); lo, hi = BEDY + 0.35, BEDY + 0.67
    cols = ['#b35bb5', '#5fae4b', '#f2b640', '#4aa3c8', '#e0654a', '#8fd0b8', '#7a5bc4']
    for i in range(7):
        x = -1.02 + i * 0.34; h = 0.2 + 0.07 * H(760, i)
        b.lathe((x, hi, 0.3), [(0, 0), (0.085, 0), (0.1, 0.02), (0.1, h * 0.75), (0.06, h), (0, h)], hexc(cols[i]), 12); b.cyl((x, hi + h, 0.3), (x, hi + h + 0.05, 0.3), 0.05, 0.055, hexc('#c9a26a'), 8); b.round_box((x, hi + h * 0.4, 0.2), (0.09, 0.07, 0.01), 0.004, hexc('#fff8e6'), 1)
    b.lathe((-0.8, lo, -0.24), [(0, 0), (0.09, 0), (0.08, 0.03), (0.14, 0.1), (0.15, 0.18), (0.125, 0.18), (0.1, 0.08), (0, 0.07)], hexc('#e8e4da'), 14); b.limb([(-0.82, lo + 0.1, -0.25), (-0.66, lo + 0.32, -0.2)], [0.03, 0.016], hexc('#d8d2c4'), 8, 770, None, hexc('#d8d2c4'))
    for i in range(3): lavender(b, (-0.42 + i * 0.15, lo + 0.0, -0.24 + 0.05 * (i % 2)))
    b.round_box((0.2, lo + 0.03, -0.22), (0.34, 0.05, 0.26), 0.012, hexc('#7a3f4f'), 1); b.quad(V(0.05, lo + 0.075, -0.33), V(0.2, lo + 0.06, -0.33), V(0.2, lo + 0.06, -0.11), V(0.05, lo + 0.075, -0.11), hexc('#fffaf0')); b.quad(V(0.2, lo + 0.06, -0.33), V(0.35, lo + 0.075, -0.33), V(0.35, lo + 0.075, -0.11), V(0.2, lo + 0.06, -0.11), hexc('#fffaf0'))    # an open book
    for i in range(3): x = 0.6 + 0.2 * i; b.lathe((x, lo, -0.22), [(0, 0), (0.07, 0), (0.085, 0.04), (0.05, 0.12), (0.022, 0.15), (0.022, 0.2), (0, 0.2)], hexc(['#9be08a', '#f7a0b8', '#8fc8f2'][i]), 10); b.cyl((x, lo + 0.2, -0.22), (x, lo + 0.235, -0.22), 0.02, 0.022, hexc('#c9a26a'), 6)
    for i in range(6):                                                                                  # bunches hang from a line under the canvas
        x = -0.85 + i * 0.34; b.limb([(x, 1.93, FRONTZ - 0.02), (x, 1.8, FRONTZ - 0.02)], [0.006, 0.006], P.Rope, 4, 780 + i)
        for k in range(5): b.blade((x, 1.81, FRONTZ - 0.02), (x + (k - 2) * 0.035, 1.60 + 0.015 * abs(k - 2), FRONTZ - 0.02 + 0.03 * (k % 2)), 0.024, hexc(['#5fae4b', '#8a6fd0', '#8fae5a'][i % 3]), 0.1, 2)
    b.beam((-1.2, 1.93, FRONTZ - 0.02), (0.93, 1.93, FRONTZ - 0.02), 0.012, 0.012, P.Rope)
    def em(b):
        for s in (-1, 1): b.blade((0, -0.1, -0.05), (s * 0.15, 0.06, -0.05), 0.06, hexc('#4f9a4a'), 0.12, 3)
        b.blade((0, -0.12, -0.055), (0, 0.15, -0.055), 0.065, hexc('#6cba50'), 0.0, 3)
    sign(b, hexc('#fbf3e0'), em); lantern(b, (1.0, 1.56, FRONTZ - 0.1))


def coin_flat(b, x, y, z, r):
    """A coin on the paper, its face to the front (-Z)."""
    b.cyl((x, y, z), (x, y, z - 0.012), r, r, GoldD, 12); b.cyl((x, y, z - 0.012), (x, y, z - 0.016), r * 0.8, r * 0.8, Gold, 12)
    for k in range(5): a = math.tau * k / 5 + math.pi / 2; b.cyl((x + math.cos(a) * r * 0.3, y + math.sin(a) * r * 0.3, z - 0.016), (x + math.cos(a) * r * 0.3, y + math.sin(a) * r * 0.3, z - 0.019), r * 0.17, r * 0.17, GoldD, 6)

def notice_paper(b):
    """Today's notice: a sheet bigger and yellower than the others, its lower corners curling up, a red band over it, three
    coins (it pays triple) and a wax seal with two ribbons. The thing itself goes in the middle (notice_thing)."""
    Sheet, Edge, Seal, SealD = hexc('#ffd870'), hexc('#dfa83c'), hexc('#c8452f'), hexc('#9c2f24')
    W, H2, N, M = 0.62, 0.84, 6, 8
    def P_(i, j, back=0):
        u, v = i / N * 2 - 1, j / M; curl = max(0, (abs(u) - 0.45)) * max(0, v - 0.7) * 1.6
        return V(u * W / 2, H2 / 2 - v * H2, -0.012 - curl + back)
    for j in range(M):
        for i in range(N):
            c = shade(Sheet, (H(810, j * 9 + i) - 0.5) * 0.05); rim = i in (0, N - 1) or j in (0, M - 1); c = mix(c, Edge, 0.28) if rim else c
            b.quad(P_(i, j), P_(i + 1, j), P_(i + 1, j + 1), P_(i, j + 1), c)
            b.quad(P_(i, j, 0.004), P_(i, j + 1, 0.004), P_(i + 1, j + 1, 0.004), P_(i + 1, j, 0.004), Edge)
    b.round_box((0, 0.335, -0.018), (0.62, 0.1, 0.014), 0.005, Seal, 1)                                        # the band
    for x in (-0.22, 0, 0.22): b.round_box((x, 0.335, -0.027), (0.15, 0.022, 0.006), 0.002, hexc('#fff2d0'), 1)
    for x in (-0.27, 0.27): b.sphere((x, 0.385, -0.03), 0.022, Iron, 5, 8)
    for x in (-0.13, 0, 0.13): coin_flat(b, x, -0.17, -0.014, 0.055)
    for sx in (-1, 1): b.quad(V(sx * 0.005, -0.3, -0.022), V(sx * 0.055, -0.29, -0.022), V(sx * 0.10, -0.47, -0.04), V(sx * 0.035, -0.49, -0.04), SealD); b.quad(V(sx * 0.005, -0.3, -0.02), V(sx * 0.035, -0.49, -0.038), V(sx * 0.10, -0.47, -0.038), V(sx * 0.055, -0.29, -0.02), SealD)
    b.turned((0, 0, 0), [(0, 0)], Seal, 3, 1) if False else b.cyl((0, -0.31, -0.016), (0, -0.31, -0.042), 0.06, 0.05, Seal, 9); b.cyl((0, -0.31, -0.042), (0, -0.31, -0.046), 0.032, 0.03, light(Seal, 0.15), 9)

def notice_thing(b, fn, height):
    """What is wanted, pressed flat on the paper like a painting of it."""
    k = 0.30 / height; b.stack.append(b.xf @ Matrix.Translation((0, 0.10 - 0.15, -0.05)) @ Matrix.Diagonal((k, k, k * 0.22, 1))); fn(b); b.stack.pop()

def notice_board(b, fn, height):
    """The board as it stands on every plaza (PropMeshes.NoticeBoard), with today's notice over the old ones."""
    for sx in (-1, 1): b.round_box((sx * 0.9, 1.0, 0), (0.17, 2.0, 0.17), 0.05, WoodD, 2); b.round_box((sx * 0.9, 0.06, 0), (0.26, 0.12, 0.26), 0.04, P.Stone, 2)
    b.box((0, 1.25, 0), (1.7, 1.0, 0.06), WoodL); b.box((0, 1.77, 0), (1.8, 0.06, 0.1), WoodD); b.box((0, 0.73, 0), (1.8, 0.06, 0.1), WoodD)
    for sz in (-1, 1): b.push((0, 2.0, sz * 0.17), axis=(1, 0, 0), deg=sz * 30); b.round_box((0, 0, 0), (2.1, 0.05, 0.4), 0.02, hexc('#c8553d'), 1); b.pop()
    for i, (x, y) in enumerate([(-0.62, 1.5), (-0.5, 1.05), (0.58, 1.45), (0.62, 1.0), (-0.2, 1.4), (0.3, 1.1)]):
        b.box((x, y, -0.04 - i * 0.002), (0.28, 0.33, 0.008), hexc('#fffaf2') if i % 3 else hexc('#f6e7c1'))
        for l in range(3): b.box((x, y + 0.08 - l * 0.06, -0.046 - i * 0.002), (0.19, 0.012, 0.004), hexc('#6a5548'))
    b.push((0.0, 1.24, -0.055), axis=(0, 0, 1), deg=-2.5); notice_paper(b); notice_thing(b, fn, height); b.pop()


def figure(b, x, z):
    b.capsule((x, 0.35, z), (x, 0.85, z), 0.2, hexc('#7fb6e0'), 12); b.sphere((x, 1.3, z), 0.28, hexc('#f2c9a0'), 10, 14)

def view(sc, at, eye, lens=50):
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((at[0], -at[2], at[1])), Vector((eye[0], -eye[2], eye[1])); co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()

def build():
    sc = sketch_scene('Trade', (14, 14, 14), {'grocer': (0.86, 0.9, 0.95), 'field': (0.42, 0.25, 0.11), 'wild': (0.16, 0.34, 0.10), **{k: (0.45, 0.38, 0.29) for k in ('jeweller', 'innkeeper', 'merchant', 'apothecary')}}.get(VIEW, (0.25, 0.5, 0.16)), 'TradeGround' + VIEW)
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.rotation_euler = (math.radians(48), 0, math.radians(200)); sun.data.energy = 3.2
    b = FB()
    wagons = {'grocer': grocer, 'jeweller': jeweller, 'innkeeper': innkeeper, 'merchant': merchant, 'apothecary': apothecary}
    if VIEW in wagons:
        wagons[VIEW](b); b.build(VIEW, 0, 0, sc); print(VIEW, len(b.f), 'faces')
        f = FB(); figure(f, 1.75, -1.0); f.build('figure', 0, 0, sc); view(sc, (0, 1.12, 0), (-2.2, 2.2, -6.0), 46)
    elif VIEW == 'notice':
        for k, (fn, h) in enumerate([(honey, 0.38), (pumpkin, 0.52), (winterberries, 0.34)]): b = FB(); notice_board(b, (lambda b, f=fn: f(b)), h); b.build('notice%d' % k, (1 - k) * 2.5, 0, sc); print('notice', len(b.f))
        f = FB(); figure(f, 0.0, -1.5) if False else None; view(sc, (0, 1.15, 0), (-1.2, 1.7, -6.2), 36)
    elif VIEW == 'field':
        field(b); b.build('field', 0, 0, sc); view(sc, (0, 0, 4.2), (0, 3.6, -6.5), 34)
    elif VIEW in ('wild', 'more'):
        # (as they stand in the world; as they go into the bag, all the same size)
        def bushed(b): bramble(b); [berry_spray(b, D(math.radians(q)) * 0.70 + UP * 0.48, 90 - q + 180) for q in (-90, -20, 200)]
        def holly(b): winterberry_bush(b); [winter_spray(b, D(math.radians(q)) * 0.22 + UP * 0.75, 90 - q + 180) for q in (-90, 10, 170)]
        def flower(b): b.stack.append(Matrix.Scale(1.5, 4)); edelweiss_grown(b); b.stack.pop()
        def many(f, s=1): return lambda b: (b.stack.append(Matrix.Scale(s, 4)), f(b), b.stack.pop())
        row = [(beans_grown, -3.3, 0), (lavender_grown, -2.4, 0), (bushed, -0.95, 0.2), (holly, 0.85, 0.2), (many(mushrooms, 1.5), 2.0, -0.3), (many(cockle, 1.5), 2.65, -0.4), (many(honey, 1.4), 3.25, 0), (clam, -2.3, -1.5), (flower, 0.0, -1.5), (many(glow_crystal, 1.5), 1.2, -1.5)] if VIEW == 'wild' else \
              [(many(f, k), -1.75 + i * 0.39, 0) for i, (f, k) in enumerate([(beans, 1.1), (honey, 0.75), (lavender, 0.95), (blackberries, 1.05), (mushrooms, 0.85), (cockle, 1.4), (lambda b: black_pearl(b, (0, 0.1, 0), 0.1), 1), (winterberries, 0.9), (glow_crystal, 0.9), (edelweiss, 1.0)])]
        for k, (fn, x, z) in enumerate(row): b = FB(); fn(b); b.build('wild%d' % k, -x, z, sc); print(k, len(b.f))
        view(sc, (0, 0.6, -0.5), (0, 2.6, -7.4), 32) if VIEW == 'wild' else view(sc, (0, 0.14, 0), (0, 0.9, -4.6), 38)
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
