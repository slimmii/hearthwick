# Grounding houses: how a house meets the ground, now (left) and proposed (right). Proposed: the ground is not flattened
# into a uniform lawn, a gravel drip strip runs under the eaves, the ground darkens at the wall, a ring of worn earth and
# lusher grass round it, a trodden path from the door to the road, tufts and bushes against the walls, the foot of the
# walls dirtied (a damp, mossy line). In the snow: a bare, slushy band under the eaves (the roof keeps the snow off), an
# ice line at the drip edge, a dug path to the door with banks either side, drifts heaped against the walls, icicles.
# The ground is painted per vertex at 0.15 m here: in the game it would be a footprint mask the terrain shader reads.
# Renders a picture without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/grounding.py -- out.png green|snow now|new samples width height
import sys, os, math
ARG = sys.argv[sys.argv.index('--') + 1:]
OUT, VIEW, MODE, SPP, W_, H_ = ARG[0], ARG[1], ARG[2], int(ARG[3]), int(ARG[4]), int(ARG[5])
SNOW = VIEW == 'snow'
S = os.path.dirname(os.path.abspath(__file__)) + '/'
src = open(S + 'house.py').read().rsplit("if not globals().get('SNOW_ONLY')", 1)[0]
exec(src)

def sm(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
def vnoise(x, z, seed):
    ix, iz = math.floor(x), math.floor(z); fx, fz = x - ix, z - iz
    fx, fz = fx * fx * (3 - 2 * fx), fz * fz * (3 - 2 * fz)
    k = seed * 7919
    a, b_, c, d = H(ix + k, iz), H(ix + 1 + k, iz), H(ix + k, iz + 1), H(ix + 1 + k, iz + 1)
    return (a + (b_ - a) * fx) * (1 - fz) + (c + (d - c) * fx) * fz
def fbm(x, z, seed, o=3):
    s, a, t = 0.0, 0.5, 0.0
    for i in range(o): s += vnoise(x, z, seed + i) * a; t += a; x *= 2.03; z *= 2.03; a *= 0.5
    return s / t

# the terrain's colours (Scripts/World/Terrain.cs)
GrassA, GrassB, Meadow = hexc('#6da35b'), hexc('#85b165'), hexc('#a7b96d')
GrassDeep, GrassSun, Clover, Olive = hexc('#45875a'), hexc('#a9c06f'), hexc('#3c8160'), hexc('#8e9f58')
LotGround, Lush, Worn, Dirt, Trodden = hexc('#80b366'), hexc('#4c8d4f'), hexc('#b39a69'), hexc('#cfa86d'), hexc('#b9a06a')
Gravel, GravelD, Earth = hexc('#a89c8a'), hexc('#7d7366'), hexc('#8a6f4e')
SnowA, SnowB, SnowHollow, Slush, Trampled, Ice = hexc('#d9dbdc'), hexc('#c9d2dc'), hexc('#b3c3d6'), hexc('#aaa398'), hexc('#c2c1bd'), hexc('#a9c8dc')
SnowWhite = hexc('#eef2f6')

Wd, Dp = 5, 4                     # the house: 5 x 4 tiles, two storeys
HOUSES = [(MODE, 0.0)]
ROAD_Z = -5.2                     # a dirt road in front of both

def rect_d(x, z, x0, z0, x1, z1):
    dx = max(x0 - x, 0, x - x1); dz = max(z0 - z, 0, z - z1)
    if dx == 0 and dz == 0: return -min(x - x0, x1 - x, z - z0, z1 - z)
    return math.hypot(dx, dz)

def foot(xa):  # outside of the walls and plinth
    return (xa - 0.3, -0.3, xa + Wd * T + 0.3, Dp * T + 0.3)
def door_x(xa): return xa + 2 * T + T / 2

def ground_color(x, z):
    n1, n2, n3, n4 = fbm(x / 9, z / 9, 3), fbm(x / 2.6, z / 2.6, 5), fbm(x / 1.3, z / 1.3, 7), fbm(x / 1.9, z / 1.9, 9)
    grain = H(int(x * 9) + 31, int(z * 9))   # speckle for gravel and snow crust
    if SNOW:
        c = mix(SnowA, SnowB, n1); c = mix(c, SnowHollow, sm(0.54, 0.72, n2) * 0.45); c = mix(c, SnowWhite, sm(0.55, 0.75, n3) * 0.5)
    else:
        c = mix(GrassA, GrassB, n1); c = mix(c, Meadow, sm(0.62, 0.8, n2) * 0.6)
        c = mix(c, GrassDeep, sm(0.54, 0.72, n3) * 0.6); c = mix(c, GrassSun, sm(0.58, 0.76, 1 - n3) * 0.5)
        c = mix(c, Clover, sm(0.64, 0.7, n4) * 0.6); c = mix(c, Olive, sm(0.62, 0.72, 1 - n4) * 0.5)
    # the road
    rd = abs(z - ROAD_Z) - 1.4 + (n3 - 0.5) * 0.6
    road = sm(0.4, -0.3, rd)
    if not SNOW: c = mix(c, Lush, sm(3.5, 0.8, rd) * 0.45 * (1 - road))
    c = mix(c, mix(Dirt, Slush, 0.75) if SNOW else Dirt, road)
    for kind, xa in HOUSES:
        x0, z0, x1, z1 = foot(xa)
        d = rect_d(x, z, x0, z0, x1, z1)
        if d > 6: continue
        if kind == 'now':
            # what the game does: a tidier, flatter lawn over the lot
            ld = rect_d(x, z, x0 - 2.5, z0 - 2.5, x1 + 2.5, z1 + 2.5)
            if not SNOW: c = mix(c, LotGround, sm(3, 0, ld) * 0.6 * (1 - road))
            continue
        dw = d + (n3 - 0.5) * 0.35 + (n4 - 0.5) * 0.25  # a wobbly edge
        # the trodden path from the door to the road
        dx = abs(x - door_x(xa)) - 0.65 - (n2 - 0.5) * 0.4 - (0.12 * math.sin(z * 1.3))
        on_path = sm(0.25, -0.15, dx) * (1.0 if ROAD_Z < z < 0.2 else 0.0)
        if SNOW:
            under = sm(0.95, 0.65, dw)  # under the eaves: the roof keeps the snow off
            bare = mix(mix(Earth, Slush, 0.55 + grain * 0.3), Gravel, 0.3)
            c = mix(c, bare, under * 0.9)
            c = mix(c, Ice, sm(0.65, 0.85, dw) * sm(1.2, 0.9, dw) * 0.8)       # an icy ridge at the drip line
            c = mix(c, SnowWhite, sm(0.9, 1.4, dw) * sm(2.6, 1.4, dw) * 0.5)     # a brighter heaped rim
            path = mix(mix(Trampled, Slush, 0.5 + n3 * 0.4), Earth, sm(0.6, 0.8, n2) * 0.45)
            c = mix(c, path, on_path * 0.95)
        else:
            c = mix(c, Lush, sm(3.4, 1.4, dw) * sm(0.9, 1.4, dw) * 0.75)          # lusher, darker grass near the house
            c = mix(c, Worn, sm(1.9, 1.0, dw) * sm(0.35, 0.7, n2) * 0.85)       # worn earth in patches
            strip = sm(0.95, 0.75, dw)                                          # the gravel drip strip
            c = mix(c, mix(Gravel, GravelD, grain * 0.8), strip)
            path = mix(Trodden, Worn, n3); path = mix(path, Earth, sm(0.6, 0.85, n2) * 0.3)
            c = mix(c, path, on_path * 0.95 * (1 - road))
        # contact shadow: the ground darkens against the wall
        c = dark(c, sm(0.55, 0.0, d) * (0.3 if SNOW else 0.38))
    return c

def ground(sc):
    x0, x1, z0, z1, st = -22.0, 26.0, -14.0, 24.0, 0.12
    nx, nz = int((x1 - x0) / st) + 1, int((z1 - z0) / st) + 1
    vs, fs, cs = [], [], []
    for j in range(nz):
        for i in range(nx):
            x, z = x0 + i * st, z0 + j * st
            vs.append((x, -z, 0.0)); cs.append(ground_color(x, z))
    for j in range(nz - 1):
        for i in range(nx - 1):
            a = j * nx + i; fs.append((a, a + 1, a + nx + 1, a + nx))
    me = bpy.data.meshes.new('Ground'); me.from_pydata(vs, [], fs)
    ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
    for i, c in enumerate(cs): ca.data[i].color = (lin(c[0]), lin(c[1]), lin(c[2]), 1)
    ob = bpy.data.objects.new('Ground', me); sc.collection.objects.link(ob)
    me.materials.append(bpy.data.materials['Toon'])

def grime(ob):
    """The foot of the walls: darker, a damp line, a little moss on the stone (vertex colours, by height)."""
    me = ob.data; ca = me.color_attributes['Col']
    moss = (lin(0.36), lin(0.45), lin(0.24))
    for i, v in enumerate(me.vertices):
        y = v.co.z
        if y > 1.1: continue
        t = sm(1.1, 0.05, y)
        c = ca.data[i].color
        k = 1 - (0.55 if not SNOW else 0.6) * t
        r, g, b_ = c[0] * k, c[1] * k, c[2] * k
        if not SNOW:
            m = 0.55 * sm(0.7, 0.1, y) * H(int(v.co.x * 3) + 5, int(v.co.y * 3))
            r, g, b_ = r + (moss[0] - r) * m, g + (moss[1] - g) * m, b_ + (moss[2] - b_) * m
        ca.data[i].color = (r, g, b_, 1)

def dressing(sc, xa):
    b = FB()
    x0, z0, x1, z1 = foot(xa)
    dxp = door_x(xa)
    rnd = random.Random(7)
    def along(step, off):
        """Points round the house, `off` metres out from the walls, skipping the door and the path."""
        pts = []
        for side in range(4):
            if side == 0: a0, a1, f = x0, x1, lambda s: (s, z0 - off)
            elif side == 1: a0, a1, f = x0, x1, lambda s: (s, z1 + off)
            elif side == 2: a0, a1, f = z0, z1, lambda s: (x0 - off, s)
            else: a0, a1, f = z0, z1, lambda s: (x1 + off, s)
            s = a0 - off * 0.5
            while s < a1 + off * 0.5:
                p = f(s)
                if not (side == 0 and abs(p[0] - dxp) < 1.4): pts.append((side, p))
                s += step * (0.6 + rnd.random() * 0.8)
        return pts
    if SNOW:
        # drifts heaped against the back and the sides (the wind's side), banks along the dug path, icicles
        def drift(cx, cz, along_x, ln, out, h, col):
            rx, rz = (ln, out) if along_x else (out, ln)
            b.ellipsoid(V(cx, 0, cz), (rx, h, rz), col, 8, 20, 0.0)
        # drifts heaped against the back and the sides (the wind's side): long, soft, overlapping
        for side, (x, z) in along(1.3, 0.35):
            if side == 0: continue
            h = 0.3 + rnd.random() * 0.18 + (0.15 if side == 1 else 0)
            drift(x, z, side == 1, 1.7 + rnd.random() * 0.5, 1.5 + rnd.random() * 0.4, h, mix(SnowA, SnowB, rnd.random() * 0.5))
        # the banks thrown up either side of the dug path
        for sd in (-1, 1):
            z = ROAD_Z + 1.2
            while z < -0.6:
                drift(dxp + sd * (1.25 + rnd.random() * 0.1), z, False, 1.1, 0.7, 0.2 + rnd.random() * 0.06, mix(SnowA, SnowB, rnd.random() * 0.5))
                z += 0.8
        eave_y = floor_y(2) - Overhang * Pitch - 0.22
        for zz in (-Overhang + 0.06, Dp * T + Overhang - 0.06):
            x = xa - 0.3
            while x < xa + Wd * T + 0.3:
                ln = 0.15 + rnd.random() ** 2 * 0.55
                b.cyl(V(x, eave_y, zz), V(x, eave_y - ln, zz), 0.045 + rnd.random() * 0.02, 0.004, mix(Ice, SnowWhite, 0.5), 6)
                x += 0.18 + rnd.random() * 0.3
    else:
        # tufts and weeds against the walls, two bushes, a few flowers, a rain barrel at a corner
        blade_c = [hexc('#5f9a4a'), hexc('#6fae52'), hexc('#4d8a46'), hexc('#8fb85e')]
        for side, (x, z) in along(0.3, 0.95 + rnd.random() * 0.1):
            for k in range(rnd.randint(5, 9)):
                a = rnd.random() * math.tau; r = rnd.random() * 0.14
                fx, fz = x + math.cos(a) * r, z + math.sin(a) * r
                h = 0.3 + rnd.random() * 0.38
                tip = V(fx + (rnd.random() - 0.5) * 0.18, h, fz + (rnd.random() - 0.5) * 0.18)
                col = rnd.choice(blade_c)
                b.blade(V(fx, 0, fz), tip, 0.05, col, tip_col=light(col, 0.2))
            if rnd.random() < 0.18:
                b.petals(V(x + 0.1, 0.2 + rnd.random() * 0.1, z), 0.08, 5, rnd.choice([hexc('#f6f0e6'), hexc('#e9a3c4'), hexc('#f2d04e')]), hexc('#f2c14e'), 0.3)
        for (bx, bz, s) in ((x0 - 0.75, z0 + 1.0, 0.55), (x1 + 0.7, z1 - 1.2, 0.48), (x0 + 1.1, z0 - 0.85, 0.4)):
            b.lump(V(bx, s * 0.7, bz), (s, s * 0.85, s), hexc('#4f8a44'), int(bx * 10) & 255, 1, 0.18, 0.1)
            b.lump(V(bx + s * 0.4, s * 0.55, bz - s * 0.2), (s * 0.7, s * 0.6, s * 0.7), hexc('#5d9a4c'), (int(bx * 10) + 3) & 255, 1, 0.18, 0.1)
        # a rain barrel under the front-right corner's eave
        bx, bz = x1 - 0.1, z0 - 0.55
        b.cyl(V(bx, 0, bz), V(bx, 0.85, bz), 0.34, 0.34, P.Wood, 14)
        for yy in (0.15, 0.7): b.cyl(V(bx, yy, bz), V(bx, yy + 0.06, bz), 0.355, 0.355, P.Iron, 14)
        b.cyl(V(bx, 0.84, bz), V(bx, 0.86, bz), 0.3, 0.3, P.WaterDeep, 14)
    b.build('dressing_' + str(xa), 0, 0, sc)

def view(sc, at, eye, lens):
    cam = bpy.data.cameras.new('Cam'); cam.lens = lens; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    a, e = Vector((at[0], -at[2], at[1])), Vector((eye[0], -eye[2], eye[1])); co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()

sc = sketch_scene('Grounding', (1, 1, 1))
for o in list(sc.collection.objects):
    if o.type == 'MESH': bpy.data.objects.remove(o, do_unlink=True)
FB().build('init', 0, 0, sc)  # makes the Toon material
ground(sc)
ops = {(0, False, 1, 0): 'window', (0, False, 2, 0): 'door', (0, False, 3, 0): 'window',
       (1, False, 1, 0): 'window', (1, False, 3, 0): 'window', (0, True, 0, 1): 'window', (1, True, 0, 2): 'window',
       (0, True, 5, 2): 'window', (1, True, 5, 1): 'window'}
for kind, xa in HOUSES:
    house('house_' + kind, xa, Wd, Dp, 2, 'gable', True, Plaster, ops, chim=(5.5, 4.4), sc=sc, snow=SNOW)
    if kind == 'new':
        grime(sc.objects['house_' + kind]); dressing(sc, xa)
sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.rotation_euler = (math.radians(52), 0, math.radians(205)); sun.data.energy = 3.4
view(sc, (3.6, 1.9, 2.0), (-6.6, 7.9, -10.0), 30)
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences; prefs.compute_device_type = 'CUDA'; prefs.get_devices()
    for d in prefs.devices: d.use = True
    sc.cycles.device = 'GPU'
except Exception as e: print('gpu:', e)
sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.35 if not SNOW else -0.55
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100
sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
