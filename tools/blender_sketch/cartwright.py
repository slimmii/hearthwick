# The cartwright's workshop (game metres, y up, its front at -z, its middle the origin, 6.2 wide and 4.2 deep): an open shed of
# turned posts and arches under a swept roof, a gilt wheel as tall as a man in its gable, a hearth to make tyres hot and an anvil,
# a bench under a wall of tools, a landau's body growing on trestles, wheels leaning everywhere. The game's is
# Carriages/CartwrightMeshes.cs, the yard Carriages/Model/CarriageYard.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/cartwright.py -- OUT.png VIEW SAMPLES W H   (VIEW: front, in, side)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'carriage.py').read().rsplit('if bpy.app.background:', 1)[0])
HW, HD, EAVE, RISE = 2.95, 1.95, 2.55, 1.95; TEAL = hexc('#3f8f8a'); ROOF = hexc('#c9684a'); GLOW = hexc('#ffb050')
def leaning(b, x, z, r, yaw, tilt, col, spokes=10):
    """A wheel stood on its rim, leaning back."""
    b.stack.append(b.xf @ Matrix.Translation((x, 0, z)) @ Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Rotation(tilt, 4, 'X') @ Matrix.Translation((0, r, 0)) @ Matrix.Rotation(-math.pi / 2, 4, 'X')); wheel(b, r, .1, spokes, col); b.pop()
def workshop(b, c1=TEAL):
    dk, li = dark(c1, .2), light(c1, .15)
    # the floor of flags on a kerb of stones
    for i in range(7):
        for k in range(5):
            w, d = 6.0 / 7, 4.0 / 5; b.round_box((-3 + w * (i + .5), .02 + .012 * H(i, k), -2 + d * (k + .5)), (w - .03, .1, d - .03), .02, shade(hexc('#a9a294'), .16 * (H(i + 9, k) - .5)), 1)
    b.box((0, -.2, 0), (6.1, .4, 4.1), hexc('#6d675f'))
    # posts on stone feet, arches between, a beam round, a gilt collar on each
    for x in (-HW, 0, HW):
        for z in (-HD, HD):
            if x == 0 and z < 0: continue
            b.round_box((x, .2, z), (.42, .34, .42), .05, hexc('#8d877c'), 2); b.round_box((x, 1.45, z), (.2, 2.3, .2), .035, WK, 2)
            for y in (.44, 2.0): b.round_box((x, y, z), (.27, .08, .27), .025, GOLD if y > 1 else WD, 2)
    for z in (-HD, HD): b.round_box((0, EAVE, z), (2 * HW + .5, .22, .2), .04, WD, 2)
    for x in (-HW, HW): b.round_box((x, EAVE + .02, 0), (.2, .2, 2 * HD + .5), .04, WD, 2)
    for s in (-1, 1):
        arch(b, V(s * HW, 1.75, -HD), -X * s, .8, .74, .1, .12, WD); arch(b, V(s * HW, 1.75, -HD), Z, .7, .74, .1, .12, WD); arch(b, V(s * HW, 1.75, HD), -Z, .7, .74, .1, .12, WD)
    # the back wall and the left one: boards over a course of stones
    for k in range(22): b.round_box((-HW + .1 + (2 * HW - .2) * (k + .5) / 22, 1.5, HD), (.255, 2.0, .06), .012, shade(WL if k % 2 else WD, .14 * (H(k, 3) - .5)), 1)
    for k in range(14): b.round_box((-HW, 1.35, -.65 + 2.5 * (k + .5) / 14), (.06, 1.75, .172), .012, shade(WL if k % 2 else WD, .14 * (H(k, 5) - .5)), 1)
    for r in range(2):
        for k in range(11): b.round_box((-HW + .3 + 5.3 * (k + .5 * r) / 10.5, .16 + .22 * r, HD + .02), (.5, .21, .2), .05, shade(hexc('#8d877c'), .2 * (H(k, r + 20) - .5)), 1)
    # the roof, its gable of boards in paint with the great wheel before it
    swept(b, HW + .55, EAVE + .02, RISE, -HD - .55, HD + .5, 'rooftiles', ROOF, 5, .32)
    n = 16
    for k in range(n):
        x = (k + .5) / n * 2 - 1; h = RISE * (1 - abs(x)) * .82 + .02
        if h > .12: b.round_box((x * HW, EAVE + .1 + h / 2, -HD - .02), (2 * HW / n - .012, h, .05), .01, c1 if k % 2 else li, 1)
    b.stack.append(b.xf @ Matrix.Translation((0, EAVE + .82, -HD - .2)) @ Matrix.Rotation(-math.pi / 2, 4, 'X')); wheel(b, .74, .13, 12, GOLD); b.pop()
    rosette(b, V(0, EAVE + .82, -HD - .36), -X, -Z, .17, CREAM, REDC, 8)
    for s in (-1, 1): scroll(b, V(s * 1.18, EAVE + .4, -HD - .08), X * s, Y, .2, .03, 2.8, 1.2, .024, GOLD)
    valance(b, V(-HW, EAVE - .1, -HD - .12), V(HW, EAVE - .1, -HD - .12), -Z, .24, .37, c1, CREAM)
    # the hearth in its corner: stones, coals, a hood of copper up through the roof; the anvil on its block, a tub to cool the tyre in
    hx, hz = -2.2, 1.2
    for r in range(3):
        for k in range(12): a = math.tau * (k + .5 * r) / 12; b.stack.append(b.xf @ Matrix.Translation((hx + .52 * math.cos(a), .18 + .24 * r, hz + .52 * math.sin(a))) @ Matrix.Rotation(-a, 4, 'Y')); b.round_box((0, 0, 0), (.24, .23, .27), .05, shade(hexc('#8d877c'), .24 * (H(k, r) - .5)), 1); b.pop()
    for k in range(16): a = H(k, 1) * math.tau; q = .36 * H(k, 2) ** .5; b.lump((hx + q * math.cos(a), .72, hz + q * math.sin(a)), (.1, .07, .1), GLOW if k % 3 else hexc('#5a3a30'), k, 0, .2)
    b.lathe((hx, 0, hz), [(.62, 1.5), (.66, 1.5), (.64, 1.58), (.34, 2.0), (.18, 2.35), (.17, 3.4)], hexc('#c9794a'), 16); b.lathe((hx, 0, hz), [(.17, 3.3), (.17, 4.3), (.24, 4.34), (.24, 4.42), (.15, 4.44)], IRON, 12); b.lathe((hx, 4.56, hz), [(.05, 0), (.3, 0), (.12, .14), (0, .18)], IRON, 12)
    for a in (.6, 2.5, 4.4): b.cyl((hx + .6 * math.cos(a), .7, hz + .6 * math.sin(a)), (hx + .6 * math.cos(a), 1.52, hz + .6 * math.sin(a)), .018, .018, IRON, 6)
    ax, az = -1.05, .35; b.lathe((ax, .05, az), [(0, 0), (.25, 0), (.24, .2), (.23, .46), (0, .46)], WD, 12); b.box((ax, .56, az), (.3, .1, .2), IRON); b.box((ax, .66, az), (.18, .12, .12), IRON); b.round_box((ax, .77, az), (.5, .12, .17), .02, hexc('#6a6d76'), 1); b.sweep([V(ax - .24, .78, az), V(ax - .42, .8, az), V(ax - .55, .82, az)], [.07, .045, .01], [.06, .04, .01], hexc('#6a6d76'), 8)
    b.beam(V(ax - .06, .86, az - .02), V(ax + .26, .86, az + .1), .03, .03, WL); b.round_box((ax - .08, .87, az - .03), (.08, .08, .16), .015, IRON, 1)
    # the bench along the back with a vice, a plane, shavings; the wall of tools over it
    b.round_box((1.15, .88, 1.5), (2.7, .1, .62), .025, WL, 2)
    for x in (-.05, 2.35):
        for z in (1.27, 1.73): b.round_box((x, .45, z), (.12, .8, .12), .02, WD, 1)
    b.round_box((1.15, .3, 1.5), (2.4, .05, .5), .015, WD, 1); b.round_box((.5, .99, 1.42), (.3, .1, .09), .02, WD, 1); b.sphere((.6, 1.07, 1.42), .03, GOLD, 6, 8); b.round_box((2.2, .84, 1.13), (.26, .24, .1), .02, WK, 1); b.cyl((2.05, .8, 1.05), (2.35, .8, 1.05), .014, .014, IRON, 6)
    for k in range(9): c = V(.3 + 1.7 * H(k, 7), .1 + .86 * (k % 2), 1.3 + .3 * H(k, 8)); b.sweep([c + V(math.cos(a) * .05, math.sin(a) * .05, .01 * a) for a in (0, 1, 2, 3, 4, 5)], [.022] * 6, [.004] * 6, hexc('#f0d59c'), 4)
    b.round_box((1.2, 1.72, HD - .06), (2.5, .05, .05), .012, WK, 1)
    for k in range(7):
        x = .15 + .35 * k; y = 1.68; z = HD - .09
        b.cyl((x, y, z), (x, y - .2, z), .017, .02, WL, 6)
        if k % 3 == 0: b.round_box((x, y - .27, z), (.16, .1, .08), .02, WK, 1)
        elif k % 3 == 1: b._emit([V(x - .04, y - .2, z - .01), V(x + .04, y - .2, z - .01), V(x + .13, y - .52, z - .01), V(x - .02, y - .52, z - .01)], [(0, 1, 2, 3), (3, 2, 1, 0)], hexc('#b9bec7'), False)
        else: b.sweep([V(x - .09, y - .24, z), V(x, y - .2, z), V(x + .09, y - .24, z)], [.02, .03, .02], [.012] * 3, hexc('#b9bec7'), 6)
    # what is on the trestles: a body half planked, its ribs still showing
    for z in (-.55, .45):
        for s in (-1, 1): b.beam(V(1.4 + s * .5, .06, z - .2), V(1.4 + s * .42, .62, z), .07, .07, WD); b.beam(V(1.4 + s * .5, .06, z + .2), V(1.4 + s * .42, .62, z), .07, .07, WD)
        b.round_box((1.4, .66, z), (1.2, .1, .12), .02, WD, 1)
    side = lambda s, q, t: V(1.4 + s * (.42 + .16 * math.sin(math.pi * .5 * t)) * (1 - .12 * abs(q) ** 3), .74 + .62 * t + .2 * abs(q) ** 2.2 * t, -.05 + q * (.78 + .14 * t))
    for s in (-1, 1):
        for q in (-1, -.5, 0, .5, 1): b.sweep([side(s, q, t / 5) for t in range(6)], [.03] * 6, [.03] * 6, WL, 6)
        for t0 in (.0, .24, .48): grid(b, [[side(s, -1 + 2 * i / 10, t0 + .21 * j / 2) + X * s * .035 for j in range(3)] for i in range(11 if t0 < .4 else 7)], shade(WL, .1 * (t0 > .2)), both=True)
        b.sweep([side(s, -1 + i / 5, 1) for i in range(11)], [.035] * 11, [.025] * 11, WD, 8)
    for q in (-1, 1): b.sweep([side(-1, q, 1), side(1, q, 1)], [.03] * 2, [.03] * 2, WD, 6)
    b.round_box((1.4, .76, -.05), (.84, .05, 1.5), .015, WL, 1)
    # wheels: against the front posts, along the left wall, one lying on a stool in the making; spokes in a barrel, planks
    leaning(b, 2.62, -2.2, .62, .35, .22, REDC, 12); leaning(b, 3.25, -1.75, .46, .75, .25, CREAM, 10); leaning(b, -3.2, -2.15, .56, -.25, .2, GOLD, 12)
    leaning(b, -3.2, .1, .6, math.pi / 2, .16, TEAL, 12); leaning(b, -3.35, 1.05, .5, math.pi / 2, .2, REDC, 10)
    b.lathe((-1.9, .06, -.95), [(0, 0), (.22, 0), (.2, .3), (.24, .5), (0, .5)], WD, 12); b.stack.append(b.xf @ Matrix.Translation((-1.9, .64, -.95))); wheel(b, .5, .1, 12, WL, None) if False else wheel(b, .5, .1, 12, WL); b.pop()
    b.stack.append(b.xf @ Matrix.Translation((2.55, .06, .95)) @ Matrix.Scale(.72, 4)); barrel(b); b.pop()
    for k in range(9): a = k * 2.4; q = .13 * H(k, 40) ** .5 + .03; b.beam(V(2.55 + q * math.cos(a), .5, .95 + q * math.sin(a)), V(2.55 + 2 * q * math.cos(a), 1.15 + .2 * H(k, 41), .95 + 2 * q * math.sin(a)), .04, .03, shade(WL, .1 * (k % 2)))
    for k in range(5): b.round_box((3.35, .1 + .075 * k, .75 + .05 * H(k, 50)), (.34, .065, 2.3), .012, shade(WL, .2 * (H(k, 51) - .5)), 1)
    lantern(b, V(-1.2, EAVE - .1, -HD - .05))
if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('Cartwright', (30, 30, 16), (0.36, 0.55, 0.22), 'Grass')
    b = FB(); workshop(b); b.build('workshop', 0); print('workshop', sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'front': ((0, 0, 2.0), (-3.5, 10.5, 3.0), 42), 'in': ((.2, -.6, 1.15), (-.3, 5.6, 1.9), 30), 'side': ((0, 0, 1.8), (8.6, 6.4, 3.0), 40)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
