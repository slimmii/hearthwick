# The windmill you can walk into (game metres, y up, front -Z, the door at the front). Ports to
# Scripts/World/WorldDecor.Windmill.cs: a hollow tapered tower on a stone foot with a doorway, a plank floor, a millstone
# tun in the middle whose shaft turns with the sails, sacks of flour, a lantern, and a ladder along the back wall up
# through a hatch to the loft: the grain bin, the great wheel on the shaft, more sacks. The tower is in three pieces:
# up to Cut (the ground floor), Cut..Cut2 (the loft) and above (the cap). The game hides what is above the player's floor
# while they are inside.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/windmill.py').read()). It builds its own scene ("Windmill").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Plaster = hexc('#f4ead6'); Straw = hexc('#e8c66a'); Sack = hexc('#e9dcc0'); Flour = hexc('#fbf6ea')
Floor = 0.5          # the floor inside, on top of the stone foot
Cut = 3.2            # the tower is split here: everything above is hidden while the player is on the ground floor
Loft = Cut + 0.12    # the loft's floor
Cut2 = 5.4           # and here: everything above is hidden while the player is in the loft
# the ladder stands along the back wall, leaning toward -x; one climbs it from its +x side, facing -x
LadZ = 2.3; LadFootX = 0.2; LadTopX = -0.17; LadTop = Loft + 0.95
Hatch = (-0.2, 0.75, 1.9)      # the hatch in the loft's floor: x0, x1, z0 (it runs on to the wall)
WallT = 0.3
DoorW = 1.6; DoorH = 2.35
Y0, Y1, R0, R1 = 0.5, 9.0, 3.4, 2.5
FootR = R0 + 0.35   # the stone foot at the ground
AxleY = Y1 + 0.7

def outer(y): return R0 + (R1 - R0) * (y - Y0) / (Y1 - Y0)
def ydir(a): return V(-math.sin(a), 0, -math.cos(a))    # the game's yaw: 0 faces -z (the door), a quarter turn faces -x

def shell(b, a0, a1, ya, yb, col, t=WallT, rad=outer, caps=True, top=False):
    """A slice of the tapered wall between yaws a0..a1 and heights ya..yb; caps close the cut ends (door reveals)."""
    n = max(1, math.ceil((a1 - a0) / 0.22))
    P0 = lambda a, y, d: ydir(a) * (rad(y) - d) + V(0, y, 0)
    for i in range(n):
        p = a0 + (a1 - a0) * i / n; q = a0 + (a1 - a0) * (i + 1) / n
        b.quad(P0(p, ya, 0), P0(q, ya, 0), P0(q, yb, 0), P0(p, yb, 0), col)
        b.quad(P0(p, ya, t), P0(q, ya, t), P0(q, yb, t), P0(p, yb, t), dark(col, 0.06))
        if top: b.quad(P0(p, yb, t), P0(q, yb, t), P0(q, yb, 0), P0(p, yb, 0), col)
    if caps:
        for a in (a0, a1): b.quad(P0(a, ya, 0), P0(a, ya, t), P0(a, yb, t), P0(a, yb, 0), dark(col, 0.03))

def door_half():
    return math.asin(DoorW / 2 / outer(Floor))

def tower_lower(b):
    """The stone foot, the walls up to Cut with the doorway, the floor, the step, the low windows."""
    h = door_half()
    foot = lambda y: FootR - 0.1 * (y + 0.6) / 1.1
    shell(b, 0, math.tau, -0.6, Floor, P.Stone, t=0.55, rad=foot, caps=False, top=True)
    b.cyl((0, Floor - 0.12, 0), (0, Floor, 0), R0 - 0.15, R0 - 0.15, P.WoodLight, 24)             # plank floor
    for i in range(-6, 7):                                                          # plank seams
        b.box((i * 0.5, Floor + 0.002, 0), (0.025, 0.004, 2 * math.sqrt(max(0.1, (R0 - 0.2) ** 2 - (i * 0.5) ** 2))), dark(P.WoodLight, 0.2))
    b.box((0, Floor - 0.25, -(R0 + 0.55)), (DoorW + 0.4, 0.5, 0.7), P.StoneDark)                    # the doorstep, a quarter below the floor
    shell(b, h, math.tau - h, Floor, Floor + DoorH, Plaster)                        # beside the doorway
    shell(b, -h, h, Floor + DoorH, Cut, Plaster, caps=False)                        # over the doorway
    shell(b, h, math.tau - h, Floor + DoorH, Cut, Plaster, caps=False)
    # the door frame: posts in the reveals and a lintel
    r = outer(Floor)
    for s in (-1, 1):
        b.box((s * (DoorW / 2 + 0.06), Floor + DoorH / 2, -r + 0.12), (0.14, DoorH, WallT + 0.1), P.WoodDark)
    b.box((0, Floor + DoorH + 0.08, -outer(Floor + DoorH) + 0.12), (DoorW + 0.4, 0.18, WallT + 0.12), P.WoodDark)
    # windows low down, glass through the wall
    for a in (1.9, -2.2):
        window(b, a, 1.95)
    # a lantern by the door outside
    lx = DoorW / 2 + 0.45; lz = -(R0 + 0.3); wz = -math.sqrt(outer(2.45) ** 2 - lx * lx) + 0.05
    b.box((lx, 2.45, (wz + lz) / 2), (0.06, 0.06, wz - lz), P.Iron); b.box((lx, 2.1, lz), (0.16, 0.24, 0.16), P.Glass)

def window(b, a, wy):
    r = outer(wy)
    with b.push(offset=tuple(ydir(a) * (r - WallT / 2) + V(0, wy, 0)), yaw=math.degrees(a)):
        b.box((0, 0, 0), (0.7, 0.9, WallT + 0.14), P.WoodDark)
        b.box((0, 0, 0), (0.5, 0.68, WallT + 0.18), P.Glass)
        b.box((0, 0, -WallT / 2 - 0.1), (0.06, 0.7, 0.04), P.WoodDark)

def disc_with_hatch(b, y, r, col, step=0.15):
    """A round floor at height y with the hatch cut out: strips across z, each split where the hatch is."""
    x0, x1, z0 = Hatch
    z = -r
    while z < r - 1e-4:
        za, zb = z, min(r, z + step)
        if za < z0 < zb: zb = z0
        wa, wb = math.sqrt(max(0, r * r - za * za)), math.sqrt(max(0, r * r - zb * zb))
        if za >= z0 - 1e-4:
            b.quad(V(-wa, y, za), V(x0, y, za), V(x0, y, zb), V(-wb, y, zb), col)
            if wa > x1 or wb > x1: b.quad(V(x1, y, za), V(max(wa, x1), y, za), V(max(wb, x1), y, zb), V(x1, y, zb), col)
        else:
            b.quad(V(-wa, y, za), V(wa, y, za), V(wb, y, zb), V(-wb, y, zb), col)
        z = zb

def tower_mid(b):
    """Cut..Cut2: the walls, the loft's floor with its hatch, the windows there."""
    shell(b, 0, math.tau, Cut, Cut2, Plaster, caps=False)
    r = outer(Cut) - WallT + 0.03
    disc_with_hatch(b, Loft, r, P.Wood)
    x0, x1, z0 = Hatch; rim = dark(P.Wood, 0.2)
    zw = math.sqrt(r * r - x1 * x1)
    b.quad(V(x0, Cut - 0.05, z0), V(x1, Cut - 0.05, z0), V(x1, Loft, z0), V(x0, Loft, z0), rim)
    b.quad(V(x0, Cut - 0.05, z0), V(x0, Cut - 0.05, math.sqrt(r * r - x0 * x0)), V(x0, Loft, math.sqrt(r * r - x0 * x0)), V(x0, Loft, z0), rim)
    b.quad(V(x1, Cut - 0.05, z0), V(x1, Cut - 0.05, zw), V(x1, Loft, zw), V(x1, Loft, z0), rim)
    for a in (4.4, 0), (4.6, 2.6):
        window(b, a[1], a[0])

def tower_top(b):
    """Above Cut2: the walls, a window, the cap and the axle housing."""
    shell(b, 0, math.tau, Cut2, Y1, Plaster, caps=False)
    window(b, 0.7, 6.6)
    b.cyl((0, Y1 - 0.2, 0), (0, Y1 + 2.6, 0), R1 + 0.5, 0.38, dark(Straw, 0.05), 16)
    b.sphere((0, Y1 + 2.7, 0), 0.4, dark(Straw, 0.15), 6, 10)
    b.cyl((0, Y1 - 0.3, 0), (0, Y1 - 0.05, 0), R1 + 0.15, R1 + 0.15, P.WoodDark, 16)
    b.cyl((0, AxleY, -(R1 - 0.35)), (0, AxleY, -(R1 + 0.8)), 0.34, 0.3, P.WoodDark, 10)

def loft(b):
    """The loft: the grain bin with its chute down to the hopper, sacks, a crate, a lantern."""
    f = Loft
    b.box((-0.72, f + 0.35, -0.15), (0.7, 0.7, 0.9), P.Wood)                         # the grain bin
    b.box((-0.72, f + 0.71, -0.15), (0.6, 0.02, 0.8), Straw)
    b.beam((-0.4, f + 0.25, -0.15), (-0.12, f + 0.02, -0.15), 0.16, 0.12, P.WoodDark) # its chute into the floor
    for x, z, yaw in ((-1.6, 1.35, 0.4), (-2.0, 0.5, 1.3), (1.7, -1.3, 2.2)):
        sack(b, x, z, yaw, f)
    b.box((1.9, f + 0.3, 0.1), (0.6, 0.6, 0.6), P.WoodLight)                         # a crate
    for s in (-1, 1): b.box((1.9, f + 0.3, 0.1 + s * 0.2), (0.62, 0.62, 0.05), P.Wood)
    p = ydir(-0.9) * (outer(f + 1.8) - WallT - 0.2)
    b.box((p.x, f + 1.75, p.z), (0.16, 0.24, 0.16), P.Glass)
    b.box((p.x, f + 1.9, p.z), (0.2, 0.04, 0.2), P.Iron)

def shaft_mid(b):
    """The shaft through the loft with the great wheel overhead; it turns with the rest."""
    b.cyl((0, Cut + 0.3, 0), (0, Cut2, 0), 0.11, 0.11, P.WoodDark, 8)
    b.cyl((0, Cut2 - 0.3, 0), (0, Cut2 - 0.16, 0), 0.38, 0.38, P.Wood, 12)
    for k in range(8):
        a = math.tau * k / 8
        b.box((math.sin(a) * 0.4, Cut2 - 0.12, math.cos(a) * 0.4), (0.08, 0.14, 0.08), P.WoodDark)

def interior(b):
    """The ground floor: the millstone tun in the middle, the hopper, sacks along the wall, the ladder up to the hatch, a
    lantern, a bench."""
    f = Floor
    # the tun: an octagonal wooden case with the bed stone inside it
    b.cyl((0, f, 0), (0, f + 0.55, 0), 0.95, 0.95, P.Wood, 8)
    b.cyl((0, f + 0.55, 0), (0, f + 0.62, 0), 1.0, 1.0, P.WoodDark, 8)
    b.cyl((0, f + 0.62, 0), (0, f + 0.66, 0), 0.82, 0.82, Flour, 16)
    # the hopper on its horse
    for sx in (-0.6, 0.6):
        for sz in (-0.45, 0.45):
            b.beam((sx, f + 0.62, sz), (sx * 0.7, f + 1.55, sz * 0.7), 0.07, 0.07, P.WoodDark)
    b.frustum4(V(0, f + 1.45, 0), 0.12, 0.12, V(0, f + 1.95, 0), 0.42, 0.42, P.Wood)
    b.cyl((0, f + 1.93, 0), (0, f + 1.95, 0), 0.38, 0.38, Straw, 8)
    # the flour spout and a sack under it
    b.beam((0.85, f + 0.4, 0), (1.15, f + 0.25, 0), 0.12, 0.08, P.WoodDark)
    sack(b, 1.35, -0.1, 0.0)
    # sacks along the wall, left of the ladder
    for a, k in ((2.05, 0), (2.35, 1), (2.65, 2)):
        p = ydir(a) * 2.55
        sack(b, p.x, p.z, a + k * 0.4)
    # the ladder along the back wall, up through the hatch (its rails stand on above the loft's floor)
    for s in (-0.25, 0.25):
        b.beam((LadFootX, f, LadZ + s), (LadTopX, LadTop, LadZ + s), 0.05, 0.07, P.Wood)
        b.sphere((LadTopX, LadTop + 0.01, LadZ + s), 0.05, dark(P.Wood, 0.12), 4, 6)
    k = 1
    while f + k * 0.3 < LadTop - 0.1:
        t = k * 0.3 / (LadTop - f); x = LadFootX + (LadTopX - LadFootX) * t
        b.beam((x, f + k * 0.3, LadZ - 0.25), (x, f + k * 0.3, LadZ + 0.25), 0.045, 0.045, P.WoodLight)
        k += 1
    # a bench and a barrel by the left wall
    p = ydir(1.35) * 2.55
    with b.push(offset=(p.x, f, p.z), yaw=math.degrees(1.35) + 90):
        b.box((0, 0.42, 0), (1.2, 0.07, 0.36), P.Wood)
        for s in (-0.5, 0.5): b.box((s, 0.2, 0), (0.08, 0.4, 0.3), P.WoodDark)
    p = ydir(0.75) * 2.6
    b.cyl((p.x, f, p.z), (p.x, f + 0.85, p.z), 0.32, 0.32, P.Wood, 10)
    # a lantern on a bracket inside, right of the door
    p = ydir(-0.75) * (outer(2.3) - WallT - 0.2)
    b.box((p.x, f + 1.95, p.z), (0.16, 0.24, 0.16), P.Glass)
    b.box((p.x, f + 2.1, p.z), (0.2, 0.04, 0.2), P.Iron)

def sack(b, x, z, yaw, y=None):
    with b.push(offset=(x, Floor if y is None else y, z), yaw=math.degrees(yaw)):
        b.round_box((0, 0.3, 0), (0.5, 0.6, 0.4), 0.15, Sack)
        b.cyl((0, 0.58, 0), (0, 0.7, 0), 0.09, 0.05, dark(Sack, 0.1), 8)

def shaft(b):
    """The upright shaft with the runner stone and a crown wheel; it turns with the sails."""
    f = Floor
    b.cyl((0, f + 0.66, 0), (0, f + 0.82, 0), 0.78, 0.78, P.Stone, 16)               # runner stone
    b.cyl((0, f + 0.82, 0), (0, Cut + 0.3, 0), 0.11, 0.11, P.WoodDark, 8)
    b.cyl((0, Cut - 0.35, 0), (0, Cut - 0.2, 0), 0.6, 0.6, P.Wood, 12)               # crown wheel
    for k in range(12):
        a = math.tau * k / 12
        b.box((math.sin(a) * 0.62, Cut - 0.42, math.cos(a) * 0.62), (0.08, 0.1, 0.08), P.WoodDark)

def figure(b, at):
    b.capsule((at[0], at[1] + 0.3, at[2]), (at[0], at[1] + 0.95, at[2]), 0.24, hexc('#7fb6e0'), 10)
    b.sphere((at[0], at[1] + 1.2, at[2]), 0.25, hexc('#f2c9a0'), 8, 12)

def build():
    sc = sketch_scene('Windmill', (26, 12, 12))
    lower = (('lower', tower_lower), ('interior', interior), ('shaft', shaft))
    mid = (('mid', tower_mid), ('loft', loft), ('shaft_mid', shaft_mid))
    # whole; as the player sees it from the ground floor; and from the loft (a figure on the ladder and one upstairs)
    for tag, x, parts in (('wm', -14, lower + mid + (('top', tower_top),)), ('wm_in', 0, lower), ('wm_loft', 14, lower + mid)):
        for name, fn in parts:
            b = FB(); fn(b); b.build(tag + '_' + name, x, 0, sc)
    b = FB(); figure(b, (0.4, 1.6, LadZ)); b.build('wm_in_climber', 0, 0, sc)
    b = FB(); figure(b, (0.25, Loft, Hatch[2] - 0.45)); b.build('wm_loft_figure', 14, 0, sc)

build()
