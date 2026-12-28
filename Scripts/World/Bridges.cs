// Where the roads cross the rivers on a bridge (engine-free): the straight deck from bank to bank. The world's dressing builds
// them (WorldDressing.cs), and who follows a road goes over them (Player/Model/RoadNet.cs): the road may bend over the water, a
// deck does not.
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    /// <summary>A road's bridge over a river: where the road crosses its middle, which way the deck runs (unit), the deck's ends, and
    /// the water's level under it.</summary>
    public readonly record struct BridgeSpan(Road Road, RiverPath River, P2 Middle, P2 Dir, P2 A, P2 B, float Water);

    public static class Bridges
    {
        /// <summary>Every bridge, road by road.</summary>
        public static List<BridgeSpan> All(Heightfield hf)
        {
            var all = new List<BridgeSpan>();
            foreach (var road in WorldLayout.Roads)
                foreach (var river in WorldLayout.Rivers)
                    for (int i = 0; i + 1 < road.Points.Count; i++)
                        for (int j = 0; j + 1 < river.Points.Count; j++)
                            if (Intersect(road.Points[i], road.Points[i + 1], river.Points[j], river.Points[j + 1], out var pt))
                                all.Add(Span(hf, road, river, pt, (road.Points[i + 1] - road.Points[i]).Normalized));
            return all;
        }

        static BridgeSpan Span(Heightfield hf, Road road, RiverPath river, P2 c, P2 dir)
        {
            WorldLayout.RiverDist(c, out _, out float along);
            float lvl = hf.RiverLevelAt(river, along);
            // each end: out along the road until the ground is well above the water and clear of the bank
            P2 End(float sign)
            {
                for (float t = 2f; t < 48f; t += 0.5f)
                {
                    var p = c + dir * (t * sign);
                    if (WorldLayout.RiverEdgeDist(p) > 2.5f && hf.Height(p.X, p.Z) > lvl + 1.1f) return c + dir * ((t + 1.5f) * sign);
                }
                return c + dir * (48f * sign);
            }
            return new BridgeSpan(road, river, c, dir, End(-1f), End(1f), lvl);
        }

        /// <summary>Where the segments a-b and c-d cross.</summary>
        public static bool Intersect(P2 a, P2 b, P2 c, P2 d, out P2 p)
        {
            p = default;
            float den = (b.X - a.X) * (d.Z - c.Z) - (b.Z - a.Z) * (d.X - c.X);
            if (Math.Abs(den) < 1e-6f) return false;
            float t = ((c.X - a.X) * (d.Z - c.Z) - (c.Z - a.Z) * (d.X - c.X)) / den;
            float u = ((c.X - a.X) * (b.Z - a.Z) - (c.Z - a.Z) * (b.X - a.X)) / den;
            if (t < 0 || t > 1 || u < 0 || u > 1) return false;
            p = a + (b - a) * t;
            return true;
        }
    }
}
