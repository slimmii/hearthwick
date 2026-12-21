// What stands where at Tidecoil, the nagas' castle under the sea (its site and the rock: World/WorldLayout.Naga.cs; its
// meshes: NagaMeshes.cs): the towers on the crags out of the water, the serpent pillars along the avenue, the avenue's
// flagstones and the lit windows in the rock, over the water and under it, all in the castle's own frame (NagaHold: x
// across, z into the rock, heights over the sea). Engine-free, from the seed and the generated ground. Everything else that puts something down asks
// Keeps (or NagaHold.Near), climbing asks Built.
using System;
using System.Collections.Generic;
using Hearthwick.World;

namespace Hearthwick.Nagas.Model
{
    /// <summary>A tower: its middle, its radius, the lowest ground under it (less a little) and its walk's height.</summary>
    public readonly record struct NagaTower(float X, float Z, float R, float Foot, float Top);

    /// <summary>A flagstone of the avenue: its middle, half its width and depth, its height, how it is turned.</summary>
    public readonly record struct NagaSlab(float X, float Z, float HalfW, float HalfD, float Y, float Turn);

    /// <summary>A window let into the rock: where, how high, the way it looks out (yaw in the frame, 0 along -z), how big.</summary>
    public readonly record struct NagaWindow(float X, float Y, float Z, float Yaw, float R);

    public sealed class NagaPlan
    {
        /// <summary>How far each tower's walk stands over its perch (NagaHold.Perches: where they stand).</summary>
        static readonly float[] Up = { 13f, 9f, 8f, 9f, 10f, 7f, 7f, 9f, 6f, 6f, 7f };
        public const int PillarPairs = 5;
        public const float PillarApart = 10.5f, PillarFirst = 4f;
        /// <summary>How tall a pillar stands over the reef (all of it under the water).</summary>
        public const float PillarH = 12.2f;
        /// <summary>The gatehouse, its plinth included: half its width, its front and its back.</summary>
        public const float HouseHalf = 12.8f, HouseFront = -1.2f, HouseBack = 10f;
        /// <summary>The rows of windows in the rock: one over the water, three under it.</summary>
        public static readonly float[] WindowLevels = { 5f, -9f, -20f, -31f };

        public NagaHold Naga;
        public readonly List<NagaTower> Towers = new();
        public readonly List<(float X, float Y, float Z)> Pillars = new();
        public readonly List<NagaSlab> Slabs = new();
        public readonly List<NagaWindow> Windows = new();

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
            var plan = new NagaPlan { Naga = h };
            float G(float x, float z) { var q = h.ToWorld(x, z); return hf.Height(q.X, q.Z); }
            for (int i = 0; i < NagaHold.Perches.Length; i++)
            {
                var (x, z, r) = NagaHold.Perches[i];
                float lo = float.MaxValue, hi = float.MinValue;
                for (int k = 0; k < 24; k++)
                    foreach (float q in new[] { 0.5f, 0.8f, 1.05f })
                    {
                        float a = k * MathF.Tau / 24f, g = G(x + MathF.Cos(a) * r * q, z + MathF.Sin(a) * r * q);
                        lo = MathF.Min(lo, g); hi = MathF.Max(hi, g);
                    }
                plan.Towers.Add(new NagaTower(x, z, r, lo - 2f, hi + Up[i]));
            }
            for (int i = 0; i < PillarPairs; i++)
                foreach (int s in new[] { -1, 1 })
                {
                    float z = NagaHold.StairFoot - PillarFirst - i * PillarApart;
                    plan.Pillars.Add((s * NagaHold.AvenueHalf, G(s * NagaHold.AvenueHalf, z), z));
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
            // the windows: in rows at WindowLevels, where the rock's flank stands up, round the sides and the back of the
            // rock (not by the court and the avenue, nor by a tower), some way apart
            foreach (float wy in WindowLevels)
                for (int k = 0; k < 40; k++)
                {
                    float a = MathF.Tau * (k + 0.5f) / 40f, sx = MathF.Sin(a), sz = MathF.Cos(a);
                    if (sz < -0.55f) continue;
                    // (out from the rock's middle until the ground is under the window's height)
                    float r = 0f;
                    for (float t = 6f; t < 100f; t += 0.5f)
                        if (G(sx * t, NagaHold.RockBack + sz * t) < wy - 1.4f) { r = t; break; }
                    if (r <= 0f) continue;
                    float x = sx * (r - 0.6f), z = NagaHold.RockBack + sz * (r - 0.6f);
                    // (on a face that stands up: rock well over the window, and steep under it)
                    if (G(sx * (r - 4f), NagaHold.RockBack + sz * (r - 4f)) < wy + 3.5f) continue;
                    if (OffCourt(x, z) < 12f) continue;
                    bool clear = true;
                    foreach (var (px, pz, pr) in NagaHold.Perches) if ((px - x) * (px - x) + (pz - z) * (pz - z) < (pr + 4f) * (pr + 4f)) clear = false;
                    foreach (var o in plan.Windows) if ((o.X - x) * (o.X - x) + (o.Y - wy) * (o.Y - wy) * 2f + (o.Z - z) * (o.Z - z) < 16f * 16f) clear = false;
                    if (!clear) continue;
                    plan.Windows.Add(new NagaWindow(x, wy, z, MathF.Atan2(-sx, -sz), 0.75f + 0.25f * Hash(k, 7)));
                }
            return plan;
        }

        /// <summary>How far a point of the frame is from the court, the steps and the avenue.</summary>
        static float OffCourt(float lx, float lz)
        {
            float dx = MathF.Max(0f, MathF.Abs(lx) - NagaHold.CourtHalf), dz = MathF.Max(0f, MathF.Max(NagaHold.AvenueEnd - lz, lz - 2f));
            return MathF.Sqrt(dx * dx + dz * dz);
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

        /// <summary>Is (x, z) within r of something built: the court, the gatehouse, the steps, the avenue, a tower, a pillar?</summary>
        public bool Keeps(float x, float z, float r)
        {
            if (!Naga.Near(x, z, r)) return false;
            var (lx, lz) = Naga.Local(x, z);
            if (MathF.Abs(lx) < NagaHold.CourtHalf + 2f + r && lz > NagaHold.StairFoot - r && lz < HouseBack + r) return true;
            if (MathF.Abs(lx) < NagaHold.AvenueHalf + 1.2f + r && lz <= NagaHold.StairFoot && lz > NagaHold.AvenueEnd - 2f - r) return true;
            foreach (var t in Towers)
            {
                float dx = lx - t.X, dz = lz - t.Z, a = t.R * 1.2f + r;
                if (dx * dx + dz * dz < a * a) return true;
            }
            return false;
        }

        /// <summary>Does a wall stand over the rock at (x, z)? (Nothing to climb there.)</summary>
        public bool Built(float x, float z)
        {
            if (!Naga.Near(x, z)) return false;
            var (lx, lz) = Naga.Local(x, z);
            if (MathF.Abs(lx) < HouseHalf && lz > HouseFront && lz < HouseBack) return true;
            foreach (var t in Towers)
            {
                float dx = lx - t.X, dz = lz - t.Z, a = t.R * 1.15f + 0.25f;
                if (dx * dx + dz * dz < a * a) return true;
            }
            return false;
        }
    }
}
