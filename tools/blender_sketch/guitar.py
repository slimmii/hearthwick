# The guitar one plays by a campfire (Scripts/Campfire/GuitarMeshes.cs): a small acoustic guitar, faceted. Its own frame:
# x along it (the neck toward -x), y across it, its face toward -z; the origin is the middle of the body. Held, it is
# turned so the neck points up to the player's left (Characters/CharacterRig.cs, RigPose.Guitar).
# Run in Blender: exec(open('<repo>/tools/blender_sketch/guitar.py').read()). It builds its own scene ("Guitar").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Top = hexc('#e8bd7c'); Side = hexc('#9a5530'); Back = hexc('#87472a'); Edge = hexc('#f3e3c0')
Board = hexc('#3d2a1d'); Fret = hexc('#d8d0bd'); Hole = hexc('#24170f'); Rosette = hexc('#6e3e22')
Bridge = hexc('#3a2618'); String = hexc('#f2ead6'); Peg = hexc('#e6dcc4'); Head = hexc('#7a3f24')

Depth = 0.072        # the body's thickness
# the outline's half width along x (bottom of the body at +x, the neck joint at -x)
Outline = [(-0.150, 0.0), (-0.146, 0.034), (-0.133, 0.056), (-0.112, 0.069), (-0.085, 0.075), (-0.058, 0.072), (-0.032, 0.063),
           (-0.010, 0.061), (0.014, 0.073), (0.042, 0.090), (0.072, 0.099), (0.100, 0.098), (0.124, 0.087), (0.141, 0.066), (0.151, 0.036), (0.155, 0.0)]
HoleX = -0.048; HoleR = 0.03; BridgeX = 0.068
NeckEnd = -0.39; HeadEnd = -0.475

def ring_pts():
    """The outline as a closed ring (counter-clockwise seen from the face)."""
    up = [(x, w) for x, w in Outline]
    down = [(x, -w) for x, w in reversed(Outline[1:-1])]
    return up + down

def body(b):
    pts = ring_pts(); n = len(pts)
    zf, zb = -Depth / 2, Depth / 2
    cf = (0.0, 0.0, zf); cb = (0.0, 0.0, zb)
    for i in range(n):
        x0, y0 = pts[i]; x1, y1 = pts[(i + 1) % n]
        b.tri(cf, (x0, y0, zf), (x1, y1, zf), Top)                     # the face
        b.tri(cb, (x1, y1, zb), (x0, y0, zb), Back)                     # the back
        c = shade(Side, (H(5, i) - 0.5) * 0.08)
        b.tri((x0, y0, zf), (x0, y0, zb), (x1, y1, zb), c); b.tri((x0, y0, zf), (x1, y1, zb), (x1, y1, zf), c)
        # a pale binding round the face's edge
        e0 = (x0 * 0.985, y0 * 0.97, zf - 0.002); e1 = (x1 * 0.985, y1 * 0.97, zf - 0.002)
        b.tri((x0, y0, zf - 0.002), e0, e1, Edge); b.tri((x0, y0, zf - 0.002), e1, (x1, y1, zf - 0.002), Edge)
    # the sound hole in a ring
    disc(b, (HoleX, 0, zf - 0.003), HoleR + 0.009, Rosette, 12)
    disc(b, (HoleX, 0, zf - 0.004), HoleR, Hole, 12)
    # the bridge and its saddle
    b.box((BridgeX, 0, zf - 0.006), (0.022, 0.085, 0.01), Bridge)
    b.box((BridgeX - 0.004, 0, zf - 0.012), (0.004, 0.06, 0.004), Edge)

def disc(b, c, r, col, n):
    for i in range(n):
        a0 = math.tau * i / n; a1 = math.tau * (i + 1) / n
        b.tri(c, (c[0] + math.cos(a0) * r, c[1] + math.sin(a0) * r, c[2]), (c[0] + math.cos(a1) * r, c[1] + math.sin(a1) * r, c[2]), col)

def neck(b):
    zf = -Depth / 2
    x0 = Outline[0][0] + 0.01
    # the neck behind the fretboard: a tapering half-round
    L = x0 - NeckEnd
    b.box(((x0 + NeckEnd) / 2, 0, zf + 0.012), (L, 0.03, 0.022), Side)
    b.box(((x0 + NeckEnd) / 2 + 0.03, 0, zf - 0.004), (L + 0.06, 0.034, 0.008), Board)   # runs on over the body a little
    # frets, closer together toward the body
    for k in range(1, 9):
        fx = NeckEnd + (x0 + 0.06 - NeckEnd) * (1 - 0.5 ** (k / 4.5)) / (1 - 0.5 ** (9 / 4.5))
        b.box((fx, 0, zf - 0.0085), (0.003, 0.034, 0.002), Fret)
    b.box((NeckEnd - 0.002, 0, zf - 0.009), (0.005, 0.036, 0.006), Edge)          # the nut
    # the head, tipped back a little, three pegs a side
    hx = (NeckEnd + HeadEnd) / 2
    b.box((hx, 0, zf + 0.008), (NeckEnd - HeadEnd, 0.05, 0.016), Head)
    for k in range(3):
        px = NeckEnd - 0.018 - k * 0.025
        for s in (-1, 1):
            b.cyl((px, s * 0.025, zf + 0.008), (px, s * 0.042, zf + 0.008), 0.005, 0.005, Peg, 6)
            b.box((px, s * 0.046, zf + 0.008), (0.014, 0.006, 0.01), Peg)

def strings(b):
    zf = -Depth / 2
    for k in range(6):
        t = (k - 2.5) / 2.5
        a = (NeckEnd, t * 0.0135, zf - 0.0115); c = (BridgeX - 0.004, t * 0.022, zf - 0.0135)
        w = 0.0016 + 0.0008 * (5 - k) / 5
        b.beam(a, c, w, w, String)

def build():
    sc = sketch_scene('Guitar', (2, 2, 2))
    b = FB(); body(b); neck(b); strings(b); o = b.build('guitar', 0, 0, sc)
    o.location = (0, 0, 0.3)
    # a figure for scale (a seated one's hips are at about 0.37 + 0.4)
    b = FB(); b.capsule((0, 0.3, 0), (0, 0.72, 0), 0.2, hexc('#7fb6e0'), 10); b.sphere((0, 0.95, 0), 0.22, hexc('#f2c9a0'), 8, 12); b.build('figure', 0.5, 0.3, sc)

build()
