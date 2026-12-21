// Where somebody pulled out of the water is laid down (engine-free): the nearest dry, level ground by the water: a
// beach, a bank, a lake's shore. Out of the storm, the mountains and the lots. Diving/DivingFeature.cs lays a diver who
// ran out of air there (after checking with the physics that nothing stands on the spot).
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    public static class Beach
    {
        /// <summary>How far round the place to look, metres.</summary>
        public const float Reach = 500f;
        /// <summary>A spot is by the water when water lies within this many metres of it.</summary>
        const float ByWater = 12f;
        /// <summary>The steepest ground to lay somebody on (degrees).</summary>
        const float MaxSlope = 16f;

        /// <summary>The spots nearest `from` to lay somebody down on, nearest first (rings 4 m apart).</summary>
        public static IEnumerable<P2> Near(Heightfield hf, P2 from, float reach = Reach)
        {
            if (Fits(hf, from)) yield return from;
            for (float r = 4f; r <= reach; r += 4f)
            {
                int n = Math.Max(6, (int)(MathF.Tau * r / 4f));
                for (int i = 0; i < n; i++)
                {
                    float a = MathF.Tau * (i + 0.5f * (r / 4f % 2f)) / n;
                    var q = from + new P2(MathF.Cos(a), MathF.Sin(a)) * r;
                    if (Fits(hf, q)) yield return q;
                }
            }
        }

        /// <summary>Can somebody be laid down here: dry ground, level enough, by the water, out of the storm and the
        /// mountains, off the lots?</summary>
        public static bool Fits(Heightfield hf, P2 q)
        {
            if (!WorldLayout.Inside(q.X, q.Z, WorldLayout.EdgeMargin + 10f) || WorldLayout.ShoreStorm(q.X, q.Z) > 0f) return false;
            if (!float.IsNaN(hf.WaterAt(q.X, q.Z)) || hf.Steepness(q.X, q.Z) > MaxSlope) return false;
            if (WorldLayout.InMountains(q) || WorldLayout.NearLot(q, 2f)) return false;
            // (not right at the water's edge: a step up onto the dry)
            float h = hf.Height(q.X, q.Z);
            bool by = false;
            for (int k = 0; k < 8 && !by; k++)
            {
                float a = MathF.Tau * k / 8f;
                for (float d = 4f; d <= ByWater && !by; d += 4f)
                {
                    float w = hf.WaterAt(q.X + MathF.Cos(a) * d, q.Z + MathF.Sin(a) * d);
                    if (!float.IsNaN(w) && h > w + 0.25f) by = true;
                }
            }
            return by;
        }

        /// <summary>The way to face on a spot to look out over the water (yaw, radians: y faces (-sin y, -cos y)).</summary>
        public static float FacingWater(Heightfield hf, P2 q)
        {
            float best = float.MaxValue, yaw = 0f;
            for (int k = 0; k < 16; k++)
            {
                float a = MathF.Tau * k / 16f;
                var dir = new P2(-MathF.Sin(a), -MathF.Cos(a));
                for (float d = 3f; d <= ByWater + 6f; d += 3f)
                    if (!float.IsNaN(hf.WaterAt(q.X + dir.X * d, q.Z + dir.Z * d)))
                    {
                        if (d < best) { best = d; yaw = a; }
                        break;
                    }
            }
            return yaw;
        }
    }
}
