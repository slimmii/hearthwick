// The nereids of marble and what they stand on (sketched in tools/blender_sketch/nereids.py and nereidstatue.py; how they are
// carved: NereidSculpt.cs, NereidCarving.cs). Ten sit along the avenue with a pearl in a shell in their hands, two great ones
// blow their conches on bastions either side of the steps, two colossi stand on piers in the sea and bear the sea gate's arch on
// their heads, and two queens, sixty metres of them, sit either side of the keep, a hand on the great trident's shaft, and pour
// the sea out of their shells. Statues, never living folk: marble under moss, their eyes closed, gold for what they hold; the
// pearls glow after dark.
using System;
using System.Collections.Generic;
using Godot;
using Hearthwick.Art;
using Hearthwick.Nereids.Model;
using static Hearthwick.Dwarves.HoldMeshes;

namespace Hearthwick.Nereids
{
    /// <summary>A carved nereid of the palace and where she stands, one or more times (from rig units to the palace's frame; mirrored on
    /// one side). Sight: from how far she is seen at all (0: from anywhere).</summary>
    public sealed record PalaceFigure(string Name, NereidPose Pose, int Seed, bool Queen, float Size, float Sight, Transform3D[] At);

    public static partial class PalaceMeshes
    {
        /// <summary>The way a nereid on the side s of the avenue looks: across it and a little out to whoever comes (degrees).</summary>
        const float StatueYaw = 68f;

        /// <summary>Where a figure of `size` stands with her rock's foot at `foot`, mirrored for m = -1.</summary>
        static Transform3D Standing(Vector3 foot, float size, int m, float yaw = 0f) =>
            new Transform3D(new Basis(Vector3.Up, Mathf.DegToRad(yaw)), foot) * new Transform3D(Basis.Identity.Scaled(V(m * size, size, size)), V(0f, -NereidSculpt.Foot * size, 0f));

        /// <summary>Every carved nereid of the palace.</summary>
        public static List<PalaceFigure> Figures(PalacePlan plan)
        {
            var res = new List<PalaceFigure>();
            var avenue = new[] { new List<Transform3D>(), new List<Transform3D>() };
            for (int i = 0; i < plan.Statues.Count; i++)
            {
                var (x, y, z) = plan.Statues[i];
                int s = Mathf.Sign(x);
                // (two of them, by turns, so that no two alike face each other)
                avenue[(i / 2 + (s > 0 ? 1 : 0)) % 2].Add(Standing(V(x, y + PalacePlan.StatueLift, z), PalacePlan.StatueSize, s, s * StatueYaw));
            }
            for (int k = 0; k < 2; k++) res.Add(new("Avenue" + (k + 1), NereidPose.Lamp, 3 + k, false, PalacePlan.StatueSize, 260f, avenue[k].ToArray()));
            Transform3D[] Both(Func<int, Transform3D> at) => new[] { at(-1), at(1) };
            res.Add(new("Guards", NereidPose.Conch, 4, false, PalacePlan.GuardSize, 420f, Both(s => Standing(V(s * PalacePlan.GuardX, PalacePlan.GuardY, PalacePlan.GuardZ), PalacePlan.GuardSize, s))));
            res.Add(new("Bearers", NereidPose.Gate, 6, false, PalacePlan.ColSize, 0f, Both(s => Standing(V(s * PalacePlan.ColX, PalacePlan.ColHips + NereidSculpt.Foot * PalacePlan.ColSize, PalacePlan.ColZ), PalacePlan.ColSize, s))));
            res.Add(new("Queens", NereidPose.Bearer, 5, true, PalacePlan.QueenSize, 0f, Both(s => Standing(V(s * PalacePlan.QueenX, PalacePlan.QueenFoot, PalacePlan.QueenZ), PalacePlan.QueenSize, s))));
            return res;
        }

        /// <summary>The middle of the dish in the hands of a nereid who holds a pearl, and of the pearl over it (rig units).</summary>
        static Vector3 DishOf(NereidSculpt fig) => (fig.Hands[0].Wrist + fig.Hands[1].Wrist) * 0.5f + V(0f, 0.03f, -0.062f);
        public static readonly Vector3 PearlInHands = V(0f, 0.165f + 0.03f + 0.088f, -0.196f - 0.062f);

        /// <summary>What she holds and wears, of gold and nacre (rig units): the circlet with its pearl, the pearl in its dish, the conch
        /// and the trident, a queen's great shell.</summary>
        public static void Held(MeshBuilder b, NereidSculpt fig, int seed)
        {
            if (!fig.Queen)
            {
                var ring = new List<Vector3>();
                for (int k = 0; k <= 20; k++) { float a = -1.9f + 3.8f * k / 20f; ring.Add(fig.ToBody(V(Mathf.Sin(a) * 0.183f, 0.078f + 0.022f * Mathf.Cos(a), 0.002f - Mathf.Cos(a) * 0.166f))); }
                b.Tube(ring, 0.0085f, Gold, 6);
                b.Sphere(fig.ToBody(V(0f, 0.1f, -0.168f)), 0.02f, Bead, 6, 10);
            }
            switch (fig.Pose)
            {
                case NereidPose.Lamp or NereidPose.Gate:
                    var c = DishOf(fig);
                    using (b.Of(Finish.Gloss)) b.Turned(c, new Vector2[] { new(0.03f, 0f), new(0.085f, 0.022f), new(0.104f, 0.05f), new(0f, 0.034f) }, Nacre, 18, 0.6f, seed + 35, Rows(NacreP, Nacre, Gold));
                    PearlAt(b, c + V(0f, 0.088f, 0f), 0.06f, 10, 14);
                    break;
                case NereidPose.Bearer: Shell(b); break;
                default:
                    ConchAt(b, fig);
                    const float tx = -0.4f, tz = -0.135f;
                    b.Cylinder(V(tx, -0.6f, tz), V(tx, 1.25f, tz), 0.016f, 0.016f, Gold, 8);
                    b.Cylinder(V(tx - 0.1f, 1.22f, tz), V(tx + 0.1f, 1.22f, tz), 0.018f, 0.018f, Gold, 8);
                    for (int k = -1; k <= 1; k++)
                    {
                        float up = k == 0 ? 0.06f : 0f;
                        b.Limb(new[] { V(tx + 0.1f * k, 1.22f, tz), V(tx + 0.105f * k, 1.36f + up, tz), V(tx + 0.09f * k, 1.42f + up, tz) }, new[] { 0.016f, 0.012f, 0.002f }, Gold, 6, 0.6f, seed + 34 + k);
                    }
                    break;
            }
        }

        /// <summary>The conch at her lips: whorls winding round it, a flared gilt mouth.</summary>
        static void ConchAt(MeshBuilder b, NereidSculpt fig)
        {
            const int n = 30, m = 14;
            Vector3 d = NereidSculpt.ConchWay, a0 = fig.Lips + d * 0.005f, up = d.Cross(Vector3.Up).Normalized(), w = up.Cross(d);
            var g = new Vector3[n + 1, m + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, body = t < 0.8f ? 0.007f + 0.05f * Mathf.Pow(t, 1.5f) : 0.0428f + 0.024f * Mathf.Sin((t - 0.8f) / 0.2f * Mathf.Pi * 0.62f);
                for (int j = 0; j <= m; j++)
                {
                    float a = Mathf.Tau * j / m, wh = Mathf.PosMod(t * 7f + j / (float)m, 1f), r = body * (0.84f + 0.3f * Mathf.Pow(Mathf.Sin(wh * Mathf.Pi), 0.6f)) * (1f + (t > 0.75f ? 0.1f * Mathf.Cos(a * 5f) : 0f));
                    g[i, j] = a0 + d * (0.33f * t) + (up * Mathf.Cos(a) + w * Mathf.Sin(a)) * r;
                }
            }
            using var _ = b.Of(Finish.Gloss);
            b.Grid(g, Marble, colorAt: (i, j) => i >= n - 1 ? Gold : ((int)(i / (float)n * 7f + j / (float)m) % 2 == 1 ? MarbleL : Marble), inside: (i, _) => a0 + d * (0.33f * Math.Min(i, n - 1) / n));
            for (int j = 0; j < m; j++) Tri(b, a0 + d * 0.31f, g[n, j], g[n, j + 1], NacreP, a0 + d * 0.2f);
        }

        /// <summary>The great scallop on a queen's right hand, tipped forward, its hinge toward her: ribbed, cupped, its lip where the water
        /// goes over (NereidSculpt.Pour).</summary>
        static readonly Color Pool = Palette.Hex("#9fdbe4");
        static void Shell(MeshBuilder b)
        {
            const int rows = 7, cols = 56;
            Vector3 c = V(0.33f, 0.292f, -0.17f), way = V(NereidSculpt.Pour.X - c.X, 0f, NereidSculpt.Pour.Z - c.Z).Normalized(), side = V(-way.Z, 0f, way.X);
            Vector3[,] At(float face)
            {
                var g = new Vector3[rows + 1, cols + 1];
                for (int i = 0; i <= rows; i++)
                    for (int j = 0; j <= cols; j++)
                    {
                        float t = i / (float)rows, a = Mathf.DegToRad(-105f + 210f * j / cols), rib = Mathf.Cos(Mathf.Tau * j / 4f), r = 0.26f * t * (0.82f + 0.18f * Mathf.Cos(a)) * (1f + 0.022f * rib);
                        float dip = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a)), 3f), y = 0.09f * t * t * (1f - 0.62f * dip) + 0.007f * t * rib + face;
                        var q = c - way * 0.03f + way * (r * Mathf.Cos(a)) + side * (r * Mathf.Sin(a) * 0.92f);
                        g[i, j] = V(q.X, c.Y + y, q.Z);
                    }
                return g;
            }
            using var _ = b.Of(Finish.Gloss);
            b.Grid(At(0f), Nacre, colorAt: (_, j) => (j + 2) / 4 % 2 == 1 ? Nacre : NacreP, inside: (_, _) => c - Vector3.Up);
            // (full to its lip: the water lies level in it, as far out as the shell is lower)
            var rim = new Vector3[cols + 1];
            for (int j = 0; j <= cols; j++)
            {
                float a = Mathf.DegToRad(-105f + 210f * j / cols), dip = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(a)), 3f), r = 0.268f * Mathf.Min(1f, Mathf.Sqrt(0.46f / (1f - 0.62f * dip))) * (0.82f + 0.18f * Mathf.Cos(a));
                var q = c - way * 0.03f + way * (r * Mathf.Cos(a)) + side * (r * Mathf.Sin(a) * 0.92f);
                rim[j] = V(q.X, c.Y + 0.045f - 0.012f * dip, q.Z);
            }
            for (int j = 0; j < cols; j++) Tri(b, c - way * 0.03f + Vector3.Up * 0.045f, rim[j], rim[j + 1], Pool, c - Vector3.Up);
            b.Grid(At(-0.014f), MarbleL, colorAt: (_, j) => (j + 2) / 4 % 2 == 1 ? MarbleL : Marble, inside: (_, _) => c + Vector3.Up);
        }

        // ---------------------------------------------------------------- what they stand on

        /// <summary>The plinths along the avenue, round and stepped, a gilt band under their edge.</summary>
        public static void Plinths(MeshBuilder b, PalacePlan plan)
        {
            const float r = PalacePlan.StatueR, h = PalacePlan.StatueLift;
            for (int i = 0; i < plan.Statues.Count; i++)
            {
                var (x, y, z) = plan.Statues[i];
                b.Turned(V(x, y, z), new Vector2[] { new(r, -0.6f), new(r, 0.45f), new(r * 0.93f, 0.55f), new(r * 0.9f, h - 0.55f), new(r * 0.95f, h - 0.45f), new(r * 0.95f, h - 0.3f), new(r, h - 0.22f), new(r * 0.99f, h), new(0f, h) },
                    Marble, 24, 0.3f, 200 + i, Rows(MarbleD, MarbleL, Marble, MarbleL, Gold, MarbleL, MarbleL, Marble), inside: V(x, y, z));
            }
        }

        /// <summary>Where the pearl of the statue at `at` shines, over the sea.</summary>
        public static Vector3 PearlOf((float X, float Y, float Z) at)
        {
            int s = Mathf.Sign(at.X);
            return Standing(V(at.X, at.Y + PalacePlan.StatueLift, at.Z), PalacePlan.StatueSize, s, s * StatueYaw) * PearlInHands;
        }

        /// <summary>The bastion of the guardian on the side s.</summary>
        public static void Bastion(MeshBuilder b, PalacePlan plan, int s)
        {
            const float r = PalacePlan.GuardR;
            float foot = plan.GuardFoot[s < 0 ? 0 : 1] - PalacePlan.GuardY;
            using (b.PushXf(V(s * PalacePlan.GuardX, PalacePlan.GuardY, PalacePlan.GuardZ)))
                b.Turned(Vector3.Zero, new Vector2[] { new(r * 1.22f, foot), new(r * 1.06f, -1.4f), new(r * 1.1f, -1.25f), new(r * 1.1f, -1f), new(r * 1.18f, -0.85f), new(r * 1.18f, -0.2f), new(r * 1.12f, 0f), new(0f, 0f) }, Marble, 24, 0.3f, 70,
                    Rows(MarbleK, MarbleD, MarbleL, Gold, MarbleL, MarbleL, Marble), inside: V(0f, foot * 0.5f, 0f));
        }
    }
}
