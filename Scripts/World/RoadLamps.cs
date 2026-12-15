// Where the road lamps stand (engine-free). WorldDressing.cs puts them there, the world plan keeps its props off them and
// the traders' wagons theirs (Trade/Model/TraderSpots.cs).
using System.Collections.Generic;

namespace Hearthwick.World
{
    public static class RoadLamps
    {
        /// <summary>Along Hearthwick's roads near the village (and the whole Lakeside Path and Ranch Track), along every
        /// other town's streets and every station road, alternating sides, every ~26 m. A pure function of the layout.</summary>
        public static List<P2> Spots()
        {
            var spots = new List<P2>();
            for (int ri = 0; ri < WorldLayout.Roads.Count; ri++)
            {
                var road = WorldLayout.Roads[ri];
                bool home = ri < 5, station = road.Name.EndsWith("Station Road");
                if (!home && !station && !road.Street) continue;
                float len = WorldLayout.PolyLength(road.Points);
                int side = 1;
                for (float s = station ? 8f : 22f; s < len; s += station ? 18f : 26f)
                {
                    var p = WorldLayout.PolyAt(road.Points, s);
                    var n = WorldLayout.PolyDir(road.Points, s).Right;
                    var at = p + n * (road.Width * 0.5f + 1.1f) * side;
                    side = -side;
                    if (home && at.Length > 120f && road.Name != "Lakeside Path" && road.Name != "Ranch Track") continue;
                    if (!home && !station && WorldLayout.TownAt(at) == null) continue;
                    if (WorldLayout.NearLot(at, 1.5f) || WorldLayout.PlazaEdgeDist(at, out _) < 2f) continue;
                    if (WorldLayout.RiverEdgeDist(at) < 6f) continue;
                    if (WorldLayout.RailDist(at) < Railway.BedHalfWidth + 2.5f) continue;
                    spots.Add(at);
                }
            }
            return spots;
        }
    }
}
