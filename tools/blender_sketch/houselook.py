# The richer look of houses (game metres, y up, front -Z), laid over house.py's walls and roof: roofs of real tiles in
# courses (clay, slate, shingles, thatch), ridge caps, carved bargeboards with a finial, rafter tails under the eaves, a
# foot of field stones, quoins, bare brick where the plaster came off, pegged timbers and joist ends, leaded windows with
# curtains, planked shutters and full flower boxes, a tiled hood and a lantern at the door, climbing roses, moss, a
# chimney of stones with pots, dormers, a weathercock. Ports to Scripts/Building/BuildingMesher.Tiles.cs, .Dress.cs and
# .Growth.cs, function by function.
# Renders without Blender's window:
#   blender -b --factory-startup --python tools/blender_sketch/houselook.py -- out.png <view: front|roof|door|thatch> 64 1280 720
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'house.py').read().rsplit("if not globals().get('SNOW_ONLY')", 1)[0])

def lerp3(a, b, t): return a + (b - a) * t
def fan(b, ps, col):
    for i in range(1, len(ps) - 1): b.tri(ps[0], ps[i], ps[i + 1], col)
def th_at(t): return RoofTh + bump(t)

# ------------------------------------------------------------------ tiles (BuildingMesher.Tiles.cs)

Moss = hexc('#7d9a46'); MossD = hexc('#5c7a3c'); MossL = hexc('#a3b758')
# width, exposed length (m), thickness of its lip, how unruly
KINDS = {'rooftiles': (0.36, 0.36, 0.055, 0.5), 'slate': (0.42, 0.34, 0.035, 0.8), 'shingles': (0.3, 0.42, 0.045, 1.3), 'thatch': (0.24, 1.25, 0.11, 1.6)}

def tile_colour(col, kind, seed, k, t, p):
    """Every tile a shade of its own; a few bleached, a few dark; mossy ones in patches, more of them low on the roof."""
    h1, h2, h3 = H(seed, k), H(seed + 1, k), H(seed + 2, k)
    c = shade(col, (h1 - 0.5) * (0.26 if kind != 'thatch' else 0.16))
    c = mix(c, hexc('#e8b06a') if kind == 'rooftiles' else hexc('#c9b48c') if kind == 'shingles' else hexc('#8fa3b8') if kind == 'slate' else hexc('#f0d890'), 0.2 * h2)
    if h3 < 0.07: c = dark(c, 0.22)
    m = vnoise2(p.x / 1.7 + p.y, p.z / 1.7 - p.y, seed + 5)
    if m > 0.62 + 0.3 * t: c = mix(c, MossD if h2 < 0.5 else Moss, 0.35 + 0.4 * h1)
    return dark(c, 0.1 * (1 - t))

def vnoise2(x, z, seed):
    ix, iz = math.floor(x), math.floor(z); fx, fz = x - ix, z - iz
    fx, fz = fx * fx * (3 - 2 * fx), fz * fz * (3 - 2 * fz); k = (seed * 7919) & 0xffff
    a, b_, c, d = H(ix + k, iz), H(ix + 1 + k, iz), H(ix + k, iz + 1), H(ix + 1 + k, iz + 1)
    return (a + (b_ - a) * fx) * (1 - fz) + (c + (d - c) * fx) * fz

def tiles(b, at, n, kind, col, seed, th=th_at):
    """A slope laid in courses from the eave up: at(u, t) its underside, n its normal, th(t) how thick the roof is."""
    w, h, lip, wild = KINDS[kind]
    slope = (at(0.5, 1) - at(0.5, 0)).length
    R = max(1, round(slope / h)); over = 0.07 / slope
    for r in range(R):
        t0, t1 = r / R, (r + 1) / R
        wide = (at(1, t0) - at(0, t0)).length
        cnt = max(1, round(wide / w))
        # the joints of this course, every other one half a tile over; shingles and straw of all widths
        cuts = [(i + (0.5 if r & 1 else 0) + (H(seed + r * 13, i) - 0.5) * 0.45 * (wild if kind != 'rooftiles' else 0)) / cnt for i in range(0 if r & 1 else 1, cnt)]
        cuts = [0.0] + [c for c in cuts if 0.25 / cnt < c < 1 - 0.25 / cnt] + [1.0]
        for i in range(len(cuts) - 1):
            u0, u1 = cuts[i], cuts[i + 1]; k = r * 97 + i
            j = lambda q: (H(seed + 7, k * 5 + q) - 0.5) * wild
            low = t0 - over * (1.6 if kind == 'thatch' and r == 0 else 1)
            l0 = th(max(0, t0)) + lip * (1 + 0.35 * j(0)) + (0.05 if kind == 'thatch' and r == 0 else 0); l1 = th(t1) + 0.012
            P_ = lambda x, y: at(u0 + (u1 - u0) * x, low + (t1 - low) * y) + n * (l0 + (l1 - l0) * y)
            c = tile_colour(col, kind, seed, k, t0, P_(0.5, 0))
            if kind == 'rooftiles': out = [(0.985, 0.34), (0.74, 0.07), (0.26, 0.07), (0.015, 0.34)]
            elif kind == 'slate': out = [(0.985, 0.12 + 0.06 * j(1)), (0.9, 0.02), (0.12, 0.02 + 0.05 * j(2)), (0.015, 0.14)]
            elif kind == 'shingles': out = [(0.97, 0.05 + 0.1 * abs(j(1))), (0.03, 0.05 + 0.1 * abs(j(2)))]
            else: out = [(1.0, 0.07 + 0.05 * j(1)), (0.55 + 0.2 * j(2), 0.0), (0.0, 0.07 + 0.05 * j(3))]
            ring = [P_(x, y) for (x, y) in out]
            fan(b, [P_(0.0, 1.0), P_(1.0, 1.0)] + ring, c)
            # its lip, down to the course below
            d = dark(c, 0.3); drop = lip * 1.15 + (0.12 if kind == 'thatch' and r == 0 else 0)
            for q in range(len(ring) - 1):
                p0, p1 = ring[q], ring[q + 1]
                fan(b, [p0, p1, p1 - n * drop, p0 - n * drop], d)

def ridge_caps(b, r0, r1, col, seed, r=0.2):
    """Half round tiles along the ridge, each over the next."""
    ln = (r1 - r0).length; cnt = max(1, round(ln / 0.46)); d = (r1 - r0) / ln; up = V(0, 1, 0); sd = d.cross(up).normalized()
    for i in range(cnt):
        a = r0 + d * (ln * i / cnt - 0.03); e = r0 + d * (ln * (i + 1) / cnt + 0.05)
        c = shade(col, (H(seed, i) - 0.5) * 0.22); ra, re = r * 1.12, r * 0.94
        A = []; E_ = []
        for j in range(6):
            t = -0.18 + math.pi * 1.0 * j / 5 + 0.36 * j / 5
            q = sd * math.cos(t) + up * math.sin(t); A.append(a + q * ra); E_.append(e + q * re)
        for j in range(5): fan(b, [A[j], A[j + 1], E_[j + 1], E_[j]], shade(c, 0.06 * (2 - abs(j - 2))))
        for (R_, f) in ((A, 0.25), (E_, 0.3)):
            for j in range(5): fan(b, [R_[j], R_[j + 1], (R_[j + 1] - (a if R_ is A else e)) * 0.8 + (a if R_ is A else e), (R_[j] - (a if R_ is A else e)) * 0.8 + (a if R_ is A else e)], dark(c, f))
    return

def straw_ridge(b, r0, r1, S_, drop, col, seed):
    """The saddle on a thatched ridge: a thick block of straw cut in points down both slopes, held by hazel rods."""
    ln = (r1 - r0).length; d = (r1 - r0) / ln; cnt = max(2, round(ln / 0.42)); c0 = light(col, 0.08)
    for sd in (-1, 1):
        dn = V(0, -drop, sd * S_).normalized(); n = V(0, S_, sd * drop).normalized()
        if abs(d.z) > 0.5: dn = V(sd * S_, -drop, 0).normalized(); n = V(sd * drop, S_, 0).normalized()
        off = n * (th_at(0.92) + 0.1)
        for i in range(cnt):
            u0, u1 = i / cnt, (i + 1) / cnt; a = r0 + d * ln * u0; e = r0 + d * ln * u1; m = (a + e) / 2
            c = shade(c0, (H(seed, i * 2 + sd) - 0.5) * 0.12)
            topa, tope = a + V(0, 0.52, 0), e + V(0, 0.52, 0)
            A, E_, M_ = a + dn * 0.5 + off, e + dn * 0.5 + off, m + dn * 0.78 + off
            fan(b, [topa, tope, E_, M_, A], c)
            for (p, q) in ((A, M_), (M_, E_)): fan(b, [p, q, q - n * 0.1, p - n * 0.1], dark(c, 0.28))
        rod = hexc('#8a6238')
        for y in (0.16, 0.42): b.limb([r0 + dn * y + off + n * 0.02, r1 + dn * y + off + n * 0.02], [0.022, 0.022], rod, 4)
        for i in range(cnt):
            a = r0 + d * ln * i / cnt; e = r0 + d * ln * (i + 1) / cnt
            if i & 1: a, e = e, a
            b.limb([a + dn * 0.16 + off + n * 0.025, e + dn * 0.42 + off + n * 0.025], [0.018, 0.018], rod, 4)

def barge(b, e, r, n, out, col, trim, seed, nt=8):
    """A gable's edge: the roof's own end, and over it a board that follows it up from the eave (e) to the ridge (r), its lower
    edge carved in scallops. n: the slope's normal, out: away from the house."""
    P_ = lambda t, y, o: e.lerp(r, t) + n * y + out * o
    for i in range(nt):
        t0, t1 = i / nt, (i + 1) / nt
        fan(b, [P_(t0, 0.05, 0.02), P_(t1, 0.05, 0.02), P_(t1, th_at(t1) + 0.05, 0.02), P_(t0, th_at(t0) + 0.05, 0.02)], dark(col, 0.3))
        lo, hi, o = -0.13, 0.17, 0.1
        fan(b, [P_(t0, lo, o), P_(t1, lo, o), P_(t1, hi, o), P_(t0, hi, o)], trim)
        fan(b, [P_(t0, hi, 0.0), P_(t1, hi, 0.0), P_(t1, hi, o), P_(t0, hi, o)], light(trim, 0.12))
        fan(b, [P_(t0, lo, -0.02), P_(t1, lo, -0.02), P_(t1, lo, o), P_(t0, lo, o)], dark(trim, 0.25))
    ln = (r - e).length; cnt = round(ln / 0.27)
    for i in range(cnt):
        t = (i + 0.5) / cnt; hw = 0.46 / cnt; c = dark(trim, 0.08)
        ps = [P_(t - hw, -0.12, 0.085), P_(t + hw, -0.12, 0.085), P_(t + hw * 0.72, -0.21, 0.085), P_(t, -0.25, 0.085), P_(t - hw * 0.72, -0.21, 0.085)]
        fan(b, ps, c)

def finial(b, p, col):
    """A turned post where two bargeboards meet: a ball over it, a drop under it."""
    b.turned(p, [(0.0, -0.62), (0.07, -0.52), (0.045, -0.42), (0.085, -0.3), (0.085, 0.42), (0.05, 0.5), (0.11, 0.62), (0.075, 0.74), (0.0, 0.92)], col, 6, 3)

def rafter_tails(b, at, n, ln, col, seed):
    cnt = max(2, round(ln / 0.62))
    for i in range(cnt):
        u = (i + 0.5) / cnt
        b.beam(at(u, 0.015) - n * 0.07, at(u, 0.2) - n * 0.07, 0.1, 0.14, shade(col, (H(seed, i) - 0.5) * 0.12))

# ------------------------------------------------------------------ stones and bricks (BuildingMesher.Dress.cs)

Greys = [hexc('#a49c90'), hexc('#8f8a84'), hexc('#b5aa98'), hexc('#99907f'), hexc('#7f7d7c')]
def pillow(b, o, u, v, n, w, h, d, col, seed, ch=0.03, jit=0.02):
    """A stone or a brick on a face: its outline on the face at o (u by v, w by h), its front inset by ch and d out."""
    j = lambda k: (H(seed, 40 + k) - 0.5) * 2 * jit
    B = [o + u * (x + j(i)) + v * (y + j(i + 4)) for i, (x, y) in enumerate(((0, 0), (w, 0), (w, h), (0, h)))]
    F = [o + u * (x + j(i)) + v * (y + j(i + 4)) + n * d * (0.8 + 0.4 * H(seed, 50 + i)) for i, (x, y) in enumerate(((ch, ch), (w - ch, ch), (w - ch, h - ch), (ch, h - ch)))]
    fan(b, F, col)
    for i, f in enumerate((-0.22, -0.06, 0.12, -0.1)): fan(b, [B[i], B[(i + 1) % 4], F[(i + 1) % 4], F[i]], shade(col, f))

def stone_run(b, at, s0, s1, rows, seed, d=0.1, wmin=0.26, wmax=0.6, cols=Greys, moss=0.3):
    """Field stones along a wall: at(s) = (point on its face at height 0, along, out); rows: heights where a course begins."""
    for r in range(len(rows) - 1):
        y0, y1 = rows[r], rows[r + 1]; s = s0; k = 0
        while s < s1 - 0.02:
            w = wmin + (wmax - wmin) * H(seed + r * 31, k)
            if s1 - (s + w) < wmin * 0.8: w = s1 - s
            p, u, n = at(s); sd = seed + r * 71 + k * 3
            c = shade(cols[int(H(sd, 1) * len(cols)) % len(cols)], (H(sd, 2) - 0.5) * 0.12)
            if H(sd, 3) < moss: c = mix(c, MossD, 0.3 + 0.25 * H(sd, 4))
            pillow(b, p + V(0, y0 + 0.012, 0) + u * (s - s) + u * 0.012, u, V(0, 1, 0), n, w - 0.024, y1 - y0 - 0.024, d * (0.8 + 0.5 * H(sd, 5)), c, sd, 0.045)
            s += w; k += 1

def quoins(b, v, ox, oz, y0, y1, seed, cols=Greys):
    """Stones up an outside corner, long and short by turns: v the corner of the wall's faces, (ox, oz) outwards."""
    y = y0; k = 0
    while y < y1 - 0.1:
        h = min(0.3 + 0.08 * H(seed, k), y1 - y)
        if y1 - (y + h) < 0.12: h = y1 - y
        a, c = (0.5, 0.3) if k & 1 else (0.3, 0.5); out = 0.05
        col = shade(cols[int(H(seed, k + 9) * len(cols)) % len(cols)], (H(seed, k + 20) - 0.5) * 0.1)
        b.round_box(v + V(ox * (out - a / 2), y + h / 2, oz * (out - c / 2)), (a, h - 0.02, c), 0.035, col, 1)
        y += h; k += 1

BrickC = [hexc('#b5654a'), hexc('#a2553f'), hexc('#c47a58'), hexc('#8f4c3c')]
def bare_brick(b, at, s, y, seed):
    """Where the plaster came off: a few courses of brick, and the plaster's broken edge."""
    p, u, n = at(0); rows = 4 + int(H(seed, 1) * 3); bw, bh = 0.23, 0.085
    rim = []
    for r in range(rows):
        q = (r + 0.5) / rows; half = (0.24 + 0.34 * math.sin(math.pi * min(1, q * 0.8 + 0.12))) * (0.8 + 0.4 * H(seed, r + 3))
        c0 = s + (H(seed, r + 30) - 0.5) * 0.1
        a, e = c0 - half, c0 + half; x = a + (0.0 if r & 1 else -bw * 0.5); yy = y + r * bh
        rim.append((a - 0.045, e + 0.045, yy))
        while x < e - 0.03:
            x0, x1 = max(x, a), min(x + bw, e)
            if x1 - x0 > 0.05: pillow(b, p + u * (x0 + 0.006) + V(0, yy + 0.005, 0) + n * 0.004, u, V(0, 1, 0), n, x1 - x0 - 0.012, bh - 0.012, 0.018, BrickC[int(H(seed + r * 11, int(x * 40) + 99) * 4) % 4], seed + r * 7 + int(x * 50), 0.008, 0.004)
            x += bw
    # (the mortar behind the bricks, a dark uneven patch)
    for r in range(rows):
        a, e, yy = rim[r]; a1, e1, _ = rim[min(r + 1, rows - 1)]
        fan(b, [p + u * a + V(0, yy, 0) + n * 0.003, p + u * e + V(0, yy, 0) + n * 0.003, p + u * e1 + V(0, yy + bh, 0) + n * 0.003, p + u * a1 + V(0, yy + bh, 0) + n * 0.003], hexc('#cbb594'))

# ------------------------------------------------------------------ openings

GlassL = hexc('#cfeaf2'); GlassD = hexc('#6fa3bb'); Lead = hexc('#4a4640'); Curtain = [hexc('#f2e3cf'), hexc('#d98a7c'), hexc('#8fb4c0'), hexc('#e3bd6a')]
def window_dress(b, p, u, n, w, h, seed, shutter, flowers=True):
    """A window's outside, p its sill's middle on the wall's face: leaded panes, curtains, planked shutters with a carved
    hole, a box running over with flowers."""
    up = V(0, 1, 0); q = lambda x, y, o: p + u * x + up * y + n * o
    g = -0.09   # (the glass lies in the wall)
    # panes: lighter towards the top, a glint across
    fan(b, [q(-w / 2, 0, g), q(w / 2, 0, g), q(w / 2, h / 2, g), q(-w / 2, h / 2, g)], GlassD)
    fan(b, [q(-w / 2, h / 2, g), q(w / 2, h / 2, g), q(w / 2, h, g), q(-w / 2, h, g)], mix(GlassD, GlassL, 0.4))
    cc = Curtain[int(H(seed, 1) * 4) % 4]
    for sd in (-1, 1):
        fan(b, [q(sd * w / 2, h, g + 0.004), q(sd * w * 0.1, h, g + 0.004), q(sd * w * 0.2, h * 0.62, g + 0.004), q(sd * w * 0.36, h * 0.3, g + 0.004), q(sd * w / 2, h * 0.24, g + 0.004)], cc)
        fan(b, [q(sd * w * 0.38, h * 0.34, g + 0.007), q(sd * w / 2, h * 0.3, g + 0.007), q(sd * w / 2, h * 0.24, g + 0.007), q(sd * w * 0.36, h * 0.26, g + 0.007)], dark(cc, 0.2))
    # the lead: diamonds
    cell = w / 3
    for sd in (-1, 1):
        for i in range(-3, 6):
            pts = []
            for (x, y) in ((-w / 2 + i * cell, 0), (-w / 2 + i * cell + h / 1.25, h)):
                pts.append((x, y))
            (x0, y0), (x1, y1) = pts
            # clip to the pane
            def cut(x0, y0, x1, y1):
                for lim, sg in ((-w / 2, 1), (w / 2, -1)):
                    d0, d1 = (x0 - lim) * sg, (x1 - lim) * sg
                    if d0 < 0 and d1 < 0: return None
                    if d0 < 0: t = d0 / (d0 - d1); x0, y0 = lim, y0 + (y1 - y0) * t
                    elif d1 < 0: t = d0 / (d0 - d1); x1, y1 = lim, y0 + (y1 - y0) * t
                return x0, y0, x1, y1
            got = cut(x0, y0, x1, y1)
            if not got or (got[3] - got[1]) < 0.05: continue
            x0, y0, x1, y1 = got; dx, dy = (y1 - y0), -(x1 - x0); l = math.hypot(dx, dy); dx, dy = dx / l * 0.008, dy / l * 0.008
            fan(b, [q(sd * (x0 - dx), y0 - dy, g + 0.01), q(sd * (x0 + dx), y0 + dy, g + 0.01), q(sd * (x1 + dx), y1 + dy, g + 0.01), q(sd * (x1 - dx), y1 - dy, g + 0.01)], Lead)
    # shutters: three planks, two battens, a carved diamond, hinges
    if shutter:
        sw = w * 0.52
        for sd in (-1, 1):
            c0 = sd * (w / 2 + 0.14 + sw / 2)
            for i in range(3):
                x = c0 + (i - 1) * sw / 3
                box3(b, q(x, h / 2 + 0.02, 0.115), u, n, sw / 3 - 0.012, h - 0.06 + (0.0 if i == 1 else -0.05), 0.04, shade(shutter, (H(seed, 10 + i + sd) - 0.5) * 0.14))
            for y in (0.2, 0.8): box3(b, q(c0, h * y, 0.145), u, n, sw * 0.94, 0.07, 0.03, dark(shutter, 0.18))
            z = 0.139; r = 0.075
            fan(b, [q(c0, h / 2 - r, z), q(c0 + r * 0.7, h / 2, z), q(c0, h / 2 + r, z), q(c0 - r * 0.7, h / 2, z)], dark(shutter, 0.55))
            for y in (0.2, 0.8): box3(b, q(sd * (w / 2 + 0.17), h * y, 0.165), u, n, 0.1, 0.035, 0.012, P.DarkIron)
    if flowers: flower_box(b, q(0, -0.14, 0.2), u, n, w + 0.24, seed)

def box3(b, c, u, n, w, h, d, col):
    m = Matrix.Translation(c) @ Matrix((u, V(0, 1, 0), n)).transposed().to_4x4()
    b.stack.append(b.xf @ m); b.box((0, 0, 0), (w, h, d), col); b.pop()

FlowerC = [hexc('#f08fb0'), hexc('#e2543f'), hexc('#f6c84c'), hexc('#fbf7ee'), hexc('#a77be0'), hexc('#f79a4a')]
LeafC = [hexc('#4f9440'), hexc('#6cb04e'), hexc('#3c7c3c'), hexc('#86bf58')]
def flower_box(b, p, u, n, w, seed):
    """A box of planks, leaves in heaps over its rim, flowers of two kinds, tendrils down its front."""
    up = V(0, 1, 0); q = lambda x, y, o: p + u * x + up * y + n * o
    for y, d in ((-0.19, 0.26), (-0.07, 0.29)): box3(b, q(0, y, 0), u, n, w * (0.94 if y < -0.1 else 1), 0.115, d, shade(P.Wood, -0.08 if y < -0.1 else 0.04))
    for sd in (-1, 1): box3(b, q(sd * w * 0.36, -0.13, 0.15), u, n, 0.07, 0.25, 0.025, P.WoodDark)
    m = 5; f0 = int(H(seed, 61) * 6)
    for i in range(m):
        x = (i / (m - 1) - 0.5) * (w - 0.18); r = 0.12 + 0.05 * H(seed, 70 + i)
        b.lump(q(x, 0.03 + 0.03 * H(seed, 80 + i), 0.03), (r * 1.25, r, r * 1.1), LeafC[int(H(seed, 90 + i) * 4) % 4], seed + i, 0, 0.3)
    for i in range(9):
        x = (H(seed, 100 + i) - 0.5) * (w - 0.1); y = 0.1 + 0.11 * H(seed, 110 + i); o = 0.02 + 0.14 * H(seed, 120 + i)
        flower(b, q(x, y, o), (n * 0.8 + up).normalized(), 0.075 + 0.03 * H(seed, 130 + i), FlowerC[(f0 + (i % 2) * 2) % 6], seed + i)
    for i in range(4):
        x = (i / 3 - 0.5) * (w - 0.16) + (H(seed, 140 + i) - 0.5) * 0.08; ln = 0.18 + 0.26 * H(seed, 150 + i)
        for k in range(int(ln / 0.075)): leaf(b, q(x + 0.03 * (-1) ** k, -0.02 - k * 0.075, 0.18 + 0.01 * k), u * (-1) ** k * 0.7 - up, n, 0.09, LeafC[(i + k) % 4])

def flower(b, p, ax, r, col, seed):
    """Five petals and a heart, looking along ax."""
    x = ax.cross(V(0, 1, 0) if abs(ax.y) < 0.9 else V(1, 0, 0)).normalized(); y = ax.cross(x)
    D = lambda a: x * math.cos(a) + y * math.sin(a)
    for i in range(5):
        a = math.tau * i / 5 + seed; fan(b, [p, p + D(a - 0.5) * r * 0.75 + ax * r * 0.15, p + D(a) * r + ax * r * 0.32, p + D(a + 0.5) * r * 0.75 + ax * r * 0.15], shade(col, 0.05 if i & 1 else -0.03))
    h = p + ax * r * 0.3
    for i in range(4): b.tri(h, p + D(math.tau * i / 4) * r * 0.3 + ax * 0.02, p + D(math.tau * (i + 1) / 4) * r * 0.3 + ax * 0.02, hexc('#f2c14e') if col != hexc('#f6c84c') else hexc('#b5652f'))

def leaf(b, p, way, n, ln, col):
    """A folded leaf from p along way, lying on a face that looks along n."""
    way = way.normalized(); sd = way.cross(n).normalized(); m = p + way * ln * 0.45 - n * 0.0; tip = p + way * ln + n * ln * 0.1
    b.tri(p, m + sd * ln * 0.38 + n * ln * 0.2, tip, col); b.tri(p, tip, m - sd * ln * 0.38 + n * ln * 0.2, dark(col, 0.12))

def door_dress(b, p, u, n, w, h, seed, leafc, roofc, kind='rooftiles', lantern=True):
    """A door's outside, p its threshold's middle on the wall's face: a leaf of planks with strap hinges and a ring, a tiled hood on
    carved brackets, a lantern beside it."""
    up = V(0, 1, 0); q = lambda x, y, o: p + u * x + up * y + n * o
    for i in range(4):
        x = (i - 1.5) * w / 4; box3(b, q(x, h / 2, -0.07), u, n, w / 4 - 0.012, h - 0.02, 0.05, shade(leafc, (H(seed, i) - 0.5) * 0.16))
    for y in (0.3, h - 0.4):
        box3(b, q(-w * 0.12, y, -0.035), u, n, w * 0.72, 0.075, 0.02, P.DarkIron)
        fan(b, [q(w * 0.24, y - 0.09, -0.024), q(w * 0.36, y, -0.024), q(w * 0.24, y + 0.09, -0.024), q(w * 0.28, y, -0.024)], P.DarkIron)
        for x in (-0.4, -0.2, 0.0, 0.18): b.lump(q(x * w, y, -0.02), (0.022, 0.022, 0.014), hexc('#6a6c76'), 3, 0, 0)
    ring = [q(w * 0.33 + 0.06 * math.cos(a), h * 0.46 - 0.05 + 0.06 * math.sin(a), 0.0) for a in [math.tau * i / 8 for i in range(9)]]
    b.limb(ring, [0.012] * 9, P.Gold, 4); b.lump(q(w * 0.33, h * 0.46 + 0.02, -0.02), (0.03, 0.03, 0.025), P.Gold, 5, 0, 0)
    # the hood: two slopes over the door, on brackets
    W = w / 2 + 0.36; y0 = h + 0.26; rise = 0.42; out = 0.72; c = P.Wood
    for sd in (-1, 1):
        x = sd * (w / 2 + 0.2)
        b.beam(q(x, y0 - 0.02, 0.0), q(x, y0 - 0.02, out - 0.06), 0.1, 0.11, c)
        b.limb([q(x, y0 - 0.55, 0.03), q(x, y0 - 0.28, 0.14), q(x, y0 - 0.06, out - 0.2)], [0.05, 0.055, 0.045], c, 5)
        b.beam(q(x, y0 - 0.62, 0.05), q(x, y0 + 0.02, 0.05), 0.11, 0.08, c)
        e0, e1 = (q(sd * W, y0 - 0.06, 0.0), q(sd * W, y0 - 0.06, out)); r0, r1 = q(0, y0 + rise, 0.0), q(0, y0 + rise, out)
        at = lambda a, t: (e0.lerp(e1, a)).lerp(r0.lerp(r1, a), t)
        nn = (e1 - e0).cross(r0 - e0).normalized(); nn = nn if nn.y > 0 else -nn
        fan(b, [e0, e1, r1, r0], dark(c, 0.2)); fan(b, [e0 + nn * 0.05, e1 + nn * 0.05, r1 + nn * 0.05, r0 + nn * 0.05], dark(roofc, 0.3))
        tiles(b, at, nn, kind, roofc, seed + sd, lambda t: 0.05)
        b.beam(e1 + nn * 0.0 + n * 0.02, r1 + n * 0.02, 0.05, 0.13, P.WoodDark)
    fan(b, [q(-W + 0.12, y0, out - 0.05), q(W - 0.12, y0, out - 0.05), q(0, y0 + rise - 0.05, out - 0.05)], hexc('#ead9b8'))
    b.beam(q(0, y0 - 0.02, out - 0.03), q(0, y0 + rise, out - 0.03), 0.08, 0.05, P.WoodDark); b.beam(q(-W + 0.08, y0, out - 0.03), q(W - 0.08, y0, out - 0.03), 0.05, 0.1, P.WoodDark)
    ridge_caps(b, q(0, y0 + rise + 0.06, -0.02), q(0, y0 + rise + 0.06, out + 0.02), dark(roofc, 0.1), seed, 0.1)
    if lantern: wall_lantern(b, q(w / 2 + 0.42, h * 0.86, 0.0), u, n)

def wall_lantern(b, p, u, n):
    up = V(0, 1, 0); q = lambda x, y, o: p + u * x + up * y + n * o; I = P.DarkIron
    box3(b, q(0, 0.06, 0.015), u, n, 0.09, 0.26, 0.03, I)
    b.limb([q(0, 0.14, 0.02), q(0, 0.24, 0.12), q(0, 0.22, 0.24), q(0, 0.16, 0.26)], [0.014, 0.014, 0.014, 0.012], I, 4)
    c = q(0, -0.02, 0.26)
    b.turned(c, [(0.0, 0.19), (0.03, 0.15), (0.11, 0.09), (0.085, 0.08)], I, 6, 1)
    b.turned(c, [(0.075, 0.08), (0.055, -0.1)], hexc('#ffd987'), 6, 2)
    b.turned(c, [(0.075, -0.1), (0.06, -0.13), (0.0, -0.17)], I, 6, 3)
    for i in range(6): a = math.tau * i / 6; d = u * math.cos(a) + n * math.sin(a); b.limb([c + d * 0.082 + up * 0.08, c + d * 0.062 - up * 0.1], [0.008, 0.008], I, 3)

# ------------------------------------------------------------------ what grows on it (BuildingMesher.Growth.cs)

Rose = [hexc('#f3a0b4'), hexc('#fbe9e2'), hexc('#e0546a')]
def vine(b, at, s, lean, y1, seed, clear, bloom=0.16, full=1.0):
    """A climber from the ground at s along a wall up to y1: a stem that forks, leaves thick over it, roses. clear(s, y): may it grow
    here (not over a window)?"""
    k = 0
    def shoot(s, y, ds, dy, r, steps, sd):
        nonlocal k
        path = []; rad = []
        for i in range(steps):
            p, u, n = at(s)
            if not clear(s, y) or y > y1: break
            path.append(p + V(0, y, 0) + n * (0.05 + 0.03 * H(sd, i))); rad.append(max(0.008, r * (1 - 0.8 * i / steps)))
            # leaves round this point
            m = int((5 + 5 * H(sd, i + 50)) * full * (1 - 0.45 * max(0, y / y1) ** 2))
            for j in range(m):
                k += 1; a = math.tau * H(seed, k * 4); rr = 0.08 + 0.24 * H(seed, k * 4 + 1)
                ls, ly = s + math.cos(a) * rr, y + math.sin(a) * rr
                if ly < 0.05 or not clear(ls, ly): continue
                q, u2, n2 = at(ls); q = q + V(0, ly, 0) + n2 * (0.07 + 0.1 * H(seed, k * 4 + 2))
                if H(seed, k * 4 + 3) < bloom and y > 0.5: flower(b, q + n2 * 0.05, (n2 + V(0, 0.35, 0)).normalized(), 0.085, Rose[int(H(seed, 77) * 3) % 3], k)
                else: leaf(b, q, u2 * math.cos(a + 1.3) + V(0, math.sin(a + 1.3) - 0.5, 0), n2, 0.17 + 0.07 * H(seed, k), LeafC[int(H(seed, k * 7) * 4) % 4])
            if i in (3, 6, 9) and r > 0.02: shoot(s, y, ds + (0.2 if H(sd, i) < 0.5 else -0.2), dy * 0.8, r * 0.6, steps - i, sd + i * 17 + 1)
            s += ds + (H(sd, i + 100) - 0.5) * 0.16; y += dy
        if len(path) > 1: b.limb(path, rad, hexc('#7a5a3c'), 4)
    shoot(s, -0.05, lean, 0.3, 0.045, 16, seed)

def moss_tuft(b, p, n, r, seed):
    b.lump(p, (r * 1.2, r * 0.45, r), [Moss, MossD, MossL][int(H(seed, 5) * 3) % 3], seed, 0, 0.3)

def chimney2(b, foot, height, seed):
    """A stack of field stones that narrows once, a slab, two clay pots."""
    x, y, z = foot; half = [0.43, 0.36]; split = height * 0.55
    b.box(V(x, y + height / 2, z), (0.72, height, 0.72), hexc('#8b8175'))
    for part, (a0, a1) in enumerate(((0.0, split), (split, height - 0.1))):
        hw = half[part]; b.box(V(x, y + (a0 + a1) / 2, z), (hw * 2 - 0.04, a1 - a0, hw * 2 - 0.04), hexc('#8b8175'))
        rows = [a0 + (a1 - a0) * i / max(1, round((a1 - a0) / 0.25)) for i in range(max(1, round((a1 - a0) / 0.25)) + 1)]
        for f in range(4):
            c, s_ = [(0, -1), (1, 0), (0, 1), (-1, 0)][f]; n = V(c, 0, s_); u = V(-s_, 0, c)
            at = lambda s: (V(x, y, z) + n * (hw - 0.02) + u * (s - hw), u, n)
            stone_run(b, at, -0.03, hw * 2 + 0.03, rows, seed + f * 19 + part * 7, 0.06, 0.24, 0.42, moss=0.12)
    b.round_box(V(x, y + split, z), (0.92, 0.09, 0.92), 0.03, hexc('#9a9288'), 1)
    b.round_box(V(x, y + height - 0.04, z), (0.98, 0.14, 0.98), 0.04, hexc('#a39a8e'), 1)
    for sd in (-1, 1): b.turned(V(x + sd * 0.19, y + height + 0.02, z), [(0.15, 0), (0.13, 0.05), (0.105, 0.3), (0.14, 0.36), (0.13, 0.42), (0.09, 0.4), (0.09, 0.1)], hexc('#c4704a') if sd > 0 else hexc('#b0603f'), 8, 4)

def weathercock(b, p):
    I = hexc('#3e4049'); G = P.Gold
    b.limb([p, p + V(0, 1.0, 0)], [0.022, 0.016], I, 5); b.lump(p + V(0, 0.42, 0), 0.06, G, 3, 0, 0)
    y = 0.62; b.limb([p + V(-0.42, y, 0), p + V(0.36, y, 0)], [0.014, 0.014], I, 4)
    for sg in (0.012, -0.012):
        q = lambda x, yy: p + V(x, y + yy, sg)
        fan(b, [q(-0.6, 0), q(-0.4, 0.09), q(-0.44, 0), q(-0.4, -0.09)], G); fan(b, [q(0.34, 0.0), q(0.5, 0.1), q(0.46, 0), q(0.5, -0.1)], G)
        fan(b, [q(-0.02, 0.2), q(0.1, 0.17), q(0.22, 0.27), q(0.2, 0.42), q(0.08, 0.34), q(-0.05, 0.36), q(-0.12, 0.28)], G)          # body
        fan(b, [q(-0.12, 0.28), q(-0.05, 0.36), q(-0.09, 0.5), q(-0.17, 0.5), q(-0.17, 0.4)], G); b.tri(q(-0.17, 0.47), q(-0.26, 0.43), q(-0.17, 0.41), hexc('#d9553f'))
        fan(b, [q(-0.17, 0.5), q(-0.09, 0.5), q(-0.08, 0.58), q(-0.13, 0.55), q(-0.17, 0.59)], hexc('#d9553f'))
        fan(b, [q(0.18, 0.28), q(0.3, 0.3), q(0.38, 0.42), q(0.33, 0.55), q(0.22, 0.5), q(0.18, 0.4)], G)       # tail
        fan(b, [q(0.02, 0.0), q(0.06, 0.0), q(0.07, 0.2), q(0.03, 0.2)], I)

def dormer(b, p, fwd, out_col, roofc, kind, wall, seed, w=1.15, h=0.95):
    """A window with a little roof of its own, standing out of a slope: p the middle of its foot on the slope's top, fwd the way it
    looks (level)."""
    up = V(0, 1, 0); u = up.cross(fwd).normalized(); q = lambda x, y, o: p + u * x + up * y + fwd * o; hw = w / 2; back = -(h + 0.62) / Pitch - 0.35; rise = 0.46
    fan(b, [q(-hw, -0.2, 0), q(hw, -0.2, 0), q(hw, h, 0), q(0, h + rise - 0.06, 0), q(-hw, h, 0)], wall)
    for sd in (-1, 1): fan(b, [q(sd * hw, -0.2, 0), q(sd * hw, h, 0), q(sd * hw, h, back), q(sd * hw, -0.2, back * 0.1)], dark(wall, 0.08))
    for sd in (-1, 1): b.beam(q(sd * (hw - 0.05), -0.15, 0.03), q(sd * (hw - 0.05), h, 0.03), 0.13, 0.08, BeamC)
    b.beam(q(-hw - 0.02, h - 0.02, 0.03), q(hw + 0.02, h - 0.02, 0.03), 0.08, 0.13, BeamC); b.beam(q(-hw - 0.06, 0.06, 0.06), q(hw + 0.06, 0.06, 0.06), 0.14, 0.1, P.Wood)
    b.push(q(0, 0, 0)); b.pop()
    window_dress(b, q(0, 0.14, 0.1), u, fwd, 0.62, 0.7, seed, None, False)
    for sd in (-1, 1): b.beam(q(sd * 0.33, 0.1, 0.04), q(sd * 0.33, 0.88, 0.04), 0.07, 0.07, P.Wood)
    b.beam(q(-0.36, 0.86, 0.04), q(0.36, 0.86, 0.04), 0.07, 0.07, P.Wood)
    for sd in (-1, 1):
        e0, e1 = q(sd * (hw + 0.2), h - 0.16, 0.24), q(sd * (hw + 0.2), h - 0.16, back); r0, r1 = q(0, h + rise, 0.24), q(0, h + rise, back)
        at = lambda a, t: (e0.lerp(e1, a)).lerp(r0.lerp(r1, a), t); nn = (e1 - e0).cross(r0 - e0).normalized(); nn = nn if nn.y > 0 else -nn
        fan(b, [e0, e1, r1, r0], P.WoodDark); fan(b, [e0 + nn * 0.05, e1 + nn * 0.05, r1 + nn * 0.05, r0 + nn * 0.05], dark(roofc, 0.3)); tiles(b, at, nn, kind, roofc, seed + sd * 3, lambda t: 0.05)
        b.beam(e0 + fwd * 0.02, r0 + fwd * 0.02, 0.05, 0.14, P.WoodDark)
    ridge_caps(b, q(0, h + rise + 0.05, 0.28), q(0, h + rise + 0.05, back), dark(roofc, 0.1), seed, 0.12)

# ------------------------------------------------------------------ the roof and a whole house

def rich_roof(b, W, D, yb, col, kind, wall, timber, seed, dormers=()):
    """A gable roof whose ridge runs along x (BuildingMesher.PitchedRoof)."""
    o = Overhang; half = D / 2; rh = half * Pitch; eaveY = -o * Pitch; L = W / 2 + o; Sd = half + o
    b.push((W / 2, yb, D / 2)); r0, r1 = V(-L, rh, 0), V(L, rh, 0)
    for sd in (-1, 1):
        e0, e1 = V(-L, eaveY, sd * Sd), V(L, eaveY, sd * Sd); at = lambda u, t: (e0.lerp(e1, u)).lerp(r0.lerp(r1, u), t)
        n = V(0, Sd, sd * (rh - eaveY)).normalized()
        puff_sheet(b, at, 5, 8, dark(col, 0.35))
        tiles(b, at, n, kind, col, seed + sd)
        fan(b, [at(0, 0) - n * 0.02 + V(0, 0, 0), at(1, 0) - n * 0.02, at(1, 0) + n * (RoofTh + 0.02), at(0, 0) + n * (RoofTh + 0.02)], P.Wood if kind != 'thatch' else dark(col, 0.2))
        rafter_tails(b, at, n, 2 * L, P.Wood, seed)
        for x in (-1, 1): barge(b, V(x * L, eaveY, sd * Sd), V(x * L, rh, 0), n, V(x, 0, 0), col, P.WoodDark if timber else P.Wood, seed)
        for i in range(14):
            u, t = H(seed + sd, 300 + i), H(seed + sd, 330 + i) ** 1.6 * 0.8
            if vnoise2((at(u, t).x) / 1.7, at(u, t).z / 1.7, seed + 5) > 0.45: moss_tuft(b, at(u, t) + n * (th_at(t) + 0.05), n, 0.12 + 0.14 * H(seed, 360 + i), seed + i)
    for x in (-1, 1):
        gx = x * W / 2; a, d, t = V(gx, 0, -half), V(gx, 0, half), V(gx, rh - 0.02, 0); b.face([a, d, t], [wall] * 3); off = V(x * 0.05, 0, 0)
        if timber:
            round_beam(b, a + off + V(0, 0.1, 0), d + off + V(0, 0.1, 0), BeamOut, BeamW, BeamC, BeamR); round_beam(b, V(gx, 0, 0) + off, t + off, BeamW, BeamOut, BeamC, BeamR)
            for zz in (-1, 1): round_beam(b, V(gx, 0.1, zz * half * 0.5) + off, V(gx, rh * 0.62, 0) + off, BeamW * 0.8, BeamOut, BeamC, BeamR)
        finial(b, V(x * (L + 0.06), rh + 0.42, 0), P.WoodDark)
    top = V(0, RoofTh * math.sqrt(1 + Pitch * Pitch) * 0.95, 0)
    if kind == 'thatch': straw_ridge(b, r0 + V(0, 0, 0), r1, Sd, rh - eaveY, col, seed)
    else: ridge_caps(b, r0 + top, r1 + top, dark(col, 0.12), seed)
    for (dx, side) in dormers:
        z = side * (half * 0.62); y = rh * (1 - 0.62) ; n = V(0, Sd, side * (rh - eaveY)).normalized()
        dormer(b, V(dx - W / 2, y, z) + n * th_at(0.45), V(0, 0, side), None, col, kind, wall, seed + int(dx * 3))
    b.pop(); return rh

def rich_house(name, x_at, Wt, Dt, levels, timber, wall, roofc, kind, openings, sc, seed, shutter=Shutter, chim=None, roses=(), dormers=(), cock=False):
    b = FB(); W, D = Wt * T, Dt * T
    sides = [((False, i, 0), -1) for i in range(Wt)] + [((False, i, Dt), 1) for i in range(Wt)] + [((True, 0, j), -1) for j in range(Dt)] + [((True, Wt, j), 1) for j in range(Dt)]
    global Shutter
    holes = {}
    for l in range(levels):
        for (e, sd) in sides:
            op = openings.get((l,) + e); y0 = floor_y(l)
            p0, u, n0 = frame(e); n = n0 * sd; h = WallT / 2; mid = p0 + u * (T / 2) + n * h
            wall_edge_plain(b, e, sd, l, op, timber, wall, ((e[1] + e[2] + l) & 1) == 0)
            k = seed + e[1] * 7 + e[2] * 13 + l * 5 + (3 if e[0] else 0)
            at = lambda s, p0=p0, u=u, n=n: (p0 + u * s + n * h, u, n)
            if op == 'window': window_dress(b, mid + V(0, y0 + WindowSill, 0), u, n, WindowW, WindowTop - WindowSill, k, shutter)
            if op == 'door': door_dress(b, mid + V(0, y0, 0), u, n, DoorW, DoorH, k, hexc('#4f7f86'), roofc, 'rooftiles' if kind == 'thatch' else kind)
            if op is None and H(k, 8) < (0.2 if timber else 0.34): bare_brick(b, at, T * (0.4 + 0.25 * H(k, 9)), y0 + 0.5 + 1.0 * H(k, 10), k)
            if l < levels - 1:
                for i in range(3): box3(b, at(0.25 + i * 0.5)[0] + n * (0.1 if timber else 0.06) + V(0, floor_y(l + 1) - 0.1, 0), u, n, 0.15, 0.16, 0.2, shade(BeamC, (H(k, 20 + i) - 0.5) * 0.15))
            if timber:   # pegs
                for s in (0.105, T - 0.105):
                    for y in (y0 + 0.1, floor_y(l + 1) - 0.1): b.lump(at(s)[0] + n * (BeamOut + 0.01) + V(0, y, 0), (0.028, 0.028, 0.028), light(P.Wood, 0.1), 3, 0, 0)
            if l == 0:
                a = (T - DoorW) / 2 - 0.15
                runs = [(-0.1, a), (T - a, T + 0.1)] if op == 'door' else [(-0.02 if 0 < (e[1] if not e[0] else e[2]) else -0.12, T + (0.12 if (e[1] if not e[0] else e[2]) == (Wt if not e[0] else Dt) - 1 else 0.02))]
                for (s0, s1) in runs: stone_run(b, at, s0, s1, [-0.25, 0.16, 0.36, 0.56], k, 0.12)
    for (x, z, ox, oz) in ((0, 0, -1, -1), (W, 0, 1, -1), (0, D, -1, 1), (W, D, 1, 1)):
        if timber: corner_post(b, x + ox * 0.08, z + oz * 0.08, Foundation, floor_y(levels), BeamC); quoins(b, V(x + ox * (WallT / 2 + 0.06), 0, z + oz * (WallT / 2 + 0.06)), ox, oz, -0.2, 0.62, seed + int(x * 3 + z))
        else: quoins(b, V(x + ox * WallT / 2, 0, z + oz * WallT / 2), ox, oz, -0.2, floor_y(levels) - 0.05, seed + int(x * 3 + z))
    b.box(V(W / 2, Foundation - 0.05, D / 2), (W, 0.1, D), hexc('#c8a27a'))
    yb = floor_y(levels); rh = rich_roof(b, W, D, yb, roofc, kind, wall, timber, seed, dormers)
    if chim: chimney2(b, (chim[0], yb - 0.4, chim[1]), rh + RoofTh + 1.35, seed)
    if cock: weathercock(b, V(1.2, yb + rh + 0.55, D / 2))
    for (edge, s, lean, y1) in roses:
        p0, u, n0 = frame(edge[0]); n = n0 * edge[1]
        ops = [(k_, v) for k_, v in openings.items() if k_[1] == edge[0][0] and (k_[3] if not edge[0][0] else k_[2]) == (edge[0][2] if not edge[0][0] else edge[0][1])]
        base = V(0, 0, edge[0][2] * T) if not edge[0][0] else V(edge[0][1] * T, 0, 0)
        def clear(ss, y, ops=ops):
            for (l, vv, ex, ez), v in ops:
                c = (ex if not vv else ez) * T + T / 2; f = floor_y(l)
                if v == 'door' and abs(ss - c) < 0.95 and y < f + 3.0: return False
                if v == 'window' and abs(ss - c) < 0.62 and f + 0.6 < y < f + 2.15: return False
            return -0.1 < ss
        vine(b, lambda ss, base=base, u=u, n=n: (base + u * ss + n * WallT / 2, u, n), s, lean, y1, seed + 40 + int(s), clear)
    b.build(name, x_at, 0, sc); print(name, 'triangles', b.tris + sum(len(f) - 2 for i, f in enumerate(b.f) if i not in b.flat))

def wall_edge_plain(b, e, side, level, op, timber, wall, flip):
    """house.py's wall without its own shutters, flower boxes, glass and door leaf."""
    global opening
    keep = opening
    def bare(b, e, side, op, y0, y1, level):
        h = WallT / 2
        if op == 'door':
            a = (T - DoorW) / 2; d = T - a; top = y0 + DoorH
            edge_box(b, e, a - 0.15, a + 0.02, y0, top + 0.02, -h - 0.1, h + 0.1, FrameC, 0.05); edge_box(b, e, d - 0.02, d + 0.15, y0, top + 0.02, -h - 0.1, h + 0.1, FrameC, 0.05)
            edge_box(b, e, a - 0.2, d + 0.2, top - 0.02, top + 0.22, -h - 0.13, h + 0.13, FrameC, 0.07)
            if level == 0:
                for i, (o, y) in enumerate(((0.95, 0.1), (0.5, Foundation))): edge_box(b, e, a - 0.25 + 0.1 * i, d + 0.25 - 0.1 * i, -0.2, y, (h if side > 0 else -h - o), (h + o if side > 0 else -h), shade(Greys[2], 0.04 * i), 0.04)
        else:
            a = (T - WindowW) / 2; d = T - a; sill = y0 + WindowSill; top = y0 + WindowTop
            edge_box(b, e, a - 0.12, a + 0.02, sill, top, -h - 0.06, h + 0.06, FrameC, 0.04); edge_box(b, e, d - 0.02, d + 0.12, sill, top, -h - 0.06, h + 0.06, FrameC, 0.04)
            edge_box(b, e, a - 0.18, d + 0.18, sill - 0.13, sill + 0.02, -h - 0.16, h + 0.16, FrameC, 0.06); edge_box(b, e, a - 0.14, d + 0.14, top - 0.02, top + 0.14, -h - 0.1, h + 0.1, FrameC, 0.06)
    opening = bare; wall_edge(b, e, side, level, op, timber, wall, flip); opening = keep

if __name__ == '__main__' or True:
    ARG = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['', 'front', '32', '960', '540']
    OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('HouseLook', (30, 20, 30))
    ops = {(0, False, 1, 0): 'window', (0, False, 2, 0): 'door', (0, False, 4, 0): 'window', (1, False, 1, 0): 'window', (1, False, 3, 0): 'window', (1, False, 4, 0): 'window',
           (0, True, 0, 1): 'window', (1, True, 0, 2): 'window', (0, True, 6, 2): 'window', (1, True, 6, 1): 'window', (0, False, 5, 0): None}
    ops = {k: v for k, v in ops.items() if v}
    if VIEW != 'thatch':
        rich_house('timber', 0, 6, 4, 2, True, Plaster, hexc('#cf5a40'), 'rooftiles', ops, sc, 11, chim=(7.0, 4.4), roses=[(((False, 0, 0), -1), 0.35, 0.03, 5.2)], dormers=((3.0, -1), (6.0, -1)), cock=True)
        rich_house('stone', 13, 3, 3, 1, False, hexc('#ecd3a2'), hexc('#6d7f92'), 'slate', {(0, False, 0, 0): 'window', (0, False, 1, 0): 'door', (0, True, 0, 1): 'window'}, sc, 23, shutter=hexc('#b8483c'), chim=(3.4, 3.0), roses=[(((False, 0, 0), -1), 4.2, -0.02, 2.6)])
    else:
        rich_house('thatched', 0, 5, 3, 1, True, hexc('#f3e6c8'), hexc('#dcb65e'), 'thatch', {(0, False, 1, 0): 'window', (0, False, 2, 0): 'door', (0, False, 4, 0): 'window', (0, True, 0, 1): 'window'}, sc, 31, shutter=hexc('#5f9a5a'), chim=(5.6, 3.0), roses=[(((False, 0, 0), -1), 5.4, 0.02, 2.7)])
        rich_house('shingled', 11, 4, 3, 1, False, hexc('#e6e0cf'), hexc('#8f6c4a'), 'shingles', {(0, False, 0, 0): 'window', (0, False, 2, 0): 'door', (0, True, 0, 1): 'window'}, sc, 37, shutter=hexc('#c98a3c'), chim=(4.5, 3.0))
    cam = bpy.data.cameras.new('Cam'); cam.lens = 35; co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm = {'front': ((6.5, 2.9, 2), (-1.5, 3.2, -16)), 'roof': ((4.6, 7.2, 1.0), (-1.5, 9.5, -7.5)), 'door': ((3.6, 1.7, 0), (2.2, 1.9, -5.6)), 'thatch': ((7.2, 2.2, 1.5), (3.0, 3.6, -12.5)), 'foot': ((1.2, 1.2, 0), (-0.8, 1.8, -4.2))}[VIEW]
    co.location = (frm[0], -frm[2], frm[1]); dr = Vector((at[0] - frm[0], -(at[2] - frm[2]), at[1] - frm[1])); co.rotation_euler = dr.to_track_quat('-Z', 'Y').to_euler()
    if OUT:
        sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
