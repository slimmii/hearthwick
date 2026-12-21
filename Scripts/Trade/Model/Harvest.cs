// What lies about to be found and sold (engine-free): ripe crops between the rows of the green fields, windfalls under
// the old orchard's trees, oysters on the seabed near the harbour; and out in the country (Harvest.Wild.cs) honey by the
// hives, berries on the bushes, chanterelles in the woods, cockles on the beach, black pearls in the deep, crystals in
// the caves, edelweiss up in the mountains. A function of the seed, the generated
// ground and the trade day (Market.Day), so every game of a world has the same things in the same places, and somewhere
// else tomorrow. Only what was taken is kept and sent (HarvestDay), by the game that keeps the shared world.
//
// They are everyone's: what one player takes is gone for the others. So there is more of it when more play: half as much
// again for every player after the first. Each find knows how many players it takes for it to be there (Find.Players).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Hearthwick.Bags;
using Hearthwick.Boats.Model;
using Hearthwick.Diving.Model;
using Hearthwick.SeaLife.Model;
using Hearthwick.World;

namespace Hearthwick.Trade.Model
{
    public enum FindKind { Crop, Windfall, Oyster, Honey, Berry, Mushroom, Shell, Clam, Crystal, Flower }

    public sealed class Find
    {
        /// <summary>Its number in the day's list.</summary>
        public int Id;
        public FindKind Kind;
        /// <summary>What it puts in the bag (BagItems).</summary>
        public string Item;
        /// <summary>The field or the bed of oysters it belongs to, or the orchard.</summary>
        public string Group;
        public P2 At;
        public float Yaw, Scale = 1f;
        /// <summary>How far over the ground it hangs (berries on their bush), and the ground it lies on when that is not the
        /// terrain (the floor of a cave; NaN: the terrain).</summary>
        public float Up, Floor = float.NaN;
        /// <summary>It is there from this many players on.</summary>
        public int Players;
    }

    public static partial class Harvest
    {
        /// <summary>The most players there is something extra for.</summary>
        public const int MaxPlayers = 8;
        /// <summary>For one player: the windfalls, the beds of oysters; the oysters in a bed, and in every Block beds together
        /// this many with a pearl (the others: mother-of-pearl).</summary>
        public const int Apples = 12, Beds = 6, PerBed = 3, Block = 3, PearlsPerBlock = 3;
        /// <summary>How deep the oysters lie, how far from the harbour along the coast, and how far apart the beds are.</summary>
        public const float MinDepth = 3.5f, MaxDepth = 9f, Along = 480f, Apart = 24f;
        /// <summary>Nothing lies on ground steeper than this (degrees).</summary>
        const float MaxSlope = 22f;

        /// <summary>How many there are of something for this many players (n for one).</summary>
        public static int For(int n, int players) => (int)MathF.Ceiling(n * (1f + 0.5f * (Math.Clamp(players, 1, MaxPlayers) - 1)));

        /// <summary>From how many players on the k-th one (from 0) is there.</summary>
        static int From(int k, int n)
        {
            int p = 1;
            while (p < MaxPlayers && For(n, p) <= k) p++;
            return p;
        }

        /// <summary>The day's finds, all there are for a full game. `trees`: the orchard's trees (Orchard.Planted); `blocked`:
        /// something stands at (x, z) (the world plan's props; null: nothing does). `hives`: the beehives (the world plan's;
        /// null: Hearthwick's own).</summary>
        public static List<Find> Make(Heightfield hf, int day, IReadOnlyList<P2> trees = null, Func<float, float, bool> blocked = null, IReadOnlyList<P2> hives = null)
        {
            var list = new List<Find>();
            Crops(hf, day, blocked, list);
            Windfalls(hf, day, trees ?? Places(), blocked, list);
            Oysters(hf, day, list);
            // (new kinds go at the end: the numbers of the others, which a save keeps for the day, stay what they were)
            Wild(hf, day, blocked, hives ?? VillageHives, list);
            for (int i = 0; i < list.Count; i++) list[i].Id = i;
            return list;
        }

        static Random Dice(int day, int what) => new(unchecked((WorldLayout.Seed * 7919 + day) * 104729 + what * 613));

        // ---- the fields

        /// <summary>Is this field one to find something in: green, with cabbages or pumpkins?</summary>
        public static bool Bears(FieldSite f) => f.Crop is "cabbage" or "veg" or "pumpkin" && !WorldLayout.Snowy(f.Center);

        static void Crops(Heightfield hf, int day, Func<float, float, bool> blocked, List<Find> list)
        {
            for (int i = 0; i < WorldLayout.Fields.Count; i++)
            {
                var f = WorldLayout.Fields[i];
                if (!Bears(f)) continue;
                var rnd = Dice(day, 1000 + i);
                var spots = new List<P2>();
                if (f.Crop != "pumpkin") Sow(BagItems.Cabbage, f.Crop == "veg" ? 5 : 7);
                if (f.Crop != "cabbage") Sow(BagItems.Pumpkin, f.Crop == "veg" ? 3 : 5);

                void Sow(string item, int n)
                {
                    // between two rows of their own kind (World/WorldDecor.Crops: the rows)
                    float gap = f.Crop == "pumpkin" ? 1.6f : 1f;
                    var lanes = new List<float>();
                    for (int row = 0; (row + 1.5f) * gap < f.D; row++)
                    {
                        if (f.Crop == "veg" && row % 6 != (item == BagItems.Cabbage ? 0 : 4)) continue;
                        float lz = -f.D * 0.5f + gap * (row + 1f);
                        if (MathF.Abs(lz) < f.D * 0.5f - 0.9f) lanes.Add(lz);
                    }
                    if (lanes.Count == 0) return;
                    int most = For(n, MaxPlayers), k = 0;
                    for (int tries = 0; k < most && tries < 900; tries++)
                    {
                        var l = new P2(((float)rnd.NextDouble() - 0.5f) * (f.W - 2.4f), lanes[rnd.Next(lanes.Count)]);
                        float yaw = (float)rnd.NextDouble() * MathF.Tau, scale = 0.92f + 0.2f * (float)rnd.NextDouble();
                        if (spots.Any(q => (q - l).Length < 1.7f)) continue;
                        var p = WorldLayout.FieldWorld(l, f);
                        if (Moorings.Depth(hf, p.X, p.Z) > 0f || Moorings.Steep(hf, p.X, p.Z) > MaxSlope || blocked?.Invoke(p.X, p.Z) == true) continue;
                        spots.Add(l);
                        list.Add(new Find { Kind = FindKind.Crop, Item = item, Group = f.Id, At = p, Yaw = yaw, Scale = scale, Players = From(k, n) });
                        k++;
                    }
                }
            }
        }

        // ---- the orchard

        static List<P2> Places()
        {
            var l = new List<P2>();
            Orchard.Each(WorldLayout.Seed, (p, rnd) => l.Add(p));
            return l;
        }

        static void Windfalls(Heightfield hf, int day, IReadOnlyList<P2> trees, Func<float, float, bool> blocked, List<Find> list)
        {
            if (trees.Count == 0) return;
            var rnd = Dice(day, 1);
            var spots = new List<P2>();
            int most = For(Apples, MaxPlayers);
            for (int tries = 0; spots.Count < most && tries < 900; tries++)
            {
                float a = (float)rnd.NextDouble() * MathF.Tau, r = 0.75f + 1.5f * (float)rnd.NextDouble(), yaw = (float)rnd.NextDouble() * MathF.Tau;
                var p = trees[rnd.Next(trees.Count)] + new P2(MathF.Cos(a), MathF.Sin(a)) * r;
                if (spots.Any(q => (q - p).Length < 0.7f) || trees.Any(t => (t - p).Length < 0.6f)) continue;
                if (WorldLayout.RoadEdgeDist(p) < 0.3f || Moorings.Depth(hf, p.X, p.Z) > 0f || blocked?.Invoke(p.X, p.Z) == true) continue;
                list.Add(new Find { Kind = FindKind.Windfall, Item = BagItems.Apple, Group = "orchard", At = p, Yaw = yaw, Scale = 0.95f + 0.2f * (float)rnd.NextDouble(), Players = From(spots.Count, Apples) });
                spots.Add(p);
            }
        }

        // ---- the oysters

        static List<P2> beds;
        static int bedsSeed = int.MinValue;

        /// <summary>Every place a bed of oysters may lie in the world being played (looked for once per world).</summary>
        public static List<P2> AllBeds(Heightfield hf)
        {
            if (beds != null && bedsSeed == WorldLayout.Seed) return beds;
            beds = FindBeds(hf);
            bedsSeed = WorldLayout.Seed;
            return beds;
        }

        static List<P2> FindBeds(Heightfield hf)
        {
            float port = WorldLayout.Towns.FirstOrDefault(t => t.Port)?.Center.X ?? 0f;
            var fit = new List<P2>();
            for (float x = MathF.Max(port - Along, -WorldLayout.HalfSize + 100f); x <= MathF.Min(port + Along, WorldLayout.HalfSize - 100f); x += 9f)
                for (float off = 14f; off <= 110f; off += 8f)
                {
                    var p = new P2(x, WorldLayout.CoastZ(x) + off);
                    if (BedFits(hf, p)) fit.Add(p);
                }
            var rnd = new Random(WorldLayout.Seed * 7919 + 9091);
            var o = new List<P2>();
            for (int i = fit.Count - 1; i >= 0; i--)
            {
                int j = rnd.Next(i + 1);
                var p = fit[j];
                (fit[i], fit[j]) = (fit[j], fit[i]);
                if (o.All(q => (q - p).Length >= Apart)) o.Add(p);
            }
            return o;
        }

        /// <summary>May a bed of oysters lie here: deep enough to dive for, not too deep for one breath, the seabed fairly
        /// level, off what is laid out, moored and sunken, clear of the mist?</summary>
        static bool BedFits(Heightfield hf, P2 p)
        {
            if (!WorldLayout.Inside(p.X, p.Z, WorldLayout.EdgeMargin + 20f)) return false;
            float depth = Moorings.Depth(hf, p.X, p.Z), h = Moorings.Ground(hf, p.X, p.Z);
            if (depth < MinDepth || depth > MaxDepth || WorldLayout.LaidOutDist(p.X, p.Z) < 24f || WorldLayout.RiverEdgeDist(p) < 14f) return false;
            for (int k = 0; k < 8; k++)
            {
                float a = MathF.Tau * k / 8f, cx = MathF.Cos(a), cz = MathF.Sin(a);
                if (MathF.Abs(Moorings.Ground(hf, p.X + cx * 1.8f, p.Z + cz * 1.8f) - h) > 0.8f) return false;
                if (WorldLayout.ShoreStorm(p.X + cx * 25f, p.Z + cz * 25f) > 0f) return false;
            }
            if (CrystalSpot.Get(hf) is CrystalSpot c && (c.At - p).Length < 22f) return false;
            return !SeaPlaces.Taken(hf, p.X, p.Z, 4f);
        }

        static void Oysters(Heightfield hf, int day, List<Find> list)
        {
            var all = new List<P2>(AllBeds(hf));
            var rnd = Dice(day, 2);
            for (int i = all.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (all[i], all[j]) = (all[j], all[i]); }
            int most = Math.Min(For(Beds, MaxPlayers), all.Count);
            var holds = new bool[Block * PerBed];
            for (int b = 0; b < most; b++)
            {
                if (b % Block == 0)
                {
                    for (int i = 0; i < holds.Length; i++) holds[i] = i < PearlsPerBlock;
                    for (int i = holds.Length - 1; i > 0; i--) { int j = rnd.Next(i + 1); (holds[i], holds[j]) = (holds[j], holds[i]); }
                }
                float turn = (float)rnd.NextDouble() * MathF.Tau;
                for (int k = 0; k < PerBed; k++)
                {
                    float a = turn + (k + 0.3f * (float)rnd.NextDouble()) * MathF.Tau / PerBed, r = 0.7f + 0.8f * (float)rnd.NextDouble();
                    list.Add(new Find
                    {
                        Kind = FindKind.Oyster, Item = holds[b % Block * PerBed + k] ? BagItems.Pearl : BagItems.Nacre, Group = "bed" + b,
                        At = all[b] + new P2(MathF.Cos(a), MathF.Sin(a)) * r, Yaw = (float)rnd.NextDouble() * MathF.Tau, Scale = 0.95f + 0.25f * (float)rnd.NextDouble(), Players = From(b, Beds),
                    });
                }
            }
        }
    }

    /// <summary>What has become of a day's finds: which day, for how many players (the most there were that day), and what
    /// was taken. One line of text over the net (Pack / Unpack) and in the save.</summary>
    public sealed class HarvestDay
    {
        public int Day = int.MinValue, Players = 1;
        public readonly HashSet<int> Taken = new();

        public bool There(Find f) => f.Players <= Players && !Taken.Contains(f.Id);

        public void Begin(int day, int players) { Day = day; Players = Math.Clamp(players, 1, Harvest.MaxPlayers); Taken.Clear(); }

        public string Pack() => FormattableString.Invariant($"{Day} {Players} ") + string.Join(',', Taken.OrderBy(i => i).Select(i => i.ToString(CultureInfo.InvariantCulture)));

        public static HarvestDay Unpack(string s)
        {
            var t = (s ?? "").Split(' ');
            var ci = CultureInfo.InvariantCulture;
            if (t.Length < 2 || !int.TryParse(t[0], NumberStyles.Integer, ci, out int day) || !int.TryParse(t[1], NumberStyles.Integer, ci, out int players)) return null;
            var d = new HarvestDay();
            d.Begin(day, players);
            if (t.Length > 2) foreach (var p in t[2].Split(',', StringSplitOptions.RemoveEmptyEntries)) if (int.TryParse(p, NumberStyles.Integer, ci, out int id)) d.Taken.Add(id);
            return d;
        }
    }
}
