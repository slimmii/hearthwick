# The campfire a player lights (Scripts/Campfire/CampfireMeshes.cs): a ring of stones round a bed of ash, a little
# teepee of split logs, the flames (a tall yellow tongue in a ring of orange ones in a ring of low red ones, each a
# faceted turned teardrop with a twist: the game wobbles them in Shaders/flame.gdshader), the same fire burnt down (a few
# charred chunks fallen in the ash, glowing), and the log one sits on beside it. Game metres, y up, front -Z.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/campfire.py').read()). It builds its own scene ("Campfire").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Ash = hexc('#5f5a55'); AshLight = hexc('#8a847c'); Stone = hexc('#a7a59f'); Bark = hexc('#6b4129'); BarkDark = hexc('#4f2f1d')
Cut = hexc('#d4a26d'); Char = hexc('#2f2825'); Ember = hexc('#ff7a2a')
Red = hexc('#e2502a'); Orange = hexc('#f78f2a'); Yellow = hexc('#ffd45a'); Tip = hexc('#fff0a8')

RingR = 0.5   # the stones' ring

def bed(b):
    b.turned((0, 0, 0), [(0.42, 0.0), (0.38, 0.03), (0.22, 0.05), (0.0, 0.055)], Ash, 9, 3)
    for i in range(7):   # pale ash lumps
        a = math.tau * H(11, i); r = 0.08 + 0.22 * H(12, i)
        b.lump((math.cos(a) * r, 0.04, math.sin(a) * r), (0.06, 0.025, 0.05), AshLight, 40 + i, 0, 0.2)

def stones(b):
    n = 9
    for i in range(n):
        a = math.tau * i / n + (H(1, i) - 0.5) * 0.25
        r = RingR + (H(2, i) - 0.5) * 0.05
        c = shade(Stone, (H(3, i) - 0.6) * 0.3)
        b.lump((math.cos(a) * r, 0.07, math.sin(a) * r), (0.12 + 0.04 * H(4, i), 0.09 + 0.03 * H(5, i), 0.11), c, 100 + i, 1, 0.18, 0.12)

def split_log(b, a0, a1, r0, r1, seed):
    b.limb([a0, a1], [r0, r1], shade(Bark, (H(seed, 1) - 0.5) * 0.2), 5, seed, Cut, Cut)

def logs(b):
    # two lying across at the bottom...
    split_log(b, (-0.3, 0.07, -0.08), (0.3, 0.07, 0.06), 0.055, 0.05, 7)
    split_log(b, (-0.06, 0.08, -0.3), (0.08, 0.08, 0.3), 0.05, 0.05, 8)
    # ...and a teepee leaning in over them
    for i in range(5):
        a = math.tau * i / 5 + 0.4
        foot = (math.cos(a) * 0.33, 0.04, math.sin(a) * 0.33); top = (math.cos(a) * 0.05, 0.5, math.sin(a) * 0.05)
        split_log(b, foot, top, 0.05, 0.035, 20 + i)

def burnt(b):
    # fallen in: charred chunks lying in the ash, their ends glowing
    for i in range(5):
        a = math.tau * i / 5 + 0.9; r = 0.12 + 0.08 * H(30, i); L = 0.16 + 0.1 * H(31, i); t = a + 1.3 + H(32, i)
        c = (math.cos(a) * r, 0.07, math.sin(a) * r); d = (math.cos(t) * L, 0.02 * (H(33, i) - 0.5), math.sin(t) * L)
        b.limb([(c[0] - d[0], c[1] - d[1], c[2] - d[2]), (c[0] + d[0], c[1] + d[1], c[2] + d[2])], [0.045, 0.04], Char, 5, 50 + i, Ember, Char)

def embers(b):
    for i in range(9):
        a = math.tau * H(60, i); r = 0.05 + 0.25 * H(61, i)
        b.lump((math.cos(a) * r, 0.055, math.sin(a) * r), 0.025 + 0.015 * H(62, i), Ember, 70 + i, 0, 0.25)

def tongue(b, at, h, w, col, tip, lean=(0, 0), seed=0, sides=6):
    """A flame: a faceted teardrop turned about its own axis (leaning out by `lean` at the tip), twisting as it rises."""
    rows = [(0.7, 0.0), (1.0, 0.17), (0.97, 0.35), (0.74, 0.55), (0.4, 0.77), (0.0, 1.0)]
    g = []
    for i, (r, y) in enumerate(rows):
        row = []
        for j in range(sides):
            a = math.tau * j / sides + i * 0.45 + H(seed, 3) * 6
            row.append(Vector((at[0] + lean[0] * y * y + math.cos(a) * r * w, at[1] + y * h, at[2] + lean[1] * y * y + math.sin(a) * r * w)))
        g.append(row)
    for i in range(len(rows) - 1):
        c0 = mix(col, tip, max(0, rows[i][1] - 0.35) / 0.65 * 0.8); c1 = mix(col, tip, max(0, rows[i + 1][1] - 0.35) / 0.65 * 0.8)
        for j in range(sides):
            j1 = (j + 1) % sides
            b.tri(g[i][j], g[i][j1], g[i + 1][j1], c0, c0, c1); b.tri(g[i][j], g[i + 1][j1], g[i + 1][j], c0, c1, c1)

def flames(b):
    tongue(b, (0, 0.04, 0), 0.74, 0.19, Yellow, Tip, (0.02, -0.01), 1)
    for i in range(5):
        a = math.tau * i / 5 + 0.2; o = 0.1
        tongue(b, (math.cos(a) * o, 0.04, math.sin(a) * o), 0.44 + 0.12 * H(80, i), 0.13, Orange, Yellow, (math.cos(a) * 0.08, math.sin(a) * 0.08), 10 + i)
    for i in range(7):
        a = math.tau * i / 7 + 0.6; o = 0.2
        tongue(b, (math.cos(a) * o, 0.04, math.sin(a) * o), 0.24 + 0.1 * H(81, i), 0.1, Red, Orange, (math.cos(a) * 0.1, math.sin(a) * 0.1), 20 + i)

LogLen = 0.95; LogR = 0.19; SeatTop = 0.36
def seat_log(b):
    """A log lying on the ground (along x) on two chocks, the top split flat: one sits on it facing -Z."""
    y = SeatTop - LogR
    for sx in (-0.32, 0.34): b.lump((sx, 0.03, 0.15 if sx < 0 else -0.15), (0.06, 0.05, 0.07), shade(Bark, -0.1), 200 + int(sx * 10), 0, 0.15)   # chocks
    b.limb([(-LogLen / 2, y, 0), (LogLen / 2, y, 0)], [LogR, LogR * 0.95], Bark, 8, 210, Cut, Cut)
    b.box((0, SeatTop - 0.012, 0), (LogLen * 0.9, 0.024, 0.2), Cut)   # the flat split on top

def build():
    sc = sketch_scene('Campfire', (6, 4, 4))
    b = FB(); bed(b); stones(b); logs(b); b.build('campfire', 0, 0, sc)
    b = FB(); flames(b); fl = b.build('flames', 0, 0, sc)
    b = FB(); bed(b); stones(b); burnt(b); embers(b); b.build('burnt', 2.0, 0, sc)
    b = FB(); seat_log(b); o = b.build('seat_log', 0, 1.25, sc)
    b = FB(); seat_log(b); o2 = b.build('seat_log_2', 0, -1.25, sc); o2.rotation_euler = (0, 0, math.pi)
    b = FB(); flames(b); b.build('flames_alone', -2.0, 0, sc)
    # a figure for scale
    b = FB(); b.capsule((0, 0.3, 0), (0, 0.72, 0), 0.2, hexc('#7fb6e0'), 10); b.sphere((0, 0.95, 0), 0.22, hexc('#f2c9a0'), 8, 12); b.build('figure', 1.2, 1.4, sc)

build()
