# The bags one carries things in (game metres, y up, fronts at -z, standing on y = 0), each bigger than the last and to be told from the
# others by its outline: the shoulder bag one starts with, a canvas knapsack tied shut with rope, a leather rucksack with a flap and
# side pockets, a wanderer's pack under a bedroll with a cup and a coil of rope, a pedlar's frame with drawers and a bundle, and the
# dwarves' strongpack bound in steel. Ported to Bag/BagMeshes.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/baglook.py -- OUT.png VIEW SAMPLES W H   (VIEW: front, back)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'catchlook.py').read().rsplit('if bpy.app.background:', 1)[0])

BRASS, STEEL, GOLDY, ROPE = hexc('#e3b54e'), hexc('#b9bec7'), hexc('#f2c14e'), hexc('#cba56a')
def soft(b, c, r, e, m, col, lat=12, lon=20, sag=0.0):
    """A stuffed bag: a superellipsoid, fuller below than above by sag."""
    g = []
    for i in range(lat + 1):
        th = math.pi * i / lat; row = []
        for j in range(lon):
            ph = math.tau * j / lon; d = V(math.sin(th) * math.sin(ph), math.cos(th), -math.sin(th) * math.cos(ph))
            h = ((abs(d.x) / r[0]) ** e + (abs(d.z) / r[2]) ** e) ** (m / e) + (abs(d.y) / r[1]) ** m; q = d * h ** (-1 / m); k = 1 - sag * q.y / r[1]
            row.append(V(c[0] + q.x * k, c[1] + q.y, c[2] + q.z * k))
        g.append(row + [row[0]])
    grid(b, g, col)
def flat(b, pts, w, th, col, seg=12):
    """A strap or a flap: a flat band w wide across x, along pts (in the y-z plane, or anywhere the band faces up or out)."""
    n = len(pts); b.sweep([V(*p) for p in pts], w if isinstance(w, list) else [w / 2] * n, [th / 2] * n, col, seg, n=4.0)
def buckle(b, x, y, z, s=1.0, metal=BRASS):
    """A square ring with its pin, on a strap that runs down the front."""
    for q in (-1, 1): b.round_box((x + q * .017 * s, y, z), (.007 * s, .036 * s, .008), .002, metal, 1); b.round_box((x, y + q * .016 * s, z), (.04 * s, .007 * s, .008), .002, metal, 1)
    b.round_box((x, y - .002, z - .003), (.005 * s, .03 * s, .005), .001, metal, 1)
def shoulder(b, x, y0, y1, z, col, w=.045, out=.07):
    """The two straps one carries it by, on its back."""
    for q in (-1, 1): b.sweep([V(q * x * .7, y1, z - .02), V(q * x * .8, y1 - .01, z + out * .75), V(q * x, (y0 + y1) / 2 + .03, z + out), V(q * x * 1.12, y0 + .06, z + out * .6), V(q * x * 1.1, y0, z - .02)], [w / 2] * 5, [.006] * 5, col, 8, n=4.0)
def stitches(b, pts, col, z=0.0, k=9):
    for i in range(k): f = i / (k - 1); p = V(*pts[0]).lerp(V(*pts[1]), f); b.round_box(tuple(p), (.013 if abs(pts[1][0] - pts[0][0]) > .01 else .004, .004 if abs(pts[1][0] - pts[0][0]) > .01 else .013, .004), .001, col, 1)
def roll(b, y, z, half, r, col, inner, seed=0):
    """A blanket rolled up, lying along x, its edge showing as a spiral at either end."""
    b.cyl((-half, y, z), (half, y, z), r, r, col, 16)
    for q in (-1, 1): b.tube([V(q * (half + .002), y, z) + V(0, math.sin(t * .8), math.cos(t * .8)) * r * (.16 + .072 * t) for t in range(0, 11)], .008, inner, 5, True)

def bag0(b):
    L = hexc('#9a6239'); LD = shade(L, -.2); TH = hexc('#e8c992')
    soft(b, (0, .135, 0), (.17, .135, .072), 3.4, 3.0, L, sag=.08)
    flat(b, [(0, .235, .066), (0, .275, .02), (0, .272, -.035), (0, .225, -.083), (0, .13, -.09)], [.15, .158, .162, .165, .15], .014, LD)
    stitches(b, ((-.125, .142, -.098), (.125, .142, -.098)), TH, k=9)
    flat(b, [(0, .19, -.099), (0, .14, -.102), (0, .085, -.088)], .034, .008, shade(L, -.38)); buckle(b, 0, .125, -.107)
    b.sweep([V(-.165, .19, 0), V(-.175, .3, 0), V(-.1, .43, .01), V(0, .47, .015), V(.1, .43, .01), V(.175, .3, 0), V(.165, .19, 0)], [.017] * 7, [.005] * 7, LD, 8, n=4.0)
    for q in (-1, 1): b.lathe((q * .172, .19, 0), [(0, -.012), (.013, -.008), (.013, .008), (0, .012)], BRASS, 10)

def bag1(b):
    C = hexc('#d3bd86'); CD = shade(C, -.16); R = hexc('#c8553d')
    soft(b, (0, .185, 0), (.185, .185, .145), 2.5, 2.5, C, sag=.12, lon=22)
    m = 22; pr = [(.125, .32), (.075, .362), (.05, .385), (.053, .4), (.088, .43), (.105, .452), (.094, .45), (.05, .42), (0, .4)]           # gathered at the neck, ruffled over it
    g = [[V(math.sin(math.tau * j / m), 0, -math.cos(math.tau * j / m) * .85) * r * (1 + (.1 if j % 2 else -.1) * (.4 + i * .1)) + V(0, h, 0) for j in range(m)] for i, (r, h) in enumerate(pr)]; grid(b, [row + [row[0]] for row in g], C)
    for k in range(3): b.lathe((0, .383 + .011 * k, 0), [(.05, -.007), (.059, 0), (.05, .007)], shade(ROPE, -.05 * k), 16, sz=.88)
    for q in (-1, 1): b.tube([V(q * .006, .395, -.056), V(q * .045, .42, -.08), V(q * .07, .395, -.085), V(q * .035, .375, -.075), V(q * .004, .39, -.06)], .006, ROPE, 6); b.tube([V(q * .006, .388, -.06), V(q * .03, .34, -.125), V(q * .036, .29, -.15)], .006, ROPE, 6); b.lump((q * .036, .284, -.152), (.011, .013, .011), ROPE, 3, 1, .1)
    b.push((.055, .19, -.14), axis=(0, 0, 1), deg=9); b.round_box((0, 0, 0), (.105, .095, .014), .005, R, 1); [stitches(b, ((-.042, q * .04, -.009), (.042, q * .04, -.009)), hexc('#f7e9c8'), k=5) for q in (-1, 1)]; [stitches(b, ((q * .046, -.026, -.009), (q * .046, .026, -.009)), hexc('#f7e9c8'), k=3) for q in (-1, 1)]; b.pop()
    shoulder(b, .1, .05, .33, .115, ROPE, .026)

def bag2(b):
    L = hexc('#a8582f'); LD = shade(L, -.24); LL = shade(L, .14); TH = hexc('#f0d3a0')
    soft(b, (0, .225, 0), (.195, .225, .135), 3.4, 3.4, L, sag=.05, lon=24)
    for q in (-1, 1):
        soft(b, (q * .205, .15, .005), (.052, .1, .085), 3, 3, LL, 8, 14); b.sweep([V(q * .18, .247, 0), V(q * .225, .244, 0), V(q * .262, .195, 0)], [.07, .072, .06], [.006] * 3, LD, 10, n=4.0); b.lathe((q * .268, .2, 0), [(0, -.01), (.011, -.007), (.011, .007), (0, .01)], BRASS, 10)
    soft(b, (0, .135, -.135), (.125, .095, .04), 3.6, 3.4, LL, 8, 18)
    flat(b, [(0, .4, .13), (0, .455, .06), (0, .462, -.05), (0, .415, -.135), (0, .32, -.158), (0, .245, -.152)], [.155, .175, .19, .195, .19, .165], .018, LD, 14)
    flat(b, [(0, .225, -.155), (0, .228, -.18), (0, .17, -.187)], [.118, .125, .11], .012, LD); stitches(b, ((-.14, .262, -.164), (.14, .262, -.164)), TH, k=11)
    for q in (-1, 1): flat(b, [(q * .09, .36, -.166), (q * .09, .25, -.17), (q * .09, .2, -.188), (q * .09, .11, -.18)], .03, .008, hexc('#5a3320')); buckle(b, q * .09, .215, -.196)
    b.tube([V(-.05, .455, .06), V(-.045, .495, .06), V(.045, .495, .06), V(.05, .455, .06)], .009, LD, 8)
    shoulder(b, .115, .05, .42, .115, LD, .05)

def bag3(b):
    G = hexc('#4f7a52'); GD = shade(G, -.2); L = hexc('#7a4a2a'); LD = shade(L, -.25); W = hexc('#c8453a'); WL2 = hexc('#f3e7cf')
    soft(b, (0, .29, 0), (.225, .28, .16), 3.4, 3.6, G, sag=.05, lon=24); soft(b, (0, .11, 0), (.236, .115, .172), 3.8, 3.2, L, 8, 24)
    flat(b, [(0, .5, .15), (0, .565, .07), (0, .57, -.06), (0, .52, -.16), (0, .41, -.182), (0, .335, -.176)], [.18, .2, .215, .22, .215, .19], .02, GD, 14); flat(b, [(0, .35, -.192), (0, .333, -.191), (0, .322, -.185)], .39, .012, L)
    for q in (-1, 1):
        soft(b, (q * .1, .17, -.168), (.085, .1, .045), 3.4, 3.2, shade(G, .12), 8, 16); flat(b, [(q * .1, .262, -.15), (q * .1, .268, -.195), (q * .1, .2, -.217)], [.075, .082, .07], .012, L); b.lathe((q * .1, .213, -.222), [(0, -.011), (.012, -.008), (.012, .008), (0, .011)], BRASS, 10)
        flat(b, [(q * .13, .555, -.09), (q * .13, .5, -.19), (q * .13, .4, -.2), (q * .13, .29, -.198)], .032, .008, LD); buckle(b, q * .13, .375, -.21)
    # the bedroll on top, strapped down
    roll(b, .655, 0, .25, .085, W, WL2)
    for x in (-.19, 0, .19): b.cyl((x - .022, .655, 0), (x + .022, .655, 0), .0875, .0875, WL2, 16, False, False)
    for q in (-1, 1): b.tube([V(q * .11, .655, 0) + V(0, math.sin(t), math.cos(t)) * .093 for t in [math.tau * i / 14 for i in range(15)]], .009, LD, 6, False); buckle(b, q * .11, .655, -.103, .8)
    # a coil of rope on one side, a tin cup on the other
    for k in range(4): b.tube([V(.245 + .011 * (k % 2), .33 - .01 * k, 0) + V(0, math.sin(t) * (.085 - .006 * k), math.cos(t) * (.06 - .005 * k)) for t in [math.tau * i / 14 for i in range(15)]], .0095, shade(ROPE, -.07 * (k % 2)), 6, False)
    b.sweep([V(.2, .432, 0), V(.268, .43, 0), V(.276, .36, 0)], [.016] * 3, [.005] * 3, L, 8, n=4.0)
    b.sweep([V(-.2, .42, 0), V(-.25, .41, 0), V(-.262, .37, 0)], [.012] * 3, [.004] * 3, L, 8, n=4.0)
    b.push((-.275, .29, 0), axis=(0, 0, 1), deg=-8); b.lathe((0, 0, 0), [(0, 0), (.038, 0), (.042, .006), (.046, .075), (.05, .08), (.045, .08), (.04, .008), (0, .006)], STEEL, 16); b.tube([V(0, .066, -.044), V(0, .07, -.076), V(0, .03, -.078), V(0, .016, -.042)], .005, STEEL, 6); b.pop()
    shoulder(b, .13, .06, .5, .14, L, .056)

def bag4(b):
    Wd = hexc('#a8743e'); WdL = hexc('#d9a76a'); WdD = hexc('#6f4526'); T = hexc('#2f8f8a'); C = hexc('#f0dcae'); K = hexc('#d9803a')
    for q in (-1, 1): b.beam((q * .23, 0, .13), (q * .2, .93, .15), .036, .036, WdD); b.lathe((q * .2, .93, .15), [(0, -.01), (.024, -.004), (.027, .014), (.014, .034), (0, .04)], WdL, 10); b.beam((q * .215, .02, -.13), (q * .215, .05, .13), .032, .032, WdD); b.beam((q * .215, .05, -.135), (q * .215, 0, -.135), .036, .036, WdD)
    for y in (.52, .7, .86): b.beam((-.215, y, .147), (.215, y, .147), .03, .022, Wd)
    # the chest of drawers
    b.round_box((0, .245, -.005), (.44, .4, .25), .014, Wd, 2); b.round_box((0, .452, -.01), (.48, .028, .285), .01, WdL, 2); b.round_box((0, .05, -.01), (.47, .028, .275), .01, WdL, 2)
    for r in range(3):
        for c in range(2):
            x = -.103 + .206 * c; y = .375 - .122 * r; b.round_box((x, y, -.13), (.188, .106, .016), .006, WdD, 1); b.round_box((x, y, -.138), (.166, .084, .016), .006, (C, T, K)[(r + 2 * c) % 3], 1); b.sphere((x, y, -.156), .012, BRASS, 6, 10)
    for q in (-1, 1):
        for y in (.09, .41): b.round_box((q * .205, y, -.118), (.04, .05, .02), .004, BRASS, 1)
    # a bundle in a spotted cloth, tied on top, and rolls of cloth beside it
    soft(b, (-.055, .585, .0), (.155, .125, .125), 2.4, 2.4, T, 10, 20, .1)
    for k in range(9): a = 2.4 * k; y = -.6 + 1.2 * k / 8; rr = math.sqrt(1 - y * y * .8); d = V(math.sin(a) * rr, y, -math.cos(a) * rr); p = V(-.055, .585, 0) + V(d.x * .152 * (1 - .1 * d.y), d.y * .12, d.z * .122 * (1 - .1 * d.y)); b.lump(tuple(p), (.017, .017, .012), C, k, 1, 0)
    for q in (-1, 1): b.sweep([V(-.055 + q * .008, .705, -.02), V(-.055 + q * .06, .765, -.03), V(-.055 + q * .1, .775, -.01), V(-.055 + q * .13, .74, .0)], [.012, .03, .034, .004], [.01, .012, .01, .003], shade(T, .1), 8)
    b.lump((-.055, .712, -.02), (.03, .024, .026), shade(T, .14), 5, 1, .05)
    for k, (x, z, h, col) in enumerate(((.135, .02, .37, K), (.195, .05, .31, hexc('#8a6fd0')), (.15, -.06, .27, hexc('#f2c14e')))): b.cyl((x, .465, z), (x + .01 * k, .465 + h, z + .02), .036, .036, col, 14); b.tube([V(x + .01 * k, .466 + h, z + .02) + D(t * .9) * .006 * t * .55 for t in range(1, 10)], .004, shade(col, .4), 4)
    b.tube([V(.21, .56, .14), V(.215, .57, -.02), V(.16, .575, -.108), V(.08, .575, -.112), V(-.055, .585, -.134), V(-.16, .58, -.1), V(-.213, .57, -.02), V(-.215, .56, .14)], .008, ROPE, 6)
    # a lantern on an arm
    b.tube([V(-.2, .9, .14), V(-.235, .93, .05), V(-.25, .925, -.05), V(-.25, .89, -.06)], .008, IRON, 6); b.lathe((-.25, .76, -.06), [(0, 0), (.036, 0), (.038, .012), (.03, .018), (.03, .085), (.042, .09), (.02, .118), (0, .125)], IRON, 8); b.lathe((-.25, .779, -.06), [(.0335, 0), (.0345, .03), (.0335, .062)], hexc('#ffd27a'), 8)
    shoulder(b, .12, .12, .68, .15, hexc('#7a4a2a'), .055)

def bag5(b):
    N = hexc('#3d4c74'); ND = shade(N, -.28); L = hexc('#6a4028'); LD = shade(L, -.25); E = hexc('#ff8a3a'); G = GOLDY
    soft(b, (0, .36, 0), (.275, .35, .185), 5.0, 5.0, N, 14, 28)
    b.round_box((0, .035, 0), (.52, .07, .36), .02, STEEL, 2)
    for q in (-1, 1): b.round_box((q * .24, .035, -.165), (.085, .09, .06), .016, G, 2); b.round_box((q * .24, .035, .165), (.085, .09, .06), .016, G, 2)
    # steel bands, riveted, round it and up it
    for y, k in ((.2, 1.0), (.5, 1.0)): 
        m = 28; e = 5.0
        def P(a, o, y): c, s = math.sin(a), -math.cos(a); r = ((abs(c) / (.275 + o)) ** e + (abs(s) / (.185 + o)) ** e) ** (-1 / e); return V(c * r, y, s * r)
        g = [[P(math.tau * j / m, o, y + h) for j in range(m + 1)] for h, o in ((-.024, .0), (-.02, .01), (.02, .01), (.024, .0))]; grid(b, g, STEEL)
        for x in (-.2, -.1, .1, .2): b.sphere((x, y, -.197), .0095, G, 5, 8)
        for q in (-1, 1): b.sphere((q * .288, y, -.07), .0095, G, 5, 8); b.sphere((q * .288, y, .07), .0095, G, 5, 8)
    # the lid: a heavy flap with a gold edge, held by a clasp with an ember in it
    flat(b, [(0, .62, .185), (0, .715, .14), (0, .74, 0), (0, .715, -.14), (0, .62, -.205), (0, .47, -.215), (0, .395, -.21)], [.25, .27, .275, .275, .27, .26, .215], .026, ND, 14)
    b.tube([V(-.262, .64, -.212), V(-.262, .5, -.23), V(-.222, .392, -.224), V(0, .372, -.226), V(.222, .392, -.224), V(.262, .5, -.23), V(.262, .64, -.212)], .009, G, 6)
    o = V(0, .47, -.232); hexa = lambda r, z, t=0: [o + V(math.cos(math.tau * i / 6 + t) * r, math.sin(math.tau * i / 6 + t) * r, z) for i in range(7)]
    grid(b, [hexa(.082, .01), hexa(.08, -.01), hexa(.068, -.018), hexa(.05, -.014), hexa(.0, -.014)], G); grid(b, [hexa(.046, -.014, .5), hexa(.036, -.03, .5), hexa(.018, -.038, .5), hexa(0, -.038, .5)], E)
    for q in (-1, 1):                                                                                  # a rune either side of it
        x = q * .165; z = -.2275
        for a, c in (((x, .55), (x, .42)), ((x, .55), (x + q * .035, .515)), ((x, .505), (x + q * .035, .47))): b.beam((a[0], a[1], z), (c[0], c[1], z), .011, .011, G)
    # pouches on its sides, a rolled hide on top
    for q in (-1, 1): soft(b, (q * .3, .345, .0), (.058, .115, .11), 4, 4, L, 8, 16); b.sweep([V(q * .285, .455, 0), V(q * .335, .45, 0), V(q * .366, .385, 0)], [.095, .098, .085], [.008] * 3, LD, 10, n=4.0); b.sphere((q * .371, .395, 0), .013, G, 6, 10)
    roll(b, .815, .01, .24, .078, L, hexc('#efe0c4'), 3)
    for q in (-1, 1): b.tube([V(q * .14, .812, .01) + V(0, math.sin(t), math.cos(t)) * .087 for t in [math.tau * i / 14 for i in range(15)]], .011, STEEL, 6, False); b.sphere((q * .14, .815, -.09), .013, G, 6, 10)
    shoulder(b, .15, .08, .62, .17, L, .07, .08)
BAGS = (bag0, bag1, bag2, bag3, bag4, bag5)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('BagLook', (30, 30, 16), (0.93, 0.86, 0.72), 'Cloth'); K = 5.0; at = [-1.6, -1.05, -.47, .18, .9, 1.68]
    for i, fn in enumerate(BAGS):
        b = FB(); b.stack.append(b.xf @ Matrix.Scale(K, 4) @ Matrix.Translation((at[i], 0, 0)) @ Matrix.Rotation(math.radians((-24 if VIEW == 'front' else 156)), 4, 'Y'))
        fn(b); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, frm = (.1 * K, 0, .4 * K), (.1 * K, 34, 11)
    co.location = frm; co.rotation_euler = (Vector(a) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = 66
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
