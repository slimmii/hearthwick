# A house on the seabed: the village's own house and tower (house.py, tower.py) in the sea's materials: driftwood beams,
# shell plaster, coral frames, warm panes, pearl knobs, a roof of scallops, a snail shell for the tower's cone and a tube
# sponge for the chimney, among what grows down there. With `land` the same house as it stands in the village, to compare.
# Ports to Scripts/Building/BuildingMesher.Sea.cs. It renders a picture, without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/seahouse.py -- out.png sea|land samples width height
import sys, math, os
ARG = sys.argv[sys.argv.index('--')+1:]
SEA = ARG[1] == 'sea'
OUT, CUT, SPP, W_, H_ = ARG[0], False, int(ARG[2]), int(ARG[3]), int(ARG[4])
R = os.path.dirname(os.path.abspath(__file__)) + '/'
def load(n):
    ns = {'__file__': R + n, '__name__': n}
    src = open(R + n).read().rstrip()
    assert src.endswith('build()'); exec(compile(src[:-7], n, 'exec'), ns); return ns
G = load('seagarden.py'); M = load('mermaid.py'); C = load('seacreatures.py')
globals().update({k: G[k] for k in ('FB', 'bpy', 'Vector', 'Matrix', 'UP', 'H', 'shade', 'mix', 'light', 'dark', 'hexc', 'D', 'sketch_scene')})
tau = math.tau
sc = sketch_scene('SeaHouse', (1, 1, 1), (0.75, 0.68, 0.5), 'SeaSand')
for o in list(sc.objects): bpy.data.objects.remove(o, do_unlink=True)


def sm(t): t = max(0, min(1, t)); return t*t*(3-2*t)
def part(n, cut):
    ns = {'__file__': R + n}; src = open(R + n).read(); exec(compile(src[:src.index(cut)], n, 'exec'), ns); return ns
HO = part('house.py', "if not globals().get('SNOW_ONLY')"); TW = part('tower.py', "if not globals().get('SNOW_ONLY')")
Cream, Coral, Rose, Lilac, Teal = hexc('#ffe9c6'), hexc('#f0755c'), hexc('#f9a995'), hexc('#9d76dc'), hexc('#45b5b0')
OX, OZ = -2.6, -1.0
b = FB(); gl = FB()
def put(fn, p, s=1.0, yaw=0.0, *a, bb=None):
    bb = bb or b; bb.stack.append(Matrix.Translation(Vector(p)) @ Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Scale(s, 4)); fn(bb, *a); bb.stack.pop()
if SEA:
    wood, woodD, plas = hexc('#b98e70'), hexc('#94685a'), hexc('#ffe2d2')
    for ns in (HO, TW):
        ns['P'].Wood = wood; ns['P'].WoodDark = woodD; ns['P'].Leaf = hexc('#3f9f86'); ns['P'].Gold = hexc('#fffaf2'); ns['P'].Glass = hexc('#ffe7a3')
        ns.update(Plaster=plas, BeamC=woodD, StoneC=hexc('#8fa6a6'), Glass=hexc('#ffdf95'), Shutter=Teal, FrameC=Coral, RoofC=Coral)
    # a roof of scallops: the same puffed slope and rolled edges, its tiles shells
    plain = HO['puff_sheet']; bump, RTh = HO['bump'], HO['RoofTh']
    def scallops(b, P_, nu, nt, col):
        nrm = plain(b, P_, nu, nt, dark(col, 0.25)); rows = 9; rr = random.Random(3)
        pal = [Coral, hexc('#f58f78'), Rose, hexc('#fbc4ae'), hexc('#f58f78')]
        for k in range(rows - 1, -1, -1):
            t0 = k / rows; wide = (P_(1, t0) - P_(0, t0)).length; n = max(1, round(wide / 0.62))
            for i in range(-1 if k % 2 else 0, n):
                u0 = (i + (0.5 if k % 2 else 0)) / n; u1 = u0 + 1 / n; c = pal[rr.randrange(5)]
                if u1 < 0.02 or u0 > 0.98: continue
                um = (u0 + u1) / 2; tt = min(1, t0 + 1.35 / rows)
                def Q(u, t, up): u = max(0, min(1, u)); t = max(0, min(1, t)); return P_(u, t) + nrm * (RTh + bump(t) + up)
                top = Q(um, tt, 0.02); m = 8; pts = []
                for j in range(m + 1):
                    a = math.pi * j / m; pts.append(Q(um - math.cos(a) * (u1 - u0) * 0.52, t0 + (1 - math.sin(a)) * 0.5 / rows, 0.09 + (0.02 if j % 2 else 0)))
                pts = [Q(um - (u1 - u0) * 0.4, tt, 0.02)] + pts + [Q(um + (u1 - u0) * 0.4, tt, 0.02)]
                for j in range(len(pts) - 1):
                    cc = light(c, 0.28) if j % 2 else c; b.tri(top, pts[j], pts[j+1], light(c, 0.05), cc, cc)
                    b.tri(pts[j], pts[j+1], pts[j+1] - nrm * 0.09, dark(c, 0.2)); b.tri(pts[j], pts[j+1] - nrm * 0.09, pts[j] - nrm * 0.09, dark(c, 0.2))
        return nrm
    import random
    HO['puff_sheet'] = scallops
ops = {(0, False, 2, 0): 'window', (0, False, 3, 0): 'door', (0, False, 4, 0): 'window', (0, True, 6, 1): 'window', (0, True, 6, 2): 'window'}
before = set(sc.objects)
HO['house']('house', 0, 6, 4, 1, 'gable', True, HO['Plaster'], ops, chim=(6.6, 4.2) if not SEA else None, sc=sc)
tw = TW['FB'](); Rr = 2
TW['tower_walls'](tw, Rr, 0, {14: 'window', 16: 'window', 0: 'window'}, True, TW['Plaster'], (1, 0, 1, 1)); TW['tower_floor'](tw, Rr, 0)
n_ = TW['slots'](Rr)
TW['tower_walls'](tw, Rr, 1, {k: 'window' for k in (0, 2, 16, 14, 12)}, True, TW['Plaster']); TW['tower_floor'](tw, Rr, 1)
if not SEA: TW['cone_roof'](tw, Rr, 1)
else:
    # the tower's hat: a snail shell in place of the cone, as wide as its eaves, rolled like the roofs' edges
    rm = Rr * 1.5; yb = 0.25 + 2 * 2.8; re = rm + 0.12 + 0.6; gg = 1.55; TT = tau * 4.2; NT = 56; NP = 18; n = int(4.2 * NT)
    verts = []; cols = []; faces = []
    for i in range(n + 1):
        t = TT * i / n; s_ = gg ** (-t / tau); gr = 1; a = re * 0.43 * s_ * (1 + 0.035 * math.cos(t * 12)); rc = re * s_ - re * 0.43 * s_; y = yb + 0.42 + 4.9 * (1 - s_)
        for j in range(NP):
            ph = tau * j / NP; r = rc + a * gr * math.cos(ph); dn = a * 0.92 * gr; kk = 1 - sm((t - tau) / 0.7); dn = dn + (max(dn, y - yb + 0.22) - dn) * kk if math.sin(ph) < 0 else dn; q = Vector((math.sin(-t - 2.6) * r, y + dn * math.sin(ph), -math.cos(-t - 2.6) * r)); verts.append(q)
            c = mix(Cream, Rose, 0.4 + 0.4 * math.cos(t * 12 + math.pi)); d = math.degrees(ph); d = d - 360 if d > 180 else d
            if 30 <= d <= 62: c = Coral
            if -12 <= d <= 2: c = mix(Teal, c, 0.2)
            cols.append(mix(c, Lilac, sm(t / TT * 1.7 - 0.2) * 0.8))
    for i in range(n):
        for j in range(NP): faces.append((i*NP+j, i*NP+(j+1)%NP, (i+1)*NP+(j+1)%NP, (i+1)*NP+j))
    tw._emit(verts, faces, cols, False); tw._emit(verts[:NP], [tuple(range(NP))], hexc('#ffe3dc'), False)
    tw._emit([TW['adir'](tau*k/40) * (re - 0.45) + UP * (yb + 0.1) for k in range(40)], [tuple(range(40))], dark(Rose, .2), False)
    tip = sum(verts[-NP:], Vector()) / NP; tw.sphere(tip + UP * 0.22, 0.2, hexc('#fffaf2'), 8, 12)
tw.build('tower', 0, 0, sc)
bl = [o for o in sc.objects if o not in before]
for o in bl: o.location.x += OX; o.location.y -= OZ

if SEA:
    hx = hexc
    for x, z, y, fn, s_, cs in ((6.4, 4.0, 4.1, 'tubes', 1.9, ('#e8c93e',)), (9.0, -0.2, 0, 'branch', 1.5, ('#f2806b', '#ffd9c8')), (2.35, -0.75, 0, 'anemone', 1.4, ('#e88cc0', '#fff0f6')), (7.4, -0.8, 0, 'anemone', 1.5, ('#6cc3bd', '#e6fffb')), (-3.2, -1.9, 0, 'fan', 1.5, ('#9a58c0', '#e0b0ea')), (-1.6, -3.6, 0, 'branch', 1.1, ('#f2c14e', '#fff3c8'))):
        put(G[fn], (x + OX, y, z + OZ), s_, x, *[hx(c) for c in cs])
hx = hexc
grd = FB()
def gy(x, z):
    r = math.hypot(x, z); return (0.10 * math.sin(x * 0.7 + 1.3 * math.sin(z * 0.4)) + 0.22 * math.sin(x * 0.13 + 1) * math.cos(z * 0.17) * min(1, r / 14) + max(0, r - 16) * 0.06 * (0.5 + 0.5 * math.sin(math.atan2(z, x) * 3 + 1))) * sm((r - 8.5) / 4) + 0.03 * math.sin(z * 5 + 1.6 * math.sin(x * 0.9)) 
NN = 150; ext = 45
xs = [math.copysign(abs(u) ** 1.7, u) * ext for u in [-1 + 2 * i / NN for i in range(NN + 1)]]
for i in range(NN):
    for j in range(NN):
        P = [Vector((xs[i+a], gy(xs[i+a], xs[j+c]), xs[j+c])) for a, c in ((0,0),(1,0),(1,1),(0,1))]
        c = shade((hexc('#ecd9ac') if SEA else hexc('#8fc25e')), (H(i, j) - 0.5) * 0.05); grd.tri(P[0], P[1], P[2], c); grd.tri(P[0], P[2], P[3], c)
def gp(x, z): return Vector((x, gy(x, z), z))
for k in range(9):                              # a path of scallops to the door
    t = k / 8; x = 5.25 + OX + 1.6 * t * t + 0.4 * math.sin(t * 5); z = OZ - 1.4 - t * 6.5; p = gp(x, z) + UP * 0.05
    for j in range(16):
        an = tau * j / 16; an2 = tau * (j+1) / 16; rr = lambda q: 0.5 * (1 + 0.07 * math.cos(q * math.pi)); c = [hx('#fff0dc'), hx('#f7c3b4'), hx('#e8d2f0')][k % 3] if SEA else hx('#b5b0a6')
        b.tri(p + UP * 0.06, p + D(an) * rr(j), p + D(an2) * rr(j+1), light(c, 0.2), c if j % 2 else dark(c, .12), c if j % 2 == 0 else dark(c, .12))
        b.tri(p + D(an) * rr(j), p + D(an2) * rr(j+1), p + D(an2) * rr(j+1) - UP * 0.12, dark(c, 0.15)); b.tri(p + D(an) * rr(j), p + D(an2) * rr(j+1) - UP * 0.12, p + D(an) * rr(j) - UP * 0.12, dark(c, 0.15))
cr = [('#f2806b', '#ffd9c8'), ('#e88cc0', '#fff0f6'), ('#f2c14e', '#fff3c8'), ('#7f6bd8', '#d8cffa'), ('#5cc0b4', '#d4fff6')]
import random; rd = random.Random(5)
gar = FB()
for k in range(95 if SEA else 0):
    a_ = rd.random() * tau; r = 9.0 + 12 * rd.random() ** 1.4; x, z = math.cos(a_) * r, math.sin(a_) * r
    if (not CUT and Vector((x, 0, z)).normalized().dot(Vector((6.5, 0, -16)).normalized()) > 0.86): continue
    if CUT and Vector((x, 0, z)).normalized().dot(CN) > 0.72 and r < 13: continue
    cc = [hx(c) for c in cr[rd.randrange(5)]]; w = rd.random(); p = gp(x, z); s_ = 0.9 + rd.random() * 1.1; y_ = rd.random() * 6
    if w < .25: put(G['branch'], p, s_ * 1.2, y_, *cc, bb=gar)
    elif w < .38: put(G['fan'], p, s_ * 1.2, y_, *cc, bb=gar)
    elif w < .48: put(G['brain'], p, s_, y_, cc[0], dark(cc[0], .3), bb=gar)
    elif w < .6: put(G['tubes'], p, s_, y_, cc[0], bb=gar)
    elif w < .72: put(G['anemone'], p, s_ * 1.2, y_, *cc, bb=gar)
    elif w < .85: put(G['rock'], p, s_, y_, 7 + k, bb=gar)
    else: put(G['grass'], p, s_ * 1.5, y_, hx('#5fae5a'), bb=gar)
for (x, z, h) in (((-9, 5, 8), (-10.5, 2.5, 7), (9, 8, 9), (11, 5, 8), (9.5, 11, 10), (-6, 11, 9), (-12, 8, 10), (5, 13, 10), (13, 1, 7)) if SEA else ()):
    for q in range(3): put(lambda bb, c: G['kelp'](bb, c, h - q, int(70 + x * 3 + q)), gp(x + q * 0.7, z + q * 0.5), 1, q, hx('#6f8f3a'), bb=gar)
lan = FB()
for (x, z) in (((0.9, -4.4), (4.6, -3.9), (2.0, -7.0), (5.6, -6.4)) if SEA else ()):
    for k in range(3):
        an = tau * k / 3 + x; h = 1.0 + 0.5 * H(int(x * 10) + 50, k); p = gp(x, z); pp = [p + D(an) * 0.05, p + D(an) * 0.12 + UP * h * .55, p + D(an) * .22 + UP * h * .95, p + D(an) * .36 + UP * h * .9]
        b.limb(pp, [.04, .03, .022, .014], hx('#2f7f8a'), 5, k); gl.lump(pp[-1] - UP * 0.1, (0.1, 0.14, 0.1), hx('#8ff6ea'), k, 1, 0.04)

obs = [o.build(n_, 0, 0, sc) for o, n_ in ((b, 'shell'), (grd, 'ground'), (gar, 'garden'))]
go = gl.build('glow', 0, 0, sc) if gl.v else None
bub = FB(); 
for k in range(26): t = k / 26; bub.lump(Vector((6.4 + OX, 5.6, 4.0 + OZ)) + UP * (t * 5.5) + D(k * 2.4) * (0.12 + 0.45 * t), 0.05 + 0.08 * H(9, k), hx('#eaffff'), k, 2, 0.0)
if SEA:
    bo = bub.build('bubbles', 0, 0, sc)
    mer = M['figure']('flowing', 'fade', hx('#2fa7a0'), hx('#6a5fd0'), hx('#4fc3c0'), 'shells', hx('#c79be0'), 'star', hx('#f2806b'), M['SKIN'][0], hx('#c4473a')).build('mermaid', 0, 0, sc)
    mer.location = (0.15, 5.6, 0.7); mer.rotation_euler = (math.radians(-10), 0, math.radians(-25))
# ---------------------------------------------------------------- water: fog by distance, a net of light on what faces up
def fog(mat, emis=0.0, caus=True):
    nt = mat.node_tree; N = nt.nodes; L = nt.links; o = next(n for n in N if n.type == 'OUTPUT_MATERIAL'); src = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    at = next((n for n in N if n.type == 'ATTRIBUTE'), None)
    if emis: L.new(at.outputs['Color'], src.inputs['Emission Color']); src.inputs['Emission Strength'].default_value = emis
    elif caus:
        geo = N.new('ShaderNodeNewGeometry'); vo = N.new('ShaderNodeTexVoronoi'); vo.feature = 'DISTANCE_TO_EDGE'; vo.inputs['Scale'].default_value = 0.75
        ns = N.new('ShaderNodeTexNoise'); ns.inputs['Scale'].default_value = 0.6; mx = N.new('ShaderNodeVectorMath'); mx.operation = 'ADD'; L.new(geo.outputs['Position'], ns.inputs['Vector']); L.new(geo.outputs['Position'], mx.inputs[0]); L.new(ns.outputs['Color'], mx.inputs[1]); L.new(mx.outputs[0], vo.inputs['Vector'])
        mr = N.new('ShaderNodeMapRange'); mr.inputs[1].default_value = 0.0; mr.inputs[2].default_value = 0.11; mr.inputs[3].default_value = 1; mr.inputs[4].default_value = 0; L.new(vo.outputs['Distance'], mr.inputs[0])
        sx = N.new('ShaderNodeSeparateXYZ'); L.new(geo.outputs['Normal'], sx.inputs[0]); m1 = N.new('ShaderNodeMath'); m1.operation = 'MULTIPLY'; m1.use_clamp = True; L.new(sx.outputs['Z'], m1.inputs[0]); L.new(mr.outputs[0], m1.inputs[1])
        m2 = N.new('ShaderNodeMath'); m2.operation = 'MULTIPLY'; m2.inputs[1].default_value = 0.32; L.new(m1.outputs[0], m2.inputs[0]); L.new(at.outputs['Color'], src.inputs['Emission Color']); L.new(m2.outputs[0], src.inputs['Emission Strength'])
    cd = N.new('ShaderNodeCameraData'); m = N.new('ShaderNodeMapRange'); m.inputs[1].default_value = 17; m.inputs[2].default_value = 58; m.inputs[3].default_value = 0; m.inputs[4].default_value = 1; L.new(cd.outputs['View Distance'], m.inputs[0])
    po = N.new('ShaderNodeMath'); po.operation = 'POWER'; po.inputs[1].default_value = 0.75; L.new(m.outputs[0], po.inputs[0])
    em = N.new('ShaderNodeEmission'); em.inputs[0].default_value = FOG; mi = N.new('ShaderNodeMixShader'); L.new(po.outputs[0], mi.inputs[0]); L.new(src.outputs[0], mi.inputs[1]); L.new(em.outputs[0], mi.inputs[2]); L.new(mi.outputs[0], o.inputs['Surface'])
FOG = (0.035, 0.30, 0.43, 1)
base = bpy.data.materials['Toon']; bare = base.copy()
if SEA: fog(base)
ib = bare.copy(); fog(ib, 0, False); gm = bare.copy(); fog(gm, 1.5); bm_ = bare.copy(); fog(bm_, 0.7)
def setm(o, m): o.data.materials.clear(); o.data.materials.append(m)
if SEA: setm(go, gm); setm(bo, bm_)
w = bpy.data.worlds.new('Sea'); sc.world = w; w.use_nodes = True; nt = w.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND'); bg.inputs[1].default_value = 1.15 if SEA else 0.9
ge = nt.nodes.new('ShaderNodeTexCoord'); sp = nt.nodes.new('ShaderNodeSeparateXYZ'); ra = nt.nodes.new('ShaderNodeValToRGB'); nt.links.new(ge.outputs['Generated'], sp.inputs[0]); mrr = nt.nodes.new('ShaderNodeMapRange'); mrr.inputs[1].default_value = -1; nt.links.new(sp.outputs['Z'], mrr.inputs[0]); nt.links.new(mrr.outputs[0], ra.inputs[0]); nt.links.new(ra.outputs[0], bg.inputs[0])
ra.color_ramp.elements[0].position = 0.5; ra.color_ramp.elements[0].color = FOG; ra.color_ramp.elements[1].position = 0.85; ra.color_ramp.elements[1].color = (0.35, 0.85, 0.9, 1)
def lamp(kind, e, c, loc=(0, 0, 0), rot=(0, 0, 0), size=0.3):
    l = bpy.data.lights.new('l', kind); l.energy = e; l.color = c; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); p = Vector(loc); o.location = (p.x, -p.z, p.y); o.rotation_euler = rot
    if kind == 'POINT': l.shadow_soft_size = size
    else: l.angle = 0.12
    return o
if not SEA: ra.color_ramp.elements[0].color = (0.55, 0.78, 0.95, 1); ra.color_ramp.elements[1].color = (0.25, 0.5, 0.9, 1)
lamp('SUN', 4.0, (1.0, 0.95, 0.82), rot=(math.radians(40), 0, math.radians(24)))
cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(cam); sc.camera = cam
e, t = Vector((6.5, 4.0, -17.5)), Vector((0.2, 4.1, 0))
e = Vector((e.x, -e.z, e.y)); t = Vector((t.x, -t.z, t.y)); cam.location = e; cam.rotation_euler = (t - e).to_track_quat('-Z', 'Y').to_euler(); cam.data.lens = 38
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.device = 'CPU'
sc.render.resolution_x, sc.render.resolution_y = W_, H_; sc.render.resolution_percentage = 100
for v in ('AgX', 'Standard'):
    try: sc.view_settings.view_transform = v
    except Exception: pass
sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
