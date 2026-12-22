# The train close by (game metres, y up, front -Z, the rails' top at y 0): a green engine with brass bands, a crowned
# chimney, a bell, pipes, lined panels and rivets, whose cab is a small cottage under clay tiles; its motion (rods that turn
# with the wheels), spoked wheels, the tender with its coal, and an excursion carriage with turned posts, arches, a
# scalloped valance, curtains and lanterns under a shingled roof. Ports to Scripts/Railway/TrainMeshes*.cs.
# Renders by itself, headless:
#   blender -b --factory-startup --python tools/blender_sketch/trainlook.py -- OUT.png VIEW SAMPLES W H   (VIEW: loco, cab, tender, car, inside)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'houselook.py').read().rsplit("if __name__ == '__main__'", 1)[0])
Green = hexc('#2f6f4a'); GreenD = hexc('#24553a'); LocoDark = hexc('#2b2f38'); Red = hexc('#b8432f'); Brass = hexc('#e3b54e'); Cream = hexc('#f2e5c4'); Copper = hexc('#c9794a'); Steel = hexc('#b9bec7')
TRIM = [hexc('#b8432f'), hexc('#3f74b0'), hexc('#d98b2b')]
FloorY, SeatY = 1.0, 1.44; Rows = (-2.5, -0.85, 0.85, 2.5)

def zlathe(b, c, prof, col, seg=24, f=1.0):
    """A turned part lying along z: prof (radius, z)."""
    with b.push(c, axis=(1, 0, 0), deg=90): b.lathe((0, 0, 0), [(r, z) for r, z in prof], col, seg)
def xlathe(b, c, prof, col, seg=20):
    with b.push(c, axis=(0, 0, 1), deg=-90): b.lathe((0, 0, 0), prof, col, seg)
def rivet(b, p, n, r, col):
    """A low round head on a face."""
    n = Vector(n).normalized(); u = n.cross(V(0, 1, 0) if abs(n.y) < 0.9 else V(1, 0, 0)).normalized(); v = n.cross(u); p = Vector(p)
    A = [p + (u * math.cos(math.tau * k / 6) + v * math.sin(math.tau * k / 6)) * r for k in range(6)]; B = [p + (q - p) * 0.55 + n * r * 0.6 for q in A]
    for k in range(6): b.quad(A[k], A[(k + 1) % 6], B[(k + 1) % 6], B[k], col)
    b._emit(B, [tuple(range(6))], light(col, 0.1), False)
def pipe(b, keys, r, col, n=10, seg=8): b.sweep([Vector(q) for q in smooth3(keys, n)], [r] * (n + 1), [r] * (n + 1), col, seg)
def smooth3(keys, n):
    out = []; m = len(keys)
    for k in range(n + 1):
        u = k / n * (m - 1); i = min(int(u), m - 2); t = u - i; p0, p1, p2, p3 = keys[max(i - 1, 0)], keys[i], keys[i + 1], keys[min(i + 2, m - 1)]
        out.append(tuple(0.5 * (2 * p1[c] + (p2[c] - p0[c]) * t + (2 * p0[c] - 5 * p1[c] + 4 * p2[c] - p3[c]) * t * t + (3 * p1[c] - p0[c] - 3 * p2[c] + p3[c]) * t ** 3) for c in range(3)))
    return out
def arc_line(b, c, r, z0, z1, a0, a1, w, col, n=8):
    """A painted line round a panel on a drum lying along z: a frame from angle a0 to a1 (0 up, + to the right), z0 to z1."""
    P_ = lambda a, z, o=0.006: Vector((c[0] + math.sin(a) * (r + o), c[1] + math.cos(a) * (r + o), z)); da = w / r
    for i in range(n):
        x0, x1 = lerp3(a0, a1, i / n), lerp3(a0, a1, (i + 1) / n)
        for z in (z0, z1 - w): b.quad(P_(x0, z), P_(x1, z), P_(x1, z + w), P_(x0, z + w), col)
    for a in (a0, a1 - da): b.quad(P_(a, z0), P_(a + da, z0), P_(a + da, z1), P_(a, z1), col)
def frame(b, c, u, n, w, h, t, d, col):
    """A flat frame on a face (painted lines, beading): w by h outside, its strips t wide, standing d off."""
    c = Vector(c); u = Vector(u); n = Vector(n); v = n.cross(u) if n.cross(u).y > 0 else -n.cross(u)
    for (x, y, ww, hh) in ((0, h / 2 - t / 2, w, t), (0, -h / 2 + t / 2, w, t), (w / 2 - t / 2, 0, t, h - 2 * t), (-w / 2 + t / 2, 0, t, h - 2 * t)): box3(b, c + u * x + v * y + n * d * 0.5, u, n, ww, hh, d, col)
def shield(b, c, u, n, s, field, rim=Brass):
    """The valley's arms: a flame over a hearth on a brass-rimmed shield."""
    c = Vector(c); u = Vector(u); n = Vector(n); v = V(0, 1, 0)
    out = [(-0.5, 0.55), (0, 0.6), (0.5, 0.55), (0.5, 0.05), (0.34, -0.36), (0, -0.66), (-0.34, -0.36), (-0.5, 0.05)]
    def plate(k, d0, d1, col):
        P_ = [c + (u * x + v * y) * s * k + n * d1 for x, y in out]; Q = [c + (u * x + v * y) * s * (k + 0.03) + n * d0 for x, y in out]
        b._emit(P_, [tuple(range(8))], col, False)
        for i in range(8): b.quad(Q[i], Q[(i + 1) % 8], P_[(i + 1) % 8], P_[i], dark(col, 0.12))
    plate(1.0, 0, 0.03, rim); plate(0.84, 0.03, 0.038, field)
    fl = [(0, 0.42), (0.13, 0.16), (0.22, -0.02), (0.18, -0.24), (0, -0.33), (-0.18, -0.24), (-0.22, -0.02), (-0.1, 0.06)]
    for (k, dy, col, o) in ((1.0, 0, hexc('#e8742c'), 0.042), (0.55, -0.1, hexc('#ffd35a'), 0.046)): b._emit([c + (u * x * k + v * (y * k + dy)) * s + n * o for x, y in fl], [tuple(range(8))], col, False)

def chassis(b, ln, y0=0.55, y1=0.9):
    for sx in (-1, 1): b.box((sx * 0.84, (y0 + y1) / 2, 0), (0.07, y1 - y0, ln - 0.2), LocoDark)
    b.box((0, y1 - 0.06, 0), (1.62, 0.1, ln - 0.2), LocoDark)
    for sz in (-1, 1):
        z = sz * (ln * 0.5 - 0.12); f = z + sz * 0.1; b.round_box((0, 0.78, z), (2.05, 0.36, 0.2), 0.03, Red, 2); frame(b, (0, 0.78, f), (1, 0, 0), (0, 0, sz), 1.92, 0.25, 0.018, 0.006, Cream)
        for sx in (-0.62, 0.62):
            zlathe(b, (sx, 0.8, f), [(0.15, 0), (0.15, sz * 0.03), (0.095, sz * 0.05), (0.085, sz * 0.14)], LocoDark, 12); zlathe(b, (sx, 0.8, f + sz * 0.1), [(0.055, 0), (0.055, sz * 0.09), (0.15, sz * 0.105), (0.165, sz * 0.125), (0.14, sz * 0.15), (0, sz * 0.17)], Steel, 14)
            for k in range(4): a = math.tau * (k + 0.5) / 4; rivet(b, (sx + 0.122 * math.cos(a), 0.8 + 0.122 * math.sin(a), f + sz * 0.03), (0, 0, sz), 0.016, Steel)
        for x in (-0.94, -0.36, -0.25, 0.25, 0.36, 0.94):
            for y in (0.67, 0.89): rivet(b, (x, y, f), (0, 0, sz), 0.018, Brass)
        b.round_box((0, 0.78, f + sz * 0.02), (0.2, 0.2, 0.05), 0.02, P.Iron, 1); pipe(b, [(0, 0.8, f + sz * 0.03), (0, 0.79, f + sz * 0.14), (0, 0.7, f + sz * 0.2), (0, 0.68, f + sz * 0.12), (0, 0.74, f + sz * 0.1)], 0.026, P.Iron, 8, 6)

def springs(b, z, r):
    """An axle box in its guides under a leaf spring, on both sides."""
    for sx in (-1, 1):
        b.round_box((sx * 0.9, r, z), (0.12, 0.2, 0.22), 0.03, P.Iron, 1); b.sphere((sx * 0.965, r, z), 0.055, Brass, 4, 8)
        for k in range(4): b.box((sx * 0.92, r + 0.13 + 0.022 * k, z), (0.07, 0.018, 0.72 - 0.15 * k), dark(Steel, 0.25))
        for s in (-1, 1): b.beam((sx * 0.92, r + 0.13, z + s * 0.33), (sx * 0.9, 0.62, z + s * 0.36), 0.03, 0.03, P.Iron)

def loco(b):
    ln = 7.4; chassis(b, ln); by, br = 1.78, 0.74
    # the boiler: a drum with brass bands, painted panels between them, rivets where the plates meet
    zlathe(b, (0, by, 0), [(br, -3.1), (br, -0.45), (br + 0.05, 0.1), (br + 0.06, 0.76)], Green, 28)
    for z, r in ((-2.72, br), (-1.92, br), (-1.12, br), (-0.42, br + 0.003), (0.34, br + 0.055)): zlathe(b, (0, by, z), [(r - 0.01, -0.05), (r + 0.022, -0.036), (r + 0.03, 0), (r + 0.022, 0.036), (r - 0.01, 0.05)], Brass, 28)
    for z0, z1 in ((-2.62, -2.02), (-1.82, -1.22), (-1.02, -0.52)):
        for a0 in (0.62, -1.95): arc_line(b, (0, by), br, z0, z1, a0, a0 + 1.33, 0.022, Cream)
    # the smokebox: rolled rims, two rows of rivets, a domed door on strap hinges with a ring of clamps and a hand wheel
    zlathe(b, (0, by, 0), [(br + 0.03, -3.05), (br + 0.055, -3.08), (br + 0.045, -3.14), (br + 0.045, -3.56), (br + 0.07, -3.58), (br + 0.07, -3.66), (br + 0.03, -3.7), (0.62, -3.7)], LocoDark, 28)
    for z in (-3.2, -3.5):
        for k in range(24): a = math.tau * (k + 0.5) / 24; rivet(b, (math.sin(a) * (br + 0.045), by + math.cos(a) * (br + 0.045), z), (math.sin(a), math.cos(a), 0), 0.018, light(LocoDark, 0.12))
    F = (0, by, -3.7); iron = light(LocoDark, 0.07); zlathe(b, F, [(0.62, 0.02), (0.62, -0.03), (0.56, -0.06), (0.4, -0.11), (0.2, -0.145), (0, -0.15)], iron, 28)
    for k in range(10):
        a = math.tau * (k + 0.5) / 10
        with b.push(F, axis=(0, 0, 1), deg=-math.degrees(a)): b.round_box((0, 0.6, -0.055), (0.07, 0.13, 0.05), 0.018, P.Iron, 1); rivet(b, (0, 0.6, -0.08), (0, 0, -1), 0.022, Brass)
    for y in (0.24, -0.24):
        b.sweep([(0.68, by + y, -3.72), (0.52, by + y, -3.79), (0.3, by + y * 0.96, -3.845), (0.06, by + y * 0.9, -3.86)], [0.045, 0.045, 0.036, 0.02], [0.016] * 4, P.Iron, 8); b.cyl((0.7, by + y - 0.08, -3.73), (0.7, by + y + 0.08, -3.73), 0.03, 0.03, Brass, 8)
    for k in range(20): a = math.tau * k / 20; b.beam((math.cos(a) * 0.17, by + math.sin(a) * 0.17, -3.93), (math.cos(a + math.tau / 20) * 0.17, by + math.sin(a + math.tau / 20) * 0.17, -3.93), 0.032, 0.032, Brass)
    for k in range(3): a = math.tau * k / 3 + 0.5; b.beam((0, by, -3.93), (math.cos(a) * 0.16, by + math.sin(a) * 0.16, -3.93), 0.026, 0.026, Brass)
    b.cyl((0, by, -3.84), (0, by, -3.97), 0.04, 0.03, Brass, 8)
    # the chimney: a skirt on the smokebox, a tapering stack, a copper lip and a crown
    C = (0, by, -3.3); b.lathe(C, [(0.42, 0.62), (0.33, 0.7), (0.235, 0.84), (0.2, 0.98), (0.215, 1.16), (0.24, 1.3)], LocoDark, 20); b.lathe(C, [(0.23, 0.9), (0.25, 0.915), (0.25, 0.945), (0.215, 0.965)], Brass, 20)
    b.lathe(C, [(0.235, 1.26), (0.27, 1.29), (0.33, 1.38), (0.355, 1.46), (0.34, 1.5), (0.28, 1.5), (0.24, 1.42), (0.22, 1.2)], Copper, 20); b.lathe(C, [(0.34, 1.44), (0.375, 1.46), (0.375, 1.5), (0.34, 1.52)], Brass, 20)
    for k in range(8):
        a = math.tau * k / 8
        with b.push((0, by + 1.5, -3.3), yaw=math.degrees(a)): b._emit([V(-0.075, 0, -0.365), V(0.075, 0, -0.365), V(0.045, 0.06, -0.372), V(0, 0.15, -0.385), V(-0.045, 0.06, -0.372)], [(0, 1, 2, 3, 4)], Brass, False); b._emit([V(-0.075, 0, -0.34), V(0.075, 0, -0.34), V(0.045, 0.06, -0.35), V(0, 0.15, -0.365), V(-0.045, 0.06, -0.35)], [(4, 3, 2, 1, 0)], dark(Brass, 0.15), False); b.sphere((0, 0.16, -0.376), 0.026, Brass, 4, 7)
    # the head lamp before it, on a bracket: a drum with a bright rim and a vent like a little crown
    L = (0, by + 0.98, -3.72); b.round_box((L[0], by + 0.76, -3.62), (0.3, 0.05, 0.3), 0.015, P.Iron, 1); zlathe(b, L, [(0.0, 0.2), (0.12, 0.19), (0.17, 0.12), (0.17, -0.1)], LocoDark, 16); zlathe(b, L, [(0.165, -0.06), (0.205, -0.08), (0.21, -0.13), (0.18, -0.15), (0.155, -0.12)], Brass, 16); zlathe(b, L, [(0.16, -0.11), (0.1, -0.14), (0, -0.15)], P.Glass, 16)
    b.lathe((L[0], L[1], L[2] + 0.02), [(0.07, 0.15), (0.07, 0.21), (0.11, 0.23), (0.05, 0.29), (0.02, 0.3), (0.028, 0.33), (0, 0.35)], Brass, 10)
    # a bell in its yoke, the steam dome, the sand dome, the safety valves and the whistle
    B_ = V(0, by + 0.72, -2.32); 
    for sx in (-1, 1): b.sweep([B_ + V(sx * 0.2, -0.02, 0), B_ + V(sx * 0.22, 0.16, 0), B_ + V(sx * 0.17, 0.33, 0), B_ + V(0, 0.42, 0)], [0.024] * 4, [0.03] * 4, P.Iron, 7)
    b.lathe(tuple(B_), [(0.0, 0.36), (0.05, 0.355), (0.075, 0.3), (0.085, 0.2), (0.115, 0.11), (0.15, 0.06), (0.135, 0.05), (0.09, 0.1), (0, 0.2)], Brass, 16); b.sphere(B_ + V(0, 0.05, 0), 0.032, P.Iron, 5, 8)
    b.lathe((0, by, -1.52), [(0.43, 0.6), (0.36, 0.68), (0.3, 0.78), (0.3, 0.9), (0.27, 1.02), (0.19, 1.11), (0.08, 1.15), (0.045, 1.17), (0.06, 1.2), (0.03, 1.245), (0, 1.25)], Brass, 22)
    b.lathe((0, by, -0.75), [(0.34, 0.63), (0.28, 0.7), (0.24, 0.78), (0.24, 0.9)], Green, 18); b.lathe((0, by, -0.75), [(0.25, 0.88), (0.265, 0.9), (0.265, 0.94), (0.24, 0.96), (0.2, 1.02), (0.1, 1.06), (0, 1.07)], Brass, 18); b.lathe((0, by, -0.75), [(0.29, 0.7), (0.3, 0.71), (0.27, 0.74)], Brass, 18)
    for sx in (-1, 1):
        pipe(b, [(sx * 0.18, by + 0.78, -0.75), (sx * 0.4, by + 0.72, -0.76), (sx * 0.76, by + 0.32, -0.82), (sx * 0.83, by - 0.3, -0.88), (sx * 0.84, 1.05, -0.95)], 0.024, Copper, 14, 7)
        b.lathe((sx * 0.13, by, 0.05), [(0.09, 0.74), (0.065, 0.78), (0.06, 0.92), (0.08, 0.94), (0.05, 0.97), (0.05, 1.03), (0.0, 1.04)], Brass, 10)
    b.lathe((0.36, by - 0.02, 0.42), [(0.04, 0.7), (0.028, 0.74), (0.028, 0.86), (0.06, 0.88), (0.06, 1.02), (0.045, 1.06), (0.015, 1.08), (0.015, 1.12), (0, 1.13)], Brass, 10)
    # a handrail along each side on knobbed posts, a feed pipe that dives into the boiler
    for sx in (-1, 1):
        a = 1.02; p = lambda z, o=0.09: Vector((sx * math.sin(a) * (br + o), by + math.cos(a) * (br + o), z)); b.cyl(p(-3.5), p(0.72), 0.02, 0.02, Brass, 7)
        for z in (-3.45, -2.32, -1.17, 0.0): b.cyl(p(z, 0.0), p(z), 0.016, 0.016, Brass, 6); b.sphere(p(z), 0.036, Brass, 5, 8)
        pipe(b, [(sx * 0.86, 1.3, 0.72), (sx * 0.87, 1.3, -0.4), (sx * 0.87, 1.3, -1.5), (sx * 0.87, 1.32, -2.25), (sx * 0.84, 1.5, -2.42), (sx * 0.72, 1.72, -2.42)], 0.034, Copper, 18, 8); xlathe(b, (sx * 0.73, 1.74, -2.42), [(0, 0.05 * sx), (0.075, 0.04 * sx), (0.09, 0), (0.075, -0.05 * sx)], Brass, 10)
        # the running board with its edge, steps up at the front, wheel covers with a brass bead
        b.box((sx * 0.98, 1.0, -1.35), (0.4, 0.05, 4.2), LocoDark); b.box((sx * 1.175, 0.96, -1.35), (0.03, 0.15, 4.2), Red); b.box((sx * 1.192, 0.96, -1.35), (0.006, 0.02, 4.1), Cream)
        for k in range(12): rivet(b, (sx * 1.19, 1.015, -3.3 + 0.355 * k), (sx, 0, 0), 0.013, Brass)
        for z in (-1.6, -0.3):
            pts = [(math.sin(t) * 0.66, math.cos(t) * 0.66) for t in [lerp3(-0.78, 0.78, k / 8) for k in range(9)]]
            for k in range(8):
                (z0, y0), (z1, y1) = pts[k], pts[k + 1]; A = lambda x, zz, yy, s=1.0: V(sx * x, 0.55 + yy * s, z + zz * s)
                b.quad(A(0.76, z0, y0), A(1.09, z0, y0), A(1.09, z1, y1), A(0.76, z1, y1), Green); b.quad(A(1.09, z0, y0), A(1.09, z1, y1), V(sx * 1.09, 1.02, z + z1), V(sx * 1.09, 1.02, z + z0), Green); b.beam(A(1.095, z0, y0), A(1.095, z1, y1), 0.03, 0.035, Brass)
            shield(b, (sx * 1.09, 1.105, z), (0, 0, -sx), (sx, 0, 0), 0.13, Cream)
        # the cylinder: lagged, banded, its covers bolted on; the steam pipe down to it; slide bars and their bracket
        X = sx * 0.95; zlathe(b, (X, 0.66, 0), [(0.0, -3.13), (0.2, -3.12), (0.26, -3.08), (0.3, -3.06), (0.3, -2.98), (0.265, -2.97)], Brass, 18); zlathe(b, (X, 0.66, 0), [(0.265, -2.98), (0.265, -2.2)], Green, 18); zlathe(b, (X, 0.66, 0), [(0.265, -2.21), (0.3, -2.2), (0.3, -2.12), (0.12, -2.08), (0.07, -2.0), (0, -2.0)], LocoDark, 18)
        for z in (-2.8, -2.4): zlathe(b, (X, 0.66, z), [(0.262, -0.025), (0.28, -0.012), (0.28, 0.012), (0.262, 0.025)], Brass, 18)
        for k in range(8): a = math.tau * (k + 0.5) / 8; rivet(b, (X + 0.265 * math.cos(a), 0.66 + 0.265 * math.sin(a), -3.075), (0, 0, -1), 0.02, Steel)
        pipe(b, [(sx * 0.66, by - 0.4, -3.32), (sx * 0.86, by - 0.55, -3.24), (sx * 0.95, by - 0.76, -3.0), (sx * 0.95, 0.88, -2.8)], 0.095, LocoDark, 8, 10)
        for y in (0.56, 0.76): b.box((sx * 1.02, y, -1.6), (0.07, 0.035, 1.1), Steel)
        b.box((sx * 1.0, 0.72, -1.04), (0.06, 0.5, 0.07), LocoDark)
        # sand pipe, brake rigging, a step up to the cab
        for z in (-0.95, 0.35): b.beam((sx * 0.8, 0.9, z), (sx * 0.8, 0.42, z + 0.04), 0.05, 0.08, P.Iron)
        for (y, w) in ((0.42, 0.5), (0.72, 0.5)): b.box((sx * 1.08, y, 2.3), (0.3, 0.035, w), LocoDark)
        for z in (2.08, 2.52): b.beam((sx * 0.95, 0.92, z), (sx * 1.0, 0.4, z), 0.03, 0.05, P.Iron)
    # the cowcatcher: ribs down from the beam to a pointed shoe
    tip = []
    for i in range(-4, 5):
        x = i * 0.21; t = abs(i) / 4; b.beam((x, 0.66, -3.86), (x * 0.92, 0.16, -4.42 + 0.3 * t), 0.055, 0.05, Red); tip.append(V(x * 0.94, 0.15, -4.44 + 0.3 * t))
    for i in range(8): b.beam(tip[i], tip[i + 1], 0.06, 0.06, Red)
    b.box((0, 0.67, -3.87), (1.78, 0.1, 0.09), Red)
    cab(b)

def cab(b):
    z0, z1, y0, eave = 0.75, 2.78, 0.95, 2.72; oak = P.Wood; ow = light(P.Wood, 0.08)
    b.box((0, 1.3, (z0 + z1) / 2), (1.86, 0.1, z1 - z0), P.Wood)
    for sx in (-1, 1):
        X = sx * 0.97; m = (z0 + z1) / 2
        b.box((X, (y0 + 1.82) / 2, m), (0.08, 1.82 - y0, z1 - z0), Green); frame(b, (X + sx * 0.04, 1.4, m), (0, 0, 1), (sx, 0, 0), 1.72, 0.62, 0.022, 0.006, Cream); frame(b, (X + sx * 0.04, 1.385, m), (0, 0, 1), (sx, 0, 0), z1 - z0, 0.87, 0.035, 0.016, Brass)
        shield(b, (X + sx * 0.045, 1.42, m), (0, 0, -sx), (sx, 0, 0), 0.4, Cream)
        # the timber over it: a rail, posts, an arch with a keystone, plaster in the corners
        b.round_box((X + sx * 0.02, 1.86, m), (0.17, 0.11, z1 - z0 + 0.12), 0.03, oak, 2); b.round_box((X, eave - 0.05, m), (0.15, 0.14, z1 - z0 + 0.12), 0.03, oak, 2)
        for z in (z0 + 0.07, m + 0.05, z1 - 0.07): b.round_box((X, 2.28, z), (0.14, 0.86, 0.14), 0.03, oak, 2)
        for (a, c_) in ((z0 + 0.14, m - 0.02), (m + 0.12, z1 - 0.14)):
            for (z, d) in ((a, 1), (c_, -1)): b.sweep([(X, 2.3, z), (X, 2.5, z + d * 0.06), (X, 2.62, z + d * 0.2), (X, 2.66, z + d * 0.36)], [0.045] * 4, [0.05] * 4, ow, 8, 3)
        # a flower box hangs under the front window; the lantern by the back post
        flower_box(b, V(X + sx * 0.05, 1.93, z0 + 0.52), V(0, 0, -sx), V(sx, 0, 0), 0.72, 5 + sx)
    # the front wall: green below the boiler's top, plaster between the timbers above, two round brass-rimmed windows
    b.box((0, (y0 + 2.0) / 2, z0), (1.94, 2.0 - y0, 0.08), Green); b.box((0, 2.36, z0), (1.94, 0.74, 0.07), Cream)
    apex = 3.5
    b._emit([V(-1.0, eave, z0 - 0.035), V(1.0, eave, z0 - 0.035), V(0, apex - 0.05, z0 - 0.035)], [(0, 1, 2)], Cream, False); b._emit([V(-1.0, eave, z0 + 0.035), V(1.0, eave, z0 + 0.035), V(0, apex - 0.05, z0 + 0.035)], [(0, 1, 2)], Cream, False)
    b.round_box((0, eave - 0.04, z0 - 0.02), (2.06, 0.13, 0.15), 0.03, oak, 2); b.round_box((0, eave - 0.04, z1 - 0.02), (2.06, 0.13, 0.13), 0.03, oak, 2); b.round_beam((0, eave, z0 - 0.02), (0, apex - 0.1, z0 - 0.02), 0.13, 0.13, oak, 0.03) if hasattr(b, 'round_beam') else b.beam((0, eave, z0 - 0.02), (0, apex - 0.1, z0 - 0.02), 0.13, 0.13, oak)
    for sx in (-1, 1): b.beam((sx * 0.62, eave, z0 - 0.02), (sx * 0.08, apex - 0.35, z0 - 0.02), 0.1, 0.1, oak); 
    for sx in (-0.66, 0.66): zlathe(b, (sx, 2.4, z0 - 0.04), [(0.19, 0), (0.19, -0.012), (0, -0.016)], P.Glass, 16); zlathe(b, (sx, 2.4, z0 - 0.04), [(0.19, 0), (0.18, -0.035), (0.215, -0.05), (0.24, -0.03), (0.235, 0)], Brass, 16); b.box((sx, 2.4, z0 - 0.065), (0.38, 0.018, 0.014), LocoDark); b.box((sx, 2.4, z0 - 0.065), (0.018, 0.38, 0.014), LocoDark)
    # the back of the boiler: the fire door, gauges, the regulator
    zlathe(b, (0, 1.95, z0 + 0.04), [(0.6, 0), (0.6, 0.05), (0.54, 0.08), (0, 0.08)], LocoDark, 20); b.round_box((0, 1.68, z0 + 0.14), (0.36, 0.26, 0.05), 0.02, P.Iron, 1); b._emit([V(-0.13, 1.62, z0 + 0.17), V(0.13, 1.62, z0 + 0.17), V(0.13, 1.73, z0 + 0.17), V(-0.13, 1.73, z0 + 0.17)], [(0, 1, 2, 3)], hexc('#ff9a3c'), False)
    for (x, y, r) in ((-0.28, 2.2, 0.1), (0.0, 2.3, 0.12), (0.3, 2.18, 0.09)): zlathe(b, (x, y, z0 + 0.12), [(r, 0), (r, 0.05), (r * 0.8, 0.06), (r * 0.78, 0.045), (0, 0.045)], Brass, 12); zlathe(b, (x, y, z0 + 0.12), [(r * 0.76, 0.05), (0, 0.05)], P.White, 12); b.beam((x, y, z0 + 0.175), (x + r * 0.4, y + r * 0.4, z0 + 0.175), 0.012, 0.012, Red)
    b.sweep([(-0.34, 2.0, z0 + 0.2), (-0.1, 1.98, z0 + 0.24), (0.3, 2.02, z0 + 0.24)], [0.026, 0.022, 0.03], [0.026, 0.022, 0.03], Red, 8)
    # the roof: clay tiles over a boarded gable, bell-cast at the eaves, carved boards, brass finials
    W, zf, zb = 1.24, z0 - 0.28, z1 + 0.22; H_ = apex - eave
    for sx in (-1, 1):
        def at(u, t, sx=sx): x = 1 - t; return V(sx * W * x, eave - 0.06 + H_ * (1 - x ** 0.86) + 0.0, lerp3(zf, zb, u if sx > 0 else 1 - u))
        n = V(sx * H_, W, 0).normalized(); tiles(b, at, n, 'rooftiles', hexc('#c9583a'), 11 + sx, lambda t: 0.06)
        b.quad(at(0, 0), at(1, 0), at(1, 1), at(0, 1), ow)
        for u in (0, 1):
            for k in range(5):
                p, q = at(u, k / 5), at(u, (k + 1) / 5); b.beam(p + n * 0.02, q + n * 0.02, 0.07, 0.17, oak)
    ridge_caps(b, V(0, apex + 0.02, zf + 0.04), V(0, apex + 0.02, zb - 0.04), hexc('#b8492f'), 4, 0.13)
    for z in (zf, zb): b.lathe((0, apex, z), [(0.0, -0.3), (0.05, -0.22), (0.035, -0.1), (0.05, 0.12), (0.035, 0.18), (0.075, 0.25), (0.06, 0.31), (0.02, 0.36), (0.0, 0.46)], Brass, 10)

def rods(b):
    """What the wheels move: the coupling rod, the main rod and the crosshead (each a mesh of its own in the game)."""
    ang = 0.6; off = V(0, math.sin(ang) * 0.3, math.cos(ang) * 0.3)
    for sx in (-1, 1):
        x = sx * 0.88
        for z in (-1.6, -0.3, 1.0): xlathe(b, V(x, 0.55, z) + off, [(0, -0.05 * sx), (0.1, -0.045 * sx), (0.1, 0.045 * sx), (0.06, 0.06 * sx), (0, 0.065 * sx)], Steel, 10)
        for a, c_ in ((-1.6, -0.3), (-0.3, 1.0)): b.box(V(x, 0.55, (a + c_) / 2) + off, (0.04, 0.11, c_ - a - 0.1), Steel); b.box(V(x + sx * 0.022, 0.55, (a + c_) / 2) + off, (0.006, 0.05, c_ - a - 0.35), Red)
        pin = V(sx * 0.98, 0.55, -0.3) + off; h = pin.y - 0.66; cz = pin.z - math.sqrt(1.15 ** 2 - h * h); cr = V(sx * 1.0, 0.66, cz)
        xlathe(b, pin, [(0, -0.05 * sx), (0.12, -0.04 * sx), (0.12, 0.04 * sx), (0.07, 0.055 * sx), (0, 0.06 * sx)], Steel, 12); b.beam(pin, cr, 0.045, 0.12, Steel); b.round_box(cr, (0.1, 0.2, 0.24), 0.02, P.Iron, 1); b.cyl(cr, (sx * 0.95, 0.66, cz - 0.8), 0.035, 0.035, Steel, 8)

def axle(b, r, driving, z):
    x = 0.68; col = Red if driving else light(LocoDark, 0.05); n = 12 if driving else 8
    with b.push((0, r, z)):
        b.cyl((-x, 0, 0), (x, 0, 0), 0.06, 0.06, P.Iron, 8)
        for sx in (-1, 1):
            o = sx * x; xlathe(b, (o, 0, 0), [(r * 0.8, -0.05 * sx), (r * 0.8, 0.05 * sx), (r * 0.86, 0.06 * sx), (r * 0.93, 0.06 * sx)], col, 24); xlathe(b, (o, 0, 0), [(r * 0.8, -0.05 * sx), (r * 0.93, -0.06 * sx)], col, 24)
            xlathe(b, (o, 0, 0), [(r * 0.92, 0.07 * sx), (r, 0.065 * sx), (r, -0.05 * sx), (r + 0.045, -0.06 * sx), (r + 0.045, -0.1 * sx), (r * 0.9, -0.1 * sx)], Steel, 24); xlathe(b, (o, 0, 0), [(0, 0.13 * sx), (r * 0.12, 0.125 * sx), (r * 0.16, 0.09 * sx), (r * 0.24, 0.07 * sx), (r * 0.24, -0.06 * sx)], Brass if driving else P.Iron, 12)
            for k in range(n):
                a = math.tau * (k + 0.5) / n; d = V(0, math.cos(a), math.sin(a)); b.sweep([V(o, 0, 0) + d * r * 0.18, V(o, 0, 0) + d * r * 0.5, V(o, 0, 0) + d * r * 0.83], [r * 0.055, r * 0.045, r * 0.06], [0.034, 0.026, 0.034], col, 6)
            if driving:                                     # the balance weight across from the crank, and the crank
                w = [V(o + sx * 0.045, -math.cos(t) * r * 0.82, math.sin(t) * r * 0.82) for t in [lerp3(-0.62, 0.62, k / 6) for k in range(7)]]; b._emit(w, [tuple(range(7))], col, False); b._emit([p - V(sx * 0.09, 0, 0) for p in w], [tuple(range(7))], col, False)
                b.quad(w[0], w[-1], w[-1] - V(sx * 0.09, 0, 0), w[0] - V(sx * 0.09, 0, 0), col); b.sweep([V(o + sx * 0.05, 0, 0), V(o + sx * 0.05, r * 0.55, 0)], [0.1, 0.08], [0.035, 0.03], col, 10); b.cyl((o + sx * 0.06, r * 0.55, 0), (o + sx * 0.32, r * 0.55, 0), 0.045, 0.045, Steel, 8)

def coal(b, c, sx, sz, n, seed):
    for i in range(n):
        x, z = (H(seed, i) - 0.5) * 2, (H(seed + 1, i) - 0.5) * 2; h = 0.34 * (1 - x * x) * (1 - z * z * 0.8); s = 0.12 + 0.08 * H(seed + 2, i)
        b.lump(c + V(x * sx, h, z * sz), (s * 1.2, s, s * 1.1), shade(hexc('#2c2e36'), 0.1 * H(seed + 3, i)), seed + i, 0, 0.25, 0.12)

def tender(b):
    ln = 4.2; chassis(b, ln); L_, W = 3.75, 1.0
    for z in (-1.2, 1.2): springs(b, z, 0.4)
    b.box((0, 0.97, 0), (2.1, 0.07, L_ + 0.06), LocoDark); b.box((0, 0.97, 0), (2.12, 0.02, L_ + 0.08), Brass)
    # a tank with rounded corners that flares out at its top, lined, riveted, a brass coping
    prof = [(0.0, 1.0), (0.0, 1.86), (0.03, 1.98), (0.1, 2.1), (0.115, 2.16)]
    def outline(o, y, m=6):
        R = 0.22; P_ = []
        for (cx, cz, a0) in ((W - R, L_ / 2 - R, 0), (-W + R, L_ / 2 - R, 90), (-W + R, -L_ / 2 + R, 180), (W - R, -L_ / 2 + R, 270)):
            for k in range(m): a = math.radians(a0 + 90 * k / (m - 1)); P_.append(V(cx + math.cos(a) * (R + o), y, cz + math.sin(a) * (R + o)))
        return P_
    rows = [outline(o, y) for o, y in prof]; N = len(rows[0])
    for i in range(len(rows) - 1):
        for j in range(N): b.quad(rows[i][j], rows[i][(j + 1) % N], rows[i + 1][(j + 1) % N], rows[i + 1][j], Green)
    top = rows[-1]; inn = outline(-0.06, 2.1); b._emit(inn, [tuple(range(N))], LocoDark, False)
    for j in range(N): b.beam(top[j], top[(j + 1) % N], 0.05, 0.05, Brass); b.quad(top[j], top[(j + 1) % N], inn[(j + 1) % N], inn[j], GreenD)
    for sx in (-1, 1):
        for z in (-0.92, 0.92): frame(b, (sx * W, 1.45, z), (0, 0, 1), (sx, 0, 0), 1.35, 0.68, 0.022, 0.006, Cream)
        for z in (-1.72, 0, 1.72):
            for k in range(6): rivet(b, (sx * W, 1.08 + 0.15 * k, z), (sx, 0, 0), 0.016, light(Green, 0.12))
        shield(b, (sx * W, 1.47, -0.92), (0, 0, -sx), (sx, 0, 0), 0.42, Cream); wheel_emblem(b, (sx * W, 1.46, 0.92), sx)
        for z in (-1.3, -0.45, 0.45, 1.3): b.cyl((sx * 1.05, 2.14, z), (sx * 1.05, 2.36, z), 0.016, 0.016, Brass, 6); b.sphere((sx * 1.05, 2.37, z), 0.032, Brass, 5, 7)
        b.cyl((sx * 1.05, 2.37, -1.35), (sx * 1.05, 2.37, 1.35), 0.018, 0.018, Brass, 7)
    coal(b, V(0, 2.12, -0.35), 0.72, 1.2, 46, 3)
    b.round_box((0, 2.2, 1.35), (1.7, 0.22, 0.66), 0.04, GreenD, 2); b.lathe((0.45, 2.3, 1.35), [(0.2, 0), (0.2, 0.07), (0.23, 0.08), (0.23, 0.12), (0.12, 0.17), (0.03, 0.18), (0.045, 0.22), (0, 0.24)], Brass, 14); b.round_box((-0.42, 2.38, 1.35), (0.62, 0.2, 0.4), 0.03, P.Wood, 2)
    for x in (-0.62, -0.22): b.box((x, 2.385, 1.35), (0.05, 0.215, 0.42), P.Iron)
    for sx in (-1, 1): b.beam((sx * 0.3, 0.9, 1.95), (sx * 0.3, 2.35, 2.0), 0.04, 0.05, P.Iron)
    for k in range(5): b.cyl((-0.3, 1.1 + 0.26 * k, 1.965), (0.3, 1.1 + 0.26 * k, 1.965), 0.018, 0.018, P.Iron, 6)

def wheel_emblem(b, c, sx):
    c = Vector(c)
    for k in range(16): a, e = math.tau * k / 16, math.tau * (k + 1) / 16; b.beam(c + V(sx * 0.012, math.sin(a) * 0.2, math.cos(a) * 0.2), c + V(sx * 0.012, math.sin(e) * 0.2, math.cos(e) * 0.2), 0.024, 0.03, Brass)
    for k in range(8): a = math.tau * k / 8; b.beam(c + V(sx * 0.01, 0, 0), c + V(sx * 0.01, math.sin(a) * 0.19, math.cos(a) * 0.19), 0.018, 0.02, Brass)
    b.sphere(c, 0.05, Brass, 5, 8)

def carriage(b, style):
    ln_ = 7.6; trim = TRIM[style]; chassis(b, ln_); ln = ln_ - 0.3; w = 2.15; X = w / 2 - 0.05; roofc = mix(hexc('#6b5a4a'), trim, 0.25); oak = P.Wood; dk = dark(trim, 0.25)
    for z in (-2.7, -2.0, 2.0, 2.7): springs(b, z, 0.4)
    b.box((0, FloorY - 0.05, 0), (w, 0.1, ln), P.WoodLight)
    for k in range(9): b.box((lerp3(-0.95, 0.95, k / 8), FloorY + 0.001, 0), (0.012, 0.004, ln), dark(P.WoodLight, 0.35))
    posts = (-ln / 2 + 0.06, -2.2, -0.75, 0.75, 2.2, ln / 2 - 0.06)
    for sx in (-1, 1):
        for sz in (-1, 1):
            za, zb = sz * 0.75, sz * ln / 2; zc = (za + zb) / 2; zl = abs(zb - za)
            # tongue and groove boards that belly out a little, a rail, a sill, painted panels between the posts
            g = [(0.0, FloorY), (0.035, FloorY + 0.14), (0.04, FloorY + 0.32), (0.015, FloorY + 0.56), (0.0, FloorY + 0.6)]
            for i in range(4): 
                (o0, y0), (o1, y1) = g[i], g[i + 1]; b.quad(V(sx * (X + 0.03 + o0), y0, za), V(sx * (X + 0.03 + o0), y0, zb), V(sx * (X + 0.03 + o1), y1, zb), V(sx * (X + 0.03 + o1), y1, za), Cream)
            b.box((sx * (X - 0.01), FloorY + 0.3, zc), (0.03, 0.6, zl), oak)
            b.round_box((sx * X, FloorY + 0.64, zc), (0.17, 0.09, zl + 0.04), 0.03, trim, 2); b.round_box((sx * (X + 0.03), FloorY + 0.03, zc), (0.13, 0.13, zl + 0.02), 0.03, trim, 2)
            for (p0, p1) in ((0.75, 2.2), (2.2, ln / 2 - 0.06)):
                m = sz * (p0 + p1) / 2; W_ = p1 - p0 - 0.22; frame(b, (sx * (X + 0.068), FloorY + 0.33, m), (0, 0, 1), (sx, 0, 0), W_, 0.34, 0.028, 0.012, trim)
                b.sphere((sx * (X + 0.07), FloorY + 0.33, m), 0.055, Brass, 4, 10)
                for s in (-1, 1): b.sweep([(sx * (X + 0.072), FloorY + 0.33, m + s * 0.09), (sx * (X + 0.072), FloorY + 0.39, m + s * 0.24), (sx * (X + 0.072), FloorY + 0.33, m + s * 0.38), (sx * (X + 0.072), FloorY + 0.29, m + s * 0.3)], [0.018, 0.018, 0.014, 0.008], [0.008] * 4, Brass, 5)
        # turned posts with arches and pierced corners between them, over them a beam and the scalloped valance
        for z in posts: b.lathe((sx * X, FloorY + 0.66, z), [(0.075, 0), (0.075, 0.1), (0.05, 0.13), (0.065, 0.18), (0.042, 0.24), (0.05, 0.6), (0.042, 0.86), (0.065, 0.9), (0.05, 0.94), (0.075, 0.98), (0.075, 1.18)], trim, 10)
        for z in (-0.75, 0.75): b.box((sx * X, FloorY + 0.33, z), (0.13, 0.66, 0.13), trim)
        for i in range(5):
            a, c_ = posts[i], posts[i + 1]
            for (z, d) in ((a + 0.06, 1), (c_ - 0.06, -1)):
                b.sweep([(sx * X, 2.32, z), (sx * X, 2.5, z + d * 0.05), (sx * X, 2.64, z + d * 0.18), (sx * X, 2.7, z + d * 0.42)], [0.022] * 4, [0.034] * 4, Cream, 6, 3); b.sphere((sx * X, 2.63, z + d * 0.08), 0.03, Brass, 4, 7)
            if i != 2:                                       # curtains gathered at the posts
                cc = mix(trim, Cream, 0.25)
                for (z, d) in ((a + 0.07, 1), (c_ - 0.07, -1)):
                    rowsC = []
                    for (y, wd) in ((2.72, 0.3), (2.45, 0.26), (2.2, 0.15), (2.08, 0.07), (1.95, 0.12), (1.74, 0.17)): rowsC.append([V(sx * (X - 0.075 - 0.02 * math.sin(q * 2.6)), y, z + d * wd * q / 6) for q in range(7)])
                    for r in range(5):
                        for q in range(6): b.quad(rowsC[r][q], rowsC[r][q + 1], rowsC[r + 1][q + 1], rowsC[r + 1][q], shade(cc, 0.08 if q % 2 else -0.08))
                    b.cyl((sx * (X - 0.075), 2.05, z), (sx * (X - 0.075), 2.11, z + d * 0.08), 0.03, 0.03, Brass, 6)
        b.round_box((sx * X, 2.79, 0), (0.16, 0.13, ln + 0.1), 0.03, trim, 2)
        n = 26
        for k in range(n): z = lerp3(-ln / 2 - 0.12, ln / 2 + 0.12, (k + 0.5) / n); hw = (ln + 0.24) / n / 2; x = sx * (w / 2 + 0.17); b._emit([V(x, 2.87, z - hw), V(x, 2.87, z + hw), V(x, 2.76, z + hw), V(x, 2.7, z + hw * 0.6), V(x, 2.675, z), V(x, 2.7, z - hw * 0.6), V(x, 2.76, z - hw)], [tuple(range(7))], trim if k % 2 else Cream, False)
        # two steps under the door on iron straps, a grab rail on each side of it
        for (y, o) in ((0.8, 0.13), (0.5, 0.2)): b.round_box((sx * (w / 2 + o), y, 0), (0.3, 0.05, 1.2), 0.015, P.Wood, 1); b.box((sx * (w / 2 + o + 0.15), y, 0), (0.012, 0.055, 1.22), Brass)
        for z in (-0.5, 0.5): b.beam((sx * 1.0, 0.92, z), (sx * 1.24, 0.46, z), 0.05, 0.025, P.Iron)
        for z in (-0.65, 0.65): b.sweep([(sx * (X + 0.09), 1.1, z), (sx * (X + 0.15), 1.16, z), (sx * (X + 0.15), 1.6, z), (sx * (X + 0.09), 1.66, z)], [0.016] * 4, [0.016] * 4, Brass, 6)
    for sz in (-1, 1):                                        # the ends: boards, arched panels, the arms between them
        z = sz * (ln / 2 - 0.04); b.box((0, FloorY + 0.5, z), (w - 0.06, 1.0, 0.07), Cream); b.round_box((0, FloorY + 1.02, z), (w + 0.02, 0.09, 0.15), 0.03, trim, 2)
        for x in (-0.68, 0.68): frame(b, (x, FloorY + 0.5, z + sz * 0.035), (1, 0, 0), (0, 0, sz), 0.55, 0.72, 0.03, 0.014, trim)
        shield(b, (0, FloorY + 0.52, z + sz * 0.035), (-sz, 0, 0), (0, 0, sz), 0.44, trim)
    # the roof: a shallow vault of shingles, boards under it, a brass crest along the ridge
    R = w / 2 + 0.2
    for sx in (-1, 1):
        at = lambda u, t, sx=sx: V(sx * R * math.cos(t * math.pi / 2), 2.86 + 0.3 * math.sin(t * math.pi / 2), lerp3(-ln / 2 - 0.16, ln / 2 + 0.16, u if sx > 0 else 1 - u))
        shingle_vault(b, at, sx, roofc, 5 + sx)
        for k in range(6): b.quad(at(0, k / 6), at(1, k / 6), at(1, (k + 1) / 6), at(0, (k + 1) / 6), P.WoodLight)
        for u in (0, 1):
            for k in range(6): b.beam(at(u, k / 6) + V(0, 0.01, 0), at(u, (k + 1) / 6) + V(0, 0.01, 0), 0.05, 0.13, trim)
    b.cyl((0, 3.2, -ln / 2 - 0.1), (0, 3.2, ln / 2 + 0.1), 0.035, 0.035, Brass, 8)
    for k in range(17): z = lerp3(-ln / 2, ln / 2, k / 16); b.lathe((0, 3.2, z), [(0.03, 0), (0.018, 0.05), (0.036, 0.085), (0.0, 0.15)] if k % 4 else [(0.05, 0), (0.03, 0.07), (0.055, 0.13), (0.03, 0.2), (0, 0.3)], Brass, 6)
    # the benches: slatted seats and backs on carved ends, a cushion; lanterns
    for rz in Rows:
        for k in range(4): b.round_box((0, SeatY - 0.025, rz - 0.19 + 0.125 * k), (w - 0.3, 0.05, 0.11), 0.015, P.Wood, 1)
        for k in range(3): b.round_box((0, SeatY + 0.17 + 0.16 * k, rz + 0.29 + 0.02 * k), (w - 0.3, 0.12, 0.045), 0.015, P.Wood, 1)
        for sx in (-1, 0, 1): 
            x = sx * (w / 2 - 0.2); b.box((x, (FloorY + SeatY) / 2 - 0.03, rz), (0.06, SeatY - FloorY - 0.06, 0.4), P.WoodDark); b.sweep([(x, SeatY - 0.05, rz + 0.25), (x, SeatY + 0.3, rz + 0.33), (x, SeatY + 0.62, rz + 0.36)], [0.035] * 3, [0.04] * 3, P.WoodDark, 6, 3); b.sphere((x, SeatY + 0.66, rz + 0.365), 0.048, Brass, 5, 8)
    for z in (-1.7, 1.7): lantern(b, V(0, 3.02, z))

def shingle_vault(b, at, sx, col, seed):
    """Courses of shingles round a vault: each with its lip."""
    R = 5; M = 22
    for r in range(R):
        t0, t1 = r / R - (0.03 if r == 0 else 0.02), (r + 1) / R
        for i in range(M):
            o = 0.5 if r & 1 else 0; u0, u1 = max(0, (i - o) / M), min(1, (i + 1 - o) / M) if i < M - 1 or not r & 1 else 1.0; c = shade(col, (H(seed + r, i) - 0.5) * 0.24); lo = 0.05 + 0.014 * H(seed + 9 + r, i)
            nn = lambda t: V(sx * math.cos(t * math.pi / 2) * 0.35, 0.4 + math.sin(t * math.pi / 2), 0).normalized()
            j = 0.012 * H(seed + 5 + r, i); A, B_ = at(u0 + 0.0008, t0 - j) + nn(t0) * lo, at(u1 - 0.0008, t0 - j) + nn(t0) * lo; C_, D = at(u1, t1) + nn(t1) * 0.02, at(u0, t1) + nn(t1) * 0.02; b.quad(A, B_, C_, D, c); b.quad(A, B_, B_ - nn(t0) * 0.05, A - nn(t0) * 0.05, dark(c, 0.35))

def lantern(b, p):
    b.cyl(p, p - V(0, 0.2, 0), 0.012, 0.012, P.Iron, 5); q = p - V(0, 0.5, 0)
    b.lathe(tuple(q), [(0, 0.34), (0.03, 0.32), (0.04, 0.28), (0.13, 0.2), (0.14, 0.18), (0.11, 0.17)], Brass, 8); b.lathe(tuple(q), [(0.095, 0.17), (0.105, 0.0)], P.Glass, 8); b.lathe(tuple(q), [(0.12, 0.0), (0.13, -0.02), (0.09, -0.05), (0.02, -0.08), (0, -0.1)], Brass, 8)
    for k in range(4): a = math.tau * k / 4 + 0.4; b.cyl(q + V(math.cos(a) * 0.1, 0.17, math.sin(a) * 0.1), q + V(math.cos(a) * 0.112, 0, math.sin(a) * 0.112), 0.009, 0.009, P.Iron, 4)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('TrainLook', (14, 14, 9), (0.55, 0.52, 0.45), 'Grass'); AX = {'loco': ((-3.0, 0.32, 0), (-1.6, 0.55, 1), (-0.3, 0.55, 1), (1.0, 0.55, 1), (2.5, 0.36, 0)), 'tender': ((-1.2, 0.4, 0), (1.2, 0.4, 0)), 'car': tuple((z, 0.4, 0) for z in (-2.7, -2.0, 2.0, 2.7))}
    def one(nm, fn, *a):
        b = FB(); fn(b, *a)
        n0 = sum(len(f) - 2 for f in b.f)
        if nm == 'loco': rods(b)
        for z, r, d in AX[nm]: axle(b, r, bool(d), z)
        b.build(nm, 0); print(nm, 'body', n0, 'all', sum(len(f) - 2 for f in b.f), 'triangles'); return [o for o in sc.collection.objects if o.name.startswith(nm)]
    if VIEW in ('loco', 'cab'): one('loco', loco)
    if VIEW == 'tender': one('tender', tender)
    if VIEW in ('car', 'inside'): one('car', carriage, 0)
    b = FB()
    for sx in (-1, 1): b.box((sx * 0.75, -0.07, 0), (0.07, 0.14, 24), Steel)
    for k in range(-14, 15): b.box((0, -0.2, k * 0.8), (2.4, 0.14, 0.24), P.WoodDark)
    b.build('rails', 0)
    for o in sc.collection.objects:
        if o.type == 'MESH' and o.name == 'Grass' or o.name.startswith('Ground'): o.location.z = -0.28
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    # (Blender: x, -z, y)
    at, frm, ln = {'loco': ((0, 0.6, 1.55), (6.2, 8.4, 3.2), 42), 'cab': ((0.2, -1.6, 1.9), (4.6, -4.8, 3.2), 45), 'tender': ((0, 0, 1.3), (4.6, 5.2, 3.4), 45), 'car': ((0, 0, 1.7), (6.4, 7.2, 3.3), 42), 'inside': ((0, -1, 1.7), (0.2, 3.4, 2.5), 24)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
