// Where the great water lilies grow (engine-free): from the seed and the generated ground, one place on Mirror Lake, close
// enough to a bank one walks up to that the elves are seen dancing from it. One great lily stands in the middle, Ring more
// round it; leaves float between them. Off the dock, the moored boats, the rune stones and whatever else stands on the shore;
// the nearer to Hearthwick and to a road the better. Like the moorings it is the same in every game and in no save.
using System;
using System.Collections.Generic;
using Hearthwick.Boats.Model;
using Hearthwick.World;

namespace Hearthwick.Moonlight.Model
{
    /// <summary>A great lily: where, its size (the length of a petal, metres), how it is turned, how late it opens (0..1).</summary>
    public readonly record struct GreatLily(P2 At, float Size, float Yaw, float Delay);
    /// <summary>A leaf on the water: its radius, the way its notch faces, its shade 0..1.</summary>
    public readonly record struct LilyLeaf(P2 At, float R, float Yaw, float Shade);

    public sealed class LilyGrove
    {
        /// <summary>The lilies round the one in the middle, and how far from it.</summary>
        public const int Ring = 6;
        public const float RingR = 3.5f;
        /// <summary>How far everything of the grove lies from its middle at most.</summary>
        public const float Reach = 6.4f;
        /// <summary>From the middle to the water's edge.</summary>
        public const float OffShore = 8.6f;

        public P2 At;
        /// <summary>Where one stands to watch, on the bank, and the way from the middle to there.</summary>
        public P2 Bank;
        public P2 ToBank => (Bank - At).Normalized;
        public float Water;
        /// <summary>The ring's lilies (0 is the nearest the bank, on round from there) and then the one in the middle.</summary>
        public readonly List<GreatLily> Lilies = new();
        public readonly List<LilyLeaf> Leaves = new();

        /// <summary>A yaw that faces from the middle to the bank.</summary>
        public float FacingBank => MathF.Atan2(-ToBank.X, -ToBank.Z);

        static LilyGrove cached;
        static (int Seed, Heightfield Hf) cachedFor;

        /// <summary>The grove of this world (laid out on first use), or null where the lake has no room for it.</summary>
        public static LilyGrove Get(Heightfield hf)
        {
            if (cachedFor.Hf == hf && cachedFor.Seed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedFor = (WorldLayout.Seed, hf);
            return cached;
        }

        /// <summary>Is this within the grove, or right by it (what else floats keeps out)?</summary>
        public bool Near(P2 p, float margin = 0f) => (p - At).Length < Reach + margin;

        static LilyGrove Find(Heightfield hf)
        {
            LilyGrove best = null;
            float bestScore = float.MaxValue;
            var c = WorldLayout.LakeCenter;
            const int ways = 120;
            for (int i = 0; i < ways; i++)
            {
                float a = MathF.Tau * i / ways;
                var dir = new P2(MathF.Cos(a), MathF.Sin(a));
                // the water's edge that way
                float r = 0f, far = WorldLayout.LakeRadius * 1.6f;
                while (r < far && Moorings.Depth(hf, c.X + dir.X * r, c.Z + dir.Z * r) > 0f) r += 0.5f;
                if (r < 25f || r >= far) continue;
                for (int k = -2; k <= 2; k++)
                {
                    // (the shore may run aslant: the bank is looked for a little to either side as well)
                    var edge = c + dir * r;
                    float t = a + k * 0.3f;
                    var inward = new P2(-MathF.Cos(t), -MathF.Sin(t));
                    var g = Try(hf, edge + inward * OffShore, edge - inward * 1.1f, out float score);
                    if (g != null && score < bestScore) { bestScore = score; best = g; }
                }
            }
            best?.Grow(hf);
            return best;
        }

        static LilyGrove Try(Heightfield hf, P2 at, P2 bank, out float score)
        {
            score = 0f;
            float water = hf.LakeLevel;
            if ((at - WorldLayout.LakeCenter).Length > WorldLayout.LakeRadius * 1.5f) return null;
            // water enough all round, and it is the lake's
            for (int i = 0; i < 16; i++)
                foreach (float r in new[] { 0f, 2f, RingR, Reach - 1.4f })
                {
                    var q = at + new P2(MathF.Cos(MathF.Tau * i / 16f), MathF.Sin(MathF.Tau * i / 16f)) * r;
                    float w = Moorings.WaterAt(hf, q.X, q.Z);
                    if (float.IsNaN(w) || MathF.Abs(w - water) > 0.02f || w - Moorings.Ground(hf, q.X, q.Z) < 0.45f) return null;
                }
            // the bank: dry, low, level enough to stand on, and more of it to either side
            var to = (bank - at).Normalized;
            for (int i = -2; i <= 2; i++)
                foreach (float back in new[] { 0f, 1.5f, 3f })
                {
                    var q = bank + to * back + to.Right * (i * 1.6f);
                    if (i != 0 && back == 0f) continue;
                    float g = Moorings.Ground(hf, q.X, q.Z);
                    if (Moorings.Depth(hf, q.X, q.Z) > 0f || g > water + 2.2f || Moorings.Steep(hf, q.X, q.Z) > 30f) return null;
                    if (back == 1.5f) score += Moorings.Steep(hf, q.X, q.Z) * 0.6f + MathF.Max(0f, g - water - 0.9f) * 12f;
                }
            // off everything that stands or is moored there
            foreach (var s in WorldLayout.Sites) if ((s.Center - at).Length < s.Radius + Reach + 12f) return null;
            foreach (var m in Moorings.Get(hf)) if ((m.At - at).Length < Reach + 14f) return null;
            foreach (var s in Hearthwick.Runestones.Model.RuneStones.Get(hf)) if ((s.At - bank).Length < 9f || (s.At - at).Length < Reach + 5f) return null;
            if (WorldLayout.RiverDist(at) < 22f || WorldLayout.RailDist(at) < 24f || WorldLayout.NearLot(at, 14f)) return null;
            float road = WorldLayout.RoadEdgeDist(bank);
            if (road < 2.5f) return null;
            score += (road < 45f ? MathF.Abs(road - 12f) * 0.5f : 40f) + at.Length * 0.12f;
            return new LilyGrove { At = at, Bank = bank, Water = water };
        }

        static float Hash(int k, int salt)
        {
            int h = unchecked(k * 374761393 + salt * 668265263 + WorldLayout.Seed * 1274126177);
            h = unchecked((h ^ (int)((uint)h >> 13)) * 1274126177);
            return ((h ^ (int)((uint)h >> 16)) & 0xffff) / 65535f;
        }

        void Grow(Heightfield hf)
        {
            float a0 = MathF.Atan2(ToBank.Z, ToBank.X);
            for (int i = 0; i < Ring; i++)
            {
                // (half a step round, so the bank looks in between two of them at the one in the middle)
                float a = a0 + MathF.Tau * (i + 0.5f) / Ring;
                Lilies.Add(new GreatLily(At + new P2(MathF.Cos(a), MathF.Sin(a)) * (RingR + 0.3f * (Hash(i, 1) - 0.5f)), 0.94f + 0.14f * Hash(i, 2), MathF.Tau * Hash(i, 3), 0.25f + 0.75f * (i + Hash(i, 4) * 0.6f) / Ring));
            }
            Lilies.Add(new GreatLily(At, 1.3f, MathF.Tau * Hash(9, 3), 0f));
            // leaves: big ones round the lilies' feet, small ones wherever there is room
            for (int n = 0; n < 420 && Leaves.Count < 60; n++)
            {
                float a = MathF.Tau * Hash(n, 11), d = Reach * MathF.Sqrt(Hash(n, 12)), r = n < 160 ? 0.55f + 0.35f * Hash(n, 13) : 0.2f + 0.25f * Hash(n, 13);
                var p = At + new P2(MathF.Cos(a), MathF.Sin(a)) * d;
                if (Moorings.Depth(hf, p.X, p.Z) < 0.3f) continue;
                bool room = true;
                foreach (var l in Lilies) if ((l.At - p).Length < l.Size * 0.3f + r * 0.86f) { room = false; break; }
                if (room) foreach (var l in Leaves) if ((l.At - p).Length < (l.R + r) * 0.93f) { room = false; break; }
                if (room) Leaves.Add(new LilyLeaf(p, r, MathF.Tau * Hash(n, 14), Hash(n, 15)));
            }
        }

        /// <summary>What is wrong with it (the tests).</summary>
        public List<string> Problems(Heightfield hf)
        {
            var wrong = new List<string>();
            foreach (var l in Lilies)
            {
                float d = Moorings.Depth(hf, l.At.X, l.At.Z);
                if (d < 0.4f) wrong.Add($"a lily at ({l.At.X:0},{l.At.Z:0}) in {d:0.0} m of water");
            }
            float near = float.MaxValue;
            for (int i = 0; i < Ring; i++) near = MathF.Min(near, (Lilies[i].At - Bank).Length);
            if (near > 8.5f) wrong.Add($"the nearest lily is {near:0.0} m from the bank");
            if (Moorings.Depth(hf, Bank.X, Bank.Z) > 0f) wrong.Add("the bank is under water");
            if (Leaves.Count < 25) wrong.Add($"only {Leaves.Count} leaves");
            return wrong;
        }
    }
}
