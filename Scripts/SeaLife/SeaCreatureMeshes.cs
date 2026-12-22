// The sea's creatures, sketched in tools/blender_sketch/seafolk.py: a turtle with raised scutes, a manta ray, a humpback
// with a pleated throat, a jellyfish, an octopus and a sea horse; and the looks of the shoals' fish, whose meshes are Fishing/FishMeshes.cs's. Metres, y up,
// facing -Z; what moves by itself (a flipper, a fin, an arm) is a mesh of its own round its joint.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Hearthwick.Art;
using Hearthwick.Fishing;

namespace Hearthwick.SeaLife
{
    public static class SeaCreatureMeshes
    {
        static Color C(string h) => Palette.Hex(h);
        static Vector3 D(float a) => new(Mathf.Cos(a), 0f, Mathf.Sin(a));
        static float H(int a, int b) => Faceted.H(a, b);
        static readonly Vector3 Up = Vector3.Up;
        static readonly Color Ink = C("#2a2320"), White = C("#fbf7ee");
        static Color Shade(Color c, float s) => s >= 0f ? c.Lightened(s) : c.Darkened(-s);

        /// <summary>A mesh built when it is first asked for, or ahead off the main thread (All, Art/Baked.cs). The material is
        /// made here, on the thread that asks.</summary>
        static Baked Bake(Action<MeshBuilder> build, Material mat = null)
        {
            mat ??= SeaMat.Still;
            return new Baked(() => { var b = new MeshBuilder(mat); build(b); return b; });
        }

        /// <summary>Every creature's mesh, to build ahead (SeaCreaturesFeature starts them at load).</summary>
        public static IEnumerable<Baked> All()
        {
            yield return TurtleB;
            foreach (int s in new[] { -1, 1 }) foreach (bool front in new[] { true, false }) yield return FlipperB(s, front);
            yield return RayB; yield return WhaleB; yield return WhaleFinB(-1); yield return WhaleFinB(1);
            yield return JellyB; yield return OctopusHeadB;
            for (int k = 0; k < 4; k++) yield return OctopusArmB(k);
            yield return SeahorseB;
        }

        /// <summary>The plain shapes of the Lowest level: half the rounds, none of the little things.</summary>
        static readonly bool Rich = !World.GraphicsFeature.Started.PlainShapes;
        static int N(int rich, int plain) => Rich ? rich : plain;
        static float Smooth(float a, float b, float x) { float t = Mathf.Clamp((x - a) / (b - a), 0f, 1f); return t * t * (3f - 2f * t); }
        static Color Mix(Color a, Color b, float t) => a.Lerp(b, Mathf.Clamp(t, 0f, 1f));

        static void Eye(MeshBuilder b, Vector3 p, float r, int side)
        {
            b.Sphere(p, r, Ink, 7, 10);
            b.Sphere(p + new Vector3(side * r * 0.6f, r * 0.45f, -r * 0.5f), r * 0.34f, White, 5, 6);
        }

        /// <summary>Rings of m points round a line of middles: at(i, angle) from ring i's middle, colour col(i, angle).</summary>
        static void Rings(MeshBuilder b, int rows, int m, Func<int, Vector3> mid, Func<int, float, Vector3> at, Func<int, float, Color> col)
        {
            var g = new Vector3[rows, m];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < m; j++) g[i, j] = mid(i) + at(i, Mathf.Tau * j / m);
            b.Grid(g, Colors.White, wrapU: true, colorAt: (i, j) => col(i, Mathf.Tau * j / m), inside: (i, _) => mid(i));
        }

        // ---------------------------------------------------------------- turtle (its shell about a metre)

        static readonly Color Skin = C("#7fae6a"), ShellC = C("#5f4226"), Plastron = C("#efe0b0"), Barnacle = C("#d9d2c0");
        /// <summary>The joints of a turtle's flippers: the front ones, the back ones (of the right side; x mirrored).</summary>
        public static readonly Vector3 FrontJoint = new(0.36f, 0.02f, -0.36f), BackJoint = new(0.3f, 0f, 0.42f);
        static Baked turtle; static readonly Baked[] flippers = new Baked[4];

        /// <summary>The middles of its back's scutes, in the shell's outline (-1..1).</summary>
        static readonly Vector2[] Scutes = { new(0, -0.72f), new(0, -0.4f), new(0, -0.02f), new(0, 0.36f), new(0, 0.7f), new(0.5f, -0.56f), new(0.62f, -0.18f), new(0.6f, 0.22f), new(0.44f, 0.58f), new(-0.5f, -0.56f), new(-0.62f, -0.18f), new(-0.6f, 0.22f), new(-0.44f, 0.58f) };

        /// <summary>Its skin: scales with pale lines between them, paler below.</summary>
        static Color Scales(Vector3 p, float sd, bool under)
        {
            float w = 0.5f + 0.5f * Mathf.Sin(p.X * 21f + 2f * Mathf.Sin(p.Z * 13f + sd)) * Mathf.Sin(p.Z * 19f + 2f * Mathf.Sin(p.Y * 15f + sd));
            return Mix(C("#e4e6b4"), under ? Skin.Lerp(Plastron, 0.6f) : Skin, w * 2.2f);
        }

        public static Mesh Turtle => TurtleB.Mesh;
        static Baked TurtleB => turtle ??= Bake(b =>
        {
            int rows = N(20, 9), m = N(66, 22);
            var g = new Vector3[rows + 1, m]; var gap = new float[rows + 1, m]; var near = new float[rows + 1, m];
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j < m; j++)
                {
                    float rho = i / (float)rows, a = Mathf.Tau * j / m, f = Mathf.PosMod(j * 22f / m, 1f); var o = new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); var q = o * rho;
                    float d0 = 9f, d1 = 9f;
                    foreach (var c in Scutes) { float d = new Vector2(q.X - c.X, (q.Y - c.Y) * 0.95f).Length(); if (d < d0) { d1 = d0; d0 = d; } else if (d < d1) d1 = d; }
                    bool edge = rho > 0.83f;
                    gap[i, j] = edge ? Mathf.Min(Mathf.Min(f, 1f - f) * 0.5f, (rho - 0.83f) * 1.6f) : Mathf.Min(d1 - d0, (0.83f - rho) * 1.6f);
                    near[i, j] = edge ? Mathf.Abs(rho - 0.93f) : d0;
                    float k = (1f - 0.12f * Mathf.Pow(Mathf.Max(0f, o.Y), 2f) + 0.05f * Mathf.Abs(o.X)) * (1f + (rho > 0.9f ? 0.05f * Mathf.Sin(Mathf.Pi * f) : 0f) + 0.05f * Smooth(0.8f, 1f, rho));
                    g[i, j] = new Vector3(q.X * 0.46f * k, 0.02f + 0.25f * (1f - Mathf.Pow(rho, 2.4f)) + (edge ? 0.014f : 0.024f) * Smooth(0f, 0.1f, gap[i, j]), q.Y * 0.58f * k);
                }
            b.Grid(g, ShellC, wrapU: true, inside: (_, _) => Up * -0.3f, colorAt: (i, j) =>
            {
                float streak = Mathf.Sin(Mathf.Tau * j / m * 23f + near[i, j] * 40f);
                return Mix(ShellC, Shade(Mix(C("#dfa850"), C("#8a5f33"), near[i, j] * 3.2f), 0.06f * streak), Smooth(0.012f, 0.075f, gap[i, j]));
            });
            var under = new Vector3[5, m]; var ky = new[] { (1f, 0.02f), (0.93f, -0.02f), (0.72f, -0.1f), (0.35f, -0.125f), (0f, -0.125f) };
            for (int i = 0; i < 5; i++) for (int j = 0; j < m; j++) under[i, j] = new Vector3(g[rows, j].X * ky[i].Item1, ky[i].Item2, g[rows, j].Z * ky[i].Item1);
            b.Grid(under, Plastron, wrapU: true, inside: (_, _) => Up * 0.4f, colorAt: (i, j) => i == 0 ? ShellC : i == 1 ? ShellC.Lerp(Plastron, 0.5f) : Plastron.Darkened(j % 11 == 0 ? 0.18f : i == 2 ? 0.06f : 0f));
            // neck and head: a beak, heavy lids
            var hd = new[] { (-0.42f, 0.02f, 0.13f, 0.1f), (-0.54f, 0.05f, 0.12f, 0.1f), (-0.66f, 0.09f, 0.11f, 0.1f), (-0.76f, 0.115f, 0.125f, 0.115f), (-0.85f, 0.12f, 0.125f, 0.11f), (-0.92f, 0.105f, 0.1f, 0.09f), (-0.975f, 0.085f, 0.06f, 0.06f), (-1.01f, 0.06f, 0f, 0f) };
            Rings(b, hd.Length, N(18, 9), i => new(0, hd[i].Item2, hd[i].Item1), (i, a) => new(Mathf.Sin(a) * hd[i].Item3, Mathf.Cos(a) * hd[i].Item4, 0f),
                (i, a) => i > 5 ? C("#c9b878").Darkened(0.08f * (i - 5)) : Scales(new(Mathf.Sin(a) * hd[i].Item3, Mathf.Cos(a) * hd[i].Item4, hd[i].Item1), 1f, Mathf.Cos(a) < -0.3f));
            foreach (int s in new[] { -1, 1 })
            {
                Eye(b, new(s * 0.108f, 0.145f, -0.865f), 0.034f, s);
                b.Limb(new Vector3[] { new(s * 0.1f, 0.18f, -0.91f), new(s * 0.13f, 0.187f, -0.865f), new(s * 0.112f, 0.18f, -0.82f) }, new[] { 0.012f, 0.016f, 0.01f }, Skin.Darkened(0.14f), 5, 0.7f, 205);
                if (Rich) b.Limb(new Vector3[] { new(s * 0.045f, 0.07f, -0.985f), new(s * 0.09f, 0.075f, -0.93f), new(s * 0.115f, 0.095f, -0.85f) }, new[] { 0.005f, 0.006f, 0.003f }, Skin.Darkened(0.5f), 4, 0.7f, 206);
            }
            b.Limb(new Vector3[] { new(0, 0f, 0.5f), new(0, 0.01f, 0.62f), new(0, -0.01f, 0.74f) }, new[] { 0.055f, 0.03f, 0f }, Skin, 6, 0.6f, 206);
            if (Rich)
                foreach (var (x, z) in new[] { (0.2f, 0.24f), (0.26f, 0.32f), (-0.25f, -0.2f), (0.21f, 0.34f) })
                    b.Turned(new(x, 0.262f - 0.62f * (x * x + 0.7f * z * z), z), new Vector2[] { new(0.034f, -0.015f), new(0.022f, 0.022f), new(0.012f, 0.012f), new(0f, 0.01f) }, Barnacle, 6, 0.3f, 207);
        });

        /// <summary>A flipper, from its joint out to its side (s -1 the left, +1 the right): a blade that sweeps back to a point.</summary>
        public static Mesh Flipper(int s, bool front) => FlipperB(s, front).Mesh;
        static Baked FlipperB(int s, bool front)
        {
            int at = (front ? 0 : 2) + (s > 0 ? 1 : 0);
            return flippers[at] ??= Bake(b =>
            {
                float L = front ? 0.68f : 0.32f, W = front ? 0.125f : 0.1f; int n = front ? N(10, 5) : N(6, 4);
                var wide = new[] { 0.75f, 1f, 0.98f, 0.86f, 0.66f, 0.45f, 0.24f, 0f };
                var cut = new Vector2[] { new(-1f, 0f), new(-0.8f, 0.95f), new(-0.3f, 1f), new(0.4f, 0.55f), new(1f, 0f), new(0.4f, -0.5f), new(-0.3f, -0.9f), new(-0.8f, -0.9f) };
                var g = new Vector3[n + 1, 8]; var mid = new Vector3[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, f = t * 7f, th = 0.034f * (1f - 0.8f * t); int k = Math.Min((int)f, 6);
                    float w = W * Mathf.Lerp(wide[k], wide[k + 1], f - k);
                    mid[i] = new(s * L * (t - 0.12f * t * t), 0.03f * Mathf.Sin(t * 3f), L * ((front ? 0.62f * t * t : 0.75f * t) - 0.02f));
                    var d = new Vector3(-(front ? 0.9f * t : 0.6f) * s, 0f, 1f).Normalized();
                    for (int j = 0; j < 8; j++) g[i, j] = mid[i] + d * w * cut[j].X + Up * cut[j].Y * th;
                }
                b.Grid(g, Skin, wrapU: true, inside: (i, _) => mid[i], colorAt: (i, j) => Mix(Scales(g[i, j] * 1.6f, 3f, j > 4), C("#e8e2b0"), j is 0 or 7 ? 0.5f : 0f));
            });
        }

        // ---------------------------------------------------------------- ray (a manta, 2.5 m across)

        static Baked ray;
        public static Mesh Ray => RayB.Mesh;
        static Baked RayB => ray ??= Bake(b =>
        {
            Color back = C("#33507f"), belly = C("#eef2f4"), pale = C("#c4d6ea"), dark = C("#20345c");
            int n = N(13, 6), m = N(14, 5);
            foreach (int s in new[] { -1, 1 })
            {
                foreach (int up in new[] { 1, -1 })
                {
                    var g = new Vector3[n + 1, m + 1];
                    for (int i = 0; i <= n; i++)
                        for (int j = 0; j <= m; j++)
                        {
                            float t = i / (float)n, c = j / (float)m, lead = -0.62f + 0.1f * t + 0.5f * Mathf.Pow(t, 2.4f), trail = 0.56f - 0.62f * Mathf.Pow(t, 0.75f) + 0.62f * Mathf.Pow(t, 3.4f) + 0.02f * Mathf.Sin(t * 20f) * (1f - t);
                            float th = (0.15f * Mathf.Pow(1f - t, 0.9f) + 0.012f * (1f - t)) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Clamp(c * 0.92f + 0.07f, 0f, 1f))), 0.75f);
                            g[i, j] = new(s * t * 1.25f, up * th * (up > 0 ? 1f : 0.7f) + 0.07f * t * t, lead + (trail - lead) * c);
                        }
                    b.Grid(g, back, inside: (i, j) => g[i, j] - Up * up, colorAt: (i, j) =>
                    {
                        float t = i / (float)n, c = j / (float)m;
                        if (up > 0)
                        {
                            float chev = Smooth(0.14f, 0.03f, Mathf.Abs(c - (0.22f + 0.34f * Mathf.Abs(t - 0.24f)))) * Smooth(0.05f, 0.13f, t) * Smooth(0.55f, 0.42f, t);
                            return Mix(Mix(Mix(back, pale, 0.85f * chev), dark, 0.5f * Smooth(0.6f, 1f, c)), C("#dfe8f2"), 0.8f * Smooth(0.9f, 1f, t));
                        }
                        bool spot = Mathf.Sin(t * 40f + c * 13f) * Mathf.Sin(c * 34f + t * 9f) > 0.6f && c is > 0.1f and < 0.7f && t < 0.45f;
                        return Mix(Mix(belly, C("#8d9cb4"), spot ? 0.9f : 0f), C("#6f86ac"), 0.8f * Smooth(0.82f, 1f, c) + 0.7f * Smooth(0.85f, 1f, t));
                    });
                }
                if (Rich)
                    for (int k = 0; k < 5; k++)
                    {
                        float z = -0.3f + 0.085f * k, y = -0.098f + 0.004f * k;
                        b.Limb(new Vector3[] { new(s * 0.07f, y, z), new(s * 0.15f, y - 0.003f, z - 0.012f), new(s * 0.23f, y + 0.015f, z + 0.01f) }, new[] { 0.007f, 0.011f, 0.004f }, C("#5d6f92"), 4, 0.6f, 232 + k);
                    }
                // the horns: broad fins rolled forward
                b.Sweep(new Vector3[] { new(s * 0.2f, 0f, -0.54f), new(s * 0.235f, 0f, -0.7f), new(s * 0.22f, -0.02f, -0.82f), new(s * 0.16f, -0.05f, -0.92f) }, new[] { 0.028f, 0.026f, 0.022f, 0.008f }, new[] { 0.085f, 0.08f, 0.065f, 0.02f }, back, 8);
                b.Lump(new(s * 0.245f, 0.03f, -0.52f), new Vector3(0.05f, 0.05f, 0.075f), back, 230, 1, 0.04f, 0.8f);
                Eye(b, new(s * 0.27f, 0.036f, -0.54f), 0.034f, s);
            }
            b.Sweep(new Vector3[] { new(-0.17f, -0.025f, -0.6f), new(0, -0.045f, -0.625f), new(0.17f, -0.025f, -0.6f) }, new[] { 0.02f, 0.02f, 0.02f }, new[] { 0.03f, 0.03f, 0.03f }, dark.Darkened(0.2f), 6);
            b.Limb(new Vector3[] { new(0, 0.03f, 0.44f), new(0, 0.04f, 0.8f), new(0, 0.02f, 1.3f), new(0, 0.05f, 2.1f) }, new[] { 0.05f, 0.026f, 0.014f, 0f }, back, 6, 0.7f, 231);
            foreach (int s in new[] { -1, 1 })
                b.Fan(back, Vector3.Right * s, new Vector3[] { new(s * 0.012f, 0.05f, 0.38f), new(s * 0.004f, 0.17f, 0.56f), new(0, 0.16f, 0.64f), new(s * 0.004f, 0.05f, 0.62f) });
        }, SeaMat.Ray);

        // ---------------------------------------------------------------- whale (a humpback, about 11 m)

        static readonly Color WBack = C("#3f6488"), WBelly = C("#e6ecee");
        /// <summary>The body, nose to tail: z, half width, half height, the middle's height.</summary>
        static readonly float[][] WKeys =
        {
            new[] { -5.52f, 0f, 0f, -0.16f }, new[] { -5.42f, 0.24f, 0.2f, -0.16f }, new[] { -5.2f, 0.58f, 0.46f, -0.14f }, new[] { -4.8f, 1f, 0.82f, -0.1f }, new[] { -4.1f, 1.32f, 1.14f, -0.05f }, new[] { -3.2f, 1.52f, 1.36f, 0f },
            new[] { -2.2f, 1.6f, 1.47f, 0.02f }, new[] { -1.1f, 1.56f, 1.46f, 0.03f }, new[] { 0f, 1.4f, 1.35f, 0.06f }, new[] { 1f, 1.17f, 1.17f, 0.1f }, new[] { 1.9f, 0.92f, 0.96f, 0.15f }, new[] { 2.7f, 0.68f, 0.76f, 0.19f },
            new[] { 3.4f, 0.47f, 0.57f, 0.23f }, new[] { 4f, 0.32f, 0.4f, 0.25f }, new[] { 4.6f, 0.2f, 0.2f, 0.26f },
        };
        public static readonly Vector3 WhaleJoint = new(1.3f, -0.65f, -2f);
        static Baked whale; static readonly Baked[] whaleFins = new Baked[2];

        /// <summary>The skin at t (0 the nose .. 1 the tail) and an angle (0 under the belly, half a turn the back).</summary>
        static Vector3 WSkin(float t, float a, out float[] key)
        {
            float f = Mathf.Clamp(t, 0f, 1f) * (WKeys.Length - 1); int i = Math.Min((int)f, WKeys.Length - 2);
            key = new float[4];
            for (int q = 0; q < 4; q++) key[q] = Mathf.Lerp(WKeys[i][q], WKeys[i + 1][q], f - i);
            float c = Mathf.Cos(a);
            return new(Mathf.Sin(a) * key[1], key[3] - c * key[2] * (c > 0f ? 0.86f : 1f), key[0]);
        }

        public static Mesh Whale => WhaleB.Mesh;
        static Baked WhaleB => whale ??= Bake(b =>
        {
            int rows = N(30, 14), m = N(44, 16);
            var g = new Vector3[rows + 1, m]; var mid = new Vector3[rows + 1];
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j < m; j++)
                {
                    float a = Mathf.Tau * j / m, c = Mathf.Cos(a); var p = WSkin(i / (float)rows, a, out var k); mid[i] = new(0, k[3], k[0]);
                    // pleats under its throat, knuckles on its tail
                    float pleat = Rich ? Smooth(0.35f, 0.75f, c) * Smooth(0.9f, -0.6f, k[0]) : 0f;
                    g[i, j] = mid[i] + (p - mid[i]) * (j % 2 == 1 ? 1f - 0.03f * pleat : 1f) + Up * (c < -0.94f && Rich ? 0.05f * Mathf.Sin(k[0] * 6f) * Smooth(1.6f, 2.2f, k[0]) : 0f);
                }
            b.Grid(g, WBack, wrapU: true, inside: (i, _) => mid[i], colorAt: (i, j) =>
            {
                float z = mid[i].Z, a = Mathf.Tau * j / m, c = Mathf.Cos(a), jaw = 0.18f + 0.16f * Smooth(-4.8f, -2.4f, z) + 0.3f * Smooth(0.4f, 3.4f, z);
                float k = Smooth(jaw - 0.09f, jaw + 0.13f + 0.12f * Mathf.Sin(z * 3.1f + Mathf.Sin(a * 5f)), c), pleat = Smooth(0.35f, 0.7f, c) * Smooth(0.8f, -0.5f, z);
                var cc = Mix(Shade(WBack, 0.07f * Mathf.Sin(z * 2.2f + 3f * Mathf.Sin(a * 2f)) - 0.12f * Smooth(-0.6f, -1f, c)), WBelly, k);
                return j % 2 == 1 && Rich ? cc.Darkened(0.34f * pleat) : cc;
            });
            foreach (int s in new[] { -1, 1 })
            {
                b.Limb(new Vector3[] { new(s * 0.2f, -0.17f, -5.44f), new(s * 0.82f, -0.17f, -5f), new(s * 1.2f, -0.24f, -4.4f), new(s * 1.43f, -0.42f, -3.7f), new(s * 1.51f, -0.36f, -3.3f), new(s * 1.54f, -0.2f, -3.05f) }, new[] { 0.045f, 0.055f, 0.055f, 0.055f, 0.045f, 0.01f }, WBack.Darkened(0.32f), N(6, 4), 0.7f, 250);
                b.Lump(new(s * 1.5f, 0.02f, -3.05f), new Vector3(0.1f, 0.16f, 0.2f), WBack.Lightened(0.1f), 251, 1, 0.04f, 0.8f);
                Eye(b, new(s * 1.58f, 0f, -3.1f), 0.085f, s);
                if (Rich)
                {
                    b.Limb(new Vector3[] { new(s * 1.52f, 0.16f, -3.28f), new(s * 1.62f, 0.12f, -3.1f), new(s * 1.55f, 0.13f, -2.92f) }, new[] { 0.02f, 0.045f, 0.02f }, WBack.Darkened(0.08f), 5, 0.7f, 252);
                    // knobs along its jaw and brow
                    for (int k = 0; k < 13; k++)
                    {
                        var p = WSkin((1.7f + 0.34f * (k % 7)) / (WKeys.Length - 1f), s * (k < 7 ? 1.78f : 2.86f), out _);
                        b.Lump(p, new Vector3(0.05f, 0.05f, 0.06f) * (0.8f + 0.6f * H(253, k)), WBack.Lightened(0.06f), 256 + k, 0, 0.1f, 0.9f);
                    }
                    // barnacles in clusters, on the skin
                    foreach (var (t0, a0) in new[] { (0.16f, 0.95f), (0.42f, 1.15f), (0.4f, 2.6f), (0.62f, 2.2f) })
                        for (int k = 0; k < 6; k++)
                        {
                            float r = 0.018f * Mathf.Sqrt(k); var p = WSkin(t0 + r * Mathf.Cos(k * 2.4f) * 0.6f, s * (a0 + r * Mathf.Sin(k * 2.4f) * 3.4f), out var key);
                            var o = (p - new Vector3(0, key[3], key[0])).Normalized(); float w = 0.045f + 0.035f * H(254, k + (int)(t0 * 90f));
                            b.Limb(p - o * 0.02f, p + o * w * 0.9f, w, w * 0.55f, Barnacle, 6, 0.4f, 255 + k);
                        }
                    b.Limb(new Vector3[] { new(s * 0.05f, 1.36f, -3f), new(s * 0.1f, 1.4f, -2.8f), new(s * 0.05f, 1.44f, -2.62f) }, new[] { 0.03f, 0.045f, 0.03f }, WBack.Darkened(0.45f), 6, 0.7f, 259);
                }
            }
            // the little fin on its back
            b.Sweep(new Vector3[] { new(0, 1.18f, 0.5f), new(0, 1.34f, 1.1f), new(0, 1.52f, 1.62f), new(0, 1.5f, 1.85f) }, new[] { 0.24f, 0.17f, 0.07f, 0.01f }, new[] { 0.26f, 0.22f, 0.14f, 0.02f }, WBack, N(8, 5));
            // the fluke: two lobes, scalloped behind
            int fk = N(12, 5); var q = new[] { 0f, 0.2f, 0.5f, 0.8f, 1f };
            foreach (int s in new[] { -1, 1 })
                foreach (int up in new[] { 1, -1 })
                {
                    var f = new Vector3[fk + 1, 5];
                    for (int i = 0; i <= fk; i++)
                        for (int j = 0; j < 5; j++)
                        {
                            float t = i / (float)fk, lead = 0.95f * Mathf.Pow(t, 1.25f) + 0.05f * Mathf.Sin(t * 3f), trail = Mathf.Max(lead, 0.72f + 0.5f * Mathf.Pow(t, 2.2f) - 0.3f * Mathf.Exp(-t * 14f) + (t < 0.95f && Rich ? 0.04f * (i % 2) : 0f));
                            f[i, j] = new(s * 1.95f * t, 0.26f + up * 0.13f * Mathf.Pow(1f - t, 0.8f) * Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Clamp(q[j] * 0.9f + 0.08f, 0f, 1f))) + 0.12f * t * t, 4.3f + lead + (trail - lead) * q[j]);
                        }
                    b.Grid(f, WBack, inside: (i, j) => f[i, j] - Up * up, colorAt: (i, j) => up > 0 ? WBack.Darkened(0.1f * (j % 4 == 0 ? 1f : 0f)) : Mix(WBelly, WBack, 0.9f * Smooth(2.6f, 4f, j) + 0.7f * Smooth(0.75f, 1f, i / (float)fk) + (Mathf.Sin(i * 3f + j * 5f) > 0.6f ? 0.4f : 0f)));
                }
            b.Lump(new(0, 0.26f, 4.55f), new Vector3(0.24f, 0.17f, 0.4f), WBack, 262, 1, 0.04f, 0.8f);
        }, SeaMat.Whale);

        /// <summary>Its long fin, scalloped in front, white beneath.</summary>
        public static Mesh WhaleFin(int s) => WhaleFinB(s).Mesh;
        static Baked WhaleFinB(int s) => whaleFins[s > 0 ? 1 : 0] ??= Bake(b =>
        {
            int n = N(13, 6); var cut = new Vector2[] { new(-1f, 0f), new(-0.6f, 0.9f), new(0.1f, 0.8f), new(1f, 0f), new(0.1f, -0.7f), new(-0.6f, -0.9f) };
            var g = new Vector3[n + 1, 6]; var mid = new Vector3[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, w = 0.42f * (0.7f + 0.5f * Mathf.Sin(Mathf.Pi * Mathf.Min(1f, t * 0.8f + 0.2f))) * (1f - Mathf.Pow(t, 5f)) + 0.02f, th = 0.13f * (1f - 0.75f * t), bump = t > 0.15f && t < 0.97f && Rich ? 0.055f * (i % 2) : 0f;
                mid[i] = new(s * 2.5f * t, -0.28f * Mathf.Sin(t * 2.4f), 1.35f * t * t + 0.1f * t); var d = new Vector3(-0.55f * t * s, 0f, 1f).Normalized();
                for (int j = 0; j < 6; j++) g[i, j] = mid[i] + d * (cut[j].X * w - (j == 0 ? bump : 0f)) + Up * cut[j].Y * th;
            }
            b.Grid(g, WBack, wrapU: true, inside: (i, _) => mid[i], colorAt: (i, j) => j > 3 ? Mix(WBack, WBelly, 0.8f) : j == 0 ? Mix(WBack, WBelly, i % 2 == 0 ? 0.15f : 0.45f) : WBack);
        });

        // ---------------------------------------------------------------- jellyfish (its bell half a metre; coloured per instance)

        static Baked jelly;
        public static Mesh Jelly => JellyB.Mesh;
        static Baked JellyB => jelly ??= Bake(b =>
        {
            Color c = Colors.White, deep = new(0.8f, 0.8f, 0.8f), soft = new(0.9f, 0.9f, 0.9f);
            int m = N(24, 12);
            var prof = new Vector2[] { new(0f, 0.27f), new(0.08f, 0.262f), new(0.155f, 0.23f), new(0.215f, 0.17f), new(0.25f, 0.09f), new(0.262f, 0.02f), new(0.25f, -0.028f) };
            var g = new Vector3[prof.Length, m];
            // (ribs, and lappets along its rim)
            for (int i = 0; i < prof.Length; i++)
                for (int j = 0; j < m; j++) g[i, j] = D(Mathf.Tau * j / m) * prof[i].X * (1f + (j % 3 == 1 ? 0.04f * i / 6f : 0f)) + Up * (prof[i].Y - (i == 6 ? 0.03f * (0.5f + 0.5f * Mathf.Cos(Mathf.Tau * j / 3f)) : 0f));
            b.Grid(g, c, wrapU: true, inside: (_, _) => Vector3.Zero, colorAt: (i, j) => i == 0 ? c : j % 3 == 0 ? deep : i > 4 ? soft : c);
            for (int k = 0; k < 4; k++)
            {
                float a = Mathf.Tau * k / 4f;
                if (Rich)
                {
                    // the ring in its crown
                    var ring = new Vector3[6]; var rr = new float[6];
                    for (int i = 0; i < 6; i++) { float q = -2.4f + 0.96f * i; ring[i] = D(a) * 0.095f + Up * (0.13f + 0.02f * Mathf.Cos(q)) + D(a + q) * 0.05f; rr[i] = 0.014f; }
                    b.Limb(ring, rr, c, 4, 0.7f, 271 + k);
                }
                int n = N(9, 5); var p = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) { float t = i / (float)n; p[i] = D(a + 2.1f * t) * (0.05f + 0.05f * t) + Up * (0.1f - 0.95f * t); }
                SeaGardenMeshes.Ribbon(b, p, D(a + 1.57f), 0.075f, 0.2f, 1.1f, _ => c, k);
            }
            int threads = N(16, 8);
            for (int k = 0; k < threads; k++)
            {
                float a = Mathf.Tau * k / threads, l = 0.75f + 0.55f * H(272, k);
                b.Limb(new[] { D(a) * 0.245f - Up * 0.03f, D(a) * 0.27f - Up * l * 0.35f, D(a + 0.2f) * 0.21f - Up * l * 0.7f, D(a + 0.5f) * 0.25f - Up * l }, new[] { 0.008f, 0.006f, 0.005f, 0f }, deep, 3, 0.4f, 275 + k);
            }
        });
        public static readonly Color[] JellyTints = { C("#f2a8e0"), C("#8fd8ff"), C("#c0a0ff"), C("#ffc08a"), C("#9ff0d0") };

        // ---------------------------------------------------------------- octopus (sitting, about 0.9 m high)

        static readonly Color OSkin = C("#e07a5a"), OPale = C("#f7c9b0");
        static Baked octoHead; static readonly Baked[] octoArms = new Baked[4];

        public static Mesh OctopusHead => OctopusHeadB.Mesh;
        static Baked OctopusHeadB => octoHead ??= Bake(b =>
        {
            // the mantle: a soft bag with warts, over a neck
            int rows = N(18, 9), m = N(26, 12);
            var g = new Vector3[rows + 1, m]; var wart = new float[rows + 1, m];
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j < m; j++)
                {
                    float th = Mathf.Pi * i / rows, a = Mathf.Tau * j / m; var d = new Vector3(Mathf.Sin(th) * Mathf.Sin(a), Mathf.Cos(th), -Mathf.Sin(th) * Mathf.Cos(a));
                    float w = wart[i, j] = Mathf.Clamp(3f * Mathf.Sin(d.X * 17f + 2f * Mathf.Sin(d.Y * 11f)) * Mathf.Sin(d.Y * 15f + 2f * Mathf.Sin(d.Z * 13f)), 0f, 1f), k = 1f + 0.035f * w, sw = 0.62f + 0.38f * Smooth(-0.75f, 0.25f, d.Y);
                    g[i, j] = new(d.X * 0.29f * sw * k, 0.5f + d.Y * 0.4f * k, 0.1f * Smooth(-0.6f, 0.6f, d.Y) + d.Z * 0.31f * sw * k);
                }
            b.Grid(g, OSkin, wrapU: true, inside: (i, _) => new(0, 0.5f, 0.08f), colorAt: (i, j) => Mix(OSkin.Darkened(0.2f * i / rows), OSkin.Lightened(0.26f), wart[i, j]));
            // the web between its arms
            int wm = N(32, 16); var web = new Vector3[5, wm]; var wr = new Vector2[] { new(0.13f, 0.3f), new(0.2f, 0.2f), new(0.3f, 0.12f), new(0.38f, 0.06f), new(0.43f, 0.025f) };
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < wm; j++)
                {
                    float w = Mathf.Cos(j * 8f / wm * Mathf.Tau); var o = D(-Mathf.Tau * j / wm - 0.2f);
                    web[i, j] = o * wr[i].X * (1f - 0.3f * i / 4f * (0.5f - 0.5f * w)) + Up * wr[i].Y * (1f + 0.3f * w);
                }
            b.Grid(web, OSkin, wrapU: true, inside: (_, _) => Up * -0.4f, colorAt: (i, j) => Mix(OSkin, OSkin.Darkened(0.2f), 0.5f - 0.5f * Mathf.Cos(j * 8f / wm * Mathf.Tau)));
            foreach (int s in new[] { -1, 1 })
            {
                b.Lump(new(s * 0.15f, 0.4f, -0.16f), new Vector3(0.095f, 0.1f, 0.09f), OSkin.Lightened(0.08f), 283, 1, 0.03f, 0.8f);
                b.Sphere(new(s * 0.17f, 0.41f, -0.215f), 0.058f, C("#f6e7b8"), 8, 12);
                // (its pupils lie across)
                b.Sweep(new Vector3[] { new(s * 0.17f - 0.032f, 0.41f, -0.258f), new(s * 0.17f, 0.404f, -0.267f), new(s * 0.17f + 0.032f, 0.41f, -0.258f) }, new[] { 0.013f, 0.02f, 0.013f }, new[] { 0.012f, 0.012f, 0.012f }, Ink, 8);
                b.Sphere(new(s * 0.17f + 0.013f, 0.43f, -0.264f), 0.012f, White, 5, 6);
                b.Limb(new Vector3[] { new(s * 0.09f, 0.462f, -0.21f), new(s * 0.17f, 0.482f, -0.238f), new(s * 0.24f, 0.458f, -0.19f) }, new[] { 0.012f, 0.019f, 0.012f }, OSkin.Darkened(0.12f), 6, 0.8f, 284);
            }
            if (Rich) b.Sweep(new Vector3[] { new(0.12f, 0.3f, -0.12f), new(0.17f, 0.28f, -0.2f), new(0.18f, 0.29f, -0.25f) }, new[] { 0.045f, 0.036f, 0.04f }, new[] { 0.045f, 0.036f, 0.04f }, OSkin.Lightened(0.1f), 8);
        });

        /// <summary>An arm along +X from the octopus' middle, lying on the ground: two rows of suckers, its tip curled up (four kinds).</summary>
        public static Mesh OctopusArm(int kind) => OctopusArmB(kind).Mesh;
        static Baked OctopusArmB(int kind) => octoArms[kind & 3] ??= Bake(b =>
        {
            int seed = 300 + (kind & 3) * 7, n = N(16, 9);
            float len = 0.7f + 0.4f * H(seed, 1), w = (H(seed, 2) - 0.5f) * 0.9f; const float curl = 0.72f;
            var p = new Vector3[n + 1]; var r = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, q = Mathf.Min(1f, t / curl);
                p[i] = new(0.1f + len * q * 0.9f, 0.17f * (1f - q) * (1f - q) + 0.045f, w * q * q * 0.6f);
                if (t > curl) { float u = (t - curl) / (1f - curl) * 5.2f, rr = 0.1f * (1f - 0.55f * (t - curl) / (1f - curl)); p[i] += new Vector3(Mathf.Sin(u) * rr, 0.1f - Mathf.Cos(u) * rr, 0.02f * u * (w > 0f ? 1f : -1f)); }
                r[i] = 0.105f * Mathf.Pow(1f - t, 0.8f) + (i == n ? 0f : 0.006f);
            }
            b.Sweep(p, r, r, OSkin, N(8, 5), colorAt: (i, j) => Mix(OSkin, OSkin.Lightened(0.2f), H(seed + i, j) - 0.45f));
            if (!Rich) return;
            for (int i = 2; i < n - 2; i++)
            {
                var side = Up.Cross((p[i + 1] - p[i - 1]).Normalized()).Normalized();
                foreach (int s in new[] { -1, 1 }) b.Turned(p[i] + side * s * r[i] * 0.72f - Up * r[i] * 0.52f, new Vector2[] { new(r[i] * 0.36f, -0.006f), new(r[i] * 0.3f, 0.016f), new(0f, 0.006f) }, OPale, 6, 0.5f, seed + i);
            }
        });

        // ---------------------------------------------------------------- sea horse (0.43 m; coloured per instance)

        static Baked seahorse;
        public static Mesh Seahorse => SeahorseB.Mesh;
        static Baked SeahorseB => seahorse ??= Bake(b =>
        {
            Color c = Foliage(0f), pale = World.Foliage.Tint(Colors.White);
            // from its neck down to the curled tail, in rings of armour
            int n = N(28, 14), m = N(8, 6);
            var p = new Vector3[n + 1]; var r = new float[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, s = t < 0.46f ? t / 0.46f : (t - 0.46f) / 0.54f;
                if (t < 0.46f)
                {
                    p[i] = new(0, 0.335f - 0.255f * s, 0.004f + 0.06f * Mathf.Sin(s * 3f) - 0.03f * Mathf.Sin(s * 6f));
                    r[i] = 0.024f + 0.03f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.Pi * Mathf.Clamp(s * 0.92f + 0.02f, 0f, 1f))), 1.3f);
                }
                else
                {
                    float a = s * 7.4f, rr = 0.05f * (1f - 0.72f * s);
                    p[i] = new(0, 0.08f - 0.05f * Mathf.Min(1f, s * 3f) - Mathf.Sin(a) * rr, 0.02f - (1f - Mathf.Cos(a)) * rr * 0.8f); r[i] = 0.026f * (1f - 0.86f * s);
                }
            }
            Rings(b, n + 1, m, i => p[i], (i, a) =>
            {
                var tg = (p[Math.Min(n, i + 1)] - p[Math.Max(0, i - 1)]).Normalized(); var nn = tg.Cross(Vector3.Right).Normalized(); float k = i % 2 == 0 ? 1.15f : 0.9f;
                return Vector3.Right * Mathf.Cos(a) * r[i] * 0.82f * k + nn * Mathf.Sin(a) * r[i] * k;
            }, (i, _) => i % 2 == 0 ? c : Foliage(-0.28f));
            b.Lump(new(0, 0.352f, -0.012f), new Vector3(0.033f, 0.038f, 0.044f), c, 292, 1, 0.03f, 0.8f);
            b.Sweep(new Vector3[] { new(0, 0.348f, -0.045f), new(0, 0.338f, -0.09f), new(0, 0.33f, -0.118f), new(0, 0.329f, -0.126f) }, new[] { 0.017f, 0.0115f, 0.013f, 0.018f }, new[] { 0.019f, 0.013f, 0.015f, 0.02f }, pale, N(8, 5));
            foreach (int s in new[] { -1, 1 })
            {
                Eye(b, new(s * 0.029f, 0.362f, -0.03f), 0.0115f, s);
                b.Fan(pale, new Vector3(s, 0.2f, 0.3f), new Vector3[] { new(s * 0.024f, 0.33f, 0.012f), new(s * 0.04f, 0.352f, 0.03f), new(s * 0.055f, 0.338f, 0.046f), new(s * 0.042f, 0.318f, 0.03f) });
                b.Fan(Foliage(-0.15f), new Vector3(-s, -0.2f, -0.3f), new Vector3[] { new(s * 0.024f, 0.33f, 0.012f), new(s * 0.04f, 0.352f, 0.03f), new(s * 0.055f, 0.338f, 0.046f), new(s * 0.042f, 0.318f, 0.03f) });
                if (Rich) for (int k = 0; k < 3; k++) b.Limb(new Vector3(s * 0.02f, 0.38f, -0.028f + 0.016f * k), new Vector3(s * 0.028f, 0.398f, -0.03f + 0.018f * k), 0.006f, 0f, pale, 4, 0.4f, 294 + k);
            }
            // its crown
            for (int k = 0; k < N(5, 3); k++)
            {
                var o = D(Mathf.Tau * k / 5f);
                b.Limb(new[] { new Vector3(0, 0.38f, -0.004f), new Vector3(0, 0.415f, -0.004f) + o * 0.018f, new Vector3(0, 0.43f, -0.004f) + o * 0.027f }, new[] { 0.009f, 0.007f, 0f }, pale, 4, 0.5f, 297 + k);
            }
            if (Rich) for (int k = 2; k < 14; k += 2) b.Limb(p[k] + new Vector3(0, 0, r[k] * 0.9f), p[k] + new Vector3(0, 0.008f, r[k] + 0.018f), 0.007f, 0f, pale, 4, 0.4f, 302 + k);
            // the fin on its back, fluted
            var fin = new Vector3[5, 2];
            for (int i = 0; i < 5; i++) { float t = i / 4f; fin[i, 0] = new(0, 0.13f + 0.11f * t, 0.072f + 0.018f * Mathf.Sin(t * Mathf.Pi)); fin[i, 1] = new(0.008f * (i % 2 == 0 ? 1f : -1f), 0.135f + 0.12f * t, 0.085f + 0.055f * Mathf.Sin(0.3f + t * 2.6f)); }
            b.Grid(fin, pale, inside: (i, j) => fin[i, j] - Vector3.Right, doubleSided: true, backColorAt: (_, _) => pale);
        });
        static Color Foliage(float s) => World.Foliage.Tint(Shade(Colors.White, s));
        public static readonly Color[] SeahorseTints = { C("#f2c14e"), C("#f08a5a"), C("#e87fa8"), C("#8fd0c0") };

        // ---------------------------------------------------------------- the shoals' fish

        /// <summary>The kinds of fish that swim in shoals: their looks (nobody catches these: they are in no book).</summary>
        public static readonly (FishSpecies Look, float Size)[] Shoals =
        {
            (new FishSpecies { Id = "shoal_gold", Deep = 0.42f, Wide = 0.13f, Fork = 0.7f, Sail = 0.45f, Back = "#f2a93a", Side = "#f8c95a", Belly = "#fde9a8", Fins = "#f08a3a", Mark = "#fff4d0", Marks = FishMarks.Bars }, 0.34f),
            (new FishSpecies { Id = "shoal_blue", Deep = 0.36f, Wide = 0.12f, Fork = 0.8f, Sail = 0.4f, Back = "#2f6fd0", Side = "#4fa0ee", Belly = "#bfe6ff", Fins = "#f5d04a", Mark = "#1f3f7a", Marks = FishMarks.Line }, 0.36f),
            (new FishSpecies { Id = "shoal_silver", Deep = 0.24f, Wide = 0.11f, Fork = 1f, Sail = 0.25f, Back = "#5f86a0", Side = "#c8dbe4", Belly = "#f6fafc", Fins = "#9fb8c6", Mark = "#7f9fb4", Marks = FishMarks.Line }, 0.42f),
            (new FishSpecies { Id = "shoal_rose", Deep = 0.46f, Wide = 0.14f, Fork = 0.5f, Sail = 0.6f, Back = "#d8507a", Side = "#f28aa6", Belly = "#ffdce2", Fins = "#c04a90", Mark = "#fff0f0", Marks = FishMarks.Spots }, 0.3f),
            (new FishSpecies { Id = "shoal_green", Deep = 0.32f, Wide = 0.12f, Fork = 0.6f, Sail = 0.35f, Back = "#2f9a86", Side = "#6fd0b0", Belly = "#e8f8d8", Fins = "#f08ab0", Mark = "#2f7f9a", Marks = FishMarks.Bars }, 0.32f),
        };
    }
}
