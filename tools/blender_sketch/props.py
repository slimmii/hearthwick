# Prop sketches (game metres, y up, front -Z). Each ports to a PropMeshes builder.
import math, random
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'shim.py').read())

def barrel_r(y): return 0.325 + 0.095 * math.sin(math.pi * max(0.0, min(1.0, (y - 0.02) / 0.94)))

def barrel(b, wood=P.Wood):
    ys = [0.02 + 0.94 * i / 10 for i in range(11)]
    b.lathe((0, 0, 0), [(0.0, 0.02)] + [(barrel_r(y), y) for y in ys], wood, 16)
    # rounded top lip, recessed lid
    b.lathe((0, 0, 0), [(barrel_r(0.96), 0.955), (0.325, 0.99), (0.29, 1.0), (0.265, 0.985), (0.262, 0.94)], dark(wood, 0.12), 16)
    b.cyl((0, 0.93, 0), (0, 0.945, 0), 0.265, 0.265, light(wood, 0.12), 16, False, True)
    b.box((0, 0.947, 0), (0.5, 0.004, 0.02), dark(wood, 0.2)); b.box((0, 0.947, 0.13), (0.42, 0.004, 0.02), dark(wood, 0.2)); b.box((0, 0.947, -0.13), (0.42, 0.004, 0.02), dark(wood, 0.2))
    for y in (0.2, 0.76):
        band = light(P.Iron, 0.12)
        b.lathe((0, 0, 0), [(barrel_r(y - 0.05) - 0.004, y - 0.05), (barrel_r(y - 0.035) + 0.022, y - 0.035), (barrel_r(y) + 0.026, y),
                            (barrel_r(y + 0.035) + 0.022, y + 0.035), (barrel_r(y + 0.05) - 0.004, y + 0.05)], band, 16)
        for i in range(4):
            a = math.tau * (i + 0.5) / 4; r = barrel_r(y) + 0.026
            b.sphere((math.sin(a) * r, y, -math.cos(a) * r), 0.022, light(P.Iron, 0.35), 4, 6)
    b.cyl((0, 0.48, -0.40), (0, 0.48, -0.47), 0.05, 0.04, P.WoodDark, 8)

def crate(b, wood=P.WoodLight):
    edge = dark(wood, 0.3); s = 0.8; h = s / 2; e = 0.12
    b.round_box((0, h, 0), (s - 0.07, s - 0.07, s - 0.07), 0.02, wood, 1)
    o = h - e / 2
    for sx in (-1, 1):
        for sz in (-1, 1): b.round_box((sx * o, h, sz * o), (e, s, e), 0.035, edge, 2)
    for y in (e / 2, s - e / 2):
        for sg in (-1, 1):
            b.round_box((0, y, sg * o), (s - e, e, e - 0.02), 0.03, edge, 2); b.round_box((sg * o, y, 0), (e - 0.02, e, s - e), 0.03, edge, 2)
    # diagonals on the four sides, slats on the top
    for i in range(4):
        with b.push(yaw=90 * i):
            sg = 1 if i % 2 == 0 else -1
            with b.push((0, h, -h + 0.045), axis=(0, 0, 1), deg=45 * sg): b.round_box((0, 0, 0), (0.86, 0.1, 0.05), 0.02, light(edge, 0.08), 1)
            for sx in (-1, 1):
                for sy in (-1, 1): b.sphere((sx * o, h + sy * (h - e / 2), -h - 0.0), 0.024, P.Iron, 4, 6)
    for x in (-0.19, 0, 0.19): b.round_box((x, s - 0.035, 0), (0.17, 0.05, s - e - 0.02), 0.02, light(wood, 0.06), 1)

def lantern(b, p, s, iron=P.DarkIron):
    p = Vector(p)
    with b.push(p):
        b.lathe((0, 0, 0), [(0.0, 0.0), (0.06 * s, 0.0), (0.105 * s, 0.035 * s), (0.105 * s, 0.06 * s), (0.0, 0.06 * s)], iron, 4)   # (lathe seg 4 turned 45 = square plate)
        b.frustum4((0, 0.06 * s, 0), 0.075 * s, 0.075 * s, (0, 0.33 * s, 0), 0.125 * s, 0.125 * s, P.Glass)
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.beam((sx * 0.08 * s, 0.05 * s, sz * 0.08 * s), (sx * 0.13 * s, 0.34 * s, sz * 0.13 * s), 0.035 * s, 0.035 * s, iron)
        b.round_box((0, 0.35 * s, 0), (0.33 * s, 0.045 * s, 0.33 * s), 0.02 * s, iron, 1)
        b.frustum4((0, 0.37 * s, 0), 0.2 * s, 0.2 * s, (0, 0.5 * s, 0), 0.05 * s, 0.05 * s, light(iron, 0.06))
        b.cyl((0, 0.5 * s, 0), (0, 0.54 * s, 0), 0.035 * s, 0.03 * s, iron, 8)
        b.sphere((0, 0.575 * s, 0), 0.045 * s, iron, 6, 8)

def lamp_post(b, iron=P.DarkIron):
    b.round_box((0, 0.09, 0), (0.56, 0.18, 0.56), 0.06, dark(P.Stone, 0.08), 2)
    b.round_box((0, 0.24, 0), (0.42, 0.16, 0.42), 0.06, P.Stone, 2)
    b.lathe((0, 0, 0), [(0.165, 0.3), (0.16, 0.36), (0.115, 0.46), (0.085, 0.6), (0.085, 0.66), (0.125, 0.7), (0.125, 0.76), (0.08, 0.8),
                        (0.07, 0.95), (0.06, 1.86), (0.06, 1.9), (0.1, 1.94), (0.1, 2.0), (0.06, 2.04), (0.055, 2.14), (0.0, 2.14)], iron, 12)
    hl = light(iron, 0.12)
    b.lathe((0, 0, 0), [(0.105, 0.68), (0.135, 0.7), (0.135, 0.76), (0.105, 0.78)], hl, 12)
    b.lathe((0, 0, 0), [(0.085, 1.925), (0.112, 1.945), (0.112, 1.995), (0.085, 2.015)], hl, 12)
    # the ladder bar with ball ends
    b.cyl((-0.3, 1.8, 0), (0.3, 1.8, 0), 0.028, 0.028, iron, 8)
    for sx in (-1, 1): b.sphere((sx * 0.3, 1.8, 0), 0.05, hl, 6, 8)
    lantern(b, (0, 2.12, 0), 1.5, iron)

def well(b, roof=P.Roof):
    rnd = random.Random(26)
    b.lathe((0, 0, 0), [(0.0, 0.06), (0.86, 0.06), (0.9, 0.03), (0.9, 0.0)], dark(P.Stone, 0.12), 20)
    for c in range(2):
        for i in range(9):
            a = (i + c * 0.5) / 9 * math.tau; col = light(P.Stone, rnd.uniform(-0.1, 0.08)) if True else P.Stone
            col = tuple(max(0, min(1, v)) for v in (light(P.Stone, 0.08) if (i + c) % 3 == 0 else dark(P.Stone, 0.06) if (i + c) % 3 == 1 else P.Stone))
            with b.push((math.cos(a) * 0.55, 0.21 + c * 0.29, math.sin(a) * 0.55), yaw=-math.degrees(a)):
                b.round_box((0, 0, 0), (0.26, 0.28, 0.4), 0.07, col, 2)
    b.lathe((0, 0, 0), [(0.42, 0.62), (0.44, 0.69), (0.5, 0.74), (0.62, 0.74), (0.7, 0.7), (0.7, 0.64), (0.66, 0.62)], light(P.Stone, 0.14), 20)
    b.lathe((0, 0, 0), [(0.43, 0.7), (0.43, 0.34), (0.0, 0.34)], dark(P.StoneDark, 0.3), 16)   # inside wall (faces in)
    b.cyl((0, 0.36, 0), (0, 0.38, 0), 0.43, 0.43, P.WaterDeep, 16, False, True)
    for sx in (-1, 1):
        b.round_box((sx * 0.6, 1.25, 0), (0.17, 1.3, 0.17), 0.045, P.Wood, 2)
        b.round_box((sx * 0.6, 0.72, 0), (0.24, 0.16, 0.24), 0.04, P.WoodDark, 2)
        for sz in (-1, 1):   # braces under the roof
            b.beam((sx * 0.6, 1.5, sz * 0.06), (sx * 0.6, 1.78, sz * 0.42), 0.09, 0.09, P.WoodDark)
    for sz in (-1, 1):
        with b.push((0, 1.92, sz * 0.36), axis=(1, 0, 0), deg=sz * 38):
            b.round_box((0, 0, 0), (1.8, 0.12, 1.0), 0.05, roof, 2)
            for k in range(3): b.round_box((0, 0.065, -sz * (0.36 - k * 0.32)), (1.84, 0.035, 0.05), 0.015, dark(roof, 0.14), 1)
    b.capsule((-0.95, 2.22, 0), (0.95, 2.22, 0), 0.085, dark(roof, 0.22), 8)
    for sx in (-1, 1):
        with b.push((sx * 0.6, 0, 0), yaw=90): b.extrude([(-0.52, 1.72), (0.52, 1.72), (0, 2.13)], 0.1, P.WoodLight)
    b.cyl((-0.7, 1.42, 0), (0.7, 1.42, 0), 0.055, 0.055, P.WoodDark, 8)
    b.cyl((-0.24, 1.42, 0), (0.24, 1.42, 0), 0.1, 0.1, P.Rope, 10)
    for x in (-0.12, 0, 0.12): b.ring((x, 1.42, 0), 0.1, 0.012, dark(P.Rope, 0.15), 10, 4) if False else None
    b.beam((0.76, 1.42, 0), (0.76, 1.22, -0.14), 0.06, 0.06, P.Iron)
    b.capsule((0.76, 1.22, -0.14), (0.93, 1.22, -0.14), 0.04, P.WoodLight, 8)
    b.cyl((0.05, 1.33, -0.07), (0.05, 1.12, -0.07), 0.016, 0.016, P.Rope, 5, False, False)
    bk = Vector((0.05, 0.86, -0.07))
    b.lathe(bk, [(0.0, 0.0), (0.105, 0.0), (0.12, 0.02), (0.15, 0.22), (0.135, 0.24), (0.125, 0.2), (0.0, 0.2)], P.Wood, 12)
    b.lathe(bk, [(0.132, 0.11), (0.147, 0.125), (0.15, 0.155), (0.14, 0.17)], light(P.Iron, 0.1), 12)
    b.tube([bk + V(-0.14, 0.22, 0), bk + V(-0.09, 0.3, 0), bk + V(0.09, 0.3, 0), bk + V(0.14, 0.22, 0)], 0.014, P.Iron, 5, False)

def bench(b, cushion=None):
    for sz in (-1, 1): b.round_box((0, 0.44, sz * 0.125), (2.36, 0.11, 0.235), 0.045, light(P.WoodLight, 0.04 if sz < 0 else 0), 2)
    for sx in (-1, 1):
        with b.push((sx * 0.86, 0, 0), yaw=90):
            b.extrude([(-0.24, 0.0), (0.24, 0.0), (0.17, 0.39), (-0.17, 0.39)], 0.13, P.Wood)
        b.round_box((sx * 0.86, 0.035, 0), (0.19, 0.07, 0.56), 0.03, P.WoodDark, 2)
        b.round_box((sx * 0.97, 0.21, 0), (0.07, 0.1, 0.1), 0.02, P.WoodDark, 1)      # the stretcher's tenon peg
    b.round_box((0, 0.21, 0), (1.9, 0.1, 0.1), 0.035, P.Wood, 2)
    if cushion:
        for x in (-0.57, 0.57): b.round_box((x, 0.535, 0), (0.98, 0.1, 0.44), 0.05, cushion, 3)

def wheel(b, r, tr, spokes, rim, spoke, hub):
    # in the local XZ plane, axis = local Y: a fat rim with an iron tyre, tapered spokes and a hub with a cap
    b.ring((0, 0, 0), r, tr, rim, 20, 6)
    b.lathe((0, 0, 0), [(r + tr * 0.55, -tr * 0.6), (r + tr * 1.05, -tr * 0.4), (r + tr * 1.05, tr * 0.4), (r + tr * 0.55, tr * 0.6)], P.Iron, 20)
    for i in range(spokes):
        a = math.tau * i / spokes
        b.cyl((math.cos(a) * tr, 0, math.sin(a) * tr), (math.cos(a) * r, 0, math.sin(a) * r), tr * 0.75, tr * 0.5, spoke, 6, False, False)
    b.lathe((0, 0, 0), [(0.0, -hub / 2), (tr * 1.5, -hub / 2), (tr * 2.1, -hub * 0.25), (tr * 2.1, hub * 0.25), (tr * 1.5, hub / 2), (0.0, hub / 2)], spoke, 10)
    for sy in (-1, 1): b.sphere((0, sy * hub / 2, 0), tr * 0.9, P.Iron, 4, 8)

def cart(b, wood=P.Wood):
    cx = 0.18
    b.round_box((cx, 0.66, 0), (1.56, 0.12, 1.0), 0.04, P.WoodLight, 2)
    for sz in (-1, 1):
        b.round_box((cx, 0.9, sz * 0.47), (1.56, 0.38, 0.1), 0.04, wood, 2)
        b.round_box((cx, 1.09, sz * 0.47), (1.64, 0.08, 0.14), 0.035, dark(wood, 0.22), 2)           # top rail
        for x in (-0.5, 0.5): b.round_box((cx + x, 0.88, sz * 0.525), (0.1, 0.36, 0.04), 0.015, dark(wood, 0.22), 1)
    for sx in (-1, 1): b.round_box((cx + sx * 0.74, 0.88, 0), (0.1, 0.34, 0.86), 0.04, light(wood, 0.05), 2)
    for sz in (-1, 1):
        b.capsule((cx - 0.55, 0.66, sz * 0.36), (-1.36, 0.56, sz * 0.36), 0.055, P.WoodLight, 8)
        b.round_box((cx - 0.6, 0.31, sz * 0.36), (0.12, 0.62, 0.12), 0.04, P.WoodDark, 2)
        with b.push((cx + 0.12, 0.46, sz * 0.63), axis=(1, 0, 0), deg=90): wheel(b, 0.39, 0.065, 8, P.WoodDark, wood, 0.16)
    b.capsule((-1.36, 0.56, -0.44), (-1.36, 0.56, 0.44), 0.05, dark(P.WoodLight, 0.15), 8)
    b.cyl((cx + 0.12, 0.46, -0.6), (cx + 0.12, 0.46, 0.6), 0.045, 0.045, P.Iron, 8)
    rnd = random.Random(3)
    for i in range(12):
        a = rnd.uniform(0, 6.28); r = rnd.uniform(0, 0.36); b.sphere((cx + math.cos(a) * r * 1.5, 0.8 + rnd.uniform(0, 0.08), math.sin(a) * r), 0.09, P.Apple, 5, 8)

def signpost(b, paint=P.Teal):
    rnd = random.Random(30)
    b.lathe((0, 0, 0), [(0.115, 0.0), (0.105, 0.3), (0.09, 1.82), (0.115, 1.85), (0.115, 1.9), (0.075, 1.94), (0.085, 2.0), (0.06, 2.07), (0.0, 2.09)], P.Wood, 10)
    b.lathe((0, 0, 0), [(0.0, 0.1), (0.2, 0.09), (0.3, 0.04), (0.31, 0.0)], light(P.Leaf, 0.1), 10)       # a tuft of turf round the foot
    for i in range(3):
        b.ellipsoid((math.cos(i * 2.1) * 0.22, 0.04, math.sin(i * 2.1) * 0.22), (0.14, 0.1, 0.12), light(P.Stone, i * 0.05), 5, 8)
    cols = [P.WoodLight, paint, light(P.WoodLight, 0.12)]; ys = [1.62, 1.3, 0.98]; yaws = [20, 160, -70]
    arrow = [(-0.12, -0.13), (0.52, -0.13), (0.7, 0.0), (0.52, 0.13), (-0.12, 0.13)]
    for i in range(3):
        with b.push((0, ys[i], 0), yaw=yaws[i] + rnd.uniform(-10, 10)):
            with b.push((0, 0, -0.13)):
                b.extrude(arrow, 0.07, cols[i])
                b.extrude([(-0.08, -0.09), (0.5, -0.09), (0.63, 0.0), (0.5, 0.09), (-0.08, 0.09)], 0.085, light(cols[i], 0.22))   # a lighter face panel: a painted border
                for y in (0.03, -0.035): b.box((0.22 if y > 0 else 0.18, y, 0), (0.36 if y > 0 else 0.28, 0.026, 0.092), light(P.Ink, 0.2))
                b.sphere((0.0, 0, -0.045), 0.03, P.Iron, 4, 6)

def trough(b, wood=P.Wood):
    dk = dark(wood, 0.22)
    for sx in (-1, 1):
        with b.push((sx * 0.78, 0, 0), yaw=90):
            b.extrude([(-0.4, 0.0), (0.4, 0.0), (0.3, 0.2), (-0.3, 0.2)], 0.16, dk)
            b.extrude([(-0.3, 0.2), (0.3, 0.2), (0.42, 0.66), (-0.42, 0.66)], 0.12, light(wood, 0.05)) if False else None
    b.round_box((0, 0.24, 0), (2.2, 0.1, 0.5), 0.03, wood, 2)
    for sz in (-1, 1):
        with b.push((0, 0.44, sz * 0.31), axis=(1, 0, 0), deg=sz * 14):
            b.round_box((0, 0, 0), (2.34, 0.46, 0.1), 0.04, wood, 2)
            b.round_box((0, 0.0, sz * 0.0), (2.36, 0.03, 0.105), 0.01, dk, 1)       # the seam between two planks
    for sx in (-1, 1):
        with b.push((sx * 1.13, 0, 0), yaw=90): b.extrude([(-0.27, 0.22), (0.27, 0.22), (0.4, 0.68), (-0.4, 0.68)], 0.11, light(wood, 0.06))
    b.box((0, 0.57, 0), (2.18, 0.02, 0.62), P.Water)
    b.box((0.3, 0.582, 0.05), (0.5, 0.004, 0.05), light(P.Water, 0.45)); b.box((-0.45, 0.582, -0.1), (0.3, 0.004, 0.04), light(P.Water, 0.45))
    for x in (-0.62, 0.62):
        for sz in (-1, 1):
            with b.push((x, 0.44, sz * 0.31), axis=(1, 0, 0), deg=sz * 14): b.round_box((0, 0, sz * 0.045), (0.09, 0.5, 0.04), 0.015, light(P.Iron, 0.1), 1)
        b.round_box((x, 0.2, 0), (0.09, 0.04, 0.6), 0.015, light(P.Iron, 0.1), 1)

reset_scene()
x = -9.0
for name, fn in [('barrel', barrel), ('crate', crate), ('lamp_post', lamp_post), ('well', well), ('bench', bench), ('cart', cart), ('signpost', signpost), ('trough', trough)]:
    b = MB(); fn(b); b.build(name, x); x += 2.6
