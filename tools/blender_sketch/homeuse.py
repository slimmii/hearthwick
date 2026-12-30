# What people hold when they use the furniture of a house (game metres, y up, away from the holder is -z): an open book (its spine's
# middle the origin, read from +z), a mug (its handle's grip the origin), a watering can (the grip of its bow the origin, the rose out
# along -z), a smith's hammer (its grip the origin, the head up +y, striking along -z), and as the hammer an axe for the chopping block
# and a wooden sword to practise with.
# Ported to Household/HouseholdMeshes.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/homeuse.py -- OUT.png VIEW SAMPLES W H   (VIEW: all)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'cooking.py').read().rsplit('if bpy.app.background:', 1)[0])

COVER, PAGE, INK, GILT = hexc('#9c3b34'), hexc('#f6ecd2'), hexc('#8a7a64'), hexc('#e0b04a')
CLAY, TIN, BRASS = hexc('#6fa3b8'), hexc('#7fa38c'), hexc('#d8a441')

def book(b):
    """Two boards a little closed towards the reader, a swell of pages on each, lines of writing, a ribbon."""
    W, D_ = .165, .25
    def F(t): return .012 + .03 * math.sin(math.pi * t ** .55)
    def P(s, t, z, up=0): return V(s * W * t, F(t) + up + .16 * W * t, z)
    for s in (-1, 1):
        lo, hi = V(0, -.004, 0), V(s * (W + .012), .16 * W + .002, 0)
        for (y, z0, z1) in ((0, -D_ / 2 - .01, D_ / 2 + .01),):
            a, c, d, e = lo + V(0, 0, z0), hi + V(0, 0, z0), hi + V(0, 0, z1), lo + V(0, 0, z1); t = V(0, -.009, 0)
            for q in ((a, c, d), (a, d, e)): b.tri(*q, COVER)
            for q in ((a + t, d + t, c + t), (a + t, e + t, d + t)): b.tri(*q, COVER)
            for u, v in ((a, c), (c, d), (d, e)): b.tri(u, v, v + t, shade(COVER, -.1)); b.tri(u, v + t, u + t, shade(COVER, -.1))
        n = 6
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n
            p, q, r, w = P(s, t0, -D_ / 2), P(s, t1, -D_ / 2), P(s, t1, D_ / 2), P(s, t0, D_ / 2)
            b.tri(p, q, r, PAGE); b.tri(p, r, w, PAGE)
            for z in (-D_ / 2, D_ / 2):
                u, v = P(s, t0, z), P(s, t1, z); b.tri(u, v, V(v.x, .16 * abs(v.x), z), shade(PAGE, -.08)); b.tri(u, V(v.x, .16 * abs(v.x), z), V(u.x, .16 * abs(u.x), z), shade(PAGE, -.08))
        for k in range(7):
            z = -.085 + .026 * k; t0, t1 = (.2, .86) if k != 6 else (.2, .55)
            b.sweep([P(s, t0 + (t1 - t0) * j / 3, z, .0016) for j in range(4)], [.0032] * 4, [.0008] * 4, INK, 4)
    b.sweep([V(0, .014, -.12), V(.004, .02, 0), V(.01, .012, .13), V(.016, -.02, .16)], [.005] * 4, [.0012] * 4, GILT, 4)

def mug(b):
    c = (-.066, -.05, 0); b.lathe(c, [(0, 0), (.042, 0), (.047, .008), (.042, .03), (.044, .085), (.049, .1), (.043, .101), (.039, .09), (.038, .08)], CLAY, 18)
    b.lathe(c, [(.0445, .052), (.0475, .056), (.0475, .064), (.0445, .068)], PAGE, 18); b.lathe(c, [(.04, .082), (.02, .085), (0, .086)], hexc('#c98a3a'), 14)
    b.sweep([V(-.022, .032, 0), V(.002, .034, 0), V(.012, .01, 0), V(.004, -.02, 0), V(-.022, -.024, 0)], [.007] * 5, [.0075] * 5, CLAY, 7)

def can(b):
    c = (0, -.25, 0); b.lathe(c, [(0, 0), (.082, 0), (.088, .008), (.08, .12), (.07, .15), (.05, .162), (.052, .172), (.044, .17)], TIN, 20)
    for y in (.02, .11): b.lathe(c, [(.086 - .05 * y, y - .005), (.0905 - .05 * y, y), (.086 - .05 * y, y + .005)], BRASS, 20)
    b.lathe(c, [(.043, .15), (0, .152)], hexc('#5fa8c8'), 14)
    b.sweep([V(0, -.09, .046), V(0, -.02, .06), V(0, .004, .02), V(0, .004, -.03), V(0, -.03, -.055), V(0, -.088, -.048)], [.0085] * 6, [.0065] * 6, BRASS, 7)
    b.sweep([V(0, -.215, -.07), V(0, -.17, -.14), V(0, -.09, -.215)], [.02, .014, .011], [.02, .014, .011], TIN, 9)
    w = V(0, .55, -.83).normalized(); r0 = V(0, -.09, -.215); b.sweep([r0, r0 + w * .02, r0 + w * .034, r0 + w * .038], [.012, .03, .034, .03], [.012, .03, .034, .03], BRASS, 12)

def hammer(b):
    b.sweep([V(0, -.1, 0), V(0, -.04, 0), V(0, .08, 0), V(0, .2, 0)], [.013, .0155, .011, .0125], [.017, .019, .014, .016], WD, 8); b.lathe((0, -.1, 0), [(0, -.008), (.014, -.004), (.014, .008)], BRASS, 10)
    b.round_box((0, .2, -.005), (.052, .056, .12), .01, IRON, 1); b.round_box((0, .2, -.078), (.064, .068, .034), .012, shade(IRON, .12), 1)
    b.sweep([V(0, .2, .052), V(0, .2, .085), V(0, .194, .11)], [.025, .02, .016], [.027, .014, .004], IRON, 6); b.round_box((0, .232, -.005), (.02, .014, .026), .004, BRASS, 1)

def axe(b):
    b.sweep([V(0, -.12, .004), V(0, -.05, -.004), V(0, .08, .004), V(0, .24, 0)], [.013, .0145, .0115, .0135], [.02, .019, .015, .018], WD, 8)
    b.round_box((0, .2, .004), (.034, .06, .05), .008, IRON, 1)
    b.sweep([V(0, .2, -.018), V(0, .198, -.05), V(0, .192, -.085), V(0, .188, -.1)], [.012, .009, .005, .0012], [.026, .034, .052, .058], shade(IRON, .16), 6)
    b.round_box((0, .237, .004), (.016, .012, .022), .003, WD, 1)

def sword(b):
    w = hexc('#c99a5e'); b.sweep([V(0, -.075, 0), V(0, -.02, 0), V(0, .045, 0)], [.0125, .0145, .0125], [.0145, .017, .0145], hexc('#8a4a38'), 8); b.lathe((0, -.1, 0), [(0, 0), (.017, .004), (.021, .014), (.016, .026)], w, 10)
    b.sweep([V(0, .052, .075), V(0, .05, .035), V(0, .05, -.035), V(0, .052, -.075)], [.011, .012, .012, .011], [.013, .011, .011, .013], w, 7)
    b.sweep([V(0, .055, 0), V(0, .2, 0), V(0, .36, 0), V(0, .42, 0), V(0, .45, 0)], [.0095, .009, .0085, .007, .003], [.025, .024, .022, .015, .004], shade(w, .06), 6)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('HomeUseLook', (30, 30, 16), (0.93, 0.86, 0.72), 'Cloth'); K = 10.0
    for i, (fn, y) in enumerate(((book, .03), (mug, .055), (can, .26), (hammer, .12), (axe, .14), (sword, .11))):
        b = FB(); b.stack.append(b.xf @ Matrix.Scale(K, 4) @ Matrix.Translation(((i - 2.5) * -.38, y, 0)) @ Matrix.Rotation(math.radians((180, 25, 50, 50, 60, 70)[i]), 4, 'Y')); fn(b); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    co.location = (0, 17, 9); co.rotation_euler = (Vector((0, 0, 1.4)) - Vector(co.location)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = 30
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
