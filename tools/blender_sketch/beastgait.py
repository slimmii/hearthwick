# The farm animals, the goat, the bear and the dog on jointed legs: one limb a leg, shaped along its joints (shoulder, elbow,
# knee, fetlock, toe; hip, stifle, hock, fetlock, toe) and bent by them, a trunk that bends at the loin, and the horse's own
# gaits (horserun.py's Gait and Leg) for legs of any length. Ports to Scripts/Ambient/Model/BeastFrame.cs (the joints, the
# pose) and AnimalMeshes.Limbs.cs (the limbs). The cow, the goat and the dog are animallook.py's; the sheep, the pig and the
# bear are only stood in for here by plain bodies. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/beastgait.py -- OUT.png VIEW SAMPLES W H
#   VIEW: stand, or a speed for the length of the legs: v0.5 (a walk), v1.6 (a trot), v2.8 (a canter), v4.6 (a gallop); lie
import sys, os, math
import numpy as np
S = os.path.dirname(os.path.abspath(__file__)) + '/'
src = open(S + 'horserun.py').read().split("# ------------------------------------------------------------------ the horse's bones")[0]
# (animallook.py's animals, without their legs)
look = open(S + 'animallook.py').read().rsplit('if bpy.app.background:', 1)[0]
for legs in ('((-0.22, -0.44), (0.22, -0.44), (-0.22, 0.44), (0.22, 0.44))', '((-0.15, -0.27), (0.15, -0.27), (-0.15, 0.27), (0.15, 0.27))', '((-0.1, -0.19), (0.1, -0.19), (-0.1, 0.19), (0.1, 0.19))'): look = look.replace(legs, '()')
exec(src.replace("exec(open(S + 'animallook.py').read().rsplit('if bpy.app.background:', 1)[0])", 'exec(look)'))

sub = lambda a, b: (a[0] - b[0], a[1] - b[1])
LOIN, CROUP, CHEST, HEAD, TAIL, LEGS = 0, 1, 2, 3, 4, 5
class Beast:
    """joints (y, z) standing square: fore, hind; x: how far out they stand; w: the limb's half widths at the top, the shoulder, the
    upper arm, the elbow, the forearm, the knee, the cannon, the fetlock and over the foot; body: its middle's height."""
    def __init__(s, body, fore, hind, x, wf, wh, bend=1.0, lively=1.0, col=White, foot='hoof', footr=.1, footc=hexc('#4a3d3a')):
        s.body, s.fore, s.hind, s.x, s.wf, s.wh, s.flex, s.lively, s.col, s.foot, s.footr, s.footc = body, fore, hind, x, wf, wh, bend, lively, col, foot, footr, footc
        s.leg = hind[0][0]; ch = lambda J, c1, c2, q0, q1: Leg(sub(J[1], J[0]), sub(J[2], J[1]), sub(J[3], J[2]), c1, c2, q0, q1); s.cf = ch(fore, .75, -1.0, -.12, 1.75); s.ch = ch(hind, -1.0, .12, -.2, 1.5)
        s.rest = [(body, 0), (body, hind[0][1] * .45), (body, fore[0][1] * .45), (0, 0), (0, 0)] + [J[k] for i in range(4) for J in [fore if i < 2 else hind] for k in range(4)]
COW = Beast(.92, [(.86, -.46), (.63, -.385), (.36, -.425), (.12, -.425), (0, -.47)], [(.88, .42), (.65, .33), (.39, .53), (.12, .485), (0, .44)], (.225, .225),
            (.10, .15, .155, .125, .098, .104, .078, .094, .094), (.10, .155, .155, .132, .10, .092, .076, .094, .094), footr=.112)
SHEEP = Beast(.54, [(.47, -.25), (.345, -.20), (.20, -.225), (.07, -.225), (0, -.25)], [(.48, .25), (.36, .19), (.215, .315), (.07, .285), (0, .26)], (.165, .165),
            (.06, .08, .08, .066, .05, .055, .043, .053, .053), (.06, .085, .085, .07, .052, .05, .043, .053, .053), lively=1.5, col=hexc('#4a3f42'), footr=.06, footc=hexc('#372e2f'))
PIG = Beast(.42, [(.34, -.25), (.24, -.21), (.145, -.23), (.055, -.23), (0, -.25)], [(.36, .25), (.26, .19), (.165, .295), (.055, .265), (0, .245)], (.16, .16),
            (.06, .085, .085, .072, .06, .06, .052, .058, .058), (.06, .095, .095, .08, .06, .058, .052, .058, .058), lively=1.5, col=hexc('#f0a9a0'), footr=.066, footc=hexc('#8a5f58'))
GOAT = Beast(.62, [(.55, -.28), (.40, -.225), (.24, -.25), (.08, -.25), (0, -.28)], [(.57, .27), (.425, .20), (.26, .34), (.08, .30), (0, .27)], (.15, .15),
            (.07, .10, .10, .08, .058, .06, .046, .058, .058), (.07, .105, .105, .085, .06, .056, .046, .058, .058), lively=1.3, col=hexc('#efe7d6'), footr=.066)
BEAR = Beast(.80, [(.70, -.42), (.46, -.34), (.215, -.385), (.075, -.385), (0, -.44)], [(.72, .42), (.47, .31), (.21, .46), (.075, .425), (0, .36)], (.23, .235),
            (.12, .165, .165, .15, .13, .125, .115, .12, .12), (.12, .175, .175, .155, .13, .12, .11, .12, .12), 1.3, col=hexc('#f1ebdc'), foot='paw', footr=.135, footc=hexc('#e8dfcb'))
DOG = Beast(.35, [(.35, -.20), (.22, -.155), (.095, -.185), (.042, -.19), (0, -.215)], [(.355, .19), (.235, .13), (.125, .255), (.042, .215), (0, .185)], (.10, .10),
            (.045, .066, .068, .056, .046, .045, .04, .046, .046), (.045, .072, .076, .062, .044, .040, .036, .044, .044), 1.6, lively=1.0, col=mix(hexc('#7f848f'), White, .45), foot='paw', footr=.056, footc=White)

def limb(b, a, hind, x):
    """A leg round its joints: rings from inside the trunk down to over the foot, the thigh's mass behind its stifle, the point of the hock behind its joint."""
    J = a.hind if hind else a.fore; w = a.wh if hind else a.wf; kz = (1.35, 1.4, 1.42, 1.3, 1.25, 1.28, 1.14, 1.08, 1.05) if hind else (1.2, 1.22, 1.2, 1.12, 1.07, 1.1, 1.08, 1.08, 1.05)
    m = lambda p, q, t: (lerp(p[0], q[0], t), lerp(p[1], q[1], t)); up = (J[0][0] + (J[0][0] - J[1][0]) * .42, J[0][1] - .1 * (J[1][1] - J[0][1]))
    c = [up, J[0], m(J[0], J[1], .55), m(J[1], J[2], .10), m(J[1], J[2], .55), J[2], m(J[2], J[3], .5), J[3], m(J[3], J[4], .42)]
    dz = (.1, .15, .42, .55, .22, .14, .05, 0, 0) if hind else (0, 0, -.05, -.1, 0, -.08, 0, 0, 0)
    keys = [(p[0], p[1] + dz[i] * w[i], w[i], w[i] * kz[i]) for i, p in enumerate(c)]; keys = [(keys[0][0] + w[0] * .5, keys[0][1], .004, .004)] + keys
    rows = smooth(keys, 27); seg = 14
    grid(b, [[Vector((x + spow(math.cos(math.tau * j / seg), .92) * r[2], r[0], r[1] + spow(math.sin(math.tau * j / seg), .92) * r[3])) for j in range(seg)] for r in rows], a.col, True)
    z = m(J[3], J[4], .42)[1]
    with b.push((x, 0, 0)):
        if a.foot == 'hoof': hoof(b, m(J[3], J[4], .32)[0], 0, a.footr, a.footc, z - a.footr * .02)
        else:
            r = a.footr; b.ellipsoid((0, r * .60, J[4][1] + r * .45), (r * 1.05, r * .62, r * 1.32), a.footc, 8, 14)
            for k in range(4): q = k - 1.5; b.ellipsoid((q * r * .5, r * .42, J[4][1] - r * (.55 - .2 * abs(q))), (r * .29, r * .4, r * .46), a.footc, 6, 9); b.ellipsoid((q * r * .52, r * .2, J[4][1] - r * (1.0 - .2 * abs(q))), (r * .1, r * .1, r * .17), Dark, 4, 6)

def bones(a, P, part):
    """How much each bone moves each point. part: 'trunk' (by z), a bone, or (leg, hind)."""
    P = np.asarray(P); W = np.zeros((len(P), LEGS + 16)); y, z = P[:, 1], P[:, 2]; st = lambda x: (lambda t: t * t * (3 - 2 * t))(np.clip(x, 0, 1))
    def trunk(): h = st((z - .1 * a.hind[0][1]) / (.9 * a.hind[0][1])); f = st((z - .1 * a.fore[0][1]) / (.9 * a.fore[0][1])); T = np.zeros_like(W); T[:, CROUP], T[:, CHEST], T[:, LOIN] = h, f, 1 - h - f; return T
    if part == 'trunk': return trunk()
    if isinstance(part, int): W[:, part] = 1; return W
    l, hind = part; J = a.hind if hind else a.fore; w = a.wh if hind else a.wf; b = LEGS + 4 * l
    def past(j, r):
        """How far down past joint j, across the plane that halves its bend."""
        p0, p1, p2 = (np.array(J[k]) for k in (j - 1, j, j + 1)); u = (p1 - p0) / np.linalg.norm(p1 - p0) + (p2 - p1) / np.linalg.norm(p2 - p1); u /= np.linalg.norm(u); return st(((y - p1[0]) * u[0] + (z - p1[1]) * u[1]) / r + .5)
    top = st((y - J[0][0] + .1 * w[1]) / (w[1] * 1.3)); s1, s2, s3 = past(1, w[3] * 1.7), past(2, w[5] * 1.35), past(3, w[7] * .7); W[:, b], W[:, b + 1], W[:, b + 2], W[:, b + 3] = 1 - s1, s1 * (1 - s2), s1 * s2 * (1 - s3), s1 * s2 * s3
    T = np.zeros_like(W); T[:, CROUP if hind else CHEST] = 1; return W * (1 - top)[:, None] + T * top[:, None]

def pose(a, v, ph, lie=0.0):
    g = Gait(v * a.lively); y, pitch, roll, yaw, bend, nod = g.body(ph); L = a.leg; turn = [0.0] * (LEGS + 16); at = [None] * (LEGS + 16); y = y * L - lie * L * .62; bend *= a.flex; pitch *= .9
    turn[0] = pitch; at[0] = (a.body + y, 0); short = []
    def child(i, p, r): o = rot(sub(a.rest[i], a.rest[p]), turn[p]); at[i] = (at[p][0] + o[0], at[p][1] + o[1]); turn[i] = r
    child(CROUP, 0, pitch + bend); child(CHEST, 0, pitch - bend * .55); at[HEAD], turn[HEAD] = at[CHEST], turn[CHEST] - nod * .8; at[TAIL], turn[TAIL] = at[CROUP], turn[CROUP]
    for l in range(4):
        fore = l < 2; J = a.fore if fore else a.hind; b = LEGS + 4 * l; child(b, CHEST if fore else CROUP, 0); z, h, tip, down = g.foot(l, ph); toe = (h * L, J[4][1] + z * L)
        if lie: toe = (0, J[4][1] + (.55 if fore else -.62) * L * lie); tip = (1.5 if fore else 0) * lie
        f = rot(sub(J[3], J[4]), -tip); f = (toe[0] + f[0], toe[1] + f[1]); a0, a1, a2, sh = (a.cf if fore else a.ch).solve(f[0] - at[b][0], f[1] - at[b][1])
        if sh > 0: d = math.hypot(f[0] - at[b][0], f[1] - at[b][1]); m = min(sh, .08 * L) / d; at[b] = (at[b][0] + (f[0] - at[b][0]) * m, at[b][1] + (f[1] - at[b][1]) * m); sh -= min(sh, .08 * L)
        turn[b] = a0; child(b + 1, b, a1); child(b + 2, b + 1, a2); child(b + 3, b + 2, -tip); short.append(sh if down else 0)
    return turn, at, short

class RB(FB):
    def __init__(s): super().__init__(); s.w = []; s.n = 0
    def new(s): P = np.array([(x, z, -y) for x, y, z in s.v[s.n:]]); s.n = len(s.v); return P
def make(name, a):
    b = RB()
    if name in ('cow', 'goat', 'dog'):
        {'cow': lambda: cow(b, 1), 'goat': lambda: goat(b), 'dog': lambda: dog(b)}[name](); P = b.new(); W = bones(a, P, 'trunk'); neck, tail = {'cow': (-.52, .72), 'goat': (-.38, .42), 'dog': (-.25, .27)}[name]
        hd = P[:, 2] < neck; W[hd] = 0; W[hd, HEAD] = 1; b.w.append(W)
    else:
        r = {'sheep': (.36, .33, .54), 'pig': (.27, .25, .5), 'bear': (.42, .36, .74)}[name]; c = {'sheep': hexc('#f6f2e6'), 'pig': hexc('#f0a9a0'), 'bear': hexc('#f1ebdc')}[name]
        b.ellipsoid((0, a.body, 0), r, c, 16, 24); b.w.append(bones(a, b.new(), 'trunk')); k = {'sheep': (.67, -.55, .14), 'pig': (.47, -.52, .19), 'bear': (.84, -.8, .22)}[name]
        b.ellipsoid((0, k[0], k[1]), (k[2], k[2], k[2] * 1.5), a.col, 10, 16); b.w.append(bones(a, b.new(), HEAD))
    for l in range(4): limb(b, a, l >= 2, (-1 if l % 2 == 0 else 1) * a.x[l // 2]); b.w.append(bones(a, b.new(), (l, l >= 2)))
    b.W = np.concatenate(b.w); return b
def bent(a, P, W, turn, at):
    out = np.zeros_like(P); rest = list(a.rest); rest[HEAD] = rest[CHEST]; rest[TAIL] = rest[CROUP]
    for i in range(W.shape[1]):
        w = W[:, i]
        if w.any(): c, q = math.cos(turn[i]), math.sin(turn[i]); dy, dz = P[:, 1] - rest[i][0], P[:, 2] - rest[i][1]; out += w[:, None] * np.stack([P[:, 0], at[i][0] + dy * c - dz * q, at[i][1] + dy * q + dz * c], -1)
    return out

ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
ALL = [('cow', COW, 0), ('bear', BEAR, 2.35), ('goat', GOAT, 4.3), ('sheep', SHEEP, 5.75), ('pig', PIG, 7.1), ('dog', DOG, 8.25)]
sc = sketch_scene('BeastGait', (30, 30, 6), (0.42, 0.62, 0.28), 'Grass'); moving = VIEW.startswith('v'); rows = 4 if moving else 1; PIC = []
for nm, a, x in ALL:
    b = make(nm, a); P0 = np.array([(p[0], p[2], -p[1]) for p in b.v])
    for r in range(rows):
        t, at, sh = pose(a, float(VIEW[1:]) if moving else 0.0, r / 4 + .05 if moving else .5, 1.0 if VIEW == 'lie' else 0.0); P = bent(a, P0, b.W, t, at); b.v = [(p[0], -p[2], p[1]) for p in P]; b.build(nm + str(r), 0); print(nm, r, 'short', [round(s * 1000) for s in sh], 'mm')
        for o in list(sc.collection.objects):
            if o.type == 'MESH' and o.name.startswith(nm + str(r)):
                for p in o.data.polygons: p.use_smooth = True
                o.rotation_euler.z = -math.pi / 2 if VIEW != 'stand34' else -2.3; o.location = (x - 4.4, 0, 1.75 * (rows - 1 - r))
for r in range(rows):
    g = bpy.data.meshes.new('g'); y0 = 1.75 * r; g.from_pydata([(-6, -.5, y0), (5, -.5, y0), (5, .5, y0), (-6, .5, y0)], [], [(0, 1, 2, 3)]); sc.collection.objects.link(bpy.data.objects.new('g', g))
cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co; cam.type = 'ORTHO'; cam.ortho_scale = 10.6
at_, frm = (-.35, 0, .87 * rows), (-.35, -21, .87 * rows + 2.2); co.location = frm; co.rotation_euler = (Vector(at_) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler()
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
