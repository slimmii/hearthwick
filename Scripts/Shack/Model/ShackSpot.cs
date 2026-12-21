// Where Nerissa's shack stands (engine-free): one spot on the beach, from the seed and the generated ground, so every game
// of a world has it in the same place. On dry, level sand a few steps from the water, looking out to sea, off everything
// the seed laid out and the rowboats' moorings, within a walk of the beach one swims out from to the Crystal of the
// Sea (Diving/Model/CrystalSpot.cs), and near a road. The shack itself is Shack/ShackFeature.cs; the world plan and the
// player's plots keep off its Clear circle. Not right in front of the crystal, though: Stroll metres along the beach from
// it, so there is something to look for.
using System;
using System.Collections.Generic;
using Hearthwick.Boats.Model;
using Hearthwick.Diving.Model;
using Hearthwick.World;

namespace Hearthwick.Shack.Model
{
    public sealed class ShackSpot
    {
        /// <summary>The room's width and depth, the porch in front of it, the deck's height over the ground in the middle and
        /// the walls' (metres). The porch looks along local -Z.</summary>
        public const float W = 4.8f, D = 3.6f, Porch = 1.7f, Deck = 0.55f, Wall = 2.15f;
        /// <summary>One step of the stairs down from the porch.</summary>
        public const float StepRise = 0.2f, StepRun = 0.3f;
        /// <summary>Nothing else stands within this of the middle.</summary>
        public const float Clear = 6.5f;
        /// <summary>How far from the crystal's beach it likes to be.</summary>
        const float Stroll = 190f;
        /// <summary>How near the water: the porch's edge to the waterline.</summary>
        const float MinShore = 4f, MaxShore = 20f;

        /// <summary>The middle of the room, and the ground there.</summary>
        public P2 At;
        public float Ground;
        /// <summary>The way the porch looks: out to sea (yaw y faces (-sin y, -cos y)).</summary>
        public float Yaw;
        /// <summary>How far the sand at the foot of the stairs lies under the ground in the middle.</summary>
        public float Drop;
        /// <summary>Steps of the stairs.</summary>
        public int Steps => Math.Max(2, (int)MathF.Ceiling((Deck + Drop) / StepRise) - 1);
        public P2 Front => new(-MathF.Sin(Yaw), -MathF.Cos(Yaw));
        /// <summary>On the sand in front of the stairs.</summary>
        public P2 Foot => At + Front * (D * 0.5f + Porch + StepRun * Steps + 0.9f);

        /// <summary>A point of the shack's own frame (x right, z back) in the world.</summary>
        public P2 ToWorld(float x, float z) => Place(At, Yaw, x, z);
        static P2 Place(P2 at, float yaw, float x, float z)
        {
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            return new P2(at.X + x * c + z * s, at.Z - x * s + z * c);
        }

        /// <summary>The same point of the world in the shack's frame.</summary>
        public (float X, float Z) Local(float x, float z)
        {
            float c = MathF.Cos(Yaw), s = MathF.Sin(Yaw), dx = x - At.X, dz = z - At.Z;
            return (dx * c - dz * s, dx * s + dz * c);
        }

        /// <summary>Under its roof (the room and the porch)?</summary>
        public bool Inside(float x, float y, float z)
        {
            var (lx, lz) = Local(x, z);
            return MathF.Abs(lx) < W * 0.5f + 0.2f && lz > -D * 0.5f - Porch - 0.2f && lz < D * 0.5f + 0.2f && y > Ground - 0.2f && y < Ground + Deck + Wall + 1.2f;
        }

        static ShackSpot cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The spot in the world being played (looked for once per world), or null: a coast with no room for it.</summary>
        public static ShackSpot Get(Heightfield hf)
        {
            if (cachedSeed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static ShackSpot Find(Heightfield hf)
        {
            var crystal = CrystalSpot.Get(hf);
            var moorings = Moorings.Get(hf);
            // (on quite level sand first, then on sand that slopes more)
            foreach (float rough in new[] { 0.45f, 0.7f, 1.0f })
            {
                ShackSpot best = null;
                float bestScore = float.MaxValue;
                for (float x = -740f; x <= 740f; x += 5f)
                    for (float off = 8f; off <= 34f; off += 2f)
                    {
                        var at = new P2(x, WorldLayout.CoastZ(x) - off);
                        // (over the cheap part of the score already: no need to look at the ground)
                        float score = crystal != null ? MathF.Abs((at - crystal.Beach).Length - Stroll) : MathF.Abs(x);
                        if (score >= bestScore) continue;
                        // (a road nearby is worth a walk along the beach; the roads' index sees 48 m)
                        float road = WorldLayout.RoadEdgeDist(at);
                        score += road > 48f ? 90f : road * 0.8f;
                        score += MathF.Abs(off - 15f);
                        if (score >= bestScore) continue;
                        if (Fits(hf, at, rough, moorings) is not ShackSpot s) continue;
                        best = s; bestScore = score;
                    }
                if (best != null) return best;
            }
            return null;
        }

        /// <summary>The shack standing here, looking out to sea, or null when it may not: water or a slope (more than `rough`
        /// metres over its floor), too far from the water or too low over it, the storm, the snow, the mountains, or
        /// something laid out or moored here.</summary>
        static ShackSpot Fits(Heightfield hf, P2 at, float rough, List<Mooring> moorings)
        {
            if (!WorldLayout.Inside(at.X, at.Z, WorldLayout.EdgeMargin + 30f) || !float.IsNaN(hf.WaterAt(at.X, at.Z))) return null;
            float h = hf.Height(at.X, at.Z);
            if (h < 0.9f || h > 4f || WorldLayout.Snow(at.X, at.Z) > 0f || WorldLayout.InMountains(at)) return null;
            // straight out to sea: across the coast as it runs here
            float dx = 10f, dz = WorldLayout.CoastZ(at.X + dx) - WorldLayout.CoastZ(at.X - dx);
            var sea = new P2(-dz, 2f * dx).Normalized;
            float yaw = MathF.Atan2(-sea.X, -sea.Z);
            float edge = D * 0.5f + Porch, shore = -1f;
            for (float d = edge; d <= edge + MaxShore; d += 0.5f)
                if (!float.IsNaN(hf.WaterAt(at.X + sea.X * d, at.Z + sea.Z * d))) { shore = d - edge; break; }
            if (shore < MinShore) return null;
            if (WorldLayout.RoadEdgeDist(at) < 9f || WorldLayout.LaidOutDist(at.X, at.Z) < 8f || WorldLayout.NearLot(at, 14f) || WorldLayout.RiverEdgeDist(at) < 14f) return null;
            foreach (var m in moorings) if ((m.At - at).Length < 22f) return null;
            float lo = h, hi = h;
            for (int i = -2; i <= 2; i++)
                for (int j = -3; j <= 2; j++)
                {
                    var p = Place(at, yaw, i * W * 0.28f, j * (D * 0.5f + Porch) / 3f);
                    if (!float.IsNaN(hf.WaterAt(p.X, p.Z))) return null;
                    float y = hf.Height(p.X, p.Z);
                    lo = MathF.Min(lo, y); hi = MathF.Max(hi, y);
                }
            // (and never up through the floor)
            if (hi - lo > rough || hi > h + Deck - 0.2f) return null;
            for (int k = 0; k < 12; k++)
            {
                float a = MathF.Tau * k / 12f;
                if (WorldLayout.ShoreStorm(at.X + MathF.Cos(a) * 40f, at.Z + MathF.Sin(a) * 40f) > 0f) return null;
            }
            var s = new ShackSpot { At = at, Ground = h, Yaw = yaw };
            var foot = Place(at, yaw, 0f, -edge - 0.8f);
            s.Drop = MathF.Max(-0.1f, h - hf.Height(foot.X, foot.Z));
            return s;
        }
    }
}
