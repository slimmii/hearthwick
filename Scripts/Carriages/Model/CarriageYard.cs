// The cartwright's yard (engine-free): beside the King's Road, as near the lane to Clover Ranch as there is level ground free of
// everything else, from the seed and the generated ground, so in the same place in every game of a world. Its own frame: x
// along the road, z away from it (the road lies at -z), the open workshop on the left with the cartwright before it, and on
// the right the places where what was bought is put, looking at the road. The world plan, the plants, the brooks and the
// player's plots keep off its Footprints.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Trade.Model;
using Hearthwick.World;

namespace Hearthwick.Carriages.Model
{
    public sealed class CarriageYard
    {
        /// <summary>Who keeps it (nobody else in the world is called so).</summary>
        public const string Cartwright = "Axel";
        /// <summary>The yard reaches so far to either side, toward the road, and away from it.</summary>
        public const float HalfW = 9.5f, Front = 5f, Back = 4.2f;
        /// <summary>The workshop's middle, half as wide and deep as it is; where the cartwright stands, and who comes to them.</summary>
        public static readonly P2 Shop = new(-5.3f, 1f), ShopHalf = new(3.1f, 2.1f), Keeper = new(-4.4f, -1.9f), Customer = new(-4.4f, -3.9f);
        /// <summary>Where a carriage is put (its rear axle), looking at the road.</summary>
        public static readonly P2[] Bays = { new(0.6f, 2f), new(3.9f, 2f), new(7.2f, 2f) };

        public P2 At;
        public float Yaw, Ground;

        public P2 ToWorld(P2 p) => TraderSpot.Place(At, Yaw, p);

        /// <summary>Circles that cover it.</summary>
        public IEnumerable<(P2 C, float R)> Footprints()
        {
            for (int i = 0; i < 5; i++)
                foreach (float z in new[] { -2.6f, 2f })
                    yield return (ToWorld(new P2(-7.4f + i * 3.7f, z)), 2.7f);
        }

        /// <summary>Is a point within so many metres of the yard?</summary>
        public bool Near(P2 p, float margin)
        {
            var d = p - At;
            var along = ToWorld(new P2(1f, 0f)) - At; var away = ToWorld(new P2(0f, 1f)) - At;
            float x = d.Dot(along), z = d.Dot(away);
            float ox = MathF.Max(0f, MathF.Abs(x) - HalfW), oz = MathF.Max(0f, MathF.Max(z - Back, -Front - z));
            return ox * ox + oz * oz <= margin * margin;
        }

        static CarriageYard cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The yard of the world being played (looked for once per world), or null: there is no room for one.</summary>
        public static CarriageYard Get(Heightfield hf)
        {
            if (cachedSeed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static CarriageYard Find(Heightfield hf)
        {
            var gate = new P2(WorldLayout.RanchCenter.X, 1f);     // (where the ranch's lane leaves the road)
            const float Far = 260f;
            var lamps = RoadLamps.Spots().Where(p => (p - gate).Length < Far + 30f).ToList();
            var keep = new List<(P2 C, float R)>();
            foreach (var l in lamps) keep.Add((l, 0.7f));
            foreach (var t in TraderSpots.Get(hf)) keep.Add((t.At, TraderSpot.Clear));
            foreach (var s in Friends.Model.Shops.Get(hf)) keep.Add((s.At, TraderSpot.Clear));
            var finds = Harvest.Places(hf);
            foreach (var b in finds.Bushes) keep.Add((b.At, 3f));
            foreach (var p in finds.Woods) keep.Add((p, 3f));
            foreach (var s in Runestones.Model.RuneStones.Get(hf)) if (s.Cave < 0) keep.Add((s.At, Runestones.Model.RuneStone.Clear + 2f));
            keep.RemoveAll(k => (k.C - gate).Length > Far + 40f);
            CarriageYard best = null;
            float bestScore = float.MaxValue;
            foreach (var road in WorldLayout.Roads)
                for (int i = 0; i + 1 < road.Points.Count; i++)
                {
                    P2 a = road.Points[i], b = road.Points[i + 1];
                    if (WorldLayout.SegDist(gate, a, b, out _) > Far || road.Width < 4f) continue;
                    var d = (b - a).Normalized;
                    float len = (b - a).Length;
                    for (float t = 0f; t <= len; t += 2f)
                        foreach (int side in new[] { -1, 1 })
                        {
                            var away = d.Right * side;
                            var at = a + d * t + away * (road.Width * 0.5f + 0.8f + Front);
                            float score = (at - gate).Length;
                            if (score >= MathF.Min(bestScore, Far)) continue;
                            // (z away from the road: the yaw whose +z is that way)
                            var y = new CarriageYard { At = at, Yaw = MathF.Atan2(away.X, away.Z) };
                            float rough = y.Rough(hf, keep, bestScore - score);
                            if (float.IsNaN(rough) || score + rough * 25f >= bestScore) continue;
                            bestScore = score + rough * 25f;
                            y.Ground = Boats.Model.Moorings.Ground(hf, at.X, at.Z);
                            best = y;
                        }
                }
            return best;
        }

        /// <summary>How uneven the ground is under it (highest less lowest), or NaN: something is in the way.</summary>
        float Rough(Heightfield hf, List<(P2 C, float R)> keep, float most)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (float x = -HalfW; x <= HalfW + 0.01f; x += 1.9f)
                for (float z = -Front; z <= Back + 0.01f; z += 1.84f)
                {
                    var p = ToWorld(new P2(x, z));
                    if (WorldLayout.RoadEdgeDist(p) < 0.5f || WorldLayout.RiverEdgeDist(p) < 5f || WorldLayout.RailDist(p) < 9f || WorldLayout.PlazaEdgeDist(p, out _) < 6f) return float.NaN;
                    if (!WorldLayout.Inside(p.X, p.Z, 60f) || WorldLayout.FieldAt(p, 2f) != null || WorldLayout.SiteAt(p, 2f) != null) return float.NaN;
                    if (MathF.Abs((p - WorldLayout.RanchCenter).Length) < WorldLayout.RanchRadius + 3f) return float.NaN;
                    foreach (var l in WorldLayout.LotsAt(p)) if (!l.Custom && WorldLayout.LotDist(p, l) < 2.5f) return float.NaN;
                    if (Boats.Model.Moorings.Depth(hf, p.X, p.Z) > 0f) return float.NaN;
                    float h = Boats.Model.Moorings.Ground(hf, p.X, p.Z);
                    lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                    if (hi - lo > 1.3f || (hi - lo) * 25f > most) return float.NaN;
                }
            foreach (var (c, r) in keep) if (Near(c, r)) return float.NaN;
            return hi - lo;
        }

        /// <summary>What is wrong with it (for the tests).</summary>
        public static IEnumerable<string> Problems(Heightfield hf)
        {
            if (Get(hf) is not { } y) { yield return "no room for the cartwright's yard"; yield break; }
            if ((y.At - new P2(WorldLayout.RanchCenter.X, 1f)).Length > 200f) yield return $"the yard is far from the ranch ({y.At.X:0}, {y.At.Z:0})";
            foreach (var l in WorldLayout.Lots) if (y.Footprints().Any(f => WorldLayout.LotDist(f.C, l) < f.R - 1f)) yield return $"the yard stands on {l.Name}";
            foreach (var b in Bays)
            {
                var p = y.ToWorld(b); var road = y.ToWorld(new P2(b.X, -Front - 3f));
                if (WorldLayout.RoadEdgeDist(road) > 0f) yield return $"a bay at ({p.X:0}, {p.Z:0}) does not look at the road";
            }
            foreach (var s in Runestones.Model.RuneStones.Get(hf)) if (s.Cave < 0 && y.Near(s.At, 1f)) yield return "a rune stone stands in the yard";
            foreach (var r in WorldLayout.Rivers) for (int i = 0; i + 1 < r.Points.Count; i++) if (WorldLayout.SegDist(y.At, r.Points[i], r.Points[i + 1], out _) < 11f) { yield return "a river runs through the yard"; break; }
        }
    }
}
