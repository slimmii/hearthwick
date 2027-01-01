# The record keeper's place (Records/): the board with the names and times, a lectern with the open book, a quill and an
# hourglass, and the steed's pavilion, blue and white with a gilt crown of dags; and a ring of the tour of the towns, a hoop of
# twisted gold with a crowned star, wings of laurel and blue ribbons (it stands half in the road: one rides through it).
# Game metres, y up, the road at -z; the places are Records/Model/RecordSpot.cs's. The game's is Records/RecordMeshes.cs.
# Headless: blender -b --factory-startup --python tools/blender_sketch/recordlook.py -- OUT.png VIEW SAMPLES W H
#   VIEW: place, board, tent, ring
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'marketlook.py').read().rsplit('if bpy.app.background:', 1)[0])
BLUE, DEEP, CREAM, PALE, GILT = hexc('#2f4fa8'), hexc('#22397c'), hexc('#f7f0de'), hexc('#fff3d0'), hexc('#e8b94c')
OAK, DARK, LIGHT, PAPER, SLATE = hexc('#8a5a34'), hexc('#5f3d24'), hexc('#b98350'), hexc('#f4e8c8'), hexc('#2f4640')

def lerp(a, b, t): return a + (b - a) * t
def star(b, p, n, r, col, k=5, th=.02):
    n = n.normalized(); up = V(0, 1, 0) if abs(n.y) < .9 else V(0, 0, 1); u = up.cross(n).normalized(); v = n.cross(u); q = [p + (u * math.sin(i * math.pi / k) + v * math.cos(i * math.pi / k)) * (r if i % 2 == 0 else r * .45) for i in range(2 * k)]
    b._emit([p + n * th] + q + [p - n * th], [(0, 1 + (i + 1) % (2 * k), 1 + i) for i in range(2 * k)] + [(2 * k + 1, 1 + i, 1 + (i + 1) % (2 * k)) for i in range(2 * k)], col, False)

def post(b, x, z, h, r=.075):
    """A turned post, white with a blue ribbon wound round it, on a gilt foot, a gilt ball on it."""
    b.lathe((x, 0, z), [(0, 0), (r * 1.9, 0), (r * 1.9, .08), (r * 1.35, .14), (r * 1.5, .19), (r, .25)], GILT, 14)
    b.lathe((x, 0, z), [(r, .24), (r * .92, h - .12)], CREAM, 14)
    pts = [V(x + math.cos(a) * r * 1.0, .28 + (h - .45) * i / 40, z + math.sin(a) * r * 1.0) for i in range(41) for a in [math.tau * i / 40 * 4]]
    b.sweep(pts, [.05] * 41, [.012] * 41, BLUE, 6)
    b.lathe((x, 0, z), [(r, h - .16), (r * 1.5, h - .1), (r * 1.5, h - .05), (r * .9, h), (0, h)], GILT, 14)

def tent(b):
    """The pavilion, its middle the origin: 3 m wide, 3.3 deep, open to the road, 3.1 m clear at the eaves for whoever rides out."""
    W, D, E, T = 1.42, 1.55, 3.1, 4.55
    for x in (-W, W):
        for z in (-D, D): post(b, x, z, E + .06)
    # the canopy: a swept cloth of eight stripes a side, up to a gilt crown
    def at(t, a):
        q = math.cos(a), math.sin(a); k = max(abs(q[0]), abs(q[1])); s = lerp(1 / k, 1.0, sm_(t) ** .8 if t > 0 else 0); w = (1 - t) ** 1.45; w = lerp(w, 1 - t, .25)
        return V(q[0] * s * (W + .16) * w, E + (T - E) * t + .02, q[1] * s * (D + .16) * w)
    sm_ = lambda x: max(0, min(1, x)) ** 2 * (3 - 2 * max(0, min(1, x)))
    n = 64; rows = [[at(i / 10 * .97, math.tau * (j + .5) / n) for j in range(n)] for i in range(11)]
    grid(b, rows, lambda i, j: GILT if i == 0 else (BLUE if ((j if isinstance(j, int) else int(j)) // 4) % 2 == 0 else CREAM), True, True)
    # the valance: dags round the eaves, each edged with gold
    for j in range(32):
        a0, a1 = math.tau * (j * 2 + .5) / n, math.tau * (j * 2 + 2.5) / n; p, q = at(0, a0), at(0, a1); m = (p + q) / 2; o = V(m.x, 0, m.z).normalized(); d = V(0, -1, 0); c = CREAM if j % 2 == 0 else BLUE
        b._emit([p, q, q + d * .16, m + d * .31, p + d * .16], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], GILT, False)
        s = lambda x: m + (x - m) * .8; b._emit([s(p) + o * .008, s(q) + o * .008, s(q) + d * .14 + o * .008, m + d * .26 + o * .008, s(p) + d * .14 + o * .008], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], c, False)
    b.sweep([at(0, math.tau * (j + .5) / n) + V(0, .005, 0) for j in range(n + 1)], [.035] * (n + 1), [.035] * (n + 1), GILT, 6)
    # its crown: a gilt cup, a ball, and a long pennant
    b.lathe((0, T - .12, 0), [(0, 0), (.13, 0), (.17, .1), (.1, .15), (.05, .24), (.03, .5), (.09, .58), (.1, .66), (.05, .74), (.018, .8), (.012, 1.5), (0, 1.52)], GILT, 14)
    for k in range(6): a = math.tau * k / 6; b.sweep([V(math.cos(a) * r, T - .02 + y, math.sin(a) * r) for r, y in ((.16, 0), (.2, .08), (.18, .17))], [.03, .03, 0], [.02, .02, 0], GILT, 6)
    fl = [[V(x * 1.0 + .01, T + 1.33 - y * (.32 - .3 * x) - .10 * x - (0 if 1 else 0), .07 * math.sin(x * 7) * x) for y in (0, .5, 1)] for x in [i / 10 for i in range(11)]]
    grid(b, fl, lambda i, j: GILT if j != 1 else BLUE, both=True)
    # at the back: a hanging cloth with a gilt horse shoe and three stars, a manger with hay and carrots, a trough of water
    bk = [[V(lerp(-W + .08, W - .08, i / 14), lerp(E - .12, .55, j / 8), D - .03 + .045 * math.sin(i * 1.7) * (j / 8)) for j in range(9)] for i in range(15)]
    grid(b, bk, lambda i, j: GILT if i in (0, 14) or j in (0, 8) else DEEP if i % 2 else BLUE, both=True)
    shoe = [V(math.sin(a) * .34, 2.05 + math.cos(a) * -.40 * -1, D - .13) for a in [lerp(-2.5, 2.5, i / 16) for i in range(17)]]; b.sweep(shoe, [.075 + .02 * math.sin(math.pi * i / 16) for i in range(17)], [.025] * 17, GILT, 8)
    for i in range(2, 15, 2): p = shoe[i]; b.sphere(p + V(0, 0, -.026), .014, DARK, 4, 6)
    for x in (-.8, .8): star(b, V(x, 2.05, D - .12), V(0, 0, -1), .16, GILT)
    b.round_box((0, .62, D - .30), (1.7, .07, .46), .02, OAK, 1)
    for x in (-.78, .78): b.beam(V(x, 0, D - .16), V(x, .62, D - .16), .09, .09, OAK); b.beam(V(x, 0, D - .46), V(x, .62, D - .4), .08, .08, OAK)
    for z, h in ((D - .52, .26), (D - .08, .34)): b.round_box((0, .62 + h / 2, z), (1.74, h, .045), .012, LIGHT, 1)
    for x in (-.86, .86, .1): b.round_box((x, .76, D - .30), (.045, .3, .46), .012, LIGHT, 1)
    for k in range(46): a = H(k, 1) * 6.28; x, z = lerp(-.8, .04, H(k, 2)), lerp(D - .46, D - .14, H(k, 3)); b.beam(V(x, .74, z), V(x + math.cos(a) * .17, .93 + .12 * H(k, 4), z + math.sin(a) * .13), .013, .009, shade(hexc('#dcb85c'), .3 * (H(k, 5) - .5)))
    for k in range(4): x = .26 + .14 * k; b.sweep([V(x, .80, D - .22), V(x + .02, .84, D - .32), V(x + .03, .85, D - .43)], [.038, .032, .006], [.038, .032, .006], hexc('#ef8a35'), 7)
    # straw to stand on, a rug at the way out
    for k in range(90): a = H(k, 11) * 6.28; r = H(k, 12) ** .5; x, z = r * math.cos(a) * 1.2, r * math.sin(a) * 1.35 + .05; b.beam(V(x, .012, z), V(x + math.cos(a * 3) * .2, .03 + .02 * H(k, 14), z + math.sin(a * 3) * .2), .016, .008, shade(hexc('#e2c36a'), .3 * (H(k, 13) - .5)))

def board(b):
    """The board, its middle the origin, facing the road: a green slate in a carved frame under a little roof. The names are written by the game."""
    for s in (-1, 1): post(b, s * 1.24, 0, 2.62, .06)
    b.round_box((0, 1.55, .02), (2.26, 1.71, .07), .02, DARK, 1); b.round_box((0, 1.5, -.02), (2.08, 1.46, .05), .008, SLATE, 1)
    for x in (-1.09, 1.09): b.round_box((x, 1.55, -.035), (.12, 1.74, .08), .02, OAK, 2)
    for y in (.70, 2.36): b.round_box((0, y, -.04), (2.32, .13, .09), .02, OAK, 2)
    for x in (-1.09, 1.09):
        for y in (.70, 2.36): rosette(b, V(x, y, -.09), V(1, 0, 0), V(0, 0, -1), .05, GILT, DARK)
    # the title's gilt scroll, a shelf with chalk
    b.sweep([V(x, 2.36 + .05 * math.cos(x * 1.9), -.12) for x in [lerp(-.92, .92, i / 12) for i in range(13)]], [.10] * 13, [.018] * 13, BLUE, 6, [V(0, 0, -1)] * 13) if False else b.round_box((0, 2.36, -.10), (1.86, .2, .03), .012, BLUE, 1)
    b.round_box((0, .62, -.10), (1.5, .035, .13), .01, LIGHT, 1); b.cyl((.4, .645, -.1), (.52, .645, -.12), .012, .012, WHITE, 6); b.round_box((-.4, .665, -.1), (.16, .05, .07), .015, hexc('#c9543e'), 1)
    # the roof: boards swept like a ship, shingled, with a gilt horseshoe in the gable
    for s in (-1, 1):
        for r in range(4):
            for k in range(11):
                x = lerp(-1.5, 1.5, (k + .5 * (r % 2)) / 10.5); y0 = 2.60 + .10 * (abs(x) / 1.5) ** 2; z = s * (.44 - .1 * r); y = y0 + .36 * (1 - (.44 - .1 * r + .0) / .46)
                b.stack.append(b.xf @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(-s * -.66, 4, 'X')); b.round_box((0, 0, 0), (.27, .035, .19), .01, shade(BLUE, .22 * (H(k + 20 * r, 7 + s) - .5)), 1); b.pop()
    b.sweep([V(x, 2.97 + .10 * (abs(x) / 1.5) ** 2, 0) for x in [lerp(-1.55, 1.55, i / 10) for i in range(11)]], [.05] * 11, [.04] * 11, GILT, 8)
    for s in (-1, 1): b.sphere((s * 1.58, 3.08, 0), .075, GILT, 8, 12)
    b.beam(V(-1.24, 2.6, 0), V(1.24, 2.6, 0), .1, .12, OAK)
    for s in (-1, 1): plate(b, [(s * 1.24 + z * 0, 0) for z in (0,)], 0, 0, OAK) if False else [b.beam(V(s * 1.3, 2.62, 0), V(s * 1.3, 2.62 + .34 * (1 - abs(q)), q * .42), .06, .05, OAK) for q in (-1, 1)]; b.beam(V(s * 1.3, 2.56, -.44), V(s * 1.3, 2.56, .44), .07, .07, OAK); b.beam(V(s * 1.3, 2.56, 0), V(s * 1.3, 2.98, 0), .08, .06, OAK)

def lectern(b):
    """The lectern the keeper writes at, its top falling toward him (+z): the open book, a quill in its pot, an hourglass."""
    b.lathe((0, 0, 0), [(0, 0), (.26, 0), (.26, .05), (.2, .09), (.08, .16), (.065, .4), (.095, .5), (.06, .62), (.07, .92), (.12, 1.0), (0, 1.0)], OAK, 14)
    for k in range(4): a = math.tau * (k + .5) / 4; b.sweep([V(math.cos(a) * r, y, math.sin(a) * r) for r, y in ((.1, .2), (.22, .12), (.32, .03))], [.045, .04, .05], [.045, .035, .025], DARK, 7)
    b.stack.append(b.xf @ Matrix.Translation((0, 1.06, 0)) @ Matrix.Rotation(.36, 4, 'X'))
    b.round_box((0, 0, 0), (.78, .05, .56), .015, OAK, 1); b.round_box((0, .03, .27), (.78, .07, .035), .012, LIGHT, 1)
    b.round_box((0, .035, 0), (.62, .02, .44), .008, hexc('#8c2f3a'), 1)
    for s in (-1, 1): grid(b, [[V(s * (.012 + .28 * i / 6), .05 + .035 * math.sin(math.pi * (i / 6) ** .6) * (1 - .4 * i / 6), lerp(-.2, .2, j / 2)) for j in range(3)] for i in range(7)], PAPER, both=True)
    for s in (-1, 1):
        for k in range(7): b.round_box((s * .155, .079 - .002 * k * 0, -.155 + .048 * k), (.2 - .06 * H(k, 30 + s), .004, .008), .001, hexc('#6a5a4a'), 1)
    b.sweep([V(0, .085, -.22), V(.005, .09, 0), V(.01, .075, .2), V(.02, -.02, .33), V(.03, -.12, .34)], [.014] * 5, [.003] * 5, BLUE, 5)
    b.pop()
    b.lathe((.5, 1.0, -.1), [(0, 0)], DARK, 6) if False else None
    b.beam(V(.3, 1.0, -.05), V(.56, 1.02, -.05), .06, .035, OAK); b.lathe((.52, 1.04, -.05), [(0, 0), (.075, 0), (.075, .015), (.02, .02)], GILT, 10)
    for y in (1.05, 1.27): b.lathe((.52, y, -.05), [(0, 0), (.062, 0), (.062, .018), (0, .018)], GILT, 12)
    b.lathe((.52, 1.068, -.05), [(0, 0), (.047, .01), (.05, .05), (.008, .1), (.05, .15), (.047, .19), (0, .2)], hexc('#dff0f2'), 12); b.lathe((.52, 1.071, -.05), [(0, 0), (.042, .01), (.03, .05), (0, .075)], hexc('#e8c870'), 10)
    for k in range(3): a = math.tau * k / 3; b.cyl((.52 + math.cos(a) * .055, 1.06, -.05 + math.sin(a) * .055), (.52 + math.cos(a) * .055, 1.28, -.05 + math.sin(a) * .055), .006, .006, GILT, 5)
    b.lathe((-.33, 1.1, -.17), [(0, 0), (.045, 0), (.05, .04), (.025, .07), (.03, .08), (0, .075)], DEEP, 10); b.sweep([V(-.33, 1.15, -.17), V(-.37, 1.33, -.2), V(-.45, 1.5, -.2), V(-.55, 1.6, -.19)], [.006, .035, .045, 0], [.004, .006, .006, 0], WHITE, 6)

def ring(b, R=2.6):
    """The hoop, its middle the origin, one rides along z."""
    n = 72; P = lambda a, r: V(math.sin(a) * r, math.cos(a) * r, 0)
    b.sweep([P(math.tau * i / n, R + .09) for i in range(n + 1)], [.085] * (n + 1), [.085] * (n + 1), GILT, 10)
    for ph, c in ((0, PALE), (math.pi, GILT)): b.sweep([P(a := math.tau * i / 144, R + .09 + .095 * math.cos(a * 18 + ph)) + V(0, 0, .095 * math.sin(a * 18 + ph)) for i in range(145)], [.036] * 145, [.036] * 145, c, 6)
    # a crowned star at its top, a laurel on either side of it
    top = R + .32; star(b, V(0, top + .12, 0), V(0, 0, 1), .36, GILT, 5, .09); star(b, V(0, top + .12, 0), V(0, 0, 1), .20, PALE, 5, .115)
    for s in (-1, 1):
        for k in range(15):
            a = s * (.16 + .062 * k); c = P(a, R + .22); t = (P(a + s * .02, R) - P(a, R)).normalized(); o = c.normalized()
            for q in (-1, 1): d = (t + o * (.55 + .2 * q) + V(0, 0, .45 * q)).normalized(); b.sweep([c, c + d * .13, c + d * .27], [.01, .055, 0], [.008, .018, 0], shade(hexc('#7fae5a'), .3 * (H(k, 60 + q) - .5)), 6)
            if k % 4 == 2: b.sphere(c + o * .07 + V(0, 0, .06), .032, hexc('#d8455a'), 5, 8)
        # a blue ribbon tied where the laurel ends, its ends blown back
        c = P(s * 1.14, R + .12); b.sphere(c, .13, BLUE, 7, 10)
        for q in (-1, 1): b.sweep([c, c + V(s * .22, .16 * q + .05, .05), c + V(s * .42, .20 * q - .02, .0), c + V(s * .24, .05 * q - .04, -.05), c], [.03, .11, .12, .06, .02], [.02] * 5, BLUE, 6)
        for q in (0, 1): b.sweep([c, c + V(s * (.10 + .08 * q), -.35, .1), c + V(s * (.22 + .14 * q), -.72, -.05 + .1 * q), c + V(s * (.20 + .25 * q), -1.12, .12)], [.05, .075, .08, .09], [.008] * 4, BLUE if q else GILT, 5)
        for k in range(6): a = s * (1.42 + .2 * k); star(b, P(a, R + .09) + V(0, 0, .1), V(0, 0, 1), .07, PALE, 4, .02); star(b, P(a, R + .09) - V(0, 0, .1), V(0, 0, -1), .07, PALE, 4, .02)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('Records', (30, 30, 16), (0.36, 0.55, 0.22), 'Grass'); b = FB()
    def put(f, x, z, y=0, yaw=0): b.stack.append(b.xf @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(yaw, 4, 'Y')); n0 = sum(len(f) - 2 for f in b.f); f(b); b.pop(); print(f.__name__, sum(len(f) - 2 for f in b.f) - n0, 'triangles')
    if VIEW == 'ring': put(ring, 0, 0, 1.7)
    else: put(board, -2.7, .9); put(lectern, -1.45, -.35); put(tent, 2.75, .55)
    b.build('place', 0)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'place': ((.4, 0, 2.3), (-2.5, 13, 3.4), 44), 'board': ((-2.3, -.6, 1.5), (-1.7, 5.4, 2.0), 40), 'tent': ((2.7, 0, 2.6), (.5, 9, 2.6), 42), 'ring': ((0, 0, 2.2), (-3, 10, 2.4), 42)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
