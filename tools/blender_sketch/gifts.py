# What befriending looks like (Scripts/Friends/GiftMeshes.cs): the twelve gifts the town shops sell, two of every kind
# (sweet: a jar of plum jam, a honey cake; fine: a silk ribbon on its spool, a silver ring in a velvet box; cosy: a
# beeswax candle in a brass dish, a folded woollen scarf; outdoors: a carved bird whistle, a brass compass; hearty: a
# meat pie, a wheel of cheese with a wedge cut; curious: a book of tales, a ship in a bottle), the parcel a gift is
# wrapped in when it changes hands, and the shop: a market stall with a sloping striped awning, a counter and shelves
# with the wares on them, bunting, a hanging sign with a parcel on it and parcels stacked on a crate beside it.
# Game metres, y up, the stall's counter looks along -Z (Friends/Model/Shops.cs: the frame of a trader's wagon).
# It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/gifts.py -- out.png gifts|shop|snow samples width height
# or, in a live Blender (the MCP), exec it with VIEW set: it builds the scene "Gifts" and renders nothing.
import sys, os, math
ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else None
if ARG: OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
else: VIEW = globals().get('VIEW', 'shop')
S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())
def D(a): return Vector((math.cos(a), 0, math.sin(a)))

Wood, WoodD, WoodL, Iron = P.Wood, P.WoodDark, P.WoodLight, P.Iron
Gold, GoldD, Cream = hexc('#f2c14e'), hexc('#c98f2c'), hexc('#fff6e4')
Plum, PlumL, Cloth, Rope = hexc('#6b2a5a'), hexc('#9a4a86'), hexc('#d8473d'), P.Rope
Cake, CakeD, Glaze, Almond = hexc('#d99a4a'), hexc('#b8772f'), hexc('#f2b640'), hexc('#f3dfb8')
Silk, SilkD, Velvet, VelvetD, Satin, Silver, Gem = hexc('#e46f9a'), hexc('#c24f7c'), hexc('#2f3f8a'), hexc('#22306b'), hexc('#f4f0f6'), hexc('#d8dde6'), hexc('#5fc8e8')
Wax, WaxL, Brass, BrassD, Flame, FlameO = hexc('#f2c76a'), hexc('#f8dc94'), hexc('#d9a53a'), hexc('#a9792a'), hexc('#fff0a0'), hexc('#ffa53a')
WoolA, WoolB, WoolC = hexc('#c8453a'), hexc('#f3e7cf'), hexc('#4f8a5a')
BirdW, BirdD, BirdB = hexc('#d9a66a'), hexc('#a8743e'), hexc('#3f7fc8')
Crust, CrustD, Gravy = hexc('#e0a54a'), hexc('#bf7f2e'), hexc('#7a3f22')
Chz, ChzD, ChzIn = hexc('#f2c94c'), hexc('#d9a534'), hexc('#fbe08a')
Leather, LeatherD, Page = hexc('#7a3f2a'), hexc('#5a2c1d'), hexc('#f6ecd2')
Sea, Hull, Sail = hexc('#3b8fc0'), hexc('#7a4a2a'), hexc('#fbf5e6')
Paper, PaperD, Ribbon = hexc('#f4a6b8'), hexc('#d97f96'), hexc('#fff4dc')

# ---------------------------------------------------------------- sweet
def plum_jam(b):
    """A jar of dark jam, a red cloth tied over the lid with string, a cream label."""
    b.lathe((0, 0, 0), [(0, 0), (0.068, 0), (0.076, 0.014), (0.077, 0.135), (0.062, 0.155), (0.062, 0.17), (0, 0.17)], Plum, 18)
    b.lathe((0, 0, 0), [(0.0, 0.182), (0.05, 0.181), (0.068, 0.172), (0.074, 0.158), (0.09, 0.128), (0.086, 0.12)], Cloth, 18)
    for k in range(8):                                                                               # white spots on the cloth
        a = math.tau * k / 8; b.sphere(D(a) * 0.04 + UP * 0.182, 0.008, hexc('#fff2e8'), 3, 6)
    b.ring((0, 0.158, 0), 0.066, 0.005, Rope, 18, 5)
    b.round_box((0, 0.068, -0.075), (0.085, 0.055, 0.008), 0.004, Cream, 1)
    b.round_box((0, 0.068, -0.079), (0.05, 0.008, 0.003), 0.001, PlumL, 1)

def honey_cake(b):
    """A round cake on a plate, glazed with honey that runs down its side, three almonds on top."""
    b.lathe((0, 0, 0), [(0, 0), (0.17, 0), (0.175, 0.012), (0.15, 0.018), (0, 0.016)], Cream, 24)
    b.lathe((0, 0.016, 0), [(0, 0), (0.125, 0), (0.13, 0.01), (0.13, 0.075), (0, 0.078)], Cake, 22)
    b.lathe((0, 0.016, 0), [(0, 0.098), (0.09, 0.096), (0.128, 0.086), (0.137, 0.07), (0.133, 0.062)], Glaze, 22)
    for k in range(9):
        a = math.tau * k / 9 + 0.2; ln = 0.02 + 0.025 * H(301, k)
        b.capsule(D(a) * 0.134 + UP * (0.078 - ln), D(a) * 0.134 + UP * 0.076, 0.011, Glaze, 6)
    for k in range(3):
        a = math.tau * k / 3 + 0.5; b.push(D(a) * 0.045 + UP * 0.118, axis=(0, 1, 0), deg=-math.degrees(a)); b.ellipsoid((0, 0, 0), (0.028, 0.008, 0.016), Almond, 4, 8); b.pop()

# ---------------------------------------------------------------- fine
def silk_ribbon(b):
    """A spool of rose silk standing on end, its loose end curling out in front."""
    for y in (0.0, 0.115): b.cyl((0, y, 0), (0, y + 0.018, 0), 0.075, 0.075, WoodL, 16)
    b.cyl((0, 0.018, 0), (0, 0.115, 0), 0.062, 0.062, Silk, 18)
    for y in (0.04, 0.07, 0.095): b.ring((0, y, 0), 0.063, 0.003, SilkD, 18, 4)
    path = [(0.062, 0.075, -0.0), (0.075, 0.06, -0.06), (0.06, 0.04, -0.11), (0.02, 0.02, -0.14), (-0.035, 0.012, -0.14), (-0.075, 0.012, -0.11), (-0.09, 0.012, -0.06)]
    b.sweep(path, [0.003] * 7, [0.026] * 7, Silk, 8, 6)

def silver_ring(b):
    """A velvet box, open, its lid back; a silver ring with a blue stone stands in the satin."""
    b.round_box((0, 0.035, 0), (0.12, 0.07, 0.11), 0.012, Velvet, 2)
    b.round_box((0, 0.068, 0), (0.1, 0.012, 0.09), 0.004, Satin, 1)
    b.push((0, 0.07, 0.055), axis=(1, 0, 0), deg=105); b.round_box((0, 0.0, -0.055), (0.12, 0.028, 0.11), 0.01, VelvetD, 2); b.round_box((0, -0.016, -0.055), (0.1, 0.006, 0.09), 0.003, Satin, 1); b.pop()
    b.push((0, 0.1, -0.005), axis=(1, 0, 0), deg=90); b.ring((0, 0, 0), 0.03, 0.0065, Silver, 20, 6); b.pop()
    b.sphere((0, 0.137, -0.005), 0.012, Gem, 5, 8); b.cyl((0, 0.122, -0.005), (0, 0.13, -0.005), 0.009, 0.011, Silver, 8)

# ---------------------------------------------------------------- cosy
def candle(b):
    """A fat beeswax candle in a brass dish with a ring to hold it by, a little flame on top."""
    b.lathe((0, 0, 0), [(0, 0), (0.1, 0), (0.115, 0.018), (0.11, 0.024), (0.09, 0.012), (0, 0.012)], Brass, 18)
    b.push((0.11, 0.02, 0), axis=(1, 0, 0), deg=90); b.ring((0.025, 0, 0), 0.025, 0.006, BrassD, 12, 5); b.pop()
    b.cyl((0, 0.012, 0), (0, 0.16, 0), 0.052, 0.05, Wax, 14)
    b.lathe((0, 0.16, 0), [(0, -0.004), (0.035, -0.002), (0.05, 0.0), (0.052, -0.008)], WaxL, 14)
    for k in range(4):
        a = math.tau * k / 4 + 0.6; b.capsule(D(a) * 0.05 + UP * (0.14 - 0.03 * H(330, k)), D(a) * 0.05 + UP * 0.158, 0.008, WaxL, 5)
    b.cyl((0, 0.158, 0), (0, 0.178, 0), 0.004, 0.003, P.Ink, 5)
    b.ellipsoid((0, 0.2, 0), (0.016, 0.03, 0.016), FlameO, 6, 8); b.ellipsoid((0, 0.196, 0), (0.009, 0.018, 0.009), Flame, 5, 8)

def scarf(b):
    """A woollen scarf folded in three, in red, cream and green stripes, its fringed end hanging over the front."""
    W, T, Dd = 0.24, 0.026, 0.13
    for l in range(3):
        y = T * 0.5 + l * T; dz = 0.006 * (l % 2)
        for i in range(6):
            x0 = -W / 2 + i * W / 6; b.round_box((x0 + W / 12, y, dz), (W / 6 + 0.002, T, Dd), 0.011, [WoolA, WoolB, WoolC][i % 3], 1)
    # the end over the front edge, then the fringe
    for i in range(6):
        x0 = -W / 2 + i * W / 6 + W / 12; c = [WoolA, WoolB, WoolC][i % 3]
        b.round_box((x0, T * 2.2, -Dd / 2 - 0.006), (W / 6 + 0.002, T * 3.6, 0.022), 0.009, c, 1)
    for k in range(9):
        x = -W / 2 + 0.015 + k * (W - 0.03) / 8; b.blade((x, 0.01, -Dd / 2 - 0.01), (x + 0.004, -0.03, -Dd / 2 - 0.02), 0.012, WoolB if k % 2 else WoolA, 0.1, 2)

# ---------------------------------------------------------------- outdoors
def bird_whistle(b):
    """A carved wooden bird with painted wings, sitting; one blows in its tail."""
    b.lump((0, 0.065, 0.005), (0.055, 0.05, 0.075), BirdW, 340, 1, 0.08)
    b.lump((0, 0.115, -0.055), (0.04, 0.038, 0.04), BirdW, 341, 1, 0.07)
    b.cyl((0, 0.112, -0.09), (0, 0.108, -0.125), 0.014, 0.002, hexc('#e8a03a'), 6)
    for s in (-1, 1):
        b.sphere((s * 0.03, 0.125, -0.075), 0.007, P.Ink, 3, 6)
        b.push((s * 0.045, 0.075, 0.01), axis=(0, 0, 1), deg=s * 18); b.ellipsoid((0, 0, 0), (0.012, 0.03, 0.055), BirdB, 5, 8); b.pop()
    b.blade((0, 0.075, 0.06), (0, 0.1, 0.125), 0.04, BirdD, 0.1, 2)
    b.cyl((0, 0.09, 0.085), (0, 0.1, 0.13), 0.009, 0.009, P.Ink, 6)
    b.lathe((0, 0, 0.0), [(0, 0), (0.05, 0), (0.05, 0.018), (0, 0.018)], BirdD, 12)

def compass(b):
    """A brass compass, its lid open behind it: a white face, a red needle, the north marked."""
    b.cyl((0, 0, 0), (0, 0.028, 0), 0.07, 0.07, Brass, 22); b.cyl((0, 0.028, 0), (0, 0.032, 0), 0.062, 0.062, Cream, 22)
    b.ring((0, 0.031, 0), 0.064, 0.005, BrassD, 22, 4)
    for k in range(8):
        a = math.tau * k / 8; b.box((math.cos(a) * 0.05, 0.033, math.sin(a) * 0.05), (0.008 if k % 2 else 0.012, 0.002, 0.008 if k % 2 else 0.012), P.Ink)
    b.push((0, 0.036, 0), 30)
    b.quad(V(-0.008, 0, 0), V(0, 0, -0.048), V(0.008, 0, 0), V(0, 0, 0.0), hexc('#d8473d')); b.quad(V(-0.008, 0, 0), V(0, 0, 0), V(0.008, 0, 0), V(0, 0, 0.048), hexc('#3a3a46'))
    b.pop(); b.sphere((0, 0.037, 0), 0.006, BrassD, 3, 6)
    b.push((0, 0.028, 0.07), axis=(1, 0, 0), deg=100); b.cyl((0, 0, -0.07), (0, 0.012, -0.07), 0.07, 0.07, Brass, 22); b.cyl((0, -0.002, -0.07), (0, 0.0, -0.07), 0.058, 0.058, BrassD, 22); b.pop()
    b.push((0, 0.014, -0.074), axis=(1, 0, 0), deg=90); b.ring((0, 0, -0.012), 0.012, 0.004, BrassD, 10, 4); b.pop()

# ---------------------------------------------------------------- hearty
def meat_pie(b):
    """A golden pie in its dish, the crust crimped round the rim, a pastry leaf and two slits on top."""
    b.lathe((0, 0, 0), [(0, 0), (0.11, 0), (0.135, 0.045), (0.14, 0.05), (0.13, 0.05), (0, 0.04)], hexc('#c8553d'), 22)
    b.lathe((0, 0.0, 0), [(0, 0.11), (0.06, 0.105), (0.1, 0.085), (0.125, 0.06), (0.13, 0.052)], Crust, 22)
    for k in range(18):
        a = math.tau * k / 18; b.ellipsoid(D(a) * 0.128 + UP * 0.056, (0.016, 0.012, 0.016), CrustD if k % 2 else Crust, 4, 6)
    for s in (-1, 1): b.push((s * 0.04, 0.104, 0.02), axis=(1, 0, 0), deg=-8 * s); b.box((0, 0, 0), (0.008, 0.006, 0.04), Gravy); b.pop()
    b.push((0, 0.112, -0.02), 35); b.ellipsoid((0, 0, 0), (0.045, 0.008, 0.022), light(Crust, 0.12), 4, 10); b.box((0, 0.006, 0), (0.07, 0.002, 0.003), CrustD); b.pop()

def cheese(b):
    """A small wheel of cheese with one wedge cut and leaning against it, holes in the cut faces."""
    R, Hh, cut0, cut1, n = 0.13, 0.085, math.radians(-70), math.radians(-25), 22
    angs = [cut1 + (math.tau - (cut1 - cut0)) * k / n for k in range(n + 1)]
    for k in range(n):
        a0, a1 = angs[k], angs[k + 1]
        p0, p1 = D(a0) * R, D(a1) * R
        b.quad(V(0, Hh, 0), p1 + UP * Hh, p0 + UP * Hh, V(0, Hh, 0), Chz)                           # top
        b.quad(V(0, 0, 0), p0, p1, V(0, 0, 0), ChzD)                                                 # bottom
        b.quad(p0, p0 + UP * Hh, p1 + UP * Hh, p1, ChzD)                                             # the rind
    for a in (cut0, cut1):
        p = D(a) * R; b.quad(V(0, 0, 0), V(0, Hh, 0), p + UP * Hh, p, ChzIn)
        for k in range(2): b.cyl(D(a) * R * (0.35 + 0.3 * k) + UP * Hh * (0.35 + 0.3 * (k % 2)) + D(a + 1.57) * 0.002, D(a) * R * (0.35 + 0.3 * k) + UP * Hh * (0.35 + 0.3 * (k % 2)) - D(a + 1.57) * 0.004, 0.01, 0.01, ChzD, 6)
    # the wedge, lying in front
    b.push((0.0, 0.0, -0.17), 20)
    w = [V(0, 0, 0), D(math.radians(-25)) * 0.12, D(math.radians(25)) * 0.12]
    b.quad(w[0] + UP * 0.07, w[2] + UP * 0.07, w[1] + UP * 0.07, w[0] + UP * 0.07, ChzIn)
    b.quad(w[1], w[1] + UP * 0.07, w[2] + UP * 0.07, w[2], ChzD)
    for i in (0, 1): q = w[1 + i]; b.quad(w[0], w[0] + UP * 0.07, q + UP * 0.07, q, ChzIn)
    b.pop()

# ---------------------------------------------------------------- curious
def book(b):
    """A thick book of tales bound in leather, a gold star on the cover, a clasp, a red ribbon to keep the place."""
    b.push((0, 0, 0), -12)
    b.round_box((0, 0.012, 0), (0.17, 0.016, 0.23), 0.006, LeatherD, 1)
    b.round_box((0.004, 0.042, 0), (0.158, 0.046, 0.216), 0.004, Page, 1)
    for k in range(5): b.box((0.084, 0.024 + k * 0.009, 0), (0.002, 0.002, 0.21), hexc('#d8cdb2'))
    b.round_box((0, 0.072, 0), (0.17, 0.016, 0.23), 0.006, Leather, 1)
    b.round_box((-0.084, 0.042, 0), (0.016, 0.074, 0.23), 0.008, LeatherD, 1)
    star = [V(math.cos(math.tau * k / 10 - math.pi / 2) * (0.045 if k % 2 == 0 else 0.019), 0.081, math.sin(math.tau * k / 10 - math.pi / 2) * (0.045 if k % 2 == 0 else 0.019)) for k in range(10)]
    for k in range(10): b.quad(V(0, 0.081, 0), star[k], star[(k + 1) % 10], V(0, 0.081, 0), Gold)
    b.round_box((0.088, 0.042, 0), (0.012, 0.03, 0.04), 0.003, Gold, 1); b.round_box((0.07, 0.078, 0), (0.04, 0.004, 0.036), 0.002, Gold, 1)
    b.sweep([(0.02, 0.06, 0.11), (0.03, 0.04, 0.13), (0.035, 0.005, 0.15)], [0.012] * 3, [0.002] * 3, hexc('#c8453a'), 6, 6)
    b.pop()

def ship_hull(b):
    """The little three-master inside the bottle: a hull, masts and full sails, on a blue sea."""
    b.ellipsoid((0, 0.0, 0), (0.026, 0.008, 0.115), Sea, 5, 12)
    b.push((0, 0.012, 0)); b.lump((0, 0, 0), (0.02, 0.016, 0.075), Hull, 351, 1, 0.05); b.box((0, 0.012, 0), (0.034, 0.004, 0.12), WoodL); b.pop()
    for k, z in enumerate((-0.04, 0.0, 0.04)):
        h = (0.085, 0.1, 0.075)[k]
        b.cyl((0, 0.02, z), (0, 0.02 + h, z), 0.0025, 0.002, WoodD, 5)
        for j, (y, w) in enumerate(((0.04, 0.034), (0.07, 0.026))):
            if y + 0.02 > h + 0.01: continue
            b.quad(V(-w / 2, 0.02 + y + 0.014, z - 0.004), V(w / 2, 0.02 + y + 0.014, z - 0.004), V(w / 2 + 0.003, 0.02 + y - 0.012, z - 0.009), V(-w / 2 - 0.003, 0.02 + y - 0.012, z - 0.009), Sail)
    b.quad(V(0, 0.06, -0.08), V(0, 0.022, -0.11), V(0, 0.022, -0.06), V(0, 0.06, -0.08), Sail)

def ship_cradle(b):
    """The bottle's two wooden cradles and its cork."""
    for z in (-0.07, 0.07): b.round_box((0, 0.014, z), (0.07, 0.028, 0.025), 0.006, WoodD, 1)
    b.cyl((0, 0.055, -0.205), (0, 0.055, -0.235), 0.017, 0.019, hexc('#c9a26a'), 8)

def ship_bottle_glass(b):
    """The bottle on its side (see-through in the game: Friends/GiftMeshes.cs)."""
    b.push((0, 0.055, 0), axis=(1, 0, 0), deg=90)
    b.lathe((0, -0.12, 0), [(0, 0), (0.05, 0), (0.054, 0.02), (0.054, 0.19), (0.04, 0.23), (0.018, 0.26), (0.018, 0.33), (0.0, 0.33)], hexc('#cfe8ef'), 18)
    b.pop()

def ship_in_bottle(b, glass=True):
    b.push((0, 0.024, 0.0)); ship_hull(b); b.pop(); ship_cradle(b)
    if glass: ship_bottle_glass(b)

# ---------------------------------------------------------------- the parcel
def parcel(b, s=1.0, paper=Paper, ribbon=Ribbon):
    """A box wrapped in paper, a ribbon tied round it both ways and a bow on top."""
    b.push((0, 0, 0)); b.stack[-1] = b.xf @ Matrix.Scale(s, 4)
    b.round_box((0, 0.075, 0), (0.18, 0.15, 0.16), 0.01, paper, 1)
    b.box((0, 0.075, 0), (0.183, 0.153, 0.03), ribbon); b.box((0, 0.075, 0), (0.03, 0.153, 0.163), ribbon)
    for sd in (-1, 1):
        b.push((sd * 0.03, 0.165, 0), axis=(0, 0, 1), deg=sd * 25); b.ellipsoid((0, 0, 0), (0.036, 0.018, 0.022), ribbon, 5, 10); b.pop()
        b.blade((0, 0.155, 0), (sd * 0.05, 0.152, -0.06), 0.022, ribbon, 0.1, 2)
    b.sphere((0, 0.162, 0), 0.014, dark(ribbon, 0.06), 4, 8)
    b.pop()

GIFTS = [('plum_jam', plum_jam), ('honey_cake', honey_cake), ('silk_ribbon', silk_ribbon), ('silver_ring', silver_ring), ('candle', candle), ('scarf', scarf),
         ('bird_whistle', bird_whistle), ('compass', compass), ('meat_pie', meat_pie), ('cheese', cheese), ('book_of_tales', book), ('ship_in_bottle', ship_in_bottle)]

# ---------------------------------------------------------------- the stall
HL, FZ, BZ = 1.4, -0.75, 0.75
def stall(b, c1, c2, wares, snow=False):
    """A market stall in a wagon's room (x along the counter, the counter toward -z): posts, a counter of painted boards,
    two shelves at the back, an awning sloping down to the front in stripes with a scalloped edge, bunting, a sign with a
    parcel on it hanging under the awning, parcels on a crate at its side. The wares (gift ids) stand on the counter and
    the shelves."""
    for sx in (-1, 1):
        x = sx * (HL - 0.08)
        b.round_box((x, 1.1, FZ + 0.12), (0.11, 2.2, 0.11), 0.03, WoodD, 2)                         # the posts, the back ones higher
        b.round_box((x, 1.25, BZ - 0.08), (0.11, 2.5, 0.11), 0.03, WoodD, 2)
        b.beam((x, 0.2, FZ + 0.12), (x, 0.2, BZ - 0.08), 0.05, 0.07, WoodD)
        b.round_box((x, 0.55, -0.1), (0.04, 0.7, 1.3), 0.01, dark(WoodL, 0.06), 1)                   # side boards
    b.round_box((0, 0.48, FZ + 0.34), (2 * HL - 0.1, 0.06, 0.4), 0.015, Wood, 1)                   # the counter's shelf below
    for i in range(7):                                                                              # its front, painted boards
        x = -HL + 0.06 + (2 * HL - 0.12) * (i + 0.5) / 7
        b.round_box((x, 0.47, FZ + 0.0), ((2 * HL - 0.12) / 7 - 0.012, 0.86, 0.05), 0.015, c1 if i % 2 == 0 else light(c1, 0.25), 2)
    b.round_box((0, 0.93, FZ + 0.16), (2 * HL + 0.06, 0.06, 0.46), 0.02, WoodL, 2)                  # the counter top
    for y in (1.15, 1.55):                                                                          # shelves at the back
        b.round_box((0, y, BZ - 0.16), (2 * HL - 0.12, 0.045, 0.3), 0.012, Wood, 1)
    for i in range(9): b.round_box((-HL + 0.08 + (2 * HL - 0.16) * (i + 0.5) / 9, 1.2, BZ - 0.02), ((2 * HL - 0.16) / 9 - 0.006, 2.1, 0.04), 0.012, shade(Wood, (H(901, i) - 0.5) * 0.14), 1)
    # the awning: from the back's top down to the front, over the posts and a little out
    zb, yb, zf, yf, n = BZ + 0.05, 2.5, FZ - 0.35, 2.12, 8
    sw = (2 * HL + 0.3) / n
    for i in range(n):
        xa = -HL - 0.15 + i * sw; xb = xa + sw; col = c1 if i % 2 == 0 else c2
        b.quad(V(xa, yb, zb), V(xb, yb, zb), V(xb, yf, zf), V(xa, yf, zf), col)
        b.quad(V(xa, yb - 0.03, zb), V(xa, yf - 0.03, zf), V(xb, yf - 0.03, zf), V(xb, yb - 0.03, zb), dark(col, 0.12))
        b.push(((xa + xb) / 2, yf - 0.01, zf), axis=(0, 0, 1), deg=180); b.ellipsoid((0, 0, 0), (sw / 2, 0.13, 0.025), col, 4, 12, 0.0); b.pop()   # the scallops
    b.beam((-HL - 0.15, yf, zf), (HL + 0.15, yf, zf), 0.05, 0.05, WoodL); b.beam((-HL - 0.15, yb, zb), (HL + 0.15, yb, zb), 0.05, 0.05, WoodL)
    for sx in (-1, 1): b.beam((sx * (HL - 0.08), 2.2, FZ + 0.12), (sx * (HL - 0.08), yf, zf), 0.04, 0.04, WoodD)
    if snow:
        for i in range(9): b.lump((-1.25 + i * 0.31, (yb + yf) / 2 + 0.05, (zb + zf) / 2 + (H(911, i) - 0.5) * 0.2), (0.24, 0.07, 0.62), hexc('#f4f8fc'), 912 + i, 1, 0.12)
    # bunting along the front, under the awning
    for i in range(11):
        x = -HL + 0.05 + i * (2 * HL - 0.1) / 10; sag = 0.06 * math.sin(math.pi * i / 10)
        b.quad(V(x - 0.1, 2.0 - sag, FZ - 0.12), V(x + 0.1, 2.0 - sag, FZ - 0.12), V(x, 1.82 - sag, FZ - 0.12), V(x, 1.82 - sag, FZ - 0.12), [hexc('#f2b640'), c1, hexc('#5fae4b'), hexc('#4aa3c8')][i % 4])
    # the sign: a board standing on the awning's front edge, a parcel painted on it
    sy, sz = yf + 0.27, zf + 0.02
    for dx in (-0.36, 0.36): b.beam((dx, yf, sz + 0.02), (dx, sy + 0.05, sz + 0.02), 0.04, 0.04, WoodD)
    b.round_box((0, sy, sz), (0.95, 0.42, 0.05), 0.04, WoodD, 2); b.round_box((0, sy, sz - 0.015), (0.86, 0.34, 0.03), 0.03, Cream, 1)
    b.push((0, sy - 0.135, sz - 0.035)); b.stack[-1] = b.xf @ Matrix.Diagonal((1.6, 1.6, 0.15, 1)); parcel(b, 1.0, c1, Gold); b.pop()
    for sx in (-1, 1): b.push((sx * 0.3, sy - 0.02, sz - 0.035)); b.stack[-1] = b.xf @ Matrix.Diagonal((1, 1, 0.3, 1)); b.sphere((0, 0, 0), 0.035, hexc('#f25f84'), 4, 8); b.pop()
    # parcels on a crate beside it
    cx = 1.95
    b.round_box((cx, 0.22, 0.0), (0.6, 0.44, 0.5), 0.03, WoodL, 2)
    for k in range(3): b.round_box((cx, 0.22, -0.252), (0.6, 0.05, 0.01), 0.005, dark(WoodL, 0.1), 1) if False else None
    b.push((cx - 0.13, 0.44, -0.06), 15); parcel(b, 1.2, c1, Ribbon); b.pop()
    b.push((cx + 0.14, 0.44, 0.08), -20); parcel(b, 1.0, hexc('#8fd0b8'), Gold); b.pop()
    b.push((cx + 0.0, 0.44 + 0.18, 0.0), 40); parcel(b, 0.8, Gold, hexc('#c8453a')); b.pop()
    # the wares
    spots = [(-0.95, 0.96, FZ + 0.2, 25), (-0.38, 0.96, FZ + 0.2, -10), (0.9, 0.96, FZ + 0.2, -25), (-0.85, 1.575, BZ - 0.16, 0), (0.9, 1.575, BZ - 0.16, 0), (-0.85, 1.175, BZ - 0.16, 0)]
    fns = dict(GIFTS)
    for (x, y, z, yaw), w in zip(spots, wares):
        b.push((x, y, z), yaw); b.stack[-1] = b.xf @ Matrix.Scale(1.7, 4); fns[w](b) if w != 'ship_in_bottle' else ship_in_bottle(b, False); b.pop()

def figure(b, x, z, y=0):
    b.capsule((x, y + 0.35, z), (x, y + 0.85, z), 0.2, hexc('#7fb6e0'), 12); b.sphere((x, y + 1.3, z), 0.28, hexc('#f2c9a0'), 10, 14)

def view(sc, at, eye, lens=50):
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((at[0], -at[2], at[1])), Vector((eye[0], -eye[2], eye[1])); co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()

def glassy(ob):
    m = bpy.data.materials.get('Glass') or bpy.data.materials.new('Glass'); m.use_nodes = True
    bsdf = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value = (0.8, 0.93, 0.97, 1); bsdf.inputs['Alpha'].default_value = 0.25; bsdf.inputs['Roughness'].default_value = 0.05
    try: m.surface_render_method = 'BLENDED'
    except Exception: pass
    ob.data.materials.clear(); ob.data.materials.append(m)

def build():
    snow = VIEW == 'snow'
    sc = sketch_scene('Gifts', (14, 14, 14), (0.86, 0.9, 0.95) if snow else (0.45, 0.38, 0.29) if VIEW != 'gifts' else (0.62, 0.52, 0.40), 'GiftGround' + VIEW)
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.rotation_euler = (math.radians(48), 0, math.radians(200)); sun.data.energy = 3.2
    if VIEW == 'gifts':
        row = GIFTS + [('parcel', lambda b: parcel(b))]
        for k, (name, fn) in enumerate(row):
            x = -1.26 + (k % 7) * 0.42; z = 0.0 if k < 7 else 0.5
            b = FB()
            if name == 'ship_in_bottle':
                ship_in_bottle(b, False); b.build(name, -x, z, sc); g = FB(); ship_bottle_glass(g); glassy(g.build(name + '_glass', -x, z, sc))
            else: fn(b); b.build(name, -x, z, sc)
            print(name, len(b.f), 'faces')
        view(sc, (0, 0.06, 0.22), (0, 1.45, -3.0), 38)
    else:
        b = FB(); c1, c2 = (hexc('#e46f8a'), hexc('#fff3e0')) if not snow else (hexc('#3fa7b8'), hexc('#fff3e0'))
        wares = ['plum_jam', 'silver_ring', 'scarf', 'compass', 'book_of_tales', 'cheese'] if not snow else ['honey_cake', 'silk_ribbon', 'candle', 'bird_whistle', 'meat_pie', 'ship_in_bottle']
        stall(b, c1, c2, wares, snow); b.build('stall', 0, 0, sc); print('stall', len(b.f), 'faces')
        f = FB(); figure(f, 0.15, 0.22); f.build('keeper', 0, 0, sc)
        f = FB(); figure(f, 0.0, -1.95); f.build('customer', 0, 0, sc)
        view(sc, (0, 1.25, 0), (2.6, 2.1, -6.2), 42)
    if ARG:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True
        sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.35
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
        sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)

build()
