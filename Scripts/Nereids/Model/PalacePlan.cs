// What stands where at Pearlspire, the nereids' palace under the sea (its site and the island: World/WorldLayout.Palace.cs;
// its meshes: PalaceMeshes.cs): the walls of the wards where the ground falls away before them, the towers at their corners,
// the temples on them, the keep on the high ward with the great trident standing up out of it, the two colossal queens who hold it
// and pour the sea from their shells, the two guardians on their bastions, the statues along the avenue and its flagstones, the
// sea gate over the avenue, an arch on the heads of two colossi, all in the palace's own frame (NereidPalace: x across, z into the rock, heights over the sea). Engine-free, from
// the seed and the generated ground. Everything else that puts something down asks Keeps (or NereidPalace.Near), climbing
// asks Built.
using System;
using System.Collections.Generic;
using System.Numerics;
using Hearthwick.World;

namespace Hearthwick.Nereids.Model
{
    /// <summary>A tower: its middle, its radius, the lowest ground under it (less a little) and the highest, the height the
    /// tip of its shell spire stands at, how many whorls the spire has (less one).</summary>
    public readonly record struct PalaceTower(float X, float Z, float R, float Foot, float Base, float Top, int Tiers);

    /// <summary>A stretch of a ward's wall: its face from (X0, Z0) to (X1, Z1), looking out along (Nx, Nz), from its foot up
    /// to the ward's level Y, a railing over that; High, the highest ground before it. Behind its face it is solid back to
    /// where the ward is level (NereidPalace.Skirt).</summary>
    public readonly record struct PalaceWall(float X0, float Z0, float X1, float Z1, float Nx, float Nz, float Foot, float Y, float High);

    /// <summary>A temple on a ward: its middle, half its length (across) and depth, the ward's level, how high its columns
    /// stand and its roof over them. Its front looks along -z.</summary>
    public readonly record struct PalaceTemple(float X, float Z, float HalfL, float HalfD, float Y, float Wall, float Roof);

    /// <summary>A flagstone of the avenue: its middle, half its width and depth, its height, how it is turned.</summary>
    public readonly record struct PalaceSlab(float X, float Z, float HalfW, float HalfD, float Y, float Turn);

    public sealed class PalacePlan
    {
        /// <summary>The towers at the wards' corners: the middle, the radius, the top. (The low wards' outer corners, all of them
        /// under the water; the middle ward's, that come up out of it; the high ward's, high over it.)</summary>
        static readonly (float X, float Z, float R, float Top)[] Corners =
        {
            (-46f, -16f, 4.6f, -10f), (46f, -16f, 4.6f, -8.5f),
            (-42f, 10.5f, 4.4f, 9f), (42f, 10.5f, 4.4f, 7.5f),
            (-33f, 30f, 4.8f, 25f), (33f, 30f, 4.8f, 22f),
        };

        /// <summary>The temples: one on either low ward, two on the middle one, their backs to the wall of the one over it.</summary>
        public static readonly PalaceTemple[] Temples =
        {
            new(-28.5f, 5.8f, 8.5f, 4.2f, NereidPalace.LowWard, 7.2f, 6.5f), new(28.5f, 5.8f, 8.5f, 4.2f, NereidPalace.LowWard, 7.2f, 6.5f),
            new(-20.5f, 26f, 7.5f, 4f, NereidPalace.MidWard, 6.4f, 6f), new(20.5f, 26f, 7.5f, 4f, NereidPalace.MidWard, 6.4f, 6f),
        };

        /// <summary>The middle of the keep on the high ward, and of the great trident standing up out of it; the keep's drum
        /// (its plinth reaches out to KeepFoot) and how high its roof meets the shaft.</summary>
        public const float TridentZ = 46.5f, KeepR = 9.2f, KeepFoot = 12f, KeepTop = 49.5f;
        /// <summary>The trident (heights over the sea): its shaft's radius, where the shaft ends in a collar, the crossbar's middle
        /// and half its span (its ends rise CrossRise), where the middle prong's tip is.</summary>
        public const float ShaftR = 3.6f, Collar = 70f, Cross = 77f, CrossHalf = 21f, CrossRise = 9f, Tip = 128f;
        /// <summary>The great pearl, on either face of the trident's crest: how high, how far out from the shaft, how large.</summary>
        public const float PearlY = Cross + 4.4f, PearlOut = 5f, PearlR = 4.2f;
        /// <summary>The two queens who bear the great trident, colossi of marble seated on the high ward either side of the keep, a hand
        /// on its shaft: across, in, how large (metres a unit of the rig: from the rock she sits on to her crown some sixty metres),
        /// the height of her rock's foot (a little in the ward).</summary>
        public const float QueenX = 21.3f, QueenZ = 46f, QueenSize = 44f, QueenFoot = NereidPalace.HighWard - 1f;
        /// <summary>The cascade from a queen's shell into the sea: where it leaves the shell's lip (on the side +x), the way it goes and how
        /// fast (metres a second), how wide it is.</summary>
        public static readonly Vector3 PourAt = new(QueenX + 0.4f * QueenSize, QueenFoot + (0.62f + 0.325f) * QueenSize, QueenZ - 0.4f * QueenSize);
        public static readonly Vector3 PourWay = Vector3.Normalize(new(0.5f, 0f, -0.86f));
        public const float PourSpeed = 2.6f, PourWidth = 8.8f, Gravity = 9.8f;
        /// <summary>How long the water falls, and where it comes down on the sea (on the side +x).</summary>
        public static readonly float PourTime = MathF.Sqrt(2f * PourAt.Y / Gravity);
        public static readonly Vector3 PourFoot = new(PourAt.X + PourWay.X * PourSpeed * PourTime, 0f, PourAt.Z + PourWay.Z * PourSpeed * PourTime);

        /// <summary>The two guardians, on bastions either side of the steps: where they stand (x on either side), the top of the
        /// bastions, their radius, how large they are (metres a unit).</summary>
        public const float GuardX = 14.6f, GuardZ = -20.5f, GuardY = -33f, GuardR = 5.6f, GuardSize = 14f;
        /// <summary>The lowest ground under each bastion, less a little (the one at -GuardX, the one at GuardX).</summary>
        public readonly float[] GuardFoot = new float[2];

        public const int StatuePairs = 5;
        public const float StatueApart = 10.5f, StatueFirst = 4f;
        /// <summary>How large a statue is (metres a unit), how high its plinth and how wide, how far out from the avenue's middle it stands
        /// (all of it under the water).</summary>
        public const float StatueSize = 7f, StatueLift = 1.5f, StatueR = 4.3f, StatueX = 7.6f;
        /// <summary>The gatehouse, its plinth included: half its width, its front and its back.</summary>
        public const float HouseHalf = 12.8f, HouseFront = -1.2f, HouseBack = 10f;
        /// <summary>How long a stretch of a ward's wall is at most.</summary>
        public const float WallStretch = 6.5f;

        public NereidPalace Palace;
        public readonly List<PalaceTower> Towers = new();
        public readonly List<PalaceWall> Walls = new();
        public readonly List<(float X, float Y, float Z)> Statues = new();
        public readonly List<PalaceSlab> Slabs = new();

        static PalacePlan cached;
        static (int Seed, Heightfield Hf) cachedFor;

        /// <summary>The plan for this world (null: it has no palace at sea).</summary>
        public static PalacePlan Get(Heightfield hf)
        {
            if (WorldLayout.Palace == null) return null;
            if (cached == null || cached.Palace != WorldLayout.Palace || cachedFor != (WorldLayout.Seed, hf)) { cached = Make(hf); cachedFor = (WorldLayout.Seed, hf); }
            return cached;
        }

        /// <summary>The plan made last, while its palace is the world's.</summary>
        public static PalacePlan Current => cached != null && cached.Palace == WorldLayout.Palace ? cached : null;

        static PalacePlan Make(Heightfield hf)
        {
            var h = WorldLayout.Palace;
            var plan = new PalacePlan { Palace = h };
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
                plan.Towers.Add(new PalaceTower(x, z, r, lo - 1f, hi, up, up - hi > 24f ? 6 : 5));
            }
            for (int i = 0; i < 2; i++) plan.GuardFoot[i] = MathF.Min(Under(i == 0 ? -GuardX : GuardX, GuardZ, GuardR * 1.2f).Lo - 1f, GuardY - 4f);
            // the wards' walls: along every edge, a stretch at a time, where the ground before it lies lower than the ward (not
            // where it looks onto a ward as high or higher, whose wall stands there)
            foreach (var w in NereidPalace.Wards)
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
                            foreach (var o in NereidPalace.Wards) if (o != w && o.Y >= w.Y && o.Inside(qx, qz) > 0f) higher = true;
                            if (higher) continue;
                            float g = G(qx, qz);
                            low = MathF.Min(low, g); high = MathF.Max(high, g);
                            seen = true;
                        }
                        if (!seen || low > w.Y - 2f) continue;
                        plan.Walls.Add(new PalaceWall(ax, az, bx, bz, e.Nx, e.Nz, MathF.Min(low, face) - 0.8f, w.Y, high));
                    }
                }
            }
            for (int i = 0; i < StatuePairs; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = NereidPalace.StairFoot - StatueFirst - i * StatueApart;
                    plan.Statues.Add((s * StatueX, G(s * StatueX, z), z));
                }
            // the flagstones: four or three to a row, a little askew, one gone here and there
            int row = 0;
            for (float z = NereidPalace.StairFoot - 0.9f; z > NereidPalace.AvenueEnd + 1f; z -= 1.55f, row++)
            {
                int n = row % 2 == 0 ? 4 : 3;
                for (int i = 0; i < n; i++)
                {
                    float H(int k) => Hash(row * 8 + i, k);
                    if (H(1) < 0.1f + 0.25f * Math.Clamp((NereidPalace.StairFoot - 30f - z) / 30f, 0f, 1f)) continue;
                    float w = 0.62f + 0.1f * H(2), d = 0.58f + 0.1f * H(3), x = (i - (n - 1) * 0.5f) * 1.6f + (H(4) - 0.5f) * 0.2f, zz = z + (H(5) - 0.5f) * 0.18f;
                    float y = MathF.Max(MathF.Max(G(x - w, zz - d), G(x + w, zz - d)), MathF.Max(G(x - w, zz + d), G(x + w, zz + d)));
                    plan.Slabs.Add(new PalaceSlab(x, zz, w, d, y, (H(6) - 0.5f) * 0.12f));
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

        /// <summary>Is a point of the frame in a tower, a temple, the keep, a queen or a guardian's bastion (r further out)?</summary>
        bool InBuilt(float lx, float lz, float r)
        {
            bool Round(float x, float z, float a) => (lx - x) * (lx - x) + (lz - z) * (lz - z) < (a + r) * (a + r);
            if (Round(0f, TridentZ, KeepFoot + 0.5f) || Round(-GuardX, GuardZ, GuardR * 1.2f) || Round(GuardX, GuardZ, GuardR * 1.2f)) return true;
            // (her rock, and her tail out beside it)
            if (Round(-QueenX, QueenZ + 4f, 0.36f * QueenSize) || Round(QueenX, QueenZ + 4f, 0.36f * QueenSize) || Round(-QueenX - 18f, QueenZ, 9f) || Round(QueenX + 18f, QueenZ, 9f)) return true;
            foreach (var a in Temples)
                if (MathF.Abs(lx - a.X) < a.HalfL + 0.8f + r && MathF.Abs(lz - a.Z) < a.HalfD + 0.8f + r) return true;
            foreach (var t in Towers) if (Round(t.X, t.Z, t.R * 1.25f)) return true;
            return false;
        }

        /// <summary>The sea gate over the avenue: two colossal nereids, each on a pier up from the deep, who bear an arch of marble on their
        /// heads; one rows between them. How far out they stand (either side), how far before the gate, how large they are (metres a
        /// unit), how high over the sea their hips are; the crown of their heads; the piers' feet (deep in the reef), the radius there.</summary>
        public const float ColX = 24f, ColZ = -50f, ColSize = 28f, ColHips = 2f, ColTop = ColHips + 0.77f * ColSize, PierDeep = -66f, PierR = 12f;
        /// <summary>The middle of the arch's blocks from the head at -ColX to the one at ColX; how far it rises.</summary>
        public static readonly Vector3[] Arch = MakeArch();
        public const float ArchRise = 9.5f;

        static Vector3[] MakeArch()
        {
            var pts = new Vector3[37];
            for (int i = 0; i < pts.Length; i++)
            {
                float t = i / 36f;
                pts[i] = new Vector3(-ColX + 2f * ColX * t, ColTop + 6.1f + ArchRise * MathF.Pow(MathF.Max(0f, MathF.Sin(MathF.PI * t)), 0.8f), ColZ);
            }
            return pts;
        }

        /// <summary>Does one of the sea gate's piers stand within r of a point of the frame?</summary>
        static bool InPier(float lx, float lz, float r)
        {
            float dx = MathF.Abs(lx) - ColX, dz = lz - ColZ;
            return dx * dx + dz * dz < (PierR + r) * (PierR + r);
        }

        /// <summary>Is (x, z) within r of something built: the court, the gatehouse, the steps, the avenue, a ward, a tower, a
        /// temple, the keep, a guardian, a queen, a pier of the sea gate?</summary>
        public bool Keeps(float x, float z, float r)
        {
            if (!Palace.Near(x, z, r)) return false;
            var (lx, lz) = Palace.Local(x, z);
            if (MathF.Abs(lx) < NereidPalace.CourtHalf + 2f + r && lz > NereidPalace.StairFoot - r && lz < HouseBack + r) return true;
            if (MathF.Abs(lx) < StatueX + StatueR + r && lz <= NereidPalace.StairFoot && lz > NereidPalace.AvenueEnd - 2f - r) return true;
            return NereidPalace.InWard(lx, lz, r) || InBuilt(lx, lz, r) || InPier(lx, lz, r);
        }

        /// <summary>Does a wall stand over the rock at (x, z)? (Nothing to climb there.)</summary>
        public bool Built(float x, float z)
        {
            if (!Palace.Near(x, z)) return false;
            var (lx, lz) = Palace.Local(x, z);
            if (MathF.Abs(lx) < HouseHalf && lz > HouseFront && lz < HouseBack) return true;
            foreach (var w in Walls)
            {
                // (the wall's footprint: its face, and back from it to where the ward is level)
                float x0 = MathF.Min(w.X0, w.X1), x1 = MathF.Max(w.X0, w.X1), z0 = MathF.Min(w.Z0, w.Z1), z1 = MathF.Max(w.Z0, w.Z1);
                float back = NereidPalace.Skirt;
                if (w.Nx < 0f) x1 += back; else if (w.Nx > 0f) x0 -= back; else if (w.Nz < 0f) z1 += back; else z0 -= back;
                if (lx > x0 - 0.6f && lx < x1 + 0.6f && lz > z0 - 0.6f && lz < z1 + 0.6f) return true;
            }
            return InBuilt(lx, lz, 0.25f) || InPier(lx, lz, 0.3f);
        }
    }
}
