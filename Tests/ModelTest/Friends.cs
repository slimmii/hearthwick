// The friendship's model (Scripts/Friends/Model): the gifts, the tastes, the friendship points and presents, and the
// town shops on every seed (--friends).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick.Bags;
using Hearthwick.Friends.Model;
using Hearthwick.Journal;
using Hearthwick.Trade.Model;
using Hearthwick.World;

static partial class Program
{
    static void FriendChecks()
    {
        var gifts = Gifts.AllBought.Select(BagItems.All.Get).ToList();
        Check(gifts.Count == 12 && gifts.All(g => g != null && g.Cost > 0 && g.Price == 0 && g.Max >= 3), "twelve gifts in the bag's registry, with a cost and no price");
        Check(gifts.All(g => !JournalBook.Finds.Contains(g)) && Market.Traders.All.All(t => gifts.All(g => !Market.Buys(t, g))), "a gift is no find, and nobody buys it back");
        Check(Gifts.Kinds.All(k => Gifts.Of(k).Length == 2 && Gifts.Of(k).All(id => Gifts.KindOf(BagItems.All.Get(id)) == k) && BagItems.All.Get(Gifts.Of(k)[0]).Cost < BagItems.All.Get(Gifts.Of(k)[1]).Cost),
            "two gifts of every kind, the cheaper first");
        Check(BagItems.All.All.Where(i => i.Price > 0 && i.Cost == 0).All(Gifts.Giftable) && !Gifts.Giftable(BagItems.All.Get(BagItems.SeaCrystal)), "everything found or caught can be given, the crystal not");
        Check(gifts.All(g => !string.IsNullOrEmpty(g.About) && !string.IsNullOrEmpty(g.Name)), "every gift says what it is");

        // tastes: three kinds apart, a favourite they love, the same every time; between them everybody loves everything
        var seen = new HashSet<string>();
        var loved = new HashSet<GiftKind>();
        bool apart = true, same = true;
        for (int s = 0; s < 400; s++)
        {
            var t = Tastes.Of(s);
            apart &= t.Loves != t.Likes && t.Likes != t.Dislikes && t.Loves != t.Dislikes && Gifts.Of(t.Loves).Contains(t.Favourite);
            same &= Tastes.Of(s) == t;
            seen.Add(t.Favourite);
            loved.Add(t.Loves);
        }
        Check(apart && same, "a taste: a kind loved, one liked, one not, a favourite among the loved; the same from the same seed");
        Check(seen.Count == 12 && loved.Count == 6, $"every gift is somebody's favourite ({seen.Count} of 12)");
        var ta = new Tastes(GiftKind.Sweet, GiftKind.Cosy, GiftKind.Hearty, Gifts.HoneyCake);
        Check(ta.Of(BagItems.All.Get(Gifts.HoneyCake)) == Taste.Favourite && ta.Of(BagItems.All.Get(Gifts.PlumJam)) == Taste.Loved && ta.Of(BagItems.All.Get(BagItems.Apple)) == Taste.Loved
              && ta.Of(BagItems.All.Get(Gifts.Candle)) == Taste.Liked && ta.Of(BagItems.All.Get(Gifts.MeatPie)) == Taste.Disliked && ta.Of(BagItems.All.Get(BagItems.FishId("perch"))) == Taste.Disliked
              && ta.Of(BagItems.All.Get(Gifts.Book)) == Taste.Neutral, "what somebody thinks of a gift goes by its kind");
        Check(Tastes.Points(Taste.Disliked, true) == 0 && Tastes.Points(Taste.Neutral, true) == 10 && Tastes.Points(Taste.Loved, true) == 50 && Tastes.Points(Taste.Favourite, true) == 80
              && Tastes.Points(Taste.Loved, false) == 25 && Tastes.Points(Taste.Disliked, false) == 0, "points: nothing for a gift they don't care for, half for something found");

        // the book: one gift a day, hearts, presents owed and given, kept in a file
        var b = new Friendship();
        string wren = Friendship.Key(1207, "v3");
        var cake = BagItems.All.Get(Gifts.HoneyCake);
        var r1 = b.Give(wren, "Wren", ta, cake, 10);
        Check(r1 is { Taste: Taste.Favourite, Points: 80, HeartsBefore: 0, HeartsAfter: 0 } && b.Get(wren).KnowsFavourite && b.Get(wren).Known.Contains(GiftKind.Sweet), "a favourite gift: 80 points, and one knows it now");
        Check(b.Give(wren, "Wren", ta, cake, 10) == null && b.GaveToday(wren, 10), "one gift a day");
        var r2 = b.Give(wren, "Wren", ta, BagItems.All.Get(Gifts.PlumJam), 11);
        Check(r2 is { Points: 50, HeartsBefore: 0, HeartsAfter: 1 } && b.Get(wren).Owed == 1 && b.Get(wren).Toward == 30, "the next day: a heart, and a present owed");
        b.Gave(wren);
        Check(b.Get(wren).Owed == 0 && b.Get(wren).Presents == 1, "the present given");
        var r3 = b.Give(wren, "Wren", ta, BagItems.All.Get(Gifts.MeatPie), 12);
        Check(r3 is { Taste: Taste.Disliked, Points: 0 } && b.Get(wren).Points == 130 && b.Get(wren).Known.Contains(GiftKind.Hearty), "a gift they don't care for: nothing gained, nothing lost, and one knows");
        Check(b.Give(wren, "Wren", ta, BagItems.All.Get(BagItems.SeaCrystal), 13) == null, "the crystal is no gift");
        b.Set(wren, "Wren", 495);
        var r4 = b.Give(wren, "Wren", ta, cake, 14);
        Check(r4?.Points == 5 && b.Get(wren).Points == Friendship.Max && b.Get(wren).Hearts == 5 && b.Get(wren).Toward == 0 && b.Get(wren).Owed == 2, "five hearts at most; the presents still owed");
        var again = Friendship.FromJson(JsonNode.Parse(b.ToJson().ToJsonString()));
        var w2 = again.Get(wren);
        Check(w2 != null && w2.Points == 500 && w2.Presents == 1 && w2.GiftDay == 14 && w2.Gifts == 4 && w2.KnowsFavourite && w2.Known.SetEquals(b.Get(wren).Known) && w2.Name == "Wren",
            "the friendships survive a save");
        Check(Friendship.FromJson(JsonNode.Parse("{\"friends\":[{\"id\":\"x\",\"points\":9999,\"presents\":9,\"known\":[\"sweet\",\"nonsense\"]}]}")).Get("x") is { Points: 500, Presents: 5 } f && f.Known.Count == 1,
            "a strange file is read as far as it makes sense");

        // presents: real things, as many as fit in a bag; the second and fourth tell what they love and like
        bool fit = true;
        foreach (var home in new[] { Area.Farm, Area.Sea, Area.Snow })
            for (int h = 1; h <= 5; h++)
                for (int s = 0; s < 30; s++)
                {
                    var (item, n) = Gifts.Present(h, home, Tastes.Of(s));
                    fit &= BagItems.All.Get(item) is BagItem i && n >= 1 && n <= i.Max && Gifts.Giftable(i);
                }
        Check(fit, "every present is a thing that fits in the bag");
        Check(Gifts.Kinds.All(k => Gifts.KindOf(BagItems.All.Get(Gifts.Present(2, Area.Farm, new Tastes(k, GiftKind.Sweet, GiftKind.Sweet, Gifts.Of(k)[0])).Item)) == k), "the second present is a gift of the kind they love");

        // the shops' wares: one of every kind; two towns together sell every gift
        Check(Enumerable.Range(0, 5).All(i => Gifts.WaresFor(i).Length == 6 && Gifts.WaresFor(i).Select(id => Gifts.KindOf(BagItems.All.Get(id))).Distinct().Count() == 6), "a shop sells one gift of every kind");
        Check(Gifts.WaresFor(0).Concat(Gifts.WaresFor(1)).Distinct().Count() == 12, "two towns' shops sell every gift between them");
        var names = Shops.Keepers.ToList();
        Check(names.Distinct().Count() == names.Count && !names.Any(n => Market.Traders.All.Any(t => t.Name == n)), "the shopkeepers' names are their own");
    }

    /// <summary>What is wrong with a world's shops: a town without one, one in the way or on a slope, against a wagon or
    /// another shop, a gift nobody sells.</summary>
    static List<string> ShopProblems(Heightfield hf, out string report)
    {
        var o = new List<string>();
        var shops = Shops.Find(hf);
        var wagons = TraderSpots.Get(hf);
        if (WorldLayout.Towns.Count > Shops.Keepers.Length) o.Add($"{WorldLayout.Towns.Count} towns, {Shops.Keepers.Length} shopkeepers");
        foreach (var t in WorldLayout.Towns) if (!shops.Any(s => s.Town == t)) o.Add($"no room for a shop in {t.Name}");
        foreach (var s in shops)
        {
            if (WorldLayout.RoadEdgeDist(s.At) < 0.5f || WorldLayout.NearLot(s.At, 1f) || WorldLayout.Storm(s.At.X, s.At.Z) > 0f) o.Add($"{s.Town.Name}'s shop stands in the way");
            if (wagons.Any(w => (w.At - s.At).Length < 5f)) o.Add($"{s.Town.Name}'s shop stands against a wagon");
            if (shops.Any(q => q != s && (q.At - s.At).Length < 5f)) o.Add($"{s.Town.Name}'s shop stands against another");
            if ((s.At - s.Town.Center).Length > s.Town.PlazaRadius + 4f && !s.Town.Authored) o.Add($"{s.Town.Name}'s shop is off the plaza");
            foreach (var q in new[] { s.ToWorld(ShopSpot.Customer), s.ToWorld(ShopSpot.Keeper) })
                if (MathF.Abs(hf.Height(q.X, q.Z) - s.Ground) > 0.7f || !float.IsNaN(hf.WaterAt(q.X, q.Z))) o.Add($"no level ground at {s.Town.Name}'s shop");
        }
        var sold = shops.SelectMany(s => s.Wares).Distinct().ToList();
        foreach (var g in Gifts.AllBought) if (!sold.Contains(g)) o.Add($"nobody sells {g}");
        foreach (var h in Hearthwick.Cooking.Model.Recipes.Herbs.All) if (!sold.Contains(h.Id)) o.Add($"nobody sells {h.Id}");
        report = $"{shops.Count} shops: " + string.Join(", ", shops.Select(s => $"{s.Name} in {s.Town.Name} ({s.At.X:0}, {s.At.Z:0}) room {s.Room:0.0}"));
        return o.Distinct().Take(8).ToList();
    }
}
