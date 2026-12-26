# Cooking (game metres, y up, fronts at -z): the six herbs as the shops sell them, a bunch tied with string, each to be told from the
# others by its outline (hare's mint: round leaves in pairs under lilac whorls; otterwort: straps and blue bells; heron's dill: feathers
# under yellow umbels; seal's sage: woolly grey leaves and violet spikes; goat's thyme: a low red-stemmed bush full of pink; bear's
# garlic: broad leaves, white pompoms, bulbs below), the seven dishes, by what went in (garden, sweet, catch and what they make
# together), each with a sprig of its herb on top, and the long-handled pan one cooks in over any fire, with its ladle.
# Ported to Cooking/CookingMeshes.cs. Headless:
#   blender -b --factory-startup --python tools/blender_sketch/cooking.py -- OUT.png VIEW SAMPLES W H   (VIEW: herbs, dishes, pan)
import sys, os, math
S = os.path.dirname(os.path.abspath(__file__)) + '/'
exec(open(S + 'catchlook.py').read().rsplit('if bpy.app.background:', 1)[0])

STRING = hexc('#d9b98a')
def stems(b, n, h, r0, r1, col, seed, lean=1.0, r=.0045):
    """A handful of stems through the knot at .1, fanning out over it and a little under it; what each ends in: (tip, way, k)."""
    out = []
    for k in range(n):
        a = 2.4 * k + seed; q = math.sqrt((k + .5) / n); d = D(a); foot = d * r0 * q; knot = Y * .1 + d * .016 * q; tip = d * r1 * q * lean + Y * (h * (1 - .22 * q) * (.93 + .12 * H(seed, k)))
        b.sweep([foot, knot, knot.lerp(tip, .5) + d * .008, tip], [r] * 4, [r] * 4, shade(col, .1 * (H(seed + 1, k) - .5)), 5); out.append((knot, tip, d, k))
    return out
def knot(b, col, r=.024):
    for k in range(3): b.lathe((0, .088 + .011 * k, 0), [(r, -.006), (r + .007, 0), (r, .006)], shade(col, -.04 * k), 12)
    for s in (-1, 1): b.sweep([V(s * .004, .1, -r - .004), V(s * .035, .118, -r - .016), V(s * .05, .098, -r - .012), V(s * .006, .096, -r - .006)], [.0045] * 4, [.0045] * 4, col, 5); b.sweep([V(s * .003, .096, -r - .005), V(s * .02, .07, -r - .014), V(s * .03, .04, -r - .01)], [.0045] * 3, [.0045] * 3, col, 5)
def oval(b, p, way, n, ln, w, col, vein=None):
    """A leaf: two halves folded up along its rib, broadest just under the middle."""
    way = way.normalized(); s = way.cross(n).normalized(); n = s.cross(way); m0, m1, t = p + way * ln * .4 - n * ln * .04, p + way * ln * .75 - n * ln * .06, p + way * ln - n * ln * .16
    for q in (-1, 1):
        e0, e1, e2 = p + way * ln * .16 + s * q * w * .36 + n * w * .12, p + way * ln * .42 + s * q * w * .5 + n * w * .16, p + way * ln * .78 + s * q * w * .32 + n * w * .08; c = shade(col, .06 * q)
        for tri in ((p, m0, e0), (e0, m0, e1), (m0, m1, e1), (e1, m1, e2), (m1, t, e2)): b.tri(*tri, c)
def between(k, t, tip): return k.lerp(tip, t)

def haresmint(b):
    g = hexc('#58b877'); lil = hexc('#c9a2ec')
    for kn, tip, d, k in stems(b, 7, .33, .03, .1, hexc('#7fae5c'), 1):
        for i, t in enumerate((.34, .54, .73, .9)):
            p = between(kn, t, tip); a = 1.57 * i + k
            for s in (0, math.pi): w = D(a + s); oval(b, p, w + Y * .35, Y - w * .3, .062 - .009 * i, .046 - .006 * i, shade(g, .22 * i / 3 - .08 + .06 * H(k, i)))
        for i in range(3): b.lump(tuple(tip + Y * (.004 + .014 * i)), (.013 - .0028 * i, .009, .013 - .0028 * i), shade(lil, -.06 * (i % 2)), k * 3 + i, 1, .2)
    knot(b, STRING)
def otterwort(b):
    g = hexc('#2f8f83'); bl = hexc('#4a8df0')
    for k in range(9):
        a = 2.4 * k; d = D(a); q = math.sqrt((k + .5) / 9); h = .2 + .1 * H(5, k); b.sweep([d * .02 * q, Y * .1 + d * .014, d * (.05 + .05 * q) + Y * (.1 + h * .62), d * (.1 + .1 * q) + Y * (.1 + h * .7)], [.007, .008, .015, .003], [.003] * 4, shade(g, .22 * (H(6, k) - .5)), 5)
    for kn, tip, d, k in stems(b, 5, .34, .02, .07, hexc('#4f9a78'), 3):
        for i in range(3):
            w = D(2.1 * i + k); p = between(kn, .97 - .17 * i, tip); q = p + w * .026 + Y * .004; b.sweep([p, q], [.003] * 2, [.003] * 2, g, 4)
            b.lathe(tuple(q - Y * .034), [(.0185, 0), (.0135, .008), (.0125, .02), (.006, .032), (0, .034)], shade(bl, .1 * (i % 2)), 7); b.lump(tuple(q - Y * .034), (.004, .006, .004), hexc('#fff0a8'), i, 0, 0)
    knot(b, STRING)
def heronsdill(b):
    g = hexc('#8cc152'); ye = hexc('#ffd23f')
    for kn, tip, d, k in stems(b, 6, .36, .025, .11, hexc('#8fb552'), 5):
        for i in range(5):
            t = .25 + .13 * i; p = between(kn, t, tip); w = D(2.4 * i + k * 1.3); e = p + w * .065 + Y * .035
            b.sweep([p, e], [.0025, .0015], [.0025, .0015], g, 4); s = w.cross(Y)
            for j in range(1, 5): f = p.lerp(e, j / 4.4); [b.blade(f, f + (s * q * .022 + w * .014 + Y * .008), .005, shade(g, .12 * (j % 2)), .1, 1) for q in (-1, 1)]
        for j in range(8):
            w = D(math.tau * j / 7) * (.036 if j < 7 else 0); q = tip + w + Y * (.02 + (.006 if j == 7 else 0)); b.sweep([tip - Y * .008, q], [.0022] * 2, [.0022] * 2, g, 4); b.lump(tuple(q), (.0125, .008, .0125), shade(ye, -.1 * (j % 2)), j, 1, .25)
    knot(b, STRING)
def sealssage(b):
    g = hexc('#9fb8a6'); vi = hexc('#7a5fd0')
    for kn, tip, d, k in stems(b, 6, .3, .03, .1, hexc('#8a9a86'), 7):
        for i, t in enumerate((.22, .44, .64)):
            p = between(kn, t, tip); a = 1.4 * i + k * .9
            for s in (0, math.pi): w = D(a + s); oval(b, p, w + Y * .55, Y - w * .5, .088 - .014 * i, .034, shade(g, .14 * i / 2 - .06 + .08 * H(k + 9, i)))
        if k % 2 == 0:
            top = tip + Y * .05; b.sweep([tip, top], [.004, .002], [.004, .002], g, 4)
            for i in range(5): b.lump(tuple(tip + Y * .013 * i), (.0135 - .002 * i, .008, .0135 - .002 * i), shade(vi, .12 * (i % 2)), k + i, 1, .22)
    knot(b, STRING)
def goatsthyme(b):
    g = hexc('#5f8f4a'); pk = hexc('#f07fae')
    for kn, tip, d, k in stems(b, 11, .24, .035, .135, hexc('#a4553f'), 11, r=.004):
        for i in range(8):
            t = .2 + .095 * i; p = between(kn, t, tip); w = D(2.4 * i + k); b.lump(tuple(p + w * .011), (.0105, .006, .0105), shade(g, .2 * (H(k, i) - .4)), k * 8 + i, 0, .1)
        for i in range(4): w = D(1.57 * i + k) * .009; b.lump(tuple(tip + (w if i < 3 else Y * .009)), (.0105, .0085, .0105), shade(pk, .16 * (i % 2)), k + i, 0, .15)
    knot(b, STRING)
def bearsgarlic(b):
    g = hexc('#3f8f45'); wh = hexc('#fdfaf0')
    for k in range(6):
        a = math.tau * k / 6 + .3; d = D(a); h = .24 + .05 * H(15, k); s = d.cross(Y); path = [d * .012 + Y * .02, d * .016 + Y * .1, d * .05 + Y * (.1 + h * .5), d * .115 + Y * (.08 + h * .8)]
        b.sweep(path, [.006, .009, .034, .003], [.0045, .005, .0045, .002], shade(g, .18 * (H(16, k) - .4)), 6); b.sweep([path[1], path[2] - d * .004, path[3]], [.0035, .0035, .001], [.0055, .006, .002], shade(g, .3), 4)
    for kn, tip, d, k in stems(b, 3, .345, .015, .06, hexc('#7fb060'), 17):
        for j in range(11):
            u = 1 - 2 * (j + .5) / 11; a = 2.4 * j; r = math.sqrt(max(0, 1 - u * u)); b.lump(tuple(tip + (D(a) * r + Y * u) * .021), (.0105, .0105, .0105), shade(wh, -.06 * (j % 3 == 0)), j, 0, .1)
    for k in range(5): d = D(math.tau * k / 5) * .02; b.lathe(tuple(d + Y * .0), [(0, -.012), (.011, -.008), (.014, .006), (.007, .026), (.005, .05)], shade(wh, -.05 * (k % 2)), 8)
    knot(b, STRING)
HERBS = (haresmint, otterwort, heronsdill, sealssage, goatsthyme, bearsgarlic)
LOOK = (('#58b877', '#c9a2ec'), ('#2f8f83', '#4a8df0'), ('#8cc152', '#ffd23f'), ('#9fb8a6', '#7a5fd0'), ('#5f8f4a', '#f07fae'), ('#3f8f45', '#fdfaf0'))

# ------------------------------------------------------------------ the dishes
ORANGE, CABB, BEAN, GOLDC, APPLE = hexc('#f08c2e'), hexc('#8d4a86'), hexc('#e9b8b8'), hexc('#f2b640'), hexc('#d8402f')
def sprig(b, p, look, s=1.0, yaw=0.0):
    """The herb on top of a dish: two leaves and a third, three buds of its flower."""
    leaf_, bud = map(hexc, look); p = Vector(p)
    for i, a in enumerate((-.9, .9, 0)): w = D(a + yaw); oval(b, p, w + Y * .45, Y - w * .4, (.052 if i < 2 else .06) * s, .032 * s, shade(leaf_, .08 * i))
    for i in range(3): b.lump(tuple(p + (D(2.1 * i + yaw) * .009 + Y * (.014 + .005 * i)) * s), (.0105 * s,) * 3, shade(bud, -.05 * i), i, 1, .15)
def bowl(b, r, col, band, fill, full=.46):
    b.lathe((0, 0, 0), [(0, 0), (r * .46, 0), (r * .5, r * .07), (r * .44, r * .1), (r * .8, r * .28), (r * .98, r * .56), (r * 1.02, r * .66), (r * .96, r * .69), (r * .9, r * .6), (r * .7, r * .3)], col, 22)
    b.lathe((0, 0, 0), [(r * .935, r * .44), (r * .96, r * .46), (r * 1.005, r * .55), (r * .985, r * .56)], band, 22)
    b.lathe((0, 0, 0), [(r * .9, r * full), (r * .6, r * (full + .025)), (0, r * (full + .035))], fill, 18)
def plate2(b, r, rim):
    b.lathe((0, 0, 0), [(r * .55, 0), (r * .62, .004), (r * .98, .022), (r, .027), (r * .95, .027), (r * .7, .014), (0, .011)], WHITE, 26); b.lathe((0, 0, 0), [(r * .95, .0285), (r * .84, .0225)], rim, 26)
def wedge(b, p, yaw, s, col, rind):
    """A slice of pumpkin or apple lying on its back."""
    n = 7; at_(b, *p, yaw)
    for q in (-1, 1): g = [[V(s * math.cos(math.pi * i / (n - 1)), s * .62 * math.sin(math.pi * i / (n - 1)) * k, q * s * .2 * k) for k in (0, 1)] for i in range(n)]; grid(b, g, col, both=True)
    grid(b, [[V(s * math.cos(math.pi * i / (n - 1)), s * .62 * math.sin(math.pi * i / (n - 1)), q * s * .2) for q in (-1, 1)] for i in range(n)], rind, both=True); b.pop()
def berries(b, at, n, r, br, cols, seed, y=0.0):
    for k in range(n): a = 2.4 * k + seed; q = math.sqrt(k / n) * r; b.lump(tuple(Vector(at) + D(a) * q + Y * (y + br * (1.1 - .5 * q / max(r, .001)))), (br,) * 3, shade(cols[k % len(cols)], .12 * (H(seed, k) - .5)), seed + k, 1, .08)
def mushroom_bit(b, p, s, seed): b.lathe(p, [(.006 * s, 0), (.006 * s, .01 * s), (.018 * s, .014 * s), (.014 * s, .022 * s), (0, .024 * s)], hexc('#e8a83c'), 8)
def fish_on(b, p, yaw, ln, cooked=True, **kw):
    b.stack.append(b.xf @ Matrix.Translation(p) @ Matrix.Rotation(yaw, 4, 'Y') @ Matrix.Rotation(math.radians(82), 4, 'Z') @ Matrix.Scale(ln, 4)); fish(b, back=kw.get('back', '#b5702e'), side=kw.get('side', '#d99a45'), belly='#f0cf8e', fins='#a8602a', mark='#6b3a1e'); b.pop()
def soup(b, look):
    bowl(b, .17, WD, hexc('#4f9a90'), hexc('#e89a3c'), .5)
    for k in range(6): d = D(math.tau * k / 6 + .3) * (.085 + .02 * (k % 2)); b.round_box(tuple(d + Y * .092), (.034, .026, .034), .008, ORANGE, 1)
    for k in range(5): p = D(1.26 * k + .8) * .045 + Y * .094; oval(b, p, D(k * 2.0) + Y * .3, Y, .05, .04, shade(CABB, .12 * (k % 2)))
    for k in range(7): b.lump(tuple(D(2.4 * k + 1) * (.05 + .012 * k) + Y * .092), (.013, .009, .009), BEAN, k, 1, 0)
    for k in range(3): mushroom_bit(b, tuple(D(2.1 * k + 2.4) * .118 + Y * .084), 1.5, k)
    sprig(b, (0, .1, 0), look, 1.1)
def compote(b, look):
    b.lathe((0, 0, 0), [(0, 0), (.075, 0), (.08, .008), (.04, .02), (.026, .04), (.032, .052), (.09, .07), (.135, .105), (.145, .125), (.135, .128), (.12, .11), (.06, .085)], hexc('#5678a8'), 24); b.lathe((0, 0, 0), [(.1385, .108), (.1475, .124), (.1425, .13)], GOLD, 24)
    b.lathe((0, 0, 0), [(.128, .115), (.06, .125), (0, .128)], hexc('#8a2648'), 18); berries(b, (0, .118, 0), 22, .1, .019, [hexc('#3a2350'), hexc('#c42f3a'), hexc('#54306e')], 3)
    for k in range(4): wedge(b, tuple(D(1.57 * k + .5) * .085 + Y * .128), 1.57 * k, .034, hexc('#fbe6b0'), APPLE)
    sprig(b, (0, .16, 0), look, 1.0)
def grilled(b, look):
    plate2(b, .2, hexc('#4f9a90')); fish_on(b, (.012, .045, 0), 1.2, .34)
    for k in range(3): p = D(2.1 + .5 * k) * .125 + Y * .022; b.lathe(tuple(p), [(0, 0), (.026, 0), (.027, .006), (0, .007)], hexc('#f6d860'), 14); b.lathe(tuple(p + Y * .0005), [(.027, .0), (.0285, .003), (.027, .0065)], hexc('#e8b52e'), 14)
    berries(b, (.1, .018, -.1), 4, .02, .011, [hexc('#f0e2c0')], 9); sprig(b, (-.02, .072, .012), look, 1.2, 2.2)
def roast(b, look):
    b.lathe((0, 0, 0), [(0, 0), (.14, 0), (.155, .02), (.165, .06), (.175, .068), (.168, .076), (.152, .07), (.145, .03), (0, .026)], hexc('#b5654a'), 24, sz=.74)
    for s in (-1, 1): b.sweep([V(s * .16, .06, -.03), V(s * .2, .066, -.018), V(s * .2, .066, .018), V(s * .16, .06, .03)], [.009] * 4, [.009] * 4, hexc('#a2553f'), 6)
    b.lathe((0, 0, 0), [(.147, .046), (0, .052)], hexc('#d98a2e'), 18, sz=.74)
    for k in range(5): wedge(b, (-.1 + .05 * k, .05, .035 * (-1) ** k), .5 * (k % 3) - .4, .05, ORANGE, shade(ORANGE, -.25))
    for k in range(4): b.lump((-.075 + .05 * k, .066, -.035 * (-1) ** k), (.022, .02, .022), shade(APPLE, .1 * (k % 2)), k, 1, .06)
    for k in range(6): b.lump(tuple(V(.12 * math.cos(2.4 * k) * .8, .075, .07 * math.sin(2.4 * k))), (.016, .005, .013), GOLDC, k, 1, .1)
    sprig(b, (.01, .086, 0), look, 1.1, .6)
def stew(b, look):
    b.lathe((0, 0, 0), [(0, .012), (.1, .012), (.145, .04), (.16, .085), (.148, .125), (.156, .135), (.146, .14), (.134, .128), (.14, .09)], IRON, 22)
    for k in range(3): d = D(math.tau * k / 3 + .5); b.sweep([d * .1 + Y * .03, d * .112], [.012, .009], [.012, .009], IRON, 6)
    for s in (-1, 1): b.sweep([V(s * .152, .115, -.03), V(s * .19, .122, -.02), V(s * .19, .122, .02), V(s * .152, .115, .03)], [.008] * 4, [.008] * 4, IRON, 6)
    b.lathe((0, 0, 0), [(.137, .112), (.07, .118), (0, .12)], hexc('#c9702e'), 18)
    b.stack.append(b.xf @ Matrix.Translation((.045, .08, .03)) @ Matrix.Rotation(math.radians(64), 4, 'X') @ Matrix.Rotation(.5, 4, 'Z') @ Matrix.Scale(.24, 4)); fish(b, back='#6b8a96', side='#a9c0c4', belly='#e8efe6', fins='#d9823a', mark='#3f5a66'); b.pop()
    for k in range(5): d = D(1.1 * k + 2.3) * (.075 + .012 * (k % 2)); b.round_box(tuple(d + Y * .122), (.034, .026, .034), .008, ORANGE, 1)
    for k in range(6): b.lump(tuple(D(2.4 * k + 1) * (.03 + .014 * k) + Y * .121), (.013, .008, .009), BEAN, k, 1, 0)
    for k in range(2): p = D(3.5 + 1.0 * k) * .1 + Y * .124; [b.lump(tuple(p + V(0, .006 * q, .004 * q)), (.024, .009, .019), hexc('#f2dcc0'), k, 1, .05) for q in (-1, 1)]
    sprig(b, (-.05, .128, -.02), look, 1.15, 3.6)
def glazed(b, look):
    plate2(b, .2, hexc('#b5503c')); b.lathe((0, .0125, 0), [(.15, 0), (.13, .006), (0, .007)], hexc('#9c2440'), 18, sz=.72); fish_on(b, (0, .052, .005), 1.75, .33, back='#a34a32', side='#cf6a3e')
    berries(b, (.075, .02, -.075), 8, .045, .014, [hexc('#c42f3a'), hexc('#3a2350')], 4); berries(b, (-.1, .02, .06), 6, .035, .014, [hexc('#3a2350'), hexc('#c42f3a')], 6)
    for k in range(5): b.lump(tuple(V(-.08 + .04 * k, .083, .012 * math.sin(k * 2))), (.018, .005, .014), hexc('#c42f4a'), k, 1, .12)
    sprig(b, (0, .083, 0), look, 1.2, 1.2)
def feast(b, look):
    b.round_box((0, .016, 0), (.5, .026, .32), .012, WL, 2); [b.sweep([V(s * .25, .018, -.05), V(s * .285, .022, -.03), V(s * .285, .022, .03), V(s * .25, .018, .05)], [.009] * 4, [.009] * 4, WD, 6) for s in (-1, 1)]
    # a pumpkin with its lid off, the stew in it
    m = 20; pr = [(.05, 0), (.095, .02), (.112, .065), (.1, .105), (.082, .122), (.07, .116)]; g = [[V(0, .028, 0) + V(-.12, 0, .02) + D(math.tau * j / m) * r * (.9 if j % 2 else 1.03) + Y * h for j in range(m)] for r, h in pr]
    grid(b, [[g[i][j % m] for j in range(m + 1)] for i in range(len(pr))], ORANGE); b.lathe((-.12, .136, .02), [(.076, 0), (.04, .006), (0, .008)], hexc('#d9782e'), 16); berries(b, (-.12, .138, .02), 7, .05, .012, [BEAN, hexc('#e8a83c'), CABB], 2)
    fish_on(b, (.075, .062, -.035), 1.9, .34); [b.lump(tuple(V(.1 + .1 * math.cos(k * 1.3), .034, .085 + .03 * math.sin(k * 1.3))), (.0,) * 3, WHITE, k, 0, 0) for k in range(0)]
    for k in range(2): b.lump((.05 + .062 * k, .058, .095), (.031, .029, .031), shade(APPLE, .1 * k), k, 1, .05); b.sweep([V(.05 + .062 * k, .08, .095), V(.056 + .062 * k, .1, .092)], [.004, .003], [.004, .003], WK, 4)
    berries(b, (.19, .028, .09), 9, .042, .013, [hexc('#c42f3a'), hexc('#3a2350')], 5); berries(b, (-.02, .028, -.12), 6, .03, .013, [hexc('#3a2350')], 8)
    sprig(b, (.075, .094, -.035), look, 1.3, 2.0); sprig(b, (-.205, .03, -.09), look, 1.1, 2.6)
DISHES = (soup, compote, grilled, roast, stew, glazed, feast)

# ------------------------------------------------------------------ the pan
def pan(b):
    """Its grip in the right hand at the origin, the handle running out along -z to a deep little pan."""
    b.sweep([V(0, 0, .09), V(0, .004, .0), V(0, .002, -.1)], [.011, .014, .011], [.011, .014, .011], WD, 8); b.lathe((0, 0, .095), [(0, .012), (.012, .006), (.012, -.006), (0, -.012)], IRON, 8)
    b.sweep([V(0, .002, -.09), V(0, .004, -.3), V(0, -.004, -.42)], [.0095, .008, .011], [.006, .005, .007], IRON, 7)
    c = (0, -.075, -.57); b.lathe(c, [(0, 0), (.115, 0), (.135, .012), (.155, .07), (.166, .082), (.158, .087), (.146, .078), (.128, .02)], IRON, 24); b.lathe(c, [(.145, .055), (.07, .062), (0, .064)], hexc('#d9782e'), 18)
    at_(b, *c); [b.round_box(tuple(D(1.05 * k) * (.08 + .015 * (k % 2)) + Y * .066), (.034, .026, .034), .008, (ORANGE, hexc('#f0cf8e'), CABB)[k % 3], 1) for k in range(6)]; berries(b, (0, .058, 0), 7, .05, .012, [BEAN, APPLE], 3); sprig(b, (0, .072, 0), LOOK[0], 1.1); b.pop()

if bpy.app.background:
    ARG = sys.argv[sys.argv.index('--') + 1:]; OUT, VIEW, SPP, W_, H_ = ARG[0], ARG[1], int(ARG[2]), int(ARG[3]), int(ARG[4])
    sc = sketch_scene('CookingLook', (30, 30, 16), (0.93, 0.86, 0.72), 'Cloth'); K = 10.0
    todo = {'herbs': [(f, (f,)) for f in HERBS], 'dishes': [(f, (f,)) for f in DISHES], 'pan': [(pan, (pan,))]}[VIEW]; n = len(todo); cols = n if VIEW != 'dishes' else 4
    for i, (fn, _) in enumerate(todo):
        b = FB(); b.stack.append(b.xf @ Matrix.Scale(K, 4) @ Matrix.Translation((((i % cols) - (min(cols, n) - 1) / 2) * -(.32 if VIEW == 'herbs' else .52), .012 if VIEW != 'pan' else .12, (i // cols) * -.5)))
        fn(b, LOOK[i % 6]) if VIEW == 'dishes' else fn(b); b.build(fn.__name__, 0); print(fn.__name__, sum(len(f) - 2 for f in b.f), 'triangles')
    cam = bpy.data.cameras.new('Cam'); co = bpy.data.objects.new('Cam', cam); sc.collection.objects.link(co); sc.camera = co
    at, frm, ln = {'herbs': ((0, 0, 1.7), (0, 17, 5.5), 36), 'dishes': ((0, 2.2, .3), (0, 15, 12), 36), 'pan': ((0, 3, 0.6), (-7, 9, 6), 36)}[VIEW]
    co.location = frm; co.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler(); cam.lens = ln
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = W_, H_, 100; sc.render.filepath = OUT; bpy.ops.render.render(write_still=True, scene=sc.name)
