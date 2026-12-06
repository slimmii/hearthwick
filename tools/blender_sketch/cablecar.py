# The cable car of CableCar/CableCarMeshes.cs (game metres, y up, front -Z): a wooden cabin hanging from a carriage
# that runs on a track rope, the timber towers the ropes cross, and the station at each end (a timbered hall over a
# middle platform between the two cabins' bays, the bullwheel overhead at its back, the ropes leaving by its open
# mouth at -Z). The valley station stands on a stone plinth, the summit station on stilts over the drop. The sketch
# lays out both stations with a short stretch of rope, a tower and a cabin in each, and a figure for scale.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/cablecar.py').read()). It builds its own scene ("CableCar").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

# ---- the numbers (CableCarMeshes / CableLine)
Gauge = 6.0          # the two track ropes stand this far apart (a cabin on each)
Hang = 4.6           # the rope runs this high over a cabin's floor (and over a station's platform)
CabW, CabL, CabH = 2.2, 2.8, 2.3   # the cabin: wide (x), long (z), floor to eaves
Paint = hexc('#3b8f8a'); PaintDark = dark(Paint, 0.25)
RoofCol = hexc('#d9553f'); Shingle = dark(RoofCol, 0.12)
StHalfW, StHalfL, StEaves, StRidge = 5.2, 6.0, 6.2, 8.4
WheelZ = 3.0         # the bullwheel's middle (station local z), its radius is Gauge / 2

def cabin(b, door):
    """A cabin about its floor's middle, its door on the side door (-1: -x, 1: +x)."""
    hw, hl = CabW / 2, CabL / 2
    wood, dk = P.Wood, P.WoodDark
    b.box((0, -0.08, 0), (CabW + 0.1, 0.16, CabL + 0.1), dk)                      # the floor
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (hw - 0.06), CabH / 2, sz * (hl - 0.06)), (0.12, CabH, 0.12), dk)   # corner posts
    # the lower walls, painted boards to the waist (the door side open in the middle), a rail round the top of them
    sill = 1.0
    for sz in (-1, 1):
        b.box((0, sill / 2, sz * (hl - 0.05)), (CabW - 0.1, sill, 0.08), Paint)
        b.box((0, sill + 0.03, sz * (hl - 0.05)), (CabW - 0.05, 0.08, 0.14), dk)
    for sx in (-1, 1):
        if sx == door:
            for sz in (-1, 1):
                b.box((sx * (hw - 0.05), sill / 2, sz * (hl * 0.62 + 0.03)), (0.08, sill, hl * 0.72), Paint)
                b.box((sx * (hw - 0.05), sill + 0.03, sz * (hl * 0.62 + 0.03)), (0.14, 0.08, hl * 0.76), dk)
            b.box((sx * (hw - 0.05), CabH - 0.35, 0), (0.1, 0.1, hl * 0.62), dk)    # the lintel over the door
        else:
            b.box((sx * (hw - 0.05), sill / 2, 0), (0.08, sill, CabL - 0.1), Paint)
            b.box((sx * (hw - 0.05), sill + 0.03, 0), (0.14, 0.08, CabL - 0.05), dk)
            b.box((sx * (hw - 0.05), (sill + CabH) / 2, 0), (0.07, CabH - sill, 0.07), dk)   # a mullion
    for sz in (-1, 1):
        b.box((0, (sill + CabH) / 2, sz * (hl - 0.05)), (0.07, CabH - sill, 0.07), dk)
    # a stripe of light boards under the windows, the eaves' beam all round
    for sz in (-1, 1): b.box((0, 0.55, sz * (hl - 0.0)), (CabW - 0.1, 0.12, 0.04), P.WoodLight)
    for sx in (-1, 1): b.box((sx * hw, CabH - 0.06, 0), (0.14, 0.12, CabL + 0.04), dk)
    for sz in (-1, 1): b.box((0, CabH - 0.06, sz * hl), (CabW + 0.04, 0.12, 0.14), dk)
    # a bench along the back wall (the wall without the door)
    b.box((-door * (hw - 0.3), 0.42, 0), (0.42, 0.08, CabL - 0.5), P.WoodLight)
    b.box((-door * (hw - 0.3), 0.2, 0), (0.3, 0.4, 0.12), dk)
    # the roof: a gable along z with eaves standing out, shingled, a ridge beam
    ov, rise = 0.28, 0.55
    y0 = CabH
    for sx in (-1, 1):
        a = (sx * (hw + ov), y0 - 0.12, -hl - ov); c = (0, y0 + rise, -hl - ov)
        b.quad(Vector(a), Vector(c), Vector((0, y0 + rise, hl + ov)), Vector((sx * (hw + ov), y0 - 0.12, hl + ov)), RoofCol)
        b.quad(Vector((sx * (hw + ov), y0 - 0.2, -hl - ov)), Vector((sx * (hw + ov), y0 - 0.2, hl + ov)), Vector((0, y0 + rise - 0.08, hl + ov)), Vector((0, y0 + rise - 0.08, -hl - ov)), Shingle)
        for k in range(3):                                                          # rows of shingles
            t = (k + 0.5) / 3.4
            yy = y0 - 0.12 + (rise + 0.12) * t; xx = sx * (hw + ov) * (1 - t)
            b.box((xx, yy + 0.02, 0), (0.06, 0.05, CabL + 2 * ov), Shingle)
    for sz in (-1, 1):                                                              # the gable ends
        b.tri(Vector((-hw, y0, sz * hl)), Vector((hw, y0, sz * hl)), Vector((0, y0 + rise - 0.05, sz * hl)), P.WoodLight)
    b.box((0, y0 + rise + 0.03, 0), (0.14, 0.12, CabL + 2 * ov + 0.1), dk)
    # a lantern hanging under the eaves at the front
    b.box((0, y0 - 0.32, -hl - 0.16), (0.16, 0.22, 0.16), P.Glass)
    b.box((0, y0 - 0.18, -hl - 0.16), (0.22, 0.05, 0.22), P.Iron)
    # the hanger: an iron bar up from the ridge, bent out round the rope's side and over it to the carriage
    top = Hang
    b.box((0, y0 + rise + 0.14, 0), (0.5, 0.12, 0.5), P.Iron)
    o = -door * 0.42             # (round the rope's outer side: the towers' crossarms reach in under it from the middle)
    b.beam((0, y0 + rise + 0.1, 0), (0, top - 0.6, 0), 0.12, 0.12, P.Iron)
    b.beam((0, top - 0.6, 0), (o, top - 0.32, 0), 0.1, 0.1, P.Iron)
    b.beam((o, top - 0.32, 0), (o, top + 0.5, 0), 0.1, 0.1, P.Iron)
    b.beam((o, top + 0.5, 0), (0, top + 0.5, 0), 0.1, 0.1, P.Iron)
    carriage(b, top)

def carriage(b, top):
    """The carriage on the rope (y = top): a beam along z over two grooved wheels riding on the rope."""
    b.box((0, top + 0.5, 0), (0.18, 0.16, 1.5), P.DarkIron)
    for sz in (-1, 1):
        b.cyl((-0.08, top + 0.22, sz * 0.5), (0.08, top + 0.22, sz * 0.5), 0.2, 0.2, P.Iron, 10)
        b.box((0, top + 0.36, sz * 0.5), (0.24, 0.28, 0.1), P.DarkIron)

def tower(b, h, ground=lambda x, z: 0.0):
    """A timber tower whose crossarm carries the ropes at height h over its middle; each leg reaches down to the ground
    under it (ground(x, z): the height there, the middle's ground being 0)."""
    fx, fz = 1.4 + 0.07 * h, 1.0 + 0.04 * h
    tx, tz = 0.55, 0.45
    leg = P.WoodDark; brace = P.Wood
    top = h - 0.45
    def at(sx, sz, y):            # a leg's middle at height y (the legs lean in toward the top)
        t = y / top
        return Vector((sx * (fx + (tx - fx) * t), y, sz * (fz + (tz - fz) * t)))
    for sx in (-1, 1):
        for sz in (-1, 1):
            g = ground(sx * fx, sz * fz)
            foot = at(sx, sz, 0) + Vector((0, g, 0))
            b.beam(foot - Vector((0, 0.3, 0)), at(sx, sz, top), 0.26, 0.26, leg)
            b.box((foot.x, g + 0.2, foot.z), (0.6, 0.55, 0.6), P.StoneDark)       # a stone footing
    # rings of braces every 3.5 m, and crosses between them
    ys = []
    y = 3.2
    while y < top - 1.0: ys.append(y); y += 3.5
    ys.append(top)
    prev = None
    for y in ys:
        for sx, sz, ex, ez in ((-1, -1, 1, -1), (-1, 1, 1, 1), (-1, -1, -1, 1), (1, -1, 1, 1)):
            b.beam(at(sx, sz, y), at(ex, ez, y), 0.14, 0.14, brace)
        if prev is not None:
            for sz in (-1, 1):
                b.beam(at(-1, sz, prev), at(1, sz, y), 0.1, 0.1, brace)
                b.beam(at(1, sz, prev), at(-1, sz, y), 0.1, 0.1, brace)
        prev = y
    # the crossarm and its struts, a saddle on each end for a rope, a little shingled cap over the middle
    arm = Gauge / 2 + 0.25
    b.box((0, top + 0.12, 0), (2 * arm, 0.3, 0.36), leg)
    for sx in (-1, 1):
        b.beam(at(sx, -1, top - 2.2) * Vector((1, 1, 0)), Vector((sx * (Gauge / 2 - 0.4), top, 0)), 0.14, 0.14, brace)
        cx = sx * Gauge / 2
        b.box((cx, top + 0.36, 0), (0.34, 0.18, 1.3), P.DarkIron)                 # the saddle
        for sz in (-1, 1): b.box((cx, h - 0.05, sz * 0.62), (0.28, 0.16, 0.08), P.Iron)
    b.box((0, top + 0.45, 0), (0.9, 0.4, 0.7), dark(leg, 0.1))
    for sz in (-1, 1):
        b.beam((-0.65, top + 0.62, sz * 0.5), (0, top + 1.0, sz * 0.5), 0.06, 0.06, Shingle)
    b.quad(Vector((-0.65, top + 0.62, -0.5)), Vector((0, top + 1.0, -0.5)), Vector((0, top + 1.0, 0.5)), Vector((-0.65, top + 0.62, 0.5)), RoofCol)
    b.quad(Vector((0.65, top + 0.62, 0.5)), Vector((0, top + 1.0, 0.5)), Vector((0, top + 1.0, -0.5)), Vector((0.65, top + 0.62, -0.5)), RoofCol)

def station(b, summit, ground=lambda x, z: -1.2):
    """A station about its platform's middle (y = 0), its mouth (where the ropes leave) at -Z, its door at +Z. The
    valley's stands on a stone plinth down to the ground, the summit's on stilts (ground(x, z): the ground's height
    under that point, relative to the platform)."""
    hw, hl = StHalfW, StHalfL
    dk, wood, lt = P.WoodDark, P.Wood, P.WoodLight
    # the floor: the middle platform of planks, the two bays a step lower (the cabins hang there), a stone kerb
    b.box((0, -0.15, 0), (3.5, 0.3, 2 * hl), lt)
    for sx in (-1, 1):
        b.box((sx * 1.78, -0.12, 0), (0.12, 0.3, 2 * hl), P.Stone)
        b.box((sx * (Gauge / 2), -0.62, 0), (2.6, 0.2, 2 * hl), dark(wood, 0.2))   # the bay
        b.box((sx * (hw - 0.4), -0.15, 0), (0.8, 0.3, 2 * hl), lt)                # a walk along the outer wall
    for z in range(-int(hl), int(hl) + 1, 1):                                      # board seams on the platform
        b.box((0, 0.005, z * 0.98), (3.4, 0.01, 0.04), dark(lt, 0.15))
    if summit:
        # stilts down to the rock under every corner and along the sides, braced
        for sx in (-1, -0.35, 0.35, 1):
            for sz in (-1, -0.33, 0.33, 1):
                x, z = sx * (hw - 0.2), sz * (hl - 0.2)
                g = ground(x, z)
                if g > -0.6: continue
                b.beam((x, g - 0.3, z), (x, -0.3, z), 0.3, 0.3, dk)
                b.box((x, g + 0.15, z), (0.65, 0.5, 0.65), P.StoneDark)
                if g < -3.0:
                    b.beam((x, max(g, -9) + 0.8, z), (x - sx * 1.6 if abs(sx) < 1 else x, -0.5, z - 1.6 * (1 if sz < 0 else -1)), 0.14, 0.14, wood)
        b.box((0, -0.45, 0), (2 * hw, 0.2, 2 * hl), dk)                             # the deck's beams
    else:
        b.box((0, -1.6, 0), (2 * hw + 0.3, 2.6, 2 * hl + 0.3), P.Stone)            # the plinth
        b.box((0, -0.32, 0), (2 * hw + 0.5, 0.16, 2 * hl + 0.5), P.StoneDark)       # its coping
        for k in range(4):                                                          # steps down from the door
            b.box((0, -0.38 - k * 0.3, hl + 0.55 + k * 0.42), (2.6, 0.3, 0.45), P.StoneDark if k % 2 else P.Stone)
    # the frame: posts round the hall, a beam round the eaves, tie beams across
    for sx in (-1, 1):
        for z in (-hl, -hl / 3, hl / 3, hl):
            b.box((sx * hw, StEaves / 2, z), (0.32, StEaves, 0.32), dk)
        b.box((sx * hw, StEaves, 0), (0.36, 0.34, 2 * hl + 0.36), dk)
        for z0, z1 in ((-hl, -hl / 3), (-hl / 3, hl / 3), (hl / 3, hl)):          # knee braces
            b.beam((sx * hw, StEaves - 1.4, z0), (sx * hw, StEaves - 0.2, z0 + 1.1), 0.16, 0.16, wood)
            b.beam((sx * hw, StEaves - 1.4, z1), (sx * hw, StEaves - 0.2, z1 - 1.1), 0.16, 0.16, wood)
        # the outer wall boarded up to the rail of the walk, open over it
        b.box((sx * (hw + 0.05), 0.6, 0), (0.1, 1.2, 2 * hl), wood)
        b.box((sx * (hw + 0.05), 1.22, 0), (0.18, 0.1, 2 * hl + 0.2), dk)
    for z in (-hl, hl):
        b.box((0, StEaves, z), (2 * hw, 0.3, 0.3), dk)
    # the back wall, boarded, with the door in its middle (and a board for the name over it)
    plaster = hexc('#f4e6c8')
    for sx in (-1, 1):
        b.box((sx * (hw + 1.4) / 2, StEaves / 2, hl + 0.05), (hw - 1.4, StEaves, 0.12), plaster)
        b.box((sx * 1.4, 1.4, hl + 0.12), (0.22, 2.8, 0.22), dk)
        b.box((sx * (hw + 1.4) / 2, StEaves * 0.45, hl + 0.14), (hw - 1.4, 0.18, 0.1), dk)      # timbers on the plaster
        b.beam((sx * 1.5, 0.2, hl + 0.14), (sx * (hw - 0.2), StEaves * 0.45, hl + 0.14), 0.16, 0.1, dk)
        b.beam((sx * 1.5, StEaves - 0.2, hl + 0.14), (sx * (hw - 0.2), StEaves * 0.45, hl + 0.14), 0.16, 0.1, dk)
    b.box((0, (2.9 + StEaves) / 2, hl + 0.05), (2.8, StEaves - 2.9, 0.12), plaster)
    b.box((0, 2.9, hl + 0.12), (3.0, 0.2, 0.22), dk)
    b.box((0, 3.55, hl + 0.2), (3.4, 0.7, 0.1), P.WoodLight)                       # the name board
    for sx in (-1, 1):
        b.box((sx * 1.9, 2.5, hl + 0.32), (0.18, 0.28, 0.18), P.Glass)             # lanterns by the door
        b.box((sx * 1.9, 2.68, hl + 0.32), (0.26, 0.06, 0.26), P.Iron)
    # the roof: a gable along z standing out over both ends, its gable at the mouth open
    ov = 0.7
    for sx in (-1, 1):
        a = Vector((sx * (hw + ov), StEaves - 0.3, -hl - ov)); c = Vector((0, StRidge, -hl - ov))
        d = Vector((0, StRidge, hl + ov)); e = Vector((sx * (hw + ov), StEaves - 0.3, hl + ov))
        b.quad(a, c, d, e, RoofCol)
        b.quad(a - Vector((0, 0.12, 0)), e - Vector((0, 0.12, 0)), d - Vector((0, 0.12, 0)), c - Vector((0, 0.12, 0)), Shingle)
        for k in range(5):
            t = (k + 0.5) / 5.6
            b.box((sx * (hw + ov) * (1 - t), StEaves - 0.3 + (StRidge - StEaves + 0.3) * t + 0.03, 0), (0.08, 0.07, 2 * (hl + ov)), Shingle)
    b.box((0, StRidge + 0.06, 0), (0.3, 0.24, 2 * (hl + ov) + 0.2), dk)
    b.tri(Vector((-hw, StEaves, hl + 0.02)), Vector((hw, StEaves, hl + 0.02)), Vector((0, StRidge - 0.1, hl + 0.02)), plaster)
    # the bullwheel: a wheel lying flat under the roof at the back, the ropes round its rim, on a post from the floor
    wy = Hang
    b.box((0, wy / 2, WheelZ), (0.45, wy, 0.45), dk)
    b.ring((0, wy, WheelZ), Gauge / 2, 0.16, P.DarkIron, 24, 6)
    for k in range(8):
        a = math.tau * k / 8
        b.beam((0, wy, WheelZ), (math.cos(a) * Gauge / 2, wy, WheelZ + math.sin(a) * Gauge / 2), 0.12, 0.1, wood)
    b.cyl((0, wy - 0.25, WheelZ), (0, wy + 0.25, WheelZ), 0.45, 0.45, P.Iron, 10)
    b.beam((0, wy + 0.2, WheelZ), (0, StEaves, WheelZ), 0.3, 0.3, dk)
    b.box((0, StEaves + 0.1, WheelZ), (2 * hw, 0.3, 0.3), dk)
    # the ropes from the wheel out of the mouth
    for sx in (-1, 1):
        b.cyl((sx * Gauge / 2, wy, WheelZ), (sx * Gauge / 2, wy, -hl - 1.5), 0.05, 0.05, P.Ink, 6)
    # the mouth's railing across the platform's end, and a bell
    b.box((0, 0.95, -hl + 0.1), (3.3, 0.08, 0.08), dk)
    for sx in (-1, 0, 1): b.box((sx * 1.55, 0.5, -hl + 0.1), (0.1, 1.0, 0.1), dk)
    # (the platform's bench is the game's bench prop, PropMeshes "bench", put there by CableCarFeature)
    b.box((1.25, 1.2, hl - 0.6), (0.12, 2.4, 0.12), dk)
    b.box((1.25, 2.35, hl - 0.85), (0.08, 0.08, 0.6), dk)
    b.cyl((1.25, 2.25, hl - 1.05), (1.25, 1.95, hl - 1.05), 0.08, 0.17, P.Gold, 10)

def figure(b, x, y, z):
    b.capsule((x, y + 0.3, z), (x, y + 0.95, z), 0.24, hexc('#7fb6e0'), 10)
    b.sphere((x, y + 1.2, z), 0.25, hexc('#f2c9a0'), 8, 12)

def rope(b, a, c, sag=0.0, col=P.Ink):
    pts = []
    for k in range(17):
        t = k / 16
        p = Vector(a).lerp(Vector(c), t); p.y -= 4 * sag * t * (1 - t); pts.append(p)
    b.tube(pts, 0.05, col, 6)

def build():
    sc = sketch_scene('CableCar', (40, 30, 40))
    # the valley station at the origin, its mouth toward -z, a cabin waiting in its +x bay
    b = FB(); station(b, False); b.build('station_valley', 0, 0, sc)
    b = FB(); cabin(b, -1); b.build('cabin_docked', 3, 0, sc)
    for sx in (-1, 1):
        b = FB(); rope(b, (sx * 3, Hang, -6), (sx * 3, 16.0, -40), 0.6); b.build('rope', 0, 0, sc)
    b = FB(); tower(b, 16, lambda x, z: 0.3 * z / 2 - 0.25 * x / 3); b.build('tower', 0, -40, sc)
    b = FB(); cabin(b, 1); b.build('cabin_out', -3, -22, sc)
    b = FB(); figure(b, 0.3, 0, 2.0); b.build('figure', 0, 0, sc)
    # the summit station, off to the side, on stilts over falling ground
    b = FB(); station(b, True, lambda x, z: -0.2 if z > 3 else -1.5 + (z - 3) * 0.9); b.build('station_summit', 22, 0, sc)
    b = FB(); figure(b, 0, 0, 4); b.build('figure2', 22, 0, sc)

build()
