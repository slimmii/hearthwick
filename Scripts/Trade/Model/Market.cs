// What traders pay (engine-free). Every trader buys everything that has a price (BagItem.Price; Nerissa no fish). Each has things they
// want: those fetch double, as many of a kind as fit in one bag (BagItem.Max) per player per day, and half after that, so
// there is no point in standing there with a cartload. What comes from the part of the world they live in they can pick
// up themselves: half. Anything else: the plain price. So a full bag is worth carrying to the other side of the valley.
//
// A trade day begins at six in the morning (Morning), for the prices and for what lies about to be found (Harvest.cs).
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Bags;
using Hearthwick.Core;

namespace Hearthwick.Trade.Model
{
    public enum PriceKind { None, Half, Plain, Double }

    /// <summary>Somebody who buys: who they are, where they live (and so what they have enough of) and what they want.</summary>
    public sealed class Trader : IHasId
    {
        public string Id { get; init; }
        /// <summary>What they are called (a name: the same in every language), and what they are (English, Loc.N).</summary>
        public string Name { get; init; }
        public string Trade { get; init; }
        public Area Lives { get; init; }
        public string[] Wants { get; init; } = Array.Empty<string>();
        /// <summary>Will not hear of buying a fish.</summary>
        public bool NoFish { get; init; }
        /// <summary>Has no wagon (Nerissa: Shack/ShackFeature.cs).</summary>
        public bool Home { get; init; }
        public bool Want(string item) => Wants.Contains(item);
    }

    public static class Market
    {
        public const string Grocer = "grocer", Jeweller = "jeweller", Innkeeper = "innkeeper", Merchant = "merchant", Apothecary = "apothecary", Nerissa = "nerissa";
        public static readonly Registry<Trader> Traders = new();
        /// <summary>The hour a new trade day begins.</summary>
        public const float Morning = 6f;

        static Market()
        {
            Traders.Add(new Trader { Id = Grocer, Name = "Pomona", Trade = Loc.N("the grocer"), Lives = Area.Snow, 
                Wants = new[] { BagItems.Apple, BagItems.Cabbage, BagItems.Pumpkin, BagItems.Beans, BagItems.Honey, Fish("carp"), Fish("pike"), Fish("catfish") } });
            Traders.Add(new Trader { Id = Jeweller, Name = "Opaline", Trade = Loc.N("the jeweller"), Lives = Area.Farm, Wants = new[] { BagItems.Nacre, BagItems.Pearl, BagItems.BlackPearl } });
            Traders.Add(new Trader { Id = Innkeeper, Name = "Hopkin", Trade = Loc.N("the innkeeper"), Lives = Area.Farm,
                Wants = new[] { BagItems.Cockle, BagItems.Winterberry, Fish("mackerel"), Fish("cod"), Fish("wrasse") } });
            Traders.Add(new Trader { Id = Merchant, Name = "Halyard", Trade = Loc.N("the ship's merchant"), Lives = Area.Sea,
                Wants = new[] { BagItems.Mushroom, BagItems.GlowCrystal, Fish("char"), Fish("whitefish") } });
            // (the fields are not far, but nobody needs as much lavender as an apothecary)
            Traders.Add(new Trader { Id = Apothecary, Name = "Comfrey", Trade = Loc.N("the apothecary"), Lives = Area.Farm,
                Wants = new[] { BagItems.Lavender, BagItems.Blackberry, BagItems.Edelweiss, Fish("lanternfish") } });
            // (things that do not grow in the sea, and no fish: she would know them by name)
            Traders.Add(new Trader { Id = Nerissa, Name = "Nerissa", Trade = Loc.N("on the beach"), Lives = Area.Sea, NoFish = true, Home = true, Wants = new[] { BagItems.Apple, BagItems.Honey } });
        }

        static string Fish(string species) => BagItems.FishId(species);

        /// <summary>The trade day the clock is in: before six it is still yesterday's.</summary>
        public static int Day(int day, float hour) => hour < Morning ? day - 1 : day;

        /// <summary>The day as the bag keeps it with its sales: another world has days of its own.</summary>
        public static string DayKey(int seed, int tradeDay) => FormattableString.Invariant($"{seed}:{tradeDay}");

        /// <summary>Do they buy this at all?</summary>
        public static bool Buys(Trader t, BagItem i) => t != null && i is { Price: > 0 } && !(t.NoFish && i.Fish != null);

        /// <summary>What they pay for one more of a thing, with so many sold to them today already.</summary>
        public static PriceKind Kind(Trader t, BagItem i, int sold)
        {
            if (!Buys(t, i)) return PriceKind.None;
            if (t.Want(i.Id)) return sold < i.Max ? PriceKind.Double : PriceKind.Half;
            return i.From != Area.None && i.From == t.Lives ? PriceKind.Half : PriceKind.Plain;
        }

        public static int Price(BagItem i, PriceKind k) => k switch
        {
            PriceKind.Double => i.Price * 2, PriceKind.Plain => i.Price, PriceKind.Half => Math.Max(1, i.Price / 2), _ => 0,
        };

        public static int Price(Trader t, BagItem i, int sold) => Price(i, Kind(t, i, sold));

        /// <summary>What they pay for `count` of a thing together (the price may drop on the way).</summary>
        public static int Total(Trader t, BagItem i, int sold, int count)
        {
            int sum = 0;
            for (int k = 0; k < count; k++) sum += Price(t, i, sold + k);
            return sum;
        }

        /// <summary>How many more they take at the double price today.</summary>
        public static int WantsMore(Trader t, BagItem i, int sold) => t.Want(i.Id) ? Math.Max(0, i.Max - sold) : 0;

        /// <summary>What in a bag can be sold to them.</summary>
        public static IEnumerable<BagEntry> Goods(Bag bag, Trader t) => bag.Known.Where(e => e.Count > 0 && Buys(t, BagItems.All.Get(e.Id)));

        /// <summary>Sells things out of a bag: they go, the coins come in, the sale is noted. How many were sold, for what.</summary>
        public static (int Count, int Coins) Sell(Bag bag, string day, Trader t, string item, int count)
        {
            if (BagItems.All.Get(item) is not BagItem i || !Buys(t, i)) return (0, 0);
            count = Math.Min(count, bag.Count(item));
            if (count <= 0) return (0, 0);
            int coins = Total(t, i, bag.Sold(day, t.Id, i.Id), count);
            bag.Take(item, count);
            bag.NoteSale(day, t.Id, i.Id, count);
            bag.Earn(coins);
            return (count, coins);
        }
    }
}
