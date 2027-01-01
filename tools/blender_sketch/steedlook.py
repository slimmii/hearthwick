# Argent, the noble steed lent for the tour of the towns (Records/): the horse of horserun.py, pearl white with silver dapples, a
# long silver mane and tail threaded with gold, gilt hooves, a gilt chamfron with a plume, and a caparison of royal blue with a
# gold hem of dags over its breast and its croup. The cloths are laid on the horse's own skin and go along with the same bones,
# so a leg never comes through them. The game's is Scripts/Ambient/AnimalMeshes.Noble.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/steedlook.py -- OUT.png VIEW SAMPLES W H
#   VIEW: stand (three sides), head, gallop (eight moments of a stride)
import sys, os, math
S0 = os.path.dirname(os.path.abspath(__file__)) + '/'
SRC = open(S0 + 'horserun.py').read().replace("os.path.dirname(os.path.abspath(__file__)) + '/'", 'S0')
SRC = SRC.rsplit('if bpy.app.background and', 1)[0]
# a longer, fuller mane and tail; no forelock under the chamfron; hooves of gold
for a, b in [('range(15)', 'range(19)'), ('/ 15; sx', '/ 19; sx'), ('.8 if layer == 2 else 1.75', '.95 if layer == 2 else 2.15'), ('.016 * math.sin(math.pi * f) + .02 * f', '.03 * math.sin(math.pi * f) + .035 * f'),
             ('b.sweep(ps, [.022, .04, .038, .025, 0]', 'b.sweep(ps, [.024, .044, .046, .034, 0]'), ("for k in range(11):\n            q = k / 10 - .5", "for k in range(0):\n            q = k / 10 - .5"),
             ('(.3 if i > 11 else .36)', '(.44 if i > 11 else .42)'), ('.044, .024, shade(MANE', '.05, .026, shade(MANE'), ("hexc('#5a3520'), dark(COAT, .22)", "hexc('#33518f'), dark(COAT, .3)")]:
    assert a in SRC, a; SRC = SRC.replace(a, b)
exec(SRC)
COAT, POINTS, MANE, MUZZLE, HOOF = hexc('#f3eee6'), hexc('#c3c8d3'), hexc('#dfe0e8'), hexc('#d9c6c4'), hexc('#e0b04a')
BLUE, DEEP, GOLD_, PALE = hexc('#2f4fa8'), hexc('#22397c'), hexc('#e8b94c'), hexc('#fff3d0')
plain = horse

def march(O, D, r0=.75, least=None):
    """How far along D (from O) the skin is, coming from outside."""
    r = np.full(len(O), r0)
    for _ in range(40):
        r = r - field(O + D * r[:, None]) * .8
        if least is not None: r = np.maximum(r, least)
    return r
def normals(P, e=.012): g = np.stack([field(P + d) - field(P - d) for d in np.eye(3) * e], -1); return g / np.linalg.norm(g, axis=1, keepdims=True)

def cloth(b, at, nu, nv, col, lift=.014):
    """A cloth: at(u, v) -> origin, direction, least; drawn onto the skin and lifted off it, its edge tucked in."""
    U = [(clamp((i - 1) / nu), clamp((j - 1) / nv), i in (0, nu + 2) or j in (0, nv + 2)) for i in range(nu + 3) for j in range(nv + 3)]
    q = [at(u, v) for u, v, _ in U]; O = np.array([x[0] for x in q], float); D = np.array([x[1] for x in q], float); D /= np.linalg.norm(D, axis=1, keepdims=True); L = np.array([x[2] for x in q])
    P = O + D * march(O, D, least=L)[:, None]; N = normals(P); N = np.where((N * D).sum(1, keepdims=True) > .25, N, D)
    P = P + N * np.array([-.004 if e else lift + .004 * math.sin(u * 23) * math.sin(v * 17) for u, v, e in U])[:, None]
    G = [[Vector(P[i * (nv + 3) + j]) for j in range(nv + 3)] for i in range(nu + 3)]
    grid(b, G, lambda i, j: col(clamp((i - 1) / nu), clamp((j - 1) / nv)))
    b.bind(weights); return lambda u, v: (Vector(P[(1 + round(u * nu)) * (nv + 3) + 1 + round(v * nv)]), Vector(N[(1 + round(u * nu)) * (nv + 3) + 1 + round(v * nv)]))

def dag(b, p, n, side, ln, w):
    """A pointed end of the cloth, hanging from its hem at p: blue, edged with gold, a bead at its tip."""
    n = Vector((n.x, n.y * .2, n.z)).normalized(); s = side.normalized(); d = V(0, -1, 0)
    def shape(k, l, c, q): b._emit([p - s * w * k + n * q, p + s * w * k + n * q, p + s * w * .92 * k + d * l * .55 + n * (q + .004), p + d * l + n * q, p - s * w * .92 * k + d * l * .55 + n * (q + .004)], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], c, False)
    shape(1, ln, GOLD_, 0); shape(.72, ln * .80, BLUE, .005); shape(.72, ln * .80, DEEP, -.005); b.sphere(p + d * (ln + .01), .012, GOLD_, 5, 7)

def star(b, p, n, r, col):
    up = V(0, 1, 0); u = n.cross(up).normalized(); v = u.cross(n).normalized(); q = [p + n * .003 + (u * math.sin(k * math.pi / 5) + v * math.cos(k * math.pi / 5)) * (r if k % 2 == 0 else r * .42) for k in range(10)]
    b._emit([p + n * .008] + q, [(0, 1 + k, 1 + (k + 1) % 10) for k in range(10)], col, False)

def noble():
    b = plain(tack=True)
    b.w = [b.W]
    # silver dapples and grey legs lie in the coat's colours (the port: Coat)
    hem = lambda d: GOLD_ if d < .035 else DEEP if d < .06 else PALE if d < .072 else BLUE
    # the croup's cloth: from under the saddle's to the dock, down to the middle of the thigh
    def croup(u, v):
        z = lerp(.235, .80, u); a = math.pi * lerp(-.27, 1.27, v); y0 = float(np.interp(z, [k[1] for k in TRUNK], [k[0] for k in TRUNK])); back = .55 * sm((z - .6) / .25)
        return (0, y0, z - .1 * sm((z - .6) / .2)), (-math.cos(a), math.sin(a), back), .20
    on = cloth(b, croup, 30, 44, lambda u, v: hem(min((1 - u) * .56, min(v, 1 - v) * 1.35)), .012)
    for s in (0, 1):
        for k in range(8):
            u = (k + .5) / 8 * .97; p, n = on(u, s); q, _ = on(min(1, u + .07), s); o, _ = on(max(0, u - .07), s); dag(b, p + n * .004, n, q - o, .12, (q - o).length * .43)
        for u, v, r in ((.42, .17, .05), (.75, .27, .034), (.16, .28, .034), (.55, .36, .026)): p, n = on(u, v if s == 0 else 1 - v); star(b, p + n * .004, n, r, GOLD_)
    b.bind(weights)
    # the breast's cloth: round the breast from one shoulder to the other, over the forearms
    def breast(u, v):
        a = math.pi * lerp(-.62, .62, u); c = abs(u - .5) * 2; top = lerp(1.13, 1.30, sm(c * 1.1)); y = lerp(top, .80 + .02 * c, v)
        return (0, y, -.42), (math.sin(a), 0, -math.cos(a)), 1 / math.sqrt((math.sin(a) / .27) ** 2 + (math.cos(a) / .27) ** 2)
    on = cloth(b, breast, 46, 14, lambda u, v: hem(min(v * .42, (1 - v) * .42, min(u, 1 - u) * 1.3)), .017)
    for k in range(11):
        u = (k + .5) / 11; p, n = on(u, 1); q, _ = on(min(1, u + .045), 1); o, _ = on(max(0, u - .045), 1); dag(b, p + n * .004, n, q - o, .11, (q - o).length * .46)
    for u in (.24, .76): p, n = on(u, .45); star(b, p + n * .004, n, .045, GOLD_)
    p, n = on(.5, .42); b.ellipsoid(p + n * .012, (.075, .085, .03), GOLD_, 8, 14); b.ellipsoid(p + n * .035, (.042, .05, .022), hexc('#c23a4b'), 7, 12)
    for k in range(10): a = math.tau * k / 10; b.sphere(p + n * .034 + V(math.cos(a) * .06, math.sin(a) * .069, 0), .009, PALE, 4, 6)
    b.bind(weights)
    # the saddle, small and light, ivory leather edged with gold on a blue cloth (as Saddlery has it, without the bedroll)
    def seat(u, v): z = lerp(-.33, .28, u); a = math.pi * lerp(-.13, 1.13, v); y0 = float(np.interp(z, [k[1] for k in TRUNK], [k[0] for k in TRUNK])); return (0, y0, z), (-math.cos(a), math.sin(a), 0), .2
    cloth(b, seat, 22, 26, lambda u, v: hem(min(min(u, 1 - u) * .6, min(v, 1 - v) * 1.1)), .022)
    IV = hexc('#efe0c2'); rows = []
    for i in range(15):
        t = i / 14; z = lerp(-.35, .2, t); top = 1.05 + .49 + .115 * clamp(1 - t / .32) ** 1.7 + .1 * clamp((t - .62) / .38) ** 1.6; hw = lerp(.135, .215, sm(t * 1.6)); rows.append([])
        for j in range(15): q = j / 7 - 1; aq = abs(q); rows[-1].append(V(math.copysign(1, q) * hw * math.sin(min(1, aq * 1.12) * math.pi / 2), lerp(top, 1.425, aq ** 3.2) if aq < .94 else 1.38, z))
    grid(b, rows, lambda i, j: GOLD_ if i in (0, 14) or j in (0, 14) else IV); b.bind(0)
    # the head: a chamfron of gilt plates down the brow and the nose, a jewel, a plume; ribbons and beads of gold in the mane
    with b.push((0, NECK[2][0], NECK[2][1]), axis=(1, 0, 0), deg=-math.degrees(.52)):
        sk = Hide([(.04, .04, .165, .18), (.05, -.12, .192, .21), (.015, -.30, .15, .16), (-.03, -.43, .13, .125), (-.042, -.53, .137, .122)], 2.35, 20, lambda t, a: .11 * math.exp(-((t - .18) / .17) ** 2 - (min(abs(a - .93), abs(a - .57)) / .1) ** 2))
        half = lambda t: ramp(t, (.02, .085), (.2, .125), (.36, .085), (.62, .055), (.8, .02)); g = []
        for i in range(17):
            t = lerp(.02, .80, i / 16); g.append([])
            for j in range(11): q = j / 5 - 1; p, n, _ = sk.on(t, .25 + q * half(t)); g[-1].append(p + n * ((.004 if abs(q) == 1 or i in (0, 16) else .016) + .012 * (1 - abs(q)) ** 2))
        grid(b, g, lambda i, j: light(GOLD_, .25) if j in (0, 1, 9, 10) or i in (0, 1, 15, 16) else GOLD_ if j in (2, 8) else mix(GOLD_, PALE, .2 + .25 * (i % 4 == 0)))
        p, n, _ = sk.on(.2, .25); b.ellipsoid(p + n * .03, (.03, .042, .02), hexc('#3f6fd8'), 7, 12)
        for k in range(9): a = math.tau * k / 9; b.sphere(p + n * .028 + V(math.cos(a) * .037, math.sin(a) * .05 * .9, math.sin(a) * .02), .007, PALE, 4, 6)
        for k in range(7):                                       # the plume: feathers fanned out of a gilt cup between the ears
            q = k / 6 - .5; ln = .36 - .22 * abs(q); base = V(0, .215, -.02); pts = [base + V(q * .10 * f + q * .16 * f * f, ln * (f - .32 * f * f), .02 * f + .24 * f * f) for f in (0, .25, .5, .75, 1)]
            c = BLUE if k % 2 else hexc('#f7f3ea'); b.sweep(pts, [.012, .032, .04, .03, 0], [.01, .016, .018, .013, 0], c, 6)
        b.lathe((0, .185, -.02), [(0, 0), (.026, 0), (.02, .02), (.032, .055), (0, .05)], GOLD_, 12)
        for s in (-1, 1): p, n, _ = sk.on(.66, -.03 if s < 0 else .53); b.torus(p + n * .016, .034, .0065, GOLD_, 12, 5, axis=n) if False else b.sphere(p + n * .014, .026, GOLD_, 6, 9)
        for t in (.66, .2):
            for k in range(28): a = k / 28; p, n, _ = sk.on(t, a); q, m, _ = sk.on(t, a + 1 / 28); (b.beam(p + n * .006, q + m * .006, .035, .012, BLUE) if t > .5 or a < .5 else None)
    b.bind(5)
    b.W = np.concatenate(b.w); return b

if bpy.app.background and '--' in sys.argv:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('Steed', (30, 30, 6), (0.42, 0.62, 0.28), 'Grass'); b = noble()
    P0 = np.array([(x, z, -y) for x, y, z in b.v])
    run = VIEW == 'gallop'; shots = [(k / 8, k) for k in range(8)] if run else [(0, k) for k in range(1 if VIEW == 'head' else 3)]
    for ph, k in shots:
        t, a, s_ = pose(18 / math.sqrt(G9 * LEG), ph) if run else pose(0.0, .5); P = skin(P0, b.W, t, a) if run else P0; b.v = [(p[0], -p[2], p[1]) for p in P]; b.build('horse' + str(k), 0)
        for o in list(sc.collection.objects):
            if o.type == 'MESH' and o.name.startswith('horse' + str(k)):
                for p in o.data.polygons: p.use_smooth = True
                if run: o.rotation_euler.z = -math.pi / 2; o.location = ((k % 4) * 3.0 - 4.5, 0, 2.55 * (1 - k // 4))
                elif VIEW == 'head': o.rotation_euler.z = -2.5
                else: o.rotation_euler.z = (-math.pi / 2, -2.4, .7)[k]; o.location = (k * 2.6 - 2.8, 0, 0)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = ((0, 0, 2.2), (0, -21, 3.6), 60) if run else ((-.45, -.6, 1.6), (-.6, -4.2, 2.1), 50) if VIEW == 'head' else ((-.1, 0, 1.1), (-.1, -9, 2.1), 40)
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
