# The city of dwarfhalls.py: the great hall itself. The street in the middle with the molten river's two arms beside it, pillars
# as thick as houses standing in them, three terraces of homes either side, the First Anvil under a shaft of daylight, and at
# the far end the Great Forge between the two founders.
MAT = new_toon(330, hexc('#3f4668'))
T = [(24.0, 0.0), (34.0, 8.0), (44.0, 16.0)]                       # a terrace: how far out its face stands, its street's height
NB, Z0 = 10, 14.0; END = 136.0; RIV, RIVW = 13.0, 1.55; PLZ = 74.0
KIND = {(1, 0): 'hall free house forge shop stair tavern free house forge', (-1, 0): 'tavern house free shop forge stair house hall free shop', (1, 1): 'free house house stair free shop house hall free house', (-1, 1): 'house free forge stair house house free tavern house free', (1, 2): 'house free house house free house free house house free', (-1, 2): 'free house house free house house free house house house'}
t0 = time.time()
# ---- the homes, each built once and set in many places
MESH = {}
def bay(kind, seed):
    k = (kind, seed)
    if k not in MESH: b = FB(); free(b, seed) if kind == 'free' else home(b, seed, kind); MESH[k] = put('%s%d' % k, b); MESH[k].location = (0, 0, -500)
    return MESH[k].data
SEEDS = {'house': 4, 'hall': 1, 'forge': 1, 'tavern': 2, 'shop': 2, 'free': 2}
for (s, t), names in KIND.items():
    X_, Y_ = T[t]
    for i, k in enumerate(names.split()):
        z = Z0 + BW * i; sd = 3 + (i * 3 + t + (s > 0)) % SEEDS[k if k != 'stair' else 'house']; inst('bay', bay(k if k != 'stair' else 'house', sd), (s * X_, Y_, z), 90 * s)
        if k in ('house', 'hall', 'shop', 'tavern'): lamp(s * (X_ - 2.9), Y_ + 2.9, z, 420 if t == 0 else 330, '#ffb468')
        elif k == 'forge': lamp(s * (X_ - 1.6), Y_ + 1.8, z, 900, '#ff7a2a', 0.5)
b = FB()
for s in (-1, 1):
    for t, (X_, Y_) in enumerate(T):
        b.push((s * X_, Y_, 0), yaw=90 * s); [rough(b, x0, x1, 0, 8, 90 + t, 1.2, 1.0, None, 0.4) for x0, x1 in (((-Z0 + 6, 32), (-150, -Z0 - BW * NB + 6)) if s > 0 else ((-32, Z0 - 6), (Z0 + BW * NB - 6, 150)))]; b.quad(V(-150, 0, 1.0), V(150, 0, 1.0), V(150, 8, 1.0), V(-150, 8, 1.0), RKD); b.pop()
put('behind', b)
# ---- floors, the river, the kerbs
b = FB(); AV = hexc('#7d7069')
for s in (-1, 1):
    x0, x1 = sorted((s * (RIV + RIVW), s * 24.6)); flags(b, x0, x1, -14, END + 7, 0, 1.7, hexc('#6f645f'), 3 + s, 0.035)
    for t in (1, 2): x0, x1 = sorted((s * (T[t - 1][0] - 0.2), s * (T[t][0] + 0.8))); flags(b, x0, x1, -22, END + 12, T[t][1], 1.5, hexc('#756a64'), 5 + s + t, 0.035)
    for q in (-1, 1): b.box((s * RIV + q * (RIVW + 0.3), 0.14, 60), (0.6, 0.46, 152), AshD); b.box((s * RIV + q * (RIVW + 0.3), 0.4, 60), (0.72, 0.1, 152), Ash); b.box((s * RIV + q * RIVW, -0.6, 60), (0.1, 1.2, 152), RKD)
flags(b, -RIV + RIVW + 0.6, RIV - RIVW - 0.6, -14, END + 7, 0, 2.0, AV, 9, 0.04); put('floor', b)
b = FB()
for s in (-1, 1): ground(b, lambda x, z: -0.62 + 0.05 * math.sin(z * 1.3 + x * 2), s * RIV - RIVW, s * RIV + RIVW, -14, END, 0.7, lambda i, j: MoltL if noise(i / 1.4, 0, j / 3.2, 3) > 0.52 else Molt if noise(i / 1.1, 0, j / 2.2, 4) > 0.36 else hexc('#a8371a'))
put('river', b)
for s in (-1, 1): [lamp(s * RIV, 0.5, z, 420, '#ff6a22', 1.2) for z in range(-6, 134, 14)]
# ---- the street's own middle: a carpet of inlaid bronze, lamps, bridges over the river, rails
b = FB()
for k in range(24):
    z = -10 + 6.1 * k
    if abs(z - PLZ) > 13: gem(b, (0, 0, 0), 0, 0, 0, Gold) if False else [b.beam((x0, 0.085, z0), (x1, 0.085, z1), 0.16, 0.03, BronzeL) for x0, z0, x1, z1 in ((-2, z, 0, z + 2.4), (0, z + 2.4, 2, z), (2, z, 0, z - 2.4), (0, z - 2.4, -2, z))]
for s in (-1, 1): b.box((s * 3.2, 0.08, 60), (0.22, 0.04, 148), BronzeL)
put('inlay', b); b = FB(); post(b); LP = put('post', b); LP.location.z = -500
for k in range(12):
    z = -4 + 12 * k
    for s in (-1, 1):
        if abs(z - PLZ) > 9: inst('post', LP.data, (s * 9.4, 0, z)); lamp(s * 9.4, 2.7, z, 260)
def bridge(b, w=3.4, l=5.6):
    """A hump of stone over the river's arm, across x."""
    n = 8; f = lambda x: 0.12 + 0.62 * (1 - (2 * x / l) ** 2)
    for i in range(n): x0, x1 = -l / 2 + l * i / n, -l / 2 + l * (i + 1) / n; q = [V(x0, f(x0), -w / 2), V(x1, f(x1), -w / 2), V(x1, f(x1), w / 2), V(x0, f(x0), w / 2)]; b.quad(*q, shade(Ash, 0.06 * (i % 2))); [b.quad(V(x0, f(x0), z), V(x1, f(x1), z), V(x1, f(x1) - 0.45, z), V(x0, f(x0) - 0.45, z), AshD) for z in (-w / 2, w / 2)]; [b.beam((x0, f(x0) + 0.8, z), (x1, f(x1) + 0.8, z), 0.3, 0.18, AshL) for z in (-w / 2, w / 2)]; [b.box(((x0 + x1) / 2, f((x0 + x1) / 2) + 0.36, z), (0.2, 0.8, 0.2), Ash) for z in (-w / 2, w / 2)]
    for x in (-l / 2, l / 2): [pier(b, x, 0, z, 0.8) for z in (-w / 2, w / 2)]
b = FB(); bridge(b); BR = put('bridge', b); BR.location.z = -500
for z in (8, 38, 62, 98): [inst('bridge', BR.data, (s * RIV, 0, z)) for s in (-1, 1)]
b = FB(); rails(b, (-19.0, 0.06, -12), (-19.0, 0.06, 128)); put('rails', b); b = FB(); cart(b, True, 3); CT = put('cart', b); CT.location.z = -500
for z in (12.0, 14.0, 16.0, 55.0, 100.0, 102.0): inst('cart', CT.data, (-19.0, 0.1, z))
# ---- balustrades along the terraces, stairs up to them, high bridges across
b = FB(); rail(b, -5.9, 5.9, 0, 0, 3); RL = put('rail', b); RL.location.z = -500; b = FB(); pier(b, 0, 0, 0, 1.0); brazier(b, 0, 1.0, 0, 0.7, 4); PB = put('pier', b); PB.location.z = -500
for s in (-1, 1):
    for t in (1, 2):
        for i in range(NB):
            z = Z0 + BW * i
            if not (t == 1 and z == 86) : inst('rail', RL.data, (s * (T[t - 1][0] - 0.35), T[t][1], z), 90 * s)
            inst('pier', PB.data, (s * (T[t - 1][0] - 0.35), T[t][1], z - 6)); lamp(s * (T[t - 1][0] - 0.6), T[t][1] + 2.4, z - 6, 60) if i % 2 == t % 2 else None
def stairs(b, rise, run, w, n=26):
    """A flight along x, up toward +x, its outer side a parapet of steps."""
    for i in range(n): x = -run / 2 + run * (i + 0.5) / n; h = rise * (i + 1) / n; frus(b, (x - run / n / 2, x + run / n / 2, -w / 2, w / 2, 0), (x - run / n / 2, x + run / n / 2, -w / 2, w / 2, h), shade(hexc('#857a74'), 0.05 * (i % 2)), i, course=1.0, block=2, top=AshL); b.box((x, h + 0.42, -w / 2 - 0.1), (run / n + 0.02, 0.85, 0.3), Ash) if i % 2 == 0 else b.box((x, h + 0.36, -w / 2 - 0.1), (run / n + 0.02, 0.72, 0.26), AshD)
b = FB(); stairs(b, 8.0, 11.0, 2.4); ST = put('stairs', b); ST.location.z = -500
for s in (-1, 1): inst('stairs', ST.data, (s * (T[0][0] - 1.9), 0, Z0 + BW * 5), 90 * s); inst('stairs', ST.data, (s * (T[1][0] - 1.9), 8, Z0 + BW * 3), 90 * s)
def span(b, y, l, w=4.2):
    """A bridge from terrace to terrace, on arches that spring from the pillars."""
    n = 40; g = lambda x: y - 0.9 - 0.0 - (2.6 * abs(math.sin(math.pi * (x / l + 0.5) * 3)) ** 0.0 * 0 + 3.2 * (1 - abs(math.cos(math.pi * 0.5 * ((abs(x) - 13) / 13 if abs(x) < 13 else (abs(x) - 13) / 11)))) * 0); u = lambda x: y - 0.8 - 3.4 * (max(0, 1 - abs(abs(x) - 13) / 11) ** 2)
    for i in range(n):
        x0, x1 = -l / 2 + l * i / n, -l / 2 + l * (i + 1) / n; b.quad(V(x0, y, -w / 2), V(x1, y, -w / 2), V(x1, y, w / 2), V(x0, y, w / 2), shade(AshD, 0.08 * (i % 2)))
        for z in (-w / 2, w / 2): b.quad(V(x0, y, z), V(x1, y, z), V(x1, u(x1), z), V(x0, u(x0), z), shade(Ash, 0.07 * (i % 2) - 0.05)); b.box(((x0 + x1) / 2, y - 0.1, z * 1.06), (x1 - x0 + 0.01, 0.26, 0.3), AshL)
        b.quad(V(x0, u(x0), -w / 2), V(x1, u(x1), -w / 2), V(x1, u(x1), w / 2), V(x0, u(x0), w / 2), RKD)
    for z in (-w / 2, w / 2): rail(b, -l / 2, l / 2, y, z, 5)
    for k in range(9): x = -l / 2 + l * (k + 0.5) / 9; flag(b, x, y - 0.15, -w / 2 - 0.12, 1.1, 2.4, (Red, Teal_, Plum)[k % 3], Gold, 'hammer' if k % 2 else RUNES[k], k) if abs(abs(x) - 13) > 2.4 else None
b = FB(); span(b, 8.0, 48.0); [b.turned((s * 13, -1, 0), [(2.6, 0), (2.6, 1.8), (2.1, 2.3), (1.9, 5.0), (2.5, 5.8), (2.5, 6.4)], Ash, 8, 3, twist=0) for s in (-1, 1)]; put('span', b, (0, 0, 86))
# ---- the pillars
def pillar(b, seed, H0=50):
    """As thick as a house and lived in: a plinth, bands of runes, lit windows, collars of bronze, a crown that opens into the vault."""
    b.turned((0, -1.0, 0), [(4.3, 0), (4.3, 1.9), (3.7, 2.4), (3.5, 3.6), (3.2, 4.0)], AshD, 8, seed, twist=0); R = lambda y: 3.0 - 0.45 * min(1, (y - 3) / 28); ap = math.cos(math.pi / 8)
    for k in range(8):
        a0, a1 = math.tau * k / 8, math.tau * (k + 1) / 8; P_ = lambda a, y: V(math.cos(a) * R(y), y, math.sin(a) * R(y)); wall(b, P_(a0, 3), P_(a1, 3), P_(a1, 33), P_(a0, 33), (Ash, hexc('#8f8178'))[k % 2], seed + k * 7, 1.0, 1.6, behind=V(0, 18, 0))
        am = (a0 + a1) / 2; yaw = math.degrees(math.atan2(-math.cos(am), -math.sin(am)))
        with b.push((0, 0, 0), yaw=yaw):
            z = lambda y: -R(y) * ap - 0.05; frieze(b, -1.05, 1.05, 5.2, z(5.2) + 0.05, seed + k, 0.95, True); frieze(b, -0.95, 0.95, 27.2, z(27) + 0.05, seed + k + 3, 0.95, True); gem(b, (0, 24.6, z(24.6) + 0.05), 0.55, 1.1, 0.35, BronzeL)
            for q, y in enumerate((8.4, 12.2, 16.0, 19.8)):
                if (k + q + seed) % 3: window(b, 0, y, z(y) + 0.06, 0.8, 1.5, seed, 0.16)
            if k % 2 == 0: flag(b, 0, 22.8, z(22) - 0.1, 1.5, 6.4, (Red, Teal_)[seed % 2], Gold, 'hammer', seed)
    for y in (4.2, 7.0, 26.4, 29.4): b.turned((0, y, 0), [(R(y) + 0.05, 0), (R(y) + 0.28, 0.1), (R(y) + 0.28, 0.42), (R(y) + 0.05, 0.52)], Bronze, 8, seed, twist=0)
    b.turned((0, 30, 0), [(2.6, 0), (3.1, 1.2), (3.1, 2.2), (4.4, 4.6), (4.4, 5.6), (6.6, 10), (6.8, 11.2), (10, 19), (13, 26)], RK, 8, seed, twist=0, row_color=lambda i: (Ash, AshL, AshD, Ash, AshL, RKL, RK, RKD, RKD)[i])
b = FB(); pillar(b, 4); PL = put('pillar', b); PL.location.z = -500
for z in (24, 50): [inst('pillar', PL.data, (s * RIV, 0, z), 0) for s in (-1, 1)]
# ---- the vault: rock, stalactites, crystals like stars
b = FB(); g = []; NZ, NA = 44, 30; ST_ = []
for j in range(NZ + 1):
    z = -20 + 176 * j / NZ; row = []
    for i in range(NA + 1): a = math.pi * i / NA; x = math.cos(a) * 46; y = 23 + 33 * math.sin(a) ** 0.75; d = 5.5 * (noise(x / 11, y / 9, z / 11, 5) - 0.45) + 2.4 * (noise(x / 4, y / 4, z / 4, 6) - 0.5); row.append(V(x - math.cos(a) * d, y - math.sin(a) * d, z + (hv(i, j) - 0.5) * 1.6))
    g.append(row)
for j in range(NZ):
    for i in range(NA): q = (g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]); c = mix(RKD, RK, noise(i / 3, j / 3, 1, 8)); b.tri(q[0], q[1], q[2], shade(c, (hv(i, j) - 0.5) * 0.14)); b.tri(q[0], q[2], q[3], shade(c, (hv(i + 60, j) - 0.5) * 0.14))
for k in range(150):
    i, j = 5 + int(hv(k, 1) * (NA - 10)), int(hv(k, 2) * NZ); p = g[j][i]; ln = 2 + 8 * hv(k, 3) ** 2.2; r_ = 0.35 + ln * 0.13; b.turned((p.x, p.y + 1.2, p.z), [(r_ * 1.5, 0), (r_ * 0.85, -ln * 0.25), (r_ * 0.5, -ln * 0.6), (0, -ln)], mix(RK, hexc('#8d8078'), 0.4), 7, k, wobble=0.12)
for s in (-1, 1):                                               # the walls over the highest homes
    for i in range(NB + 2): b.push((s * 45.2, 24, Z0 + BW * (i - 1)), yaw=90 * s); rough(b, -6, 6, 0, 9, 60 + i, 2.6, 1.7, None, 0.8); b.pop()
put('vault', b); b = FB()
for k in range(70):
    i, j = 3 + int(hv(k, 11) * (NA - 6)), int(hv(k, 12) * NZ); p = g[j][i]; b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Rotation(math.pi, 4, 'X')); crystal(b, (0, -0.5, 0), 1.2 + 2.2 * hv(k, 13), 0.28, k); b.stack.pop()
    if k % 5 == 0: lamp(p.x * 0.94, p.y - 2.5, p.z, 900, '#6fd8e8', 1.5)
put('stars', b)
# ---- the plaza: the First Anvil
b = FB(); 
for r_, y in ((9.2, 0.0), (7.6, 0.45), (6.0, 0.9)): b.turned((0, y, 0), [(r_, 0), (r_, 0.38), (r_ - 0.12, 0.47), (0, 0.47)], (AshD, Ash, AshL)[int(y / 0.45)], 8, 3, twist=0)
for k in range(8):
    a = math.tau * (k + 0.5) / 8; yaw = math.degrees(math.atan2(-math.cos(a), -math.sin(a)))
    with b.push((0, 0, 0), yaw=yaw): rune(b, (0, 0.72, -7.05), 0.0, RUNES[k], Lit) if False else frieze(b, -2.2, 2.2, 0.5, -7.02, k, 0.34, True)
    if k % 2: c = V(math.cos(a), 0, math.sin(a)) * 7.9; brazier(b, c.x, 0.46, c.z, 1.7, k)
plain(b, (-3.0, 3.0, -1.9, 1.9, 1.35), (-1.7, 1.7, -1.2, 1.2, 3.0), Iron); plain(b, (-1.7, 1.7, -1.2, 1.2, 3.0), (-1.5, 1.5, -1.1, 1.1, 3.9), light(Iron, 0.06)); plain(b, (-1.5, 1.5, -1.1, 1.1, 3.9), (-3.6, 3.2, -1.7, 1.7, 5.0), light(Iron, 0.05)); b.box((-0.2, 5.55, 0), (6.9, 1.15, 3.5), light(Iron, 0.16)); b.box((-0.2, 6.16, 0), (6.6, 0.08, 3.2), light(Iron, 0.3)); b.cyl((3.1, 5.5, 0), (7.2, 5.95, 0), 1.25, 0.12, light(Iron, 0.14), 12); b.box((-0.2, 4.95, 0), (7.0, 0.18, 3.6), Gold)
with b.push((0, 0, 0)): frieze(b, -3.3, 2.9, 5.25, -1.72, 2, 0.62, True); frieze(b, -1.2, 1.2, 3.1, -1.16, 6, 0.5, True); gem(b, (0, 2.0, -1.62), 0.6, 0.55, 0.3, BronzeL)
b.push((-1.3, 6.2, 0.2), axis=(0, 1, 0), deg=24); b.stack.append(b.xf @ Matrix.Rotation(math.radians(0), 4, 'X')); b.round_box((0, 1.0, 0), (1.9, 1.9, 3.2), 0.2, hexc('#8d939d')); b.round_box((0, 1.0, -1.4), (2.15, 2.15, 0.5), 0.12, BronzeL); b.round_box((0, 1.0, 1.4), (2.15, 2.15, 0.5), 0.12, BronzeL); b.cyl((0, 1.0, 0), (0, 8.4, 0.0), 0.3, 0.34, WoodL, 10); [b.cyl((0, y, 0), (0, y + 0.3, 0), 0.42, 0.42, Gold, 10) for y in (2.0, 4.6, 7.0)]; b.sphere((0, 8.6, 0), 0.62, Gold, 8, 12); b.stack.pop(); b.pop(); put('anvil', b, (0, 0, PLZ))
[lamp(math.cos(a) * 7.9, 3.4, PLZ + math.sin(a) * 7.9, 260) for a in (math.tau * (k + 0.5) / 8 for k in (1, 3, 5, 7))]
# the shaft of daylight on it, a well up to the snow
l = bpy.data.lights.new('Day', 'SPOT'); l.energy = 60000; l.color = (0.72, 0.86, 1.0); l.spot_size = math.radians(24); l.spot_blend = 0.5; l.shadow_soft_size = 1.5; o = bpy.data.objects.new('Day', l); o.location = (0, -PLZ, 50); sc.collection.objects.link(o)
m = bpy.data.materials.new('Beam'); m.use_nodes = True; nt = m.node_tree; out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); em = nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value = (0.62, 0.82, 1, 1); em.inputs[1].default_value = 1.0; mx = nt.nodes.new('ShaderNodeMixShader'); lw = nt.nodes.new('ShaderNodeLayerWeight'); lw.inputs[0].default_value = 0.35; mp = nt.nodes.new('ShaderNodeMath'); mp.operation = 'MULTIPLY_ADD'; mp.inputs[1].default_value = -0.13; mp.inputs[2].default_value = 0.1; nt.links.new(lw.outputs['Facing'], mp.inputs[0]); nt.links.new(mp.outputs[0], mx.inputs[0]); nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(em.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs['Surface'])
b = FB(); b.lathe((0, 0, 0), [(6.6, 0.9), (3.0, 53)], (1, 1, 1), 40); o = b.build('Beam', 0, PLZ); o.data.materials.clear(); o.data.materials.append(m); o.visible_shadow = False
# ---- the Great Forge and the founders at the far end
b = FB(); hold = lambda x, y: abs(x) < 11.5 and y < 25
rough(b, -46, 46, 0, 52, 77, 3.0, 2.2, hold, 0.6); HO['arch_wall'](b, 9.0, 13.0, 12.6, 26.5, -0.4, Ash); [HO['arch_strip'](b, r0, z0, r1, z1, 13.0, lambda k, c=c: shade(c, (hv(k, 3) - 0.5) * 0.14)) for r0, z0, r1, z1, c in ((9.0, -1.4, 10.6, -1.4, AshL), (9.0, -1.4, 9.0, 6, AshD), (10.6, -1.4, 10.6, -0.4, Ash), (8.4, -0.6, 9.0, -0.6, BronzeL), (8.4, -0.6, 8.4, 6, Bronze))]
b.box((0, 27, -1.3), (27, 1.5, 3.0), Ash); b.box((0, 28, -1.6), (28.5, 0.6, 3.8), AshL); corbels(b, -12.4, 12.4, 26.3, -0.4, 5, 0.8, 1.2, 1.6, AshL); frieze(b, -9.5, 9.5, 23.9, -0.55, 4, 1.7, True); b.quad(V(-10, 0, 6), V(10, 0, 6), V(10, 24, 6), V(-10, 24, 6), hexc('#5a2a1a'))
for s in (-1, 1): pilaster(b, s * 12.2, 0, -0.3, 2.4, 26.6, 5 + s, True)
# the crucible hung on chains, the metal that falls out of it into the basin the river comes from
b.turned((0, 13.6, 2.4), [(1.6, 0), (3.0, 0.8), (3.7, 3.6), (4.0, 3.8), (4.0, 4.6), (3.6, 4.6), (3.3, 3.9), (0, 3.9)], Bronze, 12, 4, twist=0); b.turned((0, 17.55, 2.4), [(3.4, 0), (0, 0.05)], MoltL, 12, 4); frieze(b, -1.6, 1.6, 15.3, -1.05, 6, 1.0, True); [b.beam((s * 3.8, 17.6, 2.4), (s * 6.5, 23, 2.4), 0.35, 0.35, Iron) for s in (-1, 1)]
b.quad(V(-1.0, 17.9, -1.6), V(1.0, 17.9, -1.6), V(0.8, 17.3, 0.4), V(-0.8, 17.3, 0.4), MoltL)
for k in range(9): u0, u1 = k / 9, (k + 1) / 9; f = lambda u: V((u - 0.5) * 2.3, 0, -0.35 * math.sin(math.pi * u)); [b.quad(f(u0) + V(0, y1, -1.7 - 0.6 * (1 - ((y1 - 1) / 17) ** 2)), f(u1) + V(0, y1, -1.7 - 0.6 * (1 - ((y1 - 1) / 17) ** 2)), f(u1) * (1 + 0.0) + V(0, y0, -1.7 - 0.6 * (1 - ((y0 - 1) / 17) ** 2)), f(u0) + V(0, y0, -1.7 - 0.6 * (1 - ((y0 - 1) / 17) ** 2)), MoltL if (k + q) % 3 else Molt) for q, (y0, y1) in enumerate(((1, 5), (5, 9), (9, 13), (13, 17.9)))]
b.turned((0, 0, -3.0), [(7.4, 0), (7.4, 1.3), (7.0, 1.6), (6.4, 1.6), (6.3, 1.0), (0, 1.02)], Ash, 10, 6, twist=0, row_color=lambda i: (AshD, Ash, AshL, AshL, Molt, MoltL)[i]); put('forge', b, (0, 0, END))
for y, e in ((3, 2600), (9, 2200), (16, 2600)): lamp(0, y, END - 4.5, e, '#ff7a2a', 1.5)
lamp(0, 8, END + 3, 3000, '#ff7a2a', 2)
FZ = 113.0
def founder(name, look, arms, x):
    fb = FO['FB'](); dwarf(fb, dict(LOOKS[look], stone=True), arms=arms); lum = lambda c: 0.3 * c[0] + 0.55 * c[1] + 0.15 * c[2]; fb.c = [mix(shade(mix(hexc('#5e534f'), hexc('#b9a998'), min(1, lum(c) * 1.15)), 0.0), Gold, 0.55 if (c[0] > 0.85 and 0.55 < c[1] < 0.85 and c[2] < 0.5) else 0) for c in fb.c]; o = put(name, fb, (x, 4.2, FZ), 0, True); o.scale = (19,) * 3
    b = FB(); frus(b, (x - 7.2, x + 7.2, FZ - 6.4, FZ + 5.4, -1), (x - 6.4, x + 6.4, FZ - 5.6, FZ + 5, 3.7), Ash, 8, course=0.9, block=1.8); b.box((x, 3.95, FZ), (13.4, 0.55, 11.8), AshL); b.push((0, 0, FZ - 6.1)); frieze(b, x - 5.4, x + 5.4, 1.4, 0, 7, 1.2, True); b.pop()
    b.push((x, 0, FZ)); b.turned((0, 29.6 if x > 0 else 29.6, 0), [(3.4, 0), (4.6, 0.6), (4.6, 1.8), (3.8, 2.6), (5.6, 5.2), (5.6, 6.4), (8.5, 12), (13, 24)], Ash, 8, 5, twist=0, row_color=lambda i: (Bronze, Bronze, BronzeL, AshD, Ash, AshL, RK, RKD)[i]); b.pop(); put('plinth', b)
founder('He', 'smith', ((-4, 30, 16, None), (24, 62, 14, lambda b, s: FO['hammer'](b, s, 0.5))), 15.0); founder('She', 'warden', ((24, 62, 14, FO['tankard']) if False else (24, 66, 14, lambda b, s: FO['pick'](b, s)), (-4, 30, 16, None)), -15.0)
for s in (-1, 1): lamp(s * 8, 7, FZ - 14, 3600, '#ffb060', 1.5); lamp(s * 19, 24, FZ - 15, 4200, '#ffd2a0', 2); lamp(s * 4, 20, FZ - 10, 2200, '#ff8a3a', 2)
# ---- chandeliers over the street
b = FB(); chandelier(b, 0, 0, 0, 3.4, 34, 2, 10); CH = put('chandelier', b); CH.location.z = -500
for z, y in ((14, 25), (50, 22), (96, 24)): inst('chandelier', CH.data, (0, y, z)); lamp(0, y - 1.5, z, 3800, '#ffb765', 1.5)
# ---- life in the street
GR = {}
def group(name, f): b = FB(); f(b); GR[name] = put(name, b); GR[name].location.z = -500
def heap(b):
    for x, z in ((-0.5, 0), (0.42, 0.15)): b.push((x, 0, z)); barrel(b); b.pop()
    crate(b, V(1.35, 0, 0.1), 0.8, 0.7, 0.55, WoodL)
group('heap', heap); group('stall', PR['stall']); group('pot', lambda b: pot(b, 0, 0, 0, 4, 1.25)); group('bench', lambda b: bench(b, 2.0))
for n, x, z, yaw in (('stall', 8.2, 63, 60), ('stall', -8.2, 64, -60), ('stall', 8.0, 85, 120), ('stall', -8.2, 84, -120), ('stall', 19.5, 47, 90), ('stall', -16.6, 38 + 9, -90), ('heap', 21.6, 9, 90), ('heap', -21.5, 20, -90), ('heap', 21.4, 57, 90), ('heap', -21.6, 57, -90), ('pot', 5.6, 2, 0), ('pot', -5.6, 2, 0), ('pot', 5.6, 20, 0), ('pot', -5.6, 20, 0), ('pot', 5.6, 44, 0), ('pot', -5.6, 44, 0), ('bench', 7.2, 14, 90), ('bench', -7.2, 14, -90), ('bench', 7.2, 32, 90), ('heap', 8.6, 27, 90)): inst(n, GR[n].data, (x, 0, z), yaw)
WALK = [('smith', AW), ('brewer', AW), ('miner', AW), ('elder', A0), ('warden', AW), ('baker', AW), ('brewer', AM), ('miner', AP), ('smith', AH), ('baker', A0)]
SPOT = [(-1.6, 0, 7, 0), (1.5, 0, 13, 185), (3.4, 0, 9.5, 150), (-7.0, 0, 7.6, 35), (-8.6, 0, 8.6, -60), (0.6, 0, 25, 10), (5.4, 0, 30, 200), (-6.2, 0, 34, 120), (17.4, 0, 8, 100), (20.6, 0, 15, 70), (17.6, 0, 27, 180), (19.5, 0, 36, 0), (-16.8, 0, 9, -60), (-21.0, 0, 13.6, 200), (-17, 0, 26, 190), (-20.6, 0, 33, -90), (6.0, 0, 60, 200), (-6, 0, 61, 160), (2.4, 0, 57, 180), (-3, 0, 52, 170), (18, 0, 62, 40), (-17, 0, 70, 0), (30, 8, 16, 100), (27, 8, 28, 180), (30.6, 8, 60.6, -60), (31.2, 8, 62.8, -125), (28.5, 8, 76, 0), (30, 8, 88, 160), (-28, 8, 20, -100), (-30, 8, 36, 180), (-27, 8, 58, 0), (39, 16, 24, 90), (-39, 16, 30, -90), (-38, 16, 50, 180), (8, 8, 85.4, 90), (-9, 8, 86.5, -90), (1, 8, 85.8, 90), (-8.2, 0, 24, 160), (7.0, 0, 21, -30), (-2.2, 0, 47, 0), (3, 0, 92, 180), (-4, 0, 96, 0), (4, 0, 41, 30), (1.2, 0, 34.5, 190), (-1.6, 0, 40.5, 200), (22, 0, 21.5, 90), (-22, 0, 45.5, -90)]
for k, (x, y, z, yaw) in enumerate(SPOT): n, kw = WALK[(k * 7) % 10]; folk(n, (x, y + 0.06, z), yaw, n + str((k * 7) % 10), **kw)
world('#4a5a88', 0.62); area((0, 44, 30), (0, 0, 40), '#c8d4ff', 15000, 40); area((0, 44, 90), (0, 0, 96), '#c8d4ff', 15000, 40); area((0, 20, -16), (0, 8, 40), '#ffd8b0', 9000, 16)
shoot({'city': ((0, 13.0, 60), (0.0, 17.5, -17), 22), 'street': ((-20.5, 4.4, 30), (-5.2, 1.9, 2.0), 24), 'terrace': ((31.4, 10.6, 66), (25.8, 11.2, 52.6), 20), 'plaza': ((0, 7.5, 90), (-7.5, 2.2, 50), 20), 'founders': ((0, 15, END), (3, 9, 88), 28)}, 0.18)
