// Where the traders' wagons stand (engine-free): from the seed and the generated ground, so in the same place in every
// game of a world. The grocer stands on the plaza of the snowy town nearest Hearthwick (a seed without one: by the cable
// car's valley station, which always lies in the snow), the jeweller on the plaza of the green town farthest from the
// harbour: so there is always a way to go between where things are found and where they are wanted.
//
// On a plaza the wagon stands near the rim with its counter to the middle, off the streets, the villagers' walking lines
// and what WorldDressing puts there. The world plan (and through it the plants) keeps off its Footprints, the player's
// plots off its Clear circle.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Bags;
using Hearthwick.CableCar;
using Hearthwick.World;

namespace Hearthwick.Trade.Model
{
    public sealed class TraderSpot
    {
        /// <summary>The wagon's frame: x along its length, its counter toward -z. Half its length and depth (wheels and
        /// canvas in), how far the shafts stick out at +x, where the trader stands and where one stands to trade.</summary>
        public const float HalfL = 1.4f, Front = 0.75f, Back = 0.75f, Shafts = 2.35f;
        public static readonly P2 Keeper = new(1.72f, -0.95f), Customer = new(0.55f, -2.1f);
        /// <summary>Nothing of the player's within this of the middle.</summary>
        public const float Clear = 7f;

        public Trader Trader;
        public P2 At;
        /// <summary>The ground in the middle, and the way the counter looks (yaw y faces (-sin y, -cos y)).</summary>
        public float Ground, Yaw;
        /// <summary>The town whose plaza it stands on, or null: by the cable car.</summary>
        public Town Town;
        /// <summary>How much room there is round it (metres to the nearest thing, for the tests).</summary>
        public float Room;

        /// <summary>A point of the wagon's frame in the world.</summary>
        public P2 ToWorld(P2 p) => Place(At, Yaw, p);
        internal static P2 Place(P2 at, float yaw, P2 p)
        {
            float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
            return new P2(at.X + p.X * c + p.Z * s, at.Z - p.X * s + p.Z * c);
        }

        /// <summary>Circles over it and the room in front of it.</summary>
        public IEnumerable<(P2 C, float R)> Footprints()
        {
            yield return (ToWorld(new P2(-0.75f, 0f)), 1.15f);
            yield return (ToWorld(new P2(0.75f, 0f)), 1.15f);
            yield return (ToWorld(new P2(1.9f, 0f)), 0.7f);
            yield return (ToWorld(new P2(0f, -1.9f)), 1.3f);
            yield return (ToWorld(Keeper), 0.6f);
        }
    }

    public static class TraderSpots
    {
        static List<TraderSpot> cached;
        static int cachedSeed = int.MinValue;

        /// <summary>The traders of the world being played (looked for once per world).</summary>
        public static List<TraderSpot> Get(Heightfield hf)
        {
            if (cached != null && cachedSeed == WorldLayout.Seed) return cached;
            cached = Find(hf);
            cachedSeed = WorldLayout.Seed;
            return cached;
        }

        public static List<TraderSpot> Find(Heightfield hf)
        {
            var list = new List<TraderSpot>();
            void Add(string id, TraderSpot s) { if (s != null) { s.Trader = Market.Traders.Get(id); list.Add(s); } }
            TraderSpot grocer = null;
            foreach (var t in WorldLayout.Towns.Where(t => WorldLayout.Snowy(t)).OrderBy(t => t.Center.Length)) if ((grocer = Plaza(hf, t)) != null) break;
            Add(Market.Grocer, grocer ?? ByCable(hf));
            var port = WorldLayout.Towns.FirstOrDefault(t => t.Port)?.Center ?? new P2(0f, WorldLayout.CoastBase);
            foreach (var t in WorldLayout.Towns.Where(t => !t.Authored && !t.Port && !WorldLayout.Snowy(t)).OrderByDescending(t => (t.Center - port).Length))
                if (Plaza(hf, t) is TraderSpot j) { Add(Market.Jeweller, j); break; }
            return list;
        }

        /// <summary>The points of a wagon that must stand clear: it, its shafts, who keeps it and who comes to it.</summary>
        static readonly P2[] Outline =
        {
            new(-TraderSpot.HalfL, -TraderSpot.Front), new(0f, -TraderSpot.Front), new(TraderSpot.HalfL, -TraderSpot.Front),
            new(-TraderSpot.HalfL, TraderSpot.Back), new(0f, TraderSpot.Back), new(TraderSpot.HalfL, TraderSpot.Back), new(TraderSpot.Shafts, 0f), TraderSpot.Keeper,
        };

        /// <summary>How level the ground under a wagon is (highest less lowest), or NaN: there is water.</summary>
        static float Uneven(Heightfield hf, P2 at, float yaw)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var q in Outline.Append(TraderSpot.Customer))
            {
                var p = TraderSpot.Place(at, yaw, q);
                if (Boats.Model.Moorings.Depth(hf, p.X, p.Z) > 0f) return float.NaN;
                float h = Boats.Model.Moorings.Ground(hf, p.X, p.Z);
                lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
            }
            return hi - lo;
        }

        static TraderSpot Make(Heightfield hf, P2 at, float yaw, Town t, float room) =>
            new() { At = at, Yaw = yaw, Town = t, Ground = Boats.Model.Moorings.Ground(hf, at.X, at.Z), Room = room };

        /// <summary>The place on a plaza with the most room round it, or null: there is none.</summary>
        static TraderSpot Plaza(Heightfield hf, Town t)
        {
            var lines = WalkLines.Of(t);
            float R = t.PlazaRadius;
            // what stands there already (World/WorldDressing.TownPlaza, WorldPlan.GeneratedTowns)
            var fixd = new List<(P2 C, float R)> { (default, 1.6f), (new P2(R - 2.4f, -1.6f), 0.5f), (new P2(3.4f, 3.4f), 1.1f), (new P2(-3.4f, -3.4f), 1.1f) };
            for (int k = 0; k < 4; k++)
            {
                float a = MathF.PI * (0.25f + 0.5f * k);
                P2 D(float b) => new(MathF.Cos(b), MathF.Sin(b));
                fixd.Add((D(a) * (R - 1.4f), 0.4f));
                fixd.Add((D(a) * (R - 4.6f), 1.5f));
                fixd.Add((D(a + 0.35f) * (R + 0.6f), 0.9f));
            }
            TraderSpot best = null;
            float bestScore = 0f;
            for (float r = R - 2.4f; r <= R + 1.6f; r += 0.4f)
                for (int deg = 0; deg < 360; deg += 4)
                {
                    float a = deg * MathF.PI / 180f;
                    var d = new P2(MathF.Cos(a), MathF.Sin(a));
                    var at = t.Center + d * r;
                    float yaw = MathF.Atan2(d.X, d.Z);   // (the counter to the middle)
                    // (at the rim rather than out on the square)
                    float room = 2f - 0.15f * MathF.Abs(r - (R - 1f));
                    foreach (var q in Outline)
                    {
                        var p = TraderSpot.Place(at, yaw, q);
                        foreach (var (c, cr) in fixd) room = MathF.Min(room, (p - t.Center - c).Length - cr);
                        room = MathF.Min(room, WorldLayout.RoadEdgeDist(p) - 0.1f);
                        foreach (var (l0, l1) in lines) room = MathF.Min(room, WorldLayout.SegDist(p, l0, l1, out _) - 0.5f);
                        foreach (var l in WorldLayout.LotsAt(p)) if (!l.Custom) room = MathF.Min(room, WorldLayout.LotDist(p, l) - 0.8f);
                        if (room <= bestScore) break;
                    }
                    if (room <= bestScore || !(Uneven(hf, at, yaw) < 0.45f)) continue;
                    best = Make(hf, at, yaw, t, room);
                    bestScore = room;
                }
            return bestScore > 0.15f ? best : null;
        }

        /// <summary>By the cable car's valley station, beside the lane that leads to it.</summary>
        static TraderSpot ByCable(Heightfield hf)
        {
            if (CableLine.Get(hf) is not CableLine line) return null;
            var foot = line.Approach.Count > 0 ? line.Approach[0] : line.Bottom;
            TraderSpot best = null;
            float bestScore = float.MaxValue;
            for (float r = 5f; r <= 30f; r += 1f)
                for (int deg = 0; deg < 360; deg += 10)
                {
                    float a = deg * MathF.PI / 180f;
                    var at = foot + new P2(MathF.Cos(a), MathF.Sin(a)) * r;
                    if (!WorldLayout.Inside(at.X, at.Z, 60f) || WorldLayout.Into(at.X, at.Z) > -8f || WorldLayout.Snow(at.X, at.Z) < 0.8f || WorldLayout.Storm(at.X, at.Z) > 0f) continue;
                    if (WorldLayout.RoadEdgeDist(at) < 3f || WorldLayout.RiverEdgeDist(at) < 6f || WorldLayout.RailDist(at) < 8f) continue;
                    if (WorldLayout.LotsAt(at).Any(l => !l.Custom && WorldLayout.LotDist(at, l) < 4f)) continue;
                    if (line.Footprints().Any(f => (f.C - at).Length < f.R + 3f)) continue;
                    // (off the lane, and not under the ropes)
                    bool onLane = false;
                    for (int i = 0; i + 1 < line.Approach.Count; i++) onLane |= WorldLayout.SegDist(at, line.Approach[i], line.Approach[i + 1], out _) < 4.5f;
                    if (onLane || WorldLayout.SegDist(at, line.Bottom, line.Top, out _) < 6f) continue;
                    var to = foot - at;
                    float yaw = MathF.Atan2(-to.X, -to.Z), rough = Uneven(hf, at, yaw);
                    if (!(rough < 0.9f)) continue;
                    float score = r + rough * 22f;
                    if (score >= bestScore) continue;
                    best = Make(hf, at, yaw, null, 2f);
                    bestScore = score;
                }
            return best;
        }
    }
}
