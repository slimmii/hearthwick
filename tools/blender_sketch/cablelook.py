# The cable car close by (game metres, y up, front -Z): a cabin like a painted alpine gondola (bowed panels lined in cream,
# arched windows, curtains, a swept roof of tiles with scalloped valances, scrolled ironwork to the rope), the carriage on
# its grooved wheels, a tower on feet of field stones with a lantern under each arm and a steep shingled cap, and a
# station: a chalet of field stones, timber and plaster with a balcony full of flowers over its door, carved boards in its
# gables, crossed horns, a turret with a weathercock, and the great iron bullwheel. Sizes and places are cablecar.py's.
# Ports to Scripts/CableCar/CableCarMeshes*.cs.
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/cablelook.py -- OUT.png VIEW SAMPLES W H   (VIEW: cabin, back, tower, station, mouth, hall)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'trainlook.py').read().rsplit('if bpy.app.background:', 1)[0])
Teal = hexc('#2f8f8a'); TealD = hexc('#256f70'); RoofR = hexc('#d9553f')
Gauge, Hang = 6.0, 4.6; CabW, CabL, CabH = 2.2, 2.8, 2.3; HW, HL, Eaves, Ridge, WheelZ = 5.2, 6.0, 6.2, 8.4, 3.0
X, Y, Z = V(1, 0, 0), V(0, 1, 0), V(0, 0, 1)

def post(b, foot, h, r, col, seg=10):
    e = min(0.12, h * 0.12)
    b.lathe(foot, [(r, 0), (r, e), (r * .62, e * 1.25), (r * .87, e * 1.65), (r * .56, e * 2.2), (r * .7, h * .45), (r * .56, h - e * 2.6), (r * .87, h - e * 2.2), (r * .62, h - e * 1.8), (r, h - e * 1.5), (r, h)], col, seg)
def arch(b, foot, way, reach, rise, w, d, col):
    f = Vector(foot); way = Vector(way); p = [f + way * reach * x + Y * rise * y for x, y in ((0, 0), (.1, .47), (.42, .84), (1, 1))]
    q = [Vector(c) for c in smooth3([tuple(c) for c in p], 7)]; b.sweep(q, [d] * 8, [w] * 8, col, 8, 3)
def valance(b, a, c, n, drop, width, c0, c1):
    a = Vector(a); c = Vector(c); d = c - a; ln = d.length; d /= ln; cnt = max(1, round(ln / width)); hw = ln / cnt / 2
    for k in range(cnt):
        m = a + d * hw * (2 * k + 1); b._emit([m + d * x * hw - Y * y * drop for x, y in ((-1, 0), (1, 0), (1, .55), (.6, .87), (0, 1), (-.6, .87), (-1, .55))], [tuple(range(7))], c0 if k % 2 == 0 else c1, False)
def scroll(b, c, u, v, r0, r1, t0, turns, th, col, n=16):
    c = Vector(c); p = [c + (Vector(u) * math.cos(t0 + turns * math.tau * k / n) + Vector(v) * math.sin(t0 + turns * math.tau * k / n)) * lerp3(r0, r1, k / n) for k in range(n + 1)]
    b.sweep(p, [th] * (n + 1), [th] * (n + 1), col, 6)
def swept(b, xw, y0, rise, z0, z1, kind, col, seed, flare=0.3, under=P.WoodLight, th=0.06):
    """A gable roof whose slopes sweep up to a steep ridge: eaves at +-xw, y0; tiles over boards."""
    f = lambda t: (1 - flare) * t + flare * t * t
    for sx in (-1, 1):
        at = lambda u, t, sx=sx: V(sx * xw * (1 - t), y0 + rise * f(max(t, -0.1)), lerp3(z0, z1, u if sx > 0 else 1 - u))
        for k in range(4):
            for o, c in ((0, under), (th, dark(col, 0.3))): b.quad(*[at(u, t) + Y * o for u, t in ((0, k / 4), (1, k / 4), (1, (k + 1) / 4), (0, (k + 1) / 4))], c)
        n = V(sx * rise, xw, 0).normalized(); tiles(b, at, n, kind, col, seed + sx, th=lambda t: th)
        for z, s in ((z0, -1), (z1, 1)):
            for k in range(6): b.beam(V(sx * xw * (1 - k / 6), y0 + rise * f(k / 6) + 0.02, z + s * 0.03), V(sx * xw * (1 - (k + 1) / 6), y0 + rise * f((k + 1) / 6) + 0.02, z + s * 0.03), 0.05, 0.17, Cream if kind == 'rooftiles' else P.WoodDark)
    ridge_caps(b, V(0, y0 + rise + 0.05, z0 - 0.04), V(0, y0 + rise + 0.05, z1 + 0.04), dark(col, 0.08), seed, 0.11 if xw < 2 else 0.2)

# ------------------------------------------------------------------ the cabin
def cabin(b, door):
    hw, hl = CabW / 2, CabL / 2; dk = P.WoodDark; sill = 1.0
    b.round_box((0, -0.08, 0), (CabW + 0.1, 0.16, CabL + 0.1), 0.04, dk, 2); b.round_box((0, -0.2, 0), (CabW - 0.35, 0.14, CabL - 0.35), 0.06, dark(dk, 0.2), 2)
    for z in (-0.8, 0, 0.8): b.box((0, 0.006, z * 1.1), (CabW - 0.2, 0.012, 0.03), dark(P.WoodLight, 0.3))
    b.box((0, 0.0, 0), (CabW - 0.15, 0.008, CabL - 0.15), P.WoodLight)
    bow = lambda y: 0.085 * math.sin(math.pi * min(1, y / sill) ** 0.8)
    def panel(c, u, n, w):
        """A bowed panel from the floor to the sill, a cream line round it."""
        c, u, n = Vector(c), Vector(u), Vector(n); R = 6
        for s, col in ((1, Teal), (-1, light(Teal, 0.12))):
            for i in range(R):
                a, d = i / R * sill, (i + 1) / R * sill
                P_ = lambda x, y: c + u * x * w / 2 + Y * y + n * (bow(y) * (1 if s > 0 else 0.55) + s * 0.025)
                b.quad(P_(-1, a), P_(1, a), P_(1, d), P_(-1, d), col)
        ins = lambda x, y, o=0.031: c + u * x + Y * y + n * (bow(y) + o)
        ww = w / 2 - 0.09
        for x0, x1, y0, y1 in ((-ww, ww, .13, .16), (-ww, ww, .84, .87)): b.quad(ins(x0, y0), ins(x1, y0), ins(x1, y1), ins(x0, y1), Cream)
        for x0, x1 in ((-ww, -ww + .03), (ww - .03, ww)):
            for i in range(5): y0, y1 = lerp3(.16, .84, i / 5), lerp3(.16, .84, (i + 1) / 5); b.quad(ins(x0, y0), ins(x1, y0), ins(x1, y1), ins(x0, y1), Cream)
    for sz in (-1, 1):
        panel((0, 0, sz * (hl - 0.05)), (1, 0, 0), (0, 0, sz), CabW - 0.16); shield(b, (0, 0.53, sz * (hl + 0.065)), (-sz, 0, 0), (0, 0, sz), 0.5, hexc('#b8432f'))
        b.round_box((0, sill + 0.03, sz * (hl - 0.02)), (CabW, 0.08, 0.2), 0.03, dk, 2); post(b, (0, sill + 0.06, sz * (hl - 0.05)), CabH - sill - 0.12, 0.045, dk, 8)
        for sx in (-1, 1): arch(b, (sx * (hw - 0.12), CabH - 0.52, sz * (hl - 0.05)), (-sx, 0, 0), 0.42, 0.4, 0.035, 0.045, dk); arch(b, (sx * 0.03, CabH - 0.46, sz * (hl - 0.05)), (sx, 0, 0), 0.4, 0.34, 0.03, 0.04, dk)
        flower_box(b, V(0, sill + 0.09, sz * (hl + 0.22)), X * -sz, Z * sz, 1.5, 3 + sz)
        for sx in (-0.55, 0.55): b.beam((sx, 0.75, sz * (hl + 0.09)), (sx, sill - 0.08, sz * (hl + 0.3)), 0.03, 0.03, P.Iron)
    for sx in (-1, 1):
        if sx == door:
            for sz in (-1, 1): panel((sx * (hw - 0.05), 0, sz * (hl * 0.62 + 0.03)), (0, 0, 1), (sx, 0, 0), hl * 0.72); b.round_box((sx * (hw - 0.02), sill + 0.03, sz * (hl * 0.62 + 0.03)), (0.2, 0.08, hl * 0.76), 0.03, dk, 2)
            for sz in (-1, 1): post(b, (sx * (hw - 0.05), 0, sz * hl * 0.27), CabH - 0.08, 0.05, dk, 8); arch(b, (sx * (hw - 0.05), CabH - 0.55, sz * hl * 0.25), (0, 0, -sz), 0.34, 0.42, 0.035, 0.05, dk); pipe(b, [(sx * (hw + .03), .75, sz * .42), (sx * (hw + .12), .82, sz * .42), (sx * (hw + .12), 1.5, sz * .42), (sx * (hw + .0), 1.58, sz * .42)], 0.018, Brass)
        else:
            panel((sx * (hw - 0.05), 0, 0), (0, 0, 1), (sx, 0, 0), CabL - 0.16); b.round_box((sx * (hw - 0.02), sill + 0.03, 0), (0.2, 0.08, CabL), 0.03, dk, 2)
            for z in (-0.45, 0.45): post(b, (sx * (hw - 0.05), sill + 0.06, z), CabH - sill - 0.12, 0.045, dk, 8)
            for z in (-0.45, 0.45):
                for sz in (-1, 1): arch(b, (sx * (hw - 0.05), CabH - 0.46, z + sz * 0.03), (0, 0, sz), 0.4, 0.34, 0.03, 0.04, dk)
        for sz in (-1, 1): b.round_box((sx * (hw - 0.06), CabH / 2, sz * (hl - 0.06)), (0.14, CabH, 0.14), 0.045, dk, 2); b.round_box((sx * (hw - 0.06), sill + 0.03, sz * (hl - 0.06)), (0.2, 0.12, 0.2), 0.04, Brass, 2); b.round_box((sx * (hw - 0.06), CabH - 0.2, sz * (hl - 0.06)), (0.19, 0.08, 0.19), 0.03, Brass, 2)
        b.round_box((sx * hw, CabH - 0.06, 0), (0.15, 0.14, CabL + 0.1), 0.04, dk, 2)
    for sz in (-1, 1): b.round_box((0, CabH - 0.06, sz * hl), (CabW + 0.1, 0.14, 0.15), 0.04, dk, 2)
    # the bench: slats, a back rail, a cushion along it, scrolled ends
    bx = -door * 0.82
    for k in range(4): b.round_box((bx + (k - 1.5) * 0.12, 0.435, 0), (0.105, 0.05, CabL - 0.4), 0.015, P.Wood, 1)
    for z in (-1.0, 0, 1.0): b.round_box((bx, 0.2, z), (0.36, 0.42, 0.07), 0.02, dk, 1)
    for k in range(3): b.round_box((bx - door * 0.2, 0.62 + 0.13 * k, 0), (0.035, 0.1, CabL - 0.35), 0.012, P.Wood, 1)
    # the roof
    ov = 0.3; y0, rise = CabH - 0.06, 0.92; swept(b, hw + ov, y0, rise, -hl - ov, hl + ov, 'rooftiles', RoofR, 5, 0.42)
    for sz in (-1, 1):
        zz = sz * (hl + 0.02); f = lambda t: 0.58 * t + 0.42 * t * t; b._emit([V(sx * (hw + ov) * (1 - t), y0 + rise * f(t), zz) for sx, t in ((-1, .06), (-1, .35), (-1, .65), (-1, 1), (1, .65), (1, .35), (1, .06))], [tuple(range(7))], Cream, False)
        shield_y = y0 + 0.36; b.lathe((0, 0, 0), [(0, 0)], Cream, 3) if False else None
        with b.push((0, shield_y, zz), axis=(1, 0, 0), deg=90): b.lathe((0, 0, 0), [(0.17, -0.03), (0.17, 0.03), (0.13, 0.035), (0.13, 0.0)], Teal, 16)
        for k in range(8): a = math.tau * k / 8; b.beam((0, shield_y, zz + sz * 0.02), (math.cos(a) * 0.14, shield_y + math.sin(a) * 0.14, zz + sz * 0.02), 0.02, 0.02, Teal)
        b.lathe((0, y0 + rise + 0.1, sz * (hl + ov)), [(0.07, -0.02), (0.04, 0.05), (0.075, 0.11), (0.035, 0.18), (0, 0.4)], Brass, 8)
        lantern(b, V(0, y0 + 0.02, sz * (hl + 0.24)))
    for sx in (-1, 1): valance(b, (sx * (hw + ov - 0.02), y0 + 0.03, -hl - ov), (sx * (hw + ov - 0.02), y0 + 0.03, hl + ov), (sx, 0, 0), 0.17, 0.2, Teal, Cream)
    # the hanger: a riveted foot over the ridge, a twisted bar with scrolls, the crook round the rope
    o = -door * 0.42; top = Hang; r0 = y0 + rise
    b.lathe((0, r0 + 0.02, 0), [(0.36, 0), (0.34, 0.1), (0.2, 0.16), (0.12, 0.28), (0.13, 0.32), (0.07, 0.38), (0.07, 0.42)], P.Iron, 12)
    b.sweep([V(0, r0 + 0.3, 0), V(0, top - 0.75, 0), V(o * .4, top - 0.55, 0), V(o, top - 0.3, 0), V(o * 1.12, top + 0.1, 0), V(o * .9, top + 0.42, 0), V(0, top + 0.5, 0)], [0.07, .065, .06, .06, .06, .06, .07], [.07, .065, .06, .06, .06, .06, .07], P.Iron, 8)
    for sz in (-1, 1): b.sweep([V(0, r0 + 0.05, sz * 0.75), V(0, r0 + 0.35, sz * 0.5), V(0, r0 + 0.62, sz * 0.12), V(0, top - 0.75, 0)], [0.035] * 4, [0.035] * 4, P.Iron, 6); scroll(b, V(0, r0 + 0.3, sz * 0.26), Z * sz, Y, 0.13, 0.03, 0, 1.4, 0.016, Brass)
    b.sphere((0, top - 0.72, 0), 0.11, Brass, 8, 12)

def carriage_top(b):
    di = hexc('#3e4049')
    for sx in (-1, 1):
        b._emit([V(sx * .12, y, z) for z, y in ((-.72, .2), (-.5, .08), (-.3, .3), (.3, .3), (.5, .08), (.72, .2), (.66, .5), (.3, .62), (-.3, .62), (-.66, .5))], [tuple(range(10))], hexc('#b8432f'), False)
        for z in (-.5, .5): rivet(b, (sx * .125, .22, z), (sx, 0, 0), .07, Brass)
        for z in (-.2, 0, .2): rivet(b, (sx * .125, .5, z), (sx, 0, 0), .03, Brass)
    b.round_box((0, 0.5, 0), (0.2, 0.18, 1.35), 0.04, di, 2)
    for z in (-.5, .5): xlathe(b, (0, .22, z), [(.24, -.09), (.24, -.06), (.18, -.02), (.18, .02), (.24, .06), (.24, .09), (0.05, .09)], P.Iron, 18)

# ------------------------------------------------------------------ a tower
def tower(b, h):
    fx, fz = 1.4 + 0.07 * h, 1.0 + 0.04 * h; tx, tz, top = 0.55, 0.45, h - 0.45; dk, br = P.WoodDark, P.Wood
    At = lambda sx, sz, y: V(sx * lerp3(fx, tx, y / top), y, sz * lerp3(fz, tz, y / top))
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.sweep([At(sx, sz, -0.3), At(sx, sz, top)], [0.17, 0.12], [0.17, 0.12], dk, 8, 3.5)
            c = At(sx, sz, 0)
            for (u, n) in ((X, Z), (-X, -Z), (Z, -X), (-Z, X)): stone_run(b, lambda s, u=u, n=n: (c + u * (s - 0.36) + n * 0.3, u, n), 0, 0.72, [-0.3, 0.08, 0.36, 0.6], int(sx * 7 + sz * 3 + n.x * 5 + n.z * 11), 0.09, 0.2, 0.4)
            b.lump((c.x, 0.56, c.z), (0.42, 0.13, 0.42), dark(Greys[0], 0.1), 3, 1, 0.1)
            b.cyl(At(sx, sz, 0.6), At(sx, sz, 0.85), 0.2, 0.195, P.Iron, 10)
    ys = []; y = 3.2
    while y < top - 1: ys.append(y); y += 3.5
    ys.append(top); prev = None
    for y in ys:
        for a, c in (((-1, -1), (1, -1)), ((-1, 1), (1, 1)), ((-1, -1), (-1, 1)), ((1, -1), (1, 1))): d = (At(*c, y) - At(*a, y)).normalized() * 0.22; round_beam(b, At(*a, y) - d, At(*c, y) + d, 0.15, 0.17, br, 0.04)
        for sx in (-1, 1):
            for sz in (-1, 1): b.cyl(At(sx, sz, y - 0.13), At(sx, sz, y + 0.13), 0.175 if y < top - 1 else 0.15, 0.17 if y < top - 1 else 0.15, P.Iron, 10)
        if prev is not None:
            for sz in (-1, 1):
                round_beam(b, At(-1, sz, prev), At(1, sz, y), 0.1, 0.12, br, 0.03); round_beam(b, At(1, sz, prev), At(-1, sz, y), 0.1, 0.12, br, 0.03)
                m = (At(-1, sz, prev) + At(1, sz, y)) / 2; w0, w1 = At(1, sz, prev).x, At(1, sz, y).x; yy = prev + (y - prev) * w0 / (w0 + w1); rivet(b, (0, yy, At(1, sz, yy).z + sz * 0.07), (0, 0, sz), 0.09, P.Iron)
        prev = y
    # a ladder up the front, to a landing with a rail under the arm
    # the crossarm: its ends carved in a curl, arched struts, iron saddles with rollers, a lantern under each
    arm = Gauge / 2 + 0.3; b.round_box((0, top + 0.12, 0), (2 * arm, 0.32, 0.38), 0.06, dk, 2); di = hexc('#3e4049')
    b.box((0, top + 0.12, 0), (2 * arm - 0.5, 0.05, 0.4), hexc('#b8432f'))
    for sx in (-1, 1):
        scroll(b, V(sx * (arm + 0.12), top + 0.3, 0), X * sx, Y, 0.3, 0.05, -1.9, 1.25, 0.09, dk, 18)
        for sz in (-1, 1): arch(b, V(sx * 0.62, top - 2.3, sz * 0.12), (sx, 0, 0), 2.1, 2.3, 0.07, 0.09, br)
        cx = sx * Gauge / 2
        b.sweep([V(cx, h - 0.12, -0.8), V(cx, h - 0.03, -0.4), V(cx, h - 0.01, 0), V(cx, h - 0.03, 0.4), V(cx, h - 0.12, 0.8)], [0.11] * 5, [0.07] * 5, di, 8, 3)
        for z in (-0.45, 0, 0.45): b.beam((cx, top + 0.2, z * 0.35), (cx, h - 0.06, z), 0.09, 0.09, P.Iron)
        for z in (-0.62, 0.62): xlathe(b, (cx, h - 0.09, z), [(.1, -.1), (.1, -.07), (.06, -.04), (.06, .04), (.1, .07), (.1, .1), (0, .1)], Brass, 12)
        lantern(b, V(sx * 1.75, top - 0.02, 0))
    # the cap: a little house of boards under a steep shingled roof, a spike with a pennant
    b.round_box((0, top + 0.62, 0), (1.0, 0.75, 0.8), 0.04, P.Wood, 2)
    for sz in (-1, 1): shield(b, (0, top + 0.68, sz * 0.41), (-sz, 0, 0), (0, 0, sz), 0.42, Teal)
    apex = V(0, top + 2.05, 0)
    for i, (sx, sz) in enumerate(((1, 0), (-1, 0), (0, 1), (0, -1))):
        n = V(sx, 0.55, sz).normalized(); u = V(-sz, 0, sx) if True else X; ex, ez = 0.92, 0.82
        c0 = V(sx * ex if sx else -ex * sz, top + 0.85, sz * ez if sz else ez * sx); c1 = V(sx * ex if sx else ex * sz, top + 0.85, sz * ez if sz else -ez * sx)
        def at(q, t, c0=c0, c1=c1): e = c0.lerp(c1, q); k = t * 0.95; f = 0.6 * k + 0.4 * k * k; return V(e.x * (1 - k), e.y + (apex.y - e.y) * f, e.z * (1 - k))
        tiles(b, at, n, 'shingles', hexc('#8a5a3a'), 30 + i, th=lambda t: 0.03)
        for k in range(4): b.quad(at(0, k / 4), at(1, k / 4), at(1, (k + 1) / 4), at(0, (k + 1) / 4), dark(P.Wood, 0.3))
    b.lathe(tuple(apex - Y * 0.1), [(0.13, 0), (0.08, 0.12), (0.14, 0.22), (0.05, 0.34), (0.03, 0.9), (0.055, 0.96), (0, 1.1)], Brass, 10)
    b.quad(apex + V(0, 0.8, 0.02), apex + V(0.7, 0.66, 0.1), apex + V(0.7, 0.62, 0.1), apex + V(0, 0.42, 0.02), hexc('#e8742c'))

# ------------------------------------------------------------------ a station
def horns(b, p, s, col):
    """Two carved ibex horns crossed over a gable's top."""
    for sx in (-1, 1): b.sweep([p + V(-sx * 0.08, -0.35, 0) * s, p + V(sx * 0.1, 0.1, sx * .04) * s, p + V(sx * 0.42, 0.55, sx * .04) * s, p + V(sx * 0.95, 0.72, sx * .04) * s, p + V(sx * 1.3, 0.45, sx * .04) * s], [.1 * s, .12 * s, .105 * s, .07 * s, .015 * s], [.1 * s, .12 * s, .105 * s, .07 * s, .015 * s], col, 8)
def baluster_run(b, a, c, y0, h, n, cols, w=0.2):
    """A balustrade of flat boards sawn to a waist: the hole between two reads as a heart."""
    a, c = Vector(a), Vector(c); d = c - a; ln = d.length; d /= ln; cnt = round(ln / w); hw = ln / cnt / 2
    for k in range(cnt):
        m = a + d * hw * (2 * k + 1) + Y * y0; col = cols[k % len(cols)]
        ps = [(-.92, 0), (.92, 0), (.92, .2), (.5, .3), (.92, .42), (.75, .62), (.4, .7), (.92, .85), (.92, 1), (-.92, 1), (-.92, .85), (-.4, .7), (-.75, .62), (-.92, .42), (-.5, .3), (-.92, .2)]
        for s in (0.02, -0.02): b._emit([m + d * x * hw + Y * y * h + Vector(n) * s for x, y in ps], [tuple(range(16))], col, False)
def station(b, summit):
    hw, hl = HW, HL; dk, wood, lt = P.WoodDark, P.Wood, P.WoodLight; pl = hexc('#f3e9d2')
    # platform, walks, bays
    for s in range(20): z = -hl + (s + 0.5) * 0.6; b.round_box((0, -0.15 + 0.004 * (s % 3), z), (3.5, 0.3, 0.585), 0.02, shade(lt, (H(3, s) - 0.5) * 0.16), 1)
    for sx in (-1, 1):
        b.round_box((sx * 1.78, -0.12, 0), (0.14, 0.32, 2 * hl), 0.03, P.Stone, 1); b.box((sx * 3, -0.62, 0), (2.6, 0.2, 2 * hl), dark(wood, 0.2)); b.box((sx * (hw - 0.4), -0.15, 0), (0.8, 0.3, 2 * hl), lt)
    d = 1.0; rows = [-0.3 - d, -0.95, -0.62, -0.36]
    b.box((0, -0.35 - d / 2, 0), (2 * hw + 0.2, d, 2 * hl + 0.2), dark(P.Stone, 0.35))
    for (o, u, n, ln) in ((V(-hw - 0.1, 0, hl + 0.1), X, Z, 2 * hw + 0.2), (V(hw + 0.1, 0, -hl - 0.1), -X, -Z, 2 * hw + 0.2), (V(-hw - 0.1, 0, -hl - 0.1), Z, -X, 2 * hl + 0.2), (V(hw + 0.1, 0, hl + 0.1), -Z, X, 2 * hl + 0.2)): stone_run(b, lambda s: (o + u * s, u, n), 0, ln, rows, int(ln + n.x * 7 + n.z * 3), 0.13, 0.35, 0.8)
    b.round_box((0, -0.3, 0), (2 * hw + 0.6, 0.14, 2 * hl + 0.6), 0.05, light(P.Stone, 0.1), 2)
    for k in range(4): b.round_box((0, -0.35 - k * 0.3, hl + 0.25 + (k + 0.5) * 0.6), (2.6 + 0.1 * k, 0.32, 0.66), 0.05, shade(P.Stone, (H(k, 5) - .5) * .2), 2)
    for sx in (-1, 1):                                                           # stone cheeks of the steps with a planter ball
        for k in range(3): b.round_box((sx * 1.6, -0.55 - k * 0.3, hl + 0.55 + k * 0.62), (0.42, 0.9, 0.66), 0.06, shade(P.Stone, -0.05 * (k % 2)), 2)
        b.lathe((sx * 1.6, -0.1, hl + 0.55), [(0.1, 0), (0.17, 0.06), (0.24, 0.3), (0.27, 0.34), (0.22, 0.36), (0.2, 0.3)], hexc('#b5654a'), 12); b.lump((sx * 1.6, 0.36, hl + 0.55), (0.3, 0.24, 0.3), LeafC[0], 5, 1, 0.3)
        for k in range(8): a = k * 2.4; flower(b, V(sx * 1.6 + math.cos(a) * 0.2, 0.5 + 0.06 * H(k, 2), hl + 0.55 + math.sin(a) * 0.2), V(math.cos(a), 1.6, math.sin(a)).normalized(), 0.08, FlowerC[(k % 2) * 2], k)
    # the frame: posts on stone feet with carved heads, arched braces with a drop between, parapets of boards with a sawn rail over
    for sx in (-1, 1):
        for z in (-hl, -hl / 3, hl / 3, hl):
            b.round_box((sx * hw, 0.05, z), (0.52, 0.5, 0.52), 0.07, P.Stone, 2); b.round_box((sx * hw, Eaves / 2, z), (0.34, Eaves, 0.34), 0.05, dk, 2)
            b.round_box((sx * hw, Eaves - 1.55, z), (0.44, 0.12, 0.44), 0.04, wood, 2); b.round_box((sx * hw, Eaves - 0.3, z), (0.46, 0.3, 0.6), 0.06, wood, 2)
        b.round_box((sx * hw, Eaves, 0), (0.38, 0.36, 2 * hl + 0.7), 0.06, dk, 2)
        for z0 in (-hl, -hl / 3, hl / 3):
            z1 = z0 + 2 * hl / 3; m = (z0 + z1) / 2
            for z, s in ((z0, 1), (z1, -1)): arch(b, (sx * hw, Eaves - 1.5, z + s * 0.17), (0, 0, s), 1.55, 1.3, 0.08, 0.1, wood)
            b.lathe((sx * hw, Eaves - 0.62, m), [(0, 0), (0.06, 0.05), (0.09, 0.14), (0.05, 0.22), (0.11, 0.32), (0.11, 0.46)], wood, 8)
            baluster_run(b, (sx * (hw + 0.08), 0, z0 + 0.2), (sx * (hw + 0.08), 0, z1 - 0.2), 0.02, 1.12, (sx, 0, 0), [Teal, light(Teal, 0.08)], 0.27)
            for y, hh in ((0.06, 0.1), (1.18, 0.12)): b.round_box((sx * (hw + 0.05), y, m), (0.2, hh, 2 * hl / 3 - 0.3), 0.03, dk, 2)
            flower_box(b, V(sx * (hw + 0.3), 1.18, m), Z * -sx, X * sx, 2.0, int(m * 3 + sx))
    for z in (-hl, hl): b.round_box((0, Eaves, z), (2 * hw + 0.7, 0.34, 0.34), 0.06, dk, 2)
    # the back wall: a course of field stones, plaster, timbers, leaded windows with shutters and flowers
    zf = hl + 0.11
    for sx in (-1, 1): b.box((sx * (hw + 1.4) / 2, Eaves / 2, hl + 0.05), (hw - 1.4, Eaves, 0.12), pl); stone_run(b, lambda s, sx=sx: (V(1.5 if sx > 0 else -hw + 0.1, 0, zf) + X * s, X, Z), 0, hw - 1.6, [-0.2, 0.18, 0.5, 0.82], 5 + sx, 0.1, 0.3, 0.62)
    b.box((0, (2.9 + Eaves) / 2, hl + 0.05), (2.8, Eaves - 2.9, 0.12), pl)
    for sx in (-1, 1):
        b.round_box((sx * 1.4, 1.4, hl + 0.14), (0.28, 2.8, 0.3), 0.06, dk, 2)
        for y in (0.92, 2.95): b.round_box((sx * (hw + 1.4) / 2, y, zf + 0.03), (hw - 1.5, 0.2, 0.14), 0.04, dk, 2)
        for x in (2.3, 4.15): b.round_box((sx * x, 1.95, zf + 0.03), (0.17, 1.95, 0.13), 0.04, dk, 2)
        w, h = 1.05, 1.2; p = V(sx * 3.22, 1.35, zf - 0.02); b.round_box((p.x, p.y + h / 2, zf + 0.0), (w + 0.24, h + 0.24, 0.16), 0.05, wood, 2); b.box((p.x, p.y + h / 2, zf + 0.07), (w, h, 0.04), P.Glass)
        for k in (-1, 0, 1): b.box((p.x + k * w / 3 * 1, p.y + h / 2, zf + 0.1), (0.035, h, 0.03), dk)
        for k in (0.33, 0.67): b.box((p.x, p.y + h * k, zf + 0.1), (w, 0.035, 0.03), dk)
        window_dress(b, p, X, Z, w, h, 11 + sx, hexc('#b8432f')) if False else flower_box(b, V(p.x, p.y - 0.02, zf + 0.2), X, Z, w + 0.3, 11 + sx)
        for s2 in (-1, 1): b.round_box((p.x + s2 * (w / 2 + 0.24), p.y + h / 2, zf + 0.12), (0.36, h + 0.1, 0.06), 0.02, hexc('#b8432f'), 1); b.beam((p.x + s2 * (w / 2 + 0.1), p.y + 0.12, zf + 0.16), (p.x + s2 * (w / 2 + 0.38), p.y + h - 0.12, zf + 0.16), 0.02, 0.07, Cream)
        wall_lantern(b, V(sx * 1.9, 2.5, zf), X, Z)
    for sx in (-1, 1): arch(b, V(sx * 1.27, 1.95, hl + 0.14), (-sx, 0, 0), 1.2, 0.85, 0.1, 0.14, wood)
    b.round_box((0, 2.92, hl + 0.14), (3.3, 0.24, 0.34), 0.06, dk, 2); b.lathe((0, 2.6, hl + 0.2), [(0, 0), (.08, .06), (.12, .18), (.06, .26), (.14, .36)], Brass, 10)
    # the name's board
    b.round_box((0, 3.55, hl + 0.19), (3.6, 0.78, 0.1), 0.04, TealD, 2); b.box((0, 3.55, hl + 0.235), (3.3, 0.56, 0.03), Cream); frame(b, (0, 3.55, hl + 0.245), (1, 0, 0), (0, 0, 1), 3.42, 0.64, 0.035, 0.014, Brass)
    # the balcony over it
    by = 4.2; round_beam(b, V(-3.1, by, hl + 0.5), V(3.1, by, hl + 0.5), 0.1, 0.1, dk, 0.03)
    for k in range(4): b.round_box((0, by + 0.05, hl + 0.2 + k * 0.24), (6.0, 0.07, 0.225), 0.015, shade(lt, 0.05 * (k % 2)), 1)
    for x in (-2.8, -1.95, 1.95, 2.8): arch(b, V(x, by - 0.9, hl + 0.14), (0, 0, 1), 0.85, 0.88, 0.07, 0.09, wood)
    zb = hl + 1.08; baluster_run(b, (-3, 0, zb), (3, 0, zb), by + 0.12, 0.78, (0, 0, 1), [wood, light(wood, 0.06)], 0.24)
    for y, hh in ((by + 0.1, 0.09), (by + 0.95, 0.1)): b.round_box((0, y, zb), (6.1, hh, 0.13), 0.03, dk, 2)
    for sx in (-1, 1): baluster_run(b, (sx * 3, 0, hl + 0.2), (sx * 3, 0, zb - 0.05), by + 0.12, 0.78, (sx, 0, 0), [wood], 0.24); b.round_box((sx * 3, by + 0.95, hl + 0.6), (0.13, 0.1, 1.0), 0.03, dk, 2); post(b, (sx * 3, by, zb), 1.15, 0.08, dk); b.sphere((sx * 3, by + 1.22, zb), 0.09, Brass, 6, 10)
    for x in (-1.5, 1.5): flower_box(b, V(x, by + 0.93, zb + 0.18), X, Z, 2.3, int(20 + x))
    # its door and two little windows, the clock in the gable
    b.round_box((0, 5.2, zf), (1.1, 1.9, 0.16), 0.05, dk, 2)
    for k in range(4): b.box(((k - 1.5) * 0.22, 5.15, zf + 0.09), (0.21, 1.7, 0.05), shade(hexc('#b8432f'), -0.05 * (k % 2)))
    for sx in (-1, 1): b.round_box((sx * 1.9, 5.3, zf), (0.95, 0.95, 0.16), 0.05, wood, 2); b.box((sx * 1.9, 5.3, zf + 0.07), (0.75, 0.75, 0.04), P.Glass); b.box((sx * 1.9, 5.3, zf + 0.1), (0.75, 0.035, 0.03), dk); b.box((sx * 1.9, 5.3, zf + 0.1), (0.035, 0.75, 0.03), dk)
    for sx in (-1, 1): round_beam(b, V(sx * 2.7, 4.2, zf + 0.04), V(sx * (hw - 0.2), 5.9, zf + 0.04), 0.12, 0.18, dk, 0.04); round_beam(b, V(sx * (hw - 0.2), 3.1, zf + 0.04), V(sx * 3.3, 4.1, zf + 0.04), 0.12, 0.18, dk, 0.04)
    # both gables: boards with pointed ends, a clock or the arms, bargeboards, horns
    for sz in (-1, 1):
        z = sz * (hl + 0.16); N = 26
        for i in range(N):
            x = -hw + (i + 0.5) * 2 * hw / N; hh = 2 * hw / N * 0.48; t = lambda xx: Eaves - 0.2 + (Ridge - Eaves + 0.05) * (1 - abs(xx) / hw); lo = Eaves + 0.12 - (0.14 if i % 2 else 0.0); c = shade(P.Wood, (H(i, 4 + sz) - .5) * .2)
            if t(x) > lo + 0.1: b._emit([V(x - hh, lo + 0.08, z), V(x, lo - 0.05, z), V(x + hh, lo + 0.08, z), V(x + hh, t(x + hh), z), V(x - hh, t(x - hh), z)], [tuple(range(5))], c, False)
        zc = z + sz * 0.06
        if sz > 0:
            zlathe(b, (0, 7.15, zc), [(0.52, 0.04), (0.52, -0.1), (0.46, -0.12), (0.42, -0.08)] if False else [(0.52, 0.06), (0.52, -0.06)], dk, 24)
            with b.push((0, 7.15, zc), axis=(1, 0, 0), deg=90): b.lathe((0, 0, 0), [(0.56, -0.05), (0.56, 0.08), (0.46, 0.1), (0.44, 0.05), (0, 0.05)], Cream, 24)
            for k in range(12): a = math.tau * k / 12; b.beam((math.sin(a) * .4, 7.15 + math.cos(a) * .4, zc + .06), (math.sin(a) * .33, 7.15 + math.cos(a) * .33, zc + .06), .03, .02, P.Ink if hasattr(P, 'Ink') else dk)
            b.beam((0, 7.15, zc + .07), (0.0, 7.45, zc + .07), .035, .02, dk); b.beam((0, 7.15, zc + .07), (.2, 7.05, zc + .07), .04, .02, dk)
        else: shield(b, (0, 7.1, zc), (1, 0, 0), (0, 0, -1), 1.0, Teal)
    ov = 0.9
    for sx in (-1, 1):
        at = lambda u, t, sx=sx: V(sx * (hw + 0.9) * (1 - t), Eaves - 0.42 + (Ridge - Eaves + 0.42) * t, lerp3(-hl - ov, hl + ov, u if sx > 0 else 1 - u)); n = V(sx * (Ridge - Eaves + .42), hw + 0.9, 0).normalized()
        b.quad(at(0, 0), at(1, 0), at(1, 1), at(0, 1), lt); b.quad(*[at(u, t) + n * 0.12 for u, t in ((0, 0), (1, 0), (1, 1), (0, 1))], dark(RoofR, 0.3)); tiles(b, at, n, 'rooftiles', RoofR, 40 + sx, th=lambda t: 0.12)
        for k in range(11): zz = -hl - 0.5 + k * (2 * hl + 1.0) / 10; b.beam(V(sx * (hw + 0.8), Eaves - 0.44, zz), V(0.1 * sx, Ridge - 0.12, zz), 0.12, 0.16, wood)
        for sz in (-1, 1): e = V(sx * (hw + 0.9), Eaves - 0.42, sz * (hl + ov)); r = V(0, Ridge, sz * (hl + ov)); barge(b, e, r, n, Z * sz, RoofR, wood, 3, 8)
    ridge_caps(b, V(0, Ridge + 0.14, -hl - ov), V(0, Ridge + 0.14, hl + ov), dark(RoofR, 0.08), 9)
    for sz in (-1, 1): horns(b, V(0, Ridge + 0.25, sz * (hl + ov + 0.12)), 0.8, light(P.Wood, 0.15))
    # the turret over the wheel
    tz = 2.6; b.round_box((0, Ridge + 0.35, tz), (1.5, 1.2, 1.5), 0.05, P.Wood, 2)
    for (u, n) in ((X, Z), (Z, X)):
        for s in (-1, 1):
            for k in range(4): c = V(0, Ridge + 0.3 + k * 0.14, tz) + n * s * 0.77; b.stack.append(b.xf @ Matrix.Translation(c)); b.box((0, 0, 0), (0.9 if u.x else 0.05, 0.07, 0.9 if u.z else 0.05), dk); b.pop()
    apex = V(0, Ridge + 2.2, tz)
    for i, (sx, sz) in enumerate(((1, 0), (-1, 0), (0, 1), (0, -1))):
        n = V(sx, 0.7, sz).normalized(); e = 1.08; c0 = V(sx * e if sx else -e * sz, Ridge + 0.88, tz + (sz * e if sz else e * sx)); c1 = V(sx * e if sx else e * sz, Ridge + 0.88, tz + (sz * e if sz else -e * sx))
        def at(q, t, c0=c0, c1=c1): p = c0.lerp(c1, q); k = t * 0.95; f = 0.6 * k + 0.4 * k * k; return V(p.x * (1 - k), p.y + (apex.y - p.y) * f, tz + (p.z - tz) * (1 - k))
        tiles(b, at, n, 'rooftiles', RoofR, 50 + i, th=lambda t: 0.04)
        for k in range(4): b.quad(at(0, k / 4), at(1, k / 4), at(1, (k + 1) / 4), at(0, (k + 1) / 4), wood)
    weathercock(b, apex - Y * 0.08)
    # the bullwheel: a grooved iron rim, curved red spokes, a brass hub, on a banded post
    wy = Hang; di = hexc('#3e4049')
    b.round_box((0, 0.1, WheelZ), (0.85, 0.5, 0.85), 0.08, P.Stone, 2); b.cyl((0, 0.3, WheelZ), (0, wy - 0.2, WheelZ), 0.24, 0.21, dk, 14)
    for y in (0.5, 1.6, 2.7, 3.8): b.cyl((0, y, WheelZ), (0, y + 0.14, WheelZ), 0.265, 0.262, P.Iron, 14)
    b.lathe((0, wy, WheelZ), [(2.78, -0.1), (3.0, -0.13), (3.15, -0.12), (3.17, -0.08), (2.97, -0.03), (2.97, 0.03), (3.17, 0.08), (3.15, 0.12), (3.0, 0.13), (2.78, 0.1), (2.78, -0.1)], di, 40)
    for k in range(8):
        a = math.tau * k / 8; q = lambda r, da: V(math.cos(a + da) * r, wy, WheelZ + math.sin(a + da) * r)
        b.sweep([q(0.3, -0.1), q(1.0, 0.1), q(1.9, 0.09), q(2.82, 0.0)], [0.09, 0.07, 0.06, 0.09], [0.07, 0.05, 0.045, 0.06], hexc('#b8432f'), 8, 3)
    b.lathe((0, wy, WheelZ), [(0.5, -0.12), (0.52, -0.1), (0.52, 0.1), (0.42, 0.16), (0.26, 0.2), (0.24, 0.32), (0.12, 0.38)], Brass, 18); b.cyl((0, wy + 0.3, WheelZ), (0, Eaves, WheelZ), 0.16, 0.16, dk, 10)
    for z in (WheelZ, -0.8): b.round_box((0, Eaves + 0.1, z), (2 * hw, 0.32, 0.3), 0.06, dk, 2); b.beam((0, Eaves, z), (0, Ridge - 0.1, z), 0.2, 0.2, dk)
    for sx in (-1, 1): lantern(b, V(sx * 1.4, Eaves - 0.05, -0.8))
    # the mouth: a sawn balustrade across the platform's end, a striped valance under the beam
    baluster_run(b, (-1.6, 0, -hl + 0.1), (1.6, 0, -hl + 0.1), 0.05, 0.86, (0, 0, 1), [Teal, light(Teal, 0.08)], 0.27)
    for y in (0.06, 0.95): b.round_box((0, y, -hl + 0.1), (3.4, 0.1, 0.14), 0.03, dk, 2)
    for sx in (-1, 1): post(b, (sx * 1.68, 0, -hl + 0.1), 1.15, 0.09, dk); b.sphere((sx * 1.68, 1.22, -hl + 0.1), 0.09, Brass, 6, 10)
    valance(b, (-hw + 0.2, Eaves - 0.16, -hl - 0.18), (hw - 0.2, Eaves - 0.16, -hl - 0.18), (0, 0, -1), 0.42, 0.42, Teal, Cream)
    # the bell
    B = V(1.25, 0, hl - 1.05); post(b, (B.x, 0, B.z + 0.45), 2.45, 0.09, dk); b.sphere((B.x, 2.52, B.z + 0.45), 0.08, Brass, 6, 10)
    b.sweep([V(B.x, 1.9, B.z + 0.4), V(B.x, 2.25, B.z + 0.32), V(B.x, 2.4, B.z + 0.1), V(B.x, 2.4, B.z - 0.12)], [0.03] * 4, [0.03] * 4, P.Iron, 6); scroll(b, V(B.x, 2.22, B.z + 0.2), -Z, Y, 0.1, 0.02, -1, 1.3, 0.014, P.Iron)
    b.lathe((B.x, 1.95, B.z), [(0.21, 0), (0.2, 0.03), (0.15, 0.1), (0.13, 0.25), (0.08, 0.32), (0.03, 0.35), (0.03, 0.43)], Brass, 16); b.sphere((B.x, 1.95, B.z), 0.045, P.Iron, 5, 8); b.cyl((B.x, 1.95, B.z), (B.x, 1.35, B.z), 0.012, 0.012, hexc('#d8c08a'), 5)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('CableLook', (14, 14, 9), (0.55, 0.52, 0.45), 'Grass'); b = FB()
    if VIEW in ('cabin', 'back'): cabin(b, 1 if VIEW == 'cabin' else -1); b.stack.append(b.xf @ Matrix.Translation((0, Hang, 0))); carriage_top(b); b.pop()
    elif VIEW == 'tower': tower(b, 12)
    else: station(b, False)
    b.build('cable', 0); print(VIEW, sum(len(f) - 2 for f in b.f), 'triangles')
    for o in sc.collection.objects:
        if o.type == 'MESH' and (o.name == 'Grass' or o.name.startswith('Ground')): o.location.z = {'station': -1.3, 'mouth': -1.3, 'hall': -1.3}.get(VIEW, -0.5)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'cabin': ((0, 0, 1.9), (6.4, 6.2, 2.9), 42), 'back': ((0, 0, 1.5), (4.2, -5.0, 2.6), 42), 'tower': ((0, 0, 7), (9, 13, 5), 30), 'station': ((0, -5, 3.9), (9.5, -21, 3.2), 32), 'mouth': ((0, 4, 3.6), (-11, 19, 5), 32), 'hall': ((0.4, -3, 2.8), (-1.5, 5.6, 2.2), 20)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
