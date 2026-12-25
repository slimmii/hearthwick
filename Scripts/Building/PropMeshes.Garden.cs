// What grows and stands in a garden (sketched in tools/blender_sketch/yardlook.py, the trees in treelook.py): beds in a woven
// edging, bushes, hedges and fruit trees with all their leaves (NatureMeshes.Leaves.cs), rows of vegetables, a pond with a
// frog on a lily, an arch under roses, a skep of coiled straw, a scarecrow. Where shapes are plain
// (GraphicsPreset.PlainShapes) the leaves are lumps and the small things are left out. The picket fence and the hedge's
// plain run, which also stand in the world by the thousand, are in PropMeshes.cs.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using NM = Hearthwick.World.NatureMeshes;

namespace Hearthwick.Building
{
    public static partial class PropMeshes
    {
        internal static readonly Color BarkDk = Palette.Hex("#6b4a34"), Withy = Palette.Hex("#a8794c"), MossG = Palette.Hex("#6f9550");

        /// <summary>The leaf shades of a crown of the colour c.</summary>
        internal static Func<float, Color> LeafOf(Color c) => v => new Color(Mathf.Min(1f, c.R * v * 1.06f), Mathf.Min(1f, c.G * v * 1.06f), Mathf.Min(1f, c.B * v * 1.06f));

        /// <summary>A crown or a shrub of lumps (middle, half extents) under leaves; lumps of one shade each where shapes are plain.</summary>
        internal static void Leafage(MeshBuilder b, (Vector3 C, Vector3 R, float V)[] lumps, Color c, int seed, float size = 0.26f, float slim = 0.44f)
        {
            // (as many sprigs as it takes to cover it)
            if (InSnow) for (int i = 0; i < lumps.Length; i++) { var (o, r, _) = lumps[i]; SnowOn(b, o + Y * (r.Y * 0.8f), r.X * 0.78f, r.Z * 0.78f, r.Y * 0.36f, seed + i); }
            if (Rich) { NM.Foliated(b, lumps, LeafOf(c), seed, 8.4f / (size * size), size, 0.15f, slim); return; }
            for (int i = 0; i < lumps.Length; i++) b.Lump(lumps[i].C, lumps[i].R, c.Lerp(c.Darkened(0.25f), 1f - lumps[i].V), seed * 31 + i, 0, 0.17f);
        }

        /// <summary>A place on the outside of the lumps, and the way it looks (for fruit and blossoms).</summary>
        internal static (Vector3 P, Vector3 N) OnLumps((Vector3 C, Vector3 R, float V)[] lumps, Random rnd, float minY, float outward = 1.04f)
        {
            for (int tries = 0; tries < 40; tries++)
            {
                int k = rnd.Next(lumps.Length); var (c, r, _) = lumps[k];
                float a = Rf(rnd, 0, Mathf.Tau), el = Rf(rnd, -0.5f, 1.0f);
                var d = V(Mathf.Cos(a) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(a) * Mathf.Cos(el)); var p = c + d * r * outward;
                if (p.Y < minY) continue;
                bool inside = false;
                for (int o = 0; o < lumps.Length && !inside; o++) inside = o != k && ((p - lumps[o].C) / lumps[o].R).Length() < 1f;
                if (!inside) return (p, (d / r).Normalized());
            }
            return (lumps[0].C + Y * lumps[0].R.Y, Y);
        }

        /// <summary>A garden rose looking along n: petals in three rounds.</summary>
        internal static void RoseHead(MeshBuilder b, Vector3 p, Vector3 n, float r, Color c, int seed)
        {
            if (InSnow) return;
            if (!Rich) { b.Lump(p, r * 0.7f, c, seed, -1, 0f); return; }
            BuildingMesher.Blossom(b, p, n, r, c.Darkened(0.08f), seed);
            BuildingMesher.Blossom(b, p + n * (r * 0.26f), n, r * 0.64f, c.Lightened(0.06f), seed + 1);
        }

        /// <summary>An apple hanging under p: its stalk, a leaf beside it.</summary>
        internal static void Hung(MeshBuilder b, Vector3 p, float r, Color c, int seed)
        {
            if (InSnow) return;
            if (!Rich) { b.Lump(p, r, c, seed, -1, 0f); return; }
            Fruit(b, p, r, Vary(c, seed, 1, 0.16f), seed);
            BuildingMesher.LeafOn(b, p + Y * (r * 0.95f), D(seed * 1.7f) - Y * 0.3f, Y, r * 1.3f, Palette.Leaf);
        }

        /// <summary>A stake from its foot to its sawn top.</summary>
        internal static void Stake(MeshBuilder b, Vector3 foot, Vector3 top, float r0, float r1, Color c, int sides, Color cut) => b.Limb(new[] { foot, top }, new[] { r0, r1 }, c, sides, capB: cut);

        /// <summary>One side of a woven edging, w long along x at z, on stakes k apart; h high.</summary>
        internal static void Wattle(MeshBuilder b, float w, float h, int k, int rows, int seed)
        {
            for (int i = 0; i < k; i++)
            {
                var q = V(-w * 0.5f + w * i / k, 0, 0);
                Stake(b, q, q + V(0.01f * (H(seed, i) - 0.5f), h * (1.1f + 0.25f * H(seed + 1, i)), 0), 0.026f, 0.021f, Vary(BarkDk, seed, i, 0.2f), 5, Palette.WoodLight);
            }
            int n = k * 2;
            for (int r = 0; r < rows; r++)
            {
                var path = new Vector3[n + 1]; float th = h / rows * 0.52f;
                for (int i = 0; i <= n; i++) path[i] = V(-w * 0.5f + w * i / n, h * (r + 0.5f) / rows + 0.006f * (H(seed + r, i) - 0.5f), ((i & 1) == 1 ? 0f : ((i / 2 + r) & 1) == 0 ? 0.034f : -0.034f));
                b.Sweep(path, Same(0.017f, n + 1), Same(th, n + 1), Vary(Withy, seed + 3, r, 0.26f), 5, roundCaps: false);
            }
        }

        internal static void Flowerbed(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            if (Rich) for (int i = 0; i < 4; i++) using (b.PushXf(new Transform3D(new Basis(Y, i * Mathf.Pi * 0.5f), Vector3.Zero))) using (b.PushXf(V(0, 0, -0.56f), 0f)) Wattle(b, 1.12f, 0.18f, 4, 3, seed + i);
            else foreach (float s in Sides) { b.Box(V(0, 0.09f, s * 0.56f), V(1.18f, 0.18f, 0.07f), Withy); b.Box(V(s * 0.56f, 0.088f, 0), V(0.07f, 0.176f, 1.1f), Withy); }
            b.Lump(V(0, 0.05f, 0), V(0.6f, 0.115f, 0.6f), Soil, seed + 4, N(1, 0), 0.05f, box: 0.85f);
            int n = N(18, 9);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.4f + seed, r = 0.43f * Mathf.Sqrt((i + 0.4f) / n);
                var c = color >= 0 ? Vary(Pick(color, Palette.Fabric[0]), seed, i, 0.3f) : FieldFlowers[(i * 5 + seed) % FieldFlowers.Length];
                Bloom(b, D(a) * r + Y * 0.13f, 0.14f + 0.19f * (1f - r / 0.43f) + 0.1f * H(seed + 1, i), c, (i + seed) % 4, seed + i, 1.4f);
            }
            if (Rich) for (int i = 0; i < 9; i++) { var p = D(i * 0.7f + seed) * (0.33f + 0.14f * H(seed + 2, i)); Leaves(b, p + Y * 0.15f, 0.085f, 0.07f, seed + i, 7, 0.075f); }
        }

        internal static void Bush(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var rnd = Rng(seed, 17);
            var lumps = new[]
            {
                (V(0, 0.44f, 0), V(0.42f, 0.38f, 0.42f), 0.95f), (V(-0.3f, 0.3f, 0.1f), V(0.31f, 0.27f, 0.3f), 0.8f), (V(0.3f, 0.32f, -0.05f), V(0.32f, 0.29f, 0.31f), 0.85f),
                (V(0.05f, 0.7f, -0.05f), V(0.29f, 0.25f, 0.29f), 1.0f), (V(-0.02f, 0.28f, -0.3f), V(0.29f, 0.25f, 0.27f), 0.82f),
            };
            for (int i = 0; i < 4; i++) { var d = D(i * 1.6f + 0.4f); b.Limb(d * 0.05f, d * 0.2f + Y * 0.32f, 0.03f, 0.02f, BarkDk, 4); }
            Leafage(b, lumps, Palette.Leaf, seed * 5 + 1, 0.19f);
            bool roses = color >= 0 || (seed & 1) == 1;
            var dot = color >= 0 ? Pick(color, Apple) : roses ? BuildingMesher.RoseC[seed / 2 % 3] : Palette.Hex("#d9334a");
            for (int i = 0; i < N(13, 8); i++)
            {
                var (p, n) = OnLumps(lumps, rnd, 0.2f, 1.12f);
                if (roses) RoseHead(b, p, (n + Y * 0.3f).Normalized(), 0.075f, dot, i);
                else if (!Rich) b.Lump(p, 0.05f, dot, 20 + i, -1, 0f);
                else for (int k = 0; k < 3; k++) b.Sphere(p + D(k * 2.1f + i) * 0.028f - Y * (0.02f * k), 0.03f, Vary(dot, i, k, 0.2f), 4, 6);
            }
        }

        // The hedge: leafy mounds that run into each other. It is the hedge round the fields (NatureMeshes.HedgeRun, coarse: they
        // are drawn by the thousand) and the one the player plants on a lot with the Fence tool.

        /// <summary>One tile of hedge, 1.5 m along x round the origin; its ends reach into the next piece. fine: all its leaves
        /// and a few blossoms, for the ones seen close by. plain: a quarter of the faces (Art/PlainMeshes.cs).</summary>
        public static void HedgeRun(MeshBuilder b, int color, int seed, bool fine = true, bool plain = false)
        {
            var g = Pick(color, Palette.Leaf);
            var rnd = Rng(seed, 15);
            int li = 0;
            if (fine && Rich)
            {
                var lumps = new (Vector3 C, Vector3 R, float V)[3];
                for (int i = 0; i < 3; i++)
                {
                    float h = Rf(rnd, 0.53f, 0.6f);
                    lumps[i] = (V(i * 0.5f - 0.5f + Rf(rnd, -0.04f, 0.04f), h - 0.05f, Rf(rnd, -0.03f, 0.03f)), V(Rf(rnd, 0.4f, 0.46f), h, Rf(rnd, 0.36f, 0.41f)), 0.9f);
                }
                NM.Foliated(b, lumps, LeafOf(g), (seed & 0xff) + 3, 190f, 0.2f, 0.12f, 0.46f);
                for (int i = 0; i < 5; i++) { var (p, n) = OnLumps(lumps, rnd, 0.3f, 1.1f); BuildingMesher.Blossom(b, p, (n + Y * 0.2f).Normalized(), 0.055f, i % 2 == 0 ? Palette.White : Palette.Fabric[9], i); }
                return;
            }
            foreach (float x in new[] { -0.5f, 0f, 0.5f })
            {
                float h = Rf(rnd, 0.55f, 0.65f);
                b.Lump(V(x + Rf(rnd, -0.04f, 0.04f), h - 0.07f, Rf(rnd, -0.03f, 0.03f)), V(Rf(rnd, 0.44f, 0.5f), h, Rf(rnd, 0.37f, 0.43f)),
                    Tone(g, Rf(rnd, -0.04f, 0.04f)), seed * 16 + li++, plain ? 0 : 1, 0.14f);
            }
            for (int i = 0; i < 3; i++)   // on top, in the light
                b.Lump(V(Rf(rnd, -0.62f, 0.62f), Rf(rnd, 0.95f, 1.1f), Rf(rnd, -0.14f, 0.14f)), Rf(rnd, 0.18f, 0.25f), g.Lightened(Rf(rnd, 0.05f, 0.13f)), seed * 16 + li++, plain ? -1 : 0, 0.2f);
            if (plain) return;
            foreach (float sz in new[] { -1f, 1f })    // low on the sides, in the shade
                for (int i = 0; i < 2; i++)
                    b.Lump(V(Rf(rnd, -0.6f, 0.6f), Rf(rnd, 0.3f, 0.72f), sz * Rf(rnd, 0.25f, 0.32f)), Rf(rnd, 0.17f, 0.23f), g.Darkened(Rf(rnd, 0.02f, 0.09f)), seed * 16 + li++, 0, 0.2f);
            // leaves breaking its outline: along its top, a few on its sides
            if (Rich) for (int i = 0; i < 16; i++) { float a = (i & 1) == 0 ? Rf(rnd, -0.5f, 0.5f) : Rf(rnd, -1.35f, 1.35f); var n = V(0, Mathf.Cos(a), Mathf.Sin(a)); NM.Sprig(b, V(-0.72f + 1.44f * i / 15f, 0.62f + 0.47f * n.Y, 0.36f * n.Z), n, 3, 0.24f, 0.45f, LeafOf(g), 0.86f + 0.18f * n.Y, seed * 40 + i); }
        }

        /// <summary>The mound where two runs of hedge meet at a corner.</summary>
        public static void HedgeCorner(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 16);
            Leafage(b, new[] { (V(0, 0.52f, 0), V(0.44f, 0.6f, 0.44f), 0.9f), (V(Rf(rnd, -0.08f, 0.08f), 1.04f, Rf(rnd, -0.08f, 0.08f)), V(0.24f, 0.2f, 0.24f), 1f) }, Pick(color, Palette.Leaf), (seed & 0xff) + 7, 0.2f, 0.46f);
        }

        internal static void Hedge(MeshBuilder b, int color, int seed) => HedgeRun(b, color, seed);

        /// <summary>A garden tree's trunk: kinked, its bark in ridges, on roots that grip the ground.</summary>
        internal static void OrchardTrunk(MeshBuilder b, float h, float r0, float r1, int seed)
        {
            var path = new[] { V(0, -0.05f, 0), V(0.05f, h * 0.35f, 0.02f), V(-0.05f, h * 0.72f, -0.02f), V(0.02f, h * 1.12f, 0) };
            if (!Rich) { b.Limb(path, new[] { r0 * 1.15f, r0 * 0.9f, r1, r1 * 0.8f }, Bark, 6, seed: 3); return; }
            using (b.PushXf(new Transform3D(Basis.FromScale(V(1, 0.6f, 1)), Vector3.Zero))) NM.Grip(b, r0 * 0.9f, 5, seed, Bark.Darkened(0.06f), 0.42f);
            b.Limb(path, new[] { r0 * 1.2f, r0 * 0.92f, r1 * 1.02f, r1 * 0.8f }, Bark.Darkened(0.1f), 8, seed: seed);
            NM.Ridges(b, path, new[] { r0 * 1.2f, r0 * 0.92f, r1 * 1.02f, r1 * 0.8f }, Bark, seed + 3, 7);
            NM.Knot(b, V(0.01f, h * 0.5f, -r0 * 0.93f), V(0.1f, 0.05f, -1f), 0.06f, Bark);
            NM.MossOn(b, seed, (V(-r0 * 0.9f, 0.16f, r0 * 0.4f), 0.1f), (V(-r0 * 0.7f, h * 0.4f, r0 * 0.6f), 0.07f), (V(r0 * 1.3f, 0.06f, -r0), 0.08f));
            for (int i = 0; i < 5; i++) Tuft(b, D(i * 1.3f + seed) * (r0 + 0.2f + 0.2f * H(seed, i)), 0.16f + 0.08f * H(seed + 1, i), seed + i);
        }

        internal static void TreeFruit(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 18); seed &= 0xffff;
            OrchardTrunk(b, 1.6f, 0.19f, 0.14f, 5);
            foreach (var (e, m) in new[] { (V(0.55f, 1.85f, 0.1f), V(0.3f, 1.42f, 0.04f)), (V(-0.5f, 1.9f, -0.12f), V(-0.28f, 1.52f, -0.06f)), (V(0.05f, 1.95f, -0.45f), V(0.02f, 1.6f, -0.26f)) })
                b.Limb(new[] { V(0, 1.1f, 0), m, e }, new[] { 0.085f, 0.065f, 0.045f }, Bark, N(6, 4), seed: 4);
            var crown = new[]
            {
                (V(0, 2.2f, 0), V(0.82f, 0.68f, 0.8f), 0.92f), (V(0.58f, 1.97f, 0.12f), V(0.56f, 0.46f, 0.54f), 0.84f), (V(-0.52f, 2.02f, -0.12f), V(0.58f, 0.48f, 0.56f), 0.9f),
                (V(0.08f, 2.72f, -0.08f), V(0.54f, 0.44f, 0.52f), 1f), (V(0.05f, 1.95f, -0.52f), V(0.46f, 0.38f, 0.42f), 0.86f),
            };
            Leafage(b, crown, Palette.Leaf, 12, 0.29f);
            var fruit = Pick(color, Apple);
            for (int i = 0; i < 17; i++) { var (p, _) = OnLumps(crown, rnd, 1.5f, 1.09f); Hung(b, p, 0.09f, fruit, i); }
            if (Rich) for (int i = 0; i < 3; i++) Fruit(b, D(i * 2.2f + seed) * (0.5f + 0.15f * i) + Y * 0.06f, 0.07f, Vary(fruit, 3, i, 0.2f), i);
        }

        internal static void TreeSmall(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 19); seed &= 0xffff;
            OrchardTrunk(b, 1.35f, 0.125f, 0.09f, 6);
            foreach (var (e, m) in new[] { (V(0.36f, 1.55f, -0.1f), V(0.18f, 1.22f, -0.05f)), (V(-0.33f, 1.6f, 0.12f), V(-0.18f, 1.3f, 0.06f)) })
                b.Limb(new[] { V(0, 0.95f, 0), m, e }, new[] { 0.06f, 0.045f, 0.03f }, Bark, N(6, 4), seed: 4);
            var crown = new[]
            {
                (V(0, 1.85f, 0), V(0.62f, 0.54f, 0.6f), 0.92f), (V(0.38f, 1.62f, -0.12f), V(0.42f, 0.35f, 0.4f), 0.82f), (V(-0.34f, 1.68f, 0.14f), V(0.42f, 0.36f, 0.4f), 0.86f), (V(-0.05f, 2.32f, 0.02f), V(0.38f, 0.34f, 0.37f), 1f),
            };
            Leafage(b, crown, Pick(color, Palette.Hex("#7cc35a")), 13, 0.24f);
            for (int i = 0; i < N(30, 8); i++) { var (p, n) = OnLumps(crown, rnd, 1.35f, 1.08f); if (Rich) BuildingMesher.Blossom(b, p, (n + Y * 0.2f).Normalized(), 0.075f, i % 3 == 0 ? Palette.White : Palette.Hex("#f6b8cb"), i); else b.Lump(p, 0.06f, Palette.Hex("#f6b8cb"), i, -1, 0f); }
            if (!Rich) return;
            // the stake it was planted with, still tied to it
            Stake(b, V(0.24f, 0, 0.05f), V(0.2f, 1.02f, 0.04f), 0.03f, 0.027f, Palette.WoodLight, 6, Palette.WoodLight.Lightened(0.1f));
            foreach (float y in new[] { 0.74f, 0.8f }) Rod(b, 0.011f, Rope, V(0.25f, y, 0.05f), V(0.1f, y + 0.01f, -0.1f), V(-0.1f, y, -0.05f), V(-0.05f, y, 0.11f), V(0.2f, y, 0.09f));
        }

        internal static void VeggiePatch(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 20); seed &= 0xffff;
            // sleepers of old wood, pegged at their corners and middles
            for (int i = 0; i < 4; i++)
                using (b.PushXf(new Transform3D(new Basis(Y, i * Mathf.Pi * 0.5f), Vector3.Zero)))
                {
                    b.RoundBox(V(0, 0.1f, -1.3f), V((i & 1) == 0 ? 2.74f : 2.5f, 0.2f, 0.1f), 0.03f, Vary(Palette.Wood, seed, i, 0.14f), 1);
                    if (Rich) foreach (float x in new[] { -0.7f, 0.7f }) Stake(b, V(x, 0, -1.37f), V(x + 0.01f, 0.26f, -1.37f), 0.034f, 0.03f, BarkDk, 5, Palette.WoodLight);
                }
            // the soil, drawn up into four ridges
            float[] rows = { -0.9f, -0.3f, 0.3f, 0.9f };
            int gx = N(12, 2), gz = N(24, 12);
            var g = new Vector3[gz + 1, gx + 1];
            for (int i = 0; i <= gz; i++)
                for (int j = 0; j <= gx; j++)
                {
                    float z = -1.25f + 2.5f * i / gz, x = -1.25f + 2.5f * j / gx;
                    g[i, j] = V(x, 0.125f + 0.055f * Mathf.Cos(z * Mathf.Tau / 0.6f + Mathf.Pi) * (Mathf.Abs(x) < 1.2f ? 1f : 0.3f) + (Rich ? 0.022f * (H(seed + i, j) - 0.5f) : 0f), z);
                }
            b.Grid(g, Soil, inside: (i, j) => g[i, j] - Y, colorAt: (i, j) => Vary(Tone(Soil, (g[i, j].Y - 0.125f) * 1.4f), seed + i, j, 0.1f));
            var kinds = new List<int> { 0, 1, 2, 3 };
            for (int i = 0; i < 4; i++) { int j = rnd.Next(4); (kinds[i], kinds[j]) = (kinds[j], kinds[i]); }
            for (int r = 0; r < 4; r++)
            {
                float z = rows[r];
                switch (kinds[r])
                {
                    case 0:
                        for (int i = 0; i < 5; i++) CabbageHead(b, V(-0.9f + i * 0.45f, 0.27f, z), 0.2f, seed + i);
                        break;
                    case 1:
                        for (int i = 0; i < 8; i++)
                        {
                            var p = V(-0.98f + i * 0.28f, 0.17f, z + Rf(rnd, -0.04f, 0.04f));
                            Turn(b, p, Vary(Pumpkin, seed, i, 0.14f), 8, 0.03f, -0.02f, 0.048f, 0.02f, 0.03f, 0.045f, 0, 0.045f);
                            for (int k = 0; k < N(6, 3); k++) { var d = D(k * 1.05f + i); b.Blade(p + Y * 0.03f, p + d * (0.09f + 0.05f * H(i, k)) + Y * (0.2f + 0.09f * H(k, i)), 0.024f, Tone(Palette.Leaf, 0.06f * ((k & 1) * 2 - 1)), 0.3f, 2); }
                        }
                        break;
                    case 2:
                        for (int i = 0; i < 3; i++)
                        {
                            var p = V(-0.75f + i * 0.75f + Rf(rnd, -0.06f, 0.06f), 0.15f, z);
                            Pumpkin1(b, p, Rf(rnd, 0.72f, 0.95f), Vary(Pumpkin, seed, 40 + i, 0.14f));
                            if (!Rich) continue;
                            // its vine, creeping on over the ridge under round leaves
                            var e = p + V(0.46f, 0.04f, 0.05f);
                            Rod(b, 0.012f, LeafDk, p + V(0.1f, 0.16f, 0), p + V(0.24f, 0.06f, 0.09f), e, p + V(0.56f, 0.03f, -0.08f));
                            for (int k = 0; k < 4; k++) Pad(b, p + V(0.27f + 0.1f * k, 0.09f + 0.03f * (k & 1), 0.11f * ((k & 1) * 2 - 1)), 0.1f, Tone(LeafDk, 0.05f * k), k, 0.02f);
                        }
                        break;
                    default:
                        for (int i = 0; i < 6; i++)
                        {
                            var p = V(-0.95f + i * 0.38f, 0.17f, z); var li = (i & 1) == 0 ? Palette.Hex("#a9d95c") : Palette.Hex("#a65a78");
                            if (!Rich) { b.Lump(p + Y * 0.05f, V(0.13f, 0.09f, 0.13f), li, i, 0, 0.1f); continue; }
                            for (int k = 0; k < 11; k++) { float el = 0.35f + 1.1f * k / 11f, ln = 0.17f * (1.1f - 0.045f * k); var d = D(k * 2.4f + i); b.Blade(p, p + (d * Mathf.Cos(el) + Y * Mathf.Sin(el)) * ln, 0.05f, Tone(li, -0.12f + 0.03f * k), 0.35f, 2, li.Lightened(0.18f)); }
                        }
                        break;
                }
                if (!Rich) continue;
                // the row's marker: a slat with what grows here painted on it
                var mk = V(-1.14f, 0.15f, z); var mc = kinds[r] switch { 0 => Cabbage, 1 => Pumpkin, 2 => Pumpkin.Darkened(0.12f), _ => Palette.Hex("#b5e06a") };
                b.Slab(mk + Y * 0.12f, X, V(0, 0.15f, -1f).Normalized(), V(0.11f, 0.24f, 0.014f), Cream);
                b.Rivet(mk + V(0, 0.185f, -0.001f), V(0, 0.15f, -1f).Normalized(), 0.036f, mc);
            }
            if (!Rich) return;
            // a trowel left standing in the soil
            b.Limb(V(0.6f, 0.13f, 0.62f), V(0.62f, 0.24f, 0.63f), 0.012f, 0.012f, Iron, 5); Loft(b, Barn, 7, new[] { V(0.62f, 0.23f, 0.63f), V(0.635f, 0.31f, 0.64f), V(0.65f, 0.37f, 0.645f) }, new[] { 0.016f, 0.024f, 0.018f });
        }

        /// <summary>A round leaf lying about p, notched where its stalk meets it (a lily's, a pumpkin's).</summary>
        internal static void Pad(MeshBuilder b, Vector3 p, float r, Color c, int seed, float wave = 0.01f)
        {
            int n = N(11, 6);
            Vector3 Rim(int j) { float a = 0.3f + 5.75f * j / n + seed * 1.9f; return p + D(a) * (r * (0.95f + 0.1f * H(seed, j))) + Y * (wave * ((j & 1) == 0 ? 1f : -0.4f)); }
            for (int j = 0; j < n; j++) b.Fan(Tone(c, (j & 1) == 0 ? 0.05f : -0.05f), Y, [p, Rim(j), Rim(j + 1)]);
        }

        internal static void GardenPath(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 21); seed &= 0xffff;
            var st = Pick(color, Palette.Stone);
            var spots = new[] { (V(-0.2f, 0, -0.46f), 0.34f, 0.27f), (V(0.2f, 0, -0.02f), 0.32f, 0.27f), (V(-0.16f, 0, 0.46f), 0.35f, 0.28f), (V(0.42f, 0, -0.48f), 0.17f, 0.15f), (V(-0.4f, 0, 0.02f), 0.18f, 0.16f), (V(0.4f, 0, 0.5f), 0.19f, 0.16f) };
            for (int i = 0; i < N(6, 3); i++)
            {
                var (s, rx, rz) = spots[i]; var p = s + V(Rf(rnd, -0.03f, 0.03f), 0, Rf(rnd, -0.03f, 0.03f));
                int m = N(9, 6); var g = new Vector3[3, m]; float yaw = Rf(rnd, 0, 6f), h = 0.045f + 0.015f * H(seed, i);
                for (int j = 0; j < m; j++)
                {
                    var d = D(Mathf.Tau * j / m) * V(rx, 0, rz) * (0.86f + 0.24f * H(seed + i, j));
                    d = d.Rotated(Y, (yaw % 0.6f) - 0.3f);
                    g[0, j] = p + d * 1.05f - Y * 0.02f; g[1, j] = p + d + Y * (h * 0.7f); g[2, j] = p + d * 0.88f + Y * h;
                }
                var c = Vary(st, seed + 9, i, 0.2f); if (H(seed + 4, i) < 0.3f) c = c.Lerp(MossG, 0.2f);
                var top = new Vector3[m]; for (int j = 0; j < m; j++) top[j] = g[2, j];
                using (b.Of(Finish.Stone)) { b.Grid(g, c.Darkened(0.12f), wrapU: true, inside: (_, _) => p - Y * 0.1f); b.Fan(c, Y, top); }
            }
            for (int i = 0; i < N(9, 3); i++)
            {
                var p = V(Rf(rnd, -0.66f, 0.66f), 0, Rf(rnd, -0.68f, 0.68f));
                Tuft(b, p, 0.1f + 0.05f * H(seed, 60 + i), seed + i, null, 5);
                if (Rich && i % 3 == 0) BuildingMesher.Blossom(b, p + V(0.05f, 0.07f, 0), (Y + Fwd * 0.4f).Normalized(), 0.035f, FieldFlowers[(seed + i) % 6], i);
            }
        }

        /// <summary>A frog sitting at p, looking to -z.</summary>
        internal static void Frog(MeshBuilder b, Vector3 p, float s, float yaw)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(Y, yaw).Scaled(V(s, s, s)), p));
            var g = Palette.Hex("#7cb342");
            Loft(b, g, 9, new[] { V(0, 0.1f, 0.3f), V(0, 0.22f, 0.1f), V(0, 0.3f, -0.15f), V(0, 0.27f, -0.38f) }, new[] { 0.1f, 0.24f, 0.24f, 0.11f }, 0.66f);
            foreach (int q in Sides)
            {
                b.Sphere(V(q * 0.13f, 0.44f, -0.2f), 0.08f, g.Lightened(0.1f), 5, 7); b.Sphere(V(q * 0.15f, 0.46f, -0.25f), 0.046f, Palette.Ink, 4, 6);
                Loft(b, g.Darkened(0.08f), 6, new[] { V(q * 0.16f, 0.16f, 0.2f), V(q * 0.36f, 0.23f, 0), V(q * 0.3f, 0.05f, 0.1f), V(q * 0.43f, 0.02f, -0.12f) }, new[] { 0.09f, 0.075f, 0.05f, 0.05f });
                Loft(b, g, 5, new[] { V(q * 0.14f, 0.24f, -0.16f), V(q * 0.23f, 0.1f, -0.24f), V(q * 0.25f, 0.02f, -0.38f) }, new[] { 0.05f, 0.036f, 0.045f });
            }
        }

        internal static void Pond(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 22); seed &= 0xffff;
            var water = Pick(color, Water);
            Vector3 E(float a, float r, float y) => V(Mathf.Cos(a) * 1.08f * r, y, Mathf.Sin(a) * 0.94f * r);
            // the water: deeper toward its middle, a ring or two running over it
            int m = N(26, 14);
            var g = new Vector3[4, m]; float[] wr = { 1.06f, 0.82f, 0.5f, 0.05f };
            for (int i = 0; i < 4; i++) for (int j = 0; j < m; j++) g[i, j] = E(Mathf.Tau * j / m, wr[i] * (1f + (i is 1 or 2 && Rich ? 0.09f * H(seed + i, j) : 0f)), 0.07f);
            using (b.Of(Finish.Wet)) b.Grid(g, water, wrapU: true, inside: (i, j) => g[i, j] - Y, colorAt: (i, _) => i switch { 0 => water.Lightened(0.14f), 1 => water, 2 => water.Darkened(0.14f), _ => water.Darkened(0.2f) });
            if (Rich) foreach (var (x, z, r) in new[] { (-0.05f, 0.05f, 0.24f), (-0.05f, 0.05f, 0.13f) })
                for (int j = 0; j < 14; j++) { float a = Mathf.Tau * j / 14f, e = Mathf.Tau * (j + 1) / 14f; b.Fan(water.Lightened(0.4f), Y, [V(x, 0.0725f, z) + D(a) * r, V(x, 0.0725f, z) + D(e) * r, V(x, 0.0725f, z) + D(e) * (r - 0.014f), V(x, 0.0725f, z) + D(a) * (r - 0.014f)]); }
            // boulders round it, mossy where it is damp, a few pebbles between them
            for (int i = 0; i < N(17, 12); i++)
            {
                float a = Mathf.Tau * i / N(17, 12) + 0.1f * H(seed, i); var p = E(a, 1.1f + 0.05f * H(seed + 1, i), 0.05f);
                var c = StoneOf(seed + 2, i, null, 0.3f);
                b.Lump(p, V(0.13f + 0.09f * H(seed + 3, i), 0.09f + 0.08f * H(seed + 4, i), 0.13f + 0.07f * H(seed + 5, i)), c, seed + i, N(1, 0), 0.2f, 0.16f, 0.09f, Rich && H(seed + 6, i) < 0.4f ? n => n.Y > 0.6f ? MossG : c : null, 0.35f);
                if (Rich && i % 3 == 0) Tuft(b, E(a + 0.12f, 1.2f, 0), 0.2f + 0.1f * H(seed + 7, i), seed + i);
            }
            foreach (var (x, z, r, k) in new[] { (-0.38f, -0.24f, 0.2f, 0), (0.32f, 0.22f, 0.17f, 1), (0.48f, -0.3f, 0.14f, 2), (-0.18f, 0.46f, 0.12f, 3) }) Pad(b, V(x, 0.078f, z), r, Palette.Hex("#5aa844"), k);
            // a water lily, open
            var fl = V(-0.38f, 0.085f, -0.24f); var pink = Palette.Hex("#f4a0bd");
            if (Rich) for (int q = 0; q < 3; q++) { int n = 8 - q; float el = 0.3f + 0.42f * q, r = 0.135f - 0.028f * q; for (int j = 0; j < n; j++) { var d = D(Mathf.Tau * j / n + q * 0.4f); b.Blade(fl, fl + (d * Mathf.Cos(el) + Y * Mathf.Sin(el)) * r, 0.034f, pink.Lightened(0.12f * q), -0.2f, 2, Palette.White); } }
            else b.Lump(fl + Y * 0.03f, V(0.08f, 0.05f, 0.08f), pink, 1, -1, 0f);
            b.Sphere(fl + Y * 0.045f, 0.026f, Palette.Gold, 4, 6);
            if (Rich) Frog(b, V(0.32f, 0.082f, 0.2f), 0.3f, 0.6f + (seed % 5) * 0.2f);
            // reeds and cattails in a corner
            for (int i = 0; i < N(13, 4); i++)
            {
                var p = V(0.8f + Rf(rnd, -0.16f, 0.16f), 0.03f, -0.6f + Rf(rnd, -0.16f, 0.16f)); float h = Rf(rnd, 0.42f, 0.78f);
                if (Rich) b.Blade(p, p + V(Rf(rnd, -0.14f, 0.14f), h, Rf(rnd, -0.14f, 0.14f)), 0.02f, BuildingMesher.Pick(BuildingMesher.LeafC, H(seed, 80 + i)), 0.12f, 2);
                if (i % 3 != 0) continue;
                b.Limb(p, p + Y * (h + 0.14f), 0.01f, 0.007f, LeafDk, 4);
                Loft(b, Palette.Hex("#7a4a2e"), 7, new[] { p + Y * (h - 0.05f), p + Y * (h - 0.02f), p + Y * (h + 0.08f), p + Y * (h + 0.1f) }, new[] { 0.012f, 0.028f, 0.028f, 0.01f });
            }
        }

        internal static void RoseArch(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var wood = Palette.White.Darkened(0.03f);
            var rose = Pick(color, Palette.Hex("#e0455a"));
            const float px = 0.62f, top = 1.7f, dz = 0.14f;
            Vector3 A(float t, float r, float z) => V(Mathf.Cos(Mathf.Pi * t) * r, top + Mathf.Sin(Mathf.Pi * t) * r, z);
            foreach (float sz in Sides)
            {
                foreach (float sx in Sides)
                {
                    b.RoundBox(V(sx * px, top * 0.5f + 0.04f, sz * dz), V(0.07f, top - 0.08f, 0.06f), 0.018f, wood, 1);
                    if (Rich) { b.RoundBox(V(sx * px, 0.05f, sz * dz), V(0.13f, 0.1f, 0.12f), 0.025f, Palette.Stone.Lightened(0.1f), 1); b.RoundBox(V(sx * px, top, sz * dz), V(0.1f, 0.06f, 0.09f), 0.015f, wood.Darkened(0.05f), 1); }
                }
                int m = N(12, 6); var path = new Vector3[m + 1]; for (int i = 0; i <= m; i++) path[i] = A(i / (float)m, px, sz * dz);
                b.Sweep(path, Same(0.028f, m + 1), Same(0.032f, m + 1), wood, N(6, 4));
            }
            // lattice between the posts, laths over the arch
            foreach (float sx in Sides)
                for (int i = 0; i < 5; i++)
                {
                    float y = 0.18f + i * 0.29f;
                    if (Rich) { b.Beam(V(sx * px - 0.008f, y, -dz), V(sx * px - 0.008f, y + 0.29f, dz), 0.02f, 0.014f, wood.Darkened(0.06f)); b.Beam(V(sx * px + 0.008f, y + 0.29f, -dz), V(sx * px + 0.008f, y, dz), 0.02f, 0.014f, wood.Darkened(0.02f)); }
                    else b.Box(V(sx * px, y + 0.15f, 0), V(0.03f, 0.03f, 2f * dz), wood);
                }
            for (int i = 1; i < N(9, 5); i++) { float t = i / (float)N(9, 5); b.Beam(A(t, px + 0.03f, -dz - 0.06f), A(t, px + 0.03f, dz + 0.06f), 0.034f, 0.024f, wood.Darkened(0.04f)); }
            // two old stems wound up the posts and over, leaves and roses all along them
            if (Rich) foreach (float sx in Sides)
            {
                var pts = new Vector3[11]; var rr = new float[11];
                for (int i = 0; i < 11; i++) { pts[i] = V(sx * px + 0.065f * Mathf.Sin(i * 1.3f), i * 0.17f, 0.14f * Mathf.Cos(i * 1.3f)); rr[i] = 0.032f - 0.0018f * i; }
                b.Limb(pts, rr, Bark, 6, seed: seed + 1);
                Tuft(b, V(sx * (px + 0.1f), 0, 0.02f), 0.2f, seed + 2); Tuft(b, V(sx * (px - 0.1f), 0, -0.1f), 0.17f, seed + 3);
            }
            int spots = N(30, 17);
            for (int k = 0; k < spots; k++)
            {
                float t = k / (spots - 1f);
                var p = t < 0.29f ? V(px, 0.25f + t / 0.29f * 1.4f, 0) : t > 0.71f ? V(-px, 0.25f + (1f - t) / 0.29f * 1.4f, 0) : A((t - 0.29f) / 0.42f, px + 0.05f, 0);
                bool over = t is > 0.27f and < 0.73f;
                p += V((H(seed + 7, k) - 0.5f) * 0.1f, (H(seed + 8, k) - 0.5f) * 0.06f, (H(seed + 9, k) - 0.5f) * 0.2f);
                float r = 0.115f + 0.065f * H(seed + 10, k) + (over ? 0.045f : 0f);
                if (Rich) Leaves(b, p, r, r, seed + k, 15, 0.1f); else b.Lump(p, r * 1.15f, (k & 1) == 0 ? Palette.Leaf : LeafDk, seed + k, 0, 0.2f);
                for (int q = 0; q < 2 + (k & 1); q++)
                {
                    float a = q * 2.1f + k; var d = (D(a) + Y * (over ? 0.6f : 0.15f) + (q == 0 ? Fwd * 0.7f : Vector3.Zero)).Normalized();
                    var c = ((k + q) % 4) switch { 0 => rose.Lightened(0.35f), 3 => rose.Lerp(Palette.White, 0.75f), _ => rose };
                    RoseHead(b, p + d * (r * 1.04f), d, 0.066f + 0.022f * H(seed + 11, k + q), c, k + q);
                }
            }
        }

        internal static void Bee(MeshBuilder b, Vector3 p, float yaw, float s = 1f)
        {
            using var _ = b.PushXf(new Transform3D(new Basis(Y, yaw).Scaled(V(s, s, s)), p));
            Turn2(b, Palette.Gold, 0.052f, 0.036f);
            foreach (float x in new[] { -0.012f, 0.018f }) b.Cylinder(V(x - 0.006f, 0, 0), V(x + 0.006f, 0, 0), 0.0375f, 0.0375f, Palette.Ink, 8, false, false);
            b.Sphere(V(-0.045f, 0.004f, 0), 0.022f, Palette.Ink, 4, 6);
            foreach (int q in Sides) b.Ellipsoid(V(0.004f, 0.044f, q * 0.03f), V(0.022f, 0.006f, 0.034f), Palette.White, 3, 6);

            static void Turn2(MeshBuilder b, Color c, float l, float r) => b.Ellipsoid(Vector3.Zero, V(l, r, r), c, N(6, 4), N(9, 5));
        }

        internal static void Beehive(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            Stump(b, Vector3.Zero, 0.27f, 0.25f, seed + 3);
            Turn(b, Vector3.Zero, Palette.WoodLight, 18, 0, 0.245f, 0.4f, 0.245f, 0.42f, 0.26f, 0.42f, 0.28f, 0.4f, 0.295f, 0, 0.295f);
            var straw = Pick(color, Palette.Straw);
            static (float R, float Y) P(float t) => (0.33f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(t * 0.985f, 2.4f))), 0.33f + 0.62f * t);
            using (b.Of(Finish.Straw))
            {
                if (Rich)
                {
                    // one long rope of straw, coiled up into a dome
                    const int turns = 8, per = 15, n = turns * per;
                    var pts = new Vector3[n + 1]; var w = new float[n + 1]; var d = new float[n + 1];
                    for (int i = 0; i <= n; i++) { var (r, y) = P(i / (float)n); pts[i] = D(Mathf.Tau * i / per) * r + Y * y; w[i] = 0.04f; d[i] = 0.044f; }
                    b.Sweep(pts, w, d, straw, 6, colorAt: (i, j) => Vary(straw, i / 3, j, 0.16f));
                    Turn(b, Vector3.Zero, straw.Darkened(0.35f), 14, 0.32f, 0.3f, 0.3f, 0.5f, 0.26f, 0.7f, 0.16f, 0.88f, 0, 0.95f);
                    // the bramble it is bound with, slanting from coil to coil
                    for (int k = 0; k < 10; k++)
                    {
                        var q = new Vector3[6];
                        for (int i = 0; i < 6; i++) { float t = i * 0.18f; var (r, y) = P(t); q[i] = D(Mathf.Tau * k / 10f + 0.3f * t) * (r + 0.034f) + Y * y; }
                        b.Sweep(q, Same(0.007f, 6), Same(0.007f, 6), Bark, 4);
                    }
                }
                else for (int i = 0; i < 6; i++) { var (r, y) = P(i / 6f + 0.04f); b.Ellipsoid(V(0, y + 0.02f, 0), V(r + 0.03f, 0.085f, r + 0.03f), i % 2 == 0 ? straw : straw.Darkened(0.08f), 4, 10); }
                Turn(b, Y * 0.94f, straw.Darkened(0.08f), 9, 0.055f, 0, 0.06f, 0.03f, 0.035f, 0.06f, 0.045f, 0.085f, 0, 0.11f);
            }
            // the way in, a landing board before it
            var arch = new Vector3[7]; for (int i = 0; i < 7; i++) arch[i] = V(0.095f * Mathf.Cos(Mathf.Pi * i / 6f), 0.3f + 0.11f * Mathf.Sin(Mathf.Pi * i / 6f), -0.385f);
            b.Fan(Soot, Fwd, arch); if (Rich) b.Sweep(arch, Same(0.02f, 7), Same(0.02f, 7), straw.Darkened(0.14f), 6);
            for (int i = 0; i < N(5, 2); i++) { float a = -1.57f + (i - 2) * 0.55f; Bee(b, D(a) * (0.46f + 0.14f * H(seed, i)) + Y * (0.42f + 0.16f * i), 2.2f * i + seed); }
            if (!Rich) return;
            Bee(b, V(0.07f, 0.325f, -0.4f), 1.2f); Bee(b, V(-0.16f, 0.72f, -0.3f), 0.4f);
            for (int i = 0; i < 6; i++) { var p = D(i * 1.05f + seed) * (0.36f + 0.08f * H(seed + 2, i)); Tuft(b, p, 0.16f, seed + i); if ((i & 1) == 0) Bloom(b, p + V(0.03f, 0, 0), 0.2f + 0.06f * H(seed, 9 + i), FieldFlowers[(seed + i) % 6], (i / 2) % 3, seed + i); }
        }

        internal static void Scarecrow(MeshBuilder b, int color, int seed)
        {
            seed &= 0xffff;
            var coat = Pick(color, Palette.Fabric[6]); var straw = Palette.Straw;
            b.Limb(new[] { V(0, 0, 0.02f), V(0.02f, 0.7f, 0), V(0, 1.3f, 0) }, new[] { 0.052f, 0.045f, 0.04f }, Palette.WoodDark, N(7, 5));
            b.Limb(new[] { V(-0.68f, 1.1f, 0), V(0, 1.14f, 0), V(0.68f, 1.13f, 0) }, new[] { 0.034f, 0.042f, 0.034f }, Palette.WoodDark, N(6, 4));
            int m = N(16, 8);
            // the coat: over the pole, girt with a rope, its hem in rags
            float[] cy = { 0.58f, 0.74f, 0.86f, 1.0f, 1.13f, 1.23f }, cw = { 0.33f, 0.28f, 0.225f, 0.245f, 0.21f, 0.09f }, cd = { 0.24f, 0.2f, 0.16f, 0.165f, 0.135f, 0.08f };
            var g = new Vector3[6, m];
            for (int i = 0; i < 6; i++) for (int j = 0; j < m; j++) { float k = i == 0 ? ((j & 1) == 0 ? 1.08f : 0.94f) : i == 1 ? ((j & 1) == 0 ? 1.03f : 0.97f) : 1f; g[i, j] = D(Mathf.Tau * j / m) * V(cw[i] * k, 0, cd[i] * k) + Y * (cy[i] + (i == 0 && (j & 1) == 0 ? -0.05f - 0.05f * H(seed, j) : 0f)); }
            using (b.Of(Finish.Cloth))
            {
                b.Grid(g, coat, wrapU: true, doubleSided: true, inside: (i, _) => Y * cy[i], colorAt: (i, _) => i == 0 ? coat.Darkened(0.12f) : coat, backColorAt: (_, _) => coat.Darkened(0.4f));
                foreach (int s in Sides)
                    b.Sweep(new[] { V(s * 0.12f, 1.12f, 0), V(s * 0.34f, 1.12f, 0), V(s * 0.57f, 1.08f, 0) }, new[] { 0.085f, 0.08f, 0.105f }, new[] { 0.1f, 0.095f, 0.125f }, coat, N(9, 6), roundCaps: false);
                if (Rich)
                {
                    // its front edge, buttons, patches sewn on with big stitches
                    b.Slab(V(0.012f, 0.96f, -0.168f), X, V(0, -0.02f, -1f).Normalized(), V(0.03f, 0.3f, 0.012f), coat.Darkened(0.2f));
                    foreach (var (x, y, z, s, c, t) in new[] { (-0.13f, 0.98f, -0.152f, 0.13f, Palette.Fabric[2], 0.2f), (0.17f, 0.71f, -0.182f, 0.12f, Palette.Fabric[0], -0.25f), (-0.42f, 1.1f, -0.085f, 0.1f, Palette.Fabric[4], 0.3f) })
                    {
                        var n = V(x * 1.1f, 0, -1f).Normalized(); var u = n.Cross(Y).Normalized().Rotated(n, t); var v = n.Cross(u);
                        b.Slab(V(x, y, z), u, n, V(s, s, 0.014f), c);
                        for (int k = 0; k < 8; k++) { var e = (k / 2) switch { 0 => u, 1 => -u, 2 => v, _ => -v }; var f = (k / 2) < 2 ? v : u; b.Slab(V(x, y, z) + e * (s * 0.5f) + f * (s * ((k & 1) * 0.44f - 0.22f)) + n * 0.008f, e, n, V(0.035f, 0.009f, 0.006f), Linen, true); }
                    }
                }
            }
            for (int i = 0; i < 3 && Rich; i++) b.Rivet(V(0.012f, 0.9f + i * 0.09f, -0.176f), Fwd, 0.018f, Palette.WoodLight);
            Ring(b, Y * 0.855f, 0.2f, 0.018f, Rope, m, N(5, 3));
            if (Rich) foreach (int s in Sides) Rod(b, 0.011f, Rope, V(0.05f, 0.855f, -0.19f), V(0.05f + s * 0.03f, 0.78f, -0.21f), V(0.05f + s * 0.05f, 0.68f, -0.215f));
            // straw out of its sleeves, its hem and its collar
            void Straw(Vector3 p, Vector3 t, int k) => b.Blade(p, t, 0.015f, Vary(straw, seed, k, 0.25f), 0.1f, 1);
            foreach (int s in Sides) for (int k = 0; k < N(12, 4); k++) { float a = k * 2.4f; Straw(V(s * 0.52f, 1.09f, 0), V(s * (0.73f + 0.1f * H(3, k)), 1.08f + 0.1f * Mathf.Sin(a), 0.1f * Mathf.Cos(a)), k); }
            for (int k = 0; k < N(20, 6); k++) { var d = D(Mathf.Tau * k / N(20, 6)); Straw(d * V(0.22f, 0, 0.16f) + Y * 0.66f, d * V(0.27f, 0, 0.2f) * (1f + 0.25f * H(4, k)) + Y * (0.38f + 0.1f * H(5, k)), 20 + k); }
            for (int k = 0; k < N(12, 0); k++) { var d = D(Mathf.Tau * k / 12f); Straw(d * 0.07f + Y * 1.22f, d * (0.17f + 0.04f * H(6, k)) + Y * (1.15f + 0.05f * H(7, k)), 50 + k); }
            // the head: a sack tied at the neck, buttons for eyes, a stitched smile, a carrot
            var sack = Palette.Hex("#e8d7ab");
            using (b.Of(Finish.Cloth)) b.Lump(V(0, 1.45f, 0), V(0.215f, 0.235f, 0.205f), sack, 3, N(2, 1), 0.03f, 0.75f);
            Ring(b, Y * 1.245f, 0.08f, 0.02f, Rope, N(12, 7), N(5, 3));
            foreach (int s in Sides)
            {
                var n = V(s * 0.36f, 0.02f, -1f).Normalized(); var e = V(s * 0.082f, 1.465f, -0.193f);
                Turn3(b, e, n, 0.036f, Palette.Ink); if (Rich) foreach (int q in Sides) b.Rivet(e + n * 0.013f + n.Cross(Y) * (q * 0.01f), n, 0.006f, Linen);
                b.Ellipsoid(V(s * 0.125f, 1.39f, -0.165f), V(0.034f, 0.026f, 0.012f), Palette.Hex("#e9a08a"), 3, 7);
            }
            Loft(b, Pumpkin, 7, new[] { V(0, 1.425f, -0.19f), V(0.004f, 1.415f, -0.27f), V(0.012f, 1.395f, -0.34f) }, new[] { 0.035f, 0.024f, 0.004f });
            Rod(b, 0.007f, Palette.Ink, V(-0.1f, 1.365f, -0.178f), V(-0.05f, 1.33f, -0.194f), V(0.05f, 1.33f, -0.194f), V(0.1f, 1.365f, -0.178f));
            if (Rich) for (int k = -2; k <= 2; k++) { var q = V(k * 0.04f, 1.33f + 0.008f * k * k, -0.196f); Rod(b, 0.005f, Palette.Ink, q + Y * 0.014f, q - Y * 0.014f); }
            // an old straw hat, its brim gone soft, a flower in its band
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, 0.12f) * new Basis(X, 0.1f), V(0.01f, 1.575f, 0.02f))))
            using (b.Of(Finish.Straw))
            {
                float[] hr = { 0.42f, 0.33f, 0.215f, 0.2f, 0.15f, 0.06f, 0f }, hy = { -0.035f, 0.01f, 0.015f, 0.11f, 0.2f, 0.245f, 0.25f }; int hm = N(18, 10);
                var h = new Vector3[7, hm];
                for (int i = 0; i < 7; i++) for (int j = 0; j < hm; j++) h[i, j] = D(Mathf.Tau * j / hm) * (hr[i] * (i == 0 && Rich ? 0.93f + 0.14f * H(6, j) : 1f)) + Y * (hy[i] + (i < 2 ? (i == 0 ? 0.035f : 0.015f) * Mathf.Sin(Mathf.Tau * j / hm * 3f + 1f) : 0f));
                b.Grid(h, straw, wrapU: true, doubleSided: true, inside: (i, j) => h[i, j] - Y * 0.3f - D(Mathf.Tau * j / hm) * (i > 1 ? 0.1f : 0f), colorAt: (i, j) => Vary(straw.Darkened((i & 1) * 0.06f), i, j, 0.12f), backColorAt: (_, _) => straw.Darkened(0.25f));
                Turn(b, Vector3.Zero, Barn, 18, 0.222f, 0.018f, 0.226f, 0.025f, 0.214f, 0.078f, 0.205f, 0.082f);
                if (Rich) { Rosette(b, V(0.11f, 0.05f, -0.2f), X, V(0.45f, 0.1f, -1f).Normalized(), 0.065f, Palette.White, Palette.Gold, 7); b.Blade(V(0.15f, 0.04f, -0.18f), V(0.26f, 0.1f, -0.16f), 0.02f, Palette.Leaf, 0.2f, 1); }
            }
            // a crow on its arm: so much for scaring
            var cp = V(0.44f, 1.235f, 0); var ink = Palette.Hex("#33303c");
            Loft(b, ink, N(8, 5), new[] { cp + V(0, -0.035f, 0.18f), cp + V(0, 0, 0.06f), cp + V(0, 0.03f, -0.03f), cp + V(0, 0.095f, -0.09f) }, new[] { 0.022f, 0.05f, 0.058f, 0.035f });
            b.Sphere(cp + V(0, 0.125f, -0.1f), 0.044f, ink, 6, 8);
            Loft(b, Palette.Gold, 5, new[] { cp + V(0, 0.122f, -0.135f), cp + V(0, 0.105f, -0.205f) }, new[] { 0.018f, 0.003f });
            foreach (int s in Sides) { b.Sphere(cp + V(s * 0.03f, 0.137f, -0.128f), 0.0095f, Palette.White, 3, 5); if (Rich) Loft(b, ink.Darkened(0.2f), 6, new[] { cp + V(s * 0.05f, 0.05f, -0.04f), cp + V(s * 0.062f, 0.01f, 0.05f), cp + V(s * 0.03f, -0.025f, 0.15f) }, new[] { 0.026f, 0.036f, 0.008f }, 0.5f); }
            if (Rich) for (int i = 0; i < 4; i++) Tuft(b, D(i * 1.6f + seed) * 0.12f, 0.2f, seed + i);

            static void Turn3(MeshBuilder b, Vector3 p, Vector3 n, float r, Color c) => b.Cylinder(p - n * 0.01f, p + n * 0.013f, r, r * 0.86f, c, N(10, 6));
        }

        internal static void Rock(MeshBuilder b, int color, int seed)
        {
            var rnd = Rng(seed, 25); seed &= 0xffff;
            var st = Pick(color, Palette.Stone);
            using var _ = b.PushXf(Vector3.Zero, Rf(rnd, 0, 360f));
            Func<Vector3, Color> Mossy(Color c, float from) => n => n.Y > from ? Vary(MossG, seed, (int)(n.X * 40f), 0.2f) : c;
            b.Lump(V(0, 0.27f, 0), V(0.5f, 0.42f, 0.42f), st, seed + 1, N(2, 1), 0.13f, 0.14f, 0.1f, Mossy(st, 0.72f), 0.3f);
            b.Lump(V(0.34f, 0.14f, -0.17f), V(0.28f, 0.23f, 0.26f), st.Darkened(0.1f), seed + 2, 1, 0.2f, 0.14f, 0.1f, Mossy(st.Darkened(0.1f), 0.8f), 0.3f);
            b.Lump(V(-0.38f, 0.08f, -0.2f), V(0.18f, 0.14f, 0.17f), st.Lightened(0.06f), seed + 3, N(1, 0), 0.2f, 0.14f, 0.1f, null, 0.3f);
            if (!Rich) return;
            for (int i = 0; i < 5; i++) b.Lump(V(-0.12f + 0.1f * i, 0.58f - 0.02f * i, 0.1f * Mathf.Sin(i * 2.4f)), V(0.13f, 0.055f, 0.11f), Vary(MossG, seed, 30 + i, 0.24f), seed + 10 + i, 1, 0.2f);
            for (int i = 0; i < 9; i++) { var p = D(i * 0.7f + seed) * V(0.55f, 0, 0.5f) * (0.92f + 0.2f * H(seed, i)); Tuft(b, p, 0.17f + 0.1f * H(seed + 1, i), seed + i); if (i % 4 == 1) Bloom(b, p + V(0.05f, 0, 0), 0.18f, FieldFlowers[(seed + i) % 6], 0, i); }
        }
    }
}
