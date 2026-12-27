// What one side of a trade between two players puts in (PlayerTrade/): coins and things from the bag, as the trade
// window shows it and the server passes it on as text (Net/Shared/GameServer.Trades.cs never reads it). Engine-free.
// What may go in (Tradeable: anything but what stays with whoever found it, the Crystal of the Sea), whether it is all
// in the bag (Lacks, Trim), whether the other side's fits once ours has gone (NoRoom), and the swap itself (Swap), which
// each game does to its own bag.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Hearthwick.Bags;

namespace Hearthwick.PlayerTrade.Model
{
    public sealed class TradeOffer
    {
        /// <summary>How many kinds of things one side puts in at most (and the coins besides).</summary>
        public const int Kinds = 6;
        public const int MaxCoins = 1_000_000;
        /// <summary>A thing's id as the text may carry it (one this version does not know still comes through: NoRoom).</summary>
        const int MaxId = 40;

        readonly List<(string Id, int Count)> items = new();
        /// <summary>In the order they were put in.</summary>
        public IReadOnlyList<(string Id, int Count)> Items => items;
        public int Coins { get; private set; }
        public bool Empty => Coins == 0 && items.Count == 0;

        /// <summary>Can it go to another player? Not what stays with whoever found it (BagItem.Bound).</summary>
        public static bool Tradeable(BagItem i) => i != null && !i.Bound;

        public int Count(string id)
        {
            foreach (var (i, n) in items) if (i == id) return n;
            return 0;
        }

        /// <summary>Puts in this many of a thing (0 takes it out). False: there is no room for another kind.</summary>
        public bool Set(string id, int count)
        {
            if (string.IsNullOrEmpty(id)) return false;
            int at = items.FindIndex(e => e.Id == id);
            if (count <= 0) { if (at >= 0) items.RemoveAt(at); return true; }
            count = Math.Min(count, 999);
            if (at >= 0) { items[at] = (id, count); return true; }
            if (items.Count >= Kinds) return false;
            items.Add((id, count));
            return true;
        }

        public void SetCoins(int coins) => Coins = Math.Clamp(coins, 0, MaxCoins);

        public TradeOffer Clone()
        {
            var o = new TradeOffer { Coins = Coins };
            o.items.AddRange(items);
            return o;
        }

        /// <summary>As text: "coins;id=n;id=n" (the server passes it on as it is).</summary>
        public string Pack()
        {
            var sb = new StringBuilder(Coins.ToString(CultureInfo.InvariantCulture));
            foreach (var (id, n) in items) sb.Append(';').Append(id).Append('=').Append(n.ToString(CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// <summary>Reads the text back; whatever does not read is left out.</summary>
        public static TradeOffer Unpack(string text)
        {
            var o = new TradeOffer();
            if (string.IsNullOrEmpty(text)) return o;
            var parts = text.Split(';');
            if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int coins)) o.SetCoins(coins);
            for (int i = 1; i < parts.Length; i++)
            {
                int eq = parts[i].IndexOf('=');
                if (eq <= 0 || eq > MaxId) continue;
                string id = parts[i][..eq];
                if (!id.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_') || o.Count(id) > 0) continue;
                if (int.TryParse(parts[i][(eq + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) && n > 0) o.Set(id, n);
            }
            return o;
        }

        public bool SameAs(TradeOffer o) => o != null && Pack() == o.Pack();

        /// <summary>What of it is not in the bag (a thing's id; "coins"), or null: it is all there.</summary>
        public string Lacks(Bag bag)
        {
            foreach (var (id, n) in items)
                if (!Tradeable(BagItems.All.Get(id)) || bag.Count(id) < n) return id;
            return bag.Coins < Coins ? "coins" : null;
        }

        /// <summary>Takes out what the bag no longer holds (sold meanwhile, given away). True: it changed.</summary>
        public bool Trim(Bag bag)
        {
            bool changed = false;
            foreach (var (id, n) in items.ToList())
            {
                int have = Tradeable(BagItems.All.Get(id)) ? bag.Count(id) : 0;
                if (have < n) { Set(id, have); changed = true; }
            }
            if (bag.Coins < Coins) { SetCoins(bag.Coins); changed = true; }
            return changed;
        }

        /// <summary>What of theirs would not fit in the bag once ours has left it (a thing's id: one this game does not
        /// know fits nowhere), or null: it all fits.</summary>
        public static string NoRoom(Bag bag, TradeOffer ours, TradeOffer theirs)
        {
            foreach (var (id, n) in theirs.items)
            {
                if (BagItems.All.Get(id) is not BagItem item) return id;
                if (n > bag.Holds(item) - Math.Max(0, bag.Count(id) - ours.Count(id))) return id;
            }
            return null;
        }

        /// <summary>The swap, on this side: ours leaves the bag, theirs comes in (day and place: as if found there).</summary>
        public static void Swap(Bag bag, TradeOffer ours, TradeOffer theirs, int day, string place)
        {
            foreach (var (id, n) in ours.items) bag.Take(id, n);
            if (ours.Coins > 0) bag.Earn(-ours.Coins);
            foreach (var (id, n) in theirs.items) bag.Put(id, n, day, place);
            if (theirs.Coins > 0) bag.Earn(theirs.Coins);
        }

        /// <summary>About what it is worth: each thing at its plain price (a gift at what the shop asks), and the coins.</summary>
        public int Worth()
        {
            long sum = Coins;
            foreach (var (id, n) in items)
                if (BagItems.All.Get(id) is BagItem i) sum += (long)(i.Price > 0 ? i.Price : i.Cost) * n;
            return (int)Math.Min(sum, int.MaxValue);
        }
    }
}
