// What the bags look like (Model/BagSizes.cs), sketched in tools/blender_sketch/baglook.py: the shoulder bag one starts with, a canvas knapsack
// tied shut with rope, a leather rucksack with a flap and side pockets, a wanderer's pack under a bedroll with a cup and a coil of
// rope, a pedlar's frame with drawers and a bundle, and the dwarves' strongpack bound in steel. Game metres, y up, standing on
// y = 0, fronts at -Z. For the bag's page, the shops' page and the stalls.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Bags
{
    public static class BagMeshes
    {
        static Color C(string hex) => Palette.Hex(hex);
        static Vector3 V(float x, float y, float z) => new(x, y, z);
        static Color Tone(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);
        static readonly Color Brass = C("#e3b54e"), Steel = C("#b9bec7"), Gilt = C("#f2c14e"), Hemp = C("#cba56a"), Dark = C("#474a54");
        static float[] Same(int n, float v) => Enumerable.Repeat(v, n).ToArray();

        static readonly Dictionary<string, Mesh> made = new();
        /// <summary>A bag by its id, or null: there is no such bag.</summary>
        public static Mesh Of(string id)
        {
            if (id == null) return null;
            if (made.TryGetValue(id, out var had)) return had;
            Action<MeshBuilder> shape = id switch
            {
                "bag_shoulder" => Shoulder, "bag_knapsack" => Knapsack, "bag_rucksack" => Rucksack, "bag_pack" => Pack, "bag_frame" => Frame, "bag_dwarven" => Strongpack, _ => null,
            };
            if (shape == null) return null;
            var b = new MeshBuilder();
            shape(b);
            return made[id] = b.ToMesh();
        }
        public static Node3D New(string id) { var n = new Node3D { Name = id }; n.AddChild(new MeshInstance3D { Mesh = Of(id) }); return n; }
        /// <summary>How tall it stands, and from how far (in heights) its picture is taken.</summary>
        public static (float Height, float Away) Size(string id) => id switch
        {
            "bag_shoulder" => (0.48f, 2.5f), "bag_knapsack" => (0.46f, 2.5f), "bag_rucksack" => (0.5f, 2.6f), "bag_pack" => (0.75f, 2.4f), "bag_frame" => (0.98f, 2.3f), _ => (0.9f, 2.4f),
        };

        // ---------------------------------------------------------------- what they are sewn of

        /// <summary>A stuffed bag: a superellipsoid, fuller below than above by sag.</summary>
        static void Soft(MeshBuilder b, Vector3 c, Vector3 r, float e, float m, Color col, int lat = 12, int lon = 20, float sag = 0f)
        {
            if (!Rich) { lat = Math.Max(6, lat * 2 / 3); lon = Math.Max(10, lon * 2 / 3); }
            var g = new Vector3[lat + 1, lon];
            for (int i = 0; i <= lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    float th = Mathf.Pi * i / lat, ph = Mathf.Tau * j / lon;
                    var d = V(Mathf.Sin(th) * Mathf.Sin(ph), Mathf.Cos(th), -Mathf.Sin(th) * Mathf.Cos(ph));
                    float h = Mathf.Pow(Mathf.Pow(Mathf.Abs(d.X) / r.X, e) + Mathf.Pow(Mathf.Abs(d.Z) / r.Z, e), m / e) + Mathf.Pow(Mathf.Abs(d.Y) / r.Y, m);
                    var q = d * Mathf.Pow(h, -1f / m);
                    float k = 1f - sag * q.Y / r.Y;
                    g[i, j] = c + V(q.X * k, q.Y, q.Z * k);
                }
            b.Grid(g, col, wrapU: true, inside: (i, j) => c);
        }

        /// <summary>A strap or a flap: a flat band along a path, half as wide as w at every point of it.</summary>
        static void Band(MeshBuilder b, Vector3[] path, float[] w, float th, Color col, int seg = 12) => b.Sweep(path, w, Same(path.Length, th * 0.5f), col, N(seg, 6), n: 4f);
        static void Band(MeshBuilder b, Vector3[] path, float w, float th, Color col, int seg = 12) => Band(b, path, Same(path.Length, w * 0.5f), th, col, seg);

        /// <summary>A square ring with its pin, on a strap that runs down the front.</summary>
        static void Buckle(MeshBuilder b, float x, float y, float z, float s = 1f)
        {
            using var _ = b.Of(Finish.Metal);
            if (!Rich) { b.RoundBox(V(x, y, z), V(0.04f, 0.036f, 0.008f) * s, 0.002f, Brass, 1); return; }
            foreach (int q in Sides)
            {
                b.RoundBox(V(x + q * 0.017f * s, y, z), V(0.007f * s, 0.036f * s, 0.008f), 0.002f, Brass, 1);
                b.RoundBox(V(x, y + q * 0.016f * s, z - 0.0006f), V(0.04f * s, 0.007f * s, 0.008f), 0.002f, Brass, 1);
            }
            b.RoundBox(V(x, y - 0.002f, z - 0.003f), V(0.005f * s, 0.03f * s, 0.005f), 0.001f, Brass, 1);
        }

        static void Stud(MeshBuilder b, Vector3 p, float r, Color col) { using (b.Of(Finish.Metal)) b.Sphere(p, r, col, N(6, 4), N(10, 6)); }

        /// <summary>The two straps one carries it by, on its back.</summary>
        static void Straps(MeshBuilder b, float x, float y0, float y1, float z, Color col, float w = 0.045f, float far = 0.07f)
        {
            using var _ = b.Of(Finish.Leather);
            foreach (int q in Sides)
                b.Sweep(new[] { V(q * x * 0.7f, y1, z - 0.02f), V(q * x * 0.8f, y1 - 0.01f, z + far * 0.75f), V(q * x, (y0 + y1) / 2f + 0.03f, z + far), V(q * x * 1.12f, y0 + 0.06f, z + far * 0.6f), V(q * x * 1.1f, y0, z - 0.02f) },
                    Same(5, w * 0.5f), Same(5, 0.006f), col, N(8, 6), n: 4f);
        }

        static void Stitches(MeshBuilder b, Vector3 from, Vector3 to, Color col, int k)
        {
            if (!Rich) return;
            var size = Mathf.Abs(to.X - from.X) > 0.01f ? V(0.013f, 0.004f, 0.004f) : V(0.004f, 0.013f, 0.004f);
            using var _ = b.Of(Finish.Cloth);
            for (int i = 0; i < k; i++) b.Box(from.Lerp(to, i / (k - 1f)), size, col);
        }

        /// <summary>A blanket rolled up, lying along x, its edge showing as a spiral at either end.</summary>
        static void Roll(MeshBuilder b, float y, float z, float half, float r, Color col, Color inner)
        {
            using var _ = b.Of(Finish.Cloth);
            b.Cylinder(V(-half, y, z), V(half, y, z), r, r, col, N(18, 10));
            if (!Rich) return;
            foreach (int q in Sides)
            {
                var p = new Vector3[17];
                for (int i = 0; i < p.Length; i++) { float t = i * 0.625f; p[i] = V(q * (half + 0.002f), y + Mathf.Sin(t * 0.8f) * r * (0.16f + 0.072f * t), z + Mathf.Cos(t * 0.8f) * r * (0.16f + 0.072f * t)); }
                b.Tube(p, 0.007f, inner, 5);
            }
        }

        /// <summary>A strap or a hoop round a roll.</summary>
        static void Round(MeshBuilder b, float x, float y, float z, float r, float th, Color col)
        {
            int k = N(18, 10);
            var p = new Vector3[k + 1];
            for (int i = 0; i <= k; i++) p[i] = V(x, y + Mathf.Sin(Mathf.Tau * i / k) * r, z + Mathf.Cos(Mathf.Tau * i / k) * r);
            b.Tube(p, th, col, 6, false);
        }

        // ---------------------------------------------------------------- the bags

        static void Shoulder(MeshBuilder b)
        {
            Color l = C("#9a6239"), ld = Tone(l, -0.2f);
            using (b.Of(Finish.Leather))
            {
                Soft(b, V(0, 0.135f, 0), V(0.17f, 0.135f, 0.072f), 3.4f, 3f, l, sag: 0.08f);
                Band(b, [V(0, 0.235f, 0.066f), V(0, 0.275f, 0.02f), V(0, 0.272f, -0.035f), V(0, 0.225f, -0.083f), V(0, 0.13f, -0.09f)], [0.15f, 0.158f, 0.162f, 0.165f, 0.15f], 0.014f, ld);
                Band(b, [V(0, 0.19f, -0.099f), V(0, 0.14f, -0.102f), V(0, 0.085f, -0.088f)], 0.034f, 0.008f, Tone(l, -0.38f));
                Vector3[] up = [V(-0.165f, 0.19f, 0), V(-0.175f, 0.3f, 0), V(-0.1f, 0.43f, 0.01f), V(0, 0.47f, 0.015f), V(0.1f, 0.43f, 0.01f), V(0.175f, 0.3f, 0), V(0.165f, 0.19f, 0)];
                b.Sweep(Fittings.Smooth(up, N(18, 7)), Same(N(18, 7) + 1, 0.017f), Same(N(18, 7) + 1, 0.005f), ld, 8, n: 4f);
            }
            Stitches(b, V(-0.125f, 0.142f, -0.098f), V(0.125f, 0.142f, -0.098f), C("#e8c992"), 9);
            Buckle(b, 0, 0.125f, -0.107f);
            foreach (int q in Sides) Stud(b, V(q * 0.172f, 0.19f, 0), 0.0125f, Brass);
        }

        static void Knapsack(MeshBuilder b)
        {
            Color c = C("#d3bd86"), red = C("#c8553d"), thread = C("#f7e9c8");
            using (b.Of(Finish.Cloth))
            {
                Soft(b, V(0, 0.185f, 0), V(0.185f, 0.185f, 0.145f), 2.5f, 2.5f, c, lon: 22, sag: 0.12f);
                // gathered at the neck, ruffled over it
                (float R, float Y)[] neck = [(0.125f, 0.32f), (0.075f, 0.362f), (0.05f, 0.385f), (0.053f, 0.4f), (0.088f, 0.43f), (0.105f, 0.452f), (0.094f, 0.45f), (0.05f, 0.42f), (0f, 0.4f)];
                const int m = 22;
                var g = new Vector3[neck.Length, m];
                for (int i = 0; i < neck.Length; i++)
                    for (int j = 0; j < m; j++)
                    {
                        float a = Mathf.Tau * j / m, r = neck[i].R * (1f + ((j & 1) == 1 ? 0.1f : -0.1f) * (0.4f + i * 0.1f));
                        g[i, j] = V(Mathf.Sin(a) * r, neck[i].Y, -Mathf.Cos(a) * r * 0.85f);
                    }
                b.Grid(g, c, wrapU: true, inside: (i, j) => i < 6 ? V(0, neck[i].Y, 0) : V(0, neck[i].Y - 0.1f, 0));
                using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(9f)), V(0.055f, 0.19f, -0.14f))))
                {
                    b.RoundBox(Vector3.Zero, V(0.105f, 0.095f, 0.014f), 0.005f, red, 1);
                    foreach (int q in Sides) { Stitches(b, V(-0.042f, q * 0.04f, -0.008f), V(0.042f, q * 0.04f, -0.008f), thread, 5); Stitches(b, V(q * 0.046f, -0.026f, -0.008f), V(q * 0.046f, 0.026f, -0.008f), thread, 3); }
                }
            }
            using (b.Of(Finish.Straw))
            {
                for (int k = 0; k < N(3, 1); k++) b.Lathe(V(0, 0.383f + 0.011f * k, 0), [new(0.05f, -0.007f), new(0.059f, 0), new(0.05f, 0.007f)], Tone(Hemp, -0.05f * k), 16, 0.88f);
                foreach (int q in Sides)
                {
                    if (Rich) b.Tube(Fittings.Smooth([V(q * 0.006f, 0.395f, -0.056f), V(q * 0.045f, 0.42f, -0.08f), V(q * 0.07f, 0.395f, -0.085f), V(q * 0.035f, 0.375f, -0.075f), V(q * 0.004f, 0.39f, -0.06f)], 12), 0.006f, Hemp, 6);
                    b.Tube([V(q * 0.006f, 0.388f, -0.06f), V(q * 0.03f, 0.34f, -0.125f), V(q * 0.036f, 0.29f, -0.15f)], 0.006f, Hemp, N(6, 4));
                    b.Lump(V(q * 0.036f, 0.284f, -0.152f), V(0.011f, 0.013f, 0.011f), Hemp, 3, N(1, 0), 0.1f);
                }
            }
            Straps(b, 0.1f, 0.05f, 0.33f, 0.115f, Hemp, 0.026f);
        }

        static void Rucksack(MeshBuilder b)
        {
            Color l = C("#a8582f"), ld = Tone(l, -0.24f), ll = Tone(l, 0.14f), strap = C("#5a3320");
            using (b.Of(Finish.Leather))
            {
                Soft(b, V(0, 0.225f, 0), V(0.195f, 0.225f, 0.135f), 3.4f, 3.4f, l, lon: 24, sag: 0.05f);
                foreach (int q in Sides)
                {
                    Soft(b, V(q * 0.205f, 0.15f, 0.005f), V(0.052f, 0.1f, 0.085f), 3f, 3f, ll, 8, 14);
                    Band(b, [V(q * 0.18f, 0.247f, 0), V(q * 0.225f, 0.244f, 0), V(q * 0.262f, 0.195f, 0)], [0.07f, 0.072f, 0.06f], 0.012f, ld, 10);
                }
                Soft(b, V(0, 0.135f, -0.135f), V(0.125f, 0.095f, 0.04f), 3.6f, 3.4f, ll, 8, 18);
                Band(b, [V(0, 0.4f, 0.13f), V(0, 0.455f, 0.06f), V(0, 0.462f, -0.05f), V(0, 0.415f, -0.135f), V(0, 0.32f, -0.158f), V(0, 0.245f, -0.152f)], [0.155f, 0.175f, 0.19f, 0.195f, 0.19f, 0.165f], 0.018f, ld, 14);
                Band(b, [V(0, 0.225f, -0.155f), V(0, 0.228f, -0.18f), V(0, 0.17f, -0.187f)], [0.118f, 0.125f, 0.11f], 0.012f, ld);
                foreach (int q in Sides) Band(b, [V(q * 0.09f, 0.36f, -0.166f), V(q * 0.09f, 0.25f, -0.17f), V(q * 0.09f, 0.2f, -0.188f), V(q * 0.09f, 0.11f, -0.18f)], 0.03f, 0.008f, strap);
                b.Tube(Fittings.Smooth([V(-0.05f, 0.455f, 0.06f), V(-0.045f, 0.495f, 0.06f), V(0.045f, 0.495f, 0.06f), V(0.05f, 0.455f, 0.06f)], N(10, 4)), 0.009f, ld, N(8, 5));
            }
            Stitches(b, V(-0.14f, 0.262f, -0.164f), V(0.14f, 0.262f, -0.164f), C("#f0d3a0"), 11);
            foreach (int q in Sides) { Buckle(b, q * 0.09f, 0.215f, -0.196f); Stud(b, V(q * 0.266f, 0.2f, 0), 0.011f, Brass); }
            Straps(b, 0.115f, 0.05f, 0.42f, 0.115f, ld, 0.05f);
        }

        static void Pack(MeshBuilder b)
        {
            Color g = C("#4f7a52"), gd = Tone(g, -0.2f), l = C("#7a4a2a"), ld = Tone(l, -0.25f), red = C("#c8453a"), white = C("#f3e7cf");
            using (b.Of(Finish.Cloth))
            {
                Soft(b, V(0, 0.29f, 0), V(0.225f, 0.28f, 0.16f), 3.4f, 3.6f, g, lon: 24, sag: 0.05f);
                Band(b, [V(0, 0.5f, 0.15f), V(0, 0.565f, 0.07f), V(0, 0.57f, -0.06f), V(0, 0.52f, -0.16f), V(0, 0.41f, -0.182f), V(0, 0.335f, -0.176f)], [0.18f, 0.2f, 0.215f, 0.22f, 0.215f, 0.19f], 0.02f, gd, 14);
                foreach (int q in Sides) Soft(b, V(q * 0.1f, 0.17f, -0.168f), V(0.085f, 0.1f, 0.045f), 3.4f, 3.2f, Tone(g, 0.12f), 8, 16);
                foreach (float x in new[] { -0.19f, 0f, 0.19f }) b.Cylinder(V(x - 0.022f, 0.655f, 0), V(x + 0.022f, 0.655f, 0), 0.0878f, 0.0878f, white, N(18, 10), false, false);
            }
            Roll(b, 0.655f, 0f, 0.25f, 0.085f, red, white);
            using (b.Of(Finish.Leather))
            {
                Soft(b, V(0, 0.11f, 0), V(0.236f, 0.115f, 0.172f), 3.8f, 3.2f, l, 8, 24);
                Band(b, [V(0, 0.35f, -0.192f), V(0, 0.333f, -0.191f), V(0, 0.322f, -0.185f)], 0.39f, 0.012f, l);
                foreach (int q in Sides)
                {
                    Band(b, [V(q * 0.1f, 0.262f, -0.15f), V(q * 0.1f, 0.268f, -0.195f), V(q * 0.1f, 0.2f, -0.217f)], [0.075f, 0.082f, 0.07f], 0.012f, l);
                    Band(b, [V(q * 0.13f, 0.555f, -0.09f), V(q * 0.13f, 0.5f, -0.19f), V(q * 0.13f, 0.4f, -0.2f), V(q * 0.13f, 0.29f, -0.198f)], 0.032f, 0.008f, ld);
                    Round(b, q * 0.11f, 0.655f, 0f, 0.093f, 0.009f, ld);
                }
                b.Sweep([V(0.2f, 0.432f, 0), V(0.268f, 0.43f, 0), V(0.276f, 0.36f, 0)], Same(3, 0.016f), Same(3, 0.005f), l, N(8, 6), n: 4f);
                b.Sweep([V(-0.2f, 0.42f, 0), V(-0.25f, 0.41f, 0), V(-0.262f, 0.37f, 0)], Same(3, 0.012f), Same(3, 0.004f), l, N(8, 6), n: 4f);
            }
            foreach (int q in Sides) { Stud(b, V(q * 0.1f, 0.213f, -0.222f), 0.0115f, Brass); Buckle(b, q * 0.13f, 0.375f, -0.21f); if (Rich) Buckle(b, q * 0.11f, 0.655f, -0.103f, 0.8f); }
            // a coil of rope on one side, a tin cup on the other
            using (b.Of(Finish.Straw))
                for (int k = 0; k < N(4, 2); k++)
                {
                    var p = new Vector3[17];
                    for (int i = 0; i <= 16; i++) { float t = Mathf.Tau * i / 16f; p[i] = V(0.245f + 0.011f * (k % 2), 0.33f - 0.01f * k + Mathf.Sin(t) * (0.085f - 0.006f * k), Mathf.Cos(t) * (0.06f - 0.005f * k)); }
                    b.Tube(p, 0.0095f, Tone(Hemp, -0.07f * (k % 2)), N(6, 4), false);
                }
            using (b.Of(Finish.Metal))
            using (b.PushXf(new Transform3D(new Basis(Vector3.Back, Mathf.DegToRad(-8f)), V(-0.275f, 0.29f, 0))))
            {
                b.Lathe(Vector3.Zero, [new(0, 0), new(0.038f, 0), new(0.042f, 0.006f), new(0.046f, 0.075f), new(0.05f, 0.08f), new(0.045f, 0.08f), new(0.04f, 0.008f), new(0, 0.006f)], Steel, N(16, 9));
                b.Tube(Fittings.Smooth([V(0, 0.066f, -0.044f), V(0, 0.07f, -0.076f), V(0, 0.03f, -0.078f), V(0, 0.016f, -0.042f)], N(9, 3)), 0.005f, Steel, N(6, 4));
            }
            Straps(b, 0.13f, 0.06f, 0.5f, 0.14f, l, 0.056f);
        }

        static void Frame(MeshBuilder b)
        {
            Color w = C("#a8743e"), wl = C("#d9a76a"), wd = C("#6f4526"), teal = C("#2f8f8a"), cream = C("#f0dcae"), orange = C("#d9803a"), violet = C("#8a6fd0"), yellow = C("#f2c14e");
            using (b.Of(Finish.Wood))
            {
                foreach (int q in Sides)
                {
                    b.Beam(V(q * 0.23f, 0, 0.13f), V(q * 0.2f, 0.93f, 0.15f), 0.036f, 0.036f, wd);
                    b.Lathe(V(q * 0.2f, 0.93f, 0.15f), [new(0, -0.01f), new(0.024f, -0.004f), new(0.027f, 0.014f), new(0.014f, 0.034f), new(0, 0.04f)], wl, N(10, 6));
                    b.Beam(V(q * 0.215f, 0.02f, -0.13f), V(q * 0.215f, 0.05f, 0.13f), 0.032f, 0.032f, wd);
                    b.Beam(V(q * 0.215f, 0.05f, -0.135f), V(q * 0.215f, 0, -0.135f), 0.036f, 0.036f, wd);
                }
                foreach (float y in new[] { 0.52f, 0.7f, 0.86f }) b.Beam(V(-0.215f, y, 0.147f), V(0.215f, y, 0.147f), 0.03f, 0.022f, w);
                // the chest of drawers
                b.RoundBox(V(0, 0.245f, -0.005f), V(0.44f, 0.4f, 0.25f), 0.014f, w, N(2, 1));
                b.RoundBox(V(0, 0.452f, -0.01f), V(0.48f, 0.028f, 0.285f), 0.01f, wl, N(2, 1));
                b.RoundBox(V(0, 0.05f, -0.01f), V(0.47f, 0.028f, 0.275f), 0.01f, wl, N(2, 1));
                Color[] face = [cream, teal, orange];
                for (int r = 0; r < 3; r++)
                    for (int c = 0; c < 2; c++)
                    {
                        float x = -0.103f + 0.206f * c, y = 0.375f - 0.122f * r;
                        b.RoundBox(V(x, y, -0.13f), V(0.188f, 0.106f, 0.016f), 0.006f, wd, 1);
                        b.RoundBox(V(x, y, -0.138f), V(0.166f, 0.084f, 0.016f), 0.006f, face[(r + 2 * c) % 3], 1);
                        Stud(b, V(x, y, -0.156f), 0.012f, Brass);
                    }
            }
            using (b.Of(Finish.Metal)) foreach (int q in Sides) foreach (float y in new[] { 0.09f, 0.41f }) b.RoundBox(V(q * 0.205f, y, -0.118f), V(0.04f, 0.05f, 0.02f), 0.004f, Brass, 1);
            using (b.Of(Finish.Cloth))
            {
                // a bundle in a spotted cloth, knotted on top, and rolls of cloth beside it
                var o = V(-0.055f, 0.585f, 0f);
                Soft(b, o, V(0.155f, 0.125f, 0.125f), 2.4f, 2.4f, teal, 10, 20, 0.1f);
                for (int k = 0; k < N(9, 0); k++)
                {
                    float a = 2.4f * k, y = -0.6f + 1.2f * k / 8f, rr = Mathf.Sqrt(1f - y * y * 0.8f), s = 1f - 0.1f * y;
                    b.Lump(o + V(Mathf.Sin(a) * rr * 0.152f * s, y * 0.12f, -Mathf.Cos(a) * rr * 0.122f * s), V(0.017f, 0.017f, 0.012f), cream, k, 1, 0f);
                }
                foreach (int q in Sides) b.Sweep([V(-0.055f + q * 0.008f, 0.705f, -0.02f), V(-0.055f + q * 0.06f, 0.765f, -0.03f), V(-0.055f + q * 0.1f, 0.775f, -0.01f), V(-0.055f + q * 0.13f, 0.74f, 0)], [0.012f, 0.03f, 0.034f, 0.004f], [0.01f, 0.012f, 0.01f, 0.003f], Tone(teal, 0.1f), N(8, 5));
                b.Lump(V(-0.055f, 0.712f, -0.02f), V(0.03f, 0.024f, 0.026f), Tone(teal, 0.14f), 5, N(1, 0), 0.05f);
                (float X, float Z, float H, Color C)[] rolls = [(0.135f, 0.02f, 0.37f, orange), (0.195f, 0.05f, 0.31f, violet), (0.15f, -0.06f, 0.27f, yellow)];
                for (int k = 0; k < rolls.Length; k++)
                {
                    var (x, z, h, c) = rolls[k];
                    var top = V(x + 0.01f * k, 0.465f + h, z + 0.02f);
                    b.Cylinder(V(x, 0.465f, z), top, 0.036f, 0.036f, c, N(14, 8));
                    if (!Rich) continue;
                    var p = new Vector3[13];
                    for (int i = 0; i < p.Length; i++) { float t = 1f + i * 0.67f; p[i] = top + V(Mathf.Cos(t * 0.9f), 0, Mathf.Sin(t * 0.9f)) * (0.0033f * t) + V(0, 0.001f, 0); }
                    b.Tube(p, 0.004f, Tone(c, 0.4f), 4);
                }
            }
            using (b.Of(Finish.Straw)) b.Tube(Fittings.Smooth([V(0.21f, 0.56f, 0.14f), V(0.215f, 0.57f, -0.02f), V(0.16f, 0.575f, -0.108f), V(0.08f, 0.575f, -0.114f), V(-0.055f, 0.585f, -0.136f), V(-0.16f, 0.58f, -0.106f), V(-0.216f, 0.57f, -0.02f), V(-0.215f, 0.56f, 0.14f)], N(24, 8)), 0.008f, Hemp, N(6, 4));
            // a lantern on an arm
            using (b.Of(Finish.Metal))
            {
                b.Tube(Fittings.Smooth([V(-0.2f, 0.9f, 0.14f), V(-0.235f, 0.93f, 0.05f), V(-0.25f, 0.925f, -0.05f), V(-0.25f, 0.88f, -0.06f)], N(10, 4)), 0.008f, Dark, N(6, 4));
                b.Lathe(V(-0.25f, 0.76f, -0.06f), [new(0, 0), new(0.036f, 0), new(0.038f, 0.012f), new(0.03f, 0.018f), new(0.03f, 0.085f), new(0.042f, 0.09f), new(0.02f, 0.118f), new(0, 0.125f)], Dark, 8);
            }
            using (b.Of(Finish.Glass)) b.Lathe(V(-0.25f, 0.779f, -0.06f), [new(0.0335f, 0), new(0.0345f, 0.03f), new(0.0335f, 0.062f)], C("#ffd27a"), 8);
            Straps(b, 0.12f, 0.12f, 0.68f, 0.15f, C("#7a4a2a"), 0.055f);
        }

        static void Strongpack(MeshBuilder b)
        {
            Color n = C("#3d4c74"), nd = Tone(n, -0.28f), l = C("#6a4028"), ld = Tone(l, -0.25f);
            using (b.Of(Finish.Leather)) Soft(b, V(0, 0.36f, 0), V(0.275f, 0.35f, 0.185f), 5f, 5f, n, 14, 28);
            using (b.Of(Finish.Metal))
            {
                b.RoundBox(V(0, 0.035f, 0), V(0.52f, 0.07f, 0.36f), 0.02f, Steel, N(2, 1));
                foreach (int q in Sides) foreach (int s in Sides) b.RoundBox(V(q * 0.24f, 0.035f, s * 0.165f), V(0.085f, 0.09f, 0.06f), 0.016f, Gilt, N(2, 1));
                // steel bands round it, riveted
                int m = N(28, 20);
                Vector3 At(float a, float o, float y)
                {
                    float c = Mathf.Sin(a), s = -Mathf.Cos(a), r = Mathf.Pow(Mathf.Pow(Mathf.Abs(c) / (0.275f + o), 5f) + Mathf.Pow(Mathf.Abs(s) / (0.185f + o), 5f), -0.2f);
                    return V(c * r, y, s * r);
                }
                foreach (float y in new[] { 0.2f, 0.5f })
                {
                    (float H, float O)[] rim = [(-0.024f, 0f), (-0.02f, 0.01f), (0.02f, 0.01f), (0.024f, 0f)];
                    var g = new Vector3[4, m];
                    for (int i = 0; i < 4; i++) for (int j = 0; j < m; j++) g[i, j] = At(Mathf.Tau * j / m, rim[i].O, y + rim[i].H);
                    b.Grid(g, Steel, wrapU: true, inside: (i, j) => V(0, y, 0));
                    if (!Rich) continue;
                    foreach (float x in new[] { -0.2f, -0.1f, 0.1f, 0.2f }) Stud(b, V(x, y, -0.196f), 0.0095f, Gilt);
                    foreach (int q in Sides) foreach (int s in Sides) Stud(b, V(q * 0.286f, y, s * 0.07f), 0.0095f, Gilt);
                }
            }
            // the lid: a heavy flap with a gold edge, held by a clasp with an ember in it
            using (b.Of(Finish.Leather))
            {
                Band(b, [V(0, 0.62f, 0.185f), V(0, 0.715f, 0.14f), V(0, 0.74f, 0), V(0, 0.715f, -0.14f), V(0, 0.62f, -0.205f), V(0, 0.47f, -0.215f), V(0, 0.395f, -0.21f)], [0.25f, 0.27f, 0.275f, 0.275f, 0.27f, 0.26f, 0.215f], 0.026f, nd, 14);
                foreach (int q in Sides)
                {
                    Soft(b, V(q * 0.3f, 0.345f, 0), V(0.058f, 0.115f, 0.11f), 4f, 4f, l, 8, 16);
                    Band(b, [V(q * 0.285f, 0.455f, 0), V(q * 0.335f, 0.45f, 0), V(q * 0.366f, 0.385f, 0)], [0.095f, 0.098f, 0.085f], 0.016f, ld, 10);
                }
            }
            var o = V(0, 0.47f, -0.232f);
            Vector3[,] Hex((float R, float Z)[] ring, float turn)
            {
                var g = new Vector3[ring.Length, 6];
                for (int i = 0; i < ring.Length; i++) for (int j = 0; j < 6; j++) { float a = Mathf.Tau * j / 6f + turn; g[i, j] = o + V(Mathf.Cos(a) * ring[i].R, Mathf.Sin(a) * ring[i].R, ring[i].Z); }
                return g;
            }
            using (b.Of(Finish.Metal))
            {
                b.Tube([V(-0.262f, 0.64f, -0.212f), V(-0.262f, 0.5f, -0.23f), V(-0.222f, 0.392f, -0.224f), V(0, 0.372f, -0.226f), V(0.222f, 0.392f, -0.224f), V(0.262f, 0.5f, -0.23f), V(0.262f, 0.64f, -0.212f)], 0.009f, Gilt, N(6, 4));
                b.Grid(Hex([(0.082f, 0.01f), (0.08f, -0.01f), (0.068f, -0.018f), (0.05f, -0.014f), (0f, -0.014f)], 0f), Gilt, wrapU: true, inside: (i, j) => o + V(0, 0, 0.05f));
                foreach (int q in Sides)   // a rune either side of it
                {
                    float x = q * 0.165f, z = -0.2275f;
                    b.Beam(V(x, 0.55f, z), V(x, 0.42f, z), 0.011f, 0.011f, Gilt);
                    b.Beam(V(x, 0.55f, z), V(x + q * 0.035f, 0.515f, z), 0.011f, 0.0105f, Gilt);
                    b.Beam(V(x, 0.505f, z), V(x + q * 0.035f, 0.47f, z), 0.011f, 0.0105f, Gilt);
                    Stud(b, V(q * 0.371f, 0.395f, 0), 0.013f, Gilt);
                }
            }
            using (b.Of(Finish.Gloss)) b.Grid(Hex([(0.046f, -0.013f), (0.036f, -0.03f), (0.018f, -0.038f), (0f, -0.038f)], 0.5f), C("#ff8a3a"), wrapU: true, inside: (i, j) => o + V(0, 0, 0.05f));
            Roll(b, 0.815f, 0.01f, 0.24f, 0.078f, l, C("#efe0c4"));
            using (b.Of(Finish.Metal)) foreach (int q in Sides) { Round(b, q * 0.14f, 0.812f, 0.01f, 0.087f, 0.011f, Steel); Stud(b, V(q * 0.14f, 0.815f, -0.09f), 0.013f, Gilt); }
            Straps(b, 0.15f, 0.08f, 0.62f, 0.17f, l, 0.07f, 0.08f);
        }
    }
}
