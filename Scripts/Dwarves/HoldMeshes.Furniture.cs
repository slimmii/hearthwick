// The dwarves' furniture (their rooms: Building/Model/RockStyle.cs): dressed stone, thick boards and bronze, everything with cut
// corners, a rune or a lozenge in it, and low, for whom it is made. Prop-local as in Building/PropMeshes.cs: the footprint is
// centred on the origin, the floor is y = 0, the front faces -Z, what stands at a wall has its back at Back. Sketched in
// tools/blender_sketch/dwarfhalls.py ("furniture").
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;

namespace Hearthwick.Dwarves
{
    public static partial class HoldMeshes
    {
        const float Back = 0.61f;
        static readonly Color Pillow = Palette.Hex("#f4eee0"), FurC = Palette.Hex("#8f8378"), LeatherC = Palette.Hex("#7a4b2c"), Loaf = Palette.Hex("#d99a52"), Ham = Palette.Hex("#a5532f");
        // (asked for when needed: which file's fields are set first is nobody's to say)
        static Color[] weaves;
        static Color[] Weaves => weaves ??= new[] { RedC, TealC, Plum, GreenC };

        /// <summary>A piece of furniture, its colours known for what they are of.</summary>
        internal static void Furnish(MeshBuilder b, Action draw)
        {
            var (f, l) = (b.Finish, b.Finishes);
            b.Finish = Finish.Stone; b.Finishes = CityFinishes;
            try { draw(); } finally { b.Finish = f; b.Finishes = l; b.Use(Mat.Toon); }
        }

        static Color Weave(int color, int seed) => color >= 0 ? Palette.Fabric[color % Palette.Fabric.Length] : Weaves[((seed % Weaves.Length) + Weaves.Length) % Weaves.Length];

        /// <summary>A cut-cornered board standing across x (its faces along x) at x.</summary>
        static void EndBoard(MeshBuilder b, float x, float w, float h, Color c, float y = 0f)
        {
            using var _ = b.PushXf(V(x, y, 0f), 90f);
            Plate(b, Octo(w, h, Mathf.Min(w, h) * 0.26f), -0.075f, 0.075f, c, true);
            if (!Fittings.Rich) return;
            Gem(b, V(0f, h * 0.5f, -0.075f), 0.1f, 0.14f, 0.04f, BronzeL);
            using var __ = b.PushXf(Vector3.Zero, 180f);
            Gem(b, V(0f, h * 0.5f, -0.075f), 0.1f, 0.14f, 0.04f, BronzeL);
        }

        internal static void DwarfTable(MeshBuilder b, int color, int seed)
        {
            const float l = 2.5f, w = 1.1f, top = 0.66f;
            b.RoundBox(V(0f, top - 0.055f, 0f), V(l, 0.11f, w), 0.035f, WoodL, 2);
            foreach (int s in Sides) { b.Box(V(0f, top + 0.003f, s * w * 0.41f), V(l * 0.94f, 0.012f, 0.035f), Gold); b.Box(V(s * l * 0.47f, top + 0.003f, 0f), V(0.035f, 0.012f, w * 0.84f), Gold); }
            foreach (int s in Sides) EndBoard(b, s * l * 0.36f, w * 0.62f, top - 0.11f, WoodM);
            b.Beam(V(-l * 0.36f, 0.18f, 0f), V(l * 0.36f, 0.18f, 0f), 0.11f, 0.14f, WoodD);
            if (color >= 0) using (b.Of(Finish.Cloth)) b.RoundBox(V(0f, top + 0.012f, 0f), V(l * 0.86f, 0.016f, 0.4f), 0.006f, Weave(color, 0), 1);
            // what is left of supper: mugs, bread, a candle in gold
            for (int k = 0; k < 4; k++)
            {
                float x = -l * 0.36f + 0.56f * k; int s = k % 2 == 0 ? -1 : 1;
                if ((k + seed) % 2 == 0) Mug(b, V(x, top, s * 0.3f), seed + k);
                else
                {
                    b.Lathe(V(x, top, s * 0.28f), Prof(0f, 0.01f, 0.15f, 0.01f, 0.19f, 0.035f, 0.17f, 0.04f, 0f, 0.025f), BronzeL, Fittings.Rich ? 14 : 8);
                    using (b.Of(Finish.Plain)) b.Lump(V(x, top + 0.08f, s * 0.28f), V(0.11f, 0.07f, 0.08f), k == 1 ? Loaf : Ham, seed + k, 1, 0.1f);
                }
            }
            Candles(b, V(0.12f, top, 0f));
        }

        static void Mug(MeshBuilder b, Vector3 p, int seed)
        {
            int n = Fittings.Rich ? 10 : 6;
            b.Lathe(p, Prof(0f, 0f, 0.07f, 0f, 0.075f, 0.03f, 0.06f, 0.16f, 0.068f, 0.18f, 0.055f, 0.18f, 0.05f, 0.15f, 0f, 0.15f), WoodL, n);
            b.Lathe(p, Prof(0.071f, 0.045f, 0.077f, 0.055f, 0.07f, 0.072f), Gold, n);
            using (b.Of(Finish.Plain)) b.Sphere(p + V(0f, 0.165f, 0f), 0.052f, Pillow, 4, 7);
            if (Fittings.Rich) { float a = H(seed, 3) * 6f; var d = V(Mathf.Cos(a), 0f, Mathf.Sin(a)); b.Tube(new[] { p + d * 0.068f + V(0f, 0.14f, 0f), p + d * 0.115f + V(0f, 0.125f, 0f), p + d * 0.115f + V(0f, 0.065f, 0f), p + d * 0.072f + V(0f, 0.05f, 0f) }, 0.011f, WoodL, 5); }
        }

        static void Candles(MeshBuilder b, Vector3 p)
        {
            b.Lathe(p, Prof(0.1f, 0f, 0.11f, 0.02f, 0.03f, 0.05f, 0.03f, 0.16f, 0.09f, 0.2f, 0.1f, 0.22f, 0f, 0.22f), Gold, Fittings.Rich ? 10 : 6);
            for (int k = -1; k <= 1; k++)
            {
                using (b.Of(Finish.Plain)) b.Cylinder(p + V(k * 0.055f, 0.21f, 0f), p + V(k * 0.055f, 0.34f + 0.03f * (k + 1), 0f), 0.02f, 0.02f, Cream, 6);
                b.Flames(p + V(k * 0.055f, 0.345f + 0.03f * (k + 1), 0f), 0.09f, 0.37f * (k + 2), () => b.Lump(p + V(k * 0.055f, 0.39f + 0.03f * (k + 1), 0f), V(0.018f, 0.045f, 0.018f), Flame, k + 2, 0, 0f));
            }
        }

        internal static void DwarfBench(MeshBuilder b, int color, int seed)
        {
            const float l = 2.1f;
            b.RoundBox(V(0f, 0.335f, 0f), V(l, 0.09f, 0.46f), 0.03f, WoodL, 2);
            foreach (int s in Sides) EndBoard(b, s * l * 0.36f, 0.4f, 0.29f, WoodM);
            b.Beam(V(-l * 0.36f, 0.15f, 0f), V(l * 0.36f, 0.15f, 0f), 0.08f, 0.09f, WoodD);
            if (color >= 0) using (b.Of(Finish.Cloth)) b.RoundBox(V(0f, 0.385f, 0f), V(l * 0.9f, 0.03f, 0.4f), 0.015f, Weave(color, 0), 1);
        }

        /// <summary>A broad low chair, a high back with cut corners and a rune on it.</summary>
        internal static void DwarfChair(MeshBuilder b, int color, int seed)
        {
            b.RoundBox(V(0f, 0.32f, 0f), V(0.72f, 0.1f, 0.62f), 0.03f, WoodM, 2);
            foreach (int sx in Sides) foreach (int sz in Sides) Plain(b, (sx * 0.27f - 0.06f, sx * 0.27f + 0.06f, sz * 0.22f - 0.06f, sz * 0.22f + 0.06f, 0f), (sx * 0.27f - 0.075f, sx * 0.27f + 0.075f, sz * 0.22f - 0.07f, sz * 0.22f + 0.07f, 0.29f), WoodD);
            Plate(b, Cut(0.76f, 0.84f, 0.2f, 0.34f), 0.22f, 0.32f, WoodM, true);
            Frame(b, Cut(0.58f, 0.68f, 0.15f, 0.37f), Cut(0.76f, 0.84f, 0.2f, 0.34f), 0.185f, 0.24f, WoodL, false, seed, 0f);
            RuneFlat(b, V(0f, 0.78f, 0.21f), 0.17f, RuneOf(seed * 7 + 3), false, 0.2f);
            using (b.Of(Finish.Cloth)) b.RoundBox(V(0f, 0.395f, -0.02f), V(0.56f, 0.07f, 0.5f), 0.032f, Weave(color, seed), 2);
            foreach (int s in Sides)
            {
                b.Box(V(s * 0.35f, 0.57f, -0.01f), V(0.1f, 0.07f, 0.52f), WoodL); b.Box(V(s * 0.35f, 0.45f, -0.2f), V(0.08f, 0.2f, 0.08f), WoodM);
                b.Sphere(V(s * 0.35f, 0.575f, -0.28f), 0.055f, Gold, 5, 8);
            }
        }

        internal static void DwarfStool(MeshBuilder b, int color, int seed)
        {
            b.Turned(Vector3.Zero, Prof(0.22f, 0f, 0.17f, 0.09f, 0.16f, 0.22f, 0.24f, 0.29f, 0.24f, 0.35f, 0f, 0.35f), WoodM, 8, 0.2f, 1);
            b.Lathe(V(0f, 0.17f, 0f), Prof(0.165f, -0.02f, 0.178f, -0.012f, 0.178f, 0.012f, 0.165f, 0.02f), BronzeL, Fittings.Rich ? 12 : 8);
            using (b.Of(Finish.Cloth)) b.Lathe(V(0f, 0.35f, 0f), Prof(0.2f, 0f, 0.205f, 0.03f, 0.14f, 0.058f, 0f, 0.062f), Weave(color, seed), Fittings.Rich ? 14 : 8);
        }

        /// <summary>A bed w wide: posts of stone with bronze caps, a headboard like a gate, a quilt in lozenges, a fur over its foot. The
        /// mattress lies where every bed's does (Seating.BedTop).</summary>
        internal static void DwarfBed(MeshBuilder b, int color, int seed, float w)
        {
            float zb = 1.5f - 0.14f, zf = -1.22f, len = zb - zf, zm = (zb + zf) / 2f;
            var q1 = Weave(color, seed);
            var q2 = color >= 0 ? Cream : Ochre;
            foreach (int s in Sides)
                foreach (var (z, h) in new[] { (zb - 0.14f, 1.45f), (zf + 0.1f, 0.82f) })
                {
                    float x = s * (w / 2f + 0.05f);
                    b.Turned(V(x, 0f, z), Prof(0.17f, 0f, 0.17f, 0.12f, 0.12f, 0.18f, 0.11f, h - 0.2f, 0.17f, h - 0.14f, 0.17f, h - 0.05f), Ash, 4, 0f, 5);
                    b.Turned(V(x, h - 0.05f, z), Prof(0.16f, 0f, 0.13f, 0.07f, 0f, 0.17f), BronzeL, 4, 0f, 5);
                }
            b.Box(V(0f, 0.3f, zm), V(w - 0.012f, 0.26f, len - 0.2f), WoodM);
            if (Fittings.Rich) for (int k = 0; k < (w > 1.5f ? 3 : 1); k++) Gem(b, V((k - (w > 1.5f ? 1 : 0)) * w * 0.3f, 0.3f, zf + 0.1f), 0.1f, 0.08f, 0.03f, BronzeL);
            float hh = 1.36f, hc = Mathf.Min(0.42f, w * 0.22f);
            Plate(b, Cut(w, hh, hc), zb - 0.16f, zb - 0.03f, WoodM, true);
            Frame(b, Cut(w - 0.26f, hh - 0.18f, hc * 0.85f), Cut(w, hh, hc), zb - 0.22f, zb - 0.1f, WoodL, false, seed, 0f);
            HammerSign(b, V(0f, 1.05f, zb - 0.17f), 0.17f);
            using (b.Of(Finish.Cloth))
            {
                b.RoundBox(V(0f, 0.53f, zm), V(w * 0.95f, 0.26f, len - 0.28f), 0.09f, Cream, 3);
                foreach (int s in w > 1.5f ? Sides : new[] { 0 }) b.RoundBox(V(s * w * 0.24f, 0.72f, zb - 0.42f), V(w > 1.5f ? w * 0.4f : w * 0.72f, 0.17f, 0.4f), 0.08f, Pillow, 3);
                // the quilt: lozenges, hanging over the sides and the foot
                int n = Fittings.Rich ? Mathf.RoundToInt(w / 0.24f) : Mathf.RoundToInt(w / 0.5f), m = Fittings.Rich ? 8 : 4;
                float z0 = zf + 0.05f, z1 = zb - 0.72f;
                Vector3 F(int i, int j) => V((i / (float)n - 0.5f) * (w + 0.1f), 0.68f + 0.018f * Mathf.Sin(i * 1.9f) * Mathf.Sin(j * 1.4f) - (i == 0 || i == n ? 0.22f : 0f) - (j == 0 ? 0.2f : 0f), z0 + (z1 - z0) * j / m);
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < m; j++)
                        Quad(b, F(i, j), F(i + 1, j), F(i + 1, j + 1), F(i, j + 1), (i + j) % 2 == 0 ? ((i - j) % 4 == 0 ? q1.Darkened(0.2f) : q1) : ((i - j + 40) % 4 == 1 ? Cream : q2), V(0f, 0.2f, zm));
            }
            Fur(b, V(0f, 0.71f, zf + 0.48f), w * 0.98f, 0.62f, seed);
        }

        static void Fur(MeshBuilder b, Vector3 p, float w, float d, int seed)
        {
            using var _ = b.Of(Finish.Fur);
            int n = Fittings.Rich ? (int)(w / 0.15f) : (int)(w / 0.34f), m = Fittings.Rich ? 4 : 2;
            for (int j = 0; j < m; j++)
                for (int i = 0; i < n; i++)
                    b.Lump(p + V(-w / 2f + w * (i + 0.5f) / n, 0.02f * H(seed + i, j), -d / 2f + d * (j + 0.5f) / m), V(w / n * 0.75f, 0.05f, d / m * 0.75f), Shade(FurC, (H(seed + j, i) - 0.5f) * 0.25f), seed + i * 5 + j, 0, 0.3f);
        }

        static void HammerSign(MeshBuilder b, Vector3 c, float r)
        {
            b.Box(c + V(0f, -r * 0.25f, -0.02f), V(r * 0.24f, r * 1.4f, 0.04f), BronzeL);
            b.Box(c + V(0f, r * 0.55f, -0.03f), V(r * 1.15f, r * 0.5f, 0.06f), Gold);
        }

        internal static void DwarfChest(MeshBuilder b, int color, int seed)
        {
            const float w = 1.05f;
            using var _ = b.PushXf(V(0f, 0f, Back - 0.33f));
            var wood = color >= 0 ? Weave(color, 0).Lerp(WoodM, 0.4f) : WoodM;
            b.Box(V(0f, 0.24f, 0f), V(w, 0.42f, 0.62f), wood);
            using (b.PushXf(Vector3.Zero, 90f)) Plate(b, new Vector2[] { new(-0.33f, 0.45f), new(-0.33f, 0.58f), new(-0.17f, 0.72f), new(0.17f, 0.72f), new(0.33f, 0.58f), new(0.33f, 0.45f) }, -w / 2f - 0.02f, w / 2f + 0.02f, wood.Lightened(0.12f), true);
            foreach (float x in new[] { -w * 0.38f, 0f, w * 0.38f })
            {
                b.Box(V(x, 0.24f, -0.32f), V(0.09f, 0.44f, 0.03f), Bronze);
                b.Beam(V(x, 0.45f, -0.345f), V(x, 0.59f, -0.345f), 0.09f, 0.03f, Bronze); b.Beam(V(x, 0.58f, -0.345f), V(x, 0.735f, -0.18f), 0.09f, 0.03f, Bronze);
                b.Box(V(x, 0.732f, 0f), V(0.09f, 0.025f, 0.36f), Bronze);
            }
            b.Box(V(0f, 0.44f, -0.355f), V(0.2f, 0.2f, 0.06f), Gold);
            b.Box(V(0f, 0.42f, -0.39f), V(0.035f, 0.07f, 0.02f), Coal);
            foreach (int s in Sides) b.Box(V(s * w * 0.44f, 0.05f, 0f), V(0.12f, 0.1f, 0.66f), BronzeD);
        }

        /// <summary>A niche of shelves with cut corners: books, crocks and cheeses, or ingots.</summary>
        internal static void DwarfShelf(MeshBuilder b, int color, int seed, string what)
        {
            const float w = 1.3f, h = 2.0f;
            using var _ = b.PushXf(V(0f, 0f, Back - 0.2f));
            Plate(b, Cut(w, h, 0.28f), 0.14f, 0.2f, WoodD);
            Frame(b, Cut(w - 0.16f, h - 0.1f, 0.24f), Cut(w, h, 0.28f), -0.18f, 0.18f, color >= 0 ? Weave(color, 0).Lerp(WoodM, 0.4f) : WoodM, false, 0, 0f);
            for (int k = 0; k < 4; k++)
            {
                float y = 0.08f + 0.47f * k, lim = k < 3 ? 0.36f : 0.24f, in_ = k == 3 ? 0.14f : 0f;
                b.Box(V(0f, y, 0f), V(w - 0.14f, 0.055f, 0.33f), WoodL);
                float x = -w / 2f + 0.14f + in_, end = w / 2f - 0.14f - in_;
                y += 0.028f;
                for (int q = 0; x < end; q++)
                {
                    float r = H(seed * 3 + k, q);
                    if (what == "books")
                    {
                        float ww = (0.05f + 0.05f * r) * (Fittings.Rich ? 1f : 2.2f), bh = lim * (0.7f + 0.3f * H(seed + k, q + 9));
                        if (x + ww > end) break;
                        if (r > 0.12f) using (b.Of(Finish.Leather)) { var c = new[] { RedC, TealC, Ochre, Plum, GreenC }[(int)(r * 97) % 5]; b.Box(V(x + ww / 2f, y + bh / 2f, -0.02f), V(ww, bh, 0.2f), c); if (Fittings.Rich) b.Box(V(x + ww / 2f, y + bh * 0.75f, -0.123f), V(ww * 0.96f, 0.02f, 0.008f), Gold); }
                        x += ww + 0.012f;
                    }
                    else if (what == "ingots")
                    {
                        if (x + 0.2f > end) break;
                        var c = new[] { Gold, Palette.Iron.Lightened(0.35f), BronzeL }[(int)(r * 31) % 3];
                        for (int i = 0; i < (k == 3 ? 2 : 3); i++) Plain(b, (x + 0.02f * (i % 2), x + 0.18f + 0.02f * (i % 2), -0.13f, 0.11f, y + 0.075f * i), (x + 0.025f + 0.02f * (i % 2), x + 0.155f + 0.02f * (i % 2), -0.105f, 0.085f, y + 0.07f + 0.075f * i), c);
                        x += 0.26f;
                    }
                    else
                    {
                        if (x + 0.2f > end) break;
                        int n = Fittings.Rich ? 10 : 6; var at = V(x + 0.1f, y, 0f);
                        if (r > 0.7f && k < 3) using (b.Of(Finish.Plain)) b.Cylinder(at, at + V(0f, 0.12f, 0f), 0.12f, 0.12f, Palette.Hex("#e8b84a"), n);
                        else using (b.Of(Finish.Clay)) { float s = k == 3 ? 0.85f : 1.2f; b.Lathe(at, Prof(0f, 0f, 0.06f * s, 0f, 0.09f * s, 0.08f * s, 0.08f * s, 0.17f * s, 0.05f * s, 0.21f * s, 0.06f * s, 0.24f * s, 0f, 0.24f * s), new[] { Palette.Hex("#b5643c"), Cream, TealC, Ochre }[(int)(r * 53) % 4], n); }
                        x += 0.25f;
                    }
                }
            }
        }

        /// <summary>Two axes and a shield on the wall.</summary>
        internal static void DwarfRack(MeshBuilder b, int color, int seed)
        {
            using var _ = b.PushXf(new Transform3D(Basis.FromScale(V(0.84f, 0.95f, 0.9f)), V(0f, 0.02f, Back - 0.14f)));
            foreach (float y in new[] { 0.7f, 1.5f }) b.Box(V(0f, y, 0.12f), V(1.7f, 0.12f, 0.1f), WoodD);
            Vector2[] blade = { new(0f, 1.62f), new(0.12f, 1.66f), new(0.32f, 1.86f), new(0.36f, 1.6f), new(0.3f, 1.34f), new(0.12f, 1.5f), new(0f, 1.5f) };
            foreach (int s in Sides)
            {
                float x = s * 0.6f;
                b.Cylinder(V(x, 0.35f, 0f), V(x, 1.95f, 0f), 0.028f, 0.028f, WoodL, 7); b.Sphere(V(x, 1.97f, 0f), 0.045f, Gold, 4, 7);
                foreach (int q in Sides)
                {
                    // (in two convex pieces)
                    Vector2 P(int i) => new(x + q * blade[i].X, blade[i].Y);
                    Plate(b, new[] { P(0), P(1), P(5), P(6) }, -0.034f, 0.034f, Palette.Iron.Lightened(0.35f), true);
                    Plate(b, new[] { P(1), P(2), P(3), P(4), P(5) }, -0.02f, 0.02f, Palette.Iron.Lightened(0.45f), true);
                }
            }
            int n = Fittings.Rich ? 16 : 9;
            using var __ = b.PushXf(new Transform3D(new Basis(Vector3.Right, -Mathf.Pi / 2f), V(0f, 1.15f, 0.02f)));
            using (b.Of(Finish.Gloss)) b.Lathe(Vector3.Zero, Prof(0.42f, 0f, 0.44f, 0.03f, 0.38f, 0.06f, 0.12f, 0.1f), Weave(color, seed), n);
            b.Lathe(Vector3.Zero, Prof(0.45f, 0f, 0.455f, 0.05f, 0.4f, 0.05f), Gold, n); b.Lathe(Vector3.Zero, Prof(0.14f, 0.09f, 0.13f, 0.14f, 0f, 0.19f), Gold, n);
        }

        internal static void DwarfRug(MeshBuilder b, int color, int seed)
        {
            const float w = 2.7f, d = 2.5f;
            var c1 = Weave(color, seed);
            var c2 = Ochre;
            int n = Fittings.Rich ? 18 : 10, m = Fittings.Rich ? 16 : 10;
            Color At_(int i, int j)
            {
                int e = Math.Min(Math.Min(i, n - 1 - i), Math.Min(j, m - 1 - j));
                if (e == 0) return c1.Darkened(0.25f);
                if (e == 1) return (i + j) % 2 == 0 ? c2 : c1;
                return ((int)(Mathf.Abs(i - (n - 1) / 2f) + Mathf.Abs(j - (m - 1) / 2f)) % 6) switch { 0 or 1 => c1, 2 => c2, 3 => Cream, _ => c1.Darkened(0.35f) };
            }
            using var _ = b.Of(Finish.Cloth);
            const float y = 0.022f;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                {
                    float x0 = -w / 2f + w * i / n, x1 = -w / 2f + w * (i + 1) / n, z0 = -d / 2f + d * j / m, z1 = -d / 2f + d * (j + 1) / m;
                    b.Quad(V(x0, y, z0), V(x1, y, z0), V(x1, y, z1), V(x0, y, z1), At_(i, j), Vector3.Up);
                }
            if (Fittings.Rich) for (int k = 0; k <= 26; k++) foreach (int s in Sides) b.Box(V(-w / 2f + w * k / 26f, 0.014f, s * (d / 2f + 0.05f)), V(0.03f, 0.014f, 0.1f), Cream);
        }

        /// <summary>The heart of a home: a fire in a cut-cornered mouth between two squat pillars, a hood of bronze up to the ceiling.</summary>
        internal static void DwarfHearth(MeshBuilder b, int color, int seed)
        {
            using var _ = b.PushXf(new Transform3D(Basis.FromScale(V(0.82f, 0.94f, 0.9f)), V(0f, 0f, Back - 0.27f)));
            Frame(b, Cut(1.5f, 1.25f, 0.4f), Cut(2.3f, 1.7f, 0.62f), -0.28f, 0.3f, AshL, false, 4);
            Plate(b, Cut(1.5f, 1.25f, 0.4f), 0.2f, 0.3f, Coal);
            foreach (int s in Sides) Pilaster(b, s * 1.3f, 0f, 0.25f, 0.42f, 1.95f, 3 + s);
            b.Box(V(0f, 1.98f, -0.08f), V(3.3f, 0.18f, 0.76f), Ash); b.Box(V(0f, 2.1f, -0.1f), V(3.4f, 0.07f, 0.86f), AshL);
            Frieze(b, -0.95f, 0.95f, 1.54f, -0.24f, 4, 0.24f, true);
            Plain(b, (-1.1f, 1.1f, -0.4f, 0.3f, 2.13f), (-0.55f, 0.55f, -0.12f, 0.3f, 2.9f), Bronze);
            Gem(b, V(0f, 2.42f, -0.29f), 0.2f, 0.18f, 0.08f, Gold);
            if (Fittings.Rich) foreach (int s in Sides) b.Beam(V(s * 1.09f, 2.14f, -0.39f), V(s * 0.55f, 2.89f, -0.12f), 0.05f, 0.05f, BronzeL);
            b.Box(V(0f, 0.05f, -0.36f), V(2.5f, 0.1f, 0.6f), AshD);
            for (int k = 0; k < 4; k++) b.Cylinder(V(-0.45f, 0.16f + 0.13f * (k / 2), -0.05f + 0.16f * (k % 2)), V(0.45f, 0.18f + 0.13f * (k / 2), -0.02f + 0.16f * (k % 2)), 0.075f, 0.07f, WoodD, 7);
            PropMeshes.Flame(b, V(-0.24f, 0.26f, 0.02f), 1.15f); PropMeshes.Flame(b, V(0.05f, 0.28f, 0.04f), 1.7f); PropMeshes.Flame(b, V(0.32f, 0.26f, 0.02f), 1.05f);
            // on the mantel: a mug, a crystal, a stone head of somebody's grandfather
            if (!Fittings.Rich) return;
            Mug(b, V(-1.05f, 2.135f, -0.3f), seed); Crystal(b, V(1.05f, 2.13f, -0.25f), 0.26f, 0.05f, seed, 3);
        }

        internal static void DwarfStove(MeshBuilder b, int color, int seed)
        {
            using var _ = b.PushXf(V(0f, 0f, Back - 0.42f));
            Stonework(b, 1.7f, 0.84f, 0.82f, seed);
            b.Box(V(0f, 0.865f, 0f), V(1.8f, 0.09f, 0.9f), Palette.Iron.Lightened(0.08f));
            Frame(b, Cut(0.6f, 0.45f, 0.14f, 0.18f), Cut(0.8f, 0.56f, 0.2f, 0.16f), -0.47f, -0.4f, Bronze, true, 0, 0f);
            void Coals(Color c) => Plate(b, Cut(0.6f, 0.45f, 0.14f, 0.18f), -0.435f, -0.4f, c);
            if (b.Dark) Coals(PropMeshes.Soot);
            else
            {
                b.Flames(V(0f, 0.2f, -0.43f), 0f, 0.2f, () => Coals(PropMeshes.Ember));
                // (flames that lie against the glow, behind the grate)
                for (int k = 0; k < 4; k++)
                {
                    float x = -0.18f + 0.12f * k, h = 0.2f + 0.1f * H(seed + 7, k);
                    b.Flames(V(x, 0.24f, 0f), h, H(seed, k), () => b.Fan(PropMeshes.FlameY, V(0f, 0f, -1f), [V(x - 0.045f, 0.24f, -0.442f), V(x + 0.045f, 0.24f, -0.442f), V(x + 0.03f, 0.24f + h * 0.55f, -0.442f), V(x, 0.24f + h, -0.442f), V(x - 0.03f, 0.24f + h * 0.55f, -0.442f)]), flat: true);
                }
            }
            for (int k = -2; k <= 2 && Fittings.Rich; k++) b.Box(V(k * 0.12f, 0.4f, -0.455f), V(0.025f, 0.44f, 0.025f), Palette.Iron);
            int n = Fittings.Rich ? 12 : 8;
            foreach (var (x, c) in new[] { (-0.42f, BronzeL), (0.28f, Palette.Iron) })
            {
                b.Lathe(V(x, 0.91f, -0.02f), Prof(0f, 0f, 0.15f, 0f, 0.2f, 0.08f, 0.2f, 0.22f, 0.17f, 0.25f, 0.15f, 0.24f, 0.14f, 0.2f), c, n);
                using (b.Of(Finish.Wet)) b.Cylinder(V(x, 1.09f, -0.02f), V(x, 1.115f, -0.02f), 0.145f, 0.145f, x < 0f ? Palette.Hex("#d0713a") : Palette.Hex("#8a9c4c"), n);
            }
            b.Beam(V(-0.4f, 1.1f, -0.02f), V(-0.24f, 1.46f, 0.06f), 0.03f, 0.03f, WoodL);
            for (int k = 0; k < 3; k++) b.Turned(V(0.66f, 0.9f + 0.62f * k, 0.22f), Prof(0.13f, 0f, 0.13f, 0.54f, 0.17f, 0.56f, 0.17f, 0.62f), BronzeD, 6, 0f, k);
        }

        /// <summary>A block of dressed stone, w by d, h high, drawing in a little.</summary>
        static void Stonework(MeshBuilder b, float w, float d, float h, int seed)
        {
            float x0 = w / 2f, z0 = d / 2f, x1 = x0 - 0.05f, z1 = z0 - 0.03f;
            var mid = V(0f, h / 2f, 0f);
            Blocks(b, V(-x0, 0f, -z0), V(x0, 0f, -z0), V(x1, h, -z1), V(-x1, h, -z1), Ash, seed, mid, 0.29f, 0.5f);
            foreach (int s in Sides) Blocks(b, V(s * x0, 0f, -z0), V(s * x0, 0f, z0), V(s * x1, h, z0), V(s * x1, h, -z1), Ash, seed + 7 + s, mid, 0.29f, 0.5f);
            b.Quad(V(-x0, 0f, z0), V(x0, 0f, z0), V(x1, h, z0), V(-x1, h, z0), AshD, Vector3.Back);
        }

        internal static void DwarfCounter(MeshBuilder b, int color, int seed)
        {
            Stonework(b, 2.5f, 0.78f, 0.84f, seed);
            if (Fittings.Rich) { Frieze(b, -1.1f, 1.1f, 0.5f, -0.36f, seed, 0.24f); using (b.PushXf(Vector3.Zero, 180f)) Gem(b, V(0f, 0.45f, -0.39f), 0.3f, 0.2f, 0.05f, BronzeL); }
            b.RoundBox(V(0f, 0.9f, 0f), V(2.75f, 0.11f, 0.98f), 0.035f, WoodL, 2);
            foreach (int s in Sides) b.Box(V(0f, 0.957f, s * 0.42f), V(2.6f, 0.012f, 0.035f), Gold);
            Mug(b, V(-0.95f, 0.955f, -0.12f), seed); Mug(b, V(-0.7f, 0.955f, 0.1f), seed + 1);
            // a pair of scales, a sack of coin
            b.Lathe(V(0.6f, 0.955f, 0f), Prof(0.14f, 0f, 0.13f, 0.03f, 0.03f, 0.06f, 0.022f, 0.42f, 0f, 0.46f), Gold, Fittings.Rich ? 10 : 6);
            b.Beam(V(0.3f, 1.36f, 0f), V(0.9f, 1.32f, 0f), 0.025f, 0.025f, BronzeL);
            foreach (var (x, y) in new[] { (0.31f, 1.35f), (0.89f, 1.31f) }) { b.Lathe(V(x, y - 0.24f, 0f), Prof(0f, 0f, 0.08f, 0.01f, 0.12f, 0.045f, 0.11f, 0.045f, 0f, 0.02f), BronzeL, 9); if (Fittings.Rich) for (int k = 0; k < 3; k++) b.Beam(V(x, y, 0f), V(x + 0.11f * Mathf.Cos(k * 2.1f), y - 0.2f, 0.11f * Mathf.Sin(k * 2.1f)), 0.008f, 0.008f, Gold); }
            using (b.Of(Finish.Cloth)) b.Turned(V(0.02f, 0.955f, 0.14f), Prof(0.1f, 0f, 0.14f, 0.06f, 0.12f, 0.15f, 0.045f, 0.2f, 0.08f, 0.26f), Weave(color, seed), 8, 0.6f, seed);
        }

        /// <summary>Great kegs on their sides in a rack, a tap and a rune on each, one more on top of two.</summary>
        internal static void DwarfKegs(MeshBuilder b, int color, int seed)
        {
            using var _ = b.PushXf(V(0f, 0f, Back - 0.55f));
            int n = Fittings.Rich ? 18 : 10;
            void Keg(float x, float y, float r, float l, int k)
            {
                using (b.PushXf(new Transform3D(new Basis(Vector3.Right, -Mathf.Pi / 2f), V(x, y, 0f))))
                {
                    var w = Shade(color >= 0 ? Weave(color, 0).Lerp(WoodM, 0.4f) : WoodM, 0.16f * (H(k, seed) - 0.5f));
                    b.Lathe(Vector3.Zero, Prof(r * 0.9f, -l / 2f, r, -l * 0.15f, r, l * 0.15f, r * 0.9f, l / 2f, r * 0.8f, l / 2f, r * 0.79f, l / 2f - 0.05f, 0f, l / 2f - 0.05f), w, n);
                    foreach (var (y0, q) in new[] { (l * 0.4f, 0.945f), (l * 0.18f, 1.0f), (-l * 0.18f, 1.0f) }) b.Lathe(Vector3.Zero, Prof(r * q, y0 - 0.04f, r * q + 0.02f, y0 - 0.035f, r * q + 0.02f, y0 + 0.035f, r * q, y0 + 0.04f), Bronze, n);
                }
                float f = -l / 2f + 0.05f;
                RuneFlat(b, V(x, y + r * 0.22f, f - 0.008f), r * 0.3f, RuneOf(k * 5 + seed), false, 0.18f);
                b.Cylinder(V(x, y - r * 0.5f, f), V(x, y - r * 0.5f, f - 0.17f), 0.035f, 0.03f, Gold, 7); b.Cylinder(V(x, y - r * 0.5f, f - 0.14f), V(x, y - r * 0.5f - 0.1f, f - 0.14f), 0.022f, 0.022f, Gold, 6);
                b.Box(V(x, y - r * 0.5f + 0.06f, f - 0.1f), V(0.1f, 0.03f, 0.03f), Gold);
            }
            const float R = 0.52f;
            Keg(-0.62f, 0.74f, R, 1.05f, 1); Keg(0.62f, 0.74f, R, 1.05f, 2); Keg(0f, 1.6f, R * 0.94f, 0.98f, 3);
            foreach (float z in new[] { -0.33f, 0.33f }) { b.Beam(V(-1.25f, 0.12f, z), V(1.25f, 0.12f, z), 0.16f, 0.2f, WoodD); foreach (int s in Sides) b.Beam(V(s * 1.25f, 0.1f, z), V(s * 1.1f, 0.6f, z), 0.12f, 0.12f, WoodD); }
        }

        internal static void DwarfAnvil(MeshBuilder b, int color, int seed)
        {
            var iron = Palette.Iron;
            b.Turned(Vector3.Zero, Prof(0.36f, 0f, 0.33f, 0.1f, 0.33f, 0.42f, 0.35f, 0.46f, 0f, 0.46f), WoodD, 9, 0.2f, 2);
            b.Lathe(V(0f, 0.34f, 0f), Prof(0.33f, -0.03f, 0.35f, -0.02f, 0.35f, 0.02f, 0.33f, 0.03f), iron, 12);
            Plain(b, (-0.24f, 0.24f, -0.16f, 0.16f, 0.46f), (-0.13f, 0.13f, -0.1f, 0.1f, 0.62f), iron); Plain(b, (-0.13f, 0.13f, -0.1f, 0.1f, 0.62f), (-0.32f, 0.3f, -0.15f, 0.15f, 0.74f), iron);
            b.Box(V(-0.01f, 0.8f, 0f), V(0.62f, 0.13f, 0.31f), iron.Lightened(0.15f)); b.Cylinder(V(0.28f, 0.8f, 0f), V(0.62f, 0.84f, 0f), 0.12f, 0.02f, iron.Lightened(0.12f), 9);
            On(b, Mat.NightGlow, () => b.Box(V(-0.12f, 0.885f, 0.02f), V(0.36f, 0.035f, 0.07f), PropMeshes.Ember));
            // the hammer left on it
            b.Beam(V(0.02f, 0.9f, -0.1f), V(0.4f, 0.9f, -0.22f), 0.035f, 0.035f, WoodL); b.Box(V(0.02f, 0.92f, -0.1f), V(0.12f, 0.12f, 0.22f), iron.Lightened(0.2f));
        }

        internal static void DwarfForge(MeshBuilder b, int color, int seed)
        {
            using var _ = b.PushXf(new Transform3D(Basis.FromScale(V(0.92f, 1f, 1f)), V(0.24f, 0f, Back - 0.6f)));
            Stonework(b, 1.9f, 1.1f, 0.82f, seed + 5);
            b.Box(V(0f, 0.86f, 0f), V(1.95f, 0.1f, 1.15f), AshL); b.Box(V(0f, 0.92f, 0.02f), V(1.3f, 0.06f, 0.72f), Coal);
            int n = Fittings.Rich ? 18 : 7;
            for (int k = 0; k < n; k++)
            {
                var p = V((H(k, 1) - 0.5f) * 1.1f, 0.96f, (H(k, 5) - 0.5f) * 0.6f);
                if (k % 3 == 0 && !b.Dark) b.Flames(p, 0f, H(k, 3), () => b.Lump(p, 0.1f, PropMeshes.Ember, k, 0, 0.2f));
                else b.Lump(p, 0.1f, Coal.Lightened(0.05f), k, 0, 0.2f);
            }
            PropMeshes.Flame(b, V(-0.3f, 0.97f, 0.05f), 0.8f); PropMeshes.Flame(b, V(0.1f, 0.97f, 0.08f), 1.1f); PropMeshes.Flame(b, V(0.4f, 0.97f, 0.05f), 0.7f);
            Plain(b, (-0.9f, 0.9f, -0.42f, 0.58f, 1.72f), (-0.34f, 0.34f, 0.05f, 0.58f, 2.4f), Bronze); b.Box(V(0f, 1.7f, 0.08f), V(1.9f, 0.13f, 1.06f), BronzeL);
            for (int k = 0; k < 9 && Fittings.Rich; k++) b.Sphere(V(-0.8f + 0.2f * k, 1.7f, -0.46f), 0.03f, Gold, 4, 6);
            b.Box(V(0f, 2.6f, 0.32f), V(0.6f, 0.42f, 0.52f), BronzeD);
            foreach (int s in Sides) b.Beam(V(s * 0.86f, 0.9f, 0.48f), V(s * 0.86f, 1.7f, 0.48f), 0.1f, 0.1f, Palette.Iron);
            using var __ = b.PushXf(V(-1.32f, 0f, 0.05f));
            b.Box(V(0f, 0.35f, 0f), V(0.12f, 0.7f, 0.56f), WoodD);
            using (b.Of(Finish.Leather)) b.Lathe(V(0f, 0.82f, 0f), Prof(0f, -0.14f, 0.3f, -0.14f, 0.32f, -0.1f, 0.27f, -0.06f, 0.32f, -0.02f, 0.27f, 0.03f, 0.3f, 0.08f, 0.27f, 0.12f, 0f, 0.13f), LeatherC, Fittings.Rich ? 14 : 8);
            b.Box(V(0f, 0.97f, 0f), V(0.6f, 0.04f, 0.62f), WoodL); b.Cylinder(V(0.26f, 0.8f, 0f), V(0.5f, 0.86f, 0f), 0.07f, 0.04f, Bronze, 8);
        }

        internal static void DwarfHams(MeshBuilder b, int color, int seed)
        {
            using var _ = b.PushXf(V(0f, 0f, Back - 0.24f));
            b.Beam(V(-0.6f, 2.35f, 0f), V(0.6f, 2.35f, 0f), 0.06f, 0.06f, Palette.Iron);
            foreach (int s in Sides) b.Beam(V(s * 0.6f, 2.35f, 0f), V(s * 0.6f, 2.35f, 0.24f), 0.06f, 0.06f, Palette.Iron);
            for (int k = 0; k < 4; k++)
            {
                float x = -0.6f + 1.2f * (k + 0.5f) / 4f;
                b.Cylinder(V(x, 2.35f, 0f), V(x, 2.12f, 0f), 0.01f, 0.01f, Cream, 4);
                using (b.Of(Finish.Plain))
                    if (k == 2) for (int q = 0; q < 5; q++) b.Lump(V(x + 0.03f * (q % 2 - 0.5f), 2.1f - 0.085f * q, 0.02f * (q % 2)), 0.055f, Pillow, q, 0, 0.1f);     // (a string of garlic)
                    else b.Ellipsoid(V(x, 1.95f, 0f), V(0.09f, 0.2f, 0.09f), k % 2 == 1 ? Ham : Loaf, 6, 9);
            }
        }

        internal static void CrystalLamp(MeshBuilder b, int color, int seed)
        {
            b.Turned(Vector3.Zero, Prof(0.22f, 0f, 0.22f, 0.08f, 0.1f, 0.16f, 0.07f, 0.44f, 0.11f, 0.5f, 0.07f, 0.56f, 0.06f, 0.78f, 0.12f, 0.84f, 0.2f, 0.96f, 0.2f, 1.02f, 0f, 0.98f), color >= 0 ? Weave(color, 0) : Bronze, 7, 0f, 2);
            Crystal(b, V(0f, 0.96f, 0f), 0.42f, 0.08f, seed + 4);
        }

        internal static void ClanBanner(MeshBuilder b, int color, int seed)
        {
            using var _ = b.PushXf(V(0f, 0f, Back + 0.05f));
            var c = Weave(color, seed + 1);
            Banner(b, 0f, 2.45f, 0f, 0.8f, 1.7f, c, Ochre, seed % 3 == 0 ? null : RuneOf(seed * 5), seed);
        }

        internal static void GoldHeap(MeshBuilder b, int color, int seed)
        {
            int n = Fittings.Rich ? 46 : 16;
            b.Lump(V(0f, 0.04f, 0f), V(0.56f, 0.3f, 0.5f), Gold.Darkened(0.12f), seed, 1, 0.14f);
            for (int k = 0; k < n; k++)
            {
                float a = H(seed, k) * Mathf.Tau, d = 0.56f * Mathf.Sqrt(H(seed + 1, k)), y = 0.31f * Mathf.Sqrt(Mathf.Max(0f, 1f - d * d / 0.36f));
                var p = V(Mathf.Cos(a) * d, y + 0.015f, Mathf.Sin(a) * d * 0.9f);
                using var _ = b.PushXf(new Transform3D(new Basis(V(Mathf.Sin(a), 0f, -Mathf.Cos(a)), -d * 1.1f - 0.3f * H(seed + 2, k)), p));
                b.Cylinder(Vector3.Zero, V(0f, 0.018f, 0f), 0.06f, 0.06f, k % 5 == 0 ? BronzeL : Gold, 7);
            }
            b.Lathe(V(0.16f, 0.27f, -0.12f), Prof(0.08f, 0f, 0.02f, 0.04f, 0.02f, 0.12f, 0.08f, 0.18f, 0.1f, 0.28f, 0.085f, 0.28f, 0f, 0.2f), Gold.Lightened(0.1f), Fittings.Rich ? 10 : 6);
            foreach (var (x, z, c) in new[] { (-0.22f, -0.16f, Cry), (0.02f, 0.24f, RedC), (-0.05f, -0.3f, Plum), (0.33f, 0.12f, GreenC) })
                using (b.Of(Finish.Glass)) b.Turned(V(x, 0.27f, z), Prof(0f, 0f, 0.055f, 0.045f, 0.035f, 0.08f, 0f, 0.085f), c.Lightened(0.15f), 6, 0f, seed);
        }

        internal static void OreCart(MeshBuilder b, int color, int seed)
        {
            using var _ = b.PushXf(new Transform3D(Basis.FromScale(Vector3.One * 0.84f), Vector3.Zero));
            MineCart(b, seed);
        }

        internal static void MushroomTub(MeshBuilder b, int color, int seed) => Tub(b, Vector3.Zero, 1f, seed);
    }
}
