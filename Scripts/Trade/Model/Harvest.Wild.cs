// What is found outside the fields' vegetable rows, the orchard and the harbour (Harvest.cs: the rest, and what a day is):
//   beans, lavender        in the fields that grow them, ripe ones between the rows
//   honey                  crocks beside the beehives
//   blackberries           on bramble bushes at the woods' edges along the roads round Hearthwick
//   chanterelles           in the woods round Hearthwick, off the roads
//   winterberries          on bare bushes in the snow round the grocer of the north
//   cockles                on the beach either side of the harbour, just above the waves
//   black pearls           in great clams on the deep sea floor (only a mermaid gets them open)
//   glow crystals          on the floor of the caves' rooms (not the bears' den; some beyond the chasms)
//   edelweiss              on the summits (not the one the cable car goes to) and the goats' ledges
// Every kind has its places, which belong to the world and stay (Places: looked for once, on the generated ground); the
// day picks some of them, more when more play. So a bush stands where it stands, and bears today or not.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Bags;
using Hearthwick.Boats.Model;
using Hearthwick.CableCar;
using Hearthwick.Caves;
using Hearthwick.Runestones.Model;
using Hearthwick.SeaLife.Model;
using Hearthwick.Shack.Model;
using Hearthwick.World;

namespace Hearthwick.Trade.Model
{
    /// <summary>A bush that berries grow on: it stands there for good.</summary>
    public sealed record Bush(string Item, P2 At, float Yaw, float Scale)
    {
        /// <summary>How far from its middle, and how high, its sprays of berries hang.</summary>
        public float Out => OutOf(Item, Scale);
        public static float OutOf(string item, float scale) => (item == BagItems.Winterberry ? 0.2f : 0.7f) * scale;
        /// <summary>The bush a spray of berries hangs on.</summary>
        public static P2 Of(Find f) => f.At - new P2(-MathF.Sin(f.Yaw), -MathF.Cos(f.Yaw)) * OutOf(f.Item, f.Scale);
        public float Up => (Item == BagItems.Winterberry ? 0.76f : 0.48f) * Scale;
    }

    public static partial class Harvest
    {
        /// <summary>For one player: the crops in the first field that grows them and in every other one, the crocks of honey;
        /// the bushes with berries, the rings of mushrooms, the patches of cockles; the clams, the crystals' rooms, the tufts'
        /// ledges. And how many there are to each.</summary>
        public const int FirstField = 12, OtherField = 5, Crocks = 6, Brambles = 5, Hollies = 5, Rings = 5, Patches = 5, Clams = 3, Rooms = 4, Ledges = 3;
        public const int PerBush = 3, PerRing = 3, PerPatch = 3, PerRoom = 2, PerLedge = 2, PerHive = 5;
        /// <summary>How far round Hearthwick the brambles and the mushrooms are looked for, round the grocer the winterberries,
        /// along the beach from the harbour the cockles and the clams.</summary>
        public const float ByBramble = 480f, ByWood = 560f, ByHolly = 420f, BySand = 400f, ByDeep = 640f;
        /// <summary>How deep the great clams lie.</summary>
        public const float ClamMin = 24f, ClamMax = 52f;

        /// <summary>Hearthwick's hives (WorldPlan.Places.cs: its two groups of three), for whoever has no world plan.</summary>
        public static readonly P2[] VillageHives = { new(75f, -22.2f), new(75.15f, -21f), new(75f, -19.8f), new(54.8f, 37f), new(56f, 37.15f), new(57.2f, 37f) };

        static void Wild(Heightfield hf, int day, Func<float, float, bool> blocked, IReadOnlyList<P2> hives, List<Find> list)
        {
            Rows(hf, day, "beans", BagItems.Beans, 1.5f, 2000, blocked, list);
            Rows(hf, day, "lavender", BagItems.Lavender, 1.1f, 3000, blocked, list);
            Honey(hf, day, hives, list);
            Berries(hf, day, BagItems.Blackberry, Brambles, 11, list);
            Berries(hf, day, BagItems.Winterberry, Hollies, 12, list);
            bool Dry(P2 p) => Moorings.Depth(hf, p.X, p.Z) <= 0f && Slope(hf, p) <= MaxSlope + 4f;
            bool Free(P2 p) => Dry(p) && blocked?.Invoke(p.X, p.Z) != true;
            Scatter(Places(hf).Woods, day, 13, FindKind.Mushroom, BagItems.Mushroom, "wood", Rings, PerRing, 0.5f, 1.6f, Free, list);
            Scatter(Places(hf).Sand, day, 14, FindKind.Shell, BagItems.Cockle, "beach", Patches, PerPatch, 0.5f, 1.5f, Dry, list);
            Scatter(Places(hf).Deep, day, 15, FindKind.Clam, BagItems.BlackPearl, "deep", Clams, 1, 0f, 0f, p => true, list);
            Crystals(hf, day, list);
            Edelweiss(hf, day, list);
        }

        /// <summary>How steep it is here, round about as well as right under one's feet.</summary>
        static float Slope(Heightfield hf, P2 p) => MathF.Max(Moorings.Steep(hf, p.X, p.Z), hf.Steepness(p.X, p.Z));

        /// <summary>No mist of the world's end here nor `r` round about.</summary>
        static bool Clear(P2 p, float r)
        {
            for (int k = 0; k < 8; k++) if (WorldLayout.ShoreStorm(p.X + MathF.Cos(k * 0.785f) * r, p.Z + MathF.Sin(k * 0.785f) * r) > 0f) return false;
            return WorldLayout.ShoreStorm(p.X, p.Z) <= 0f;
        }

        static List<T> Shuffled<T>(IEnumerable<T> of, Random rnd)
        {
            var l = new List<T>(of);
            for (int i = l.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }
            return l;
        }

        // ---- a day's finds

        /// <summary>The ripe ones between the rows of every green field of a crop.</summary>
        static void Rows(Heightfield hf, int day, string crop, string item, float gap, int dice, Func<float, float, bool> blocked, List<Find> list)
        {
            bool first = true;
            for (int i = 0; i < WorldLayout.Fields.Count; i++)
            {
                var f = WorldLayout.Fields[i];
                if (f.Crop != crop || WorldLayout.Snowy(f.Center)) continue;
                int n = first ? FirstField : OtherField, most = For(n, MaxPlayers), k = 0, rows = (int)(f.D / gap);
                first = false;
                var rnd = Dice(day, dice + i);
                var spots = new List<P2>();
                for (int tries = 0; k < most && tries < 1500; tries++)
                {
                    float lz = -f.D * 0.5f + gap * (1f + rnd.Next(Math.Max(1, rows - 1)));
                    var l = new P2(((float)rnd.NextDouble() - 0.5f) * (f.W - 2.4f), lz);
                    float yaw = (float)rnd.NextDouble() * MathF.Tau, scale = 0.92f + 0.2f * (float)rnd.NextDouble();
                    if (MathF.Abs(lz) > f.D * 0.5f - 0.9f || spots.Any(q => (q - l).Length < 1.5f)) continue;
                    var p = WorldLayout.FieldWorld(l, f);
                    if (Moorings.Depth(hf, p.X, p.Z) > 0f || Slope(hf, p) > MaxSlope || blocked?.Invoke(p.X, p.Z) == true) continue;
                    spots.Add(l);
                    list.Add(new Find { Kind = FindKind.Crop, Item = item, Group = f.Id, At = p, Yaw = yaw, Scale = scale, Players = From(k++, n) });
                }
            }
        }

        static void Honey(Heightfield hf, int day, IReadOnlyList<P2> hives, List<Find> list)
        {
            var rnd = Dice(day, 10);
            var all = Shuffled(hives.Where(h => !WorldLayout.Snowy(h)), rnd);
            int most = Math.Min(For(Crocks, MaxPlayers), all.Count * PerHive), k = 0;
            var spots = new List<P2>();
            for (int round = 0; round < PerHive; round++)
                foreach (var h in all)
                {
                    if (k >= most) return;
                    for (int tries = 0; tries < 24; tries++)
                    {
                        float a = (float)rnd.NextDouble() * MathF.Tau;
                        var p = h + new P2(MathF.Cos(a), MathF.Sin(a)) * (0.62f + 0.12f * (float)rnd.NextDouble());
                        if (hives.Any(o => (o - p).Length < 0.55f) || spots.Any(o => (o - p).Length < 0.42f) || Moorings.Depth(hf, p.X, p.Z) > 0f) continue;
                        spots.Add(p);
                        list.Add(new Find { Kind = FindKind.Honey, Item = BagItems.Honey, Group = "hives", At = p, Yaw = (float)rnd.NextDouble() * MathF.Tau, Players = From(k++, Crocks) });
                        break;
                    }
                }
        }

        static void Berries(Heightfield hf, int day, string item, int n, int dice, List<Find> list)
        {
            var rnd = Dice(day, dice);
            var all = Shuffled(Places(hf).Bushes.Where(b => b.Item == item), rnd);
            int most = Math.Min(For(n, MaxPlayers), all.Count);
            for (int i = 0; i < most; i++)
            {
                var b = all[i];
                float turn = (float)rnd.NextDouble() * MathF.Tau;
                for (int k = 0; k < PerBush; k++)
                {
                    float a = turn + (k + 0.25f * (float)rnd.NextDouble()) * MathF.Tau / PerBush;
                    var d = new P2(MathF.Cos(a), MathF.Sin(a));
                    // (looking out from the bush)
                    list.Add(new Find { Kind = FindKind.Berry, Item = item, Group = "bush" + i, At = b.At + d * b.Out, Up = b.Up, Yaw = MathF.Atan2(-d.X, -d.Z), Scale = b.Scale, Players = From(i, n) });
                }
            }
        }

        /// <summary>`per` of a thing round each of the day's places.</summary>
        static void Scatter(List<P2> places, int day, int dice, FindKind kind, string item, string group, int n, int per, float near, float far, Func<P2, bool> fits, List<Find> list)
        {
            var rnd = Dice(day, dice);
            var all = Shuffled(places, rnd);
            int most = Math.Min(For(n, MaxPlayers), all.Count);
            for (int i = 0; i < most; i++) Round(all[i], rnd, kind, item, group + i, From(i, n), per, near, far, fits, list);
        }

        static void Round(P2 c, Random rnd, FindKind kind, string item, string group, int players, int per, float near, float far, Func<P2, bool> fits, List<Find> list)
        {
            var spots = new List<P2>();
            for (int tries = 0; spots.Count < per && tries < 60; tries++)
            {
                float a = (float)rnd.NextDouble() * MathF.Tau, r = near + (far - near) * (float)rnd.NextDouble(), yaw = (float)rnd.NextDouble() * MathF.Tau, s = 0.92f + 0.2f * (float)rnd.NextDouble();
                var p = c + new P2(MathF.Cos(a), MathF.Sin(a)) * r;
                // (the place itself is fine: if nothing round it is, they stand close)
                if (tries >= 45) p = c + (p - c) * (tries < 57 ? 0.35f : 0.2f);
                if (spots.Any(q => (q - p).Length < (tries < 45 ? 0.75f : 0.3f)) || tries < 57 && !fits(p)) continue;
                spots.Add(p);
                list.Add(new Find { Kind = kind, Item = item, Group = group, At = p, Yaw = yaw, Scale = s, Players = players });
            }
        }

        static void Crystals(Heightfield hf, int day, List<Find> list)
        {
            var rnd = Dice(day, 16);
            var caves = CaveLayout.Get(hf).Caves;
            var all = new List<(Cave C, CaveRoom R)>();
            // (a room of every cave before a second one of any)
            foreach (var rooms in caves.Select(c => Shuffled(c.Rooms.Where(r => r.Index != c.Den && r.Kind is RoomKind.Hall or RoomKind.Grotto or RoomKind.Pool or RoomKind.Hoard), rnd).Select((r, i) => (c, r, i))))
                foreach (var (c, r, i) in rooms) all.Add((c, r));
            all = Shuffled(all, rnd).GroupBy(x => x.C).SelectMany(g => g.Select((x, i) => (x, i))).OrderBy(t => t.i).Select(t => t.x).ToList();
            int rank = 0, most = For(Rooms, MaxPlayers);
            // (once round again when there are more players than rooms)
            for (int round = 0; round < 3 && rank < most; round++)
                foreach (var (c, r) in all)
                {
                    if (rank >= most) break;
                    int put = 0;
                    for (int tries = 0; put < PerRoom && tries < 80; tries++)
                    {
                        float a = (float)rnd.NextDouble() * MathF.Tau, t = 0.42f + 0.3f * (float)rnd.NextDouble();
                        var p = r.World(MathF.Cos(a) * r.RU * t, MathF.Sin(a) * r.RV * t);
                        if (r.Kind == RoomKind.Hoard && (p - r.At).Length < 1.9f) continue;                    // (the great cluster in its middle)
                        float y = c.FloorAt(p.X, p.Z, r.Floor);
                        if (float.IsNaN(y) || MathF.Abs(y - r.Floor) > 0.8f || c.PitAt(p.X, p.Z, 1.5f) != null || !c.Holds(p.X, y + 1.2f, p.Z, -0.5f)) continue;
                        if (list.Any(f => f.Kind == FindKind.Crystal && (f.At - p).Length < 1.6f) || RuneStones.Blocks(hf, p, 0.9f) || c.Dripstone.Blocks(p.X, p.Z, 0.45f)) continue;   // (nor at a rune stone, nor in the dripstone)
                        list.Add(new Find
                        {
                            Kind = FindKind.Crystal, Item = BagItems.GlowCrystal, Group = c.Name, At = p, Floor = y, Yaw = (float)rnd.NextDouble() * MathF.Tau,
                            Scale = 0.92f + 0.2f * (float)rnd.NextDouble(), Players = From(rank, Rooms),
                        });
                        put++;
                    }
                    if (put > 0) rank++;
                }
        }

        static void Edelweiss(Heightfield hf, int day, List<Find> list)
        {
            var rnd = Dice(day, 17);
            // two summits first (one sees those from afar), then the ledges and the other summits
            var tops = Shuffled(Places(hf).Summits, rnd);
            // (a ledge the sled run was dug through is none any more)
            var all = tops.Take(2).Concat(Shuffled(Places(hf).Ledges.Concat(tops.Skip(2)), rnd)).Where(p => !Sledding.Model.SledRun.Blocks(p, 46f) || Slope(hf, p) < 24f).ToList();
            int most = Math.Min(For(Ledges, MaxPlayers), all.Count);
            for (int i = 0; i < most; i++)
                Round(all[i], rnd, FindKind.Flower, BagItems.Edelweiss, "heights" + i, From(i, Ledges), PerLedge, 1.7f, 4f, p => Slope(hf, p) < 30f && !RuneStones.Blocks(hf, p, 0.8f), list);
        }

        // ---- the places, which are the world's

        public sealed class Grounds
        {
            public List<Bush> Bushes = new();
            public List<P2> Woods, Sand, Deep, Summits, Ledges;
        }

        static Grounds grounds;
        static int groundsSeed = int.MinValue;

        /// <summary>Every place things may be found in the world being played (looked for once per world).</summary>
        public static Grounds Places(Heightfield hf)
        {
            if (grounds != null && groundsSeed == WorldLayout.Seed) return grounds;
            grounds = FindPlaces(hf);
            groundsSeed = WorldLayout.Seed;
            return grounds;
        }

        /// <summary>Of the places that fit, as many as stay so far apart (in an order of the seed's).</summary>
        static List<P2> Spread(List<P2> fit, int dice, float apart)
        {
            var o = new List<P2>();
            foreach (var p in Shuffled(fit, new Random(WorldLayout.Seed * 7919 + dice))) if (o.All(q => (q - p).Length >= apart)) o.Add(p);
            return o;
        }

        static Grounds FindPlaces(Heightfield hf)
        {
            var g = new Grounds();
            var cable = CableLine.Get(hf);
            var traders = TraderSpots.Get(hf);
            // open ground to grow on: dry, fairly level, off everything that is laid out
            bool Open(P2 p, float room)
            {
                if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 20f) || WorldLayout.ShoreStorm(p.X, p.Z) > 0f || WorldLayout.InMountains(p) || WorldLayout.Hold?.Near(p.X, p.Z) == true) return false;
                if (WorldLayout.RoadEdgeDist(p) < room || WorldLayout.PlazaEdgeDist(p, out _) < 3f || WorldLayout.RiverEdgeDist(p) < room + 2f || WorldLayout.RailDist(p) < 6f) return false;
                if (WorldLayout.LotsAt(p).Any(l => !l.Custom && WorldLayout.LotDist(p, l) < room + 2f) || WorldLayout.FieldAt(p, room + 1f) != null) return false;
                if (WorldLayout.Sites.Any(s => (s.Center - p).Length < s.Radius + 2f) || (WorldLayout.RanchCenter - p).Length < WorldLayout.RanchRadius + 4f) return false;
                for (int k = 0; k < 5; k++)
                {
                    var q = k == 0 ? p : p + new P2(MathF.Cos(k * MathF.PI * 0.5f), MathF.Sin(k * MathF.PI * 0.5f)) * 1.4f;
                    if (Moorings.Depth(hf, q.X, q.Z) > 0f || Slope(hf, q) > (k == 0 ? 18f : 26f)) return false;
                }
                if (cable?.Blocks(p, 2f) == true) return false;
                return traders.All(t => (t.At - p).Length > TraderSpot.Clear);
            }
            // (asked last, so that what is off the run lies where it did in a world without one)
            static bool Beside(P2 p) => !Sledding.Model.SledRun.Blocks(p, 2f);
            List<P2> Grid(P2 c, float reach, float cell, Func<P2, bool> fits)
            {
                var o = new List<P2>();
                for (float z = c.Z - reach; z <= c.Z + reach; z += cell)
                    for (float x = c.X - reach; x <= c.X + reach; x += cell)
                    {
                        // (off the grid's lines, a little)
                        var p = new P2(x + cell * 0.7f * (Hash(x, z, 1) - 0.5f), z + cell * 0.7f * (Hash(x, z, 2) - 0.5f));
                        if ((p - c).Length <= reach && fits(p)) o.Add(p);
                    }
                return o;
            }
            void Grow(string item, IEnumerable<P2> at)
            {
                foreach (var p in at) g.Bushes.Add(new Bush(item, p, Hash(p.X, p.Z, 3) * MathF.Tau, 0.9f + 0.25f * Hash(p.X, p.Z, 4)));
            }

            // brambles: at the woods' edges, seen from a road
            Grow(BagItems.Blackberry, Spread(Grid(default, ByBramble, 7f, p =>
                WorldLayout.RoadEdgeDist(p) < 26f && WorldLayout.Snow(p.X, p.Z) <= 0f && World.Woods.At(p.X, p.Z) is > 0.06f and < 0.75f && Open(p, 2.5f)), 9101, 26f).Where(Beside).Take(60));
            g.Woods = Spread(Grid(default, ByWood, 9f, p =>
                WorldLayout.RoadEdgeDist(p) > 9f && WorldLayout.Snow(p.X, p.Z) <= 0f && World.Woods.At(p.X, p.Z) > 0.55f && Open(p, 4f)), 9102, 24f).Where(Beside).Take(90).ToList();
            var north = traders.FirstOrDefault(t => t.Trader.Id == Market.Grocer)?.At ?? new P2(0f, -800f);
            // (a grocer by the cable car has no roads round, nor much snow but on the way up)
            List<P2> Holly(float reach, float road, float snow) => Spread(Grid(north, reach, 9f, p =>
                WorldLayout.Snow(p.X, p.Z) > snow && (p - north).Length > 45f && WorldLayout.RoadEdgeDist(p) < road && Open(p, 2.5f)), 9103, 26f).Where(Beside).ToList();
            var holly = Holly(ByHolly, 44f, 0.8f);
            if (holly.Count < 20) holly = Holly(ByHolly, float.PositiveInfinity, 0.6f);
            if (holly.Count < 20) holly = Holly(ByHolly * 1.8f, float.PositiveInfinity, 0.4f);
            Grow(BagItems.Winterberry, holly.Take(60));
            // the beach: the wet sand just over the waves
            float port = WorldLayout.Towns.FirstOrDefault(t => t.Port)?.Center.X ?? 0f;
            var shack = ShackSpot.Get(hf);
            List<P2> Sand(float reach)
            {
                var sand = new List<P2>();
                for (float x = MathF.Max(port - reach, -WorldLayout.HalfSize + 90f); x <= MathF.Min(port + reach, WorldLayout.HalfSize - 90f); x += 5f)
                    for (float z = WorldLayout.CoastZ(x) + 24f; z > WorldLayout.CoastZ(x) - 30f; z -= 1f)
                    {
                        if (Moorings.Depth(hf, x, z) > 0f) continue;
                        var p = new P2(x, z - 2.6f - 2.5f * Hash(x, z, 5));
                        float up = Moorings.Ground(hf, p.X, p.Z) - hf.LakeLevel;
                        if (up is > 0.12f and < 1.7f && Slope(hf, p) < 17f && WorldLayout.ShoreStorm(p.X, p.Z) <= 0f && WorldLayout.Snow(p.X, p.Z) <= 0f && WorldLayout.RoadEdgeDist(p) > 1.5f && WorldLayout.RiverEdgeDist(p) > 4f &&
                            !WorldLayout.InMountains(p) && !WorldLayout.LotsAt(p).Any(l => !l.Custom && WorldLayout.LotDist(p, l) < 2f) && (shack == null || (shack.At - p).Length > ShackSpot.Clear + 2f && (shack.Foot - p).Length > 4f) &&
                            !Moorings.Get(hf).Any(m => (m.At - p).Length < 5f)) sand.Add(p);
                        break;
                    }
                return Spread(sand, 9104, 15f);
            }
            g.Sand = Sand(BySand);
            if (g.Sand.Count < 20) g.Sand = Sand(BySand * 1.6f);
            // the deep floor: level enough for a clam to lie on, clear of the mist and of what sank there
            var deep = new List<P2>();
            for (float x = MathF.Max(port - ByDeep, -WorldLayout.HalfSize + 110f); x <= MathF.Min(port + ByDeep, WorldLayout.HalfSize - 110f); x += 14f)
                for (float off = 70f; off <= 190f; off += 9f)
                {
                    var p = new P2(x + 8f * (Hash(x, off, 6) - 0.5f), WorldLayout.CoastZ(x) + off);
                    if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 20f) || Moorings.Depth(hf, p.X, p.Z) is < ClamMin or > ClamMax || Slope(hf, p) > 16f) continue;
                    if (!Clear(p, 18f) || SeaPlaces.Taken(hf, p.X, p.Z, 4f)) continue;
                    deep.Add(p);
                }
            g.Deep = Spread(deep, 9105, 38f);
            g.Summits = WorldLayout.Peaks.Where(k => k.Index != 0).Select(k => k.At).ToList();
            g.Ledges = Cliffs.Herds(hf).Select(h => h.At).Where(p => Moorings.Ground(hf, p.X, p.Z) > 55f && Clear(p, 8f) && Slope(hf, p) < 24f).ToList();
            return g;
        }

        static float Hash(float x, float z, int k)
        {
            int h = unchecked(((int)MathF.Round(x * 8f) * 374761393) ^ ((int)MathF.Round(z * 8f) * 668265263) ^ (k * 1274126177) ^ (WorldLayout.Seed * 7919));
            h = unchecked((h ^ (int)((uint)h >> 13)) * 1274126177);
            return ((uint)h >> 8) / 16777216f;
        }
    }
}
