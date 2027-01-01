// What stands at the archery range (sketched in tools/blender_sketch/archerylook.py): Robyn's booth, a lodge of round logs under a roof
// of mossy shingles with antlers over its counter, bows on its back wall and sheaves of arrows in kegs; the targets, a boss of coiled
// straw with a painted face on three legs; the board with the best names; the bales that stop what misses; the streamer one reads the
// wind by; the signpost at the road; and the longbow and its arrows. Each in a frame of its own: its middle on the ground, its front
// along -z (the bow: its grip, the arrow leaves it along -z; an arrow: its nock, pointing along -z).
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Archery.Model;
using Hearthwick.Art;
using Hearthwick.Building;
using static Hearthwick.Building.PropMeshes;

namespace Hearthwick.Archery
{
    static class ArcheryMeshes
    {
        static readonly Color Moss = Palette.Hex("#4f7a3c"), Fern = Palette.Hex("#2f5a3a"), Crimson = Palette.Hex("#b8382f"), Honey = Palette.Hex("#f0b93a"), Chalk = Palette.Hex("#f4eedd"), Bark = Palette.Hex("#6b4a30"), Bare = Palette.Hex("#c99a63");
        static readonly Color Oak = Palette.Hex("#8a5a34"), Dark = Palette.Hex("#5f3d24"), Light = Palette.Hex("#b98350"), StrawC = Palette.Hex("#e0bd62"), Hide = Palette.Hex("#8a4f2e"), Slate = Palette.Hex("#2f4640"), Yew = Palette.Hex("#a8683a"), Stone = Palette.Hex("#8f8a80");
        static readonly Vector3 Z = Vector3.Back;
        /// <summary>The rings of a target, from its rim in (the score card has them too), and the feathers of everybody's arrows: the player's, the others'.</summary>
        public static readonly Color[] Rings = { Palette.Hex("#f4efe2"), Palette.Hex("#3a3f4a"), Palette.Hex("#3f7fc0"), Palette.Hex("#cf3d34"), Palette.Hex("#f2b632") };
        public static readonly Color[] Feathers = { Crimson, Fern.Lightened(0.15f), Palette.Hex("#3b5fa8"), Honey };

        static Basis Turned(Vector3 axis, float a) => new(axis, a);

        // ---------------------------------------------------------------- stock

        static void Cord(MeshBuilder b, Vector3 c, Vector3 d, float r, int n, float t, Color col)
        {
            using var _ = b.Of(Finish.Cloth);
            if (!Rich) { b.Cylinder(c - d * (t * n), c + d * (t * n), r + t * 0.7f, r + t * 0.7f, col, 7); return; }
            for (int i = 0; i < n; i++)
            {
                var o = c + d * (t * 2.05f * (i - (n - 1) / 2f)); float q = r + t * ((i & 1) == 1 ? 0.8f : 0.55f);
                b.Cylinder(o - d * (t * 0.95f), o + d * (t * 0.95f), q, q, (i & 1) == 1 ? col.Darkened(0.12f) : col, 9);
            }
        }

        /// <summary>A painted face that looks along n: five rings, each a little before the next.</summary>
        static void Face(MeshBuilder b, Vector3 c, Vector3 n, float r, float step = 0.0045f)
        {
            var u = Y.Cross(n).Normalized(); var v = n.Cross(u);
            int k = N(30, 14);
            Span<Vector3> p = stackalloc Vector3[k];
            using var _ = b.Of(Finish.Cloth);
            for (int i = 0; i < Rings.Length; i++)
            {
                float q = r * (1f - i / (float)Rings.Length);
                for (int j = 0; j < k; j++) { float a = Mathf.Tau * j / k; p[j] = c + n * (step * (i + 0.5f)) + (u * Mathf.Sin(a) + v * Mathf.Cos(a)) * q; }
                b.Fan(Rings[i], n, p);
            }
        }

        /// <summary>A stone a post stands in.</summary>
        static void Foot(MeshBuilder b, Vector3 p, float r, float h)
        {
            using (b.Of(Finish.Stone)) Turn(b, p, Stone, 9, 0f, -0.3f, r * 1.05f, -0.3f, r, h * 0.55f, r * 0.72f, h, 0f, h * 1.02f);
        }

        /// <summary>Shingles on two slopes, front and back: w half as wide, from the eaves (e) to the top (t), d half as deep.</summary>
        static void Shingles(MeshBuilder b, float w, float e, float t, float d, int rows, int n)
        {
            rows = N(rows, Math.Max(2, rows / 2)); n = N(n, n / 2);
            float len = Mathf.Sqrt((t - e) * (t - e) + d * d), a = Mathf.Atan2(t - e, d);
            using var _ = b.Of(Finish.Wood);
            foreach (int s in Sides)
                for (int r = 0; r < rows; r++)
                    for (int k = 0; k <= n - (r & 1); k++)
                    {
                        float x = Mathf.Lerp(-w, w, (k + 0.5f * (r & 1)) / n), f = (r + 0.4f) / rows, y = e + (t - e) * f + 0.045f * x * x / (w * w) + 0.004f * (k & 1);
                        // (each a little flatter than the roof, its foot over the row below: never two in one plane)
                        using (b.PushXf(new Transform3D(Turned(X, s * (a - 0.09f)) * Turned(Y, 0.08f * (H(k + 31 * r, s + 9) - 0.5f)), V(x, y, s * d * (1f - f)))))
                            b.RoundBox(Vector3.Zero, V(2f * w / n * 0.92f, 0.04f, len / rows * 1.55f), 0.013f, Tone(H(k + 7 * r, s + 3) > 0.86f ? Moss.Lerp(Palette.Hex("#8fa84e"), 0.5f) : Moss, 0.3f * (H(k + 20 * r, 7 + s) - 0.5f)), 1);
                    }
            // (the boards under them: nothing shines through)
            foreach (int s in Sides)
            {
                Vector3 p0 = V(-w, e - 0.02f, s * d), p1 = V(w, e - 0.02f, s * d), q0 = V(-w, t - 0.02f, 0), q1 = V(w, t - 0.02f, 0);
                foreach (int o in Sides) { var n0 = V(0, d, s * (t - e)).Normalized() * o; b.Fan(o > 0 ? Dark : Oak.Darkened(0.1f), n0, [p0 + n0 * 0.012f, p1 + n0 * 0.012f, q1 + n0 * 0.012f, q0 + n0 * 0.012f]); }
            }
        }

        static Color Tone(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);

        static void Antlers(MeshBuilder b, Vector3 p, float s)
        {
            if (!Rich) return;
            using var _ = b.Of(Finish.Gloss);
            foreach (int q in Sides)
            {
                Vector3 M(float x, float y, float z) => p + V(q * x, y, z) * s;
                Vector3[] main = { M(0.04f, 0, 0), M(0.2f, 0.12f, -0.03f), M(0.36f, 0.34f, -0.05f), M(0.34f, 0.6f, 0) };
                float[] w = { 0.04f * s, 0.035f * s, 0.026f * s, 0f };
                b.Sweep(main, w, w, Bare, 7);
                foreach (var (i, x, y, z) in new[] { (1, 0.03f, 0.2f, -0.06f), (2, 0.2f, 0.14f, -0.03f), (2, -0.08f, 0.22f, -0.05f) })
                {
                    float[] t = { 0.028f * s, 0.02f * s, 0f };
                    b.Sweep(new[] { main[i], main[i] + V(q * x, y, z) * (s * 0.6f), main[i] + V(q * x * 0.9f, y * 1.15f, z) * s }, t, t, Bare, 6);
                }
            }
        }

        // ---------------------------------------------------------------- the bow and its arrows

        public const float ArrowLong = 0.62f;
        /// <summary>The string's ends (a limb's tips) and where it hangs undrawn, behind the grip.</summary>
        public static readonly Vector3 Tip = new(0f, 0.5f, 0.085f);
        public const float StringAt = 0.09f;

        public static MeshBuilder Arrow(Color feather)
        {
            var b = new MeshBuilder();
            AddArrow(b, feather);
            return b;
        }
        static void AddArrow(MeshBuilder b, Color feather)
        {
            const float L = ArrowLong;
            using (b.Of(Finish.Wood)) b.Cylinder(V(0, 0, 0), V(0, 0, -L), 0.0085f, 0.0085f, Light, N(7, 4));
            b.Cylinder(V(0, 0, 0.008f), V(0, 0, -0.03f), 0.012f, 0.011f, feather, N(7, 4));
            using (b.Of(Finish.Metal)) { b.Cylinder(V(0, 0, -L + 0.01f), V(0, 0, -L - 0.03f), 0.016f, 0.018f, Fittings.Steel, N(7, 4)); b.Cylinder(V(0, 0, -L - 0.03f), V(0, 0, -L - 0.11f), 0.018f, 0.001f, Fittings.Steel, N(7, 4)); }
            for (int k = 0; k < 3; k++)
            {
                float a = Mathf.Tau * k / 3f + Mathf.Pi / 2f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0); var w = d.Cross(Z) * 0.0025f;
                foreach (int s in Sides) b.Fan(k > 0 ? feather : Chalk, w * s, [d * 0.008f - Z * 0.045f + w * s, d * 0.05f - Z * 0.02f + w * s, d * 0.052f - Z * 0.09f + w * s, d * 0.008f - Z * 0.2f + w * s]);
            }
        }

        static Vector3 Limb(float t, int s) => V(0, s * (0.07f + 0.43f * t), -0.055f * Mathf.Sin(t * 2.2f) + 0.13f * Mathf.Pow(t, 2.2f));

        /// <summary>The bow without its string (Strings).</summary>
        public static MeshBuilder Bow()
        {
            var b = new MeshBuilder();
            AddBow(b);
            return b;
        }
        static void AddBow(MeshBuilder b)
        {
            using (b.Of(Finish.Leather)) b.Sweep(new[] { V(0, -0.09f, 0), V(0, -0.05f, 0), V(0, 0, 0), V(0, 0.05f, 0), V(0, 0.09f, 0) }, new[] { 0.036f, 0.044f, 0.04f, 0.044f, 0.036f }, new[] { 0.034f, 0.044f, 0.04f, 0.044f, 0.034f }, Fern, N(8, 5));
            int n = N(10, 6);
            foreach (int s in Sides)
            {
                var p = new Vector3[n]; var w = new float[n]; var d = new float[n];
                for (int i = 0; i < n; i++) { float t = i / (n - 1f); p[i] = Limb(t, s); w[i] = 0.036f - 0.016f * t; d[i] = 0.026f - 0.01f * t; }
                using (b.Of(Finish.Wood)) b.Sweep(p, w, d, Yew, N(7, 4));
                using (b.Of(Finish.Gloss)) b.Cylinder(Limb(0.95f, s), Limb(1.03f, s), 0.013f, 0.006f, Chalk, N(7, 4));
                if (Rich) { Cord(b, V(0, s * 0.09f, 0), Y, 0.019f, 3, 0.006f, Honey); var c = (Limb(0.3f, s) - Limb(0.2f, s)).Normalized(); Cord(b, Limb(0.25f, s), c, 0.0165f, 4, 0.005f, Honey); }
            }
        }

        /// <summary>A metre of string, along y from the origin: stretched from a tip to where it is held.</summary>
        public static MeshBuilder String()
        {
            var b = new MeshBuilder();
            b.Cylinder(Vector3.Zero, V(0, 1f, 0), 0.0035f, 0.0035f, Chalk, 4, false, false);
            return b;
        }

        /// <summary>The bow as it lies in the bag and hangs on the wall: strung.</summary>
        public static void Strung(MeshBuilder b) { AddBow(b); foreach (int s in Sides) b.Cylinder(V(0, s * Tip.Y, Tip.Z), V(0, 0, StringAt), 0.004f, 0.004f, Chalk, 5); }
        /// <summary>... its lower tip on the ground, its side to whoever looks.</summary>
        public static void Standing(MeshBuilder b) { using (b.PushXf(new Transform3D(Turned(Y, Mathf.Pi * 0.5f), V(0, 0.53f, 0)))) Strung(b); }
        /// <summary>Arrows as the bag has them: a quiver full (three thin sticks would be nothing at the size of a picture).</summary>
        public static void Bundle(MeshBuilder b) { using (b.PushXf(new Transform3D(Turned(Y, 0.5f), V(0, 0.26f, 0)))) AddQuiver(b); }

        /// <summary>A leather quiver, its mouth up, some arrows in it (on an archer's back).</summary>
        public static MeshBuilder Quiver() { var b = new MeshBuilder(); AddQuiver(b); return b; }
        static void AddQuiver(MeshBuilder b)
        {
            var f = V(0, -0.26f, 0);
            using (b.Of(Finish.Leather)) Turn(b, f, Hide, N(10, 6), 0f, 0f, 0.06f, 0f, 0.07f, 0.04f, 0.085f, 0.36f, 0.095f, 0.38f, 0.095f, 0.42f, 0.075f, 0.42f, 0.07f, 0.38f);
            if (Rich) using (b.Of(Finish.Metal)) { Turn(b, f, Honey, 10, 0.07f, 0.08f, 0.081f, 0.1f, 0.072f, 0.12f); Turn(b, f, Honey, 10, 0.08f, 0.28f, 0.091f, 0.3f, 0.082f, 0.32f); }
            for (int k = 0; k < N(5, 3); k++) { var d = D(k * 1.3f) * 0.035f; Stuck(b, d + Y * 0.1f, d * 1.5f + Y * 0.27f, (k % 3) switch { 0 => Crimson, 1 => Chalk, _ => Honey }); }
        }

        /// <summary>An arrow's upper end, sticking out of something, feathers up.</summary>
        static void Stuck(MeshBuilder b, Vector3 a, Vector3 c, Color feather)
        {
            var u = (c - a).Normalized();
            using (b.Of(Finish.Wood)) b.Cylinder(a, c, 0.008f, 0.008f, Light, 4);
            for (int j = 0; j < 3; j++)
            {
                var w = D(2.1f * j + a.X * 9f) * 0.034f; var n = u.Cross(w).Normalized();
                foreach (int s in Sides) b.Fan(feather, n * s, [c - u * 0.13f + n * (s * 0.002f), c - u * 0.1f + w + n * (s * 0.002f), c - u * 0.01f + w + n * (s * 0.002f), c - u * 0.02f + n * (s * 0.002f)]);
            }
        }

        /// <summary>A keg of arrows.</summary>
        static void Sheaf(MeshBuilder b, Vector3 p, int seed, float r = 0.2f, float h = 0.5f)
        {
            using (b.Of(Finish.Wood)) Turn(b, p, Oak, 12, 0f, -0.05f, r * 0.86f, -0.05f, r, h * 0.5f, r * 0.88f, h, r * 0.78f, h, r * 0.8f, h * 0.8f, 0f, h * 0.8f);
            if (Rich) using (b.Of(Finish.Metal)) foreach (float y in new[] { 0.16f, 0.8f }) Turn(b, p + Y * (h * y), Iron, 12, r * 0.9f, -0.022f, r * 1.0f, -0.018f, r * 1.0f, 0.018f, r * 0.9f, 0.022f);
            for (int k = 0; k < N(14, 5); k++)
            {
                float a = H(k, seed) * Mathf.Tau, q = r * 0.68f * Mathf.Sqrt(H(k, seed + 1)); var d = D(a) * q;
                var f = p + d + Y * (h * 0.7f);
                Stuck(b, f, f + (Y + d * 0.9f).Normalized() * (0.34f + 0.08f * H(k, seed + 2)), (k & 3) switch { 0 => Crimson, 1 => Chalk, 2 => Honey, _ => Fern });
            }
        }

        // ---------------------------------------------------------------- the targets

        /// <summary>So far before its middle a target's face lies; the boss is so thick behind it.</summary>
        public const float FaceZ = 0.062f, BossDeep = 0.15f;

        /// <summary>A target whose gold is `high` over its foot; its face (Target.R across) looks along -z.</summary>
        public static MeshBuilder TargetOn(float high)
        {
            const float r = Target.R;
            var b = new MeshBuilder();
            var c = V(0, high, 0);
            using (b.Of(Finish.Straw))
            {
                if (Rich)
                    for (int i = 0; i < 6; i++)
                    {
                        float q = r * (0.12f + i * 0.176f); int n = 10 + 5 * i;
                        var p = new Vector3[n + 1];
                        for (int j = 0; j <= n; j++) { float a = Mathf.Tau * j / n; p[j] = c + V(Mathf.Cos(a) * q, Mathf.Sin(a) * q, 0.03f); }
                        b.Sweep(p, Same(0.064f, n + 1), Same(0.085f, n + 1), Tone(StrawC, 0.14f * (H(i, 4) - 0.5f)), 6, new[] { Z }, roundCaps: false);
                    }
                else b.Cylinder(c - Z * 0.055f, c + Z * 0.11f, r * 1.05f, r * 1.05f, StrawC, 14);
            }
            using (b.Of(Finish.Cloth))
                for (int j = 0; j < N(16, 0); j++)
                {
                    float a = Mathf.Tau * j / 16f; var d = V(Mathf.Cos(a), Mathf.Sin(a), 0);
                    b.Sweep(new[] { c + d * (r * 1.0f) - Z * 0.055f, c + d * (r * 1.105f) - Z * 0.02f, c + d * (r * 1.105f) + Z * 0.08f }, Same(0.02f, 3), Same(0.012f, 3), (j & 1) == 1 ? Crimson : Chalk, 5);
                }
            Face(b, c - Z * FaceZ, -Z, r);
            // its legs: two before, one behind, and the bar it rests on, lashed
            float top = high + r;
            foreach (int s in Sides) Log(b, V(s * 0.6f, -0.25f, 0.14f), V(s * 0.12f, top + 0.24f, 0.2f), 0.042f, Bark, 5 + s);
            Log(b, V(0, -0.25f, 0.98f), V(0, top + 0.18f, 0.24f), 0.04f, Bark, 8);
            Log(b, V(-0.6f, high - r * 1.13f, 0.05f), V(0.6f, high - r * 1.13f, 0.05f), 0.038f, Bark, 9);
            if (Rich) { foreach (int s in Sides) Cord(b, V(s * 0.5f, high - r * 1.13f, 0.05f), X, 0.042f, 4, 0.011f, Chalk); Cord(b, V(0, top + 0.13f, 0.21f), Y, 0.13f, 5, 0.012f, Chalk); }
            return b;
        }

        /// <summary>A glowing hoop round the target one is to shoot at (drawn with Mat.NightGlow's sister: always lit).</summary>
        public static MeshBuilder Hoop()
        {
            var b = new MeshBuilder(Mat.Emissive);
            const int n = 40;
            var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float a = Mathf.Tau * i / n; p[i] = V(Mathf.Cos(a), Mathf.Sin(a), 0) * (Target.R * 1.2f) - Z * 0.02f; }
            b.Sweep(p, Same(0.032f, n + 1), Same(0.032f, n + 1), Palette.Hex("#ffdf7a"), 6, roundCaps: false);
            // (and a pointer over it)
            b.Fan(Palette.Hex("#ffdf7a"), -Z, [V(-0.14f, 1.14f, 0), V(0.14f, 1.14f, 0), V(0, 0.92f, 0)]);
            return b;
        }

        // ---------------------------------------------------------------- Robyn's booth

        public const float BoothW = 1.5f, BoothFront = -1.12f, BoothBack = 1.0f, BoothEave = 2.35f, BoothTop = 3.35f;
        public static readonly Vector3 LanternAt = new(1.02f, 1.98f, BoothFront - 0.2f);
        public static readonly (Vector3 At, Vector3 Size)[] BoothSolid =
        {
            (new(0f, 0.42f, BoothFront + 0.02f), new(3.1f, 0.84f, 0.5f)), (new(0f, 1.2f, BoothBack + 0.02f), new(3.1f, 2.4f, 0.12f)), (new(-BoothW, 1.2f, BoothFront), new(0.24f, 2.4f, 0.24f)), (new(BoothW, 1.2f, BoothFront), new(0.24f, 2.4f, 0.24f)),
            (new(-1.16f, 0.3f, 0.35f), new(0.44f, 0.6f, 0.44f)), (new(1.16f, 0.3f, 0.35f), new(0.44f, 0.6f, 0.44f)), (new(0f, 0.02f, 0f), new(3.1f, 0.1f, 2.2f)),
        };

        public static MeshBuilder Booth()
        {
            const float W = BoothW, FZ = BoothFront, BZ = BoothBack, E = BoothEave, T = BoothTop;
            var b = new MeshBuilder();
            using (b.Of(Finish.Wood))
                for (int i = 0; i < N(9, 3); i++) { float k = N(9, 3); b.RoundBox(V(0, -0.03f, Mathf.Lerp(FZ, BZ, (i + 0.5f) / k)), V(2 * W + 0.1f, 0.2f, (BZ - FZ) / k - 0.006f), 0.03f, Tone(Light, 0.2f * (H(i, 41) - 0.5f)), 1); }
            foreach (int s in Sides)
            {
                foreach (float z in new[] { FZ, BZ })
                {
                    Log(b, V(s * W, -0.3f, z), V(s * W, E - 0.02f, z), 0.085f, Bark, 3 + s, false, false);
                    using (b.Of(Finish.Wood)) b.Sweep(new[] { V(s * W, E - 0.42f, z), V(s * (W + 0.1f), E - 0.1f, z), V(s * (W + 0.17f), E + 0.2f, z) }, new[] { 0.06f, 0.05f, 0.035f }, new[] { 0.06f, 0.05f, 0.035f }, Bark, N(7, 4));
                    Foot(b, V(s * W, 0, z), 0.17f, 0.36f);
                }
                Log(b, V(s * W, E + 0.03f, FZ - 0.42f), V(s * W, E + 0.03f, BZ + 0.42f), 0.07f, Bark, 11 + s);
                // the gables: boards, and a small painted face on them
                using (b.Of(Finish.Wood))
                    for (int i = 0; i < 5; i++) { float z = Mathf.Lerp(-0.95f, 0.95f, (i + 0.5f) / 5f), h = Mathf.Max(0.12f, (T - E - 0.22f) * (1f - Mathf.Abs(z) / 1.3f)); b.RoundBox(V(s * (W + 0.02f), E + 0.14f + h / 2f, z), V(0.05f, h, 0.372f), 0.012f, Tone(Bare, 0.2f * (H(i, 50 + s) - 0.5f)), 1); }
                Face(b, V(s * (W + 0.052f), E + 0.44f, 0), X * s, 0.21f);
                foreach (int q in Sides) using (b.Of(Finish.Wood)) b.Beam(V(s * (W + 0.45f), E + 0.02f, q * 1.7f), V(s * (W + 0.45f), T + 0.12f, q * 0.01f), 0.07f, 0.13f, q > 0 ? Crimson : Crimson.Darkened(0.05f));
            }
            foreach (float z in new[] { FZ, BZ }) Log(b, V(-W - 0.36f, E + 0.15f, z), V(W + 0.36f, E + 0.15f, z), 0.072f, Bark, 15);
            Shingles(b, W + 0.42f, E + 0.12f, T, 1.62f, 7, 13);
            Log(b, V(-W - 0.52f, T + 0.06f, 0), V(W + 0.52f, T + 0.06f, 0), 0.065f, Bark, 17);
            for (int i = 0; i < N(7, 0); i++) b.Lump(V(Mathf.Lerp(-W - 0.2f, W + 0.2f, i / 6f) + 0.1f * H(i, 60), T + 0.11f, 0.05f * (H(i, 61) - 0.5f)), V(0.13f, 0.06f, 0.1f) * (0.8f + 0.5f * H(i, 62)), Palette.Hex("#86b24e"), i, 1, 0.2f);
            // over the front: a shield with antlers, an arrow through its gold
            var c = V(0, E + 0.44f, FZ - 0.62f);
            using (b.Of(Finish.Wood)) { b.Cylinder(c + Z * 0.06f, c, 0.31f, 0.31f, Oak, N(20, 10)); b.Beam(c + Z * 0.05f, c + Z * 0.5f, 0.08f, 0.08f, Dark); }
            Face(b, c, -Z, 0.265f);
            Antlers(b, c + V(0, 0.24f, 0.03f), 0.8f);
            using (b.PushXf(new Transform3D(Turned(Y, -Mathf.Pi / 2f).Scaled(Vector3.One * 2.2f), c + V(-0.72f, -0.02f, -0.06f)))) AddArrow(b, Crimson);
            // the counter: a slab of a trunk on three painted panels
            using (b.Of(Finish.Wood)) { b.RoundBox(V(0, 0.8f, FZ + 0.05f), V(2 * W - 0.12f, 0.08f, 0.56f), 0.035f, Bare, N(2, 1)); int n = N(13, 5); var p = new Vector3[n]; for (int i = 0; i < n; i++) { float x = Mathf.Lerp(-W + 0.08f, W - 0.08f, i / (n - 1f)); p[i] = V(x, 0.785f + 0.012f * Mathf.Sin(x * 7f), FZ - 0.25f); } b.Sweep(p, Same(0.07f, n), Same(0.05f, n), Bark, N(6, 4)); }
            for (int i = 0; i < 3; i++)
            {
                var m = V(-0.93f + 0.93f * i, 0.4f, FZ - 0.03f);
                Panel(b, m, X, -Z, 0.92f, 0.7f, Oak, i == 1 ? Crimson : Fern, 0.075f, 0.045f);
                if (i == 1) Face(b, m - Z * 0.036f, -Z, 0.25f);
                else foreach (int s in Sides) using (b.PushXf(new Transform3D((Turned(X, Mathf.Pi / 2f) * Turned(Y, s * 0.55f)).Scaled(Vector3.One * 0.85f), m + V(s * 0.24f, -0.2f, -0.062f - 0.014f * s)))) AddArrow(b, s > 0 ? Honey : Chalk);
            }
            // the back wall: boards, four bows on pegs, a quiver, a shelf with pots of feathers
            using (b.Of(Finish.Wood))
            {
                int n = N(13, 5);
                for (int i = 0; i < n; i++) b.RoundBox(V(Mathf.Lerp(-W, W, (i + 0.5f) / n), 1.22f, BZ + 0.02f), V(2f * W / n - 0.006f, 2.3f, 0.05f), 0.014f, Tone(Light, 0.22f * (H(i, 21) - 0.5f)), 1);
                b.RoundBox(V(0, 1.28f, BZ - 0.14f), V(1.05f, 0.045f, 0.28f), 0.012f, Oak, 1);
            }
            float[] hang = { -1.14f, -0.76f, 0.76f, 1.14f };
            for (int i = 0; i < 4; i++)
            {
                using (b.PushXf(new Transform3D(Turned(Z, 0.1f * ((i & 1) == 0 ? 1f : -1f)) * Turned(Y, Mathf.Pi / 2f), V(hang[i], 1.62f, BZ - 0.07f)))) Strung(b);
                using (b.Of(Finish.Wood)) b.Cylinder(V(hang[i], 1.735f, BZ), V(hang[i], 1.735f, BZ - 0.13f), 0.018f, 0.018f, Dark, N(6, 4));
            }
            Color[] feather = { Crimson, Chalk, Honey }, pot = { Moss, Palette.Hex("#c96f45"), Palette.Hex("#34508f") };
            for (int i = 0; i < 3; i++)
            {
                var p = V(-0.36f + 0.3f * i, 1.303f, BZ - 0.14f);
                using (b.Of(Finish.Clay)) Turn(b, p, pot[i], N(10, 6), 0f, 0f, 0.065f, 0f, 0.08f, 0.06f, 0.055f, 0.12f, 0.065f, 0.14f, 0.05f, 0.14f, 0.045f, 0.1f);
                for (int k = 0; k < N(6, 2); k++) { var d = D(H(i, k) * Mathf.Tau); b.Sweep(new[] { p + Y * 0.12f, p + d * 0.05f + Y * 0.22f, p + d * 0.09f + Y * (0.32f + 0.03f * H(k, i)) }, new[] { 0.008f, 0.03f, 0f }, new[] { 0.004f, 0.008f, 0f }, feather[i], 5); }
            }
            using (b.PushXf(new Transform3D(Basis.Identity, V(0, 1.98f, BZ - 0.1f)))) AddQuiver(b);
            foreach (int s in Sides) Sheaf(b, V(s * 1.16f, 0.07f, 0.35f), 20 + s);
            b.HangingLantern(LanternAt + Y * 0.34f, 0.14f, 0.8f);
            // pennons under the eaves
            using (b.Of(Finish.Cloth))
            {
                float z = FZ - 0.44f;
                for (int i = 0; i < 13; i++)
                {
                    float x = Mathf.Lerp(-W, W, i / 12f), y = E + 0.06f - 0.05f * Mathf.Sin(Mathf.Pi * (i % 4) / 4f); var col = (i % 3) switch { 0 => Crimson, 1 => Chalk, _ => Fern };
                    foreach (int s in Sides) b.Fan(s < 0 ? col : col.Darkened(0.12f), Z * s, [V(x - 0.1f, y, z + 0.003f * s), V(x + 0.1f, y, z + 0.003f * s), V(x, y - 0.24f, z - 0.02f + 0.003f * s)]);
                }
                b.Beam(V(-W - 0.1f, E + 0.07f, z), V(W + 0.1f, E + 0.07f, z), 0.014f, 0.014f, Chalk);
            }
            return b;
        }

        // ---------------------------------------------------------------- the board

        public static readonly Vector3 SlateAt = new(0f, 1.34f, -0.05f);
        public const float SlateHalfW = 0.98f, SlateHalfH = 0.66f, TitleY = 2.235f, TitleZ = -0.068f;
        public static readonly (Vector3 At, Vector3 Size)[] BoardSolid = { (new(0f, 1.3f, 0f), new(2.5f, 2.6f, 0.2f)) };

        public static MeshBuilder Board()
        {
            var b = new MeshBuilder();
            foreach (int s in Sides) { Log(b, V(s * 1.16f, -0.3f, 0), V(s * 1.16f, 2.52f, 0), 0.075f, Bark, 30 + s, false); Foot(b, V(s * 1.16f, 0, 0), 0.16f, 0.24f); }
            using (b.Of(Finish.Wood)) { b.RoundBox(V(0, 1.42f, 0.02f), V(2.16f, 1.62f, 0.07f), 0.02f, Dark, 1); b.RoundBox(V(0, TitleY, -0.03f), V(1.9f, 0.25f, 0.06f), 0.03f, Crimson, N(2, 1)); b.RoundBox(V(0.5f, 0.7f, -0.12f), V(0.5f, 0.03f, 0.12f), 0.01f, Oak, 1); }
            using (b.Of(Finish.Stone)) b.RoundBox(V(0, SlateAt.Y, -0.02f), V(2.0f, 1.36f, 0.05f), 0.008f, Slate, 1);
            b.Cylinder(V(0.4f, 0.73f, -0.12f), V(0.5f, 0.73f, -0.13f), 0.012f, 0.012f, Linen, N(6, 4));
            foreach (float y in new[] { 0.62f, 2.06f }) Log(b, V(-1.26f, y, -0.05f), V(1.26f, y, -0.05f), 0.05f, Bark, 33);
            foreach (int s in Sides) { Face(b, V(s * 1.16f, 2.06f, -0.118f), -Z, 0.14f); b.Cylinder(V(s * 1.16f, 2.06f, -0.06f), V(s * 1.16f, 2.06f, -0.117f), 0.145f, 0.145f, StrawC, N(16, 9)); if (Rich) Cord(b, V(s * 1.16f, 0.62f, -0.05f), X, 0.054f, 5, 0.012f, Chalk); }
            Shingles(b, 1.45f, 2.46f, 2.88f, 0.42f, 3, 10);
            Log(b, V(-1.52f, 2.93f, 0), V(1.52f, 2.93f, 0), 0.05f, Bark, 35);
            return b;
        }

        // ---------------------------------------------------------------- what else there is

        /// <summary>The line one shoots from: a split log let into the ground, lane by lane (each in its own frame, its middle the
        /// lane's, LaneW wide), a peg with the lane's colour on either side and a keg of arrows.</summary>
        public static MeshBuilder Line(int lane)
        {
            var b = new MeshBuilder();
            var c = Feathers[lane switch { 0 => 1, 3 => 2, 1 => 0, _ => 3 }];
            using (b.Of(Finish.Wood))
            {
                for (int i = 0; i < 2; i++) b.RoundBox(V(-1.17f + 2.34f * i, -0.02f, -0.42f), V(2.28f, 0.15f, 0.13f), 0.03f, Tone(Chalk, 0.08f * (H(i + 2 * lane, 80) - 0.5f)), 1);
                foreach (int s in Sides) { b.Cylinder(V(s * 2.0f, -0.3f, -0.42f), V(s * 2.0f, 0.62f, -0.42f), 0.045f, 0.038f, Bare, N(8, 5)); b.Sphere(V(s * 2.0f, 0.65f, -0.42f), 0.06f, c, N(6, 4), N(9, 6)); }
            }
            Sheaf(b, V(1.15f, 0, 0.35f), 90 + lane, 0.15f, 0.36f);
            return b;
        }

        /// <summary>One bale of straw, a metre long (they are stacked behind the last targets).</summary>
        public static MeshBuilder Bale()
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Straw))
            {
                b.RoundBox(V(0, 0.25f, 0), V(1.1f, 0.5f, 0.58f), 0.09f, StrawC, N(2, 1));
                for (int k = 0; k < N(16, 0); k++) { float a = H(k, 77) * Mathf.Tau; var q = V(0.95f * (H(k, 78) - 0.5f), 0.07f + 0.36f * H(k, 79), (k & 1) == 0 ? -0.285f : 0.285f); b.Beam(q, q + V(0.09f * Mathf.Cos(a), 0.09f * Mathf.Sin(a), (k & 1) == 0 ? -0.05f : 0.05f), 0.012f, 0.008f, StrawC.Lightened(0.2f)); }
            }
            using (b.Of(Finish.Cloth)) foreach (int s in Sides) b.RoundBox(V(s * 0.26f, 0.25f, 0), V(0.03f, 0.514f, 0.594f), 0.012f, s > 0 ? Crimson : Dark, 1);
            return b;
        }
        /// <summary>Where the bales lie: from the middle of their row (x, height, z, the turn, their tint).</summary>
        public static IEnumerable<(Vector3 At, float Yaw)> Bales()
        {
            for (int row = 0; row < 3; row++)
            {
                int n = 15 - row;
                for (int i = 0; i < n; i++)
                {
                    if (row == 2 && H(i, 70) < 0.35f) continue;
                    float x = (i - (n - 1) / 2f) * 1.13f;
                    yield return (V(x, 0.5f * row, -0.012f * x * x - 0.05f * H(i, row + 71)), 0.03f * x + 0.1f * (H(i, row + 73) - 0.5f));
                }
            }
        }

        public const float MastHigh = 5.1f;
        public static MeshBuilder Mast()
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Wood)) { Turn(b, V(0, -0.2f, 0), Chalk, 9, 0.09f, 0f, 0.08f, 0.6f, 0.045f, 5.5f, 0f, 5.52f); for (int i = 0; i < 6; i++) { float y = 0.6f + 0.8f * i; b.Cylinder(V(0, y, 0), V(0, y + 0.3f, 0), 0.087f - 0.006f * i, 0.085f - 0.006f * i, Crimson, N(9, 6)); } }
            Foot(b, Vector3.Zero, 0.22f, 0.3f);
            using (b.Of(Finish.Metal)) b.Sphere(V(0, 5.42f, 0), 0.1f, Palette.Hex("#e8b94c"), N(8, 5), N(12, 7));
            return b;
        }

        /// <summary>The streamer, a stretch of it (Streamers in all, each hinged on the one before: they hang in still air and stand out in a
        /// strong wind), blown out along +x.</summary>
        public const int Streamers = 6;
        public const float StreamerLong = 0.34f;
        public static MeshBuilder Streamer(int i)
        {
            var b = new MeshBuilder();
            float h0 = 0.3f * (1f - 0.11f * i), h1 = 0.3f * (1f - 0.11f * (i + 1));
            using (b.Of(Finish.Cloth)) foreach (int s in Sides)
                b.Fan(Tone((i & 1) == 0 ? Crimson : Chalk, s > 0 ? 0f : -0.1f), Z * s, [V(0, -h0 / 2f, 0.003f * s), V(StreamerLong, -h1 / 2f, 0.003f * s), V(StreamerLong, h1 / 2f, 0.003f * s), V(0, h0 / 2f, 0.003f * s)]);
            return b;
        }

        /// <summary>A lamp beside the range: a crooked trunk that leans over the lanes (to +x), a lantern on its end.</summary>
        public static readonly Vector3 LampAt = new(0.82f, 2.32f, 0f);
        public static MeshBuilder Lamp()
        {
            var b = new MeshBuilder();
            using (b.Of(Finish.Wood))
            {
                b.Sweep([V(0, -0.3f, 0), V(0.03f, 0.9f, 0), V(-0.04f, 1.9f, 0), V(0.1f, 2.6f, 0), V(0.46f, 2.82f, 0), V(0.9f, 2.8f, 0)], [0.1f, 0.085f, 0.075f, 0.065f, 0.05f, 0.03f], [0.1f, 0.085f, 0.075f, 0.065f, 0.05f, 0.03f], Bark, N(8, 5));
                b.Sweep([V(-0.03f, 1.75f, 0), V(0.22f, 2.2f, 0.01f), V(0.44f, 2.8f, 0)], [0.035f, 0.032f, 0.025f], [0.035f, 0.032f, 0.025f], Bark, N(6, 4));
            }
            Foot(b, Vector3.Zero, 0.2f, 0.2f);
            Cord(b, V(-0.03f, 1.72f, 0), Y, 0.078f, 4, 0.014f, Chalk);
            b.HangingLantern(LampAt + Y * 0.46f, 0.18f, 0.95f);
            return b;
        }

        /// <summary>The signpost: a board cut like an arrow that points along -x (the word is written by the game at SignAt), a little face over it.</summary>
        public static readonly Vector3 SignAt = new(0.03f, 1.42f, -0.142f);
        public static MeshBuilder Signpost()
        {
            var b = new MeshBuilder();
            Log(b, V(0, -0.35f, 0), V(0, 2.02f, 0), 0.07f, Bark, 40);
            Foot(b, Vector3.Zero, 0.2f, 0.16f);
            using (b.Of(Finish.Wood))
                foreach (int s in Sides)
                {
                    // (written on from both sides: one comes from either way)
                    b.RoundBox(V(0.03f, 1.42f, s * 0.1f), V(1.3f, 0.34f, 0.06f), 0.015f, Bare, 1);
                    foreach (int o in Sides)
                        b.Fan(o * s > 0 ? Bare.Lightened(0.1f) : Oak, Z * (s * o), [V(-0.6f, 1.14f, s * (0.1f + 0.028f * o)), V(-0.95f, 1.42f, s * (0.1f + 0.028f * o)), V(-0.6f, 1.7f, s * (0.1f + 0.028f * o))]);
                    b.RoundBox(V(0.03f, 1.42f, s * 0.131f), V(1.22f, 0.27f, 0.01f), 0.004f, Bare.Lightened(0.25f), 1);
                    b.Cylinder(V(0, 1.87f, s * 0.05f), V(0, 1.87f, s * 0.1f), 0.2f, 0.2f, Oak, N(16, 9));
                    Face(b, V(0, 1.87f, s * 0.101f), Z * s, 0.175f);
                }
            return b;
        }
    }
}
