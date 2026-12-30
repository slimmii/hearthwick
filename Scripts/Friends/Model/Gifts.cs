// What one gives to make friends (engine-free): the gifts the town shops sell (Shops.cs), the kind of thing every
// giftable thing is (a gift bought in a shop, or something one found or caught: they count for half), and the presents
// a friend gives back at each new heart. The gifts are things in the bag (Bag/Model/Bag.cs registers them: BagItems)
// with a Cost and no Price, so nobody buys them back and they are no finds. A new gift is an entry in Items, a line in
// Bag/BagArt.cs and a mesh in Friends/GiftMeshes.cs; it belongs to a kind (GiftKind), and every kind has two in the shops.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Bags;

namespace Hearthwick.Friends.Model
{
    /// <summary>What kind of thing a gift is, and so who loves it (Tastes.cs).</summary>
    public enum GiftKind { Sweet, Fancy, Cosy, Outdoors, Hearty, Curious }

    public static class Gifts
    {
        public const string HoneyCake = "honey_cake", PlumJam = "plum_jam", SilverRing = "silver_ring", SilkRibbon = "silk_ribbon", Candle = "candle", Scarf = "scarf";
        public const string BirdWhistle = "bird_whistle", Compass = "compass", MeatPie = "meat_pie", Cheese = "cheese", Book = "book_of_tales", ShipBottle = "ship_in_bottle";
        public static readonly GiftKind[] Kinds = (GiftKind[])Enum.GetValues(typeof(GiftKind));

        /// <summary>The shops' gifts, by kind: the cheaper first.</summary>
        static readonly Dictionary<GiftKind, string[]> bought = new()
        {
            [GiftKind.Sweet] = new[] { PlumJam, HoneyCake }, [GiftKind.Fancy] = new[] { SilkRibbon, SilverRing }, [GiftKind.Cosy] = new[] { Candle, Scarf },
            [GiftKind.Outdoors] = new[] { BirdWhistle, Compass }, [GiftKind.Hearty] = new[] { MeatPie, Cheese }, [GiftKind.Curious] = new[] { Book, ShipBottle },
        };

        /// <summary>What one finds is a gift too (worth half: Tastes.Points).</summary>
        static readonly Dictionary<string, GiftKind> found = new()
        {
            [BagItems.Apple] = GiftKind.Sweet, [BagItems.Honey] = GiftKind.Sweet, [BagItems.Blackberry] = GiftKind.Sweet, [BagItems.Winterberry] = GiftKind.Sweet,
            [BagItems.Pearl] = GiftKind.Fancy, [BagItems.BlackPearl] = GiftKind.Fancy, [BagItems.Nacre] = GiftKind.Fancy,
            [BagItems.Lavender] = GiftKind.Cosy,
            [BagItems.Edelweiss] = GiftKind.Outdoors, [BagItems.Mushroom] = GiftKind.Outdoors, [BagItems.SpringWater] = GiftKind.Outdoors,
            [BagItems.Cabbage] = GiftKind.Hearty, [BagItems.Pumpkin] = GiftKind.Hearty, [BagItems.Beans] = GiftKind.Hearty, [BagItems.Cockle] = GiftKind.Hearty,
            [BagItems.GlowCrystal] = GiftKind.Curious, [BagItems.EmberOpal] = GiftKind.Curious, [BagItems.StarWater] = GiftKind.Curious,
            [BagItems.RoseQuartz] = GiftKind.Fancy, [BagItems.Amethyst] = GiftKind.Fancy, [BagItems.Garnet] = GiftKind.Fancy, [BagItems.Topaz] = GiftKind.Fancy,
            [BagItems.Emerald] = GiftKind.Fancy, [BagItems.Sapphire] = GiftKind.Fancy, [BagItems.Ruby] = GiftKind.Fancy, [BagItems.Diamond] = GiftKind.Fancy,
        };

        /// <summary>The shops' gifts (English, Loc.N, as the bag's other things).</summary>
        public static IEnumerable<BagItem> Items()
        {
            BagItem G(string id, string name, int cost, int max, string about) => new() { Id = id, Name = name, Cost = cost, Max = max, About = about };
            yield return G(PlumJam, Loc.N("Jar of plum jam"), 18, 6,
                Loc.N("Dark and thick, with a cloth over the lid tied on with string. The sort of present a sweet tooth remembers."));
            yield return G(HoneyCake, Loc.N("Honey cake"), 28, 6,
                Loc.N("A round cake glazed with honey, still sticky on top. Anybody with a sweet tooth would be glad of it, and most people have one."));
            yield return G(SilkRibbon, Loc.N("Silk ribbon"), 36, 6,
                Loc.N("A roll of rose-coloured silk that shines when you turn it. For someone who likes to look nice."));
            yield return G(SilverRing, Loc.N("Silver ring"), 120, 3,
                Loc.N("A slim band of silver with a little stone, in a velvet box. Somebody who likes fine things would wear it every day."));
            yield return G(Candle, Loc.N("Beeswax candle"), 20, 6,
                Loc.N("Fat and golden, and it smells of honey when it burns. Just the thing for whoever loves a quiet evening at home."));
            yield return G(Scarf, Loc.N("Woollen scarf"), 45, 6,
                Loc.N("Long, striped and very warm, with tassels at both ends. A homebody would wear it by the fire."));
            yield return G(BirdWhistle, Loc.N("Bird whistle"), 24, 6,
                Loc.N("A little wooden bird. Blow in its tail and it sings like a thrush. Whoever likes to be out and about will love it."));
            yield return G(Compass, Loc.N("Brass compass"), 90, 3,
                Loc.N("Its needle always finds north, even when you don't. For someone who likes to roam."));
            yield return G(MeatPie, Loc.N("Meat pie"), 16, 6,
                Loc.N("A golden crust with a pastry leaf on top and gravy inside. Somebody with a good appetite can't say no to it."));
            yield return G(Cheese, Loc.N("Wheel of cheese"), 40, 6,
                Loc.N("A small wheel with one wedge already cut, because it smelled too good. For anyone who likes a proper meal."));
            yield return G(Book, Loc.N("Book of tales"), 60, 3,
                Loc.N("Stories of sea serpents, giants and a fox who became king. A curious mind would read it in one night."));
            yield return G(ShipBottle, Loc.N("Ship in a bottle"), 110, 3,
                Loc.N("A three-master in full sail, in a bottle whose neck is no wider than a thumb. Nobody knows how it got in, which is just what a curious mind likes."));
        }

        /// <summary>The kind of thing it is, or null: it is no gift (the Crystal of the Sea).</summary>
        public static GiftKind? KindOf(BagItem i)
        {
            if (i == null) return null;
            foreach (var (k, ids) in bought) if (Array.IndexOf(ids, i.Id) >= 0) return k;
            if (found.TryGetValue(i.Id, out var f)) return f;
            return i.Fish != null ? GiftKind.Hearty : null;
        }

        public static bool Giftable(BagItem i) => KindOf(i) != null;
        /// <summary>Bought in a shop (a whole gift), rather than found or caught (half).</summary>
        public static bool Bought(BagItem i) => i != null && i.Cost > 0 && KindOf(i) != null;
        /// <summary>The shops' two of a kind, the cheaper first.</summary>
        public static string[] Of(GiftKind k) => bought[k];
        public static IEnumerable<string> AllBought => Kinds.SelectMany(k => bought[k]);

        /// <summary>A kind, as one says who loves it ("Wren loves sweet things"). English, Loc.N.</summary>
        public static string Called(GiftKind k) => k switch
        {
            GiftKind.Sweet => Loc.N("sweet things"), GiftKind.Fancy => Loc.N("fine things"), GiftKind.Cosy => Loc.N("cosy things"),
            GiftKind.Outdoors => Loc.N("things for outdoors"), GiftKind.Hearty => Loc.N("hearty food"), _ => Loc.N("curious things"),
        };

        /// <summary>What the shop of the town with this index sells: one of each kind's two, the one the next town does not,
        /// so between two towns there is every gift.</summary>
        public static string[] WaresFor(int town) => Kinds.Select(k => bought[k][(town + (int)k) % 2]).ToArray();

        /// <summary>What a friend gives at a new heart (1..5): something from where they live, then one of the gifts they love
        /// themselves, something precious from home, one of the dear gifts they like, and at the fifth a treasure.</summary>
        public static (string Item, int Count) Present(int heart, Area home, Tastes t) => heart switch
        {
            1 => home switch { Area.Sea => (BagItems.Cockle, 4), Area.Snow => (BagItems.Winterberry, 4), _ => (BagItems.Apple, 4) },
            2 => (bought[t.Loves][0], 1),
            3 => home switch { Area.Sea => (BagItems.Pearl, 1), Area.Snow => (BagItems.Edelweiss, 1), _ => (BagItems.Honey, 2) },
            4 => (bought[t.Likes][1], 1),
            _ => home switch { Area.Sea => (BagItems.BlackPearl, 1), Area.Snow => (BagItems.GlowCrystal, 2), _ => (BagItems.Edelweiss, 2) },
        };
    }
}
