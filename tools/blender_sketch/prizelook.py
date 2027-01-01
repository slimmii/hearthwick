# Oriel, the horse whoever rode every race of the record keeper's has for good (Records/): Argent's cut (steedlook.py), but golden, with a
# mane like cream, in crimson instead of blue, and in place of the breast's cloth a winner's garland: laurel round the neck, with roses in
# it and a rosette where it hangs lowest. The game's is Scripts/Ambient/AnimalMeshes.Noble.cs (Regalia, Garland). Headless:
#   blender -b --factory-startup --python tools/blender_sketch/prizelook.py -- OUT.png VIEW SAMPLES W H      (VIEW as in steedlook.py)
import os
S1 = os.path.dirname(os.path.abspath(__file__)) + '/'
P = open(S1 + 'steedlook.py').read().replace("os.path.dirname(os.path.abspath(__file__)) + '/'", 'S1')
for a, b in [("hexc('#f3eee6'), hexc('#c3c8d3'), hexc('#dfe0e8'), hexc('#d9c6c4'), hexc('#e0b04a')", "hexc('#d99a3e'), hexc('#a8672a'), hexc('#f7ecd0'), hexc('#c98f68'), hexc('#e8bd55')"),
             ("hexc('#2f4fa8'), hexc('#22397c')", "hexc('#a3263a'), hexc('#6e1828')"), ("hexc('#3f6fd8')", "hexc('#2f9a62')"), ("hexc('#33518f')", "hexc('#4a2c1a')")]:
    assert a in P, a; P = P.replace(a, b)
head, rest = P.split("    # the breast's cloth:", 1); _, rest = rest.split("    # the saddle, small and light", 1)
GARLAND = '''
    # the garland: a rope of laurel from the withers down round the breast, its leaves lying back along it
    O = np.array([0, 1.22, -.58]); top = np.array([0, .62, .78])
    def at(a):
        d = np.array([math.sin(a), 0, 0]) + top * math.cos(a) * (1 if math.cos(a) > 0 else 1.0); d /= np.linalg.norm(d); p = O + d * march(O[None], d[None], r0=.9)[0]
        return Vector(p), Vector(normals(p[None])[0])
    N = 56; ring = [at(math.tau * k / N) for k in range(N)]
    for k in range(N):
        p, n = ring[k]; q, m = ring[(k + 1) % N]; b.beam(p + n * .02, q + m * .02, .05, .05, hexc('#3f6b35'))
        down = 1 if k < N / 2 else -1; al = (q - p).normalized() * -down; sd = n.cross(al).normalized()
        for j, s in enumerate((-1, 0, 1)):
            w = .019 + .004 * ((k * 7 + j) % 3); c = [hexc('#4f8a3f'), hexc('#6da24a'), hexc('#3d7438')][(k + j) % 3]; o = p + n * (.03 + .012 * (s == 0)) + sd * s * .022
            tip = o + (al * .8 + sd * s * .75 + n * .35).normalized() * .1; mid = (o + tip) * .5 + n * .012; r = (tip - o).cross(n).normalized() * w
            b._emit([o, mid + r, tip, mid - r, mid + n * .008], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (4, 1, 0), (4, 2, 1), (4, 3, 2), (4, 0, 3)], c, False)
    def rose(p, n, r, c):
        u = n.cross(V(0, 1, 0)).normalized(); v = n.cross(u)
        for row, (k, rr, h) in enumerate(((7, 1, 0), (5, .68, .3), (3, .36, .52))):
            for i in range(k): a = math.tau * (i + .5 * row) / k; b.ellipsoid(p + n * r * h + (u * math.cos(a) + v * math.sin(a)) * r * rr * .62, (r * .44, r * .44, r * .36), mix(c, PALE, .1 * row + .1 * (i % 2)), 5, 7)
    for k, c in ((7, '#c8324a'), (13, '#f3e2b8'), (19, '#c8324a'), (37, '#c8324a'), (43, '#f3e2b8'), (49, '#c8324a')): p, n = ring[k]; rose(p + n * .05, n, .052, hexc(c))
    p, n = ring[N // 2]; u = V(1, 0, 0); v = n.cross(u).normalized()          # the rosette: pleats of crimson round a gold coin, two ribbons under it
    for k in range(16):
        a, c_ = math.tau * k / 16, math.tau * (k + 1) / 16; f = lambda t, r, h: p + n * h + (u * math.cos(t) + v * math.sin(t)) * r
        b._emit([p + n * .07, f(a, .1, .045), f((a + c_) / 2, .108, .065), f(c_, .1, .045)], [(0, 1, 2), (0, 2, 3), (2, 1, 0), (3, 2, 0)], BLUE if k % 2 else PALE, False)
    b.ellipsoid(p + n * .072, (.05, .05, .02), GOLD_, 7, 14)
    for s in (-1, 1):
        q = p + n * .04 + V(s * .03, -.05, 0); e = q + V(s * .05, -.19, .02); w = V(.026, 0, 0); b._emit([q - w, q + w, e + w, e + V(0, .03, 0), e - w], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], BLUE, False)
    b.bind(weights)
'''
exec(head + GARLAND + "    # the saddle, small and light" + rest)
