# The falls of the brooks the rivers come from (game metres, y up): spring water, so a thread of it running down the rock, and in
# the snowy north most of it frozen: ice in strands hanging from the lip down the rock, thick and knobbly at the root, some of
# them down to the pool, where they stand in a foot of ice; the thread runs down a gap between them. Ports to
# Scripts/World/BrooksFeature.cs (same names, same numbers). Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/brookfall.py -- OUT.png VIEW SAMPLES W H   (VIEW: high (19 m), low (2.5 m), thaw)
import bpy, sys, math, os
HERE = os.path.dirname(os.path.abspath(__file__)); src = open(os.path.join(HERE, 'cavelook.py')).read().split('# ---- the dripstone')[0]; exec(src)
OUT, VIEW, SPP, W_, H_ = sys.argv[sys.argv.index('--') + 1:][:5]; SPP, W_, H_ = int(SPP), int(W_), int(H_)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
sc = bpy.context.scene
ICE, DEEP, WHITE = hexc('#d6ebf7'), hexc('#8fc3e6'), hexc('#fafdff')
def h1(a, b): return H3(a, b, 3, 77)
DROP = 2.5 if VIEW == 'low' else 19.0; HALF = 0.45 if VIEW == 'low' else 0.55
def rock(x, y):                                                                        # how far out the rock is at a height over the pool (the game asks the ground)
    t = min(1, max(0, 1 - y / DROP)); return 2.6 * t ** 1.15 + 0.5 * (value3(x * 0.5, y * 0.45, 1, 5) - 0.5) + 0.25 * math.sin(y * 1.9)
def strand(b, u, top, length, r, seed, seg=6):
    """One of them: from `top` over the pool down the rock, r thick at its root, `length` long; one that gets to the pool stands on it."""
    foot = top - length <= 0.05; rows = max(3, min(22, round(length / 0.55))); g = []; info = []
    for i in range(rows + 1):
        t = i / rows; y = top - length * t; body = (0.62 + 0.38 * abs(2 * t - 0.9)) if foot else (1 - t) ** 0.7
        knob = 1 + 0.22 * (h1(seed, i) - 0.5) + (0.12 if i % 2 else -0.06); rr = max(0.012, r * body * knob) + (0.9 * r * sm(0.12, 0, y / max(length, 1)) if foot else 0)
        c = V(u + 0.12 * math.sin(y * 0.7 + seed), y, rock(u, y) + rr * 0.55); g.append([c + V(math.sin(math.tau * j / seg) * rr, 0, math.cos(math.tau * j / seg) * rr * 0.8) for j in range(seg)]); info.append((t, h1(seed + 5, i)))
    b.grid(g, lambda i, j: mix(mix(DEEP, ICE, 0.35 + 0.65 * math.cos(math.tau * j / seg) ** 2), WHITE, 0.9 * info[i][1] * (0.45 + 0.55 * (1 - info[i][0]))), True)
def frozen(b, half, drop, seed):
    """The ice of a fall: strands on either side of the thread, the longer the nearer to it, small ones between them along the lip."""
    n = 5 + round(min(drop, 20) * 0.45); big = 0.10 + 0.016 * min(drop, 20); wide = half + 0.35 + 0.075 * min(drop, 20)
    for side in (-1, 1):
        for k in range(n):
            f = (k + 0.35 + 0.5 * h1(seed + side, k)) / n; u = side * (half * 0.55 + (wide - half * 0.55) * f); ln = drop * (1.12 - 0.95 * f) * (0.45 + 0.75 * h1(seed + 20 + side, k)); ln = min(ln, drop)
            strand(b, u, drop + 0.05, max(0.25, ln), big * (1.05 - 0.6 * f) * (0.7 + 0.6 * h1(seed + 40 + side, k)), seed + k * 7 + side)
    if drop > 6:                                                                      # ledges on the way down catch some as well
        for k in range(5):
            u = (h1(seed + 60, k) - 0.5) * 2 * wide * 0.8; u += math.copysign(half * 0.5, u); y = drop * (0.25 + 0.55 * h1(seed + 61, k)); strand(b, u, y, min(y, drop * (0.1 + 0.18 * h1(seed + 62, k))), big * 0.75, seed + 90 + k)
def thread(b, half, drop):
    g = []
    for i in range(41):
        t = i / 40; y = drop * (1 - t); g.append([V(u * half * (1 - 0.35 * math.sin(math.pi * t)) + 0.1 * math.sin(y * 0.8), y, rock(0, y) + 0.12 + 0.1 * (1 - u * u)) for u in (-1, -0.5, 0, 0.5, 1)])
    b.grid(g, lambda i, j: mix(hexc('#5fb4d8'), WHITE, 0.4 + 0.5 * H3(j, i // 7, 1, 3)))
def mat(name, rough, trans=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); a = nt.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; nt.links.new(a.outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = rough; return m
S = DROP * 0.75 + 4; R = Mesh(); N = 60
R.grid([[V(-S + 2 * S * j / N, y, rock(-S + 2 * S * j / N, y)) for j in range(N + 1)] for y in [DROP * (1 - i / 40) for i in range(41)]], lambda i, j: mix(hexc('#a29d93'), hexc('#86817a'), 0.5 + 0.5 * math.sin(i * 1.1)))
SN = Mesh(); SN.grid([[V(-S, DROP, 0.2), V(S, DROP, 0.2)], [V(-S, DROP + 0.6, -14), V(S, DROP + 0.6, -14)]], lambda i, j: hexc('#eef4fa')); SN.grid([[V(-S, 0.05, 1), V(S, 0.05, 1)], [V(-S, -0.3, 30), V(S, -0.3, 30)]], lambda i, j: hexc('#eef4fa'))
P = Mesh(); P.grid([[V(0, 0.12, 4)] * 24, [V(math.sin(math.tau * j / 24) * 2.4, 0.12, 4 + math.cos(math.tau * j / 24) * 1.8) for j in range(24)]], lambda i, j: hexc('#4fa3cf') if i == 0 else hexc('#bfe3f0'), True)
I, T = Mesh(), Mesh(); thread(T, HALF, DROP)
if VIEW != 'thaw': frozen(I, HALF, DROP, 7)
R.build('Rock', mat('Rock', 0.9)); SN.build('Snow', mat('Snow', 0.9)); P.build('Pool', mat('Pool', 0.2)); T.build('Thread', mat('Thread', 0.25))
if I.v: I.build('Ice', mat('Ice', 0.18), smooth=False)
l = bpy.data.lights.new('Sun', 'SUN'); l.energy = 3; l.angle = 0.05; lo = bpy.data.objects.new('Sun', l); sc.collection.objects.link(lo); lo.rotation_euler = (0.8, 0.25, 0.5)
w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True; next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs[0].default_value = (0.45, 0.62, 0.85, 1)
cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co; cam.lens = 32
B = lambda p: Vector((p[0], -p[2], p[1])); at, frm = B((0, DROP * 0.48, 1)), B((DROP * 0.35 + 1, DROP * 0.35 + 1.2, DROP * 1.15 + 6)); co.location = frm; co.rotation_euler = (at - frm).to_track_quat('-Z', 'Y').to_euler()
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True)
