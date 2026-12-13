// The sea's creatures, sketched in tools/blender_sketch/seacreatures.py: a turtle, a manta ray, a whale, a jellyfish, an
// octopus and a sea horse; and the looks of the shoals' fish, whose meshes are Fishing/FishMeshes.cs's. Metres, y up,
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

        static Mesh Make(Action<MeshBuilder> build, Material mat = null)
        {
            var b = new MeshBuilder(mat ?? SeaMat.Still);
            build(b);
            return b.ToMesh();
        }

        static void Eye(MeshBuilder b, Vector3 p, float r, int side)
        {
            b.Sphere(p, r, Ink, 6, 8);
            b.Sphere(p + new Vector3(side * r * 0.55f, r * 0.45f, -r * 0.45f), r * 0.36f, White, 5, 6);
        }

        // ---------------------------------------------------------------- turtle (its shell about a metre)

        static readonly Color Skin = C("#7fae6a"), ShellC = C("#8a6a3e"), Plate = C("#b98a4a"), Plastron = C("#efe0b0");
        /// <summary>The joints of a turtle's flippers: the front ones, the back ones (of the right side; x mirrored).</summary>
        public static readonly Vector3 FrontJoint = new(0.36f, 0.02f, -0.36f), BackJoint = new(0.3f, 0f, 0.42f);
        static Mesh turtle; static readonly Mesh[] flippers = new Mesh[4];

        public static Mesh Turtle => turtle ??= Make(b =>
        {
            b.Lump(new(0, 0.05f, 0), new Vector3(0.44f, 0.2f, 0.56f), ShellC, 201, 2, 0.03f, 0.3f, 0.1f, null, 0f,
                d => d.Y > 0.12f ? (Mathf.Sin(d.X * 5.2f + 0.4f) * Mathf.Cos(d.Z * 5.6f) > -0.12f ? Plate : null) : d.Y < -0.25f ? Plastron : ShellC);
            using (b.PushXf(new Transform3D(Basis.FromScale(new Vector3(0.86f, 1f, 1.08f)), Vector3.Zero)))
                b.Turned(Vector3.Zero, new Vector2[] { new(0.4f, -0.05f), new(0.53f, 0f), new(0.56f, 0.02f), new(0.4f, 0.12f) }, ShellC.Darkened(0.12f), 14, 0.3f, 202);
            b.Limb(new Vector3[] { new(0, 0.04f, -0.5f), new(0, 0.07f, -0.66f), new(0, 0.1f, -0.78f) }, new[] { 0.12f, 0.1f, 0.1f }, Skin, 8, 0.45f, 203);
            b.Lump(new(0, 0.11f, -0.84f), new Vector3(0.125f, 0.115f, 0.15f), Skin, 204, 2, 0.03f, 0.4f, 0.05f, null, 0f, d => d.Y > 0.5f ? Skin.Lightened(0.14f) : null);
            b.Lump(new(0, 0.08f, -0.95f), new Vector3(0.07f, 0.05f, 0.06f), Skin.Lightened(0.2f), 205, 1, 0.05f);
            foreach (int s in new[] { -1, 1 }) Eye(b, new(s * 0.095f, 0.15f, -0.9f), 0.034f, s);
            b.Limb(new Vector3(0, 0f, 0.5f), new Vector3(0, 0f, 0.72f), 0.06f, 0f, Skin, 5, 0.45f, 206);
        });

        /// <summary>A flipper, from its joint out to its side (s -1 the left, +1 the right).</summary>
        public static Mesh Flipper(int s, bool front)
        {
            int at = (front ? 0 : 2) + (s > 0 ? 1 : 0);
            return flippers[at] ??= Make(b =>
            {
                float L = front ? 0.62f : 0.3f, W = front ? 0.13f : 0.11f;
                var pts = front ? new Vector2[] { new(0f, 0f), new(0.25f, 0.02f), new(0.6f, 0.14f), new(1f, 0.42f) } : new Vector2[] { new(0f, 0f), new(0.4f, 0.1f), new(0.8f, 0.3f), new(1f, 0.5f) };
                var w = new[] { 0.7f, 1f, 0.85f, 0.1f };
                Vector3 Mid(int i) => new(s * pts[i].X * L, 0f, pts[i].Y * L);
                Vector3 P(int i, int j) => Mid(i) + (j % 4) switch { 0 => new Vector3(0, 0, -W * w[i]), 1 => Up * 0.035f * w[i], 2 => new Vector3(0, 0, W * w[i]), _ => Up * -0.03f * w[i] };
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        var c = Shade(j < 2 ? Skin : Skin.Lightened(0.22f), (H(210 + i, j) - 0.5f) * 0.12f);
                        var to = (P(i, j) + P(i + 1, j + 1)) / 2f - (Mid(i) + Mid(i + 1)) / 2f;
                        Stonework.Quad(b, P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), c, to);
                    }
            });
        }

        // ---------------------------------------------------------------- ray (a manta, 2.4 m across)

        static Mesh ray;
        public static Mesh Ray => ray ??= Make(b =>
        {
            Color back = C("#4a6a9a"), belly = C("#eef2f4");
            const int n = 6;
            foreach (int s in new[] { -1, 1 })
            {
                (Vector3 P, float T) At(int i, int j)
                {
                    float t = i / (float)n, lead = -0.62f + 0.52f * Mathf.Pow(t, 1.5f), trail = 0.52f - 0.42f * Mathf.Pow(t, 0.8f) + 0.25f * Mathf.Pow(t, 4f);
                    return (new(s * t * 1.2f, 0f, lead + (trail - lead) * j / 4f), 0.13f * Mathf.Pow(1f - t, 0.8f) * Mathf.Sin(Mathf.Pi * Mathf.Clamp(j / 4f * 0.9f + 0.08f, 0f, 1f)) + 0.006f);
                }
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < 4; j++)
                        foreach (int up in new[] { 1, -1 })
                        {
                            Vector3 Q(int a, int c) { var (p, t) = At(a, c); return p + Up * up * t; }
                            var col = up > 0 ? (i is 1 or 2 && j == 1 ? back.Lightened(0.3f) : back) : belly;
                            Stonework.Quad(b, Q(i, j), Q(i + 1, j), Q(i + 1, j + 1), Q(i, j + 1), Shade(col, (H(220 + i, j) - 0.5f) * 0.1f), Up * up);
                        }
                b.Limb(new Vector3[] { new(s * 0.16f, 0, -0.56f), new(s * 0.2f, 0f, -0.74f), new(s * 0.15f, -0.03f, -0.86f) }, new[] { 0.06f, 0.05f, 0f }, back, 5, 0.4f, 230);
                Eye(b, new(s * 0.24f, 0.06f, -0.5f), 0.032f, s);
            }
            b.Limb(new Vector3[] { new(0, 0.02f, 0.46f), new(0, 0.03f, 0.9f), new(0, 0f, 1.5f), new(0, 0.04f, 2f) }, new[] { 0.06f, 0.028f, 0.014f, 0f }, back, 5, 0.4f, 231);
            b.Blade(new(0, 0.05f, 0.42f), new(0, 0.2f, 0.62f), 0.07f, back);
        }, SeaMat.Ray);

        // ---------------------------------------------------------------- whale (about 11 m)

        static readonly Color WBack = C("#4f7396"), WBelly = C("#e9eef0"), WGroove = C("#c3ced6");
        /// <summary>The body, nose to tail: z, half width, half height, the middle's height.</summary>
        static readonly float[][] WKeys =
        {
            new[] { -5.2f, 0.55f, 0.5f, -0.12f }, new[] { -4.7f, 1.15f, 0.95f, -0.08f }, new[] { -3.6f, 1.5f, 1.3f, 0f }, new[] { -2f, 1.62f, 1.48f, 0.02f }, new[] { -0.4f, 1.5f, 1.42f, 0.04f },
            new[] { 1.2f, 1.15f, 1.15f, 0.1f }, new[] { 2.6f, 0.72f, 0.78f, 0.18f }, new[] { 3.7f, 0.4f, 0.46f, 0.24f }, new[] { 4.4f, 0.24f, 0.22f, 0.26f },
        };
        public static readonly Vector3 WhaleJoint = new(1.3f, -0.65f, -2f);
        static Mesh whale; static readonly Mesh[] whaleFins = new Mesh[2];

        public static Mesh Whale => whale ??= Make(b =>
        {
            const int n = 14;
            Vector3 P(int i, int j)
            {
                var k = WKeys[i]; float a = Mathf.Tau * (j % n) / n, c = Mathf.Cos(a);
                return new(Mathf.Sin(a) * k[1], k[3] - c * k[2] * (c > 0f ? 0.86f : 1f), k[0]);
            }
            Color Col(int i, int j)
            {
                int low = Math.Min(j, n - 1 - j);       // 0 the belly .. 6 the back
                return low <= 1 ? (j % 2 == 1 && i < 4 ? WGroove : WBelly) : low == 2 && i < 5 ? WBelly.Lerp(WBack, 0.35f) : WBack;
            }
            for (int i = 0; i + 1 < WKeys.Length; i++)
                for (int j = 0; j < n; j++)
                {
                    var c = Shade(Col(i, j), (H(240 + i, j) - 0.5f) * 0.07f + 0.05f * (Math.Min(j, n - 1 - j) / 6f - 0.5f));
                    var mid = new Vector3(0, WKeys[i][3], (WKeys[i][0] + WKeys[i + 1][0]) / 2f);
                    Stonework.Quad(b, P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), c, (P(i, j) + P(i + 1, j + 1)) / 2f - mid);
                }
            for (int j = 0; j < n; j++) Stonework.Tri(b, new(0, -0.1f, -5.5f), P(0, j), P(0, j + 1), Col(0, j), Vector3.Forward);
            foreach (int s in new[] { -1, 1 })
            {
                b.Limb(new Vector3[] { new(s * 0.3f, -0.12f, -5.34f), new(s * 1.05f, -0.2f, -4.72f), new(s * 1.42f, -0.3f, -3.7f), new(s * 1.5f, -0.12f, -3.25f) }, new[] { 0.035f, 0.035f, 0.035f, 0.035f }, WBack.Darkened(0.3f), 4, 0.3f, 250);
                b.Lump(new(s * 1.49f, 0.06f, -3.15f), new Vector3(0.07f, 0.15f, 0.17f), WBack.Lightened(0.18f), 251, 1, 0.04f);
                Eye(b, new(s * 1.56f, 0.06f, -3.2f), 0.085f, s);
                for (int k = 0; k < 6; k++)
                {
                    // barnacles, on the skin
                    float t = H(252, k + (s > 0 ? 9 : 0)) * 3f + 0.4f; int i = (int)t; var p = P(i, 7 - s * (2 + k % 2)).Lerp(P(i + 1, 7 - s * (2 + k % 2)), t - i);
                    b.Lump(p, 0.05f + 0.06f * H(254, k), C("#d9d2c0"), 255 + k, 0, 0.2f);
                }
            }
            // the little fin on its back
            foreach (int s in new[] { -1, 1 }) Stonework.Tri(b, new(s * 0.16f, 1.2f, 0.6f), new(0, 1.78f, 1.75f), new(0, 1f, 1.9f), WBack, new(s, 0.2f, 0));
            Stonework.Tri(b, new(-0.16f, 1.2f, 0.6f), new(0.16f, 1.2f, 0.6f), new(0, 1.78f, 1.75f), WBack.Lightened(0.1f), new(0, 1f, -1f));
            // the fluke
            using (b.PushXf(new Vector3(0, 0.26f, 4.3f)))
            {
                b.Lump(new(0, 0, 0.05f), new Vector3(0.3f, 0.25f, 0.5f), WBack, 262, 1, 0.04f);
                var o = new Vector2[] { new(0f, 0.12f), new(0.9f, 0.35f), new(1.75f, 1.05f), new(1.15f, 0.95f), new(0.4f, 0.85f), new(0f, 0.6f) };
                foreach (int s in new[] { -1, 1 })
                    for (int k = 0; k < 6; k++)
                        foreach (int up in new[] { 1, -1 })
                        {
                            Vector2 p = o[k], q = o[(k + 1) % 6];
                            Stonework.Tri(b, new(s * 0.7f, up * 0.1f, 0.6f), new(s * p.X, 0, p.Y), new(s * q.X, 0, q.Y), Shade(up > 0 ? WBack : WBelly, (H(263, k) - 0.5f) * 0.1f), Up * up);
                        }
            }
        }, SeaMat.Whale);

        public static Mesh WhaleFin(int s) => whaleFins[s > 0 ? 1 : 0] ??= Make(b =>
            b.Limb(new Vector3[] { Vector3.Zero, new(s * 0.7f, -0.12f, 0.25f), new(s * 1.5f, -0.2f, 0.8f), new(s * 2f, -0.2f, 1.3f) }, new[] { 0.3f, 0.36f, 0.24f, 0f }, WBack, 6, 0.4f, 261));

        // ---------------------------------------------------------------- jellyfish (its bell half a metre; coloured per instance)

        static Mesh jelly;
        public static Mesh Jelly => jelly ??= Make(b =>
        {
            Color c = Colors.White, pale = Colors.White, deep = new(0.85f, 0.85f, 0.85f);
            b.Turned(Vector3.Zero, new Vector2[] { new(0f, 0.26f), new(0.13f, 0.24f), new(0.22f, 0.16f), new(0.26f, 0.04f), new(0.24f, -0.02f) }, c, 12, 0.5f, 270, i => i < 2 ? pale : i == 3 ? deep : c, j => 1f + 0.05f * (j % 2), 0f, new Vector3(0, -0.2f, 0));
            for (int k = 0; k < 4; k++)
            {
                float a = Mathf.Tau * k / 4f;
                b.Limb(new[] { D(a) * 0.05f + Up * 0.1f, D(a) * 0.07f - Up * 0.15f, D(a + 0.6f) * 0.06f - Up * 0.36f, D(a + 1.2f) * 0.08f - Up * 0.6f }, new[] { 0.035f, 0.045f, 0.03f, 0f }, pale, 4, 0.4f, 271 + k);
            }
            for (int k = 0; k < 10; k++)
            {
                float a = Mathf.Tau * k / 10f, l = 0.7f + 0.4f * H(272, k);
                b.Limb(new[] { D(a) * 0.235f, D(a) * 0.25f - Up * l * 0.4f, D(a + 0.2f) * 0.22f - Up * l }, new[] { 0.009f, 0.007f, 0f }, deep, 3, 0.4f, 275 + k);
            }
        });
        public static readonly Color[] JellyTints = { C("#f2a8e0"), C("#8fd8ff"), C("#c0a0ff"), C("#ffc08a"), C("#9ff0d0") };

        // ---------------------------------------------------------------- octopus (sitting, about 0.8 m high)

        static readonly Color OSkin = C("#e07a5a"), OPale = C("#f7c9b0");
        static Mesh octoHead; static readonly Mesh[] octoArms = new Mesh[4];

        public static Mesh OctopusHead => octoHead ??= Make(b =>
        {
            b.Lump(new(0, 0.52f, 0.1f), new Vector3(0.27f, 0.36f, 0.31f), OSkin, 280, 2, 0.04f, 0.35f, 0.1f, null, 0f,
                d => H(281, (int)((d.X + 2f) * 5f) * 31 + (int)((d.Y + 2f) * 5f) * 7 + (int)((d.Z + 2f) * 5f)) > 0.8f ? OSkin.Lightened(0.18f) : null);
            b.Lump(new(0, 0.22f, -0.03f), new Vector3(0.21f, 0.17f, 0.21f), OSkin, 282, 1, 0.04f);
            foreach (int s in new[] { -1, 1 })
            {
                b.Lump(new(s * 0.15f, 0.36f, -0.17f), new Vector3(0.085f, 0.09f, 0.08f), OSkin.Lightened(0.08f), 283, 1, 0.03f);
                b.Sphere(new(s * 0.165f, 0.37f, -0.215f), 0.052f, White, 7, 10);
                b.Sphere(new(s * 0.17f, 0.37f, -0.25f), 0.03f, Ink, 6, 8);
            }
        });

        /// <summary>An arm along +X from the octopus' middle, lying on the ground, its tip curled up (four kinds).</summary>
        public static Mesh OctopusArm(int kind) => octoArms[kind & 3] ??= Make(b =>
        {
            int seed = 300 + (kind & 3) * 7;
            float k = 0.75f + 0.5f * H(seed, 1), w = (H(seed, 2) - 0.5f) * 0.5f;
            var r = new[] { 0.11f, 0.095f, 0.075f, 0.055f, 0.035f, 0f };
            var p = new Vector3[] { new(0.1f, 0.16f, 0), new(0.28f, 0.12f, 0), new(0.5f * k, 0.05f, w * 0.4f), new(0.75f * k, 0.05f, w * 0.9f), new(0.9f * k, 0.11f, w * 1.5f), new(0.84f * k, 0.2f, w * 1.9f) };
            b.Limb(p, r, OSkin, 6, 0.4f, seed);
            for (int i = 1; i < 5; i++)
                foreach (int s in new[] { -1, 1 }) b.Lump(p[i] + new Vector3(0, -r[i] * 0.35f, s * r[i] * 0.8f), r[i] * 0.34f, OPale, seed + i, 0, 0f);
        });

        // ---------------------------------------------------------------- sea horse (0.4 m; coloured per instance)

        static Mesh seahorse;
        public static Mesh Seahorse => seahorse ??= Make(b =>
        {
            Color c = Foliage(0f), pale = Foliage(0f);
            b.Limb(new Vector3[] { new(0, 0.05f, 0.02f), new(0, 0.11f, 0.05f), new(0, 0.17f, 0.03f), new(0, 0.24f, -0.01f), new(0, 0.3f, 0.02f), new(0, 0.335f, 0f) }, new[] { 0.025f, 0.042f, 0.052f, 0.04f, 0.026f, 0.028f }, c, 7, 0.4f, 290);
            var tail = new Vector3[8]; var tr = new float[8];
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                tail[i] = new(0, 0.05f - 0.05f * t + Mathf.Sin(-t * 4.6f) * 0.045f * (1f - 0.35f * t), 0.02f - (1f - Mathf.Cos(t * 4.6f)) * 0.04f);
                tr[i] = i == 7 ? 0f : 0.025f - 0.0032f * i;
            }
            b.Limb(tail, tr, c, 5, 0.4f, 291);
            b.Lump(new(0, 0.35f, -0.02f), new Vector3(0.033f, 0.036f, 0.045f), c, 292, 1, 0.04f);
            b.Limb(new Vector3(0, 0.345f, -0.05f), new Vector3(0, 0.33f, -0.115f), 0.016f, 0.014f, pale, 6, 0.4f, 293);
            foreach (int s in new[] { -1, 1 }) Eye(b, new(s * 0.03f, 0.36f, -0.035f), 0.011f, s);
            for (int k = 0; k < 4; k++) b.Limb(new Vector3(0, 0.375f - 0.018f * k, 0.014f * k), new Vector3(0, 0.4f - 0.02f * k, 0.018f + 0.016f * k), 0.01f, 0f, pale, 4, 0.4f, 294 + k);
            b.Blade(new(0, 0.2f, 0.05f), new(0, 0.23f, 0.13f), 0.035f, pale);
            for (int k = 0; k < 4; k++) b.Limb(new Vector3(0, 0.11f + 0.035f * k, -0.005f - 0.004f * k), new Vector3(0, 0.112f + 0.035f * k, -0.02f - 0.006f * k), 0.012f, 0.006f, pale, 4, 0.4f, 297 + k);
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
