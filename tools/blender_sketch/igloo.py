# The igloo (game metres, y up, front -Z): a round room whose wall is snow blocks (Styles.SnowWall) turns into a dome
# of blocks with an entrance tunnel at each door slot, ice panes at the window slots, a vent at the top and drifts
# round its foot. Ports to Scripts/Building/BuildingMesher.Igloo.cs (the dome's profile is LotModel.Igloo.cs's Dome).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/igloo.py').read()). It builds its own scene "Igloo" on white
# ground: a big igloo (R 3 tiles) with its door at the front and two windows, and a small one (R 2).
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

T = 1.5; Foundation = 0.25; DoorW = 1.0; WindowW = 0.85; WindowSill = 0.95; WindowTop = 2.0
Shell = 0.4            # the snow shell's thickness
Exp = 3.0              # the profile is a superellipse: steep at the foot, round over the top
TunW = 0.7; TunH = 2.4; TunT = 0.32; TunL = 1.6     # the tunnel: inner half width and height (from the ground), shell, length past the dome
Block = 0.7; Course = 0.42                          # a snow block's width and a course's height
BlockC = hexc('#f3f7fb'); BlockBlue = hexc('#d8e5f0'); Mortar = hexc('#b4c6d6'); Inner = hexc('#eef3f7'); Ice = hexc('#bfe3f0')
Drift = hexc('#f4f7fa'); Vent = hexc('#4a5560'); Floor = hexc('#e9eef2')

def adir(a): return V(math.sin(a), 0, -math.cos(a))
def atan_(a): return V(math.cos(a), 0, math.sin(a))
def slots(R): return 2 * int(math.pi * R / 0.966)

def dome_h(rm): return 1.6 + 0.5 * rm               # the shell's middle at the top, above the ground
def se(t):                                          # the superellipse's (cos, sin) at t in [0, pi/2]
    c, s = math.cos(t), math.sin(t)
    return math.copysign(abs(c) ** (2 / Exp), c), abs(s) ** (2 / Exp)
def dome_at(rm, t, a, off=0.0):
    """A point of the shell at profile angle t (0 the foot, pi/2 the top) and angle a round the centre; off: out from
    the middle of the shell (+Shell/2 the outer face, -Shell/2 the inner)."""
    c, s = se(t)
    return adir(a) * ((rm + off) * c) + V(0, (dome_h(rm) + off) * s, 0)
def radius_at(rm, y, off=0.0):
    """How far from the centre the shell is at a height (0 above the top)."""
    h = dome_h(rm) + off
    if y >= h: return 0.0
    return (rm + off) * max(0.0, 1 - (max(0.0, y) / h) ** Exp) ** (1 / Exp)

def hash01(*k):
    h = 0
    for v in k: h = (h * 374761393 + int(v) * 668265263 + 1274126177) & 0xffffffff
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff
    return ((h ^ (h >> 16)) & 0xffffff) / 0xffffff

# ------------------------------------------------------------------ tunnels: the passage, and what is cut for it
def arch(t, w, h):                                  # a point of a tunnel's arch: t in [0, pi], lateral x and height y
    c, s = se(t) if t <= math.pi / 2 else se(math.pi - t)
    return (w * c if t <= math.pi / 2 else -w * c), h * s

def in_passage(rm, p, doors, grow=0.06):
    """Is a point inside one of the tunnels' passages (a bit grown, so the cut's edge hides in the tunnel's shell)?"""
    for a in doors:
        d = adir(a); x = p.dot(atan_(a)); s = p.dot(d)
        if s < rm * 0.5 or abs(x) > TunW + grow: continue
        top = TunH * max(0.0, 1 - (abs(x) / (TunW + grow)) ** Exp) ** (1 / Exp) + grow
        if p.y < top: return True
    return False

# ------------------------------------------------------------------ the shell
def pillow(b, P, u0, u1, v0, v1, col, nu, nv, keep=None, puff=0.035):
    """A block on a surface P(u, v) -> (point, outward normal): its face, puffed out in the middle, a little in from its
    edges so the mortar shows between blocks. keep(point): leave a piece out where it says no."""
    gu = (u1 - u0) * 0.04; gv = (v1 - v0) * 0.06
    for i in range(nu):
        for j in range(nv):
            qs = []
            for (di, dj) in ((0, 0), (1, 0), (1, 1), (0, 1)):
                fu = (i + di) / nu; fv = (j + dj) / nv
                u = u0 + gu + (u1 - u0 - 2 * gu) * fu; v = v0 + gv + (v1 - v0 - 2 * gv) * fv
                p, n = P(u, v)
                bulge = math.sin(math.pi * fu) * math.sin(math.pi * fv)
                qs.append(p + n * (puff * bulge))
            if keep and not keep((qs[0] + qs[2]) * 0.5): continue
            b.quad(qs[0], qs[1], qs[2], qs[3], col)

def dome(b, R, doors=(), windows=(), seed=0):
    rm = R * T; h = Shell / 2
    keep = lambda p: not in_passage(rm, p, doors)
    def outer(a, t):
        p = dome_at(rm, t, a, h)
        n = (dome_at(rm, t + 1e-3, a, h) - dome_at(rm, t - 1e-3, a, h)).cross(atan_(a)).normalized()
        if n.dot(p - V(0, 0, 0)) < 0: n = -n
        return p, n
    # the courses: equal lengths of the profile, the top one a cap
    prof = [dome_at(rm, math.pi / 2 * i / 200, 0, h) for i in range(201)]
    ln = [0.0]
    for i in range(1, 201): ln.append(ln[-1] + (prof[i] - prof[i - 1]).length)
    rows = max(3, round(ln[-1] / Course))
    def t_at(f):
        L = f * ln[-1]
        for i in range(1, 201):
            if ln[i] >= L: return math.pi / 2 * (i - 1 + (L - ln[i - 1]) / max(1e-6, ln[i] - ln[i - 1])) / 200
        return math.pi / 2
    cap = rows - 1
    for k in range(cap):
        t0, t1 = t_at(k / rows), t_at((k + 1) / rows)
        r_mid = (rm + h) * se((t0 + t1) / 2)[0]
        n = max(5, round(math.tau * r_mid / Block)); da = math.tau / n; sh = da * (0.5 if k % 2 else 0.0) + seed
        for i in range(n):
            a0 = sh + i * da; a1 = a0 + da
            f = hash01(seed * 7 + k, i)
            col = mix(BlockC, BlockBlue, 0.15 + 0.6 * f * f)
            pillow(b, lambda u, v: outer(u, v), a0, a1, t0, t1, col, max(2, round(da * r_mid / 0.22)), 2, keep)
    # the mortar under the blocks, and the cap
    seg = max(24, math.ceil(math.tau * rm / 0.25)); nt = 16
    for j in range(nt):
        t0 = math.pi / 2 * j / nt; t1 = math.pi / 2 * (j + 1) / nt
        for i in range(seg):
            a0 = math.tau * i / seg; a1 = math.tau * (i + 1) / seg
            for off, col, cut_top in ((h - 0.015, Mortar, False), (-h, Inner, False)):
                qs = [dome_at(rm, t0, a0, off), dome_at(rm, t0, a1, off), dome_at(rm, t1, a1, off), dome_at(rm, t1, a0, off)]
                if not keep((qs[0] + qs[2]) * 0.5): continue
                b.quad(*qs, col)
    t_cap = t_at(cap / rows)
    cap_top = dome_at(rm, math.pi / 2, 0, h) + V(0, 0.04, 0)
    for i in range(seg):
        a0 = math.tau * i / seg; a1 = math.tau * (i + 1) / seg
        b.tri(dome_at(rm, t_cap, a0, h + 0.01), dome_at(rm, t_cap, a1, h + 0.01), cap_top, BlockC)
    # the vent at the top: a ring of snow round a dark hole
    top = dome_at(rm, math.pi / 2, 0, h)
    b.ring(top + V(0, 0.03, 0), 0.22, 0.07, BlockC, 14, 6)
    b.ellipsoid(top + V(0, 0.02, 0), (0.17, 0.02, 0.17), Vent, 4, 12)
    # the ice windows: a pane bulging out of the shell (and into the room)
    for a in windows:
        y0 = Foundation + WindowSill; y1 = Foundation + WindowTop
        for off, sgn in ((h, 1), (-h, -1)):
            nu, nv = 6, 5
            grid = []
            for j in range(nv + 1):
                y = y0 + (y1 - y0) * j / nv
                r = radius_at(rm, y, off)
                row = []
                for i in range(nu + 1):
                    fa = (i / nu - 0.5) * WindowW / max(0.5, r)
                    fy = j / nv; fu = i / nu
                    bul = 0.03 + 0.05 * math.sin(math.pi * fu) * math.sin(math.pi * fy)
                    row.append(adir(a + fa) * (r + sgn * bul) + V(0, y, 0))
                grid.append(row)
            for j in range(nv):
                for i in range(nu): b.quad(grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i], Ice)

def tunnel(b, R, a):
    rm = R * T; h = Shell / 2
    d = adir(a); x_ = atan_(a)
    s1 = rm + h + TunL
    nt = 14
    def section(t, w, hh):
        x, y = arch(t, w, hh); return x, y
    # the passage: from the dome's inner face out to the mouth
    for (w, hh, out, col) in ((TunW, TunH, False, Inner), (TunW + TunT, TunH + TunT, True, None)):
        for j in range(nt):
            ta = math.pi * j / nt; tb = math.pi * (j + 1) / nt
            pts = []
            for t in (ta, tb):
                x, y = section(t, w, hh)
                rr = radius_at(rm, y, -h if not out else 0.0)
                s0 = math.sqrt(max(0.0, rr * rr - x * x)) - (0.02 if not out else 0.0)
                pts.append((x, y, s0))
            if out:
                # blocks: rings along the passage, staggered
                rings = max(2, round((s1 - min(p[2] for p in pts)) / 0.55))
                for k in range(rings):
                    f = hash01(int(a * 100), j, k)
                    col2 = mix(BlockC, BlockBlue, 0.15 + 0.6 * f * f)
                    def P(u, v, pts=pts):
                        (xa, ya, sa), (xb, yb, sb) = pts
                        x = xa + (xb - xa) * u; y = ya + (yb - ya) * u; s0 = sa + (sb - sa) * u
                        s = s0 + (s1 - s0) * v
                        n = (x_ * x + V(0, y, 0)).normalized() if y > 0.05 else x_ * math.copysign(1, x)
                        return x_ * x + d * s + V(0, y, 0), n
                    v0 = k / rings; v1 = (k + 1) / rings
                    if (j + k) % 2: pillow(b, P, 0.0, 1.0, v0, v1, col2, 1, 2)
                    else:
                        pillow(b, P, 0.0, 0.5, v0, v1, col2, 1, 2); pillow(b, P, 0.5, 1.0, v0, v1, mix(col2, BlockBlue, 0.2), 1, 2)
                (xa, ya, sa), (xb, yb, sb) = pts
                m = 0.015
                b.quad(x_ * xa * (1 - m) + d * sa + V(0, ya * (1 - m), 0), x_ * xb * (1 - m) + d * sb + V(0, yb * (1 - m), 0),
                       x_ * xb * (1 - m) + d * s1 + V(0, yb * (1 - m), 0), x_ * xa * (1 - m) + d * s1 + V(0, ya * (1 - m), 0), Mortar)
            else:
                (xa, ya, sa), (xb, yb, sb) = pts
                b.quad(x_ * xa + d * sa + V(0, ya, 0), x_ * xb + d * sb + V(0, yb, 0), x_ * xb + d * s1 + V(0, yb, 0), x_ * xa + d * s1 + V(0, ya, 0), col)
    # the mouth: the end of the shell, and a rolled lip of snow over it
    lip = []
    for j in range(nt + 1):
        t = math.pi * j / nt
        xi, yi = arch(t, TunW, TunH); xo, yo = arch(t, TunW + TunT, TunH + TunT)
        lip.append(x_ * ((xi + xo) / 2) + d * (s1 + 0.02) + V(0, (yi + yo) / 2, 0))
        if j < nt:
            t2 = math.pi * (j + 1) / nt
            xi2, yi2 = arch(t2, TunW, TunH); xo2, yo2 = arch(t2, TunW + TunT, TunH + TunT)
            b.quad(x_ * xi + d * s1 + V(0, yi, 0), x_ * xo + d * s1 + V(0, yo, 0), x_ * xo2 + d * s1 + V(0, yo2, 0), x_ * xi2 + d * s1 + V(0, yi2, 0), BlockC)
    b.tube(lip, TunT * 0.62, Drift, 8)
    # the floor of the passage: packed snow, a ramp up to the room's floor
    s_in = rm - h
    for (sa, sb, ya, yb) in ((s_in, rm + h, Foundation, Foundation * 0.6), (rm + h, s1 + 0.3, Foundation * 0.6, 0.02)):
        b.quad(x_ * -TunW + d * sa + V(0, ya, 0), x_ * TunW + d * sa + V(0, ya, 0), x_ * TunW + d * sb + V(0, yb, 0), x_ * -TunW + d * sb + V(0, yb, 0), Floor)

def drifts(b, R, doors, seed=0):
    """Lumps of drifted snow round the igloo's foot (none in front of a tunnel's mouth)."""
    rm = R * T + Shell / 2
    n = max(8, round(math.tau * rm / 0.75))
    for i in range(n):
        a = math.tau * (i + 0.5 * hash01(seed, i, 3)) / n
        if any(abs(((a - da + math.pi) % math.tau) - math.pi) < (TunW + TunT + 0.35) / rm for da in doors): continue
        f = hash01(seed, i)
        b.ellipsoid(adir(a) * (rm + 0.05) + V(0, -0.08, 0), (0.7 + 0.3 * f, 0.2 + 0.12 * f, 0.55 + 0.2 * f), Drift, 6, 10)
    for da in doors:           # and along the tunnel's sides
        for side in (-1, 1):
            for k in range(2):
                f = hash01(seed, int(da * 100), side, k)
                p = adir(da) * (rm + 0.4 + k * 0.8) + atan_(da) * side * (TunW + TunT + 0.05)
                b.ellipsoid(p + V(0, -0.05, 0), (0.35 + 0.2 * f, 0.18 + 0.1 * f, 0.4), Drift, 5, 9)

def floor_disc(b, R):
    rm = R * T; seg = 48
    for i in range(seg):
        b.tri(V(0, Foundation, 0), adir(math.tau * i / seg) * rm + V(0, Foundation, 0), adir(math.tau * (i + 1) / seg) * rm + V(0, Foundation, 0), Floor)

def igloo(name, R, x, sc, door_slot=0, window_slots=(), seed=0):
    n = slots(R); da = math.tau / n
    doors = [door_slot * da]; windows = [k * da for k in window_slots]
    b = FB()
    dome(b, R, doors, windows, seed)
    for a in doors: tunnel(b, R, a)
    drifts(b, R, doors, seed)
    floor_disc(b, R)
    b.build(name, x, 0, sc)

def build_igloos():
    sc = sketch_scene('Igloo', (16, 12, 12), (0.84, 0.88, 0.93), 'SnowGround')
    igloo('igloo_r3', 3, -4.5, sc, 0, (4, 14), seed=1)
    igloo('igloo_r2', 2, 7, sc, 0, (3,), seed=2)

build_igloos()
