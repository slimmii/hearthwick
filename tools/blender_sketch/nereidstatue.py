# The nereids of Pearlspire as carved statues (Scripts/Nereids/PalaceMeshes.Statues.cs and NereidSculpt.cs mirror it):
# not the player's body made of marble but a figure sculpted as a whole, the surface of a field (surface nets, as the
# horse's skin is made: horserun.py, Scripts/Art/SurfaceNets.cs): a woman's proportions (a head an eighth of her height),
# a face with a straight nose, blank eyes under lowered lids, lips, a chin; hair parted and waved back into a knot, long
# twisted tresses down her back and one over her shoulder; a band of wet drapery over her breast tied in front; a gold
# girdle where the woman ends and a frill of fin-leaves over the tail; the tail's scales cut in rows; a fluke of ribbed
# lobes; hands with fingers. She sits on a rock. Head and hands are made finer than the body; each piece is closed and
# they overlap where they meet (the neck goes into the head, the wrist into the hand).
# Units are rig units, as before: her hips at y = 0, her crown at about 0.72, the rock's foot at -0.62; she looks along -Z.
#   blender -b --factory-startup --python tools/blender_sketch/nereidstatue.py -- out.png POSE VIEW samples W H
#   POSE: lamp | conch | bearer | gate | all     VIEW: front | bust | face | side | back | hands     (MOSS=0..1, TURN=degrees)
import math, sys, os
import numpy as np
if 'FB' not in globals():
    S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
    exec(open(S + 'faceted.py').read())
    Marble, MarbleL, MarbleD, MarbleK = hexc('#e9e1d3'), hexc('#f8f4ec'), hexc('#cbbdab'), hexc('#a39282')
    Nacre, NacreB, NacreP = hexc('#e6d9ec'), hexc('#cfe5ec'), hexc('#f3d6dc')
    Gold, GoldD, GoldL = hexc('#dcb553'), hexc('#a98838'), hexc('#f2d88a')
    Pearl, Bead = hexc('#fdf8f0'), hexc('#f6f0f2')
    MossL, Moss, MossD = hexc('#9fbf55'), hexc('#6f9a42'), hexc('#4b7234')
from mathutils import Vector, Matrix

# ---------------------------------------------------------------- the field's pieces (numpy, over points P of shape (n, 3))
def A(*a): return np.array(a, float)
def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)
def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1); return b * (1 - h) + a * h - k * h * (1 - h)
def smax(a, b, k): return -smin(-a, -b, k)
def ell(P, c, r):
    q = (P - c) / r; k0 = np.sqrt(np.einsum('ij,ij->i', q, q)); q = q / r; k1 = np.sqrt(np.einsum('ij,ij->i', q, q)); return k0 * (k0 - 1) / np.maximum(k1, 1e-6)
def cone(P, a, b, ra, rb):
    d = b - a; q = P - a; t = np.clip((q @ d) / (d @ d), 0, 1); q = q - t[:, None] * d; return np.sqrt(np.einsum('ij,ij->i', q, q)) - (ra + (rb - ra) * t)
def blade(P, a, b, n, w0, w1, th0, th1):
    """A flattened limb from a to b: w across (in its plane), th thick along n."""
    d = b - a; n = n - d * (n @ d) / (d @ d); n = n / np.linalg.norm(n); m = np.cross(d, n); m = m / np.linalg.norm(m)
    q = P - a; t = np.clip((q @ d) / (d @ d), 0, 1); r = q - t[:, None] * d
    w = w0 + (w1 - w0) * t; th = th0 + (th1 - th0) * t
    e = np.sqrt((r @ m / w) ** 2 + (r @ n / th) ** 2 + (r @ (d / np.linalg.norm(d)) / th) ** 2); return (e - 1) * np.minimum(w, th)
def chain(P, pts, rads, k=0.0):
    d = None
    for i in range(len(pts) - 1):
        e = cone(P, pts[i], pts[i + 1], rads[i], rads[i + 1]); d = e if d is None else (smin(d, e, k) if k > 0 else np.minimum(d, e))
    return d

def _hash3(ix, iy, iz, seed):
    h = (ix * 374761393 + iy * 668265263 + iz * 1274126177 + seed * 2246822519) & 0xFFFFFFFF
    h = ((h ^ (h >> 13)) * 1274126177) & 0xFFFFFFFF; h ^= h >> 16; return (h & 0xFFFFFF) / float(0x1000000)
def vnoise(P, f, seed):
    """Value noise in 0..1 (smooth), f cells a unit."""
    q = P * f; i = np.floor(q).astype(np.int64); u = q - i; u = u * u * (3 - 2 * u); out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (u[:, 0] if dx else 1 - u[:, 0]) * (u[:, 1] if dy else 1 - u[:, 1]) * (u[:, 2] if dz else 1 - u[:, 2])
                out = out + w * _hash3(i[:, 0] + dx, i[:, 1] + dy, i[:, 2] + dz, seed)
    return out

def catmull(ctrl, n):
    """n points along a Catmull-Rom curve through ctrl, about evenly spaced (PalaceMeshes.Chain)."""
    P_ = [np.asarray(c, float) for c in ctrl]; dense = []
    for i in range(len(P_) - 1):
        a0, b0, c0, d0 = P_[max(0, i - 1)], P_[i], P_[i + 1], P_[min(len(P_) - 1, i + 2)]
        for k in range(24):
            t = k / 24; dense.append(((b0 * 2) + (c0 - a0) * t + (a0 * 2 - b0 * 5 + c0 * 4 - d0) * t * t + (b0 * 3 - a0 - c0 * 3 + d0) * t ** 3) * 0.5)
    dense.append(P_[-1]); L = [0.0]
    for i in range(1, len(dense)): L.append(L[-1] + np.linalg.norm(dense[i] - dense[i - 1]))
    out = []; j = 0
    for k in range(n):
        u = L[-1] * k / (n - 1)
        while j < len(dense) - 2 and L[j + 1] < u: j += 1
        f = (u - L[j]) / max(1e-9, L[j + 1] - L[j]); out.append(dense[j] + (dense[j + 1] - dense[j]) * min(1.0, f))
    return np.array(out)

def rot(axis, deg):
    a = unit(axis); t = math.radians(deg); c, s_ = math.cos(t), math.sin(t); x, y, z = a
    return np.array([[c + x * x * (1 - c), x * y * (1 - c) - z * s_, x * z * (1 - c) + y * s_],
                     [y * x * (1 - c) + z * s_, c + y * y * (1 - c), y * z * (1 - c) - x * s_],
                     [z * x * (1 - c) - y * s_, z * y * (1 - c) + x * s_, c + z * z * (1 - c)]])

def ik(S_, W, l1, l2, pole):
    """Where the elbow is, the shoulder at S_, the wrist at W, the elbow bent toward pole."""
    d = W - S_; L = np.linalg.norm(d); L2 = min(max(L, abs(l1 - l2) + 1e-3), l1 + l2 - 1e-3); u = d / L
    a = (l1 * l1 - l2 * l2 + L2 * L2) / (2 * L2); h = math.sqrt(max(l1 * l1 - a * a, 0.0))
    p = pole - u * (pole @ u); p = p / np.linalg.norm(p); return S_ + u * a + p * h

# ---------------------------------------------------------------- the figure
# She is one of the game's own people in stone (CharacterRig, HeadShape): the same large, softly squared head with its features
# where theirs are, thick sculpted locks, a small sturdy body, hardly any anatomy; only statelier: the head a quarter smaller
# on a longer trunk. Hips at y = 0, shoulders 0.36, the head's middle 0.585, its crown 0.75. Her eyes are closed.
SPINE = [A(0, 0.05, 0.0), A(0, -0.12, -0.05), A(0.05, -0.3, -0.16), A(0.19, -0.47, -0.23), A(0.4, -0.54, -0.22), A(0.58, -0.5, -0.12),
         A(0.67, -0.37, -0.0), A(0.69, -0.19, 0.07)]
TAIL_R = [(0.0, 0.136, 0.098), (0.12, 0.134, 0.098), (0.3, 0.116, 0.088), (0.55, 0.086, 0.066), (0.82, 0.06, 0.049), (1.0, 0.042, 0.035)]
# (the trident's bearers: the tail goes out to her side and its fluke stands up there)
SPINE_BEARER = [A(0, 0.05, 0.0), A(0.03, -0.12, -0.06), A(0.12, -0.31, -0.14), A(0.27, -0.46, -0.13), A(0.44, -0.5, -0.03), A(0.56, -0.41, 0.07),
                A(0.61, -0.24, 0.13), A(0.6, -0.04, 0.15)]
# (the gate's bearers rise straight out of the sea: a column of a tail)
SPINE_GATE = [A(0, 0.05, 0.0), A(0, -0.2, -0.01), A(0, -0.5, 0.0), A(0.02, -0.8, 0.02), A(0.04, -1.1, 0.05), A(0.05, -1.4, 0.08)]
FOOT = -0.62                           # the rock's foot
UPPER, FORE = 0.17, 0.155               # the arm's bones
HA, HB, HC = 0.177, 0.165, 0.159        # the head's half sizes (HW, HH, HD of the game, times 0.61)
FOLDS = 11                             # the gown's folds, all round

def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def bump(x, c, w): return np.exp(-((x - c) / w) ** 2)

def head_scale(y): t = np.clip(y / HB, -1, 1); lo = np.where(t < 0, t * t, 0); return 1 + 0.02 * t - 0.12 * lo, 1 - 0.06 * lo
def skull(Q):
    """How far from the head's surface (HeadShape: a superquadric, softer toward the chin)."""
    kx, kz = head_scale(Q[:, 1]); q = np.abs(Q) / np.stack([HA * kx, np.full(len(Q), HB), HC * kz], 1) + 1e-6
    f = ((q[:, 0] ** 2.7 + q[:, 2] ** 2.7) ** (2.5 / 2.7) + q[:, 1] ** 2.5) ** (1 / 2.5); r_ = np.sqrt(np.einsum('ij,ij->i', Q, Q))
    return np.maximum(r_, 0.05) * (1 - 1 / f)
def front_z(x, y):
    """The face's surface at (x, y) (HeadShape.Front)."""
    x, y = np.asarray(x, float), np.asarray(y, float); kx, kz = head_scale(y); k = np.clip(1 - np.abs(np.clip(y / HB, -0.995, 0.995)) ** 2.5, 0, 1) ** (2.7 / 2.5)
    return -HC * kz * np.clip(k - np.abs(x / kx / HA) ** 2.7, 0, 1) ** (1 / 2.7)
def on_head(phi, th, off=0.0):
    """A point on the head: phi round from the front (+ toward +x), th down from the crown (HeadShape.AtDir)."""
    d = A(math.sin(th) * math.sin(phi), math.cos(th), -math.sin(th) * math.cos(phi)); a, b_ = 0.0, 0.5
    for _ in range(30):
        m = (a + b_) / 2
        if skull((d * m)[None])[0] < off: a = m
        else: b_ = m
    return d * a

class Nereid:
    """One carved nereid: her pose, the fields of her pieces, what she holds. side 0 is her left (x < 0), 1 her right.
    Her trunk is modelled upright and then bent (`stand`): the hips out over one side, the shoulders tilted the other way."""
    def __init__(s, pose, seed=0, curl=1, queen=False):
        s.pose, s.seed, s.curl, s.queen = pose, seed, curl, queen
        jit = lambda k: H(seed, k) - 0.5
        # how her trunk stands: the ribs' shift, the shoulders' tilt (degrees, + her right one down), their turn, her lean forward
        s.shift, s.tilt, s.twist, s.lean = {'lamp': (-0.014, 4.0, 3.0, 0.0), 'conch': (-0.012, 4.0, 6.0, 0.0), 'gate': (0.01, 2.0, 0.0, 0.0), 'bearer': (-0.018, 6.0, 5.0, 0.0)}[pose]
        # the head: how it is bowed (+ down) and turned (+ to her right, +x)
        bow, turn, roll = {'lamp': (11.0, 7.0, 4.0), 'conch': (-7.0, 6.0, 0.0), 'gate': (3.0, 0.0, 0.0), 'bearer': (7.0, 13.0, 4.0)}[pose]
        if pose != 'gate': turn += 8 * jit(1); bow += 4 * jit(2)
        s.Rh = rot((0, 1, 0), -turn) @ rot((0, 0, 1), -roll) @ rot((1, 0, 0), -bow)      # head-local to body: x across, y up, z back
        s.neck0 = s.stand1(A(0, 0.35, 0.008)); s.neck = s.stand1(A(0, 0.41, 0.0))
        s.lips = s.to_body(A(0, -0.083, front_z(0, -0.083) - 0.004))
        s.hands = []; s.elbows = []; s.sh = []
        for i, sd in enumerate((-1, 1)):
            W, pole, f, n, crl, spread = s.hand_pose(i, sd)
            S0 = s.stand1(A(sd * 0.122, 0.345, 0.008)); up = max(0.0, unit(W - S0)[1])
            S_ = S0 + A(-sd * 0.006, 0.02, 0) * up                                       # (a raised arm lifts its shoulder)
            E = ik(S_, W, UPPER, FORE, pole); s.sh.append(S_); s.elbows.append(E)
            f = unit(f); n = unit(n - f * (n @ f)); t = np.cross(n, f) * (-sd)        # t: toward the thumb
            s.hands.append((W, f, n, t, crl, spread))
        s.hairs = s.locks()
        # the tail's spine and its frames, carried along it
        s.sp = catmull([A(curl * p[0], p[1], p[2]) for p in {'bearer': SPINE_BEARER, 'gate': SPINE_GATE}.get(pose, SPINE)], 72)
        n_ = len(s.sp); X = A(1, 0, 0); s.T, s.X, s.F = [], [], []
        for i in range(n_):
            T = unit(s.sp[min(n_ - 1, i + 1)] - s.sp[max(0, i - 1)]); X = unit(X - T * (X @ T)); F = np.cross(T, X)
            s.T.append(T); s.X.append(X); s.F.append(F)
        s.T, s.X, s.F = np.array(s.T), np.array(s.X), np.array(s.F)
        seg = np.linalg.norm(np.diff(s.sp, axis=0), axis=1); s.arc = np.concatenate([[0], np.cumsum(seg)]); s.L = s.arc[-1]
        tt = s.arc / s.L; s.rx = np.interp(tt, [k[0] for k in TAIL_R], [k[1] for k in TAIL_R]); s.rz = np.interp(tt, [k[0] for k in TAIL_R], [k[2] for k in TAIL_R])
        if pose == 'gate': s.rx = 0.136 - 0.03 * tt; s.rz = 0.1 - 0.015 * tt
        # (the scales: rows as long as a third of the way round, the same number round all along)
        s.rows = np.concatenate([[0], np.cumsum(seg / (0.52 * (s.rx[:-1] + s.rz[:-1]) * math.pi / 3.2))])

    # ---- how she stands
    def bent(s, y):
        """How far the trunk is bent at a height: 0 at the hips, 1 at the shoulders."""
        return ss(0.02, 0.36, y)
    def upright(s, P):
        """Points of the statue in the upright trunk's own frame (what `stand` did, undone)."""
        y = P[:, 1]; k = s.bent(y); hip = bump(y, 0.03, 0.12)
        x = P[:, 0] - s.shift * k + 0.6 * s.shift * hip; z = P[:, 2] + s.lean * k
        a = np.radians(s.tilt) * (k - 0.6 * hip); c, n = np.cos(a), np.sin(a); y0 = 0.36 * k + 0.03 * (1 - k)
        x, y = x * c - (y - y0) * n, x * n + (y - y0) * c + y0
        t = np.radians(s.twist) * k; c, n = np.cos(t), np.sin(t)
        return np.stack([x * c - z * n, y, x * n + z * c], 1)
    def stand1(s, q):
        """A point of the upright trunk where it is on the statue (by going back and forth: the bend is slight)."""
        p = np.array(q, float)
        for _ in range(12): p = p + (q - s.upright(p[None])[0])
        return p

    def to_body(s, q): return s.neck + s.Rh @ (q + A(0, 0.175, -0.006))              # (head frame: its middle is the origin)
    def to_head(s, P): return (P - s.neck) @ s.Rh - A(0, 0.175, -0.006)                                    # (row vectors: R^T applied)

    def hand_pose(s, i, sd):
        """The wrist, the pole the elbow bends toward, the way the fingers point, the palm's way out, how curled, how spread."""
        if s.pose in ('lamp', 'gate'):
            # (a pearl in a shell in both her hands, before her)
            return A(sd * 0.072, 0.165, -0.196), A(sd * 0.8, -0.7, 0.5), A(-sd * 0.35, 0.1, -0.9), A(-sd * 0.25, 1, 0.0), 22.0, 4.0
        if s.pose == 'bearer':
            # (her left hand on the great trident's shaft, her right under a shell she pours from)
            if sd < 0: return A(-0.375, 0.515, -0.045), A(-0.1, -1.0, 0.45), A(-0.25, 0.85, -0.42), A(-1.0, -0.1, 0.1), 18.0, 9.0
            return A(0.31, 0.235, -0.15), A(0.5, -1, 0.5), A(0.4, 0.12, -0.9), A(0, 1, 0), 14.0, 8.0
        # conch: her right hand holds it at her lips, her left a trident upright
        if sd > 0:
            G = s.conch_at(0.13); return G + A(0.035, -0.075, 0.02), A(1, -1, 0.2), A(-0.15, 0.85, -0.2), A(-0.55, 0.0, 0.45), 50.0, 0.0
        return A(-0.335, 0.265, -0.11), A(-0.8, -0.6, 0.6), A(0.0, 0.0, -1.0), A(-1, 0.0, 0.05), 74.0, 0.0

    def conch_dir(s): return unit(A(0.62, -0.2, -0.76))
    def conch_at(s, t): return s.lips + s.conch_dir() * (0.012 + t)

    # ---- the pieces (Q: points in the upright trunk's frame)
    def trunk(s, Q, breast=1.0):
        """The small sturdy trunk the gown lies on: soft all over."""
        d = ell(Q, A(0, 0.285, 0.006), A(0.108, 0.115, 0.082))
        d = smin(d, ell(Q, A(0, 0.15, 0.002), A(0.09, 0.12, 0.074)), 0.07)
        d = smin(d, ell(Q, A(0, 0.02, 0.008), A(0.13, 0.1, 0.1)), 0.07)
        for sd in (-1, 1): d = smin(d, ell(Q, A(sd * 0.045, 0.285, -0.048), A(0.044, 0.044, 0.036)), 0.035)
        return d

    def skin(s, P, Q):
        """What is bare: shoulders, neck, arms."""
        d = s.trunk(Q)
        for sd in (-1, 1): d = smin(d, cone(Q, A(sd * 0.03, 0.372, 0.01), A(sd * 0.112, 0.348, 0.008), 0.034, 0.036), 0.04)
        d = smin(d, cone(P, s.neck0, s.neck + A(0, 0.06, 0.0), 0.056, 0.05), 0.03)
        for i, sd in enumerate((-1, 1)): d = smin(d, s.arm(P, i, sd), 0.026)
        return d

    def arm(s, P, i, sd):
        S_, E = s.sh[i], s.elbows[i]; W = s.hands[i][0]
        return smin(cone(P, S_, E, 0.038, 0.032), cone(P, E, W, 0.032, 0.0265), 0.016)

    def folds(s, th, y, seed=0.0):
        """The gown's folds round her: 0 in the valleys, 1 on the ridges; broad round ridges, narrow valleys, no two alike."""
        w = 0.4 * np.sin(th * 2 + 1.3 + s.seed + seed) + 0.25 * np.sin(th * 5 + 2.1 * s.seed) + 0.2 * np.sin(y * 13 + th * 3)
        f = (th / math.tau * FOLDS + w) % 1.0
        return 1 - np.abs(2 * f - 1) ** 2.2, np.floor(th / math.tau * FOLDS + w)

    def gown(s, P, Q):
        """A thin pleated gown, wet and clinging: pinned on the shoulders, caught by a cord under the breast, blousing over it,
        falling from there in deep folds to a rippled hem over the top of the tail."""
        x, y, z = Q[:, 0], Q[:, 1], Q[:, 2]; th = np.arctan2(x, -z)
        body = s.trunk(Q)
        if s.pose != 'gate': body = smin(body, s.tail(P, False), 0.05)
        else: body = smin(body, s.tail(P, False), 0.05)
        ridge, k = s.folds(th, y); low = ss(0.225, 0.0, y)
        taut = sum(np.exp(-(((x - sd * 0.047) / 0.04) ** 2 + ((y - 0.29) / 0.042) ** 2)) * (z < 0) for sd in (-1, 1))      # (smooth over the breast)
        amp = np.where(y > 0.225, 0.008 * (1 - 0.8 * taut), 0.008 + 0.02 * low); cord = bump(y, 0.225, 0.013)
        thick = (0.06 * ss(-0.12, -0.52, y) if s.pose == 'gate' else 0) + 0.0085 + 0.015 * bump(y, 0.25, 0.02) * (1 - 0.5 * taut) + 0.014 * bump(y, 0.192, 0.026) + 0.02 * low ** 2
        d = body - thick * (1 - 0.75 * cord) - amp * (1 - 0.65 * cord) * (ridge - 0.45)
        # where it ends: scooped in front and lower behind between the pins, and the hem: each fold hangs a little lower than the next
        ax = np.abs(x); scoop = np.where(z < 0.01, 0.338 + 0.6 * np.maximum(0, ax - 0.03), 0.33 + 0.6 * np.maximum(0, ax - 0.02))
        d = smax(d, y - np.minimum(scoop, 0.44), 0.008)
        d = smax(d, ax - 0.118 - 0.4 * np.maximum(0, 0.32 - y), 0.01)                          # (the arms' holes)
        hem = s.hem(th, ridge)
        d = smax(d, hem - y, 0.006)
        inner = body - 0.002                                                                # (hollow under the hem, so its edge shows)
        return smax(d, -np.where(y < hem + 0.05, inner, 1.0), 0.003) if s.pose != 'gate' else d

    def hem(s, th, ridge):
        if s.pose == 'gate': return np.full_like(th, -0.5) 
        return -0.095 - 0.06 * np.sin(th * 0.5) ** 2 - 0.03 * ridge + 0.014 * np.sin(th * 3 + s.seed)

    def pins(s, Q):
        """The two straps the gown hangs from, a round pin on each shoulder."""
        d = None
        for sd in (-1, 1):
            e = chain(Q, [A(sd * 0.072, 0.325, -0.076), A(sd * 0.086, 0.37, -0.05), A(sd * 0.09, 0.392, 0.006), A(sd * 0.084, 0.365, 0.062), A(sd * 0.07, 0.32, 0.084)], [0.018, 0.014, 0.012, 0.014, 0.018], 0.01)
            e = smin(e, ell(Q, A(sd * 0.09, 0.388, -0.022), A(0.017, 0.014, 0.017)), 0.004)
            d = e if d is None else np.minimum(d, e)
        return d

    def mantle(s, Q):
        """The colossi's mantle: pinned at the shoulders, falling down her back in heavy folds and spreading beside her."""
        x, y, z = Q[:, 0], Q[:, 1], Q[:, 2]; low = ss(0.36, -0.5, y); gate = s.pose == 'gate'
        w = 0.128 + (0.1 if gate else 0.2) * low ** 0.8                                        # half as wide as it is there
        v = x / w; back = 0.098 - 0.018 * bump(y, 0.24, 0.1) + (0.03 if gate else 0.12) * low + 0.06 * bump(y, 0.0, 0.14)
        k = v * (3.4 + 0.5 * np.sin(y * 4 + s.seed)) + 0.35 * np.sin(v * 5 + 1) + 0.25 * np.sin(y * 7 + v * 4); fr = k - np.floor(k)
        ridge = 1 - np.abs(2 * fr - 1) ** 2.2
        surf = back - (0.115 - 0.05 * low) * np.abs(v) ** 2.4 + (0.014 + 0.036 * low) * (ridge - 0.5)
        slope = np.sqrt(1 + (1.9 * np.abs(v)) ** 2)                                       # (as thick at its edges, where it runs forward, as in the middle)
        d = np.abs(z - surf) / slope - 0.0145
        d = smax(d, (np.abs(x) - w) * 0.8, 0.008)
        d = smax(d, y - (0.385 - 0.06 * bump(x, 0, 0.05)), 0.01)
        return smax(d, (-0.56 if not gate else -0.52) + 0.05 * ridge - y, 0.01)

    def cord(s, Q):
        """The gilt cord under the breast."""
        q = s.trunk(Q) - 0.012
        return np.sqrt(q ** 2 + (Q[:, 1] - 0.225) ** 2) - 0.0115

    def body(s, P):
        """Torso, neck, arms down to the wrists, the gown, the tail."""
        Q = s.upright(P)
        d = smin(s.skin(P, Q), s.tail(P), 0.03)
        d = smin(d, np.minimum(s.gown(P, Q), smax(s.pins(Q), -s.trunk(Q) - 0.01, 0.004)), 0.0035)
        if s.pose in ('bearer', 'gate'): d = smin(d, s.mantle(Q), 0.006)
        return np.minimum(d, s.cord(Q))

    def fins(s, P):
        """What is thin, made finer: the fluke (the tail's end runs into it)."""
        E, T = s.sp[-1], s.T[-1]
        return np.minimum(s.fluke(P), cone(P, E - T * 0.08, E, s.rx[-1] * 0.95, s.rx[-1] * 0.85))

    def tail_local(s, P):
        """For each point: the nearest spine sample, how far along and across it, its distance to the tail's surface."""
        out_j = np.empty(len(P), int)
        for c0 in range(0, len(P), 40000):
            Q = P[c0:c0 + 40000]; dd = ((Q[:, None, :] - s.sp[None, :, :]) ** 2).sum(-1); out_j[c0:c0 + 40000] = dd.argmin(1)
        j = out_j; r = P - s.sp[j]
        along = (r * s.T[j]).sum(-1); x = (r * s.X[j]).sum(-1); z = (r * s.F[j]).sum(-1)
        return j, along, x, z

    def tail(s, P, scales=True):
        j, along, x, z = s.tail_local(P)
        rx = s.rx[j]; rz = s.rz[j]
        e = np.sqrt((x / rx) ** 2 + (z / rz) ** 2); d = (e - 1) * np.minimum(rx, rz)
        end = (j == len(s.sp) - 1) & (along > 0); d = np.where(end, np.maximum(d, along - 0.004), d)
        d = np.where((j == 0) & (along < 0), np.maximum(d, -along), d)
        if scales:
            d = d + 0.0035 - 0.0082 * (0.3 + 0.7 * rx / 0.13) * s.scale(j, along, x, z) * (s.arc[j] / s.L > 0.06)
        return d

    def scale(s, j, along, x, z):
        """How high the scales stand, 0..1: each rises from under the row before it to its own rounded edge, each row offset by half."""
        u = s.rows[j] + along / (0.52 * (s.rx[j] + s.rz[j]) * math.pi / 3.2)
        v = (np.arctan2(z, x) / math.tau) * 8
        row = np.floor(u); v = v + 0.5 * (row % 2); fv = v - np.floor(v) - 0.5
        e = (u - row) - (0.8 - 1.3 * fv * fv)
        rise = np.where(e < 0, 1 + e, np.maximum(1 - e / 0.16, np.minimum(e, 0.6)))
        return rise + 0.18 * np.exp(-(fv / 0.09) ** 2) * np.clip(-e * 4, 0, 1)                   # (a rib down the middle of each)

    def fluke(s, P):
        """The fluke: two broad rounded lobes, ribbed like a shell, their edge scalloped (the game's own mermaids' tails)."""
        E, T, X, F = s.sp[-1], s.T[-1], s.X[-1], s.F[-1]; q = P - E; u, v, w = q @ T, q @ X, q @ F; d = None
        for sd in (-1, 1):
            c, n = math.cos(math.radians(52)), math.sin(math.radians(52)); a = u * c + v * sd * n; b_ = -u * n * 1.0 + v * sd * c   # (along the lobe, across it)
            ang = np.arctan2(b_, a + 0.03); ribs = 0.5 + 0.5 * np.cos(ang * 17); g = np.sqrt(((a - 0.135) / 0.185) ** 2 + (b_ / 0.1) ** 2)
            e = (g - 1) * 0.1 - 0.012 * ribs * ss(0.08, 0.26, a)
            zz = w - 0.9 * np.maximum(a, 0) ** 2 * 0.9
            t = np.abs(zz) - (0.011 + 0.012 * ss(0.3, 0.0, a) + 0.0055 * ribs)
            e = smax(e, t, 0.012); d = e if d is None else smin(d, e, 0.01)
        return d

    def lid(s, u, v):
        """How far above the closed lid's edge (u outward, v up from the eye's middle)."""
        return v - (-0.02 + 0.0125 * (u / 0.031) ** 2 - 0.004 * ss(0.03, 0.05, u))

    def lines(s, P):
        """Where the face is carved in lines, 0..1: dirt has settled there, so they read from afar."""
        Q = s.to_head(P); x, y, z = Q[:, 0], Q[:, 1], Q[:, 2]; u, v = np.abs(x) - 0.068, y + 0.012
        eye = np.exp(-(s.lid(u, v) / 0.0062) ** 2) * ss(-0.045, -0.036, u) * ss(0.055, 0.044, u)
        mouth = np.exp(-((y + 0.0865 - 6.5 * x * x) / 0.0048) ** 2) * ss(0.038, 0.03, np.abs(x))
        return np.clip(np.maximum(eye, 0.75 * mouth), 0, 1) * (np.abs(z - front_z(x, y)) < 0.03)

    def head(s, P):
        """The head: a calm face with closed eyes, the hair, the locks."""
        Q = s.to_head(P); x, y, z = Q[:, 0], Q[:, 1], Q[:, 2]; ax = np.abs(x); f = z < -0.02
        d = skull(Q)
        for sd in (-1, 1): d = smin(d, ell(Q, A(sd * 0.088, -0.062, float(front_z(0.088, -0.062)) + 0.03), A(0.046, 0.04, 0.036)), 0.035)      # full cheeks
        # the eyes, closed: a soft swell under the lid, its edge a carved downward curve with a flick at the outer corner
        u, v = ax - 0.068, y + 0.012; e2 = (u / 0.044) ** 2 + ((v - 0.006) / 0.04) ** 2
        d = d - f * 0.0085 * np.clip(1 - e2, 0, 1) ** 1.5
        d = d + f * 0.009 * np.exp(-(s.lid(u, v) / 0.0042) ** 2) * ss(-0.043, -0.034, u) * ss(0.053, 0.042, u)
        for sd in (-1, 1):
            at = lambda u_, v_, out: A(sd * (0.068 + u_), v_ - 0.012, float(front_z(0.068 + u_, v_ - 0.012)) - out)
            d = smin(d, chain(Q, [at(-0.034, 0.057, 0.001), at(-0.012, 0.067, 0.003), at(0.014, 0.068, 0.003), at(0.038, 0.056, 0.001)], [0.0045, 0.0068, 0.0066, 0.003]), 0.012)       # the brow
        d = smin(d, cone(Q, A(0, 0.004, float(front_z(0, 0.004)) + 0.007), A(0, -0.036, float(front_z(0, -0.036)) - 0.003), 0.008, 0.0105), 0.016)      # a small straight nose
        d = smin(d, ell(Q, A(0, -0.0405, float(front_z(0, -0.04)) - 0.0055), A(0.0145, 0.0112, 0.0125)), 0.008)
        # the mouth: a small closed smile, soft lips
        ym = -0.0865 + 6.5 * x * x; w = np.clip(1 - (x / 0.031) ** 2, 0, 1)
        d = d - f * (0.0045 * np.exp(-((y - ym - 0.0075) / 0.0062) ** 2) + 0.006 * np.exp(-((y - ym + 0.0085) / 0.0068) ** 2)) * w
        d = d + f * 0.0055 * np.exp(-((y - ym) / 0.003) ** 2) * np.clip(1 - (x / 0.036) ** 4, 0, 1)
        d = smin(smin(d, s.hair(Q), 0.004), s.tresses(P), 0.005)
        return smin(d, s.crown(Q), 0.002) if s.queen else d

    def hair(s, Q):
        """The hair on her head: a thick cap under the locks, open over the face."""
        x, y, z = Q[:, 0], Q[:, 1], Q[:, 2]; ax = np.abs(x)
        cap = skull(Q) - 0.02
        cap = smax(cap, -((z + 0.045) + 0.95 * (y - 0.105) + 0.42 * ax), 0.014)                 # (parted: the brow free, more of it in the middle)
        psi = np.arctan2(y + 0.02, ax + 0.02); cap = cap - 0.006 * (0.5 + 0.5 * np.sin(psi * 15 + 1.5 * np.sin(z * 22)))
        cap = smax(cap, -cone(Q, A(0, 0.187, -0.12), A(0, 0.187, 0.12), 0.008, 0.008), 0.008)
        return cap

    def crown(s, Q):
        """A queen's crown: a band and five round scallops standing up over her brow, the middle one the largest (head frame)."""
        x, y, z = Q[:, 0], Q[:, 1], Q[:, 2]; RX, RZ = 0.186, 0.176; rr = np.sqrt((x / RX) ** 2 + ((z - 0.004) / RZ) ** 2); yb = 0.112 - 0.12 * (z + 0.03)
        d = np.sqrt(((rr - 1) * 0.18) ** 2 + (y - yb) ** 2) - 0.019
        for k in range(-2, 3):
            a = k * 0.5; R_ = 0.062 - 0.008 * abs(k); zc = 0.004 - math.cos(a) * RZ; o = unit(A(math.sin(a), 0.1, -math.cos(a))); t = A(math.cos(a), 0, math.sin(a)); up = np.cross(t, o); up = up if up[1] > 0 else -up
            q = Q - A(math.sin(a) * RX, 0.112 - 0.12 * (zc + 0.03) + R_ * 0.75, zc); p, h, w = q @ t, q @ up, q @ o; ang = np.arctan2(p, h + R_ * 0.9); rib = np.cos(ang * 15)
            e = smax((np.sqrt(p * p + h * h) - R_) - 0.004 * rib, np.abs(w) - 0.0115 - 0.0045 * rib, 0.006); d = smin(d, e, 0.004)
        return d

    def tress(s, root, path, r0, seed, turns=3.2, end=0.3):
        """A thick lock of three strands lying along each other with a slow twist (body frame), its tip curled round."""
        pts = catmull([root] + path, 24); out = []
        for g in range(3):
            q = []
            for k, p in enumerate(pts):
                t = k / (len(pts) - 1); T = unit(pts[min(len(pts) - 1, k + 1)] - pts[max(0, k - 1)]); X = unit(np.cross(T, A(0, 0, 1))) if abs(T[2]) < 0.9 else A(1, 0, 0)
                Y = np.cross(T, X); ph = t * turns + seed + g * math.tau / 3
                q.append(p + (X * math.cos(ph) + Y * 0.7 * math.sin(ph)) * r0 * 0.5 * (1 - 0.7 * t ** 2))
            out.append((q, [r0 * 0.62 * (1 - (1 - end) * t ** 1.8) for t in np.linspace(0, 1, len(q))]))
        return out

    def locks(s):
        """Thick locks, as the game's people have them: from the parting back over the temples, down before her shoulders in a
        wave, and a mane of them down her back: (points, radii) of every strand, in bundles."""
        B = lambda *a: s.stand1(A(*a)); out = []; H_ = lambda phi, th, off=0.008: s.to_body(on_head(phi, th, off)); ways = []
        for sd in (-1, 1):
            m = 0.025 * (sd > 0)
            ways.append((H_(sd * 0.12, 0.6, 0.002), [H_(sd * 0.6, 0.84), H_(sd * 0.95, 1.2), H_(sd * 1.14, 1.62), H_(sd * 1.3, 2.05, 0.01), B(sd * 0.146, 0.4, -0.055), B(sd * 0.112, 0.33, -0.1), B(sd * 0.092, 0.262, -0.112), B(sd * 0.112, 0.195 + m, -0.104), B(sd * 0.09, 0.14 + m, -0.122)], 0.05, 1.0 + sd, 3.6))
            ways.append((H_(sd * 0.2, 0.32, 0.002), [H_(sd * 0.95, 0.62), H_(sd * 1.4, 1.1), H_(sd * 1.6, 1.62), H_(sd * 1.72, 2.1, 0.01), B(sd * 0.172, 0.395, 0.02), B(sd * 0.172, 0.31, 0.055), B(sd * 0.146, 0.23, 0.08), B(sd * 0.165, 0.16, 0.085)], 0.056, 2.0 + sd, 3.2))
            ways.append((H_(sd * 0.5, 0.16, 0.002), [H_(sd * 1.7, 0.58), H_(sd * 2.05, 1.15), H_(sd * 2.2, 1.75), H_(sd * 2.3, 2.15, 0.01), B(sd * 0.11, 0.4, 0.125)], 0.058, 3.0 + sd, 2.6))
        ways.append((H_(math.pi, 0.08, 0.002), [H_(math.pi, 0.7), H_(math.pi, 1.3), H_(math.pi, 1.9), B(0.0, 0.42, 0.14)], 0.06, 0.4, 2.0))
        for start, path, r0, sd, tn in ways: out.append(s.tress(start, path, r0, sd + s.seed * 0.7, tn, 0.12))
        return out

    def mane(s, Q):
        """The hair down her back: one full mass in broad waved locks, ending in points."""
        x, y, z = Q[:, 0], Q[:, 1], Q[:, 2]; w = 0.155 - 0.05 * ss(0.3, 0.0, y); v = x / w
        k = v * 2.6 + 0.3 * np.sin(y * 21 + s.seed) + 0.12 * np.sin(y * 37 + v * 3) + 0.5; fr = k - np.floor(k); ridge = 1 - np.abs(2 * fr - 1) ** 2.4
        surf = 0.112 + 0.046 * ss(0.27, 0.46, y) - 0.05 * ss(0.44, 0.56, y) + 0.012 * np.sin(y * 21) - 0.055 * np.abs(v) ** 2.5
        d = np.abs(z - surf) / np.sqrt(1 + (0.9 * v) ** 2) - (0.012 + 0.018 * ridge)
        d = smax(d, (np.abs(x) - w) * 0.8, 0.012); d = smax(d, y - 0.55, 0.02)
        return smax(d, 0.055 + 0.075 * (1 - ridge) + 0.05 * v * v + 0.03 * np.sin(np.floor(k) * 2.3 + s.seed) - y, 0.012)

    def tresses(s, P):
        d = s.mane(s.upright(P))
        for lock in s.hairs:
            lo = np.min([np.min(q, 0) for q, _ in lock], 0) - 0.06; hi = np.max([np.max(q, 0) for q, _ in lock], 0) + 0.06
            m = np.all((P > lo) & (P < hi), 1); far = np.sqrt((np.maximum(np.maximum(lo - P, P - hi), 0) ** 2).sum(-1)) + 0.03     # (away from it: how far its box is)
            e = np.where(m, 1.0, far)
            if m.any():
                k = None
                for q, rr in lock: c = chain(P[m], q, rr); k = c if k is None else smin(k, c, 0.005)
                e[m] = k
            d = np.minimum(d, e)
        return d

    def hand(s, P, i):
        """A small full hand with four short fingers and a thumb."""
        W, f, n, t, crl, spread = s.hands[i]
        d = cone(P, W - f * 0.03, W + f * 0.012, 0.0265, 0.0265)
        Rh = np.stack([t, n, f], 1); q = (P - (W + f * 0.036 - n * 0.002)) @ Rh
        d = smin(d, ell(q, A(0, 0, 0), A(0.037, 0.022, 0.038)), 0.014)
        for k, (off, ln) in enumerate(((0.026, 0.05), (0.0085, 0.057), (-0.009, 0.053), (-0.0255, 0.043))):
            fd = unit(f + t * math.radians(spread) * (1.5 - k) * 0.7); base = W + f * 0.062 + t * off * 0.95; p = [base]; dirv = fd
            for ph, frac_ in enumerate((0.45, 0.3, 0.25)):
                c = crl if ph else crl * 0.6; dirv = unit(dirv * math.cos(math.radians(c)) + n * math.sin(math.radians(c))); p.append(p[-1] + dirv * ln * frac_)
            d = smin(d, chain(P, p, [0.0122, 0.0118, 0.0112, 0.0102]), 0.0035)
        tb = W + f * 0.018 + t * 0.028; td = unit(f * 0.5 + t * 0.65 + n * 0.5); p = [tb, tb + td * 0.03]
        td2 = unit(td * math.cos(math.radians(crl * 0.7)) + unit(f - t * 0.3) * math.sin(math.radians(crl * 0.7))); p.append(p[-1] + td2 * 0.024)
        return smin(d, chain(P, p, [0.0145, 0.0128, 0.0112]), 0.006)

    def rock(s, P):
        c = s.curl
        d = ell(P, A(c * 0.02, -0.34, 0.12), A(0.26, 0.28, 0.25))
        d = smin(d, ell(P, A(c * 0.2, -0.53, 0.02), A(0.27, 0.11, 0.25)), 0.08)
        d = smin(d, ell(P, A(-c * 0.2, -0.54, 0.08), A(0.16, 0.09, 0.18)), 0.06)
        W = P + 0.05 * np.stack([vnoise(P, 5.0, 33) - 0.5, vnoise(P, 5.0, 34) - 0.5, vnoise(P, 5.0, 35) - 0.5], 1)
        led = W[:, 1] * 8 + 2.6 * W[:, 0] + 1.6 * W[:, 2] + 0.9 * vnoise(W, 7.0, 36); led = led - np.floor(led)                          # beds of stone, each standing out over the next
        d = d - 0.075 * (vnoise(W, 5.0, 31 + s.seed) - 0.5) + 0.02 * ss(0.0, 0.8, led) * (1 - ss(0.8, 1.0, led)) + 0.075 * np.abs(vnoise(W, 8.0, 32 + s.seed) - 0.5) - 0.016 + 0.012 * np.abs(vnoise(W, 24.0, 37) - 0.5)
        return smax(d, FOOT - P[:, 1], 0.01)

# ---------------------------------------------------------------- surface nets (Art/SurfaceNets.cs), blocks far from the surface passed over
from concurrent.futures import ThreadPoolExecutor
_pool = ThreadPoolExecutor(8)
def threaded(field):
    """The field over many points, on eight threads (numpy lets go of the lock while it reckons)."""
    def g(P):
        if len(P) < 6000: return field(P)
        return np.concatenate(list(_pool.map(field, [P[i:i + 6000] for i in range(0, len(P), 6000)])))
    return g

def nets(field, lo, hi, cell):
    field = threaded(field)
    lo = np.asarray(lo, float); hi = np.asarray(hi, float); n = np.ceil((hi - lo) / cell).astype(int) + 1
    B = 4; nb = (n + B - 1) // B
    cen = lo + cell * (np.stack(np.meshgrid(*[np.arange(nb[i]) * B + B * 0.5 for i in range(3)], indexing='ij'), -1).reshape(-1, 3))
    fb = field(cen).reshape(tuple(nb)); reach = cell * B * 0.87 * 1.6
    f = np.repeat(np.repeat(np.repeat(fb, B, 0), B, 1), B, 2)[:n[0], :n[1], :n[2]].copy()
    near = np.abs(fb) <= reach
    nearf = np.zeros(tuple(n), bool)
    for bi in np.argwhere(near):
        a = bi * B; nearf[a[0]:a[0] + B + 1, a[1]:a[1] + B + 1, a[2]:a[2] + B + 1] = True
    idx3 = np.argwhere(nearf); f[nearf] = field(lo + cell * idx3)
    s = f < 0
    acc = np.zeros(tuple(n - 1) + (3,)); cnt = np.zeros(tuple(n - 1)); I = np.indices(tuple(n - 1)).transpose(1, 2, 3, 0).astype(float)
    at = lambda a, c: a[c[0]:n[0] - 1 + c[0], c[1]:n[1] - 1 + c[1], c[2]:n[2] - 1 + c[2]]
    for a in [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]:
        for ax in range(3):
            if a[ax]: continue
            b = list(a); b[ax] = 1; fa, fb_ = at(f, a), at(f, tuple(b)); x = (fa < 0) != (fb_ < 0); t = np.where(x, fa / np.where(x, fa - fb_, 1), 0)
            p = I + np.array(a, float); p[..., ax] += t; acc += p * x[..., None]; cnt += x
    m = cnt > 0; idx = -np.ones(m.shape, int); idx[m] = np.arange(m.sum()); P = lo + cell * acc[m] / cnt[m][:, None]
    e = 0.0015
    grad = lambda P: np.stack([field(P + dv) - field(P - dv) for dv in np.eye(3) * e], -1) / (2 * e)
    for _ in range(2): gr = grad(P); P = P - np.clip(gr * (field(P) / np.maximum((gr * gr).sum(-1), .2))[:, None] * .8, -cell * 0.5, cell * 0.5)
    N = grad(P); N = N / np.maximum(np.linalg.norm(N, axis=-1, keepdims=True), 1e-9)
    F = []
    for ax in range(3):
        u, w = (ax + 1) % 3, (ax + 2) % 3; a = [slice(1, n[i] - 1) for i in range(3)]; a[ax] = slice(0, n[ax] - 1); b = list(a); b[ax] = slice(1, n[ax])
        x = s[tuple(a)] != s[tuple(b)]; q = np.argwhere(x); o = np.array([1, 1, 1]); o[ax] = 0; q = q + o
        for c in q:
            r = []
            for du, dw in ((0, 0), (-1, 0), (-1, -1), (0, -1)): k = c.copy(); k[u] += du; k[w] += dw; r.append(int(idx[tuple(k)]))
            if min(r) >= 0: F.append(r)
    return P, N, F

def occlusion(field, P, N, step):
    """How open each point is (1) or shut in (0): the field along the way out (the usual trick for distance fields)."""
    o = np.zeros(len(P)); field = threaded(field)
    for i in range(1, 6):
        h = step * i; o += (h - field(P + N * h)) / h * (0.5 ** i)
    return np.clip(1 - 1.2 * o, 0, 1)

# ---------------------------------------------------------------- colour: marble with veins, gold where gold is
def marble(P, ao, seed, base=None):
    base = np.array(base if base is not None else Marble)
    v = vnoise(P * A(1, 2.6, 1), 9.0, seed) * 0.7 + vnoise(P, 23.0, seed + 1) * 0.3
    vein = np.clip(1 - np.abs(v - 0.5) / 0.035, 0, 1) ** 2
    blot = vnoise(P, 4.0, seed + 2) - 0.5
    c = base[None, :] * (1 + 0.05 * blot[:, None]) * (1 - 0.055 * vein[:, None])
    return np.clip(c * (0.58 + 0.42 * ao[:, None]), 0, 1)

CELLS = {'body': 0.0105, 'head': 0.0058, 'hand': 0.0056, 'fin': 0.0078, 'rock': 0.02}
_cache = {}
def pieces(pose, seed, curl, queen, fine=1.0):
    """The meshes of a carved nereid, each (P, N, faces, colours): the same for every statue of a pose."""
    key = (pose, seed, curl, queen, fine)
    if key in _cache: return _cache[key]
    import hashlib, pickle, tempfile                                                  # (kept on disk by what the sketch says: another view need not carve her again)
    me = open(os.path.join(S if 'S' in globals() else '.', 'nereidstatue.py'), 'rb').read(); me = me[:me.index(b'def mossed(')]
    disk = os.path.join(os.environ.get('SCULPTS', tempfile.gettempdir()), 'nereid_%s.pkl' % hashlib.sha1(me + repr(key).encode()).hexdigest()[:16])
    if os.path.exists(disk): _cache[key] = (Nereid(pose, seed, curl, queen), pickle.load(open(disk, 'rb'))); return _cache[key]
    fig = Nereid(pose, seed, curl, queen); out = []
    def add(field, lo, hi, cell, colour):
        P, N, F = nets(field, lo, hi, cell * fine); ao = occlusion(field, P, N, cell * fine * 1.5); out.append((P, N, F, colour(P, N, ao)))
    def body_col(P, N, ao):
        c = marble(P, ao, 11)
        j, along, x_, z_ = fig.tail_local(P); on = np.abs(fig.tail(P, False)) < 0.013; h_ = fig.scale(j, along, x_, z_)      # (dark under each scale's edge)
        c = c * (1 - 0.32 * (on * np.clip(1 - h_ / 0.45, 0, 1) * (P[:, 1] < -0.06))[:, None])
        g = np.abs(fig.cord(fig.upright(P))) < 0.0025; c[g] = np.array(Gold) * (0.6 + 0.4 * ao[g, None])
        return c
    pts = np.array(list(fig.sp) + fig.sh + fig.elbows + [h[0] for h in fig.hands] + [fig.neck])
    add(fig.body, np.minimum(pts.min(0) - A(0.2, 0.17, 0.19), A(-0.45, 0, 0)), np.maximum(pts.max(0) + A(0.2, 0.05, 0.19), A(0.45, 0, 0.36) if pose in ('bearer', 'gate') else -9), CELLS['body'], body_col)
    E = fig.sp[-1]
    if pose != 'gate': add(fig.fins, E - 0.42, E + 0.42, CELLS['fin'], lambda P, N, ao: marble(P, ao, 15, MarbleL))
    hb = fig.to_body(A(0, 0, 0))
    add(fig.head, hb - A(0.28, 0.66, 0.24), hb + A(0.28, 0.24, 0.27), CELLS['head'], lambda P, N, ao: marble(P, ao, 12, MarbleL) * (1 - 0.5 * fig.lines(P)[:, None]))
    for i in (0, 1):
        W = fig.hands[i][0]
        add(lambda P, i=i: fig.hand(P, i), W - 0.19, W + 0.19, CELLS['hand'], lambda P, N, ao: marble(P, ao, 13, MarbleL))
    if pose != 'gate': add(fig.rock, (-1.0, FOOT - 0.02, -0.45), (1.0, 0.05, 0.5), CELLS['rock'], lambda P, N, ao: marble(P, ao, 14, MarbleD))
    pickle.dump(out, open(disk, 'wb')); _cache[key] = (fig, out); return fig, out

def mossed(P, N, C, seed, amount, fig=None):
    """The sea's moss on a carved piece: a crust on what faces up, in patches, thicker the more it faces up, tufted."""
    patch = vnoise(P, 7.0, seed + 40) * 0.65 + vnoise(P, 19.0, seed + 41) * 0.35
    coat = np.clip((N[:, 1] - 0.2) / 0.45, 0, 1) * np.clip((patch - 0.36) / 0.2, 0, 1) * amount
    if fig is not None:                                                                # (her face is left free)
        q = fig.to_head(P); coat = coat * (1 - ss(-0.06, -0.1, q[:, 2]) * ss(-0.19, -0.15, q[:, 1]) * ss(0.12, 0.09, q[:, 1]) * ss(0.15, 0.12, np.abs(q[:, 0])))
    tuft = vnoise(P, 80.0, seed + 42); hue = vnoise(P, 11.0, seed + 43)
    mc = np.array(MossL)[None, :] * hue[:, None] + np.array(Moss)[None, :] * (1 - hue[:, None])
    mc = mc * (1 - 0.45 * (1 - tuft))[:, None] + np.array(MossD)[None, :] * 0.45 * (1 - tuft)[:, None]
    return P + N * (coat * (0.003 + 0.007 * tuft))[:, None], C * (1 - 0.92 * coat[:, None]) + mc * 0.92 * coat[:, None]

def statue(b, s, m, pose, seed, plinth=True, curl=1, fine=1.0, queen=False, moss=0.0, holds=True):
    """A carved nereid on the FB builder b, s metres a unit, mirrored by m, her rock's foot at the origin; what she holds;
    moss (0..1) grown over her."""
    fig, out = pieces(pose, seed, curl, queen, fine)
    if moss > 0: out = [mossed(P, N, C, seed, moss, fig) + (N, F) for P, N, F, C in out]; out = [(P, N, F, C) for P, C, N, F in out]
    b.stack.append(b.xf @ Matrix.Translation((0, 0.62 * s, 0)) @ Matrix.Diagonal((m * s, s, s, 1.0)))
    for P, N, F, C in out:
        base = len(b.v); xf = b.xf
        for p, c in zip(P, C):
            q = xf @ Vector(p); b.v.append((q.x, -q.z, q.y)); b.c.append(tuple(c))
        for f in F: b.f.append(tuple(base + k for k in f))
    if holds: held(b, fig, seed)
    b.stack.pop()
    if plinth:
        b.turned((0, 0, 0), [(0.82 * s, -0.1 * s), (0.78 * s, 0.05 * s), (0.84 * s, 0.1 * s), (0.0, 0.1 * s)], Marble, 18, seed + 50, lambda i: (MarbleD, Gold, MarbleL)[i])

POUR = A(0.4, 0.325, -0.4)             # the lip of the shell a bearer pours from
def shell(b, seed):
    """A great scallop on her right hand, tipped forward, its hinge toward her: ribbed, cupped, its lip where the water goes over."""
    c = A(0.33, 0.292, -0.17); out = unit(A(POUR[0] - c[0], 0, POUR[2] - c[2])); side = A(-out[2], 0, out[0]); rows, cols = 8, 28
    for face, col in ((0.0, Nacre), (-0.014, MarbleL)):
        g = []
        for i in range(rows + 1):
            t = i / rows; row = []
            for j in range(cols + 1):
                a = math.radians(-105 + 210 * j / cols); r = 0.26 * t * (0.82 + 0.18 * math.cos(a)) * (1 + 0.03 * math.cos(j * math.pi))
                q = c - out * 0.03 + out * r * math.cos(a) + side * r * math.sin(a) * 0.92
                y = 0.09 * (t ** 2) * (1 - 0.62 * max(0.0, math.cos(a)) ** 3) + 0.007 * t * math.cos(j * math.pi) + face
                row.append(Vector((q[0], c[1] + y, q[2])))
            g.append(row)
        for i in range(rows):
            for j in range(cols): b.quad(g[i][j], g[i][j + 1], g[i + 1][j + 1], g[i + 1][j], col if (j // 2) % 2 else (NacreP if face == 0 else Marble))

def held(b, fig, seed):
    """What she holds, of gold and nacre: the lamp's shell and pearl, the conch and the trident; the diadem (rig units)."""
    V_ = lambda a: tuple(float(x) for x in a)
    if not fig.queen:
        ring = [fig.to_body(A(math.sin(a) * 0.183, 0.078 + 0.022 * math.cos(a), 0.002 - math.cos(a) * 0.166)) for a in np.linspace(-1.9, 1.9, 31)]
        b.tube([V_(p) for p in ring], 0.0085, Gold, 6)
        b.sphere(V_(fig.to_body(A(0, 0.1, -0.168))), 0.02, Bead, 8, 10)
    if fig.pose in ('lamp', 'gate'):
        c = (fig.hands[0][0] + fig.hands[1][0]) * 0.5 + A(0, 0.03, -0.062)
        b.turned(V_(c), [(0.03, 0), (0.085, 0.022), (0.104, 0.05), (0, 0.034)], Nacre, 18, seed + 35, lambda i: (NacreP, Nacre, Gold, Gold)[i])
        b.sphere(V_(c + A(0, 0.088, 0)), 0.06, Pearl, 12, 16)
    elif fig.pose == 'bearer':
        shell(b, seed)
    elif fig.pose == 'conch':
        d = fig.conch_dir(); a0 = fig.lips + d * 0.005; up = unit(np.cross(d, A(0, 1, 0))); w = np.cross(up, d); n_, m_ = 40, 16; g = []
        for i in range(n_ + 1):
            t = i / n_; body = 0.007 + 0.05 * t ** 1.5 if t < 0.8 else 0.0428 + 0.024 * math.sin((t - 0.8) / 0.2 * math.pi * 0.62); row = []
            for j in range(m_ + 1):
                a = math.tau * j / m_; whorl = ((t * 7 + j / m_) % 1.0); rad = body * (0.84 + 0.3 * math.sin(whorl * math.pi) ** 0.6) * (1 + 0.1 * (t > 0.75) * math.cos(a * 5))
                row.append(Vector(V_(a0 + d * 0.33 * t + (up * math.cos(a) + w * math.sin(a)) * rad)))
            g.append(row)
        for i in range(n_):
            for j in range(m_): b.quad(g[i][j], g[i][j + 1], g[i + 1][j + 1], g[i + 1][j], Gold if i >= n_ - 2 else (MarbleL if (int(i / n_ * 7 + j / m_) % 2) else Marble))
        b.fan([g[-1][j] for j in range(m_)], NacreP) if hasattr(b, 'fan') else [b.tri(Vector(V_(a0 + d * 0.31)), g[-1][j], g[-1][j + 1], NacreP) for j in range(m_)]
        tx, tz = -0.4, -0.135
        b.cyl((tx, -0.6, tz), (tx, 1.25, tz), 0.016, 0.016, Gold, 8)
        b.cyl((tx - 0.1, 1.22, tz), (tx + 0.1, 1.22, tz), 0.018, 0.018, Gold, 8)
        for k in (-1, 0, 1): b.limb([Vector((tx + 0.1 * k, 1.22, tz)), Vector((tx + 0.105 * k, 1.36 + (0.06 if k == 0 else 0), tz)), Vector((tx + 0.09 * k, 1.42 + (0.06 if k == 0 else 0), tz))], [0.016, 0.012, 0.002], Gold, 6, seed + 34 + k)

# ---------------------------------------------------------------- on its own: a plinth, a statue, a camera
if '--python' in sys.argv and os.path.basename(sys.argv[sys.argv.index('--python') + 1]) == 'nereidstatue.py':
    ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else ['/tmp/statue.png', 'lamp', 'front', '24', '800', '800']
    OUT, POSE, VIEW, SPP, W_, H_ = ARGS[0], ARGS[1], ARGS[2], int(ARGS[3]), int(ARGS[4]), int(ARGS[5])
    import time
    sc = sketch_scene('NereidStatue', (30, 30, 30), (0.42, 0.4, 0.36), 'StatueFloor')
    poses = ['lamp', 'conch', 'bearer', 'gate'] if POSE == 'all' else [POSE]; MOSSY = float(os.environ.get('MOSS', '0.8')); TURN = float(os.environ.get('TURN', '0'))
    for k, pz in enumerate(poses):
        t0 = time.time(); b = FB()
        with b.push(((k - (len(poses) - 1) / 2) * 2.6, 0, 0)):
            b.box((0, 0.2, 0), (2.0, 0.4, 2.0), MarbleD)
            with b.push((0, 0.4, 0), yaw=TURN): statue(b, 1.6, 1, pz, 3 + k, False, 1, queen=(pz == 'bearer'), moss=MOSSY, fine=float(os.environ.get('FINE', '1')))
        ob = b.build('statue_' + pz, 0, 0, sc); print(pz, len(b.f), 'faces', '%.1fs' % (time.time() - t0))
    sun = next(o for o in sc.objects if o.type == 'LIGHT'); sun.data.energy = 4.0; sun.rotation_euler = (math.radians(48), 0, math.radians(-52)); sun.data.angle = math.radians(3)
    y0 = 0.4 + 0.62 * 1.6
    views = {'tail': ((0.45, y0 - 0.5, -0.2), (1.2, y0 + 0.2, -3.2), 60), 'near': ((0, y0 + 0.93, 0), (0.25, y0 + 0.9, -2.0), 70), 'bust': ((0, y0 + 0.62, 0), (0.7, y0 + 0.85, -2.6), 62), 'front': ((0, y0 + 0.2, 0), (2.2, y0 + 0.9, -4.6), 50), 'face': ((0, y0 + 0.98, -0.05), (0.5, y0 + 1.05, -1.2), 85), 'side': ((0, y0, 0), (5.0, y0 + 0.6, -0.6), 45),
             'back': ((0, y0 + 0.3, 0), (-1.8, y0 + 1.0, 4.2), 50), 'hands': ((0, y0 + 1.1, 0), (0.6, y0 + 1.7, -1.6), 70), 'all': ((0, y0, 0), (0.0, y0 + 1.6, -9.5), 45)}
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True
    sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x, sc.render.resolution_y = W_, H_
    shots = []
    for v in VIEW.split(','):
        look, eye, lens = views[v]; cam.lens = lens
        a, e = Vector((look[0], -look[2], look[1])), Vector((eye[0], -eye[2], eye[1])); co.location = e; co.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = OUT if ',' not in VIEW else OUT[:-4] + '_' + v + '.png'; bpy.ops.render.render(write_still=True, scene=sc.name); shots.append(sc.render.filepath)
    if len(shots) > 1:                                                                 # (one sheet of them, left to right)
        ims = [bpy.data.images.load(p) for p in shots]; row = np.concatenate([np.array(im.pixels[:], np.float32).reshape(H_, W_, 4) for im in ims], 1)
        sheet = bpy.data.images.new('sheet', W_ * len(ims), H_); sheet.pixels.foreach_set(row.ravel()); sheet.filepath_raw = OUT; sheet.file_format = 'PNG'; sheet.save()
