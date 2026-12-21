// What stands where at Tidecoil, the nagas' fortress under the sea (its site and the island: World/WorldLayout.Naga.cs; its
// meshes: NagaMeshes.cs): the walls of the wards where the ground falls away before them, the towers at their corners, the
// shrines on them, the great tower on the high ward, the two colossal guardians on their bastions, the stone cobras along the
// avenue and its flagstones, all in the castle's own frame (NagaHold: x across, z into the rock, heights over the sea). The
// great serpent that lies through and over it all is GreatSerpent.cs. Engine-free, from the seed and the generated ground.
// Everything else that puts something down asks Keeps (or NagaHold.Near), climbing asks Built.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Nagas.Model
{
    /// <summary>A tower: its middle, its radius, the lowest ground under it (less a little) and the highest, the height its
    /// pearl's petals stand at, how many tiers it has.</summary>
    public readonly record struct NagaTower(float X, float Z, float R, float Foot, float Base, float Top, int Tiers)
    {
        /// <summary>The top of its drum, where the tiers begin.</summary>
        public float Body => Base + MathF.Max(2f, (Top - Base) * 0.34f);
        /// <summary>Its radius at a height among the tiers.</summary>
        public float At(float y) => R * (1f - 0.74f * MathF.Pow(Math.Clamp((y - Body) / (Top - Body), 0f, 1f), 1.7f));
    }

    /// <summary>A stretch of a ward's wall: its face from (X0, Z0) to (X1, Z1), looking out along (Nx, Nz), from its foot up
    /// to the ward's level Y, a railing over that; High, the highest ground before it. Behind its face it is solid back to
    /// where the ward is level (NagaHold.Skirt).</summary>
    public readonly record struct NagaWall(float X0, float Z0, float X1, float Z1, float Nx, float Nz, float Foot, float Y, float High);

    /// <summary>A shrine on a ward: its middle, half its length (across) and depth, the ward's level, how high its walls stand
    /// and its vault over them. Its front looks along -z.</summary>
    public readonly record struct NagaShrine(float X, float Z, float HalfL, float HalfD, float Y, float Wall, float Roof);

    /// <summary>A flagstone of the avenue: its middle, half its width and depth, its height, how it is turned.</summary>
    public readonly record struct NagaSlab(float X, float Z, float HalfW, float HalfD, float Y, float Turn);

    public sealed class NagaPlan
    {
        /// <summary>The towers at the wards' corners: the middle, the radius, the top. (The low wards' outer corners, all of them
        /// under the water; the middle ward's, that come up out of it; the high ward's, high over it.)</summary>
        static readonly (float X, float Z, float R, float Top)[] Corners =
        {
            (-46f, -16f, 4.6f, -10f), (46f, -16f, 4.6f, -8.5f),
            (-42f, 10.5f, 4.4f, 9f), (42f, 10.5f, 4.4f, 7.5f),
            (-33f, 30f, 4.8f, 25f), (33f, 30f, 4.8f, 22f),
        };

        /// <summary>The shrines: one on either low ward, two on the middle one, their backs to the wall of the one over it.</summary>
        public static readonly NagaShrine[] Shrines =
        {
            new(-28.5f, 5.8f, 8.5f, 4.2f, NagaHold.LowWard, 7.2f, 6.5f), new(28.5f, 5.8f, 8.5f, 4.2f, NagaHold.LowWard, 7.2f, 6.5f),
            new(-20.5f, 26f, 7.5f, 4f, NagaHold.MidWard, 6.4f, 6f), new(20.5f, 26f, 7.5f, 4f, NagaHold.MidWard, 6.4f, 6f),
        };

        /// <summary>The great tower in the serpent's coils on the high ward, her pearl on it.</summary>
        public static readonly NagaTower Great = new(0f, GreatSerpent.TowerZ, 7.4f, NagaHold.HighWard - 2f, NagaHold.HighWard, 40f, 7);
        public const float GreatPearl = 2.6f;

        /// <summary>The two guardians, on bastions either side of the steps: where they stand (x on either side), the top of the
        /// bastions, their radius.</summary>
        public const float GuardX = 14.6f, GuardZ = -20.5f, GuardY = -33f, GuardR = 5.2f;
        /// <summary>The lowest ground under each bastion, less a little (the one at -GuardX, the one at GuardX).</summary>
        public readonly float[] GuardFoot = new float[2];

        public const int CobraPairs = 5;
        public const float CobraApart = 10.5f, CobraFirst = 4f;
        /// <summary>How tall a cobra stands over the reef (all of it under the water), how far out from the avenue's middle.</summary>
        public const float CobraH = 12.2f, CobraX = 7.3f;
        /// <summary>The gatehouse, its plinth included: half its width, its front and its back.</summary>
        public const float HouseHalf = 12.8f, HouseFront = -1.2f, HouseBack = 10f;
        /// <summary>How long a stretch of a ward's wall is at most.</summary>
        public const float WallStretch = 6.5f;

        public NagaHold Naga;
        Heightfield hf;
        public readonly List<NagaTower> Towers = new();
        public readonly List<NagaWall> Walls = new();
        public readonly List<(float X, float Y, float Z)> Cobras = new();
        public readonly List<NagaSlab> Slabs = new();

        static NagaPlan cached;
        static (int Seed, Heightfield Hf) cachedFor;

        /// <summary>The plan for this world (null: it has no castle at sea).</summary>
        public static NagaPlan Get(Heightfield hf)
        {
            if (WorldLayout.Naga == null) return null;
            if (cached == null || cached.Naga != WorldLayout.Naga || cachedFor != (WorldLayout.Seed, hf)) { cached = Make(hf); cachedFor = (WorldLayout.Seed, hf); }
            return cached;
        }

        /// <summary>The plan made last, while its castle is the world's.</summary>
        public static NagaPlan Current => cached != null && cached.Naga == WorldLayout.Naga ? cached : null;

        static NagaPlan Make(Heightfield hf)
        {
            var h = WorldLayout.Naga;
            var plan = new NagaPlan { Naga = h, hf = hf };
            float G(float x, float z) { var q = h.ToWorld(x, z); return hf.Height(q.X, q.Z); }
            (float Lo, float Hi) Under(float x, float z, float r)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int k = 0; k < 24; k++)
                    foreach (float q in new[] { 0.5f, 0.8f, 1.05f })
                    {
                        float a = k * MathF.Tau / 24f, g = G(x + MathF.Cos(a) * r * q, z + MathF.Sin(a) * r * q);
                        lo = MathF.Min(lo, g); hi = MathF.Max(hi, g);
                    }
                return (lo, hi);
            }
            foreach (var (x, z, r, top) in Corners)
            {
                // (where the island's rock rises round one, it stands that much higher)
                var (lo, hi) = Under(x, z, r);
                float up = MathF.Max(top, hi + 13f);
                plan.Towers.Add(new NagaTower(x, z, r, lo - 1f, hi, up, up - hi > 24f ? 6 : 5));
            }
            for (int i = 0; i < 2; i++) plan.GuardFoot[i] = MathF.Min(Under(i == 0 ? -GuardX : GuardX, GuardZ, GuardR * 1.2f).Lo - 1f, GuardY - 4f);
            // the wards' walls: along every edge, a stretch at a time, where the ground before it lies lower than the ward (not
            // where it looks onto a ward as high or higher, whose wall stands there)
            foreach (var w in NagaHold.Wards)
            {
                var edges = new (float X0, float Z0, float X1, float Z1, float Nx, float Nz)[]
                {
                    (w.X0, w.Z0, w.X1, w.Z0, 0f, -1f), (w.X1, w.Z1, w.X0, w.Z1, 0f, 1f),
                    (w.X0, w.Z1, w.X0, w.Z0, -1f, 0f), (w.X1, w.Z0, w.X1, w.Z1, 1f, 0f),
                };
                foreach (var e in edges)
                {
                    float len = MathF.Sqrt((e.X1 - e.X0) * (e.X1 - e.X0) + (e.Z1 - e.Z0) * (e.Z1 - e.Z0));
                    int n = Math.Max(1, (int)MathF.Ceiling(len / WallStretch));
                    for (int k = 0; k < n; k++)
                    {
                        float ax = e.X0 + (e.X1 - e.X0) * k / n, az = e.Z0 + (e.Z1 - e.Z0) * k / n;
                        float bx = e.X0 + (e.X1 - e.X0) * (k + 1) / n, bz = e.Z0 + (e.Z1 - e.Z0) * (k + 1) / n;
                        float low = float.MaxValue, high = float.MinValue, face = float.MaxValue;
                        bool seen = false;
                        for (int j = 0; j <= 8; j++)
                        {
                            float t = j / 8f, px = ax + (bx - ax) * t, pz = az + (bz - az) * t, qx = px + e.Nx * 1.2f, qz = pz + e.Nz * 1.2f;
                            foreach (float d in new[] { 0.1f, 0.4f, 0.8f }) face = MathF.Min(face, G(px + e.Nx * d, pz + e.Nz * d));
                            bool higher = false;
                            foreach (var o in NagaHold.Wards) if (o != w && o.Y >= w.Y && o.Inside(qx, qz) > 0f) higher = true;
                            if (higher) continue;
                            float g = G(qx, qz);
                            low = MathF.Min(low, g); high = MathF.Max(high, g);
                            seen = true;
                        }
                        if (!seen || low > w.Y - 2f) continue;
                        plan.Walls.Add(new NagaWall(ax, az, bx, bz, e.Nx, e.Nz, MathF.Min(low, face) - 0.8f, w.Y, high));
                    }
                }
            }
            for (int i = 0; i < CobraPairs; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = NagaHold.StairFoot - CobraFirst - i * CobraApart;
                    plan.Cobras.Add((s * CobraX, G(s * CobraX, z), z));
                }
            // the flagstones: four or three to a row, a little askew, one gone here and there
            int row = 0;
            for (float z = NagaHold.StairFoot - 0.9f; z > NagaHold.AvenueEnd + 1f; z -= 1.55f, row++)
            {
                int n = row % 2 == 0 ? 4 : 3;
                for (int i = 0; i < n; i++)
                {
                    float H(int k) => Hash(row * 8 + i, k);
                    if (H(1) < 0.1f + 0.25f * Math.Clamp((NagaHold.StairFoot - 30f - z) / 30f, 0f, 1f)) continue;
                    float w = 0.62f + 0.1f * H(2), d = 0.58f + 0.1f * H(3), x = (i - (n - 1) * 0.5f) * 1.6f + (H(4) - 0.5f) * 0.2f, zz = z + (H(5) - 0.5f) * 0.18f;
                    float y = MathF.Max(MathF.Max(G(x - w, zz - d), G(x + w, zz - d)), MathF.Max(G(x - w, zz + d), G(x + w, zz + d)));
                    plan.Slabs.Add(new NagaSlab(x, zz, w, d, y, (H(6) - 0.5f) * 0.12f));
                }
            }
            return plan;
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + 9203);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0x1000000;
            }
        }

        /// <summary>Is a point of the frame in a tower, a shrine or a guardian's bastion (r further out)?</summary>
        bool InBuilt(float lx, float lz, float r)
        {
            bool Round(float x, float z, float a) => (lx - x) * (lx - x) + (lz - z) * (lz - z) < (a + r) * (a + r);
            if (Round(Great.X, Great.Z, Great.R * 1.3f) || Round(-GuardX, GuardZ, GuardR * 1.2f) || Round(GuardX, GuardZ, GuardR * 1.2f)) return true;
            foreach (var a in Shrines)
                if (MathF.Abs(lx - a.X) < a.HalfL + 0.8f + r && MathF.Abs(lz - a.Z) < a.HalfD + 0.8f + r) return true;
            foreach (var t in Towers) if (Round(t.X, t.Z, t.R * 1.25f)) return true;
            return false;
        }

        /// <summary>Does the great serpent's body lie within r of the ground at a point of the frame, whose height is g?</summary>
        static bool Serpent(float lx, float lz, float g, float r)
        {
            foreach (var run in GreatSerpent.Runs)
                foreach (var s in run)
                {
                    float dx = lx - s.At.X, dz = lz - s.At.Z, a = s.R + r;
                    if (dx * dx + dz * dz < a * a && g > s.At.Y - s.R - r - 1.5f && g < s.At.Y + s.R + 0.5f) return true;
                }
            return false;
        }

        /// <summary>Is (x, z) within r of something built: the court, the gatehouse, the steps, the avenue, a ward, a tower, a
        /// shrine, a guardian, the great serpent where she lies on the ground?</summary>
        public bool Keeps(float x, float z, float r)
        {
            if (!Naga.Near(x, z, r)) return false;
            var (lx, lz) = Naga.Local(x, z);
            if (MathF.Abs(lx) < NagaHold.CourtHalf + 2f + r && lz > NagaHold.StairFoot - r && lz < HouseBack + r) return true;
            if (MathF.Abs(lx) < CobraX + 2.6f + r && lz <= NagaHold.StairFoot && lz > NagaHold.AvenueEnd - 2f - r) return true;
            return NagaHold.InWard(lx, lz, r) || InBuilt(lx, lz, r) || Serpent(lx, lz, hf.Height(x, z), r);
        }

        /// <summary>Does a wall stand over the rock at (x, z)? (Nothing to climb there.)</summary>
        public bool Built(float x, float z)
        {
            if (!Naga.Near(x, z)) return false;
            var (lx, lz) = Naga.Local(x, z);
            if (MathF.Abs(lx) < HouseHalf && lz > HouseFront && lz < HouseBack) return true;
            foreach (var w in Walls)
            {
                // (the wall's footprint: its face, and back from it to where the ward is level)
                float x0 = MathF.Min(w.X0, w.X1), x1 = MathF.Max(w.X0, w.X1), z0 = MathF.Min(w.Z0, w.Z1), z1 = MathF.Max(w.Z0, w.Z1);
                float back = NagaHold.Skirt;
                if (w.Nx < 0f) x1 += back; else if (w.Nx > 0f) x0 -= back; else if (w.Nz < 0f) z1 += back; else z0 -= back;
                if (lx > x0 - 0.6f && lx < x1 + 0.6f && lz > z0 - 0.6f && lz < z1 + 0.6f) return true;
            }
            return InBuilt(lx, lz, 0.25f) || Serpent(lx, lz, hf.Height(x, z), 0.3f);
        }
    }
}
