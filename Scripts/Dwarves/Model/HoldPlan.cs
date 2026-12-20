// What stands where at Emberhold, the dwarves' castle (its site and the rock round it: World/WorldLayout.Hold.cs; its
// meshes: HoldMeshes.cs): the towers on their crags, the lantern posts and the flagstones of the way up to the court, all in
// the hold's own frame (DwarfHold: x across, z into the mountain, heights over the court). Engine-free, from the seed and
// the generated ground. Everything else that puts something down asks Keeps (or DwarfHold.Near), climbing asks Built.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Dwarves.Model
{
    /// <summary>A round tower: its middle, its radius, the lowest ground under it (less a little) and its walk's height.</summary>
    public readonly record struct HoldTower(float X, float Z, float R, float Foot, float Top);

    /// <summary>A flagstone of the way up, and the heights of its corners (the near two first).</summary>
    public readonly record struct HoldSlab(float X, float Z, float HalfW, float HalfD, float H00, float H10, float H01, float H11);

    public sealed class HoldPlan
    {
        /// <summary>Across, in, the radius, how far the walk stands over the highest rock at its foot. (The great crag on the
        /// right of whoever comes up to the gate, x below 0, has most of them.)</summary>
        static readonly (float X, float Z, float R, float Up)[] Sites =
        {
            (-19.5f, 3f, 3.6f, 9f), (-33f, 13f, 3f, 6f), (-34f, -3f, 4f, 9f), (-54f, 3f, 4.2f, 10f), (-67f, 12f, 3.4f, 8f), (-50f, 22f, 2.8f, 5f),
            (20f, 4f, 3.2f, 7f), (36f, 6f, 4.2f, 9f), (52f, 14f, 3.6f, 8f), (30f, 34f, 3.4f, 8f),
        };
        /// <summary>The way up to the court: half its width between the posts, and how far out it begins.</summary>
        public const float WayHalf = 4.6f, WayOut = 66f;
        /// <summary>The gatehouse, its plinth and pilasters included: half its width, its front and its back.</summary>
        public const float HouseHalf = 13.8f, HouseFront = -1.5f, HouseBack = 15f;

        public DwarfHold Hold;
        public readonly List<HoldTower> Towers = new();
        public readonly List<(float X, float Y, float Z)> Posts = new();
        public readonly List<HoldSlab> Slabs = new();

        static HoldPlan cached;
        static (int Seed, Heightfield Hf) cachedFor;

        /// <summary>The plan for this world (null: it has no hold).</summary>
        public static HoldPlan Get(Heightfield hf)
        {
            if (WorldLayout.Hold == null) return null;
            if (cached == null || cached.Hold != WorldLayout.Hold || cachedFor != (WorldLayout.Seed, hf)) { cached = Make(hf); cachedFor = (WorldLayout.Seed, hf); }
            return cached;
        }

        /// <summary>The plan made last, while its hold is the world's.</summary>
        public static HoldPlan Current => cached != null && cached.Hold == WorldLayout.Hold ? cached : null;

        static HoldPlan Make(Heightfield hf)
        {
            var h = WorldLayout.Hold;
            var plan = new HoldPlan { Hold = h };
            float G(float x, float z) { var q = h.ToWorld(x, z); return hf.Height(q.X, q.Z) - h.Ground; }
            foreach (var (x, z, r, up) in Sites)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int k = 0; k < 24; k++)
                    foreach (float q in new[] { 0.5f, 0.8f, 1.05f })
                    {
                        float a = k * MathF.Tau / 24f, g = G(x + MathF.Cos(a) * r * q, z + MathF.Sin(a) * r * q);
                        lo = MathF.Min(lo, g); hi = MathF.Max(hi, g);
                    }
                plan.Towers.Add(new HoldTower(x, z, r, lo - 2f, hi + up));
            }
            for (int i = 0; i < 4; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = -31f - i * 9f;
                    plan.Posts.Add((s * WayHalf, G(s * WayHalf, z), z));
                }
            // the flagstones: three or four to a row, worn and a little askew, one gone here and there
            int row = 0;
            for (float z = -DwarfHold.CourtDeep - 1.2f; z > -WayOut; z -= 1.45f, row++)
            {
                int n = row % 2 == 0 ? 4 : 3;
                for (int i = 0; i < n; i++)
                {
                    float H(int k) => Hash(row * 8 + i, k);
                    if (H(1) < 0.12f) continue;
                    float w = 0.56f + 0.12f * H(2), d = 0.52f + 0.12f * H(3), x = (i - (n - 1) * 0.5f) * 1.5f + (H(4) - 0.5f) * 0.2f, zz = z + (H(5) - 0.5f) * 0.18f;
                    float a = G(x - w, zz - d), b = G(x + w, zz - d), c = G(x - w, zz + d), e = G(x + w, zz + d), up = 0f;
                    // (the ground bulges between its corners: the stone lies on the highest of it)
                    for (int v = 0; v <= 4; v++)
                        for (int u = 0; u <= 4; u++)
                        {
                            float tu = u / 4f, tv = v / 4f, flat = (a + (b - a) * tu) * (1f - tv) + (c + (e - c) * tu) * tv;
                            up = MathF.Max(up, G(x + w * (2f * tu - 1f), zz + d * (2f * tv - 1f)) - flat);
                        }
                    plan.Slabs.Add(new HoldSlab(x, zz, w, d, a + up, b + up, c + up, e + up));
                }
            }
            return plan;
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + 9177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0x1000000;
            }
        }

        /// <summary>Is (x, z) within r of something built: the court, the gatehouse, the way up, a tower?</summary>
        public bool Keeps(float x, float z, float r)
        {
            if (!Hold.Near(x, z, r)) return false;
            var (lx, lz) = Hold.Local(x, z);
            if (MathF.Abs(lx) < DwarfHold.CourtHalf + r && lz > -DwarfHold.CourtDeep - 1f - r && lz < HouseBack + r) return true;
            if (MathF.Abs(lx) < WayHalf + 0.6f + r && lz <= -DwarfHold.CourtDeep && lz > -WayOut - r) return true;
            foreach (var t in Towers)
            {
                float dx = lx - t.X, dz = lz - t.Z, a = t.R * 1.15f + r;
                if (dx * dx + dz * dz < a * a) return true;
            }
            return false;
        }

        /// <summary>Does a wall stand over the rock at (x, z)? (Nothing to climb there.)</summary>
        public bool Built(float x, float z)
        {
            if (!Hold.Near(x, z)) return false;
            var (lx, lz) = Hold.Local(x, z);
            if (MathF.Abs(lx) < HouseHalf && lz > HouseFront && lz < HouseBack) return true;
            foreach (var t in Towers)
            {
                float dx = lx - t.X, dz = lz - t.Z, a = t.R * 1.12f + 0.25f;
                if (dx * dx + dz * dz < a * a) return true;
            }
            return false;
        }
    }
}
