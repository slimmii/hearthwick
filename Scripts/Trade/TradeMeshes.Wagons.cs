// The wagons of the innkeeper (russet: kegs, mugs, loaves, a stew), the ship's merchant (navy: rope, spices, a little ship,
// a sea chest) and the apothecary (sage: jars, a mortar, herbs hung to dry), sketched in tools/blender_sketch/trade.py.
// The wagon itself (Cart), its sign and its frame are in TradeMeshes.cs.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Trade
{
    public static partial class TradeMeshes
    {
        static readonly Color Cream = C("#fbf3e0"), Cork = C("#c9a26a");

        // ---- the innkeeper's

        static void Mug(MeshBuilder b, Vector3 at, float yaw)
        {
            using var _ = b.PushXf(at, yaw);
            b.Lathe(Vector3.Zero, new[] { P(0, 0), P(0.05f, 0), P(0.054f, 0.1f), P(0.044f, 0.1f), P(0.042f, 0.07f), P(0, 0.07f) }, C("#d8a45a"), 10);
            b.Cylinder(Y(0.085f), Y(0.115f), 0.046f, 0.04f, C("#fff7e2"), 10);
            Vector3 Ear(float a) => V(0.05f + Mathf.Cos(a) * 0.03f, 0.05f + Mathf.Sin(a) * 0.032f, 0);
            for (int k = 0; k < 4; k++) b.Beam(Ear(-1.2f + k * 0.6f), Ear(-0.6f + k * 0.6f), 0.012f, 0.012f, C("#b98545"));
        }

        /// <summary>A little barrel on its side, its tap to the front: staves in two tones, two iron hoops, a pale lid.</summary>
        static void Keg(MeshBuilder b, float x, float y, float z, float r, float ln)
        {
            using (b.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-90f)), V(x, y + r, z))))
            {
                b.Lathe(Vector3.Zero, new[] { P(0, -ln / 2f), P(r * 0.82f, -ln / 2f), P(r, 0), P(r * 0.82f, ln / 2f), P(0, ln / 2f) }, Wood, 14, 1f, null, (_, j) => j % 2 == 0 ? Wood : Wood.Darkened(0.08f));
                // (hoops, a little proud of the staves; the flat ends stay wood)
                foreach (float t in new[] { -0.3f, 0.3f }) b.Cylinder(Y(t * ln - 0.012f), Y(t * ln + 0.012f), r * 0.925f, r * 0.925f, Iron, 14, false, false);
                foreach (float s in new[] { -1f, 1f }) b.Cylinder(Y(s * ln * 0.5f), Y(s * (ln * 0.5f + 0.004f)), r * 0.7f, r * 0.7f, WoodL, 14);
            }
            float ty = y + r * 0.6f, tz = z - ln / 2f;
            b.Cylinder(V(x, ty, tz - 0.07f), V(x, ty, tz), 0.016f, 0.016f, Gold, 8);
            b.Cylinder(V(x, ty, tz - 0.05f), V(x, ty + 0.06f, tz - 0.05f), 0.01f, 0.018f, Gold, 6);
        }

        static void Loaf(MeshBuilder b, Vector3 at, int seed, float yaw)
        {
            using var _ = b.PushXf(at, yaw);
            b.Lump(Y(0.05f), V(0.15f, 0.065f, 0.08f), C("#d9964a"), seed, 1, 0.05f);
            for (int k = 0; k < 3; k++) b.RoundBox(V(-0.06f + 0.06f * k, 0.108f, 0), V(0.014f, 0.014f, 0.08f), 0.005f, C("#f6dfae"), 1);
        }

        static void Innkeeper(MeshBuilder b)
        {
            Cart(b, C("#c4553a"), C("#fbf0dc"), C("#a8452f"), false);
            Keg(b, -0.78f, Hi + 0.02f, 0.26f, 0.2f, 0.4f); Keg(b, -0.28f, Hi + 0.02f, 0.3f, 0.16f, 0.34f);
            int i = 0;
            foreach (var (x, z) in new[] { (-0.95f, -0.28f), (-0.8f, -0.2f), (-0.64f, -0.3f), (-0.48f, -0.2f) }) Mug(b, V(x, Lo, z), i++ * 40 - 30);
            b.Lathe(V(0, Lo, -0.22f), new[] { P(0, 0.02f), P(0.11f, 0.02f), P(0.17f, 0.08f), P(0.17f, 0.17f), P(0.145f, 0.2f), P(0.16f, 0.22f), P(0.15f, 0.225f), P(0.13f, 0.19f), P(0, 0.19f) }, Iron, 14);   // the stew
            b.Cylinder(V(0, Lo + 0.17f, -0.22f), V(0, Lo + 0.195f, -0.22f), 0.135f, 0.135f, C("#c9702e"), 14);
            var bits = new[] { C("#f08a3c"), Leaf, C("#f6e2a8") };
            for (i = 0; i < 5; i++) b.Lump(V(Mathf.Cos(i * 2.4f) * 0.07f, Lo + 0.2f, -0.22f + Mathf.Sin(i * 2.4f) * 0.07f), 0.022f, bits[i % 3], 700 + i, 0, 0.1f);
            Stalk(b, new[] { V(0.04f, Lo + 0.2f, -0.22f), V(0.15f, Lo + 0.42f, -0.2f) }, new[] { 0.012f, 0.014f }, WoodL, 5, 706);
            i = 0;
            foreach (var p in new[] { V(0.45f, Lo, -0.3f), V(0.45f, Lo, -0.12f), V(0.72f, Lo, -0.22f), V(0.58f, Lo + 0.1f, -0.21f) }) { Loaf(b, p, 710 + i, 12 * i); i++; }
            b.Lathe(V(0.22f, Hi, 0.28f), new[] { P(0, 0), P(0.15f, 0), P(0.15f, 0.1f), P(0, 0.1f) }, C("#f2cd5c"), 16);                                        // a cheese
            Face(b, V(0.22f, Hi + 0.102f, 0.28f), V(0.37f, Hi + 0.102f, 0.28f), V(0.33f, Hi + 0.102f, 0.18f), Vector3.Up, C("#fff0b0"));
            for (i = 0; i < 3; i++) b.Lathe(V(0.56f + i * 0.22f, Hi, 0.28f), new[] { P(0, 0), P(0.06f, 0), P(0.065f, 0.02f), P(0.065f, 0.15f), P(0.025f, 0.21f), P(0.025f, 0.27f), P(0, 0.27f) }, i == 1 ? C("#8a3f4f") : C("#4f8a56"), 10);
            for (i = 0; i < 6; i++) b.Lump(V(1.12f, 1.74f - i * 0.075f, FrontZ + 0.02f + 0.03f * (i % 2)), V(0.05f, 0.048f, 0.05f), C("#d98a4a"), 720 + i, 0, 0.06f);   // onions
            Sign(b, () => { using (b.PushXf(new Transform3D(Basis.FromScale(V(2.1f, 2.1f, 0.735f)), V(-0.02f, -0.11f, -0.05f)))) Mug(b, Vector3.Zero, 0f); });
        }

        // ---- the ship's merchant's

        static void RopeCoil(MeshBuilder b, float x, float y, float z, float r = 0.13f)
        {
            for (int k = 0; k < 3; k++)
            {
                var p = new Vector3[13]; var w = new float[13];
                for (int i = 0; i < 13; i++) { p[i] = V(x, y + 0.025f + 0.042f * k, z) + D(Mathf.Tau * i / 12f) * (r - 0.012f * k); w[i] = 0.024f; }
                Stalk(b, p, w, RopeC, 5, 730 + k);
            }
        }

        static void Merchant(MeshBuilder b)
        {
            Cart(b, C("#35608f"), C("#f8f6f0"), C("#2c4f7a"), false);
            foreach (var (x, col) in new[] { (-0.95f, C("#e0a12e")), (-0.66f, C("#b8412e")), (-0.37f, C("#7a8f3a")) })                                           // spices in open sacks
            {
                b.Lathe(V(x, Lo, -0.22f), new[] { P(0, 0), P(0.11f, 0), P(0.14f, 0.06f), P(0.125f, 0.15f), P(0.14f, 0.185f), P(0.12f, 0.18f), P(0, 0.17f) }, C("#d9c9a0"), 12);
                b.Lathe(V(x, Lo + 0.16f, -0.22f), new[] { P(0.12f, 0), P(0.06f, 0.06f), P(0, 0.085f) }, col, 10);
            }
            RopeCoil(b, 0.02f, Lo, -0.24f);
            Stalk(b, new[] { V(0.28f, Lo + 0.05f, -0.34f), V(0.42f, Lo + 0.06f, -0.28f), V(0.44f, Lo + 0.06f, -0.272f), V(0.6f, Lo + 0.065f, -0.2f) }, new[] { 0.032f, 0.032f, 0.042f, 0.042f }, Gold, 10, 740, GoldD, GoldD);   // a spyglass
            Crate(b, 0.9f, Lo, -0.22f, 0.44f, 0.4f);
            for (int i = 0; i < 5; i++) b.Lump(V(0.78f + 0.12f * (i % 3), Lo + 0.1f + 0.05f * (i / 3), -0.3f + 0.13f * (i / 3 + i % 2)), V(0.07f, 0.06f, 0.07f), C("#f2a03c"), 745 + i, 1, 0.04f);   // oranges
            using (b.PushXf(V(-0.55f, Hi + 0.12f, 0.27f)))                                                                                                          // a little ship
            {
                var hull = C("#a8643a");
                b.Lathe(Y(-0.12f), new[] { P(0, 0), P(0.16f, 0), P(0.16f, 0.03f), P(0, 0.03f) }, WoodD, 12);
                b.Beam(Y(-0.1f), Y(-0.04f), 0.03f, 0.03f, WoodD);
                b.Lump(Y(-0.02f), V(0.24f, 0.06f, 0.07f), hull, 750, 1, 0.04f);
                b.RoundBox(Y(0.025f), V(0.42f, 0.02f, 0.1f), 0.008f, hull.Lightened(0.2f), 1);
                foreach (var (x, h) in new[] { (-0.09f, 0.2f), (0.08f, 0.26f) })
                {
                    b.Beam(V(x, 0.03f, 0), V(x, 0.06f + h, 0), 0.014f, 0.014f, WoodD);
                    foreach (float s in new[] { -1f, 1f }) Face4(b, V(x - 0.075f, 0.06f, -0.02f + 0.001f * s), V(x + 0.075f, 0.06f, -0.02f + 0.001f * s), V(x + 0.055f, 0.03f + h, 0.001f * s), V(x - 0.055f, 0.03f + h, 0.001f * s), V(0, 0, s), C("#fdf8ec"));
                }
            }
            foreach (var (x, col) in new[] { (0.02f, C("#4aa3a0")), (0.28f, C("#7fb6e0")) }) b.Lathe(V(x, Hi, 0.28f), new[] { P(0, 0), P(0.08f, 0), P(0.095f, 0.05f), P(0.08f, 0.13f), P(0.035f, 0.17f), P(0.035f, 0.23f), P(0, 0.23f) }, col, 12);
            b.RoundBox(V(0.78f, Hi + 0.12f, 0.28f), V(0.49f, 0.2f, 0.288f), 0.02f, C("#7a4f36"), 1);                                                                    // a sea chest
            b.Cylinder(V(0.53f, Hi + 0.22f, 0.28f), V(1.03f, Hi + 0.22f, 0.28f), 0.15f, 0.15f, C("#8a5a3c"), 12);
            b.RoundBox(V(0.78f, Hi + 0.2f, 0.125f), V(0.07f, 0.08f, 0.02f), 0.008f, Gold, 1);
            foreach (float x in new[] { 0.6f, 0.96f }) b.RoundBox(V(x, Hi + 0.12f, 0.126f), V(0.035f, 0.2f, 0.012f), 0.004f, Iron, 1);
            Sign(b, () =>
            {
                var c = C("#2c4f7a");
                const float z = -0.052f;
                b.Beam(V(0, 0.12f, z), V(0, -0.13f, z), 0.035f, 0.02f, c); b.Beam(V(-0.07f, 0.06f, z), V(0.07f, 0.06f, z), 0.028f, 0.02f, c);
                Vector3 Arm(int k) { float a = Mathf.Pi * (1.1f + 0.1f * k); return V(Mathf.Cos(a) * 0.125f, -0.01f + Mathf.Sin(a) * 0.125f, z); }
                for (int k = 0; k < 8; k++) b.Beam(Arm(k), Arm(k + 1), 0.032f, 0.02f, c);
                b.Cylinder(V(0, 0.14f, z - 0.01f), V(0, 0.14f, z + 0.01f), 0.03f, 0.03f, c, 10);
            });
        }

        // ---- the apothecary's

        static void Apothecary(MeshBuilder b)
        {
            Cart(b, C("#6fa58c"), C("#f7f3e4"), C("#4f8673"), false);
            var jars = new[] { "#b35bb5", "#5fae4b", "#f2b640", "#4aa3c8", "#e0654a", "#8fd0b8", "#7a5bc4" };
            for (int i = 0; i < 7; i++)
            {
                float x = -1.02f + i * 0.34f, h = 0.2f + 0.07f * H(760, i);
                b.Lathe(V(x, Hi, 0.3f), new[] { P(0, 0), P(0.085f, 0), P(0.1f, 0.02f), P(0.1f, h * 0.75f), P(0.06f, h), P(0, h) }, C(jars[i]), 12);
                b.Cylinder(V(x, Hi + h, 0.3f), V(x, Hi + h + 0.05f, 0.3f), 0.05f, 0.055f, Cork, 8);
                b.RoundBox(V(x, Hi + h * 0.4f, 0.2f), V(0.09f, 0.07f, 0.01f), 0.004f, C("#fff8e6"), 1);
            }
            b.Lathe(V(-0.8f, Lo, -0.24f), new[] { P(0, 0), P(0.09f, 0), P(0.08f, 0.03f), P(0.14f, 0.1f), P(0.15f, 0.18f), P(0.125f, 0.18f), P(0.1f, 0.08f), P(0, 0.07f) }, C("#e8e4da"), 14);   // the mortar
            Stalk(b, new[] { V(-0.82f, Lo + 0.1f, -0.25f), V(-0.66f, Lo + 0.32f, -0.2f) }, new[] { 0.03f, 0.016f }, C("#d8d2c4"), 8, 770, null, C("#d8d2c4"));
            for (int i = 0; i < 3; i++) Lavender(b, V(-0.42f + i * 0.15f, Lo, -0.24f + 0.05f * (i % 2)));
            b.RoundBox(V(0.2f, Lo + 0.03f, -0.22f), V(0.34f, 0.05f, 0.26f), 0.012f, C("#7a3f4f"), 1);                                                                // an open book
            foreach (float s in new[] { -1f, 1f }) Face4(b, V(0.2f, Lo + 0.06f, -0.33f), V(0.2f + s * 0.15f, Lo + 0.075f, -0.33f), V(0.2f + s * 0.15f, Lo + 0.075f, -0.11f), V(0.2f, Lo + 0.06f, -0.11f), Vector3.Up, C("#fffaf0"));
            var phials = new[] { "#9be08a", "#f7a0b8", "#8fc8f2" };
            for (int i = 0; i < 3; i++)
            {
                float x = 0.6f + 0.2f * i;
                b.Lathe(V(x, Lo, -0.22f), new[] { P(0, 0), P(0.07f, 0), P(0.085f, 0.04f), P(0.05f, 0.12f), P(0.022f, 0.15f), P(0.022f, 0.2f), P(0, 0.2f) }, C(phials[i]), 10);
                b.Cylinder(V(x, Lo + 0.2f, -0.22f), V(x, Lo + 0.235f, -0.22f), 0.02f, 0.022f, Cork, 6);
            }
            const float hz = FrontZ - 0.02f;                                                                                                                          // herbs hang from a line under the canvas
            var herbs = new[] { C("#5fae4b"), C("#8a6fd0"), C("#8fae5a") };
            b.Beam(V(-1.2f, 1.93f, hz), V(0.93f, 1.93f, hz), 0.012f, 0.012f, RopeC);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.85f + i * 0.34f;
                Stalk(b, new[] { V(x, 1.93f, hz), V(x, 1.8f, hz) }, new[] { 0.006f, 0.006f }, RopeC, 4, 780 + i);
                for (int k = 0; k < 5; k++) b.Blade(V(x, 1.81f, hz), V(x + (k - 2) * 0.035f, 1.60f + 0.015f * Mathf.Abs(k - 2), hz + 0.03f * (k % 2)), 0.024f, herbs[i % 3], 0.1f);
            }
            Sign(b, () =>
            {
                foreach (float s in new[] { -1f, 1f }) b.Blade(V(0, -0.1f, -0.05f), V(s * 0.15f, 0.06f, -0.05f), 0.06f, CabD, 0.12f, 3);
                b.Blade(V(0, -0.12f, -0.055f), V(0, 0.15f, -0.055f), 0.065f, C("#6cba50"), 0f, 3);
            });
        }
    }
}
