# The archery range in the woods (Archery/): Robyn's booth, a lodge of round logs under moss-green shingles with antlers and a gilt
# arrow in its gable, bows on its back wall, sheaves in barrels; the targets, a coiled boss of straw with a painted face on three
# legs; the board with the best names; straw bales that stop what misses; the streamer that shows the wind; the signpost by the
# road; the longbow and the arrows. Game metres, y up, fronts at -z. The places are Archery/Model/ArcherySpot.cs's. The game's is
# Archery/ArcheryMeshes.cs.
# Headless: blender -b --factory-startup --python tools/blender_sketch/archerylook.py -- OUT.png VIEW SAMPLES W H
#   VIEW: place, booth, target, board, sign, bow
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'recordlook.py').read().rsplit('if bpy.app.background:', 1)[0])
MOSS, FERN, CRIMSON, HONEY, CHALK = hexc('#4f7a3c'), hexc('#2f5a3a'), hexc('#b8382f'), hexc('#f0b93a'), hexc('#f4eedd')
BARK, BARE, STRAW_, STRAWD = hexc('#6b4a30'), hexc('#c99a63'), hexc('#e0bd62'), hexc('#b98f3e')
RINGS = [hexc('#f4efe2'), hexc('#3a3f4a'), hexc('#3f7fc0'), hexc('#cf3d34'), hexc('#f2b632')]   # from the rim in

def log_(b, a, c, r, seed=0):
    """A round log: bark, its cut ends pale with a ring."""
    a, c = Vector(a), Vector(c); d = (c - a).normalized(); b.cyl(a, c, r, r * .94, shade(BARK, .2 * (H(seed, 3) - .5)), 10)
    for p, n, q in ((a, -d, r), (c, d, r * .94)): b.cyl(p, p + n * .012, q * .86, q * .8, BARE, 10); b.cyl(p + n * .012, p + n * .016, q * .42, q * .38, dark(BARE, .18), 8)

FLIP = False
def lash(b, c, d, r, n=4, t=.011, col=None):
    """Cord wound n times round something r thick that runs along d."""
    c, d = Vector(c), Vector(d).normalized()
    for i in range(n): o = c + d * (t * 2.05 * (i - (n - 1) / 2)); b.cyl(o - d * t * .9, o + d * t * .9, r + t * .8 * (1 if i % 2 else .7), r + t * .8 * (1 if i % 2 else .7), shade(col or CHALK, -.12 if i % 2 else 0), 9)

def face(b, c, n, r):
    """A painted face: five rings, each a hair before the next."""
    n = Vector(n).normalized(); u = V(0, 1, 0).cross(n).normalized(); v = n.cross(u)
    for i in range(5):
        q = r * (1 - i / 5); k = 28; o = c + n * (.004 * i + .002)
        b._emit([o] + [o + u * math.sin(math.tau * j / k) * q + v * math.cos(math.tau * j / k) * q for j in range(k)], [(0, 1 + j, 1 + (j + 1) % k) if FLIP else (0, 1 + (j + 1) % k, 1 + j) for j in range(k)], RINGS[i], False)

def arrow(b, feather=CRIMSON, L_=.62):
    """An arrow along -z, its nock at the origin."""
    b.cyl((0, 0, 0), (0, 0, -L_), .0085, .0085, LIGHT, 7); b.cyl((0, 0, .008), (0, 0, -.03), .012, .011, feather, 7)
    b.lathe((0, 0, 0), [(0, 0)], LIGHT, 3) if False else None
    b.cyl((0, 0, -L_ + .01), (0, 0, -L_ - .03), .016, .018, STEEL, 7); b.cyl((0, 0, -L_ - .03), (0, 0, -L_ - .11), .018, 0, STEEL, 7)
    for k in range(3):
        a = math.tau * k / 3 + math.pi / 2; d = V(math.cos(a), math.sin(a), 0); w = d.cross(V(0, 0, 1)) * .0035
        q = [d * .008 + V(0, 0, -.045), d * .05 + V(0, 0, -.02), d * .052 + V(0, 0, -.09), d * .008 + V(0, 0, -.2)]
        for s in (-1, 1): b._emit([p + w * s for p in q], [(0, 1, 2, 3), (3, 2, 1, 0)], feather if k else CHALK, False)
STEEL = hexc('#b9bec7')

def limb(b, s, bend=0.):
    """One limb of the bow (s: up or down), from the grip to its horn nock; the archer behind it at +z."""
    P = lambda t: V(0, s * (.07 + .43 * t), -.055 * math.sin(t * 2.2) + .13 * t ** 2.2)
    pts = [P(i / 9) for i in range(10)]; b.sweep(pts, [.036 - .016 * i / 9 for i in range(10)], [.026 - .010 * i / 9 for i in range(10)], hexc('#a8683a'), 7)
    for i in (1, 2): lash(b, P(i / 9 + .03), P(.3) - P(.1), .017, 3, .007, HONEY)
    b.sweep([P(.96), P(1.03)], [.024, .012], [.02, .01], CHALK, 7)

def bow(b, drawn=0.):
    b.sweep([V(0, y, 0) for y in (-.09, -.05, 0, .05, .09)], [.036, .044, .04, .044, .036], [.034, .044, .04, .044, .034], FERN, 8)
    for y in (-.088, .088): b.cyl(V(0, y - .009, 0), V(0, y + .009, 0), .024, .024, HONEY, 9)
    limb(b, 1); limb(b, -1)
    tip = V(0, .5, .085); n = V(0, 0, .09 + .3 * drawn)
    b.cyl(tip, n, .004, .004, CHALK, 5); b.cyl(V(0, -.5, .085), n, .004, .004, CHALK, 5)

def target(b, high=1.1, r=.6):
    """A target, its middle on the ground, its face at -z: the gold is `high` up."""
    c = V(0, high, 0)
    # the boss: straw wound in a coil, bound across; thick at the rim
    for i in range(6):
        q = r * (.12 + i * .172); n = max(8, 10 + 5 * i)
        b.sweep([c + V(math.cos(math.tau * j / n) * q, math.sin(math.tau * j / n) * q, .03) for j in range(n + 1)], [.062] * (n + 1), [.085] * (n + 1), shade(STRAW_, .14 * (H(i, 4) - .5)), 6)
    for j in range(16): a = math.tau * j / 16; d = V(math.cos(a), math.sin(a), 0); b.sweep([c + d * (r * .90) + V(0, 0, -.055), c + d * (r * 1.085) + V(0, 0, -.02), c + d * (r * 1.085) + V(0, 0, .08)], [.02] * 3, [.012] * 3, CRIMSON if j % 2 else CHALK, 5)
    face(b, c + V(0, 0, -.062), (0, 0, -1), r * .9)
    for j in range(3): a = math.tau * j / 3 + .5; b.sphere(c + V(math.cos(a), math.sin(a), 0) * r * .84 + V(0, 0, -.085), .018, GILT, 4, 7)
    # its legs: two before, one behind, a bar it rests on, lashed
    top = high + r * .98
    for s in (-1, 1): log_(b, (s * .58, -.1, .0), (s * .12, top + .22, .13), .042, 5 + s)
    log_(b, (0, -.1, .92), (0, top + .16, .14), .04, 8); log_(b, (-.56, high - r * .99, .06), (.56, high - r * .99, .06), .038, 9)
    for s in (-1, 1): lash(b, V(s * .47, high - r * .99, .06), (1, 0, 0), .05, 4)
    lash(b, V(0, top + .1, .135), (0, 1, 0), .085, 6, .012)

def shingle_roof(b, w, e, t, d, col, rows=6, n=12, lean=0.):
    """Two slopes of round-ended shingles: half as wide as w, eaves at e, top at t, half as deep as d."""
    for s in (-1, 1):
        a = math.atan2(t - e, d); L2 = math.hypot(t - e, d)
        for r in range(rows):
            for k in range(n + 1 - r % 2):
                x = lerp(-w, w, (k + .5 * (r % 2)) / n); f = (r + .4) / rows; y = e + (t - e) * f + .07 * (abs(x) / w) ** 2; z = s * d * (1 - f)
                b.stack.append(b.xf @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(s * a, 4, 'X') @ Matrix.Rotation(.1 * (H(k + 31 * r, s + 9) - .5), 4, 'Y'))
                c = shade(col, .3 * (H(k + 20 * r, 7 + s) - .5)); q = w / n * .96; l = L2 / rows * .78; b.round_box((0, 0, 0), (2 * q, .04, 2 * l), .014, c, 1); b.pop()

def antlers(b, p, s):
    for q in (-1, 1):
        main = [Vector(p) + V(q * x, y, z) * s for x, y, z in ((.04, 0, 0), (.2, .12, -.03), (.36, .34, -.05), (.34, .6, 0))]; b.sweep(main, [.04 * s, .035 * s, .026 * s, 0], [.04 * s, .035 * s, .026 * s, 0], BARE, 7)
        for i, d in ((1, V(.03, .2, -.06)), (2, V(.2, .14, -.03)), (2, V(-.08, .22, -.05))): m = main[i]; b.sweep([m, m + V(q * d.x, d.y, d.z) * s * .6, m + V(q * d.x * .9, d.y * 1.15, d.z) * s], [.028 * s, .02 * s, 0], [.028 * s, .02 * s, 0], BARE, 6)

def booth(b):
    """Robyn's booth, its middle on the ground: 3.2 m wide; whoever minds it stands behind the counter, at z = -.4."""
    W, FZ_, BZ_, E, T = 1.5, -1.12, 1.0, 2.35, 3.35
    # the floor: split logs; corner posts, forked, the beams in the forks
    for i in range(9): b.round_box((0, .03, lerp(FZ_ + .12, BZ_ - .05, i / 8)), (2 * W + .1, .09, .235), .03, shade(LIGHT, .2 * (H(i, 41) - .5)), 1)
    for s in (-1, 1):
        for z in (FZ_, BZ_):
            log_(b, (s * W, -.3, z), (s * W, E - .02, z), .085, 3 + s); b.sweep([V(s * W, E - .42, z), V(s * (W + .1), E - .1, z), V(s * (W + .17), E + .2, z)], [.06, .05, .035], [.06, .05, .035], BARK, 7)
            b.sweep([V(s * W, .1, z), V(s * W, .3, z)], [.2, .19], [.2, .19], STONE, 7)
        log_(b, (s * W, E + .02, FZ_ - .42), (s * W, E + .02, BZ_ + .42), .07, 11 + s)
    for z in (FZ_, BZ_): log_(b, (-W - .36, E + .14, z), (W + .36, E + .14, z), .072, 15)
    # the gables: a painted board with a small face, the gilt arrow through it
    for z, s in ((FZ_ - .02, -1), (BZ_ + .02, 1)):
        for i in range(13): x = lerp(-W, W, i / 12); pass
    # (the roof falls to the front and the back: the gables are at the sides)
    shingle_roof(b, W + .42, E + .12, T, 1.62, MOSS, 7, 13)
    for s in (-1, 1):
        for q in (-1, 1): b.beam(V(s * (W + .44), E + .06, q * 1.68), V(s * (W + .44), T + .1, -q * .05), .07, .13, CRIMSON)
        for i in range(5): z = lerp(-.95, .95, (i + .5) / 5); h = (T - E - .2) * (1 - abs(z) / 1.25); b.round_box((s * (W + .03), E + .16 + h / 2, z), (.05, max(.1, h), .36), .012, shade(BARE, .2 * (H(i, 50 + s) - .5)), 1)
        face(b, V(s * (W + .075), E + .44, 0), (s, 0, 0), .21)
    log_(b, (-W - .5, T + .05, 0), (W + .5, T + .05, 0), .065, 17)
    for i in range(7): x = lerp(-W - .2, W + .2, i / 6) + .1 * H(i, 60); b.sphere((x, T + .1, .05 * (H(i, 61) - .5)), .07 + .04 * H(i, 62), shade(hexc('#86b24e'), .2 * (H(i, 63) - .5)), 5, 8)
    # over the front: the sign, a shield with antlers, a long gilt arrow under it
    c = V(0, E + .42, FZ_ - .58); b.cyl(c + V(0, 0, .03), c, .3, .31, OAK, 18); face(b, c + V(0, 0, -.004), (0, 0, -1), .26); antlers(b, c + V(0, .22, .02), .8)
    b.stack.append(b.xf @ Matrix.Translation(c + V(-.72, -.02, -.05)) @ Matrix.Rotation(math.pi / 2 * -1, 4, 'Y') @ Matrix.Scale(2.2, 4)); arrow(b, CRIMSON); b.pop()
    # the counter: a slab of a trunk on panels of fern green, each with a leaf or a crossed pair of arrows
    b.round_box((0, .8, FZ_ + .05), (2 * W - .12, .08, .56), .035, BARE, 2); b.sweep([V(x, .78 + .012 * math.sin(x * 7), FZ_ - .25) for x in [lerp(-W + .08, W - .08, i / 12) for i in range(13)]], [.07] * 13, [.05] * 13, BARK, 6)
    for i in range(3):
        c = V(-.93 + .93 * i, .4, FZ_ - .03); panel(b, c, V(1, 0, 0), V(0, 0, -1), .9, .68, OAK, FERN if i != 1 else CRIMSON, .075, .045)
        if i == 1: face(b, c + V(0, 0, -.06), (0, 0, -1), .25)
        else:
            for s in (-1, 1): b.stack.append(b.xf @ Matrix.Translation(c + V(s * .24, -.2, -.055 - .012 * s)) @ Matrix.Rotation(math.pi / 2, 4, 'X') @ Matrix.Rotation(s * .55, 4, 'Y') @ Matrix.Scale(.85, 4)); arrow(b, HONEY if s > 0 else CHALK); b.pop()
    # the back wall: boards, five bows on pegs, two quivers; a shelf with coils of string and pots of feathers
    for i in range(13): x = lerp(-W + .1, W - .1, i / 12); b.round_box((x, 1.22, BZ_ + .02), (.235, 2.3, .05), .014, shade(LIGHT, .22 * (H(i, 21) - .5)), 1)
    for i, k in enumerate((-1.14, -.76, .76, 1.14)):
        b.stack.append(b.xf @ Matrix.Translation((k, 1.62, BZ_ - .09)) @ Matrix.Rotation(.10 * (-1) ** i, 4, 'Z') @ Matrix.Rotation(math.pi / 2, 4, 'Y') @ Matrix.Scale(1.05, 4)); bow(b); b.pop(); b.cyl((k, 1.72, BZ_), (k, 1.72, BZ_ - .13), .018, .018, DARK, 6)
    b.round_box((0, 1.28, BZ_ - .14), (1.05, .045, .28), .012, OAK, 1)
    for i, (x, c) in enumerate(((-.36, CRIMSON), (-.06, CHALK), (.24, HONEY))):
        b.lathe((x, 1.30, BZ_ - .14), [(0, 0), (.065, 0), (.08, .06), (.055, .12), (.065, .14), (.05, .14), (.045, .1)], [MOSS, hexc('#c96f45'), DEEP][i], 10)
        for k in range(6): a = H(i, k) * 6.28; b.sweep([V(x, 1.42, BZ_ - .14), V(x + .05 * math.cos(a), 1.52, BZ_ - .14 + .05 * math.sin(a)), V(x + .09 * math.cos(a), 1.62 + .03 * H(k, i), BZ_ - .14 + .08 * math.sin(a))], [.008, .03, 0], [.004, .008, 0], c, 5)
    quiver(b, V(0, 1.98, BZ_ - .1), 0)
    for s in (-1, 1): sheaf(b, V(s * 1.16, 0, .35), 20 + s)
    # a lantern at the front, pennons under the eaves
    for i in range(13): x = lerp(-W, W, i / 12); z = FZ_ - .46; y = E + .06 - .05 * math.sin(math.pi * ((i * 1.) % 4) / 4); c = (CRIMSON, CHALK, FERN)[i % 3]; b._emit([V(x - .1, y, z), V(x + .1, y, z), V(x, y - .24, z - .02)], [(0, 1, 2), (2, 1, 0)], c, False)
    tube(b, [V(lerp(-W, W, i / 12), E + .07, FZ_ - .46) for i in range(13)], .012, CHALK, 5)

def quiver(b, p, lean):
    """A leather quiver, its mouth up, arrows in it."""
    b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Rotation(lean, 4, 'Z')); LE = hexc('#8a4f2e')
    b.lathe((0, -.26, 0), [(0, 0), (.06, 0), (.07, .04), (.085, .36), (.095, .38), (.095, .42), (.075, .42), (.07, .38)], LE, 10); b.lathe((0, -.26, 0), [(.074, .08), (.08, .1), (.076, .12)], HONEY, 10); b.lathe((0, -.26, 0), [(.083, .28), (.09, .3), (.086, .32)], HONEY, 10)
    for k in range(5): a = k * 1.3; x, z = .035 * math.cos(a), .035 * math.sin(a); c = (CRIMSON, CHALK, HONEY, FERN, CRIMSON)[k]; b.cyl((x, .1, z), (x * 1.5, .25, z * 1.5), .008, .008, LIGHT, 5); [b._emit([V(x * 1.5, .17, z * 1.5), V(x * 1.5 + .035 * math.cos(q), .2, z * 1.5 + .035 * math.sin(q)), V(x * 1.5 + .035 * math.cos(q), .28, z * 1.5 + .035 * math.sin(q)), V(x * 1.5, .27, z * 1.5)], [(0, 1, 2, 3), (3, 2, 1, 0)], c, False) for q in (a, a + 2.1, a + 4.2)]
    b.pop()

def sheaf(b, p, seed, r=.2, h=.5):
    """A keg full of arrows, feathers up."""
    p = Vector(p); b.lathe(p, [(0, 0), (r * .86, 0), (r, h * .5), (r * .88, h), (r * .78, h), (r * .8, h * .8), (0, h * .8)], OAK, 12)
    for y in (.16, .8): b.lathe(p + V(0, h * y, 0), [(r * (.94 if y < .5 else .93), -.02), (r * 1.0, -.015), (r * 1.0, .015), (r * .94, .02)], IRON, 12)
    for k in range(14):
        a = H(k, seed) * 6.28; q = r * .68 * H(k, seed + 1) ** .5; d = V(q * math.cos(a), 0, q * math.sin(a)); u = (V(0, 1, 0) + d * .9).normalized(); f = p + d + V(0, h * .7, 0); t = f + u * (.34 + .08 * H(k, seed + 2)); c = (CRIMSON, CHALK, HONEY, FERN)[k % 4]
        b.cyl(f, t, .008, .008, LIGHT, 5)
        for j in range(3): w = V(math.cos(a + 2.1 * j), 0, math.sin(a + 2.1 * j)) * .034; b._emit([t - u * .13, t - u * .1 + w, t - u * .01 + w, t - u * .02], [(0, 1, 2, 3), (3, 2, 1, 0)], c, False)

def names(b):
    """The board with the best names, its front at -z: a slate between two trunks under a shingled ridge."""
    for s in (-1, 1): log_(b, (s * 1.16, -.3, 0), (s * 1.16, 2.5, 0), .075, 30 + s); b.sweep([V(s * 1.16, .05, 0), V(s * 1.16, .22, 0)], [.2, .18], [.2, .18], STONE, 7)
    b.round_box((0, 1.42, .02), (2.16, 1.62, .07), .02, DARK, 1); b.round_box((0, 1.34, -.02), (2.0, 1.36, .05), .008, SLATE, 1)
    for y in (.62, 2.06): log_(b, (-1.24, y, -.05), (1.24, y, -.05), .05, 33)
    b.round_box((0, 2.23, -.03), (1.9, .25, .06), .03, CRIMSON, 2)
    for s in (-1, 1): face(b, V(s * 1.16, 2.06, -.115), (0, 0, -1), .14); lash(b, V(s * 1.16, .62, -.05), (1, 0, 0), .055, 5); lash(b, V(s * 1.16, 2.06, -.05), (1, 0, 0), .055, 3)
    shingle_roof(b, 1.45, 2.44, 2.86, .42, MOSS, 3, 10); log_(b, (-1.5, 2.9, 0), (1.5, 2.9, 0), .05, 35)
    b.round_box((.5, .7, -.12), (.5, .03, .12), .01, OAK, 1); b.cyl((.4, .73, -.12), (.5, .73, -.13), .012, .012, WHITE, 6)

def bales(b):
    """What stops the arrows that miss: bales of straw on each other, in a shallow bow, 16 m wide."""
    for row in range(3):
        n = 15 - row
        for i in range(n):
            if row == 2 and H(i, 70) < .35: continue
            x = (i - (n - 1) / 2) * 1.13; z = .035 * x * x * .35 + .05 * H(i, row + 71); b.stack.append(b.xf @ Matrix.Translation((x, .27 + .5 * row, z)) @ Matrix.Rotation(-.03 * x + .1 * (H(i, row + 73) - .5), 4, 'Y')); c = shade(STRAW_, .2 * (H(i, row + 75) - .5))
            b.round_box((0, 0, 0), (1.1, .5, .58), .09, c, 2)
            for s in (-1, 1): b.round_box((s * .26, 0, 0), (.03, .512, .592), .012, CRIMSON if (i + row) % 3 == 0 else DARK, 1)
            for k in range(7): a = H(k + 9 * i, row + 77) * 6.28; y = .5 * (H(k, i + 78) - .5); q = V(.9 * (H(k, i + row) - .5), y * .8, -.29); b.beam(q, q + V(.09 * math.cos(a), .09 * math.sin(a), -.05), .012, .008, light(c, .15))
            b.pop()

def streamer(b):
    """The mast with the wind in its streamer (the cloth flies to +x), 5.4 m."""
    b.lathe((0, -.2, 0), [(.09, 0), (.08, .6), (.045, 5.5)], CHALK, 9); b.sweep([V(0, .1, 0), V(0, .3, 0)], [.3, .26], [.3, .26], STONE, 7)
    for i in range(6): y = .6 + .8 * i; b.cyl(V(0, y, 0), V(0, y + .3, 0), .087 - .006 * i, .085 - .006 * i, CRIMSON, 9)
    b.sphere((0, 5.42, 0), .1, GILT, 8, 12)
    g = [[V(.05 + 1.9 * u, 5.1 - .34 * v * (1 - .62 * u) - .17 * (1 - .62 * u) * 0 - .22 * u * u, .1 * math.sin(u * 8) * u) for v in (0, .5, 1)] for u in [i / 14 for i in range(15)]]; grid(b, g, lambda i, j: [CRIMSON, CHALK][(i // 3) % 2], both=True)

def sign(b):
    """The signpost by the road: a board cut like an arrow, pointing to -x, a little face over it. The word is written by the game."""
    log_(b, (0, -.35, 0), (0, 2.0, 0), .07, 40); b.sweep([V(0, .02, 0), V(0, .16, 0)], [.28, .22], [.28, .22], STONE, 7)
    pts = [(.72, .17), (.58, 0), (.72, -.17), (-.62, -.17), (-.62, -.27), (-.94, 0), (-.62, .27), (-.62, .17)]
    plate(b, [(x, 1.42 + y) for x, y in pts], -.13, -.07, BARE); plate(b, [(x * .93 - .0, 1.42 + y * .8) for x, y in pts], -.137, -.13, light(BARE, .25))
    b.cyl((0, 1.86, -.05), (0, 1.86, -.10), .23, .23, OAK, 16); face(b, V(0, 1.86, -.105), (0, 0, -1), .2)
    b.stack.append(b.xf @ Matrix.Translation((.12, 1.98, -.32)) @ Matrix.Rotation(2.75, 4, 'Y') @ Matrix.Rotation(-.25, 4, 'X') @ Matrix.Scale(.8, 4)); b.pop()

def line(b):
    """The line one shoots from, 19 m of it: a split log let into the ground, a peg with the lane's colour at each lane, a basket of arrows by it."""
    for i in range(9): x = -8.4 + 2.1 * i; b.round_box((x, .01, -.42), (2.05, .09, .13), .03, shade(CHALK, .08 * (H(i, 80) - .5)), 1)
    for l in range(4):
        x = (l - 1.5) * 4.7; c = (FERN, CRIMSON, BLUE, HONEY)[l]
        for s in (-1, 1): b.cyl((x + s * 2.0, -.2, -.42), (x + s * 2.0, .62, -.42), .045, .038, BARE, 8); b.sphere((x + s * 2.0, .65, -.42), .06, c, 6, 9)
        sheaf(b, V(x + 1.15, 0, .2), 90 + l, .15, .36)

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('Archery', (60, 60, 16), (0.30, 0.47, 0.20), 'Grass'); b = FB()
    def put(f, x, z, y=0, yaw=0, *a): b.stack.append(b.xf @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(yaw, 4, 'Y')); n0 = sum(len(f) - 2 for f in b.f); f(b, *a); b.pop(); print(f.__name__, sum(len(f) - 2 for f in b.f) - n0, 'triangles')
    if VIEW == 'target': put(target, 0, 0)
    elif VIEW == 'bow': put(bow, -.5, 0, .7, .5); put(bow, .45, 0, .7, .9, 1.); put(arrow, .1, .1, .2, 1.57)
    elif VIEW == 'sign': put(sign, 0, 0); put(streamer, 2.2, 1)
    elif VIEW == 'board': put(names, 0, 0)
    elif VIEW == 'booth': put(booth, 0, 0)
    else:
        put(booth, 3.3, 5.9); put(names, -2.6, 6.4); put(line, 0, 0); put(bales, 0, -32.4, 0, math.pi); put(streamer, 9.2, -26)
        for l in range(4):
            for i in range(3): put(target, (l - 1.5) * 4.7 + (-1.25, 0, 1.5)[i], -(12, 20, 30)[i], 0, math.pi, (.95, 1.1, 1.35)[i])
    b.build('place', 0)
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    # (Blender's y is the game's -z)
    at, frm, ln = {'place': ((0, 8, .6), (-7.5, -15, 6.5), 30), 'booth': ((0, .2, 1.6), (-2.4, 7.2, 2.1), 40), 'target': ((0, 0, 1.0), (-1.3, 4.6, 1.5), 48), 'board': ((0, 0, 1.5), (-1.2, 6, 1.8), 44), 'sign': ((.8, 0, 2.2), (-1, 9, 2.0), 42), 'bow': ((0, 0, .7), (-.3, 3.0, 1.0), 60)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 3; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
