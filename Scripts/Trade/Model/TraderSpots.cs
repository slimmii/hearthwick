// Where the traders' wagons stand (engine-free): from the seed and the generated ground, so in the same place in every
// game of a world. The grocer stands on the plaza of the snowy town nearest Hearthwick (a seed without one: by the cable
// car's valley station, which always lies in the snow), the jeweller on the plaza of the green town farthest from the
// harbour, the ship's merchant on the harbour town's, the innkeeper in Hearthwick before the tavern (or wherever there is
// most room near the plaza), the apothecary in another green town than the jeweller (a seed without one: beside the
// jeweller). So there is always a way to go between where things are found and where they are wanted.
//
// On a plaza the wagon stands near the rim with its counter to the middle, off the streets, the villagers' walking lines
// and what WorldDressing puts there. The world plan (and through it the plants) keeps off its Footprints, the player's
// plots off its Clear circle. The town shops (Friends/Model/Shops.cs) are laid out the same way, after the wagons.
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
            var harbour = WorldLayout.Towns.FirstOrDefault(t => t.Port);
            if (harbour != null) Add(Market.Merchant, Plaza(hf, harbour));
            Add(Market.Innkeeper, Home(hf));
            // (the jeweller's town last, then the harbour's)
            var green = WorldLayout.Towns.Where(t => !t.Authored && !WorldLayout.Snowy(t));
            foreach (var t in green.OrderBy(t => t.Port ? 2 : list.Any(s => s.Town == t) ? 1 : 0).ThenByDescending(t => t.Center.Length))
                if (Plaza(hf, t, list) is TraderSpot a) { Add(Market.Apothecary, a); break; }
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

        /// <summary>In Hearthwick: along the King's Road on the tavern's side, its counter to the road, as near the tavern's
        /// door as there is room.</summary>
        static TraderSpot Home(Heightfield hf) => Along(hf, "tavern");

        /// <summary>What stands on and round Hearthwick's plaza already (World/WorldDressing.Plaza, the plaza's corners of
        /// WorldPlan.Places), in the world.</summary>
        internal static readonly (P2 C, float R)[] HomeFixtures =
        {
            (default, 1.6f), (new(-7.5f, 6.5f), 1.7f), (new(-9.5f, 3.6f), 0.6f), (new(-9f, 2.2f), 0.6f), (new(6.5f, 6.5f), 1.4f), (new(-6.5f, -6.5f), 1.4f), (new(6.8f, -6.5f), 1.4f),
            (new(-8.4f, 10.4f), 2.4f), (new(8.4f, 10.4f), 1.2f), (new(-8.4f, -10.2f), 2.2f), (new(8.2f, -10.4f), 1.2f), (new(10.8f, 5.6f), 1f), (new(-12.4f, -3.6f), 0.6f), (new(9.6f, -2.2f), 0.5f),
        };

        /// <summary>In Hearthwick: along the King's Road, its counter to the road, as near the door of a lot as there is
        /// room, clear of what stands there already (also: circles in the world, as Footprints).</summary>
        internal static TraderSpot Along(Heightfield hf, string lot, IEnumerable<(P2 C, float R)> also = null)
        {
            var t = WorldLayout.Hearthwick;
            var inn = WorldLayout.FindLot(lot);
            if (inn == null) return null;
            var door = WalkLines.FrontOf(inn, 2.5f);
            var lines = WalkLines.Of(t);
            var fixd = new List<(P2 C, float R)>(HomeFixtures);
            foreach (var l in RoadLamps.Spots()) fixd.Add((l, 0.5f));
            if (also != null) foreach (var (c, r) in also) if ((c - door).Length < 60f) fixd.Add((c, r + 0.6f));
            TraderSpot best = null;
            float bestScore = float.MinValue;
            for (int side = 0; side < 2; side++)
                for (float x = -46f; x <= 46f; x += 0.5f)
                    for (float z = 3.6f; z <= 10f; z += 0.4f)
                    {
                        // (the counter to the road: south of it toward -z, north of it toward +z)
                        var at = new P2(x, side == 0 ? z : -z);
                        float yaw = side == 0 ? 0f : MathF.PI, room = RoomAt(at, yaw, default, fixd, lines);
                        if (room < 0.2f || !(Uneven(hf, at, yaw) < 0.45f)) continue;
                        float score = MathF.Min(room, 1.2f) * 4f - (at - door).Length * 0.5f;
                        if (score <= bestScore) continue;
                        best = Make(hf, at, yaw, t, room);
                        bestScore = score;
                    }
            return best;
        }

        /// <summary>How much room a wagon has here: to the things at `fixd` (round `c`), the roads, the villagers' lines and
        /// the lots (not above `most`).</summary>
        static float RoomAt(P2 at, float yaw, P2 c, List<(P2 C, float R)> fixd, List<(P2 A, P2 B)> lines, float most = 2f, float enough = 0f)
        {
            float room = most;
            foreach (var q in Outline)
            {
                var p = TraderSpot.Place(at, yaw, q);
                foreach (var (o, r) in fixd) room = MathF.Min(room, (p - c - o).Length - r);
                room = MathF.Min(room, WorldLayout.RoadEdgeDist(p) - 0.1f);
                foreach (var (l0, l1) in lines) room = MathF.Min(room, WorldLayout.SegDist(p, l0, l1, out _) - 0.5f);
                foreach (var l in WorldLayout.LotsAt(p)) if (!l.Custom) room = MathF.Min(room, WorldLayout.LotDist(p, l) - 0.8f);
                if (room <= enough) break;
            }
            return room;
        }

        /// <summary>The place on a plaza with the most room round it, clear of the wagons that stand there already, or null:
        /// there is none.</summary>
        static TraderSpot Plaza(Heightfield hf, Town t, List<TraderSpot> there = null) =>
            Plaza(hf, t, there?.Where(o => o.Town == t).SelectMany(o => o.Footprints()));

        /// <summary>The place on a plaza with the most room round it, clear of what stands there already (circles in the
        /// world, as Footprints), or null.</summary>
        internal static TraderSpot Plaza(Heightfield hf, Town t, IEnumerable<(P2 C, float R)> also)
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
            // (room in front of each as well)
            if (also != null) foreach (var (c, cr) in also) if ((c - t.Center).Length < R + 12f) fixd.Add((c - t.Center, cr + 0.6f));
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
                    float room = RoomAt(at, yaw, t.Center, fixd, lines, 2f - 0.15f * MathF.Abs(r - (R - 1f)), bestScore);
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
