# What one fills where the rivers rise (game metres, y up, standing on y = 0): the glass bottle (thick green glass, a little crooked, its
# cork hanging by a string), the same with spring water in it (corked, drops running down the cold glass, a paper label with a drop on it),
# and with star-touched water: dusk in a bottle, the northern lights as two curtains in it and stars between them, a silver star on the
# string. Glass is a see-through shell round what is in it, so whatever shines does so by itself.
# Ported to Springs/SpringMeshes.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/springwater.py -- OUT.png VIEW SAMPLES W H   (VIEW: row)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'cooking.py').read().rsplit('if bpy.app.background:', 1)[0])

CORK, GLASSC, LABEL, TIE = hexc('#c9a26a'), hexc('#a9dcc4'), hexc('#fbf1da'), hexc('#c8453a')
WATER, WATERL = hexc('#8fd6ee'), hexc('#d3f2fb'); DUSK, DUSKL = hexc('#2b2f7e'), hexc('#3f56b8'); AUR = [hexc('#7dffc0'), hexc('#c38bff')]; STAR = hexc('#fff3b8')
# the outside of the glass and the room in it (radius, height)
SHELL = [(0, .004), (.05, 0), (.064, .008), (.068, .03), (.068, .13), (.062, .158), (.04, .186), (.026, .204), (.0235, .25), (.0235, .262)]
LIP = [(.0235, .25), (.031, .254), (.032, .264), (.027, .27), (.0235, .271)]
def fill(b, top, low, high):
    """Water up to the shoulder, its surface lighter."""
    b.lathe((0, 0, 0), [(0, .012), (.05, .012), (.06, .03), (.06, .128), (.0545, .154), (.045, .168)], low, 20); b.lathe((0, 0, 0), [(.045, .168), (0, .169)], high, 20)
def cork(b, at, turn=0.0):
    b.stack.append(b.xf @ Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z')); b.lathe((0, 0, 0), [(0, 0), (.02, 0), (.0225, .022), (.027, .03), (.0275, .046), (.024, .05), (0, .05)], CORK, 12)
    for k in range(5): b.lump(tuple(D(1.3 * k) * .026 + Y * (.033 + .003 * (k % 3))), (.003, .003, .003), shade(CORK, -.3), k, 0, 0)
def string(b, col, y=.206, r=.029): [b.lathe((0, y + .0065 * k, 0), [(r, -.004), (r + .005, 0), (r, .004)], shade(col, -.05 * k), 14) for k in range(3)]
def label(b, h0, h1, wide, col, rim):
    """A paper band stuck round the front, a little off the glass, its corners up."""
    n = 8; g = [[V(math.sin((j / n - .5) * wide) * .0705, h0 + (h1 - h0) * i, -math.cos((j / n - .5) * wide) * .0705) for j in range(n + 1)] for i in (0, 1)]
    for j in range(n): b.tri(g[0][j], g[0][j + 1], g[1][j + 1], col); b.tri(g[0][j], g[1][j + 1], g[1][j], col)
    for i in (0, 1): b.sweep([p * 1.0 for p in g[i]], [.0022] * (n + 1), [.0022] * (n + 1), rim, 4)
def empty(b):
    string(b, STRING); b.sweep([V(.03, .21, -.008), V(.058, .19, -.028), V(.08, .15, -.042), V(.082, .112, -.044)], [.003] * 4, [.003] * 4, STRING, 5); b.stack.append(b.xf); cork(b, (.082, .066, -.044), .28); b.stack.pop() if len(b.stack) > 1 else None
def spring(b):
    fill(b, .168, WATER, WATERL); cork(b, (0, .243, 0)); b.stack.pop(); string(b, hexc('#4a8df0'))
    label(b, .05, .112, 1.7, LABEL, hexc('#c9a15a'))
    z = -.0735; b.lathe((0, .081, z + .002), [(0, -.017), (.0125, -.011), (.015, -.003), (.011, .006), (.005, .014), (0, .021)], hexc('#3f9fd8'), 12, sz=.22)
    for k in range(7): a = 2.4 * k + .8; r = .0665 if k % 2 else .0685; b.lump(tuple(D(a) * .0685 + Y * (.035 + .017 * k)), (.0045, .0075, .0045), WATERL, k, 1, 0)
    for k in range(4): b.lump(tuple(D(1.7 * k) * .03 + Y * (.05 + .028 * k)), (.005, .005, .005), WATERL, k, 1, 0)
def star5(b, c, r, col, face=-1, th=.004):
    c = Vector(c); p = [c + V(math.sin(math.pi * k / 5) * r * (1 if k % 2 == 0 else .45), math.cos(math.pi * k / 5) * r * (1 if k % 2 == 0 else .45), 0) for k in range(10)]
    for s in (-1, 1): [b.tri(c + V(0, 0, s * th), p[k], p[(k + 1) % 10], shade(col, .12 * (k % 2))) for k in range(10)]
def starry(b):
    fill(b, .168, DUSK, DUSKL); cork(b, (0, .243, 0)); b.stack.pop(); string(b, hexc('#d8dde6'))
    # the lights: curtains that hang in the water just under the glass, bright below and fading up into the dusk
    for q in range(2):
        n = 26; lo, hi, top = [], [], []
        for j in range(n + 1): a = (.2 + q * math.pi) + 2.7 * j / n; r = .0615; y = (.05, .085)[q] + .014 * math.sin(3.1 * a + q) + .007 * math.sin(7 * a); lo.append(D(a) * r + Y * y); hi.append(D(a) * (r + .0004) + Y * (y + .02)); top.append(D(a) * r + Y * min(.146, y + .05 + .008 * math.sin(9 * a)))
        for j in range(n):
            c = AUR[q]; m = tuple((c[i] + DUSKL[i]) / 2 for i in range(len(c)))
            b.tri(lo[j], lo[j + 1], hi[j + 1], c); b.tri(lo[j], hi[j + 1], hi[j], shade(c, .1)); b.tri(hi[j], hi[j + 1], top[j + 1], m); b.tri(hi[j], top[j + 1], top[j], m)
    for k in range(13): a = 2.4 * k + .4; b.lump(tuple(D(a) * .0625 + Y * (.024 + .0098 * k)), (.0032 + .0016 * (k % 3 == 0),) * 3, STAR, k, 0, 0)
    b.sweep([V(.004, .206, -.032), V(.012, .185, -.05), V(.012, .168, -.066)], [.0022] * 3, [.0022] * 3, hexc('#d8dde6'), 5); star5(b, (.012, .148, -.071), .021, hexc('#f4f6ff'))
def glass(b):
    b.lathe((0, 0, 0), SHELL, GLASSC, 20)
def lip(b): b.lathe((0, 0, 0), LIP, hexc('#7fc3a6'), 16)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('SpringLook', (30, 30, 16), (0.93, 0.86, 0.72), 'Cloth'); K = 10.0
    gm = bpy.data.materials.new('SeeThrough'); gm.use_nodes = True; nt = gm.node_tree; nt.nodes.clear(); out = nt.nodes.new('ShaderNodeOutputMaterial'); mix = nt.nodes.new('ShaderNodeMixShader'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); gl = nt.nodes.new('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value = .12; gl.inputs['Color'].default_value = (.75, 1, .88, 1); tr.inputs['Color'].default_value = (.86, .97, .92, 1); mix.inputs[0].default_value = .25
    nt.links.new(tr.outputs[0], mix.inputs[1]); nt.links.new(gl.outputs[0], mix.inputs[2]); nt.links.new(mix.outputs[0], out.inputs[0])
    for i, fn in enumerate((empty, spring, starry)):
        for part in (fn, lip, glass):
            b = FB(); b.stack.append(b.xf @ Matrix.Scale(K, 4) @ Matrix.Translation(((i - 1) * -.26, .012, 0)) @ Matrix.Rotation(.12, 4, 'Y')); part(b); ob = b.build(fn.__name__ + part.__name__, 0); print(fn.__name__, part.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
            if part is glass: ob = ob or bpy.context.scene.objects.get(fn.__name__ + 'glass') or [o for o in bpy.data.objects if o.name.startswith(fn.__name__ + 'glass')][0]; ob.data.materials.clear(); ob.data.materials.append(gm)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm = (0, 0, 1.4), (0, 13, 4.2); co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = 50
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 6; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
