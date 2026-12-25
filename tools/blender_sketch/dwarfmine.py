# The mine under Emberhold: the yard in the city's left corner with the lift head and the toolsmith's forge, the stall of the dealer
# in goods from above in the right one, the rock down there (blocks of 1.5 m, taken out one by one), the gems in it, the pickaxe.
# Scripts/Dwarves/MineMeshes*.cs mirrors it. Everything looks along -z, in game metres; the kit is dwarfhalls.py's.
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/dwarfmine.py -- OUT.png VIEW SAMPLES W H
#   VIEW: yard, lift, smith (the yard) | stall | dig, deep (the mine) | ride (the cart one rides home in, on the rails that lay themselves) | gems, pick. Several of one scene, comma separated.
import sys, os
exec(open(os.path.dirname(os.path.abspath(__file__)) + '/dwarfhalls.py').read().rsplit("exec(open(S + 'dwarfhalls_scenes.py')", 1)[0])
Steel, SteelL = hexc('#9aa3ad'), hexc('#cfd6dc')

# ------------------------------------------------------------------ the gems: each with a habit of its own (colour, light side, dark side)
GEMS = {'rose': ('#f0a3b4', '#ffd3da', '#c96f86'), 'amethyst': ('#9a5fd0', '#d3a8f2', '#5f3396'), 'garnet': ('#a3203a', '#e0586a', '#5e0f24'), 'topaz': ('#f0a02c', '#ffdc85', '#b5661a'),
        'emerald': ('#23a566', '#83e6ae', '#0f6844'), 'sapphire': ('#2f62d6', '#8fb6ff', '#1b3690'), 'ruby': ('#e0263c', '#ff8a86', '#8f0f2a'), 'diamond': ('#cfeffc', '#ffffff', '#86bcd8'), 'opal': ('#ff8a3a', '#ffd76a', '#35c2b0')}
def gc(g): return tuple(hexc(c) for c in GEMS[g])
def lit(c): GLOW[c] = 0.3; return c
def prism(b, o, d, r, ln, n, g, seed, head=0.3, tip=0.0, foot=1.0, squash=1.0, spin=0.0):
    """A crystal out of o along d: n sides, its head (a share of its length) drawn in to tip (of its radius); every side a tone of its own."""
    c, cl, cd = gc(g); o, d = Vector(o), Vector(d).normalized(); u = d.orthogonal().normalized(); v = d.cross(u); R = lambda t, q: [o + d * ln * t + (u * math.cos(spin + math.tau * i / n) + v * math.sin(spin + math.tau * i / n) * squash) * r * q for i in range(n)]
    A, B_, T = R(0, foot), R(1 - head, 1.0), R(1, tip); tone = lambda i, s=0.0: lit(mix(mix(cd, c, 0.35 + 0.65 * hv(seed, i)), cl, 0.75 * hv(seed + 3, i) ** 2 + s))
    for i in range(n):
        j = (i + 1) % n; b.quad(A[i], A[j], B_[j], B_[i], tone(i)); b.quad(B_[i], B_[j], T[j], T[i], tone(i + 9, 0.25)) if tip > 0 else b.tri(B_[i], B_[j], T[0], tone(i + 9, 0.25))
    if tip > 0:
        for i in range(1, n - 1): b.tri(T[0], T[i], T[i + 1], mix(c, cl, 0.6))
def double(b, o, d, r, ln, n, g, seed, waist=0.0):
    """Two pyramids foot to foot (waist: how much of a girdle between them)."""
    d = Vector(d).normalized(); o = Vector(o); m = o + d * ln / 2; prism(b, m, d, r, ln / 2, n, g, seed, head=1 - waist); prism(b, m, -d, r, ln / 2, n, g, seed + 5, head=1 - waist)
def ball(b, o, r, g, seed):
    """A garnet: a ball of twelve lozenges."""
    c, cl, cd = gc(g); o = Vector(o); C = [Vector((x, y, z)) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]; A = [Vector(a) * 2 for a in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]; k = 0
    for i in range(6):
        for j in range(i + 1, 6):
            if A[i].dot(A[j]) != 0: continue
            q = [p for p in C if p.dot(A[i]) > 0 and p.dot(A[j]) > 0]; t = lit(mix(mix(cd, c, 0.4 + 0.6 * hv(seed, k)), cl, 0.6 * hv(seed + 1, k) ** 2)); P_ = [o + p * r * 0.52 for p in (A[i], q[0], A[j], q[1])]; b.tri(P_[0], P_[1], P_[2], t); b.tri(P_[0], P_[2], P_[3], light(t, 0.08)); k += 1
def cluster(b, g, at, n, s, seed):
    """What of a gem stands out of a face of the rock: at, the way it looks, its size."""
    at, n = Vector(at), Vector(n).normalized(); u = n.orthogonal().normalized(); v = n.cross(u); m = {'rose': 5, 'amethyst': 9, 'garnet': 6, 'topaz': 5, 'emerald': 5, 'sapphire': 5, 'ruby': 6, 'diamond': 4, 'opal': 7}[g]
    for k in range(m):
        a = math.tau * (k + 0.7 * hv(seed, k)) / m * (1.618 if m > 6 else 1); q = 0.0 if k == 0 else (0.45 + 0.55 * hv(seed + 1, k)); p = at + (u * math.cos(a) + v * math.sin(a)) * 0.42 * s * q; lean = (n + (u * math.cos(a) + v * math.sin(a)) * q * 0.75).normalized(); k_ = s * (1.0 if k == 0 else 0.5 + 0.4 * hv(seed + 2, k)); p = p - n * 0.06; sd = seed * 7 + k
        if g == 'rose': prism(b, p, lean, 0.17 * k_, 0.34 * k_, 6, g, sd, head=0.45, tip=0.35, foot=1.1)
        elif g == 'amethyst': prism(b, p, lean, 0.085 * k_, 0.42 * k_, 6, g, sd, head=0.35)
        elif g == 'garnet': ball(b, p + n * 0.09 * k_, 0.17 * k_, g, sd)
        elif g == 'topaz': prism(b, p, lean, 0.095 * k_, 0.5 * k_, 4, g, sd, head=0.22, tip=0.3, squash=0.75)
        elif g == 'emerald': prism(b, p, lean, 0.12 * k_, 0.46 * k_, 6, g, sd, head=0.06, tip=0.86)
        elif g == 'sapphire': double(b, p - lean * 0.1 * k_, lean, 0.12 * k_, 0.56 * k_, 6, g, sd)
        elif g == 'ruby': prism(b, p, lean, 0.17 * k_, 0.24 * k_, 6, g, sd, head=0.3, tip=0.72)
        elif g == 'diamond': double(b, p + n * 0.05, (lean + u * 0.3 * (hv(sd) - 0.5)), 0.15 * k_, 0.34 * k_, 4, g, sd)
        else: b.lump(tuple(p + n * 0.02), (0.13 * k_, 0.1 * k_, 0.13 * k_), (OPD, FIRE_, TEAL_, FIRE_, OPD, GOLD_, FIRE_)[k], sd, 1, 0.25)
OPD, FIRE_, TEAL_, GOLD_ = hexc('#5b4148'), hexc('#ff8a3a'), hexc('#35c2b0'), hexc('#ffd76a'); GLOW.update({hexc(c): 0.35 for t in GEMS.values() for c in t}); GLOW.update({FIRE_: 2.2, GOLD_: 2.6, TEAL_: 1.6})
def loose(b, g, seed=1):
    """The gem as it lies in one's hand (the bag's picture): about a foot high, on y = 0."""
    if g == 'rose': [prism(b, (x, 0, z), d, r, h, 6, g, seed + k, head=0.42, tip=0.35, foot=0.92) for k, (x, z, d, r, h) in enumerate(((0, 0, (0.05, 1, 0), 0.115, 0.3), (-0.12, 0.02, (-0.45, 1, 0.1), 0.085, 0.22), (0.12, 0.0, (0.5, 1, -0.05), 0.08, 0.2), (0.03, -0.1, (0.1, 1, -0.6), 0.07, 0.16)))]
    elif g == 'amethyst':
        for k in range(16):                                  # (half a geode: a bowl of grey rind, crystals in it)
            a0, a1 = math.tau * k / 16, math.tau * (k + 1) / 16; P_ = lambda a, r, y: V(math.cos(a) * r * (1 + 0.06 * math.sin(a * 3)), y + 0.02 * math.sin(a * 5), math.sin(a) * r * 0.86)
            b.quad(P_(a0, 0.07, 0), P_(a1, 0.07, 0), P_(a1, 0.2, 0.14), P_(a0, 0.2, 0.14), shade(hexc('#8d8590'), (hv(k) - 0.5) * 0.2)); b.quad(P_(a0, 0.2, 0.14), P_(a1, 0.2, 0.14), P_(a1, 0.16, 0.16), P_(a0, 0.16, 0.16), hexc('#e9e1ee')); b.quad(P_(a0, 0.16, 0.16), P_(a1, 0.16, 0.16), P_(a1, 0.05, 0.08), P_(a0, 0.05, 0.08), hexc('#6d3fa4'))
        for k in range(17): a = k * 2.4; r = 0.032 * math.sqrt(k); prism(b, (math.cos(a) * r, 0.08 + 0.35 * r, math.sin(a) * r * 0.86), (-math.cos(a) * r * 1.5, 1, -math.sin(a) * r * 1.5), 0.034, 0.15 - 0.25 * r + 0.05 * hv(k), 6, g, k, head=0.45)
    elif g == 'garnet': ball(b, (0, 0.15, 0), 0.155, g, 4); ball(b, (0.19, 0.075, -0.05), 0.08, g, 7)
    elif g == 'topaz': prism(b, (0, 0, 0), (0.06, 1, 0), 0.11, 0.38, 8, g, 3, head=0.3, tip=0.32, foot=0.9, squash=0.8); prism(b, (0.11, 0, -0.04), (0.45, 1, -0.2), 0.06, 0.2, 8, g, 9, head=0.3, tip=0.3)
    elif g == 'emerald':
        prism(b, (0, 0.04, 0), (0.08, 1, 0.02), 0.095, 0.32, 6, g, 5, head=0.06, tip=0.85); prism(b, (-0.11, 0.03, 0.0), (-0.35, 1, 0.1), 0.06, 0.2, 6, g, 6, head=0.08, tip=0.85); prism(b, (0.09, 0.02, -0.08), (0.4, 1, -0.4), 0.05, 0.15, 6, g, 8, head=0.08, tip=0.85); [b.lump((math.cos(k * 1.3) * 0.11, 0.035, math.sin(k * 1.3) * 0.1), (0.09, 0.05, 0.08), shade(hexc('#cfc8c2'), (hv(k) - 0.6) * 0.3), k, 1, 0.25, box=0.3) for k in range(5)]
    elif g == 'sapphire': double(b, (0, 0, 0), (0.1, 1, 0.05), 0.13, 0.4, 6, g, 2, waist=0.08)
    elif g == 'ruby': prism(b, (0, 0, 0), (0.0, 1, 0.0), 0.15, 0.2, 6, g, 2, head=0.42, tip=0.62, foot=0.72);
    elif g == 'diamond': double(b, (0, 0, 0), (0.0, 1, 0), 0.165, 0.34, 4, g, 3, waist=0.05) if False else (prism(b, (0, 0.17, 0), (0, 1, 0), 0.17, 0.11, 8, g, 3, head=1.0, tip=0.55), prism(b, (0, 0.17, 0), (0, -1, 0), 0.17, 0.17, 8, g, 4, head=1.0))
    else:
        b.lump((0, 0.13, 0), (0.17, 0.13, 0.14), OPD, 5, 2, 0.16)
        for k in range(13): d = Vector((math.cos(k * 2.4) * 0.9, 0.15 + 0.75 * hv(k, 2), math.sin(k * 2.4) * 0.9)).normalized(); b.lump((d.x * 0.135, 0.13 + d.y * 0.1, d.z * 0.11), (0.055, 0.045, 0.05), (FIRE_, GOLD_, TEAL_)[k % 3], k, 1, 0.2)

# ------------------------------------------------------------------ the pickaxe
def pickaxe(b, s=1.0):
    """Along y, its head at the top, the points along x: an ash handle with a grip of leather, a head of steel with a rune and a bronze collar."""
    b.cyl((0, 0, 0), (0, 0.84 * s, 0), 0.026 * s, 0.021 * s, Wood, 9); b.lathe((0, 0, 0), [(0, -0.02 * s), (0.038 * s, -0.015 * s), (0.04 * s, 0.02 * s), (0.028 * s, 0.04 * s)], Bronze, 9)
    for k in range(6): y = (0.07 + 0.035 * k) * s; b.lathe((0, y, 0), [(0.026 * s, 0), (0.033 * s, 0.006 * s), (0.033 * s, 0.024 * s), (0.026 * s, 0.03 * s)], LEA_, 9)
    P_ = [(-0.4, 0.66), (-0.3, 0.76), (-0.16, 0.82), (-0.05, 0.84), (0.05, 0.84), (0.16, 0.82), (0.3, 0.76), (0.4, 0.66)]; H_ = [0.004, 0.028, 0.042, 0.052, 0.052, 0.042, 0.028, 0.004]; W_2 = [0.004, 0.022, 0.032, 0.042, 0.042, 0.032, 0.022, 0.004]
    R_ = [[V(p[0] * s, (p[1] + y * h) * s, z * w * s) for y, z in ((1, 0), (0.25, 1), (-1, 0.6), (-1, -0.6), (0.25, -1))] for p, h, w in zip(P_, H_, W_2)]
    for i in range(7):
        for j in range(5): q = (j + 1) % 5; b.quad(R_[i][j], R_[i + 1][j], R_[i + 1][q], R_[i][q], SteelL if i in (0, 6) else (SteelL, Steel, dark(Steel, 0.2), dark(Steel, 0.1), light(Steel, 0.12))[j])
    b.box((0, 0.835 * s, 0), (0.1 * s, 0.13 * s, 0.1 * s), Bronze); b.box((0, 0.915 * s, 0), (0.07 * s, 0.03 * s, 0.07 * s), Gold); rune(b, (0, 0.835 * s, -0.052 * s), 0.036 * s, RUNES[3], Lit, 0.3)

# ------------------------------------------------------------------ the lift: its head in the yard, the cage
SH = 1.7                                             # half the shaft
def wheel(b, c, r, seed=0):
    """A winding wheel standing across x: a grooved rim, six spokes, a hub."""
    b.stack.append(b.xf @ Matrix.Translation(Vector(c)) @ Matrix.Rotation(math.pi / 2, 4, 'X')); b.lathe((0, 0, 0), [(r * 0.88, -0.11), (r, -0.13), (r * 1.0, -0.06), (r * 0.94, 0), (r * 1.0, 0.06), (r, 0.13), (r * 0.88, 0.11), (r * 0.88, -0.11)], Bronze, 24)
    for k in range(6): a = math.tau * k / 6; b.beam((math.cos(a) * 0.12, 0, math.sin(a) * 0.12), (math.cos(a) * r * 0.9, 0, math.sin(a) * r * 0.9), 0.1, 0.1, BronzeD)
    b.lathe((0, 0, 0), [(0, -0.2), (0.14, -0.2), (0.2, -0.12), (0.2, 0.12), (0.14, 0.2), (0, 0.2)], Gold, 10); b.stack.pop()
def lattice(b, x0, x1, y0, y1, z, step=0.42, col=Bronze):
    """Bars crossing in lozenges between a frame of bronze."""
    w, h = x1 - x0, y1 - y0; n = max(1, round(w / step / 1.2)); m = max(1, round(h / step / 1.2))
    for i in range(n):
        for j in range(m): a, c, d, e = x0 + w * i / n, x0 + w * (i + 1) / n, y0 + h * j / m, y0 + h * (j + 1) / m; b.beam((a, d, z), (c, e, z), 0.035, 0.03, col); b.beam((a, e, z + 0.02), (c, d, z + 0.02), 0.035, 0.03, dark(col, 0.12))
    for y in (y0, y1): b.beam((x0, y, z), (x1, y, z), 0.09, 0.07, BronzeD)
def lifthead(b):
    """Four piers round the shaft, a gate of stone in front with the pick and the rune of the deep, over it a frame of timber and iron with
    two wheels, the chains down to the cage."""
    o = SH + 0.42
    for x in (-1, 1): b.box((x * (SH + 0.2), 0.09, 0), (0.4, 0.22, 2 * SH + 0.8), AshL)
    b.box((0, 0.09, SH + 0.2), (2 * SH, 0.22, 0.4), AshL); b.box((0, 0.045, -SH - 0.25), (2 * SH, 0.11, 0.5), BronzeD)
    for x in (-1, 1):
        for z in (-1, 1):
            frus(b, (x * o - 0.5, x * o + 0.5, z * o - 0.5, z * o + 0.5, 0), (x * o - 0.44, x * o + 0.44, z * o - 0.44, z * o + 0.44, 0.7), AshD, 5 + x + z, course=0.35, block=0.6, top=AshL); frus(b, (x * o - 0.36, x * o + 0.36, z * o - 0.36, z * o + 0.36, 0.7), (x * o - 0.3, x * o + 0.3, z * o - 0.3, z * o + 0.3, 3.7), Ash, 9 + x * 3 + z, course=0.5, block=0.6)
            b.box((x * o, 1.55, z * o), (0.78, 0.16, 0.78), Bronze); b.box((x * o, 3.8, z * o), (0.86, 0.24, 0.86), AshL); gem(b, (x * o, 2.7, -o - 0.36 if z < 0 else z * o - 0.34), 0.13, 0.24, 0.06, BronzeL)
    # the lintels, the gate's cut corners
    for z in (-1, 1): b.box((0, 4.12, z * o), (2 * o + 1.0, 0.42, 0.72), Ash); b.box((0, 4.38, z * o), (2 * o + 1.24, 0.14, 0.9), AshL)
    for x in (-1, 1): b.box((x * o, 4.12, 0), (0.72, 0.42, 2 * o - 0.7), Ash); b.box((x * o, 4.38, 0), (0.9, 0.14, 2 * o - 0.8), AshL); b.beam((x * (o - 0.3), 3.1, -o), (x * (o - 1.0), 3.95, -o), 0.34, 0.5, Ash)
    frieze(b, -1.35, 1.35, 4.12, -o - 0.37, 3, 0.36, True)
    for x in (-1, 1): bracket(b, x * o, 2.05, -o - 0.32, 1.35)
    # the sides and the back are barred
    lattice(b, -SH + 0.1, SH - 0.1, 0.25, 3.8, o - 0.1)
    for x in (-1, 1): b.push((x * (o - 0.1), 0, 0), yaw=90); lattice(b, -SH + 0.1, SH - 0.1, 0.25, 3.8, 0); b.pop()
    # the frame over it
    top = 7.5
    for x in (-1, 1):
        for z in (-1, 1): b.beam((x * o, 4.4, z * o), (x * 0.85, top, z * 0.62), 0.3, 0.3, Wood); b.box((x * (o - 0.02), 4.62, z * (o - 0.03)), (0.46, 0.4, 0.46), Iron); b.box((x * 0.86, top, z * 0.62), (0.42, 0.3, 0.42), Iron)
        b.beam((x * 1.5, 5.85, -1.3), (x * 1.5, 5.85, 1.3), 0.2, 0.22, WoodL); b.beam((x * (o - 0.1), 4.7, -o + 0.1), (x * 1.42, 5.8, 1.25), 0.13, 0.13, WoodD); b.beam((x * 0.85, top + 0.1, -0.85), (x * 0.85, top + 0.1, 0.85), 0.28, 0.28, WoodL)
    for z in (-1, 1): b.beam((-1.55, 5.85, z * 1.3), (1.55, 5.85, z * 1.3), 0.2, 0.22, WoodL); b.beam((-1.05, top + 0.12, z * 0.62), (1.05, top + 0.12, z * 0.62), 0.28, 0.3, WoodL)
    b.cyl((-1.05, top + 0.5, 0), (1.05, top + 0.5, 0), 0.09, 0.09, Iron, 8); [b.box((x * 0.86, top + 0.42, 0), (0.24, 0.4, 0.36), BronzeD) for x in (-1, 1)]
    b.stack.append(b.xf @ Matrix.Rotation(math.pi / 2, 4, 'Y')); wheel(b, (0, top + 0.5, -0.4), 0.98); wheel(b, (0, top + 0.5, 0.4), 0.98); b.stack.pop()
    # the winch beside it: a drum, a great toothed wheel, the crank
    b.push((o + 1.55, 0, 0.5)); [frus(b, (-0.2 + 0, 0.2, z - 0.24, z + 0.24, 0), (-0.14, 0.14, z - 0.16, z + 0.16, 1.05), Ash, 3, course=0.35, block=0.5, top=AshL) for z in (-0.95, 0.95)]; b.cyl((0, 1.1, -1.2), (0, 1.1, 1.2), 0.07, 0.07, Iron, 8); b.cyl((0, 1.1, -0.62), (0, 1.1, 0.5), 0.36, 0.36, Wood, 12)
    for k in range(8): z = -0.52 + 0.13 * k; b.lathe_z((0, 1.1, z), 0.36, 0.06, Iron) if hasattr(b, 'lathe_z') else b.cyl((0, 1.1, z - 0.045), (0, 1.1, z + 0.045), 0.41, 0.41, dark(Iron, 0.05 * (k % 2)), 12)
    b.cyl((0, 1.1, 0.58), (0, 1.1, 0.72), 0.72, 0.72, Bronze, 16); [b.box((math.cos(math.tau * k / 16) * 0.77, 1.1 + math.sin(math.tau * k / 16) * 0.77, 0.65), (0.14, 0.14, 0.13), BronzeD) for k in range(16)]; b.beam((-0.2, 1.42, -0.1), (-2.05, 7.6, 0.0 - 0.1), 0.05, 0.05, Iron); b.pop()
def cage(b, y=0.0):
    """What goes down: a floor of oak in an iron frame, bronze sides breast high, a roof with a lantern under it, the lever."""
    s = SH - 0.14
    b.push((0, y, 0))
    for i in range(8): x = -s + 2 * s * (i + 0.5) / 8; b.box((x, -0.03, 0), (2 * s / 8 - 0.02, 0.1, 2 * s), shade(Wood, (hv(i, 8) - 0.5) * 0.25))
    for x in (-1, 1): b.box((x * s, -0.03, 0), (0.12, 0.2, 2 * s + 0.12), Iron); b.box((0, -0.03, x * s), (2 * s + 0.12, 0.2, 0.12), Iron)
    for x in (-1, 1):
        for z in (-1, 1): b.beam((x * s, 0, z * s), (x * s, 2.65, z * s), 0.12, 0.12, BronzeD); b.sphere((x * s, 0.95, z * s), 0.1, Gold, 5, 8)
        b.push((x * s, 0, 0), yaw=90); lattice(b, -s, s, 0.12, 0.95, 0, 0.4); b.pop(); b.beam((x * s, 2.65, -s), (x * s, 2.65, s), 0.14, 0.14, Bronze); b.beam((x * s, 2.65, 0), (0, 3.25, 0), 0.09, 0.09, Iron)
    lattice(b, -s, s, 0.12, 0.95, s, 0.4)
    for z in (-1, 1): b.beam((-s, 2.65, z * s), (s, 2.65, z * s), 0.14, 0.14, Bronze); b.beam((0, 2.65, z * s), (0, 3.25, 0), 0.09, 0.09, Iron)
    b.ring((0, 3.3, 0), 0.16, 0.05, Gold, 10); [b.cyl((0, 3.3, z), (0, 11.0 - y, z), 0.035, 0.035, Iron, 6) for z in (-0.06, 0.06)]; lantern(b, 0, 2.3, 0, 1.5, 0.5)
    b.box((s - 0.35, 0.3, -s + 0.35), (0.3, 0.6, 0.3), BronzeD); b.box((s - 0.35, 0.63, -s + 0.35), (0.36, 0.08, 0.36), Gold); b.beam((s - 0.35, 0.6, -s + 0.35), (s - 0.48, 1.12, -s + 0.3), 0.05, 0.05, Iron); b.sphere((s - 0.49, 1.15, -s + 0.3), 0.075, Red, 6, 9); b.pop()

# ------------------------------------------------------------------ the toolsmith's: an open forge with a roof of slates on four posts
def sign_pick(b, y, z): b.push((-0.0, y, z)); b.stack.append(b.xf @ Matrix.Rotation(math.radians(-28), 4, 'Z') @ Matrix.Translation(V(0, -0.95, 0))); pickaxe(b, 1.9); b.stack.pop(); b.pop()
def roof(b, w, d, y0, y1, col, seed, trim=Bronze):
    """A ridge along x, its slates in courses, bronze along the edges."""
    for s in (-1, 1):
        n = 6
        for r in range(n):
            t0, t1 = r / n, (r + 1.12) / n; z0, z1 = s * d * (1 - t0), s * d * (1 - t1); ya, yb = y0 + (y1 - y0) * t0, y0 + (y1 - y0) * t1; m = round(w * 2 / 0.42)
            for k in range(m): x0 = -w + 2 * w * (k + (0.5 if r % 2 else 0)) / m; x1 = min(w, x0 + 2 * w / m - 0.02); c = shade(col, (hv(seed + r * 5 + s, k) - 0.5) * 0.26); e = V(0, 0.05 + 0.02 * hv(seed + k, r), 0); b.quad(V(x0, ya, z0) + e, V(x1, ya, z0) + e, V(x1, yb, z1) + e * 0.4, V(x0, yb, z1) + e * 0.4, c); b.quad(V(x0, ya, z0) + e, V(x1, ya, z0) + e, V(x1, ya - 0.02, z0), V(x0, ya - 0.02, z0), dark(c, 0.3))
        b.quad(V(-w, y0, s * d), V(w, y0, s * d), V(w, y1, 0), V(-w, y1, 0), WoodD); b.beam((-w - 0.05, y0 + 0.02, s * d), (w + 0.05, y0 + 0.02, s * d), 0.12, 0.14, trim)
        for x in (-1, 1): b.beam((x * w, y0, s * d), (x * w, y1 + 0.05, 0), 0.14, 0.2, trim)
    b.beam((-w - 0.1, y1 + 0.06, 0), (w + 0.1, y1 + 0.06, 0), 0.18, 0.18, trim); [gem(b, (x * (w + 0.12), y1 + 0.1, 0), 0.16, 0.34, 0.16, Gold) for x in (-1, 1)]
def grindstone(b):
    b.stack.append(b.xf @ Matrix.Translation((0, 0.72, 0)) @ Matrix.Rotation(math.pi / 2, 4, 'Z')); b.lathe((0, 0, 0), [(0, -0.08), (0.42, -0.08), (0.44, -0.05), (0.44, 0.05), (0.42, 0.08), (0, 0.08)], hexc('#b9aa9a'), 18); b.cyl((0, -0.34, 0), (0, 0.34, 0), 0.03, 0.03, Iron, 7); b.stack.pop()
    for x in (-0.22, 0.22): b.beam((x, 0, -0.36), (x, 0.76, 0), 0.08, 0.08, Wood); b.beam((x, 0, 0.36), (x, 0.76, 0), 0.08, 0.08, Wood)
    b.beam((0.34, 0.72, 0), (0.34, 0.5, 0.1), 0.04, 0.04, Iron); b.box((0, 0.24, 0), (0.36, 0.2, 0.7), WoodD); b.box((0, 0.35, 0), (0.28, 0.02, 0.6), hexc('#5f8fae'))
def smithy(b):
    """The toolsmith's: the forge at the back, the anvil before it, a wall of picks to choose from, a counter in front."""
    w, d = 2.7, 1.9
    frus(b, (-w - 0.25, w + 0.25, -d - 0.05, d + 0.3, -0.05), (-w - 0.2, w + 0.2, -d, d + 0.25, 0.12), AshD, 3, course=0.2, block=0.9, top=AshD); flags(b, -w - 0.15, w + 0.15, -d + 0.05, d + 0.2, 0.12, 0.8, hexc('#7d706a'), 4)
    for x in (-1, 1):
        for z in (-1, 1): frus(b, (x * w - 0.24, x * w + 0.24, z * d - 0.24, z * d + 0.24, 0.1), (x * w - 0.18, x * w + 0.18, z * d - 0.18, z * d + 0.18, 0.75), Ash, 7 + x + z, course=0.33, block=0.4, top=AshL); b.beam((x * w, 0.7, z * d), (x * w, 2.75, z * d), 0.24, 0.24, Wood); b.box((x * w, 0.95, z * d), (0.3, 0.1, 0.3), Bronze); b.box((x * w, 2.55, z * d), (0.32, 0.12, 0.32), Bronze)
        b.beam((x * w, 2.72, -d - 0.3), (x * w, 2.72, d + 0.3), 0.22, 0.2, WoodL); b.beam((x * w, 2.1, -d), (x * (w - 0.6), 2.66, -d), 0.13, 0.13, WoodL)
    for z in (-1, 1): b.beam((-w - 0.3, 2.68, z * d), (w + 0.3, 2.68, z * d), 0.2, 0.22, WoodL)
    roof(b, w + 0.45, d + 0.55, 2.72, 4.05, hexc('#4f5a68'), 6)
    b.push((-1.15, 0.12, d - 0.75)); forge(b); b.pop(); b.box((-1.15, 3.6, d - 0.43), (0.62, 1.9, 0.56), BronzeD); frus(b, (-1.55, -0.75, d - 0.83, d - 0.03, 4.4), (-1.5, -0.8, d - 0.78, d - 0.08, 5.0), Ash, 5, course=0.3, block=0.5, top=AshL)
    b.push((0.25, 0.12, 0.25), yaw=20); anvil(b); b.pop(); b.push((-2.1, 0.12, -0.35), yaw=90); grindstone(b); b.pop()
    # the wall of picks
    for i in range(7): b.box((0.3 + 0.38 * i, 1.45, d - 0.06), (0.36, 2.2, 0.08), shade(WoodD, (hv(i, 3) - 0.5) * 0.24))
    for y in (0.95, 1.9): b.box((1.45, y, d - 0.14), (2.55, 0.09, 0.1), BronzeD)
    for i in range(3): b.push((0.62 + 0.82 * i, 0.78 + 0.1 * (i % 2), d - 0.24)); pickaxe(b, 1.15); b.pop()
    # the counter: stone below, oak on top, what is for sale and one pick ready
    frus(b, (-0.7, 2.3, -d - 0.05, -d + 0.6, 0.12), (-0.7, 2.3, -d, -d + 0.55, 0.6), Ash, 8, course=0.33, block=0.6); b.round_box((0.8, 0.67, -d + 0.27), (3.2, 0.12, 0.78), 0.04, WoodL, 2); frieze(b, -0.6, 2.2, 0.38, -d - 0.05, 9, 0.3)
    b.stack.append(b.xf @ Matrix.Translation((0.25, 0.77, -d + 0.34)) @ Matrix.Rotation(math.radians(-90), 4, 'Z') @ Matrix.Rotation(math.radians(90), 4, 'Y')); pickaxe(b, 1.05); b.stack.pop()
    for k in range(3): b.box((1.6 + 0.06 * (k % 2), 0.76 + 0.075 * k, -d + 0.3), (0.34 - 0.05 * k, 0.07, 0.16), (Steel, SteelL, BronzeL)[k])
    b.lathe((2.1, 0.73, -d + 0.26), [(0, 0), (0.09, 0), (0.12, 0.1), (0.1, 0.2), (0.12, 0.24), (0, 0.22)], Bronze, 10); [b.cyl((2.1 + 0.04 * math.cos(k * 2.1), 0.87, -d + 0.26 + 0.04 * math.sin(k * 2.1)), (2.1 + 0.12 * math.cos(k * 2.1), 1.18, -d + 0.26 + 0.12 * math.sin(k * 2.1)), 0.013, 0.013, WoodL, 5) for k in range(4)]
    # a barrel of handles, a bucket, sacks of coal
    b.push((2.35, 0.12, 0.55)); barrel(b); b.pop(); [b.cyl((2.35 + 0.12 * math.cos(k * 2.4), 0.85, 0.55 + 0.12 * math.sin(k * 2.4)), (2.35 + 0.26 * math.cos(k * 2.4), 1.55 + 0.1 * hv(k), 0.55 + 0.26 * math.sin(k * 2.4)), 0.024, 0.022, shade(WoodL, 0.1 * (k % 2)), 7) for k in range(6)]
    b.beam((0, 2.72, -d - 0.62), (0, 2.72, -d - 0.1), 0.1, 0.1, BronzeD); plain(b, (-0.95, 0.95, -d - 0.72, -d - 0.62, 2.35), (-0.95, 0.95, -d - 0.72, -d - 0.62, 3.25), WoodD) if False else None
    frame(b, octo(2.0, 1.05, 0.3, 2.62), octo(2.2, 1.25, 0.36, 2.52), -d - 0.78, -d - 0.62, Bronze, True, joint=False); plate(b, octo(2.02, 1.07, 0.3, 2.61), -d - 0.72, -d - 0.63, WoodD); sign_pick(b, 3.12, -d - 0.78); [bracket(b, x * w, 1.65, -d - 0.12, 1.1) for x in (-1, 1)]

# ------------------------------------------------------------------ the dealer in goods from above
def stall(b):
    """A counter under a striped awning, a wall of shelves behind, and on it all that never grows under a mountain."""
    w, d = 2.6, 1.55
    frus(b, (-w - 0.2, w + 0.2, -d - 0.05, d + 0.25, -0.05), (-w - 0.15, w + 0.15, -d, d + 0.2, 0.12), AshD, 3, course=0.2, block=0.9, top=AshD); [b.box((-w - 0.1 + (2 * w + 0.2) * (i + 0.5) / 14, 0.14, 0.1), ((2 * w + 0.2) / 14 - 0.02, 0.05, 2 * d + 0.1), shade(Wood, (hv(i, 6) - 0.5) * 0.25)) for i in range(14)]
    for x in (-1, 1):
        for z, h in ((-d, 2.55), (d, 3.25)): b.beam((x * w, 0.1, z), (x * w, h, z), 0.2, 0.2, Wood); b.box((x * w, 0.35, z), (0.28, 0.42, 0.28), Bronze); b.box((x * w, h - 0.2, z), (0.27, 0.12, 0.27), Bronze); gem(b, (x * w, h - 0.75, z - 0.12), 0.07, 0.14, 0.04, Gold)
        b.beam((x * w, 2.55, -d), (x * w, 3.25, d), 0.14, 0.16, WoodL)
    # the awning, in stripes, with a cut edge
    m = 11
    for k in range(m):
        x0, x1 = -w - 0.35 + (2 * w + 0.7) * k / m, -w - 0.35 + (2 * w + 0.7) * (k + 1) / m; c = Teal_ if k % 2 else Cream; P_ = [(-d - 0.75, 2.42), (-d - 0.1, 2.72), (0, 3.02), (d + 0.25, 3.36)]
        for q in range(3): sag = lambda i: 0.0 if i in (0, 3) else -0.05; b.quad(V(x0, P_[q][1] + sag(q), P_[q][0]), V(x1, P_[q][1] + sag(q), P_[q][0]), V(x1, P_[q + 1][1] + sag(q + 1), P_[q + 1][0]), V(x0, P_[q + 1][1] + sag(q + 1), P_[q + 1][0]), c); b.quad(V(x0, P_[q][1] + sag(q) - 0.04, P_[q][0]), V(x1, P_[q][1] + sag(q) - 0.04, P_[q][0]), V(x1, P_[q + 1][1] + sag(q + 1) - 0.04, P_[q + 1][0]), V(x0, P_[q + 1][1] + sag(q + 1) - 0.04, P_[q + 1][0]), dark(c, 0.3))
        z = -d - 0.76; b.quad(V(x0, 2.42, z), V(x1, 2.42, z), V(x1, 2.17, z), V(x0, 2.17, z), c); b.tri(V(x0, 2.17, z), V(x1, 2.17, z), V((x0 + x1) / 2, 2.0, z), c); b.sphere(((x0 + x1) / 2, 1.98, z), 0.04, Gold, 5, 7)
    b.beam((-w - 0.4, 2.42, -d - 0.74), (w + 0.4, 2.42, -d - 0.74), 0.09, 0.09, Bronze); [b.beam((x * w, 2.0, -d), (x * w, 2.42, -d - 0.7), 0.08, 0.08, WoodL) for x in (-1, 1)]
    # the counter, a cloth over it, the scales
    frus(b, (-2.1, 2.1, -d - 0.05, -d + 0.62, 0.12), (-2.1, 2.1, -d, -d + 0.58, 0.62), Ash, 8, course=0.34, block=0.62); b.round_box((0, 0.69, -d + 0.28), (4.4, 0.12, 0.84), 0.04, WoodL, 2); frieze(b, -2.0, 2.0, 0.38, -d - 0.05, 4, 0.32)
    b.box((0, 0.758, -d + 0.28), (1.5, 0.015, 0.86), Red); b.box((0, 0.58, -d - 0.16), (1.5, 0.36, 0.015), Red); [b.box((x, 0.58, -d - 0.17), (0.06, 0.36, 0.015), Gold) for x in (-0.68, 0.68)]
    b.lathe((0, 0.76, -d + 0.35), [(0, 0), (0.16, 0), (0.15, 0.04), (0.04, 0.08), (0.03, 0.5), (0.06, 0.54), (0, 0.6)], Gold, 10); b.beam((-0.36, 1.26, -d + 0.35), (0.36, 1.32, -d + 0.35), 0.035, 0.045, Gold)
    for x, y in ((-0.35, 0.96), (0.35, 1.02)): [b.beam((x, y + 0.27, -d + 0.35), (x + 0.13 * math.cos(a), y, -d + 0.35 + 0.13 * math.sin(a)), 0.01, 0.01, BronzeD) for a in (0.5, 2.6, 4.7)]; b.lathe((x, y - 0.03, -d + 0.35), [(0, 0), (0.1, 0.01), (0.15, 0.05), (0.14, 0.05), (0, 0.025)], BronzeL, 12)
    # wares
    Pk, PkD, Cb, Ap = hexc('#e8822c'), hexc('#c9621a'), hexc('#8d4a86'), hexc('#cf3a32')
    def pumpkin(x, y, z, r, s): [b.lump((x + math.cos(k * math.tau / 7) * r * 0.42, y + r * 0.62, z + math.sin(k * math.tau / 7) * r * 0.42), (r * 0.52, r * 0.62, r * 0.52), Pk if k % 2 else PkD, s + k, 1, 0.05) for k in range(7)]; b.cyl((x, y + r * 1.1, z), (x + 0.03, y + r * 1.5, z), 0.03, 0.02, Green, 6)
    def basket(x, y, z, r, col, n, br, s): b.turned((x, y, z), [(r * 0.8, 0), (r, r * 0.55), (r * 1.06, r * 0.6), (r * 0.9, r * 0.58), (0, r * 0.45)], WoodL, 10, s); [b.sphere((x + math.cos(k * 2.4) * r * 0.2 * math.sqrt(k) * 0.95, y + r * 0.62 + 0.03 * hv(k, s), z + math.sin(k * 2.4) * r * 0.2 * math.sqrt(k) * 0.95), br, shade(col, (hv(k, s) - 0.5) * 0.2), 6, 9) for k in range(n)]
    pumpkin(-1.65, 0.75, -d + 0.3, 0.24, 1); pumpkin(-1.2, 0.75, -d + 0.42, 0.17, 5); basket(1.15, 0.75, -d + 0.32, 0.26, Ap, 16, 0.075, 2); basket(1.75, 0.75, -d + 0.3, 0.24, hexc('#5a3a78'), 18, 0.06, 3)
    b.push((-1.95, 0.0, -d - 0.62), yaw=10); crate(b, (0, 0, 0), 0.8, 0.5, 0.6, WoodL); b.pop(); [b.lump((-1.95 + (hv(k) - 0.5) * 0.5, 0.52, -d - 0.62 + (hv(k, 2) - 0.5) * 0.36), (0.15, 0.13, 0.15), Cb if k % 2 else Green, k, 1, 0.2) for k in range(6)]
    b.push((2.0, 0, -d - 0.6)); barrel(b); b.pop(); [b.lump((2.0 + 0.13 * math.cos(k * 1.7), 0.92, -d - 0.6 + 0.13 * math.sin(k * 1.7)), (0.07, 0.2, 0.045), (hexc('#7fa3b5'), hexc('#c2d2d8'))[k % 2], k, 1, 0.1) for k in range(5)]
    # the wall behind: jars of honey, crocks, a net with shells
    for x in (-1.45, 0.0, 1.45): b.push((x, 0.15, d - 0.05), yaw=0); shelf(b, 1.4, int(x * 10) + 30, 'crocks' if x else 'ingots'); b.pop()
    for k in range(5): b.lathe((-0.42 + 0.21 * k, 1.72, d - 0.12), [(0, 0), (0.07, 0), (0.085, 0.05), (0.08, 0.13), (0.05, 0.15), (0, 0.15)], hexc('#f0b23a'), 9); b.lathe((-0.42 + 0.21 * k, 1.87, d - 0.12), [(0.06, 0), (0.06, 0.03), (0, 0.035)], Cream, 9)
    for x in (-1.55, 1.55): b.push((x, 2.62, -0.2)); [b.beam((0.05 * math.cos(k * 1.6), -0.02, 0.05 * math.sin(k * 1.6)), (0.12 * math.cos(k * 1.6), -0.42, 0.12 * math.sin(k * 1.6)), 0.028, 0.02, hexc('#8f7ac0') if k % 2 else Green) for k in range(8)]; b.cyl((0, -0.05, 0), (0, 0.3, 0), 0.012, 0.012, Cream, 5); b.pop()
    lantern(b, 0.95, 1.95, -0.55, 1.3, 0.75); lantern(b, -0.95, 1.95, -0.55, 1.3, 0.75)

# ------------------------------------------------------------------ the rock of the mine
B1 = 1.5                                              # a block
KINDS = [(hexc('#81726b'), hexc('#a08c80')), (hexc('#5f6474'), hexc('#828a9c')), (hexc('#4a4354'), hexc('#6c6078')), (hexc('#352f3b'), hexc('#53474f'))]    # greystone, slate, granite, emberstone
class Rock_:
    """nx by ny by nz blocks; air: a set of cells; what: cell -> gem."""
    def __init__(s, nx, ny, nz, air, what, kind, open_=lambda i, j, k: False): s.n = (nx, ny, nz); s.air = air; s.what = what; s.kind = kind; s.open = open_; s.lat = {}
    def solid(s, i, j, k): return (i, j, k) not in s.air and not s.open(i, j, k)
    def p(s, i, j, k):
        """A corner of the lattice, moved a little of its own and toward the rock round it: what stands out is worn, what goes in is filled."""
        q = s.lat.get((i, j, k))
        if q is None:
            o = Vector((0, 0, 0)); m = 0
            for a in (0, 1):
                for c in (0, 1):
                    for d in (0, 1):
                        w = 1 if s.solid(i - a, j - c, k - d) else -1; m += w; o += Vector((0.5 - a, 0.5 - c, 0.5 - d)) * w
            t = Vector((hv(i * 7 + k, j) - 0.5, hv(j * 5 + i, k) - 0.5, hv(k * 3 + j, i) - 0.5)) * 0.14; q = s.lat[(i, j, k)] = Vector((i, j, k)) * B1 + t + o * 0.055
        return q
FACES = [((1, 0, 0), (0, 1, 0), (0, 0, 1)), ((-1, 0, 0), (0, 0, 1), (0, 1, 0)), ((0, 1, 0), (0, 0, 1), (1, 0, 0)), ((0, -1, 0), (1, 0, 0), (0, 0, 1)), ((0, 0, 1), (1, 0, 0), (0, 1, 0)), ((0, 0, -1), (0, 1, 0), (1, 0, 0))]
def rock_mesh(b, r, cells=None):
    nx, ny, nz = r.n
    for i in range(nx):
        for j in range(ny):
            for k in range(nz):
                if not r.solid(i, j, k): continue
                g = r.what.get((i, j, k)); kd = r.kind(i, j, k); near = [r.what[q] for q in ((i + 1, j, k), (i - 1, j, k), (i, j + 1, k), (i, j - 1, k), (i, j, k + 1), (i, j, k - 1)) if q in r.what] if not g else []
                for f, (n, u, v) in enumerate(FACES):
                    if (i + n[0], j + n[1], k + n[2]) not in r.air: continue
                    o = (i + max(n[0], 0), j + max(n[1], 0), k + max(n[2], 0)); cs = [tuple(o[a] + u[a] * p + v[a] * q for a in range(3)) for p, q in ((0, 0), (1, 0), (1, 1), (0, 1))]; P_ = [r.p(*c) for c in cs]; N = Vector(n); sd = i * 131 + j * 17 + k * 7 + f * 1009; c = mix(KINDS[kd][0], KINDS[kd][1], 0.75 * hv(sd, 1) ** 1.5); c = shade(c, (hv(sd, 2) - 0.5) * 0.14 + (0.1 if n[1] > 0 else -0.08 if n[1] < 0 else 0))
                    # (how shut in each corner is: what stands beside it on the air's side)
                    A_ = []
                    for (p, q) in ((0, 0), (1, 0), (1, 1), (0, 1)):
                        a = tuple(n[t] + u[t] * (1 if p else -1) for t in range(3)); d = tuple(n[t] + v[t] * (1 if q else -1) for t in range(3)); e = tuple(n[t] + u[t] * (1 if p else -1) + v[t] * (1 if q else -1) for t in range(3)); A_.append(sum(r.solid(i + m[0], j + m[1], k + m[2]) for m in (a, d, e)))
                    m = sum(P_, Vector()) / 4; up = 0.045 + 0.085 * hv(sd, 3); ins = 0.1 + 0.07 * hv(sd, 4); tl = (Vector(u) * (hv(sd, 5) - 0.5) + Vector(v) * (hv(sd, 6) - 0.5)) * 0.1; Q = [p.lerp(m, ins) + N * (up + tl.dot((p - m))) for p in P_]
                    for e in range(4): h = (e + 1) % 4; s_ = 0.16 + 0.07 * (A_[e] + A_[h]); b.quad(P_[e], P_[h], Q[h], Q[e], dark(c, s_ + (0.1 if kd < 3 else 0)))
                    # (a ridge runs over it from side to side, the stone on either hand of it broken off at a slant of its own)
                    e = int(hv(sd, 7) * 4) % 4; t0, t1 = 0.25 + 0.5 * hv(sd, 10), 0.25 + 0.5 * hv(sd, 11); R0, R1 = Q[e].lerp(Q[(e + 1) % 4], t0), Q[(e + 2) % 4].lerp(Q[(e + 3) % 4], t1); M0, M1 = R0.lerp(R1, 0.28) + N * (0.05 + 0.07 * hv(sd, 12)), R0.lerp(R1, 0.72) + N * (0.05 + 0.07 * hv(sd, 13)); q0, q1, q2, q3 = (Q[(e + w) % 4] for w in range(4)); ao = [0.05 * (A_[(e + w) % 4] + A_[(e + w + 1) % 4]) for w in range(4)]; tn = [dark(shade(c, (hv(sd, 14 + w) - 0.5) * 0.2), ao[w % 4]) for w in range(6)]
                    b.tri(q0, R0, M0, tn[0]); b.tri(R0, q1, M0, tn[4]); b.quad(q1, q2, M1, M0, tn[1]); b.tri(q2, R1, M1, tn[2]); b.tri(R1, q3, M1, tn[5]); b.quad(q3, q0, M0, M1, tn[3])
                    if kd == 3 and hv(sd, 8) < 0.3:                            # (emberstone: a crack with the fire of the deep in it)
                        a, d = (P_[0], P_[2]) if hv(sd, 9) < 0.5 else (P_[1], P_[3]); T_ = [a.lerp(d, t) + (Vector(u) - Vector(v)) * 0.2 * (hv(sd, 20 + q) - 0.5) + N * (up + 0.07) for q, t in enumerate((0.2, 0.36, 0.52, 0.66, 0.8))]
                        for q in range(4): b.beam(T_[q], T_[q + 1], 0.05 - 0.006 * abs(q - 1.5), 0.03, Molt)
                    if g:
                        cluster(b, g, m + N * (up + 0.03) + tl, n, 1.7, sd); [cluster(b, g, m + N * up + (Vector(u) * (hv(sd, 31 + 2 * q) - 0.5) + Vector(v) * (hv(sd, 32 + 2 * q) - 0.5)) * 1.05, n, 0.7, sd + q) for q in range(3)]
                    for q, w in enumerate(near[:2]):
                        for t in range(3): p = m + N * (up + 0.02) + (Vector(u) * (hv(sd, 40 + t + q * 5) - 0.5) + Vector(v) * (hv(sd, 60 + t + q * 5) - 0.5)) * 1.0; prism(b, p, N + Vector(u) * (hv(sd, t) - 0.5), 0.045 + 0.025 * hv(sd, 70 + t), 0.13, 4, w, sd + t, head=0.5)

def prop_frame(b, x, z, w, h, along='x'):
    """Two props and a cap over a gallery."""
    b.push((x, 0, z), yaw=0 if along == 'x' else 90)
    for s in (-1, 1): b.cyl((s * w / 2, 0, 0), (s * (w / 2 - 0.06), h, 0), 0.13, 0.12, Wood, 9); b.cyl((s * (w / 2 - 0.05), h - 0.36, 0), (s * (w / 2 - 0.05), h - 0.26, 0), 0.155, 0.155, Iron, 9); b.beam((s * (w / 2 - 0.05), h - 0.62, 0), (s * (w / 2 - 0.6), h - 0.06, 0), 0.1, 0.1, WoodD)
    b.beam((-w / 2 - 0.25, h + 0.02, 0), (w / 2 + 0.25, h + 0.02, 0), 0.24, 0.26, WoodL); b.pop()

def ride_cart(b):
    """The cart one rides in (looking along -z): a tub of boards bound in iron, short enough for the bends, a red cushion, a brake, a lantern."""
    L = lambda x, z, t: V(x * (0.35 + 0.13 * t), 0.27 + 0.5 * t, z * (0.44 + 0.14 * t)); C = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    for i in range(4):
        a, c = C[i], C[(i + 1) % 4]
        for k in range(3):
            t0, t1 = k / 3 + 0.02, (k + 1) / 3 - 0.02; q = [L(*a, t0), L(*c, t0), L(*c, t1), L(*a, t1)]; o = (sum(q, Vector()) / 4 - V(0, 0.52, 0)); o.y = 0; o = o.normalized() * (0.02 + 0.012 * hv(i, k)); inn = [p - o * 1.6 for p in q]; col = shade(Wood if (i + k) % 2 else WoodL, (hv(i * 3 + k, 5) - 0.5) * 0.16)
            b.quad(*[p + o for p in q], col); b.quad(*inn, dark(col, 0.25)); b.quad(q[3] + o, q[2] + o, inn[2], inn[3], light(col, 0.06))
        b.beam(L(*a, -0.05), L(*a, 1.04), 0.075, 0.075, Iron); b.beam(L(*a, 1.0), L(*c, 1.0), 0.07, 0.06, Bronze); b.sphere(tuple(L(*a, 1.1)), 0.05, Gold)
        for t in (0.17, 0.83):
            for u in (0.14, 0.86): b.sphere(tuple(L(*a, t).lerp(L(*c, t), u) * 1.0 + (V(*(((a[0] + c[0]) / 2), 0, ((a[1] + c[1]) / 2)))) * 0.045), 0.02, Gold)
    b.box((0, 0.27, 0), (0.74, 0.06, 0.92), WoodD); b.box((0, 0.215, 0), (0.4, 0.07, 1.06), Iron)
    b.round_box((0, 0.36, 0.2), (0.6, 0.12, 0.4), 0.045, hexc('#a8322f')) if hasattr(b, 'round_box') else b.box((0, 0.36, 0.2), (0.6, 0.12, 0.4), hexc('#a8322f'))
    # a rune of bronze on the front, a lantern over it, the brake at the right hand
    b.cyl((0, 0.55, -0.545), (0, 0.55, -0.585), 0.13, 0.13, Bronze, 10); b.beam((0, 0.47, -0.6), (0, 0.63, -0.6), 0.025, 0.02, Gold); b.beam((0, 0.61, -0.6), (0.06, 0.55, -0.6), 0.025, 0.02, Gold); b.beam((0, 0.57, -0.6), (0.06, 0.51, -0.6), 0.025, 0.02, Gold)
    b.beam((0.52, 0.3, 0.05), (0.6, 0.98, -0.1), 0.04, 0.05, Iron); b.sphere((0.605, 1.0, -0.105), 0.05, hexc('#a8322f'))
    lantern(b, -0.34, 0.86, -0.6, 0.86, 0.45)
    for z in (-0.33, 0.33):
        b.cyl((-0.42, 0.33, z), (0.42, 0.33, z), 0.035, 0.035, Iron, 6) if False else None
        for s in (-1, 1): b.cyl((s * 0.36, 0.31, z), (s * 0.45, 0.31, z), 0.145, 0.145, Iron, 12); b.cyl((s * 0.35, 0.31, z), (s * 0.375, 0.31, z), 0.175, 0.175, Iron, 12); b.cyl((s * 0.45, 0.31, z), (s * 0.48, 0.31, z), 0.06, 0.045, Gold, 7)
def track(b, pts, seed=0):
    """Rails and sleepers along points on the floor."""
    P_ = [Vector(p) for p in pts]; T = [(P_[min(i + 1, len(P_) - 1)] - P_[max(i - 1, 0)]).normalized() for i in range(len(P_))]; S = [V(t.z, 0, -t.x) for t in T]
    for i in range(len(P_) - 1):
        for q in (-1, 1): b.beam(P_[i] + S[i] * 0.41 * q + V(0, 0.115, 0), P_[i + 1] + S[i + 1] * 0.41 * q + V(0, 0.115, 0), 0.06, 0.1, Iron); b.beam(P_[i] + S[i] * 0.41 * q + V(0, 0.17, 0), P_[i + 1] + S[i + 1] * 0.41 * q + V(0, 0.17, 0), 0.035, 0.02, SteelL)
    d = 0.25
    for i in range(len(P_) - 1):
        l = (P_[i + 1] - P_[i]).length
        while d < l:
            p = P_[i].lerp(P_[i + 1], d / l); s = S[i].lerp(S[i + 1], d / l); h = hv(int(p.x * 97 + p.z * 31), seed); b.beam(p - s * (0.58 + 0.06 * h) + V(0, 0.045, 0), p + s * (0.6 + 0.05 * h) + V(0, 0.045, 0), 0.17, 0.08, shade(WoodD, (h - 0.5) * 0.24)); d += 0.5
        d -= l
def bumper(b, z):
    for s in (-1, 1): b.beam((s * 0.41, 0.0, z), (s * 0.41, 0.52, z), 0.12, 0.12, WoodD); b.beam((s * 0.41, 0.06, z - 0.42), (s * 0.41, 0.42, z - 0.04), 0.08, 0.08, WoodD)
    b.beam((-0.62, 0.42, z - 0.05), (0.62, 0.42, z - 0.05), 0.16, 0.12, hexc('#a8322f')); [b.sphere((s * 0.41, 0.42, z - 0.12), 0.035, Gold) for s in (-1, 1)]

# ------------------------------------------------------------------ the scenes
def scene_ride():
    global MAT
    MAT = new_toon(120, hexc('#2a2430')); b = FB(); flags(b, -5, 5, -4, 6, 0, 1.6, hexc('#81726b'), 5); put('floor', b)
    b = FB(); arc = [(0.75 - 0.75 * math.cos(math.pi / 2 * i / 8), 0, 0.75 + 0.75 * math.sin(math.pi / 2 * i / 8)) for i in range(9)]; track(b, [(0, 0, -3.5), (0, 0, 0.75)] + arc[1:] + [(3.5, 0, 1.5)], 3); track(b, [(-2.2, 0, -3.5), (-2.2, 0, 1.5)], 4); b.push((-2.2, 0, 1.3)); bumper(b, 0.0); b.pop(); put('rails', b)
    b = FB(); ride_cart(b); put('cart', b, (0, 0.0, -1.6)); b = FB(); ride_cart(b); put('cart2', b, (-2.2, 0.0, 0.1))
    world('#5a5060', 0.6); area((3, 7, -7), (0, 0, 0), '#ffd0a0', 420, 5); area((-6, 5, -4), (0, 0, 0), '#9fb4ff', 140, 5)
    shoot({'ride': ((-0.7, 0.5, -0.6), (3.0, 2.9, -5.6), 38)}, 0.0)
def scene_yard():
    global MAT
    MAT = new_toon(240, hexc('#2a2430')); b = FB(); flags(b, -14, 14, -16, 5.2, 0, 1.6, hexc('#756a64'), 5); b.quad(V(-SH, 0.0, -SH), V(SH, 0, -SH), V(SH, 0, SH), V(-SH, 0, SH), hexc('#17131a')) if False else None; put('floor', b)
    b = FB(); rough(b, -15, 15, 0, 22, 8, 1.6, 1.3, None, 5.6); put('wall', b)
    b = FB(); lifthead(b); put('lift', b, (1.8, 0, 0.2)); b = FB(); cage(b, 0.12); put('cage', b, (1.8, 0, 0.2)); b = FB(); smithy(b); put('smithy', b, (-7.2, 0, -0.2)); b = FB(); rails(b, (1.8, 0, -2.4), (1.8, 0, -16)); put('rails', b); b = FB(); cart(b, True, 3); put('cart', b, (1.8, 0.05, -6.6)); [put('post', (lambda q: (post(q), q)[1])(FB()), p) for p in ((5.4, 0, -4.2), (-2.6, 0, -4.4))]
    b = FB(); rubble(b, 9.6, 2.2, 2.4, 1.5, 5, 60); [crystal(b, p, h, 0.14, s) for p, h, s in (((9.2, 0.9, 1.6), 1.1, 3), ((-12.2, 0.0, 3.4), 1.3, 5))]; put('spoil', b)
    folk('warden', (-0.9, 0, -2.9), 14, **A0); folk('smith', (-6.9, 0.12, -0.95), 0, **AH); folk('miner', (3.6, 0, -4.4), -50, **AP)
    world('#5a5060', 0.42); area((2, 14, -14), (-2, 0, 0), '#ffd0a0', 900, 8); area((-14, 10, -10), (0, 0, 0), '#9fb4ff', 260, 7)
    for x, y, z, e, c in ((1.8, 2.3, 0.2, 60, '#ffb05c'), (-0.3, 2.2, -2.6, 40, '#ffb05c'), (3.9, 2.2, -2.6, 40, '#ffb05c'), (-8.3, 1.6, 0.5, 120, '#ff8a3a'), (-9.9, 1.8, -2.7, 26, '#ffb05c'), (-4.5, 1.8, -2.7, 26, '#ffb05c'), (5.4, 2.8, -4.2, 60, '#ffb05c'), (-2.6, 2.8, -4.4, 60, '#ffb05c'), (9.2, 1.6, 0.9, 18, '#7fe8e0')): lamp(x, y, z, e, c)
    shoot({'yard': ((-2.2, 2.7, 0), (-3.4, 4.6, -17.5), 27), 'lift': ((1.8, 3.6, 0), (4.8, 2.4, -11.5), 25), 'smith': ((-7.1, 1.7, 0), (-5.0, 2.3, -9.0), 30)}, 0.25)
def scene_stall():
    global MAT
    MAT = new_toon(240, hexc('#2a2430')); b = FB(); flags(b, -9, 9, -10, 4.4, 0, 1.6, hexc('#756a64'), 5); put('floor', b); b = FB(); rough(b, -10, 10, 0, 12, 8, 1.4, 1.3, None, 5.0); put('wall', b); b = FB(); stall(b); put('stall', b); folk('brewer', (0.75, 0.16, -0.45), 0, **A0); folk('baker', (-1.5, 0, -3.6), 190, **AW)
    world('#5a5060', 0.42); area((3, 9, -10), (0, 1, 0), '#ffd0a0', 520, 5); area((-9, 7, -7), (0, 0, 0), '#9fb4ff', 170, 5); [lamp(x, 1.9, -0.8, 42) for x in (-0.95, 0.95)]; lamp(0, 2.4, -3.2, 30)
    shoot({'stall': ((0, 1.55, 0), (2.6, 2.1, -7.4), 32)}, 0.2)
def scene_dig():
    global MAT
    MAT = new_toon(60, hexc('#120e16')); nx, ny, nz = 16, 9, 14; deep = VS[0] == 'deep'; air = set()
    for i in range(4, 12):
        for k in range(0, 8):
            for j in range(4, 7 if 5 <= i <= 10 and k < 7 else 6): air.add((i, j, k))
    for c in ((12, 4, 3), (13, 4, 3), (13, 4, 4), (3, 4, 5), (2, 4, 5), (7, 4, 8), (7, 5, 8), (7, 4, 9), (8, 4, 9), (9, 5, 8), (4, 6, 4), (6, 3, 5), (7, 3, 5), (7, 3, 6), (7, 2, 6), (10, 3, 2), (11, 6, 3)): air.add(c)
    what = {}; V_ = (['ruby', 'diamond', 'opal', 'sapphire', 'emerald'] if deep else ['amethyst', 'rose', 'garnet', 'topaz', 'emerald', 'sapphire']); veins = [((9, 5, 8), 0), ((10, 4, 8), 0), ((10, 5, 8), 0), ((5, 5, 8), 1), ((4, 5, 8), 1), ((5, 6, 7), 1), ((12, 5, 5), 2), ((12, 4, 6), 2), ((3, 4, 3), 3), ((3, 5, 4), 3), ((8, 6, 8), 4), ((8, 3, 4), 4), ((6, 3, 3), 5), ((5, 3, 6), 5)]
    for c, g in veins:
        if c not in air: what[c] = V_[g % len(V_)]
    kd = (lambda i, j, k: 3 if j < 5 or hv(i + k * 3, j) < 0.4 else 2) if deep else (lambda i, j, k: 1 if j < 4 or (j == 4 and hv(i * 5 + k, 3) < 0.45) else 0); r = Rock_(nx, ny, nz, air, what, kd); b = FB(); rock_mesh(b, r); o = V(-12, -6, -6); put('rock', b, tuple(o))
    b = FB(); prop_frame(b, 0.7, 1.4, 5.2, 2.95); prop_frame(b, 0.7, 4.2, 5.2, 2.95) if deep else None; rails(b, (3.6, 0.06, -5), (3.6, 0.06, 5.6)); b.push((3.6, 0.1, 3.2)); cart(b, True, 4); b.pop(); lantern(b, 2.4, 2.1, 1.4, 1.4, 0.7); lantern(b, -1.3, 2.1, 1.4, 1.4, 0.7); rubble(b, -1.2, 5.3, 0.8, 0.5, 3, 22); [b.push(p) or b.pop() for p in ((0, 0, 0),)]; put('gear', b)
    folk('miner', (1.6, 0.03, 4.55), 190, **AP); folk('smith', (-2.6, 0.03, 3.3), 215, **AP) if not deep else None
    world('#3a3444', 0.22 if not deep else 0.12); [lamp(x, 2.0, 1.4, 90) for x in (2.4, -1.3)]; lamp(1.5, 1.9, 3.6, 70, '#ffd9a0'); lamp(0.6, 2.6, -2.0, 120, '#ffcf9a', 1.0)
    if deep: lamp(-3, 0.4, 3.6, 60, '#ff7a2a'); lamp(5.5, 0.4, 0.6, 50, '#ff7a2a')
    shoot({k: ((0.7, 1.35, 5.0), (0.9, 2.55, -4.6), 22) for k in ('dig', 'deep')}, 0.35)
def scene_gems():
    global MAT
    MAT = new_toon(0, (0, 0, 0)); p = next(n for n in MAT.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); p.inputs['Roughness'].default_value = 0.22
    b = FB(); b.box((0, -0.05, 0.6), (9, 0.1, 5), hexc('#4a3b38')); put('cloth', b); L_ = list(GEMS)
    for i, g in enumerate(L_): b = FB(); loose(b, g); put(g, b, ((-(i % 5 - (2 if i < 5 else 1.5)) * 0.52, 0, 0.0 if i < 5 else -0.55)), 0)
    b = FB(); b.stack.append(b.xf @ Matrix.Translation((0, 0.62, 0.75)) @ Matrix.Rotation(math.radians(72), 4, 'Z') @ Matrix.Translation(V(0, -0.45, 0))); pickaxe(b, 1.25); b.stack.pop(); put('pick', b)
    world('#8a8694', 0.7); area((-2, 3, -3), (0, 0.1, 0), '#ffe6c4', 90, 1.2); area((3, 2.4, -1.5), (0, 0.2, 0), '#bcd2ff', 60, 1.0); area((0, 2.5, 3), (0, 0.2, 0), '#ffffff', 60, 1.5)
    shoot({'gems': ((0, 0.24, 0.05), (0, 1.5, -3.1), 40), 'pick': ((0, 0.62, 0.75), (0, 0.8, -1.6), 40)}, 0.0)
{'yard': scene_yard, 'lift': scene_yard, 'smith': scene_yard, 'stall': scene_stall, 'dig': scene_dig, 'deep': scene_dig, 'ride': scene_ride, 'gems': scene_gems, 'pick': scene_gems}[VS[0]]()
