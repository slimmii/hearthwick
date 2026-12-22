// What makes Nerissa's shack hers (sketched in tools/blender_sketch/shorelook.py): a crest of shells over the porch, the
// upturned boat's bow curled round a gilt ball with an eye painted either side of it, a stovepipe, a gilt fish that shows
// the wind, rope rails between posts of driftwood, glass floats in their nets, weed and barnacles on the stilts, a ship's
// wheel on the back wall; and what lies round it in the sand: an anchor, a sand castle, a barrel of rods, corals the tide
// left, shells and starfish, tufts of marram grass. In the shack's frame (ShackMeshes.cs). `Ground` gives the sand's
// height at a point of that frame.
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Building;
using Hearthwick.Shack.Model;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Shack
{
    public static class ShackDress
    {
        const float W = ShackSpot.W, Dp = ShackSpot.D, Porch = ShackSpot.Porch, Deck = ShackSpot.Deck, Wall = ShackSpot.Wall;
        const float Front = -Dp / 2 - Porch, HullZ = -Porch / 2 + 0.1f;
        /// <summary>Where the rope rails' posts by the steps stand (x either way, z), and how high the rails are.</summary>
        public const float GateX = 0.98f, RailZ = Front + 0.14f, RailH = 0.9f;
        /// <summary>What one bumps into on the sand: where, how wide, how high.</summary>
        public static readonly (Vector2 At, float R, float H)[] Things = { (new(W / 2 + 0.62f, -0.9f), 0.42f, 1f), (new(-1.95f, Front - 0.4f), 0.16f, 1.1f), (new(2.0f, Front - 0.85f), 0.36f, 0.32f) };

        static readonly Vector3 Z = Vector3.Back;
        static readonly Color Hemp = Palette.Hex("#c9ab78"), Drift = Palette.Hex("#a8957b"), DriftPale = Palette.Hex("#c7b79d"), Keel = Palette.Hex("#6b4129"), Sand = Palette.Hex("#e8d29a"), Pearl = Palette.Hex("#fdf3ea"), Red = Palette.Hex("#c8463a");
        static readonly Color[] Weeds = { Palette.Hex("#4f7a3a"), Palette.Hex("#6b8f3f"), Palette.Hex("#7d6a2f") }, Corals = { Palette.Hex("#f2806b"), Palette.Hex("#f3a0b4"), Palette.Hex("#f7c26a") };
        static readonly Color[] Floats = { Palette.Hex("#4fc79a"), Palette.Hex("#58b4ea"), Palette.Hex("#f5b04a") };
        static readonly Color[] Shells = { Palette.Hex("#f7d9c4"), Palette.Hex("#f2b8a0"), Palette.Hex("#f6ece0"), Palette.Hex("#e8a6a0"), Palette.Hex("#d9c6e8") };

        public static void Build(MeshBuilder b, Func<float, float, float> ground)
        {
            Crest(b);
            Bow(b);
            Pipe(b);
            Rails(b);
            Stilts(b);
            Wheel(b, V(-1.25f, Deck + 1.25f, Dp / 2 + 0.11f), -X, Z, 0.48f);
            Shore(b, ground);
        }

        // ------------------------------------------------------------------ the boat's own

        static void Crest(MeshBuilder b)
        {
            var c = V(0, Deck + Wall + 0.07f, HullZ - 3.13f);
            BuildingMesher.Scallop(b, c, Y, Fwd, 0.64f, Shells[1], N(11, 7), 2.5f, 0.2f, 0.03f, N(44, 14), N(6, 3));
            b.Sphere(c + V(0, 0.1f, -0.15f), 0.085f, Pearl, N(8, 4), N(12, 7));
            foreach (int s in Sides)
            {
                BuildingMesher.Starfish(b, c + V(s * 0.76f, 0.14f, 0.02f), Fwd, Corals[s < 0 ? 2 : 0], 0.18f);
                using (b.Of(Finish.Metal)) b.Scroll(c + V(s * 1.08f, 0.09f, 0.01f), X * s, Y, 0.1f, 0.016f, 3f, 1.2f, 0.024f, Brass);
                BuildingMesher.Scallop(b, c + V(s * 1.46f, 0.0f, 0.02f), Y, Fwd, 0.22f, Shells[4], 7, 2.4f, 0.2f, 0.02f, N(28, 10), N(4, 2));
                if (Rich) b.Scroll(c + V(s * 1.84f, 0.06f, 0.05f), X * s, Y, 0.07f, 0.012f, 3f, 1.2f, 0.018f, Brass, 12, 4);
            }
        }

        /// <summary>A spiral winding in round c from radius r, starting along u and turning toward v.</summary>
        internal static Vector3[] Curl(Vector3 c, Vector3 u, Vector3 v, float r, float turns, int n)
        {
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float a = Mathf.Tau * turns * i / n, q = r * (1f - 0.86f * i / n); p[i] = c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * q; }
            return p;
        }

        /// <summary>The eye painted at a boat's bow so that it finds its way: u forward along the planks, n out of them.</summary>
        internal static void Eye(MeshBuilder b, Vector3 c, Vector3 u, Vector3 v, Vector3 n, float r, Color iris)
        {
            int m = N(14, 8);
            void Almond(float w, float h, float up, Color col)
            {
                var p = new Vector3[m];
                for (int i = 0; i < m; i++) { float a = Mathf.Tau * i / m; p[i] = c + u * (Mathf.Cos(a) * w * r) + v * (Mathf.Sin(a) * h * r * (1f - 0.3f * Mathf.Cos(a))) + n * up; }
                b.Fan(col, n, p);
            }
            void Disc(float q, float up, Color col)
            {
                var p = new Vector3[m];
                for (int i = 0; i < m; i++) { float a = Mathf.Tau * i / m; p[i] = c + u * ((Mathf.Cos(a) * q + 0.1f) * r) + v * (Mathf.Sin(a) * q * r) + n * up; }
                b.Fan(col, n, p);
            }
            Almond(1.25f, 0.8f, 0.004f, Palette.Ink); Almond(1.08f, 0.64f, 0.007f, Linen);
            Disc(0.5f, 0.01f, iris); Disc(0.25f, 0.013f, Palette.Ink);
            b.Fan(Colors.White, n, [c + u * r * 0.28f + v * r * 0.18f + n * 0.016f, c + u * r * 0.42f + v * r * 0.2f + n * 0.016f, c + u * r * 0.38f + v * r * 0.36f + n * 0.016f, c + u * r * 0.26f + v * r * 0.32f + n * 0.016f]);
            if (Rich) b.Sweep(new[] { c - u * r * 1.2f + v * r * 0.75f + n * 0.008f, c - u * r * 0.2f + v * r * 1.2f + n * 0.01f, c + u * r * 1.1f + v * r * 0.95f + n * 0.008f }, new[] { 0.09f * r, 0.15f * r, 0.04f * r }, Same(0.008f, 3), Brass, 5, new[] { n });
        }

        static void Bow(MeshBuilder b)
        {
            var top = ShackMeshes.HullAt(1f, 0f, 0.05f);
            var q = top + V(0.02f, 0.22f, 0);
            var curl = Curl(q, -Y, X, 0.17f, 1.3f, N(18, 9));
            var path = new Vector3[3 + curl.Length]; var w = new float[path.Length]; var d = new float[path.Length];
            path[0] = top + V(-0.4f, -0.02f, 0); path[1] = top + V(-0.24f, 0f, 0); path[2] = top + V(-0.1f, 0.03f, 0);
            for (int i = 0; i < path.Length; i++) { if (i > 2) path[i] = curl[i - 3]; float t = Mathf.Max(0, i - 2) / (float)curl.Length; w[i] = 0.09f - 0.05f * t; d[i] = 0.08f - 0.045f * t; }
            using (b.Of(Finish.Wood)) b.Sweep(path, w, d, Keel, N(9, 5), new[] { Z });
            b.Sphere(q, 0.055f, Brass, N(7, 4), N(10, 6));
            foreach (int s in Sides)
            {
                Vector3 p = ShackMeshes.HullAt(0.78f, s * 0.7f, 0.03f), a = ShackMeshes.HullAt(0.72f, s * 0.7f, 0.03f), c = ShackMeshes.HullAt(0.84f, s * 0.7f, 0.03f), e = ShackMeshes.HullAt(0.78f, s * 0.62f, 0.03f);
                var u = (c - a).Normalized(); var n = u.Cross(e - p).Normalized(); if (n.Z * s < 0f) n = -n;
                var v = n.Cross(u); if (v.Y < 0f) v = -v;
                Eye(b, p + n * 0.02f, u, v, n, 0.13f, Palette.Hex("#2f7f9a"));
            }
        }

        static void Pipe(MeshBuilder b)
        {
            var p = ShackMeshes.HullAt(-0.52f, 0.3f, -0.1f);
            using (b.Of(Finish.Metal))
            {
                b.Cylinder(p, p + Y * 0.72f, 0.1f, 0.1f, Iron, N(12, 7));
                Turn(b, p, Iron, 12, 0.22f, 0.02f, 0.17f, 0.12f, 0.1f, 0.16f);
                Turn(b, p, Iron.Lightened(0.1f), 12, 0.1f, 0.66f, 0.118f, 0.67f, 0.124f, 0.72f, 0.112f, 0.74f, 0.085f, 0.74f, 0.085f, 0.6f, 0, 0.6f);
                if (Rich) for (int k = 0; k < 3; k++) { var d = D(k * 2.1f); b.Beam(p + d * 0.1f + Y * 0.7f, p + d * 0.15f + Y * 0.84f, 0.012f, 0.012f, Iron); }
                Turn(b, p + Y * 0.8f, Iron.Lightened(0.05f), 12, 0.05f, 0.015f, 0.2f, 0f, 0.12f, 0.1f, 0, 0.14f);
                // the fish on its mast
                p = ShackMeshes.HullAt(0.12f, 0f, 0.1f);
                b.Cylinder(p - Y * 0.1f, p + Y * 0.85f, 0.022f, 0.016f, Keel, N(7, 5));
                b.Sphere(p + Y * 0.88f, 0.034f, Brass, N(6, 4), N(8, 5));
                var f = p + Y * 0.72f;
                Loft(b, Brass, 9, new[] { f + X * 0.3f, f + X * 0.22f, f + X * 0.06f, f - X * 0.1f, f - X * 0.2f }, new[] { 0.01f, 0.05f, 0.095f, 0.06f, 0.025f }, 0.32f, Z);
                foreach (int s in Sides)
                {
                    b.Fan(Brass, Z * s, [f + V(-0.19f, 0.02f, 0), f + V(-0.33f, 0.12f, 0), f + V(-0.28f, 0, 0), f + V(-0.33f, -0.12f, 0), f + V(-0.19f, -0.02f, 0)]);
                    b.Fan(Brass, Z * s, [f + V(0.1f, 0.08f, 0), f + V(0.02f, 0.15f, 0), f + V(-0.1f, 0.13f, 0), f + V(-0.06f, 0.06f, 0)]);
                    b.Sphere(f + V(0.2f, 0.015f, s * 0.016f), 0.012f, Palette.Ink, 4, 6);
                }
            }
        }

        /// <summary>A ship's wheel against a face.</summary>
        static void Wheel(MeshBuilder b, Vector3 c, Vector3 u, Vector3 n, float r)
        {
            var v = n.Cross(u);
            void Round(float q, float w, float d, Color col, float up)
            {
                int m = N(20, 10); var p = new Vector3[m + 1];
                for (int i = 0; i <= m; i++) { float a = Mathf.Tau * i / m; p[i] = c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * (r * q) + n * up; }
                b.Sweep(p, Same(d * r, m + 1), Same(w * r, m + 1), col, N(6, 4), new[] { n }, 3f, false);
            }
            using (b.Of(Finish.Wood))
            {
                Round(0.68f, 0.06f, 0.08f, Palette.Wood, 0f); Round(0.2f, 0.06f, 0.07f, Palette.Wood, 0f);
                for (int k = 0; k < 8; k++)
                {
                    float a = Mathf.Tau * k / 8f; var d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    if (Rich) Loft(b, Palette.WoodLight, 6, new[] { d * 0.15f, d * 0.32f, d * 0.45f, d * 0.6f, d * 0.76f, d * 0.84f, d * 0.94f, d }.At(c, r), new[] { 0.05f * r, 0.035f * r, 0.055f * r, 0.035f * r, 0.03f * r, 0.05f * r, 0.055f * r, 0.03f * r });
                    else b.Beam(c + d * r * 0.1f, c + d * r, 0.07f * r, 0.07f * r, Palette.WoodLight);
                }
            }
            if (Rich) Round(0.68f, 0.018f, 0.018f, Brass, 0.066f * r);
            Rosette(b, c + n * 0.07f * r, u, n, r * 0.19f, Brass, Linen, 8);
        }

        static Vector3[] At(this Vector3[] p, Vector3 c, float r) { for (int i = 0; i < p.Length; i++) p[i] = c + p[i] * r; return p; }

        // ------------------------------------------------------------------ the porch

        static void Sagging(MeshBuilder b, Vector3 a, Vector3 c, float drop, float r = 0.024f)
        {
            int n = N(9, 4); var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = a.Lerp(c, t) - Y * (drop * 4f * t * (1f - t)); }
            b.Rope(p, r, Hemp, N(6, 4));
        }

        /// <summary>A glass float in its net of rope, hung on `hang` of cord.</summary>
        static void Float(MeshBuilder b, Vector3 p, float r, Color col, float hang)
        {
            using (b.Of(Finish.Gloss)) b.Sphere(p, r, col, N(10, 5), N(14, 8));
            if (hang > 0f) b.Tube(new[] { p + Y * r, p + Y * (r + hang) }, 0.008f, Hemp, 4);
            if (!Rich) return;
            for (int k = 0; k < 6; k++)
                foreach (int s in Sides)
                {
                    var q = new Vector3[8];
                    for (int i = 0; i < 8; i++) { float t = Mathf.Pi * i / 7f; q[i] = p + (Y * Mathf.Cos(t) + D(Mathf.Tau * k / 6f + s * 0.5f * Mathf.Sin(t * 2f)) * Mathf.Sin(t)) * (r + 0.005f); }
                    b.Tube(q, 0.006f, Hemp, 3, false);
                }
            Turn(b, p + Y * r, Hemp, 7, 0, 0.05f, 0.022f, 0.035f, 0.024f, 0f, 0.012f, -0.008f);
        }

        static void Rails(MeshBuilder b)
        {
            foreach (int s in Sides)
            {
                Vector3 a = V(s * GateX, Deck, RailZ), c = V(s * (W / 2 - 0.04f), Deck, Front + 0.2f), e = V(s * (W / 2 - 0.04f), Deck, -Dp / 2 - 0.06f);
                b.Limb(new[] { a - Y * 0.1f, a + V(s * 0.012f, 0.5f, 0), a + Y * 0.98f }, new[] { 0.058f, 0.05f, 0.056f }, Drift, N(9, 6), seed: 700 + s);
                Turn(b, a + Y * 0.98f, DriftPale, 9, 0.06f, 0, 0.07f, 0.02f, 0.05f, 0.05f, 0, 0.07f);
                for (int k = 0; k < N(3, 1); k++) { Ring(b, a + Y * (0.8f + 0.035f * k), 0.06f, 0.018f, Hemp, N(10, 7), 5); Ring(b, a + Y * (0.42f + 0.035f * k), 0.058f, 0.018f, Hemp, N(10, 7), 5); }
                Sagging(b, a + Y * 0.83f, c + Y * 0.83f, 0.15f); Sagging(b, a + Y * 0.45f, c + Y * 0.45f, 0.11f);
                Sagging(b, c + Y * 0.83f, e + Y * 0.83f, 0.17f); Sagging(b, c + Y * 0.45f, e + Y * 0.45f, 0.12f);
                for (int k = 0; k < N(3, 1); k++) foreach (float h in new[] { 0.8f, 0.42f }) Ring(b, c + Y * (h + 0.035f * k), 0.115f, 0.018f, Hemp, N(12, 7), 5);
                Float(b, a.Lerp(c, 0.5f) + V(0, 0.5f, -0.04f), 0.1f, Floats[s < 0 ? 0 : 1], 0f);
                // a pot of thrift by the steps
                var p = V(s * 1.28f, Deck, RailZ + 0.28f);
                using (b.Of(Finish.Clay)) Turn(b, p, Terracotta, 14, 0.09f, 0, 0.13f, 0.16f, 0.15f, 0.17f, 0.15f, 0.21f, 0.12f, 0.21f, 0.11f, 0.17f, 0, 0.17f);
                Tuft(b, p + Y * 0.17f, 0.2f, 720 + s);
                for (int k = 0; k < N(7, 3); k++)
                {
                    var d = D(k * 2.4f + s); var t = p + d * (0.05f + 0.012f * k) + Y * (0.34f + 0.07f * H(730 + s, k));
                    b.Beam(p + d * 0.03f + Y * 0.17f, t, 0.008f, 0.008f, Weeds[0]);
                    b.Lump(t, V(0.045f, 0.035f, 0.045f), Vary(Corals[1], 740, k, 0.2f), k + 741, Rich ? 1 : 0, 0.15f);
                }
            }
            // floats hung under the eave
            Float(b, V(-W / 2 + 1.3f, Deck + Wall - 0.42f, Front + 0.12f), 0.13f, Floats[0], 0.26f);
            Float(b, V(-W / 2 + 1.5f, Deck + Wall - 0.68f, Front + 0.12f), 0.1f, Floats[1], 0.55f);
            Float(b, V(-W / 2 + 1.13f, Deck + Wall - 0.74f, Front + 0.12f), 0.09f, Floats[2], 0.62f);
        }

        /// <summary>What the tides have left on the stilts: barnacles, mussels, weed hanging from the last high water.</summary>
        static void Stilts(MeshBuilder b)
        {
            if (!Rich) return;
            float[] xs = { -W / 2 + 0.2f, 0f, W / 2 - 0.2f }, zs = { Front + 0.25f, -Dp / 2, 0.3f, Dp / 2 - 0.25f };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 4; j++)
                {
                    int q = 760 + i * 9 + j;
                    for (int k = 0; k < 6; k++)
                    {
                        var d = D(k * 2.4f + q);
                        b.Lump(V(xs[i], 0.03f + 0.22f * H(q, k), zs[j]) + d * 0.112f, k % 3 == 2 ? V(0.02f, 0.036f, 0.02f) : Vector3.One * 0.027f, k % 3 == 2 ? Palette.Hex("#39424f") : Palette.Hex("#e9e2d0"), q + k, 0, 0.1f);
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        var d = D(k * 1.7f + q); var o = V(xs[i], 0.36f, zs[j]) + d * 0.11f;
                        using (b.Of(Finish.Wet)) b.Sweep(new[] { o, o + d * 0.035f - Y * 0.14f, o + d * 0.06f - Y * (0.24f + 0.08f * H(q + 1, k)) }, new[] { 0.024f, 0.032f, 0.005f }, Same(0.007f, 3), Weeds[k % 3], 4, new[] { d }, roundCaps: false);
                    }
                }
        }

        // ------------------------------------------------------------------ on the sand

        static void Shore(MeshBuilder b, Func<float, float, float> ground)
        {
            Vector3 On(float x, float z, float up = 0f) => V(x, ground(x, z) + up, z);
            // the anchor, leaning, its rope thrown down
            using (b.PushXf(new Transform3D(new Basis(Vector3.Right, -0.16f) * new Basis(Vector3.Back, 0.12f), On(Things[1].At.X, Things[1].At.Y, -0.07f)))) Anchor(b, 1.15f);
            Castle(b, On(Things[2].At.X, Things[2].At.Y));
            // a barrel of rods
            using (b.PushXf(On(Things[0].At.X, Things[0].At.Y, -0.03f)))
            {
                PropMeshes.builders["barrel"](b, -1, 5);
                for (int k = 0; k < N(3, 2); k++)
                {
                    float i = k - 1f; Vector3 p0 = V(0.06f * i, 0.7f, 0), p2 = V(0.32f * i + 0.05f, 2.5f, 0.12f + 0.12f * i);
                    b.Sweep(new[] { p0, V(0.12f * i, 1.6f, 0.08f), p2 }, new[] { 0.018f, 0.014f, 0.006f }, new[] { 0.018f, 0.014f, 0.006f }, Vary(Palette.Wood, 9, k, 0.3f), 5);
                    if (Rich) { b.Tube(new[] { p2, V(p2.X + 0.02f, 1.7f, p2.Z + 0.16f), V(p2.X, 1.28f, p2.Z + 0.12f) }, 0.004f, Linen, 3, false); b.Sphere(V(p2.X, 1.25f, p2.Z + 0.12f), 0.035f, k == 1 ? Red : Floats[2], 5, 8); }
                }
            }
            Coral(b, On(-2.95f, Front + 0.5f, -0.03f), 0.42f, Corals[0], 3); Coral(b, On(2.9f, Front + 0.55f, -0.03f), 0.34f, Corals[1], 4); Coral(b, On(-2.95f, 1.2f, -0.03f), 0.4f, Corals[2], 6);
            for (int i = 0; i < N(18, 7); i++)
            {
                float a = 2.4f * i, r = 3.1f + 1.5f * H(31, i), x = Mathf.Cos(a) * r, z = -1f + Mathf.Sin(a) * r;
                if (Mathf.Abs(x) < 1.1f && z < Front || Mathf.Abs(x) < W / 2 + 0.2f && z > Front - 0.1f && z < Dp / 2) continue;
                if (i % 3 == 0)
                    using (b.PushXf(new Transform3D(new Basis(Vector3.Up, i) * new Basis(Vector3.Right, -Mathf.Pi / 2f), On(x, z, 0.02f)))) BuildingMesher.Starfish(b, Vector3.Zero, Vector3.Back, Corals[i / 3 % 3], 0.11f + 0.06f * H(32, i));
                else BuildingMesher.Scallop(b, On(x, z, 0.015f), D(i * 1.3f), Y, 0.1f + 0.06f * H(33, i), Shells[i % 5], 6, 2.4f, 0.24f, 0.012f, N(18, 7), 3);
            }
            for (int i = 0; i < N(9, 5); i++)
            {
                float a = i * 0.72f + 0.35f, x = Mathf.Cos(a) * 3.5f, z = -0.6f + Mathf.Sin(a) * 3.3f;
                if (Mathf.Abs(x) < 2.4f && z < Front) continue;
                var q = On(x, z, -0.03f);
                for (int k = 0; k < N(11, 5); k++)
                {
                    var d = D(k * 2.4f + i);
                    b.Blade(q + d * 0.05f, q + d * (0.22f + 0.12f * H(i + 5, k)) + Y * (0.38f + 0.24f * H(i + 9, k)), 0.022f, (k & 1) == 0 ? Palette.Hex("#a9b86a") : Palette.Hex("#8fa356"));
                }
            }
        }

        static void Anchor(MeshBuilder b, float h)
        {
            using (b.Of(Finish.Metal))
            {
                b.Limb(Vector3.Zero, Y * h, 0.034f, 0.028f, Iron, N(8, 5));
                int n = N(12, 6); var p = new Vector3[n + 1]; var w = new float[n + 1];
                for (int i = 0; i <= n; i++) { float a = -1.25f + 2.5f * i / n; p[i] = V(Mathf.Sin(a) * h * 0.36f, h * 0.36f - Mathf.Cos(a) * h * 0.36f, 0); w[i] = 0.02f + 0.022f * Mathf.Sin(Mathf.Pi * i / n); }
                b.Sweep(p, w, w, Iron, N(7, 5));
                foreach (int s in Sides)
                {
                    var q = s < 0 ? p[0] : p[n]; var d = (q - Y * h * 0.36f).Normalized();
                    b.Fan(Iron, Z, [q + d * 0.02f + Y * 0.15f + X * s * 0.02f, q - d * 0.11f + Y * 0.0f, q - Y * 0.02f + d * 0.01f, q + d * 0.075f - Y * 0.03f]);
                    b.Fan(Iron, -Z, [q + d * 0.02f + Y * 0.15f + X * s * 0.02f, q - d * 0.11f + Y * 0.0f, q - Y * 0.02f + d * 0.01f, q + d * 0.075f - Y * 0.03f]);
                }
                using (b.PushXf(new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2f), Y * (h + 0.05f)))) Ring(b, Vector3.Zero, 0.06f, 0.014f, Iron, N(12, 7), 5);
            }
            b.Limb(new[] { V(-0.27f, h * 0.84f, 0), V(0, h * 0.84f, 0), V(0.27f, h * 0.84f, 0) }, new[] { 0.024f, 0.036f, 0.024f }, Palette.Wood, N(8, 5));
            if (!Rich) return;
            b.Sphere(V(-0.28f, h * 0.84f, 0), 0.03f, Iron, 5, 7); b.Sphere(V(0.28f, h * 0.84f, 0), 0.03f, Iron, 5, 7);
            b.Rope(Fittings.Smooth(new[] { V(0.05f, h, 0.02f), V(0.05f, h * 0.7f, 0.05f), V(-0.055f, h * 0.5f, 0.03f), V(0.02f, h * 0.36f, -0.055f), V(0.07f, h * 0.2f, 0.03f), V(0.3f, 0.09f, 0.1f), V(0.55f, 0.1f, -0.08f), V(0.8f, 0.12f, 0.02f) }, 3), 0.018f, Hemp, 5);
        }

        static void Castle(MeshBuilder b, Vector3 p)
        {
            Turn(b, p, Sand, 16, 0.46f, -0.05f, 0.38f, 0.06f, 0.31f, 0.09f, 0, 0.09f);
            (float X, float Z, float R, float H)[] towers = { (0, 0, 0.12f, 0.3f), (-0.2f, -0.1f, 0.08f, 0.17f), (0.2f, -0.1f, 0.08f, 0.17f), (-0.15f, 0.17f, 0.08f, 0.15f), (0.16f, 0.16f, 0.08f, 0.16f) };
            foreach (var (x, z, r, h) in towers)
            {
                var q = p + V(x, 0.07f, z); var c = Vary(Sand, 77, (int)(x * 50f), 0.1f);
                Turn(b, q, c, 12, r * 1.15f, 0, r, h * 0.3f, r * 0.95f, h * 0.86f, r * 1.1f, h * 0.9f, r * 1.1f, h, 0, h);
                for (int k = 0; k < N(5, 0); k++) b.RoundBox(q + D(Mathf.Tau * k / 5f) * r * 0.92f + Y * (h + 0.015f), V(0.036f, 0.04f, 0.036f), 0.008f, c.Lightened(0.08f), 1);
            }
            for (int k = 0; k < 4; k++) if (Rich) { Vector3 a = p + V(towers[1 + k].X, 0.13f, towers[1 + k].Z), c = p + V(towers[1 + new[] { 1, 3, 0, 2 }[k]].X, 0.13f, towers[1 + new[] { 1, 3, 0, 2 }[k]].Z); b.Beam(a, c, 0.05f, 0.09f, Sand); }
            BuildingMesher.Scallop(b, p + V(0, 0.16f, -0.12f), Y, Fwd, 0.06f, Shells[1], 5, 2.4f, 0.2f, 0.008f, N(14, 6), 2);
            b.Beam(p + Y * 0.36f, p + Y * 0.58f, 0.008f, 0.008f, Palette.Wood);
            foreach (int s in Sides) b.Fan(Red, Z * s, [p + V(0, 0.58f, 0), p + V(0.14f, 0.53f, 0.01f), p + V(0, 0.48f, 0)]);
            // a little pail and a spade left by it
            var g = p + V(0.5f, 0, -0.2f);
            Turn(b, g, Floats[1], 12, 0.06f, 0, 0.085f, 0.14f, 0.092f, 0.14f, 0.092f, 0.155f, 0.076f, 0.155f, 0.06f, 0.05f, 0, 0.05f);
            if (Rich) b.Tube(new[] { g + V(-0.085f, 0.14f, 0), g + V(-0.05f, 0.21f, 0.03f), g + V(0.05f, 0.21f, 0.03f), g + V(0.085f, 0.14f, 0) }, 0.006f, Linen, 4);
        }

        static void Coral(MeshBuilder b, Vector3 p, float h, Color col, int seed)
        {
            void Arm(Vector3 q, Vector3 d, float ln, float r, int k, int sd)
            {
                var t = q + d * ln;
                Loft(b, col, 6, new[] { q, q.Lerp(t, 0.5f) + V(H(sd, 1) - 0.5f, 0, H(sd, 2) - 0.5f) * ln * 0.2f, t }, new[] { r, r * 0.85f, r * 0.7f });
                if (k == 0 || !Rich) b.Sphere(t, r * 0.85f, col.Lightened(0.35f), 4, 6);
                if (k > 0) for (int i = 0; i < 2; i++) Arm(t, (d + D(sd * 1.3f + i * 2.4f) * 0.75f).Normalized(), ln * 0.72f, r * 0.75f, k - 1, sd * 3 + i);
            }
            for (int i = 0; i < 3; i++) Arm(p, (Y + D(i * 2.1f + seed) * 0.5f).Normalized(), h * 0.4f, h * 0.075f, Rich ? 2 : 1, seed + i);
        }
    }
}
