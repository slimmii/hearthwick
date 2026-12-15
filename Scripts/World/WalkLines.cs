// Where a town's villagers walk (engine-free): their waypoints (round the plaza, in front of the houses, along the
// streets) and the straight lines between them (each waypoint to its four nearest). The villagers walk them
// (Villagers/VillagersFeature.cs), the world plan keeps its props off them (WorldPlan.cs), and so do the traders' wagons
// (Trade/Model/TraderSpots.cs).
using System;
using System.Collections.Generic;

namespace Hearthwick.World
{
    public static class WalkLines
    {
        /// <summary>Where a town's villagers stroll: around its plaza, in front of its houses, along its streets.</summary>
        public static List<P2> Waypoints(Town t)
        {
            var wps = new List<P2>();
            float ring = t.Authored ? 7f : MathF.Max(5f, t.PlazaRadius - 5f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * MathF.Tau / 8f;
                wps.Add(t.Center + new P2(MathF.Cos(a) * ring, MathF.Sin(a) * ring));
            }
            foreach (var lot in t.Lots) wps.Add(FrontOf(lot, 2.5f));
            foreach (var road in t.Streets)
            {
                float len = WorldLayout.PolyLength(road.Points);
                for (float s = 0; s < len; s += 18f)
                {
                    var p = WorldLayout.PolyAt(road.Points, s);
                    if ((p - t.Center).Length < (t.Authored ? 110f : t.Radius)) wps.Add(p);
                }
            }
            return wps;
        }

        /// <summary>The lines they walk between those.</summary>
        public static List<(P2 A, P2 B)> Of(Town t)
        {
            var wps = Waypoints(t);
            var lines = new List<(P2, P2)>();
            var seen = new HashSet<(int, int)>();
            for (int i = 0; i < wps.Count; i++)
            {
                var order = new List<int>();
                for (int j = 0; j < wps.Count; j++) if (j != i && (wps[j] - wps[i]).Length > 3f) order.Add(j);
                order.Sort((a, b) => (wps[a] - wps[i]).Length.CompareTo((wps[b] - wps[i]).Length));
                for (int n = 0; n < Math.Min(4, order.Count); n++)
                {
                    int j = order[n];
                    if (seen.Add((Math.Min(i, j), Math.Max(i, j)))) lines.Add((wps[i], wps[j]));
                }
            }
            return lines;
        }

        /// <summary>A point `off` metres in front of the middle of a lot's front edge.</summary>
        public static P2 FrontOf(LotSite lot, float off)
        {
            var f = WorldLayout.FrontDir(lot.Turns);
            var (ex, ez) = WorldLayout.LotExtent(lot);
            float d = ((lot.Turns & 1) == 0 ? ez : ex) * 0.5f + off;
            return new P2(lot.Center.X + f.X * d, lot.Center.Z + f.Z * d);
        }
    }
}
