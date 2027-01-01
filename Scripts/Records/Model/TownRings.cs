// The rings of the tour of the towns (engine-free): one in every town, upright across a road where it comes to the plaza, so nobody
// passes the plaza by. From the seed and the generated ground, so the same in every game of a world and for everybody who ever
// rode the tour: times can be compared. They stand clear of the wells, wagons, shops and lamps; Hearthwick's stands on another side
// of the plaza than the keeper, or it would be ridden through on the way out without a thought.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.World;

namespace Hearthwick.Records.Model
{
    /// <summary>A ring: its middle on the road, the way through it (either way counts), half as wide as it is.</summary>
    public sealed record TownRing(int Index, Town Town, P2 At, P2 Way, float R, float Ground)
    {
        /// <summary>The middle of the hoop is so high over the road.</summary>
        public const float Up = 1.7f;

        /// <summary>Did somebody who went from a to b go through it? `reach`: how far before or behind it counts too.</summary>
        public bool Through(P2 a, P2 b, float reach = 1.2f)
        {
            float sa = (a - At).Dot(Way), sb = (b - At).Dot(Way);
            float wa = (a - At).Dot(Way.Right), wb = (b - At).Dot(Way.Right);
            if (MathF.Abs(sb) <= reach && MathF.Abs(wb) <= R) return true;
            if (sa * sb > 0f) return false;
            float t = MathF.Abs(sa - sb) < 1e-5f ? 0f : sa / (sa - sb);
            return MathF.Abs(wa + (wb - wa) * t) <= R;
        }
    }

    public static class TownRings
    {
        static List<TownRing> cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The rings of the world being played (looked for once per world), in the towns' order.</summary>
        public static List<TownRing> Get(Heightfield hf)
        {
            if (cached != null && cachedSeed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static List<TownRing> Find(Heightfield hf)
        {
            var list = new List<TownRing>();
            var lamps = RoadLamps.Spots();
            var spot = RecordSpot.Get(hf);
            foreach (var t in WorldLayout.Towns)
            {
                float reach = t.PlazaRadius + 60f;
                var keep = new List<(P2 C, float R)> { (t.Center, 1.8f), (WorldLayout.StatueAt, 1f) };
                foreach (var l in lamps) keep.Add((l, 0.3f));
                foreach (var w in Trade.Model.TraderSpots.Get(hf)) keep.AddRange(w.Footprints());
                foreach (var s in Friends.Model.Shops.Get(hf)) keep.AddRange(s.Footprints());
                if (t.Authored) keep.AddRange(Trade.Model.TraderSpots.HomeFixtures);
                keep.RemoveAll(k => (k.C - t.Center).Length > reach + 8f);
                TownRing best = null;
                float bestScore = float.MaxValue;
                foreach (var road in WorldLayout.Roads)
                {
                    if (road.Width < 2.5f) continue;
                    float len = WorldLayout.PolyLength(road.Points);
                    for (float s = 0f; s <= len; s += 1f)
                    {
                        var p = WorldLayout.PolyAt(road.Points, s);
                        float from = (p - t.Center).Length;
                        if (from > reach) { s += MathF.Max(0f, from - reach - 1f); continue; }
                        if (WorldLayout.TownAt(p) != t && !t.Authored) continue;
                        float R = Math.Clamp(road.Width * 0.5f + 0.25f, 2.4f, 3f);
                        var way = WorldLayout.PolyDir(road.Points, s);
                        // (just off the plaza's edge, on the widest road that comes to it)
                        float score = MathF.Abs(from - t.PlazaRadius - 4f) - road.Width * 1.5f;
                        if (t.Authored && spot != null) score += MathF.Max(0f, 45f - (p - spot.Finish).Length);
                        if (score >= bestScore || !Fits(hf, p, way, R, keep)) continue;
                        bestScore = score;
                        best = new TownRing(list.Count, t, p, way, R, Boats.Model.Moorings.Ground(hf, p.X, p.Z));
                    }
                }
                if (best != null) list.Add(best);
            }
            return list;
        }

        /// <summary>Is there room for a ring here, and to ride up to it from either side?</summary>
        static bool Fits(Heightfield hf, P2 at, P2 way, float R, List<(P2 C, float R)> keep)
        {
            for (int side = -1; side <= 1; side++)
                foreach (float along in new[] { 0f, -5f, 5f })
                {
                    if (along != 0f && side != 0) continue;
                    var p = at + way.Right * (side * R) + way * along;
                    if (WorldLayout.RiverEdgeDist(p) < 6f || WorldLayout.RailDist(p) < Railway.BedHalfWidth + 4f || Boats.Model.Moorings.Depth(hf, p.X, p.Z) > 0f) return false;
                    foreach (var l in WorldLayout.LotsAt(p)) if (!l.Custom && WorldLayout.LotDist(p, l) < 0.5f) return false;
                    foreach (var (c, r) in keep) if ((c - p).Length < r + (side == 0 ? 1.4f : 0.2f)) return false;
                    if (MathF.Abs(Boats.Model.Moorings.Ground(hf, p.X, p.Z) - Boats.Model.Moorings.Ground(hf, at.X, at.Z)) > (side != 0 ? 0.6f : 1.6f)) return false;
                }
            return true;
        }

        /// <summary>The shortest way there can be from the keeper through all of them and back, as the crow flies (metres): nobody
        /// is quicker than the steed gallops that.</summary>
        public static float Shortest(P2 from, IReadOnlyList<TownRing> rings)
        {
            int n = Math.Min(rings.Count, 14);     // (no seed has more; a tour of the first fourteen is a bound as well)
            if (n == 0) return 0f;
            var best = new float[1 << n, n];
            for (int m = 0; m < 1 << n; m++) for (int i = 0; i < n; i++) best[m, i] = float.MaxValue;
            for (int i = 0; i < n; i++) best[1 << i, i] = (rings[i].At - from).Length;
            for (int m = 1; m < 1 << n; m++)
                for (int i = 0; i < n; i++)
                {
                    if (best[m, i] == float.MaxValue) continue;
                    for (int j = 0; j < n; j++)
                        if ((m & 1 << j) == 0) best[m | 1 << j, j] = MathF.Min(best[m | 1 << j, j], best[m, i] + (rings[j].At - rings[i].At).Length);
                }
            float all = float.MaxValue;
            for (int i = 0; i < n; i++) all = MathF.Min(all, best[(1 << n) - 1, i] + (rings[i].At - from).Length);
            return all;
        }

        /// <summary>What is wrong with them (for the tests).</summary>
        public static IEnumerable<string> Problems(Heightfield hf)
        {
            var rings = Get(hf);
            foreach (var t in WorldLayout.Towns) if (!rings.Any(r => r.Town == t)) yield return $"no ring in {t.Name}";
            for (int i = 0; i < rings.Count; i++) if (rings[i].Index != i) yield return "a ring's number is not its place";
            foreach (var r in rings)
            {
                if ((r.At - r.Town.Center).Length > r.Town.PlazaRadius + 35f) yield return $"the ring of {r.Town.Name} is {(r.At - r.Town.Center).Length:0} m from its plaza's middle";
                if (WorldLayout.RoadEdgeDist(r.At) > 0f) yield return $"the ring of {r.Town.Name} is not on a road";
                if (RecordSpot.Get(hf) is { } y && y.Dist(r.At) < RecordSpot.Home + 5f) yield return $"the ring of {r.Town.Name} is too near the keeper";
            }
        }
    }
}
