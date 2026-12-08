# The dog treat a player gives a tame dog (Scripts/Ambient/DogsFeature.Treats.cs, TreatMesh): a little bone-shaped
# biscuit, baked golden, a shaft with two round knobs at each end and a few darker baked flecks. About 12 cm long, along
# x, flat side down (the game centres it on the hand: every y less 0.018). Game metres, y up. A hand is put beside it
# for scale.
# Run in Blender: exec(open('<repo>/tools/blender_sketch/treat.py').read()). It builds its own scene ("Treat").
import os; S = os.path.dirname(os.path.abspath(__file__)) + '/' if '__file__' in dir() else '/home/slimmii/Git/dungeon-alchemist/fungeon/tools/blender_sketch/'
exec(open(S + 'faceted.py').read())

Biscuit = hexc('#d99a52'); Crust = hexc('#b8743a'); Fleck = hexc('#8a5228')

Len = 0.12; ShaftR = 0.014; KnobR = 0.022; KnobSpread = 0.016

def treat(b):
    half = Len / 2 - KnobR * 0.6
    # the shaft, a little flattened
    b.limb([(-half, 0.016, 0), (half, 0.016, 0)], [ShaftR, ShaftR], Biscuit, 6, 3, Crust, Crust, None, 0.0)
    # two knobs at each end
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.lump((sx * half, 0.018, sz * KnobSpread), (KnobR, KnobR * 0.8, KnobR), shade(Biscuit, 0.04 * sz), 10 + sx * 3 + sz, 1, 0.08, 0.1)
    # baked flecks on top
    for i in range(5):
        x = (H(20, i) - 0.5) * Len * 0.6; z = (H(21, i) - 0.5) * 0.012
        b.lump((x, 0.028, z), 0.0035, Fleck, 30 + i, 0, 0.2)

def build():
    sc = sketch_scene('Treat', (0.6, 0.6, 0.4))
    b = FB(); treat(b); b.build('treat', 0, 0, sc)
    b = FB(); treat(b); o = b.build('treat_2', 0.2, 0.05, sc); o.rotation_euler = (0, 0, 0.7)
    # a hand for scale (a ball the size of the game's hands)
    b = FB(); b.sphere((0, 0.05, 0), 0.045, hexc('#f2c9a0'), 6, 8); b.build('hand', -0.15, 0, sc)

build()
