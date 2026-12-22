# The horse as it runs: one skin over trunk, neck and legs (a distance field of its muscles, meshed by surface nets), bent
# by a skeleton: spine, neck, tail, and legs with a real horse's joints (elbow, knee, fetlock; stifle, hock, fetlock). The
# gaits come from how fast it goes for the length of its legs: walk (four beats), trot (diagonal pairs), canter (three
# beats), gallop (four, and a moment in the air), each hoof standing still on the ground while it carries.
# Ports to Scripts/Ambient/Model/Gait.cs (the gaits and the legs' joints), Horses/Model/HorseFrame.cs (its bones, its pose)
# and Scripts/Ambient/AnimalMeshes.HorseSkin.cs (the skin). Game metres, y up, front at -z. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/horserun.py -- OUT.png VIEW SAMPLES W H
#   VIEW: stand (three sides), walk, trot, canter, gallop (eight moments of a stride), check (prints how the hooves slip)
import sys, os, math
import numpy as np
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'animallook.py').read().rsplit('if bpy.app.background:', 1)[0])

# ------------------------------------------------------------------ the gaits (Model/Gait.cs)
G9 = 9.81
def sm(x): x = clamp(x); return x * x * (3 - 2 * x)
def ramp(x, *k):
    """Piecewise linear: k = (x0, y0), (x1, y1)..."""
    if x <= k[0][0]: return k[0][1]
    for (x0, y0), (x1, y1) in zip(k, k[1:]):
        if x <= x1: return y0 + (y1 - y0) * (x - x0) / (x1 - x0)
    return k[-1][1]
# legs: LF RF LH RH; when each lands in the stride for walk, trot, canter, gallop (unwrapped, so one gait slides into the next)
LAND = [(0.75, 1.00, 0.60, 0.55), (0.25, 0.50, 0.30, 0.42), (0.50, 0.50, 0.30, 0.12), (0.0, 0.0, 0.0, 0.0)]
class Gait:
    """v: speed over sqrt(g * leg), the same for a mouse and a horse."""
    @staticmethod
    def kind(v): return ramp(v, (1.0, 0), (1.35, 1), (2.3, 1), (2.85, 2), (3.7, 2), (4.4, 3))
    @staticmethod
    def duty(v): return ramp(v, (0, .70), (.75, .62), (1.0, .56), (1.35, .43), (1.8, .38), (2.3, .33), (3.2, .24), (4.7, .185), (7, .14))
    @staticmethod
    def reach(v): return ramp(v, (2.8, 1.0), (4.6, 1.07)) * math.tanh(2.2 * v)            # how far a hoof travels under the body while it carries (legs)
    @staticmethod
    def rate(v): return v * Gait.duty(v) / max(Gait.reach(v), 1e-3)   # strides per sqrt(leg / g)
    def __init__(s, v):
        s.v = v; s.k = Gait.kind(v); s.D = Gait.duty(v); s.T = Gait.reach(v); g = min(v / .25, 1)
        i = min(int(s.k), 2); f = s.k - i; s.land = [lerp(l[i], l[i + 1], f) for l in LAND]
        s.walk = clamp(1 - s.k); s.trot = clamp(1 - abs(s.k - 1)); s.run = clamp(s.k - 1); s.gal = clamp(s.k - 2); s.g = g
    def foot(s, i, ph):
        """Where hoof i is: (z behind its place under the shoulder, y over the ground, how far it is tipped onto its toe), in legs."""
        u = (ph - s.land[i]) % 1.0; fore = i < 2; T = s.T; D = s.D; z0 = -(.04 if fore else .02) * s.run
        if u < D:
            t = u / D; toe = sm((t - .66) / .34); return (z0 + T * (t - .5), 0.0, toe * (.62 if fore else .55) * s.g, True)
        t = (u - D) / (1 - D); m = T * (1 - D) / D                 # (it leaves the ground at the ground's speed, and lands so)
        tg0 = min(m, .55 + .35 * s.run) * 1.0; tg1 = min(m, .4 + .5 * s.run)
        h00 = 2 * t ** 3 - 3 * t * t + 1; h10 = t ** 3 - 2 * t * t + t; h01 = 1 - h00; h11 = t ** 3 - t * t
        z = z0 + T * .5 * h00 + tg0 * h10 - T * .5 * h01 + tg1 * h11
        lift = lerp(.13, .20, s.trot) if s.k <= 1 else lerp(.20, .30, s.run)
        lift *= 1.0 if fore else .82
        pk = .42 if fore else .38; a = t / (2 * pk) if t < pk else .5 + (t - pk) / (2 * (1 - pk)); y = lift * math.sin(math.pi * a) ** 1.25 * s.g
        tip = lerp(.62 if fore else .55, 0, sm(t / .12)) + (1.15 + .5 * s.run) * math.sin(math.pi * clamp(t / .78)) ** 1.1 * (1 if fore else .8) - .16 * math.sin(math.pi * clamp((t - .74) / .26)) * (1 + s.run)
        return (z, y, tip * s.g, False)
    def body(s, ph):
        """The trunk's height, pitch (nose up), roll, yaw, the spine's bend (+ gathered) and the neck's nod (+ down)."""
        c = lambda k, at: math.cos(math.tau * k * (ph - at)); r = s.run; g = s.g
        y = -.018 * g * s.walk * c(2, .10) - .028 * s.trot * c(2, .19) + r * (lerp(.035, .045, s.gal) * c(1, lerp(.84, .90, s.gal)))
        y -= .02 * g * s.walk + .045 * s.trot + .065 * r                                     # it lies lower as it stretches out
        pitch = .012 * g * s.walk * c(2, .3) + .012 * s.trot * c(2, 0) + r * lerp(.10, .075, s.gal) * c(1, .13)
        bend = r * lerp(.11, .17, s.gal) * c(1, lerp(.90, .93, s.gal))
        roll = .022 * g * s.walk * c(1, .10) + .012 * s.trot * c(1, .1); yaw = .025 * g * s.walk * c(1, .35)
        nod = .07 * g * s.walk * c(2, .48) + .03 * s.trot * c(2, .28) + r * (.10 + .04 * s.gal) * c(1, .60)
        return y, pitch, roll, yaw, bend, nod

def rot(p, a):
    """(y, z) turned about x by a (+: its lower end swings forward)."""
    c, q = math.cos(a), math.sin(a); return (p[0] * c - p[1] * q, p[0] * q + p[1] * c)
class Leg:
    """A chain of three bones in the leg's plane, (y, z) each as it stands, that folds by one number: the second turns by c1 * q
    against the first, the third by c2 * q. solve() gives their turns that put its end at a place."""
    def __init__(s, v0, v1, v2, c1, c2, q0, q1): s.v = (v0, v1, v2); s.c = (c1, c2); s.q = (q0, q1)
    def end(s, q):
        a, b, c = s.v; p = rot(b, s.c[0] * q); r = rot(c, s.c[1] * q); return (a[0] + p[0] + r[0], a[1] + p[1] + r[1])
    def solve(s, y, z):
        d = math.hypot(y, z); lo, hi = s.q; L = lambda q: math.hypot(*s.end(q))
        if d >= L(lo): q = lo
        elif d <= L(hi): q = hi
        else:
            for _ in range(18):
                m = (lo + hi) / 2; lo, hi = (m, hi) if L(m) > d else (lo, m)
            q = (lo + hi) / 2
        e = s.end(q); a = math.atan2(-z, -y) - math.atan2(-e[1], -e[0]); short = d - math.hypot(*e)
        return a, a + s.c[0] * q, a + s.c[1] * q, max(0, short)

# ------------------------------------------------------------------ the horse's bones (Horses/Model/HorseFrame.cs), standing square
LEG = .94                                                          # its leg's length for the gaits: the height of its hips
FS, FE, FK, FF, FT = (1.02, -.47), (.80, -.41), (.475, -.445), (.15, -.45), (0, -.515)     # shoulder, elbow, knee, fetlock, toe
HS, HE, HK, HF, HT = (1.03, .43), (.80, .335), (.50, .60), (.15, .555), (0, .49)             # hip, stifle, hock, fetlock, toe
LX = (.185, .18)
sub = lambda a, b: (a[0] - b[0], a[1] - b[1])
FORE = Leg(sub(FE, FS), sub(FK, FE), sub(FF, FK), .75, -1.0, -.16, 1.55); GLIDE = (.075, .045)   # (the shoulder blade glides over the ribs, the pelvis tips)
HIND = Leg(sub(HE, HS), sub(HK, HE), sub(HF, HK), -1.0, .12, -.25, 1.35)
SPINE, CROUP, CHEST = (1.12, 0), (1.12, .20), (1.12, -.20)
NECK = [(1.24, -.56), (1.52, -.75), (1.85, -.965)]                  # its foot, its middle, the poll
TAIL = [(1.32, .82), (1.27, 1.0), (1.03, 1.10), (.76, 1.09)]
BONES = ['loin', 'croup', 'chest', 'neck0', 'neck1', 'head', 'tail0', 'tail1', 'tail2', 'tail3'] + [n + str(j) for n in ('lf', 'rf', 'lh', 'rh') for j in range(4)]
PARENT = [-1, 0, 0, 2, 3, 4, 1, 6, 7, 8]
REST = [SPINE, CROUP, CHEST] + NECK + TAIL
for i in range(4):
    fore = i < 2; base = 10 + 4 * i; PARENT += [2 if fore else 1, base, base + 1, base + 2]; REST += [FS, FE, FK, FF] if fore else [HS, HE, HK, HF]
SIDE = [0] * 10 + [x for i in range(4) for x in [(-1 if i % 2 == 0 else 1) * LX[i // 2]] * 4]
def pose(v, ph):
    """Every bone's turn about x in the world, and its place, at a moment of the stride; and how short each leg falls."""
    g = Gait(v); y, pitch, roll, yaw, bend, nod = g.body(ph); y *= LEG
    turn = [0.0] * len(BONES); at = [None] * len(BONES)
    turn[0] = pitch; at[0] = (SPINE[0] + y, SPINE[1])
    def child(i, a): p = PARENT[i]; o = rot(sub(REST[i], REST[p]), turn[p]); at[i] = (at[p][0] + o[0], at[p][1] + o[1]); turn[i] = a
    child(1, pitch + bend); child(2, pitch - bend * .55)
    r = g.run; child(3, turn[2] - (.10 * g.trot * 0 + .26 * r + .10 * g.gal) - nod); child(4, turn[3] - .10 * r + nod * .3); child(5, turn[4] + .20 * r + nod * .5 + .02)
    t = [.02 + .10 * g.trot + .42 * r + .12 * g.gal, .03 + .10 * g.trot + .30 * r + .12 * g.gal, .22 * r, .12 * r]; acc = 0
    for j in range(4): acc += t[j] * (.75 if j else 1) - .09 * r * math.sin(math.tau * (ph - .12 * j)); child(6 + j, turn[1] - acc)
    slip = []
    for i in range(4):
        fore = i < 2; b = 10 + 4 * i; child(b, 0); z, h, tip, down = g.foot(i, ph); chain, F, T = (FORE, FF, FT) if fore else (HIND, HF, HT)
        toe = (h * LEG, T[1] + z * LEG); f = rot(sub(F, T), -tip); f = (toe[0] + f[0], toe[1] + f[1])          # the fetlock, over the toe
        a0, a1, a2, short = chain.solve(f[0] - at[b][0], f[1] - at[b][1])
        if short > 0: d = math.hypot(f[0] - at[b][0], f[1] - at[b][1]); m = min(short, GLIDE[i // 2]) / d; at[b] = (at[b][0] + (f[0] - at[b][0]) * m, at[b][1] + (f[1] - at[b][1]) * m); short = max(0, short - GLIDE[i // 2])
        turn[b] = a0; child(b + 1, a1); child(b + 2, a2)
        # (a leg too short for the stride hangs: its pastern goes with it)
        child(b + 3, -tip); slip.append(short if down else 0)
    return turn, at, slip


# ------------------------------------------------------------------ the skin: a field of its muscles (AnimalMeshes.HorseSkin.cs)
COAT, POINTS, MANE, MUZZLE, HOOF = hexc('#b9733f'), dark(hexc('#b9733f'), .28), hexc('#2b211d'), mix(hexc('#b9733f'), hexc('#d8b7a6'), .45), dark(hexc('#b9733f'), .52)
TRUNK = smooth([(1.115, -.66, .20, .245), (1.075, -.44, .30, .335), (1.055, -.14, .335, .35), (1.065, .16, .335, .325), (1.10, .44, .315, .315), (1.115, .70, .235, .25)], 24)
NK = smooth([(1.13, -.44, .235, .33), (1.36, -.63, .195, .27), (1.62, -.80, .15, .205), (1.86, -.955, .125, .165)], 12)
def smin(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)
def ell(P, c, r):
    q = (P - np.array(c)) / np.array(r); k0 = np.sqrt((q * q).sum(-1)); k1 = np.sqrt(((q / np.array(r)) ** 2).sum(-1)); return k0 * (k0 - 1) / np.maximum(k1, 1e-6)
def cone(P, a, b, ra, rb, flat=1.0):
    """A tapered limb from a to b; flat < 1: that much thinner across (x)."""
    a, b = np.array(a), np.array(b); w = np.array([1 / flat, 1, 1]); q = (P - a) * w; d = (b - a) * w; t = np.clip((q @ d) / (d @ d), 0, 1); return (np.linalg.norm(q - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)) * (flat if flat < 1 else 1)
def field(P):
    A = P.copy(); A[..., 0] = np.abs(A[..., 0]); x, y, z = A[..., 0], A[..., 1], A[..., 2]
    zs = np.array([k[1] for k in TRUNK]); Y, W, D = (np.interp(z, zs, [k[c] for k in TRUNK]) for c in (0, 2, 3)); over = np.maximum(np.maximum(zs[0] - z, z - zs[-1]), 0) / .19
    n = 2.25; k = ((x / W) ** n + (np.abs(y - Y) / D) ** n) ** (1 / n); d = (np.sqrt(k * k + over * over) - 1) * np.minimum(W, D) * .92
    # the withers, the loin's fall, the croup's two halves, the point of the hip, the breast's two muscles, the belly's tuck
    d = smin(d, ell(A, (0, 1.36, -.36), (.075, .095, .22)), .10); d = smin(d, ell(A, (.12, 1.20, .50), (.175, .215, .29)), .09); d = smin(d, ell(A, (.23, 1.24, .30), (.06, .07, .08)), .10)
    d = smin(d, ell(A, (.105, 1.02, -.66), (.125, .17, .13)), .06)
    # the neck
    e = np.full(d.shape, 9.0)
    for (y0, z0, w0, d0), (y1, z1, w1, d1) in zip(NK, NK[1:]): e = np.minimum(e, cone(A, (0, y0, z0), (0, y1, z1), d0, d1, (w0 / d0 + w1 / d1) / 2))
    d = smin(d, e, .14)
    # before: the shoulder blade, the arm's bulge, forearm, knee, cannon and its tendon, fetlock, pastern
    X = LX[0]; f = ell(A, (.205, 1.10, -.455), (.095, .235, .165)); f = smin(f, ell(A, (.215, .885, -.475), (.095, .155, .125)), .07); f = smin(f, ell(A, (.20, .87, -.33), (.075, .13, .10)), .07)
    f = smin(f, cone(A, (X + .015, .82, -.43), (X, .56, -.445), .118, .068), .06); f = smin(f, cone(A, (X, .56, -.445), (X, .43, -.448), .066, .060), .03); f = smin(f, ell(A, (X, .475, -.455), (.069, .07, .069)), .03)
    f = smin(f, cone(A, (X, .43, -.446), (X, .20, -.448), .050, .046), .03); f = smin(f, cone(A, (X, .40, -.418), (X, .19, -.420), .030, .030), .03); f = smin(f, ell(A, (X, .158, -.446), (.062, .06, .066)), .03); f = smin(f, cone(A, (X, .15, -.455), (X, .07, -.497), .052, .060), .03)
    d = smin(d, f, .075)
    # behind: the haunch, the stifle, the gaskin, the hock with its point, cannon, fetlock, pastern
    X = LX[1]; f = ell(A, (.185, 1.01, .47), (.15, .27, .235)); f = smin(f, ell(A, (.205, .84, .37), (.105, .15, .13)), .08); f = smin(f, cone(A, (X + .015, .84, .47), (X, .58, .575), .135, .070), .07)
    f = smin(f, cone(A, (X, .66, .60), (X, .545, .655), .035, .036), .04); f = smin(f, ell(A, (X, .505, .605), (.066, .078, .074)), .03); f = smin(f, cone(A, (X, .47, .60), (X, .20, .562), .054, .049), .03); f = smin(f, cone(A, (X, .50, .645), (X, .20, .592), .032, .032), .03)
    f = smin(f, ell(A, (X, .158, .562), (.063, .06, .067)), .03); f = smin(f, cone(A, (X, .15, .55), (X, .07, .508), .053, .061), .03)
    return smin(d, f, .085)

def nets(cell):
    """Surface nets over the field: its vertices, drawn onto the surface, and quads."""
    lo = np.array([-.48, .04, -1.16]); n = np.ceil((np.array([.48, 2.06, 1.04]) - lo) / cell).astype(int) + 1
    g = np.stack(np.meshgrid(*[lo[i] + cell * np.arange(n[i]) for i in range(3)], indexing='ij'), -1); f = field(g); s = f < 0
    acc = np.zeros(tuple(n - 1) + (3,)); cnt = np.zeros(tuple(n - 1)); I = np.indices(tuple(n - 1)).transpose(1, 2, 3, 0).astype(float)
    corner = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
    at = lambda a, c: a[c[0]:n[0] - 1 + c[0], c[1]:n[1] - 1 + c[1], c[2]:n[2] - 1 + c[2]]
    for a in corner:
        for ax in range(3):
            if a[ax]: continue
            b = list(a); b[ax] = 1; fa, fb = at(f, a), at(f, tuple(b)); x = (fa < 0) != (fb < 0); t = np.where(x, fa / np.where(x, fa - fb, 1), 0)
            p = I + np.array(a, float); p[..., ax] += t; acc += p * x[..., None]; cnt += x
    m = cnt > 0; idx = -np.ones(m.shape, int); idx[m] = np.arange(m.sum()); P = lo + cell * acc[m] / cnt[m][:, None]
    e = .004
    grad = lambda P: np.stack([field(P + d) - field(P - d) for d in np.eye(3) * e], -1) / (2 * e)
    for _ in range(3): gr = grad(P); P = P - gr * (field(P) / np.maximum((gr * gr).sum(-1), .2))[:, None] * .8
    F = []
    for ax in range(3):
        u, w = (ax + 1) % 3, (ax + 2) % 3; a = [slice(1, n[i] - 1) for i in range(3)]; a[ax] = slice(0, n[ax] - 1); b = list(a); b[ax] = slice(1, n[ax]); x = s[tuple(a)] != s[tuple(b)]; q = np.argwhere(x); o = np.array([1, 1, 1]); o[ax] = 0; q = q + o
        for c in q:
            if not all(1 <= c[i] <= n[i] - 2 or i == ax for i in range(3)): continue
            r = []
            for du, dw in ((0, 0), (-1, 0), (-1, -1), (0, -1)): k = c.copy(); k[u] += du; k[w] += dw; r.append(int(idx[tuple(k)]))
            if min(r) >= 0: F.append(tuple(r if s[tuple(c)] else r[::-1]))
    return P, F

# ------------------------------------------------------------------ what each point of it goes along with
def bell_(d, w): return np.clip(1 - d / w, 0, 1) ** 2 * (1 + 2 * np.clip(d / w, 0, 1))
def step(x): x = np.clip(x, 0, 1); return x * x * (3 - 2 * x)
def weights(P):
    """How much each bone moves each point: along the trunk by z, up the neck, down each leg by its joints' own planes, the shoulder and the haunch going half along."""
    P = np.asarray(P); W = np.zeros((len(P), len(BONES))); x, y, z = P.T; hind = step((z + .02) / .34); fore = step((-.02 - z) / .34); W[:, 1] = hind; W[:, 2] = fore; W[:, 0] = 1 - hind - fore
    # the neck: how far up it, from its foot
    a, b, c = (np.array(n) for n in NECK); p = np.stack([y, z], -1); u = (b - a) / np.linalg.norm(b - a); h = (p - a) @ u; n0 = step((h + .10) / .26) * step((-.36 - z) / .16 + .3) * (y > 1.0); u = (c - b) / np.linalg.norm(c - b); h = (p - b) @ u; n1 = step((h + .11) / .22) * (y > 1.3); h = (p - c) @ u; n2 = step((h + .05) / .1) * (y > 1.6)
    W *= (1 - n0)[:, None]; W[:, 3] = n0 * (1 - n1); W[:, 4] = n0 * n1 * (1 - n2); W[:, 5] = n0 * n1 * n2
    for i in range(4):
        F = i < 2; b = 10 + 4 * i; side = -1 if i % 2 == 0 else 1; J = (FS, FE, FK, FF, FT) if F else (HS, HE, HK, HF, HT); X = LX[i // 2]
        hi = [.64, .73] if F else [.66, .86]; lat = step((side * x - np.interp(y, hi, [-.01, .02])) / np.interp(y, hi, [.02, .10])); zc = np.interp(y, [J[k][0] for k in (4, 3, 2, 1, 0)], [J[k][1] + d for k, d in zip((4, 3, 2, 1, 0), (.04, 0, 0, 0 if F else .06, 0))])
        # (how far it reaches out of the leg's line: toward the belly little, or the belly hangs on it; away from it the whole buttock, the whole breast)
        inn = np.interp(y, [.62, .75, 1.0], [.30, .16, .26] if F else [.30, .18, .28]); out = np.interp(y, [.60, .78, 1.0], [.25, .22, .27] if F else [.40, .40, .42]); d = (z - zc) * (1 if F else -1); near = np.where(d > 0, step((inn - d) / (inn * .85)), step((out + d) / (out * .5)))
        top = (1.24, .84) if F else (1.20, .80); L = lat * near * step((top[0] - y) / (top[0] - top[1])); L = np.where(y < .60, (side * x > 0) * ((z < 0) == F), L)
        def past(j, w, far=0):
            """How far beyond joint j, across the bend's own plane."""
            a, m, c = (np.array(J[k]) for k in (j - 1, j, j + 1)); u = (m - a) / np.linalg.norm(m - a) + (c - m) / np.linalg.norm(c - m); u /= np.linalg.norm(u); return step(((p - m) @ u) / (w + far * np.abs((p - m) @ np.array([-u[1], u[0]]))) + .5)
        s1, s2, s3 = past(1, .20 if F else .22, .5 if F else 1.1), past(2, .10, .5), past(3, .07); W *= (1 - L)[:, None]; W[:, b] += L * (1 - s1); W[:, b + 1] += L * s1 * (1 - s2); W[:, b + 2] += L * s1 * s2 * (1 - s3); W[:, b + 3] += L * s1 * s2 * s3
    return W / W.sum(1, keepdims=True)
def skin(P, W, turn, at):
    P = np.asarray(P); out = np.zeros_like(P)
    for i in range(len(BONES)):
        w = W[:, i]
        if not w.any(): continue
        c, q = math.cos(turn[i]), math.sin(turn[i]); dy, dz = P[:, 1] - REST[i][0], P[:, 2] - REST[i][1]; out += w[:, None] * np.stack([P[:, 0], at[i][0] + dy * c - dz * q, at[i][1] + dy * q + dz * c], -1)
    return out

class RB(FB):
    """A builder that remembers which bones each stretch of it goes along with."""
    def __init__(s): super().__init__(); s.w = []
    def bind(s, w):
        n = len(s.v); k = n - sum(len(a) for a in s.w)
        if k <= 0: return
        P = np.array([(x, z, -y) for x, y, z in s.v[n - k:]]); s.w.append(w(P) if callable(w) else np.tile(np.eye(len(BONES))[w], (k, 1)))

def horse(cell=.028, tack=True):
    b = RB(); P, F = nets(cell); print('skin', len(P), 'points', len(F) * 2, 'triangles')
    def coat(p):
        c = COAT; x, y, z = p; c = mix(c, light(COAT, .16), sm((.86 - y) * 5) * sm((y - .66) * 9) * (1 if abs(z) < .4 else .4)); return mix(c, POINTS, sm((.66 - y) * 3.2))
    b._emit([Vector(p) for p in P], F, [coat(p) for p in P], False); b.bind(weights)
    # hooves, and the feather over them
    for i in range(4):
        fr = i < 2; sd = -1 if i % 2 == 0 else 1; T = FT if fr else HT; q = V(sd * LX[i // 2], 0, T[1] + .035); bn = 10 + 4 * i + 3; ring = []
        for (yy, r, dz) in ((.092, .060, .030), (.088, .072, .028), (.078, .074, .024), (.012, .094, .0), (.0, .092, -.002)): ring.append([q + V(math.sin(math.tau * k / 16) * r * .92, yy, dz - math.cos(math.tau * k / 16) * r * (1.12 if math.cos(math.tau * k / 16) > 0 else .92)) for k in range(16)])
        ring.append([q + V(0, 0, 0)] * 16); grid(b, ring, lambda a, k: light(HOOF, .22) if a in (1, 2) else dark(HOOF, .2) if a > 3 else HOOF, True); b.bind(bn)
        fz = (FF if fr else HF)[1]
        for r in range(2):
            for k in range(11):
                a = math.tau * (k + .5 * r) / 11; o = V(math.cos(a), .1, math.sin(a)); back_ = clamp(.5 + .7 * math.sin(a)); leaf(b, V(sd * LX[i // 2] + math.cos(a) * .056, .185 - .03 * r, fz + .002 + math.sin(a) * .058), o.normalized(), V(0, -1, .1 * math.sin(a) - .12), .075 + .055 * back_, .026, .012, shade(mix(MANE, POINTS, .4), .1 * (H1(k, r) - .5)), None, .30, 0, False)
        b.bind(bn)
    # the head, as it was (AnimalMeshes.Horse.cs), its frame at the poll
    with b.push((0, NECK[2][0], NECK[2][1]), axis=(1, 0, 0), deg=-math.degrees(.52)):
        bmp = lambda t, a: .11 * math.exp(-((t - .18) / .17) ** 2 - (min(abs(a - .93), abs(a - .57)) / .1) ** 2) - .05 * math.exp(-((t - .6) / .16) ** 2 - (min(abs(a - .06), abs(a - .44)) / .1) ** 2) + .07 * math.exp(-((t - .95) / .1) ** 2 - (min(abs(a - .03), abs(a - .47)) / .1) ** 2)
        sk = Hide([(.04, .04, .165, .18), (.05, -.12, .192, .21), (.015, -.30, .15, .16), (-.03, -.43, .13, .125), (-.042, -.53, .137, .122)], 2.35, 20, bmp); sk.build(b, lambda t, a: mix(COAT, MUZZLE, sm((t - .72) * 5)), 30)
        for sd in (-1, 1):
            eye(b, (sd * .17, .088, -.208), (sd, .12, -.5), .053, hexc('#5a3520'), dark(COAT, .22), Ink, 1.12, False, .12); p, n, al = sk.on(1.015, .25 - sd * .135); b.ellipsoid(p, (.022, .026, .018), hexc('#33272a'), 6, 10); ear(b, (sd * .092, .215, .02), (sd * .24, 1, -.12), (-sd, 0, 0), .21, .052, COAT, Pink, .35, 0, light(COAT, .35))
        for k in range(11):
            q = k / 10 - .5; ln = .5 * (.75 + .45 * H1(k, 5)) * (1 - .5 * abs(q)); pts = []
            for i in range(5): f = i / 4; p, n, _ = sk.on(-.05 + (ln + .05) * f, .25 - q * (.16 + .16 * f) - .035 * f * f); pts.append(p + n * (.006 + .018 * math.sin(math.pi * f) + .008 * (k % 2) + .012 * f))
            b.sweep(pts, [.02, .028, .025, .017, 0], [.014, .017, .014, .01, 0], shade(MANE, .12 * (H1(k, 6) - .5)), 6)
    b.bind(5)
    # the mane: locks from the crest over the side of the neck
    pts12 = [(q[0], q[1], q[2], q[3]) for q in NK]
    def nat(t):
        u = clamp(t) * 12; i = min(11, int(u)); f = u - i; p, q = pts12[i], pts12[i + 1]; tan = V(0, q[0] - p[0], q[1] - p[1]).normalized(); cr = V(0, -tan.z, tan.y).normalized(); cr = cr if cr.y > 0 else -cr; return V(0, lerp(p[0], q[0], f), lerp(p[1], q[1], f)), cr, lerp(p[3], q[3], f), lerp(p[2], q[2], f)
    for layer in range(3):
        for k in range(15):
            q = layer * 40 + k; t = .16 + .88 * (k + .33 * layer) / 15; sx = -1 if layer == 2 and k % 2 == 0 else 1; turn = (.8 if layer == 2 else 1.75 - .3 * layer) * (.8 + .35 * H1(q)); slip = .1 + .12 * H1(q, 2); ps = []; up = []
            for i in range(5):
                f = i / 4; th = -.12 * sx + turn * f * sx + (H1(q, 3) - .5) * .2 * f; c, cr, dp, wd = nat(t - slip * f); u = (cr * math.cos(th) + V(1, 0, 0) * math.sin(th)).normalized(); ps.append(c + cr * (math.cos(th) * dp) + V(math.sin(th) * wd * 1.02, 0, 0) + u * (.008 + .011 * layer + .016 * math.sin(math.pi * f) + .02 * f * f)); up.append(u)
            b.sweep(ps, [.022, .04, .038, .025, 0], [.02, .024, .02, .013, 0], shade(MANE, .16 * (H1(q, 1) - .5)), 6)
    b.bind(weights)
    # the tail: locks along its four bones
    tp = smooth([(TAIL[0][0] + .0, TAIL[0][1] - .10), TAIL[0], TAIL[1], TAIL[2], TAIL[3], (.50, 1.02)], 16); tps = [V(0, p[0], p[1]) for p in tp]; tw = [.05 + .038 * math.sin(math.pi * i / 16) for i in range(17)]; b.sweep(tps, tw, tw, dark(MANE, .12), 8)
    for i in range(2, 17):
        t = (tps[min(16, i + 1)] - tps[i - 1]).normalized(); u = t.cross(V(1, 0, 0)).normalized()
        for k in range(6): a = math.tau * (k + .5 * (i % 2)) / 6; q = i * 7 + k; o = (V(1, 0, 0) * math.cos(a) + u * math.sin(a)).normalized(); leaf(b, tps[i] + o * tw[i] * .75, o, t, (.3 if i > 11 else .36) * (.8 + .4 * H1(q)), .044, .024, shade(MANE, .16 * (H1(q, 1) - .5)), None, .06, (H1(q, 2) - .5) * .45)
    def tailw(P):
        W = np.zeros((len(P), len(BONES))); T = np.array(TAIL + [(.50, 1.02)]); best = np.full(len(P), 9.0); s = np.zeros(len(P)); p = P[:, 1:]
        for j in range(4):
            a, c = T[j], T[j + 1]; d = c - a; t = np.clip(((p - a) @ d) / (d @ d), 0, 1); q = np.linalg.norm(p - a - t[:, None] * d, axis=1); m = q < best; best[m] = q[m]; s[m] = j + t[m]
        for j in range(4): W[:, 6 + j] = np.clip(1 - np.abs(s - (j + .5)), 0, 1)
        W[:, 6] += (s < .5) * (.5 - s); W[:, 9] += (s > 3.5) * (s - 3.5); return W / W.sum(1, keepdims=True)
    b.bind(tailw); b.W = np.concatenate(b.w); return b

if bpy.app.background and '--' in sys.argv and sys.argv[sys.argv.index('--') + 2] != 'check':
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('HorseRun', (30, 30, 6), (0.42, 0.62, 0.28), 'Grass'); b = horse(); P0 = np.array([(x, z, -y) for x, y, z in b.v]); print('all', len(b.v), 'points', sum(len(f) - 2 for f in b.f), 'triangles')
    ms = {'walk': 2.2, 'trot': 5.2, 'canter': 9.5, 'gallop': 14}.get(VIEW, 0); shots = [(k / 8, k) for k in range(8)] if ms else [(0, k) for k in range(3)]
    for ph, k in shots:
        t, a, s_ = pose(ms / math.sqrt(G9 * LEG), ph) if ms else pose(0.0, .5); P = skin(P0, b.W, t, a) if ms else P0; b.v = [(p[0], -p[2], p[1]) for p in P]; b.build('horse' + str(k), 0)
        for o in list(sc.collection.objects):
            if o.type == 'MESH' and o.name.startswith('horse' + str(k)):
                for p in o.data.polygons: p.use_smooth = True
                if ms: o.rotation_euler.z = -math.pi / 2; o.location = ((k % 4) * 3.0 - 4.5, 0, 2.55 * (1 - k // 4))
                else: o.rotation_euler.z = (-math.pi / 2, -2.4, math.pi)[k]; o.location = (k * 2.5 - 2.7, 0, 0)
        if ms:
            g = bpy.data.meshes.new('g'); x0 = (k % 4) * 3.0 - 4.5; y0 = 2.55 * (1 - k // 4); g.from_pydata([(x0 - 1.4, -.5, y0), (x0 + 1.4, -.5, y0), (x0 + 1.4, .5, y0), (x0 - 1.4, .5, y0)], [], [(0, 1, 2, 3)]); sc.collection.objects.link(bpy.data.objects.new('g', g))
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = ((0, 0, 2.2), (0, -21, 3.6), 60) if ms else ((-.1, 0, 1.0), (-.1, -9, 2.1), 42)
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)

if __name__ == '__main__' and '--' in sys.argv and sys.argv[sys.argv.index('--') + 2] == 'check':
    for ms in (.5, 1.2, 2.2, 3.5, 5.2, 7, 9.5, 12, 14):
        v = ms / math.sqrt(G9 * LEG); worst = [max(pose(v, k / 60)[2][i] for k in range(60)) for i in range(4)]; g = Gait(v); f = g.rate(v) / math.sqrt(LEG / G9)
        print(f'{ms:5.1f} m/s v {v:.2f} kind {g.k:.2f} duty {g.D:.2f} {f:.2f} strides/s of {ms / f:.2f} m, under it {g.T * LEG:.2f} m; short by', ' '.join(f'{w * 1000:.0f}' for w in worst), 'mm')
