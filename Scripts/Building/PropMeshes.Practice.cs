// The doctor's practice's furniture (sketched in tools/blender_sketch/practice.py): the sickbed, the medicine cabinet,
// the apothecary's bench and the folding screen.
using System;
using Godot;
using Hearthwick.Art;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        static readonly Color Linen = Palette.Hex("#f4efe2");
        static readonly Color Sage = Palette.Hex("#8fb98a");
        static readonly Color HerbGreen = Palette.Hex("#6f9a4a");
        static readonly Color Lavender = Palette.Hex("#9d86c9");
        static readonly Color[] Potions = { Palette.Hex("#4f9a6a"), Palette.Hex("#8a5a3a"), Palette.Hex("#5a7fbf"), Palette.Hex("#b5643c"), Palette.Hex("#7d5bc9") };

        static Color Shade(Color c, float s) => s >= 0 ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>An apothecary's bottle standing on p: a round-shouldered body, a cork and a paper label.</summary>
        static void ApoBottle(MeshBuilder b, Vector3 p, Color c, float s = 1f)
        {
            b.Lathe(p, new[] { new Vector2(0f, 0f), new Vector2(0.05f * s, 0f), new Vector2(0.055f * s, 0.02f * s), new Vector2(0.055f * s, 0.12f * s),
                new Vector2(0.03f * s, 0.17f * s), new Vector2(0.02f * s, 0.2f * s), new Vector2(0f, 0.2f * s) }, c, 10);
            b.Cylinder(p + V(0, 0.19f * s, 0), p + V(0, 0.23f * s, 0), 0.023f * s, 0.021f * s, Palette.WoodLight, 8);
            b.Cylinder(p + V(0, 0.06f * s, 0), p + V(0, 0.11f * s, 0), 0.057f * s, 0.057f * s, Paper, 10, false, false);
        }

        /// <summary>A labelled jar with a wooden lid standing on p.</summary>
        static void ApoJar(MeshBuilder b, Vector3 p, Color c, float h = 0.16f, float r = 0.06f)
        {
            b.Cylinder(p, p + V(0, h, 0), r, r, c, 10);
            b.Cylinder(p + V(0, h, 0), p + V(0, h + 0.03f, 0), r * 0.8f, r * 0.8f, Palette.WoodDark, 10);
            b.Cylinder(p + V(0, h * 0.35f, 0), p + V(0, h * 0.65f, 0), r + 0.003f, r + 0.003f, Paper, 10, false, false);
        }

        /// <summary>A bunch of herbs hung head down from p: a tie, the stems, the leafy heads.</summary>
        static void HerbBundle(MeshBuilder b, Vector3 p, Color c, float len = 0.3f)
        {
            b.Cylinder(p, p + V(0, -0.06f, 0), 0.006f, 0.006f, Rope, 4);
            b.Cylinder(p + V(0, -0.06f, 0), p + V(0, -0.1f, 0), 0.025f, 0.03f, Rope, 6);
            b.Cylinder(p + V(0, -0.1f, 0), p + V(0, -0.14f, 0), 0.03f, 0.04f, c.Darkened(0.25f), 6, false, false);
            b.Ellipsoid(p + V(0, -0.14f - len * 0.45f, 0), V(0.045f, len * 0.45f, 0.04f), c, 5, 8);
            foreach (float sx in new[] { -1f, 1f })
                b.Ellipsoid(p + V(sx * 0.035f, -0.12f - len * 0.4f, 0), V(0.035f, len * 0.38f, 0.03f), Shade(c, 0.1f * sx), 4, 7);
        }

        /// <summary>A stone mortar with its pestle standing on p.</summary>
        static void Mortar(MeshBuilder b, Vector3 p, float s = 1f)
        {
            b.Lathe(p, new[] { new Vector2(0f, 0f), new Vector2(0.06f * s, 0f), new Vector2(0.075f * s, 0.02f * s), new Vector2(0.09f * s, 0.07f * s),
                new Vector2(0.095f * s, 0.1f * s), new Vector2(0.08f * s, 0.1f * s), new Vector2(0.07f * s, 0.06f * s), new Vector2(0f, 0.05f * s) }, Palette.Stone, 12);
            b.Capsule(p + V(0, 0.06f * s, 0), p + V(0.05f * s, 0.2f * s, -0.03f * s), 0.018f * s, Palette.Stone.Lightened(0.15f), 8);
        }

        /// <summary>Brass scales standing on p.</summary>
        static void Scales(MeshBuilder b, Vector3 p)
        {
            b.Cylinder(p, p + V(0, 0.025f, 0), 0.08f, 0.07f, Brass, 10);
            b.Cylinder(p, p + V(0, 0.28f, 0), 0.015f, 0.015f, Brass, 6);
            b.Beam(p + V(-0.17f, 0.27f, 0), p + V(0.17f, 0.27f, 0), 0.02f, 0.02f, Brass);
            foreach (float sx in new[] { -1f, 1f })
            {
                b.Cylinder(p + V(sx * 0.16f, 0.27f, 0), p + V(sx * 0.16f, 0.14f, 0), 0.004f, 0.004f, Brass, 4, false, false);
                b.Cylinder(p + V(sx * 0.16f, 0.11f, 0), p + V(sx * 0.16f, 0.14f, 0), 0.04f, 0.075f, Brass, 10);
            }
        }

        /// <summary>A plain high cot (two tiles, its head to the wall): four posts, rails, a mattress with a white sheet, a
        /// pillow, a folded blanket at the foot (the colour) and the patient's slate hung on the footboard.</summary>
        static void Sickbed(MeshBuilder b, int color, int seed)
        {
            float back = T - 0.14f, front = -T + 0.18f;
            float zc = (back + front) * 0.5f, len = back - front, w = 0.95f;
            var blanket = Pick(color, Sage);
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (var (z, h) in new[] { (back - 0.05f, 1.0f), (front + 0.05f, 0.75f) })
                {
                    b.RoundBox(V(sx * w * 0.5f, h * 0.5f, z), V(0.13f, h, 0.13f), 0.045f, Palette.Wood, 2);
                    b.Sphere(V(sx * w * 0.5f, h + 0.04f, z), 0.085f, Palette.WoodDark, 5, 8);
                }
                b.RoundBox(V(sx * w * 0.5f, 0.4f, zc), V(0.1f, 0.14f, len - 0.08f), 0.04f, Palette.Wood, 2);
                b.RoundBox(V(sx * w * 0.5f, 0.12f, zc), V(0.07f, 0.07f, len - 0.08f), 0.025f, Palette.Wood.Darkened(0.1f), 1);
            }
            b.RoundBox(V(0, 0.78f, back - 0.05f), V(w, 0.34f, 0.08f), 0.035f, Palette.WoodLight, 2);
            b.RoundBox(V(0, 0.58f, front + 0.05f), V(w, 0.26f, 0.08f), 0.035f, Palette.WoodLight, 2);
            b.RoundBox(V(0, 0.49f, zc), V(w - 0.1f, 0.1f, len - 0.14f), 0.05f, Palette.Hex("#e6dcc4"), 2);
            b.RoundBox(V(0, 0.55f, zc - 0.05f), V(w - 0.06f, 0.04f, len - 0.3f), 0.02f, Linen, 2);
            b.RoundBox(V(0, 0.62f, back - 0.34f), V(w - 0.28f, 0.13f, 0.36f), 0.06f, Palette.White);
            b.RoundBox(V(0, 0.6f, front + 0.42f), V(w - 0.04f, 0.08f, 0.5f), 0.035f, blanket, 2);
            b.RoundBox(V(0, 0.61f, front + 0.3f), V(w - 0.02f, 0.03f, 0.08f), 0.012f, blanket.Lightened(0.35f), 1);
            using (b.PushXf(Rot(Vector3.Right, 8f, V(0.18f, 0.6f, front - 0.01f))))
            {
                b.RoundBox(Vector3.Zero, V(0.24f, 0.3f, 0.02f), 0.01f, Palette.Wood, 1);
                b.Box(V(0, -0.01f, -0.012f), V(0.19f, 0.22f, 0.004f), Paper);
                for (int k = 0; k < 4; k++) b.Box(V(0, 0.06f - k * 0.045f, -0.015f), V(0.13f, 0.012f, 0.003f), Paper.Darkened(0.5f));
            }
            b.Cylinder(V(0.18f, 0.77f, front + 0.03f), V(0.18f, 0.72f, front - 0.01f), 0.005f, 0.005f, Rope, 4);
        }

        /// <summary>A tall apothecary's cabinet: a base of little labelled drawers with brass pulls, a work top, open
        /// shelves of bottles and jars above, a crown.</summary>
        static void MedicineCabinet(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 32);
            var wood = Pick(color, Palette.Wood);
            float w = 1.25f, d = 0.5f, zc = Back1 - d * 0.5f, fz = zc - d * 0.5f;
            b.RoundBox(V(0, 0.06f, zc), V(w + 0.04f, 0.12f, d + 0.04f), 0.03f, Palette.WoodDark, 2);
            b.RoundBox(V(0, 0.5f, zc), V(w, 0.78f, d), 0.04f, wood, 2);
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 3; c++)
                {
                    float x = (c - 1) * 0.38f, y = 0.21f + r * 0.185f;
                    b.RoundBox(V(x, y, fz), V(0.35f, 0.16f, 0.03f), 0.015f, wood.Lightened(0.12f), 1);
                    b.Box(V(x, y + 0.035f, fz - 0.016f), V(0.12f, 0.04f, 0.004f), Paper);
                    b.Sphere(V(x, y - 0.025f, fz - 0.025f), 0.022f, Brass, 4, 8);
                }
            b.RoundBox(V(0, 0.92f, zc - 0.02f), V(w + 0.1f, 0.06f, d + 0.06f), 0.025f, Palette.WoodLight, 2);
            float hd = 0.3f, hz = Back1 - hd * 0.5f;
            b.Box(V(0, 1.42f, Back1 - 0.02f), V(w - 0.06f, 0.98f, 0.04f), wood.Darkened(0.28f));
            foreach (float sx in new[] { -1f, 1f }) b.RoundBox(V(sx * (w * 0.5f - 0.035f), 1.42f, hz), V(0.07f, 0.98f, hd), 0.02f, wood, 2);
            foreach (float y in new[] { 1.3f, 1.62f }) b.RoundBox(V(0, y, hz), V(w - 0.08f, 0.04f, hd), 0.012f, wood, 1);
            b.RoundBox(V(0, 1.94f, hz - 0.02f), V(w + 0.12f, 0.08f, hd + 0.08f), 0.03f, Palette.WoodDark, 2);
            b.Ellipsoid(V(0, 1.98f, Back1 - 0.06f), V(0.32f, 0.12f, 0.04f), Palette.WoodDark, 4, 14, 0f);
            foreach (float y in new[] { 0.95f, 1.32f, 1.64f })
            {
                float x = -w * 0.5f + 0.14f;
                while (x < w * 0.5f - 0.12f)
                {
                    double k = rnd.NextDouble();
                    if (k < 0.5) { ApoBottle(b, V(x, y, hz - 0.02f), Potions[rnd.Next(Potions.Length)], Rf(rnd, 0.85f, 1.15f)); x += 0.13f; }
                    else if (k < 0.85) { ApoJar(b, V(x + 0.02f, y, hz - 0.02f), Potions[rnd.Next(Potions.Length)].Lightened(0.25f), Rf(rnd, 0.12f, 0.2f), 0.065f); x += 0.17f; }
                    else x += 0.1f;
                }
            }
            Mortar(b, V(0.35f, 0.95f, fz + 0.1f), 0.8f);
        }

        /// <summary>A stout table against the wall with a rack of herbs hung up to dry behind it, pots underneath, and on
        /// top a mortar, scales, bottles, an open herbal and a basket of picked leaves.</summary>
        static void ApothecaryBench(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 33);
            var wood = Pick(color, Palette.Wood);
            float d = 0.75f, zc = Back1 - d * 0.5f;
            b.RoundBox(V(0, 0.86f, zc), V(2.5f, 0.1f, d), 0.04f, Palette.WoodLight, 2);
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    b.RoundBox(V(sx * 1.1f, 0.41f, zc + sz * 0.28f), V(0.13f, 0.82f, 0.13f), 0.04f, wood, 2);
            b.RoundBox(V(0, 0.17f, zc), V(2.24f, 0.05f, 0.62f), 0.02f, wood, 1);
            var pots = new[] { -0.75f, -0.25f, 0.3f, 0.8f };
            for (int i = 0; i < pots.Length; i++)
            {
                b.Cylinder(V(pots[i], 0.2f, zc), V(pots[i], 0.38f, zc), 0.1f, 0.12f, Terracotta.Lightened(i * 0.04f), 10);
                b.Cylinder(V(pots[i], 0.38f, zc), V(pots[i], 0.42f, zc), 0.13f, 0.13f, Terracotta.Lightened(0.1f), 10);
            }
            float rz = Back1 - 0.06f;
            foreach (float sx in new[] { -1f, 1f }) b.RoundBox(V(sx * 1.15f, 1.35f, rz), V(0.08f, 0.9f, 0.08f), 0.025f, wood, 2);
            b.Cylinder(V(-1.2f, 1.72f, rz), V(1.2f, 1.72f, rz), 0.03f, 0.03f, Palette.WoodDark, 8);
            var herbs = new[] { HerbGreen, HerbGreen.Lightened(0.15f), Lavender, HerbGreen.Darkened(0.1f), Palette.Hex("#c9b04a") };
            for (int i = 0; i < 9; i++)
                HerbBundle(b, V(-1.0f + i * 0.25f, 1.72f, rz), herbs[rnd.Next(herbs.Length)], Rf(rnd, 0.2f, 0.32f));
            float y = 0.91f;
            Mortar(b, V(-0.85f, y, zc - 0.1f));
            Scales(b, V(-0.35f, y, zc + 0.1f));
            for (int i = 0; i < 3; i++) ApoBottle(b, V(0.1f + i * 0.13f, y, zc + 0.18f - (i % 2) * 0.08f), Potions[rnd.Next(Potions.Length)]);
            using (b.PushXf(V(0.62f, y, zc - 0.12f), -10f))
            {
                foreach (float sx in new[] { -1f, 1f })
                {
                    b.RoundBox(V(sx * 0.12f, 0.012f, 0), V(0.24f, 0.024f, 0.32f), 0.008f, Palette.Hex("#3f6b4a"), 1);
                    b.Box(V(sx * 0.11f, 0.026f, 0), V(0.21f, 0.006f, 0.29f), Paper);
                }
                b.Ellipsoid(V(-0.11f, 0.03f, 0.02f), V(0.06f, 0.004f, 0.09f), HerbGreen, 3, 8);
                for (int k = 0; k < 5; k++) b.Box(V(0.11f, 0.03f, -0.1f + k * 0.05f), V(0.15f, 0.002f, 0.012f), Paper.Darkened(0.45f));
            }
            var bk = V(1.0f, y, zc + 0.12f);
            b.Lathe(bk, new[] { new Vector2(0f, 0f), new Vector2(0.13f, 0f), new Vector2(0.16f, 0.12f), new Vector2(0.15f, 0.13f), new Vector2(0f, 0.1f) }, Palette.Hex("#c8a066"), 12);
            for (int k = 0; k < 6; k++)
            {
                float a = k / 6f * Mathf.Tau;
                b.Ellipsoid(bk + V(Mathf.Cos(a) * 0.07f, 0.13f, Mathf.Sin(a) * 0.07f), V(0.05f, 0.02f, 0.035f), HerbGreen.Lightened(Rf(rnd, -0.1f, 0.15f)), 3, 6);
            }
        }

        /// <summary>Three cloth panels (the colour) in wooden frames, zig-zag, each with a little embroidered sprig.</summary>
        static void FoldingScreen(MeshBuilder b, int color, int seed)
        {
            var cloth = Pick(color, Linen);
            float pw = 0.46f, ph = 1.6f, x = -0.6f;
            foreach (float a in new[] { 30f, -30f, 30f })
            {
                float ra = Mathf.DegToRad(a);
                using (b.PushXf(V(x + Mathf.Cos(ra) * pw * 0.5f, 0, 0), a))
                {
                    foreach (float sx in new[] { -1f, 1f })
                    {
                        b.RoundBox(V(sx * (pw * 0.5f - 0.02f), ph * 0.5f + 0.06f, 0), V(0.05f, ph + 0.12f, 0.05f), 0.02f, Palette.Wood, 2);
                        b.Sphere(V(sx * (pw * 0.5f - 0.02f), ph + 0.14f, 0), 0.035f, Palette.WoodDark, 4, 6);
                        b.RoundBox(V(sx * (pw * 0.5f - 0.02f), 0.02f, 0), V(0.08f, 0.04f, 0.14f), 0.015f, Palette.WoodDark, 1);
                    }
                    foreach (float y in new[] { 0.2f, ph + 0.05f }) b.RoundBox(V(0, y, 0), V(pw - 0.04f, 0.05f, 0.04f), 0.015f, Palette.Wood, 1);
                    b.Box(V(0, (0.2f + ph + 0.05f) * 0.5f, 0), V(pw - 0.08f, ph - 0.2f, 0.012f), cloth);
                    foreach (float sz in new[] { -1f, 1f })
                    {
                        float zz = sz * 0.008f;
                        b.Beam(V(0, 0.85f, zz), V(0, 1.15f, zz), 0.012f, 0.004f, HerbGreen);
                        for (int k = 0; k < 3; k++)
                            foreach (float s2 in new[] { -1f, 1f })
                                b.Ellipsoid(V(s2 * 0.035f, 0.92f + k * 0.08f, zz), V(0.03f, 0.015f, 0.004f), HerbGreen.Lightened(0.1f), 3, 6);
                    }
                }
                x += Mathf.Cos(ra) * pw;
            }
        }
    }
}
