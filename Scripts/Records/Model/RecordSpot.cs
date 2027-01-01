// Where a record keeper stands (engine-free): in Hearthwick beside a road, as near the plaza as there is level ground free of
// everything else, from the seed and the generated ground, so in the same place in every game of a world. Its own frame: x along
// the road, z away from it (the road lies at -z): the board with the names and times on the left, the keeper beside it, and on the
// right the pavilion where the noble steed waits, looking at the road. The world plan, the plants, the player's plots and the town's
// wall keep off it.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Trade.Model;
using Hearthwick.World;

namespace Hearthwick.Records.Model
{
    public sealed class RecordSpot
    {
        /// <summary>It reaches so far to either side, toward the road, and away from it.</summary>
        public const float HalfW = 4.5f, Front = 2.5f, Back = 2.3f;
        /// <summary>The board (its middle), the keeper, who comes to him, the steed's place under the pavilion.</summary>
        public static readonly P2 Board = new(-2.7f, 0.9f), Keeper = new(-0.55f, 0.1f), Customer = new(-0.55f, -1.9f), Stall = new(2.75f, 0.55f);
        /// <summary>Half of what the pavilion stands on.</summary>
        public static readonly P2 StallHalf = new(1.5f, 1.65f);
        /// <summary>Whoever has every ring and comes so near him has come back.</summary>
        public const float Home = 5f;

        public P2 At;
        public float Yaw, Ground;

        public P2 ToWorld(P2 p) => TraderSpot.Place(At, Yaw, p);
        /// <summary>Where the ride ends (and the way to him for whoever comes on foot).</summary>
        public P2 Finish => ToWorld(Customer);

        /// <summary>Circles that cover it.</summary>
        public IEnumerable<(P2 C, float R)> Footprints()
        {
            for (int i = 0; i < 4; i++)
                foreach (float z in new[] { -1.3f, 1.1f })
                    yield return (ToWorld(new P2(-3.3f + i * 2.2f, z)), 1.65f);
        }

        /// <summary>Is a point within so many metres of it?</summary>
        public bool Near(P2 p, float margin) => Dist(p) <= margin;

        /// <summary>How far a point is from it (0: in it).</summary>
        public float Dist(P2 p)
        {
            var d = p - At;
            float x = d.Dot(ToWorld(new P2(1f, 0f)) - At), z = d.Dot(ToWorld(new P2(0f, 1f)) - At);
            float ox = MathF.Max(0f, MathF.Abs(x) - HalfW), oz = MathF.Max(0f, MathF.Max(z - Back, -Front - z));
            return MathF.Sqrt(ox * ox + oz * oz);
        }

        /// <summary>How near a line comes to it.</summary>
        float Dist(P2 a, P2 b)
        {
            float len = (b - a).Length, best = float.MaxValue;
            int n = Math.Max(1, (int)(len / 0.5f));
            for (int i = 0; i <= n; i++) best = MathF.Min(best, Dist(a + (b - a) * (i / (float)n)));
            return best;
        }

        static RecordSpot cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The keeper's place in the world being played (looked for once per world), or null: there is no room for one.</summary>
        public static RecordSpot Get(Heightfield hf)
        {
            if (cachedSeed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static RecordSpot Find(Heightfield hf)
        {
            var town = WorldLayout.Hearthwick;
            const float Far = 200f;
            var keep = new List<(P2 C, float R)>();
            foreach (var l in RoadLamps.Spots()) keep.Add((l, 0.6f));
            keep.AddRange(TraderSpots.HomeFixtures);
            foreach (var t in TraderSpots.Get(hf)) foreach (var (c, r) in t.Footprints()) keep.Add((c, r + 1.2f));
            foreach (var s in Friends.Model.Shops.Get(hf)) foreach (var (c, r) in s.Footprints()) keep.Add((c, r + 1.2f));
            if (Carriages.Model.CarriageYard.Get(hf) is { } yard) foreach (var (c, r) in yard.Footprints()) keep.Add((c, r + 3f));
            var finds = Harvest.Places(hf);
            foreach (var b in finds.Bushes) keep.Add((b.At, 2f));
            foreach (var p in finds.Woods) keep.Add((p, 2f));
            foreach (var s in Runestones.Model.RuneStones.Get(hf)) if (s.Cave < 0) keep.Add((s.At, Runestones.Model.RuneStone.Clear + 1.5f));
            keep.Add((WorldLayout.StatueAt, 3.5f));
            keep.RemoveAll(k => (k.C - town.Center).Length > Far + 30f);
            var lines = WalkLines.Of(town);
            RecordSpot best = null;
            float bestScore = Far;
            foreach (var road in WorldLayout.Roads)
                for (int i = 0; i + 1 < road.Points.Count; i++)
                {
                    P2 a = road.Points[i], b = road.Points[i + 1];
                    if (road.Width < 3f || WorldLayout.SegDist(town.Center, a, b, out _) > Far) continue;
                    var d = (b - a).Normalized;
                    float len = (b - a).Length;
                    for (float t = 0f; t <= len; t += 1f)
                        foreach (int side in new[] { -1, 1 })
                            foreach (float off in new[] { 0.4f, 1.4f, 2.6f })
                            {
                                var away = d.Right * side;
                                var at = a + d * t + away * (road.Width * 0.5f + off + Front);
                                float score = (at - town.Center).Length + off * 2f;
                                if (score >= bestScore) continue;
                                // (z away from the road: the yaw whose +z is that way)
                                var y = new RecordSpot { At = at, Yaw = MathF.Atan2(away.X, away.Z) };
                                float rough = y.Rough(hf, keep, lines, bestScore - score);
                                if (float.IsNaN(rough) || score + rough * 25f >= bestScore) continue;
                                bestScore = score + rough * 25f;
                                y.Ground = Boats.Model.Moorings.Ground(hf, at.X, at.Z);
                                best = y;
                            }
                }
            return best;
        }

        /// <summary>How uneven the ground is under it (highest less lowest), or NaN: something is in the way.</summary>
        float Rough(Heightfield hf, List<(P2 C, float R)> keep, List<(P2 A, P2 B)> lines, float most)
        {
            foreach (var (c, r) in keep) if (Near(c, r)) return float.NaN;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i <= 6; i++)
                for (int j = 0; j <= 4; j++)
                {
                    var p = ToWorld(new P2(-HalfW + i * HalfW / 3f, -Front + j * (Front + Back) / 4f));
                    if (WorldLayout.RoadEdgeDist(p) < 0.2f || WorldLayout.RiverEdgeDist(p) < 4f || WorldLayout.RailDist(p) < 8f || WorldLayout.PlazaEdgeDist(p, out _) < 0.3f) return float.NaN;
                    if (!WorldLayout.Inside(p.X, p.Z, 60f) || WorldLayout.FieldAt(p, 1.5f) != null || WorldLayout.SiteAt(p, 1.5f) != null) return float.NaN;
                    if ((p - WorldLayout.RanchCenter).Length < WorldLayout.RanchRadius + 3f) return float.NaN;
                    foreach (var l in WorldLayout.LotsAt(p)) if (!l.Custom && WorldLayout.LotDist(p, l) < 1.2f) return float.NaN;
                    if (Boats.Model.Moorings.Depth(hf, p.X, p.Z) > 0f) return float.NaN;
                    float h = Boats.Model.Moorings.Ground(hf, p.X, p.Z);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                    if (hi - lo > 0.9f || (hi - lo) * 25f > most) return float.NaN;
                }
            // (whoever walks by walks by it, not through it)
            foreach (var (a, b) in lines) if (WorldLayout.SegDist(At, a, b, out _) < 8f && Dist(a, b) < 0.45f) return float.NaN;
            return hi - lo;
        }

        /// <summary>What is wrong with it (for the tests).</summary>
        public static IEnumerable<string> Problems(Heightfield hf)
        {
            if (Get(hf) is not { } y) { yield return "no room for the record keeper"; yield break; }
            if ((y.At - WorldLayout.Hearthwick.Center).Length > 130f) yield return $"the record keeper stands far out ({y.At.X:0}, {y.At.Z:0})";
            foreach (var l in WorldLayout.Lots) if (y.Footprints().Any(f => WorldLayout.LotDist(f.C, l) < f.R - 0.6f)) yield return $"the record keeper stands on {l.Name}";
            foreach (var p in new[] { Customer, Stall })
                if (WorldLayout.RoadEdgeDist(y.ToWorld(new P2(p.X, -Front - 2.8f))) > 0.6f) yield return "the record keeper does not look at the road";
            foreach (var s in Friends.Model.Shops.Get(hf)) if (y.Near(s.At, 1.8f)) yield return "the record keeper stands in a shop";
            foreach (var s in TraderSpots.Get(hf)) if (y.Near(s.At, 1.8f)) yield return "the record keeper stands in a wagon";
        }
    }
}
