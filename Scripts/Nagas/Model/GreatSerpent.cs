// The great serpent of Tidecoil: the stone naga that holds the island. Where her body lies, in the castle's own frame
// (NagaHold: x across, z into the rock, heights over the sea): from the tip of her tail, standing up out of the sea, in and
// out of the reef (a hump, the arch over the avenue), up over the low ward and the walls to her coils about the foot of the
// great tower, into the cliff and up out of it again behind the tower, to where seven necks spread before her hood. The body
// is a row of sections (Section: a point, a radius, where her back is), a plate to each; the meshes (NagaMeshes), the
// collision, the plan's Keeps and the tests all go by them. Every run begins and ends deep in the rock or the reef
// (RootDepth, under the moat's floor), so it stands on any seed's ground. Engine-free, the same on every seed.
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Hearthwick.Nagas.Model
{
    /// <summary>A section of a serpent's body: its middle, its radius, the way its back faces.</summary>
    public readonly record struct Section(Vector3 At, float R, Vector3 Up);

    public static class GreatSerpent
    {
        /// <summary>The middle of the great tower, and of her coils about it, on the high ward.</summary>
        public const float TowerZ = 46.5f;
        /// <summary>Where the seven necks spread from.</summary>
        public const float HoodY = 33f, HoodZ = 61f;
        /// <summary>How deep under the sea a run of her body goes at its ends.</summary>
        public const float RootDepth = 62f;
        /// <summary>The angle between two necks.</summary>
        public const float Spread = 21f * MathF.PI / 180f;

        static Section C(float x, float y, float z, float r, float ux, float uy, float uz) => new(new Vector3(x, y, z), r, new Vector3(ux, uy, uz));

        /// <summary>Her seven necks, from her right to her left: which (0 the middle one), how long, how large the head on it.</summary>
        public static readonly (int K, float Long, float Head)[] Necks = { (-3, 24f, 2f), (-2, 28.5f, 2.25f), (-1, 32f, 2.5f), (0, 33.5f, 3.7f), (1, 32f, 2.5f), (2, 28.5f, 2.25f), (3, 24f, 2f) };

        /// <summary>Her body in runs, from the tail: the tip of it, a hump, the arch over the avenue, and all the rest up to
        /// where the necks spread.</summary>
        public static readonly Section[][] Runs = MakeRuns();
        public const int Tail = 0, Hump = 1, Arch = 2, Coils = 3;

        /// <summary>The tip of her tail.</summary>
        public static Vector3 Tip => Runs[Tail][0].At;

        static Section[][] MakeRuns()
        {
            const float d = -RootDepth;
            var tail = new List<Section> { C(-50.5f, 15.5f, -21f, 0.12f, -1f, 0.4f, 0f), C(-50f, 11f, -24.5f, 0.7f, -1f, 0.3f, 0f), C(-46f, 4f, -27f, 1.25f, -1f, 0.2f, 0f), C(-43f, -10f, -28f, 1.6f, -1f, 0f, 0f), C(-41f, -30f, -30f, 1.9f, -1f, 0f, 0f), C(-40f, d, -32f, 2f, -1f, 0f, 0f) };
            var hump = new List<Section> { C(-46f, d, -40f, 2f, -1f, 0f, 0f), C(-46f, -25f, -42f, 2.05f, -1f, 0f, 0.4f), C(-43.5f, -3f, -46f, 2.1f, -0.6f, 0.8f, 0.4f), C(-40f, 3.2f, -52f, 2.15f, 0f, 1f, 0f), C(-36.5f, -4f, -57f, 2.2f, 0.5f, 0.8f, -0.4f), C(-34.5f, -25f, -60f, 2.3f, 1f, 0f, -0.4f), C(-34f, d, -61f, 2.35f, 1f, 0f, -0.4f) };
            var arch = new List<Section> { C(-26.5f, d, -57f, 2.45f, -1f, 0f, 0f) };
            for (int i = 0; i <= 12; i++)
            {
                float a = MathF.PI * (1f - i / 12f), c = MathF.Cos(a), s = MathF.Max(0f, MathF.Sin(a));
                arch.Add(C(26f * MathF.CopySign(MathF.Pow(MathF.Abs(c), 0.8f), c), -46f + 55.5f * MathF.Pow(s, 0.8f), -50f + 7f * c, 2.45f + 0.25f * i / 12f, c * 1.2f, s, 0f));
            }
            arch.Add(C(26.5f, d, -43f, 2.7f, 1f, 0f, 0f));
            var top = new List<Section>
            {
                C(36f, -56f, -25f, 2.8f, 0.3f, 0f, -1f), C(34.5f, -38f, -22.5f, 2.85f, 0.3f, 0f, -1f), C(31.5f, -20f, -13f, 2.95f, 0.2f, 0.5f, -0.9f), C(27f, -5f, 1f, 3.05f, 0f, 0.8f, -0.6f),
                C(21.5f, 4.2f, 14f, 3.15f, 0f, 1f, -0.1f), C(16.8f, 2.6f, 27f, 3.2f, 0.1f, 1f, 0.1f), C(14.4f, -1.6f, 38f, 3.25f, 0.5f, 1f, 0f),
            };
            // (two turns and a quarter about the tower, drawing in as they rise)
            const int turn = 24, coils = (int)(2.25f * turn);
            for (int i = 0; i <= coils; i++)
            {
                float a = MathF.PI / 2f + MathF.Tau * i / turn, f = i / (float)coils, r = 14.2f - 3.4f * f;
                top.Add(C(MathF.Sin(a) * r, -2.7f + 13.2f * f, TowerZ - MathF.Cos(a) * r, 3.3f, MathF.Sin(a) * 0.8f, 0.8f, -MathF.Cos(a) * 0.8f));
            }
            top.AddRange(new[] { C(-1.5f, 15f, 60.5f, 3.5f, 0f, 0.3f, 1f), C(0f, 23f, 63f, 3.8f, 0f, 0f, 1f), C(0f, 31f, 63f, 4.1f, 0f, 0f, 1f), C(0f, 38f, 61.5f, 3.6f, 0f, 0.2f, 1f) });
            var res = new Section[4][];
            int k = 0;
            foreach (var run in new[] { tail, hump, arch, top }) res[k++] = Spline(run, r => r > 0.5f ? 0.8f * r : 0.6f).ToArray();
            return res;
        }

        /// <summary>A Catmull-Rom curve through control sections, a section every step(radius) metres or so.</summary>
        public static List<Section> Spline(IReadOnlyList<Section> P, Func<float, float> step)
        {
            var res = new List<Section>();
            for (int i = 0; i + 1 < P.Count; i++)
            {
                Section a = P[Math.Max(0, i - 1)], b = P[i], c = P[i + 1], d = P[Math.Min(P.Count - 1, i + 2)];
                int n = Math.Max(1, (int)MathF.Round((c.At - b.At).Length() / step((b.R + c.R) / 2f)));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n;
                    res.Add(new Section(Vector3.Multiply(0.5f, b.At * 2f + (c.At - a.At) * t + (a.At * 2f - b.At * 5f + c.At * 4f - d.At) * (t * t) + (b.At * 3f - a.At - c.At * 3f + d.At) * (t * t * t)),
                        b.R + (c.R - b.R) * t, Vector3.Lerp(b.Up, c.Up, t)));
                }
            }
            res.Add(P[^1]);
            return res;
        }

        /// <summary>A point of the hood: a the angle from upright, l metres from where the necks spread, its rim bent forward and
        /// its top leaning over the tower; lean: that much further back.</summary>
        public static Vector3 Hood(float a, float l, float lean = 0f)
        {
            float t = l / 37f;
            return new Vector3(MathF.Sin(a) * l, HoodY + MathF.Cos(a) * l * (1f - 0.08f * t * t), HoodZ - 5f * a * a * t - 13f * MathF.Pow(t, 2.4f) + lean);
        }

        /// <summary>How far out the hood reaches at an angle: scalloped, furthest where a neck runs up it.</summary>
        public static float Reach(float a)
        {
            float k = a / Spread, near = MathF.Abs(k - MathF.Round(k));
            return MathF.Max(9f, 35.5f - 1.05f * k * k) * (0.98f - 0.13f * MathF.Sin(MathF.PI * near)) * (MathF.Abs(k) > 3.3f ? 0.72f : 1f);
        }

        /// <summary>A neck, from where it leaves the others to the nape.</summary>
        public static List<Section> Neck((int K, float Long, float Head) n)
        {
            float a = n.K * Spread, r0 = n.K == 0 ? 3f : 2.6f;
            var ctrl = new List<Section>();
            foreach (float t in new[] { 0f, 0.2f, 0.45f, 0.7f, 0.88f, 1f })
                ctrl.Add(new Section(Hood(a * (0.35f + 0.65f * MathF.Min(1f, t * 1.6f)), n.Long * t, -0.6f - 1.4f * t), r0 + (0.6f * n.Head - r0) * MathF.Pow(t, 0.7f), new Vector3(0f, 0.25f, 1f)));
            return Spline(ctrl, r => 0.95f * r);
        }

        /// <summary>How high the middle head's crown stands over the sea.</summary>
        public static float Crown => Hood(0f, Necks[3].Long).Y + 1.6f * Necks[3].Head;
    }
}
