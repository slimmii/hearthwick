// The snowy north: the land beyond the snow line, a wandering east-west border south of the northernmost town. A town is
// wholly in the snow or wholly out of it (the border bends round it), so no street is half white. Everything that dresses
// the ground asks here: the terrain's colours, what grows (Vegetation), the crops, the map, the snowfall and the northern
// lights. Engine-free, and a pure function of the seed like the rest of the layout.
using System;

namespace Hearthwick.World
{
    public static partial class WorldLayout
    {
        /// <summary>What the HUD calls the snowy north.</summary>
        public static readonly string SnowName = Loc.N("The Frostlands");
        /// <summary>The z of the snow line before it wanders (north of it, z smaller, lies the snow).</summary>
        public static float SnowLine { get; private set; } = -450f;
        /// <summary>The border is this wide (metres): green on one side, white on the other.</summary>
        const float SnowBand = 46f;
        /// <summary>Past this distance from the line a point is plainly in or out (the wobble and the towns reach less far).</summary>
        const float SnowReach = 300f;
        /// <summary>Around a town the ground is the town's own (snowy or green) to its radius plus the first, and the
        /// line's again beyond its radius plus the second.</summary>
        const float TownHold = 45f, TownEase = 125f;

        static (P2 C, float R, bool Snowy)[] snowTowns = Array.Empty<(P2, float, bool)>();

        /// <summary>Puts the snow line a little south of the northernmost town (kept well clear of Hearthwick) and decides
        /// which towns lie in the snow. After the towns are laid out.</summary>
        static void PlaceSnowLine()
        {
            float edge = float.MaxValue;
            foreach (var t in Towns) if (!t.Authored) edge = MathF.Min(edge, t.Center.Z + t.Radius);
            SnowLine = Math.Clamp(edge + 70f, -560f, -400f);
            snowTowns = new (P2, float, bool)[Towns.Count];
            for (int i = 0; i < Towns.Count; i++)
                snowTowns[i] = (Towns[i].Center, Towns[i].Radius, !Towns[i].Authored && Towns[i].Center.Z < SnowLine);
        }

        /// <summary>How far north of the snow line a point lies, in metres (negative: south of it), the line's wander and
        /// the towns counted in.</summary>
        static float SnowDepth(float x, float z)
        {
            float s = SnowLine - z
                + Noise.Fbm(x / 260f, z / 260f, Seed + 71, 3) * 110f
                + Noise.Fbm(x / 70f, z / 70f, Seed + 72, 2) * 24f;
            foreach (var (c, r, snowy) in snowTowns)
            {
                float dx = x - c.X, dz = z - c.Z;
                float far = r + TownEase;
                if (dx * dx + dz * dz >= far * far) continue;
                float w = Noise.Smooth(far, r + TownHold, MathF.Sqrt(dx * dx + dz * dz));
                s += ((snowy ? SnowBand : -SnowBand) - s) * w;
            }
            return s;
        }

        /// <summary>How far into the snowy north a point is: 0 in the green valley, 1 in the snow, rising smoothly across
        /// the border.</summary>
        public static float North(float x, float z)
        {
            float d = SnowLine - z;
            if (d < -SnowReach) return 0f;
            if (d > SnowReach) return 1f;
            return Noise.Smooth(-SnowBand * 0.5f, SnowBand * 0.5f, SnowDepth(x, z));
        }

        /// <summary>How much snow lies on the ground at a point: 0 none, 1 covered. Like North, but patchy along the
        /// border: drifts of snow reach into the green and tongues of grass into the white.</summary>
        public static float Snow(float x, float z)
        {
            float n = North(x, z);
            if (n <= 0f || n >= 1f) return n;
            // (the patches only count inside the border: n (1 - n) is nothing at both of its sides)
            float patch = Noise.Fbm(x / 13f, z / 13f, Seed + 73, 2);
            return Noise.Smooth(0.3f, 0.7f, n + patch * 2.4f * n * (1f - n));
        }

        /// <summary>Does the ground at p lie under snow?</summary>
        public static bool Snowy(P2 p) => Snow(p.X, p.Z) > 0.5f;

        /// <summary>Does this town lie in the snow?</summary>
        public static bool Snowy(Town t) => t != null && !t.Authored && t.Center.Z < SnowLine;

        /// <summary>How far north the sky is seen from: 0 in the valley, 1 from the snow line on. It rises long before the
        /// snow starts, so the northern lights first show from the road north.</summary>
        public static float Latitude(float z) => Noise.Smooth(SnowLine + 260f, SnowLine - 30f, z);

        /// <summary>How strongly the northern lights play at this moment of the world's clock: 0 none .. 1 a great night.
        /// Two nights in three they come, from some time between half past nine and half past midnight, for two and a
        /// half to five and a half hours, rising, breathing and dying away. A function of the seed and the clock alone,
        /// so every game in a multiplayer world sees the same sky. (The sky shows them only at night and from the north:
        /// DayNight.)</summary>
        public static float NorthernLights(int day, float hour)
        {
            // the night that began on the evening of day n
            int n = hour < 12f ? day - 1 : day;
            float h = hour < 12f ? hour + 24f : hour;
            if (Chance(n, 1) < 1f / 3f) return 0f;
            float start = 21.5f + Chance(n, 2) * 3f, length = 2.5f + Chance(n, 3) * 3f;
            float x = (h - start) / length;
            if (x <= 0f || x >= 1f) return 0f;
            float peak = 0.6f + Chance(n, 4) * 0.4f;
            float swell = Noise.Smooth(0f, 0.16f, x) * Noise.Smooth(1f, 0.8f, x);
            return peak * swell * (0.8f + 0.2f * MathF.Sin(h * 4.7f + n * 1.9f));
        }

        /// <summary>A number in 0..1 from the seed, a night and a salt.</summary>
        static float Chance(int n, int salt)
        {
            uint v = unchecked((uint)(Seed * 73856093 ^ n * 19349663 ^ salt * 83492791));
            v ^= v >> 15; v *= 2246822519u; v ^= v >> 13; v *= 3266489917u; v ^= v >> 16;
            return (v & 0xffffff) / 16777216f;
        }
    }
}
