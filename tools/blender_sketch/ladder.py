# The ladder prop (game metres, y up, front -Z: the climber stands in front of it, the ladder leans on the back of its
# tile and reaches up through the hatch in the floor above, with the rails standing on as handholds). Ports to
# PropMeshes.Ladder. The sketch stands it in a tile of a room, with the floor above cut open and a figure for scale.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/ladder.py').read()). It builds its own scene ("Ladder").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

T = 1.5; StoryH = 2.8
Above = 0.95                 # how far the rails stand on above the floor upstairs
FootZ, TopZ = 0.36, 0.6      # the rails' feet and tops (the back of the tile is z = 0.75, a wall's face 0.63)
RailX = 0.25; Rung = 0.3

def ladder(b, wood=P.Wood):
    top = StoryH + Above
    rung = light(wood, 0.2); dk = dark(wood, 0.12)
    z_at = lambda y: FootZ + (TopZ - FootZ) * y / top
    for s in (-1, 1):
        b.beam((s * RailX, 0, FootZ), (s * RailX, top, TopZ), 0.07, 0.05, wood)
        b.sphere((s * RailX, top + 0.01, TopZ), 0.05, dk, 4, 6)                   # a knob on top
        b.box((s * RailX, 0.03, FootZ), (0.1, 0.06, 0.09), dk)                    # a shoe
    y = Rung
    while y < top - 0.1:
        b.beam((-RailX, y, z_at(y)), (RailX, y, z_at(y)), 0.045, 0.045, rung)
        y += Rung
    # two hooks holding it to the edge of the hatch
    for s in (-1, 1):
        b.box((s * RailX, StoryH - 0.06, z_at(StoryH) + 0.08), (0.05, 0.05, 0.16), P.Iron)

def room(b):
    wall = hexc('#f1e6cf'); floor = P.WoodLight
    b.box((0, -0.05, 0), (3 * T, 0.1, 3 * T), floor)
    b.box((0, StoryH / 2, 0.75 + 0.12), (3 * T, StoryH, 0.24), wall)
    # the floor above, open over the ladder's tile
    for c, sz in (((-T, StoryH - 0.08, 0), (T, 0.16, 3 * T)), ((T, StoryH - 0.08, 0), (T, 0.16, 3 * T)), ((0, StoryH - 0.08, -T), (T, 0.16, T))):
        b.box(c, sz, dark(floor, 0.1))

def figure(b, y):
    b.capsule((0, y + 0.3, -0.02), (0, y + 0.95, -0.02), 0.24, hexc('#7fb6e0'), 10)
    b.sphere((0, y + 1.2, -0.02), 0.25, hexc('#f2c9a0'), 8, 12)

def build():
    sc = sketch_scene('Ladder', (8, 6, 6))
    b = FB(); ladder(b); b.build('ladder', -3, 0, sc)
    b = FB(); ladder(b); b.build('ladder_in_room', 2, 0, sc)
    b = FB(); room(b); b.build('room', 2, 0, sc)
    b = FB(); figure(b, 1.2); b.build('climber', 2, 0, sc)

build()
