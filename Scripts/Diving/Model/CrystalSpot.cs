// Where the Crystal of the Sea lies (engine-free): one spot on the sea's shelf, from the seed and the generated ground,
// so every game of a world has it in the same place. It lies in a giant clam (Diving/SeaCrystalFeature.cs) on fairly
// level seabed, deep enough that one has to dive for it and shallow enough to get there and back on one breath, off
// what the seed laid out, clear of the mist, with a beach nearby to swim out from.
using System;
using System.Linq;
using Hearthwick.World;

namespace Hearthwick.Diving.Model
{
    public sealed class CrystalSpot
    {
        /// <summary>How deep it lies (metres under the surface).</summary>
        public const float MinDepth = 8f, MaxDepth = 12f;
        /// <summary>The farthest swim out to it from a beach.</summary>
        public const float MaxSwim = 130f;
        /// <summary>Nothing the seed laid out (the port, a dock) within this many metres.</summary>
        public const float Off = 80f;

        public P2 At;
        /// <summary>The seabed there, and the water's surface over it.</summary>
        public float Ground, Surface;
        /// <summary>The way the clam opens: toward the coast, more or less (yaw y faces (-sin y, -cos y)).</summary>
        public float Yaw;
        public WorldLayout.SeaFloor Floor;
        /// <summary>The beach nearest to it.</summary>
        public P2 Beach;
        public float Depth => Surface - Ground;

        static CrystalSpot cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The spot in the world being played (looked for once per world), or null: a sea with no room for it.</summary>
        public static CrystalSpot Get(Heightfield hf)
        {
            if (cachedSeed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static CrystalSpot Find(Heightfield hf)
        {
            var rnd = new Random(WorldLayout.Seed * 7919 + 5077);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            // (on level ground first, then on ground that is a little rougher)
            foreach (float rough in new[] { 0.35f, 0.7f, 1.2f })
                for (int i = 0; i < 3000; i++)
                {
                    float x = R(-760f, 760f), coast = WorldLayout.CoastZ(x);
                    float lip = WorldLayout.DropOff(x, coast + 60f);
                    float z = coast + R(WorldLayout.ShallowsOut, MathF.Max(WorldLayout.ShallowsOut + 8f, lip - 5f));
                    float yaw = R(-0.6f, 0.6f);
                    var at = new P2(x, z);
                    if (!Fits(hf, at, rough)) continue;
                    var beach = World.Beach.Near(hf, at, MaxSwim).Cast<P2?>().FirstOrDefault();
                    if (beach is not P2 b) continue;
                    return new CrystalSpot
                    {
                        At = at, Ground = hf.Height(x, z), Surface = hf.WaterAt(x, z), Yaw = yaw, Floor = WorldLayout.SeaFloorAt(x), Beach = b,
                    };
                }
            return null;
        }

        /// <summary>Can the clam lie here: on the shelf at the right depth, the ground round it level to within `rough`
        /// metres, out of the mist, off what was laid out?</summary>
        public static bool Fits(Heightfield hf, P2 p, float rough)
        {
            if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 10f)) return false;
            float water = hf.WaterAt(p.X, p.Z);
            if (float.IsNaN(water)) return false;
            float h = hf.Height(p.X, p.Z), depth = water - h;
            if (depth < MinDepth || depth > MaxDepth || WorldLayout.LaidOutDist(p.X, p.Z) < Off) return false;
            for (int k = 0; k < 8; k++)
            {
                float a = MathF.Tau * k / 8f, cx = MathF.Cos(a), cz = MathF.Sin(a);
                if (MathF.Abs(hf.Height(p.X + cx * 1.2f, p.Z + cz * 1.2f) - h) > rough) return false;
                // (not down a hole: room to swim up to it from all sides)
                if (hf.Height(p.X + cx * 5f, p.Z + cz * 5f) - h > 2.5f) return false;
                if (WorldLayout.ShoreStorm(p.X + cx * 25f, p.Z + cz * 25f) > 0f) return false;
            }
            return true;
        }
    }
}
