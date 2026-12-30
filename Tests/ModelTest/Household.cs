// The use of the furniture (Scripts/Household/Model): everything that can stand in a room has one, what it gives is there and small,
// and what is put out or written is kept, told and forgotten with the furniture.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Hearthwick;
using Hearthwick.Bags;
using Hearthwick.Building.Model;
using Hearthwick.Cooking.Model;
using Hearthwick.Friends.Model;
using Hearthwick.Household.Model;
using Hearthwick.Trade.Model;

static partial class Program
{
    static void HouseholdChecks()
    {
        // every piece of furniture that can stand in a room
        var indoors = PropInfos.All.All.Where(p => p.Place != PropPlace.Outdoor).ToList();
        var idle = indoors.Where(p => Uses.Of(p.Id) == null && !Uses.Elsewhere(p)).Select(p => p.Id).ToList();
        Check(idle.Count == 0, "furniture without a use: " + string.Join(", ", idle));
        var twice = indoors.Where(p => Uses.Of(p.Id) != null && Uses.Elsewhere(p) && p.Id != "picnic_table").Select(p => p.Id).ToList();
        Check(twice.Count == 0, "furniture with two uses: " + string.Join(", ", twice));
        Check(Uses.All.All.All(u => PropInfos.Get(u.Id) != null && !string.IsNullOrEmpty(u.Verb)), "a use for furniture there is");
        Check(Uses.All.All.All(u => u.Kind is not (UseKind.Give or UseKind.Good or UseKind.Letter) || u.Daily), "what gives something gives it once a day");
        Check(Uses.All.All.Where(u => u.Kind is UseKind.Fire or UseKind.Lamp).All(u => PropInfos.Get(u.Id).Light), "what is put out burns");
        Check(PropInfos.All.All.Where(p => p.Light && p.Shows == 0).All(p => Uses.Of(p.Id) is { Kind: UseKind.Fire or UseKind.Lamp }), "whatever burns can be put out");
        Check(Uses.All.Count >= 60, "a use for sixty kinds of furniture");

        // what they give: things there are, the same all day, a day's round of them worth less than one good bagful
        foreach (var u in Uses.All.All.Where(u => u.Kind == UseKind.Give))
        {
            Check(u.Says?.Contains("{0}") == true, $"{u.Id} says what it gave");
            var seen = new HashSet<string>();
            for (int day = 1; day <= 60; day++)
            {
                var (id, n) = Uses.Gift(u, 1207, day, "somebody");
                Check(n > 0 && n <= 18 && (id == null || BagItems.All.Get(id) is { Bound: false } i && n <= i.Max), $"{u.Id} gives {n} {id}");
                Check(Uses.Gift(u, 1207, day, "somebody") == (id, n), $"{u.Id} gives the same all day");
                seen.Add(id ?? "coins");
            }
            Check(seen.Count == u.Gives.Select(g => g.StartsWith("coins") ? "coins" : g.Split('*')[0]).Distinct().Count(), $"{u.Id} gives all it can some day ({string.Join(", ", seen)})");
        }
        double worth = 0;
        foreach (var g in Uses.All.All.Where(u => u.Kind == UseKind.Give).GroupBy(u => u.Group))
            for (int day = 0; day < 200; day++) { var (id, n) = Uses.Gift(g.First(), 5, day, "x"); worth += (id == null ? n : n * BagItems.All.Get(id).Price) / 200.0; }
        Console.WriteLine($"  furniture: {Uses.All.Count} kinds with a use, all that can be had in a day is worth {worth:0} coins");
        Check(worth is > 40 and < 160, $"a round of a whole town's furniture is worth {worth:0} coins a day");
        Check(Uses.All.All.Where(u => u.Kind == UseKind.Good).GroupBy(u => u.Group).All(g => g.Select(u => u.Boost).Distinct().Count() == 1), "a group does one kind of good");
        Check(Enum.GetValues<Boost>().All(b => Uses.All.All.Any(u => u.Kind == UseKind.Good && u.Boost == b)), "every boost is had of something");

        // once a day, by the bag
        var bag = new Bag();
        string d1 = Market.DayKey(1207, 4), d2 = Market.DayKey(1207, 5);
        bag.NoteSale(d1, Uses.Home, "crate", 1);
        Check(bag.Sold(d1, Uses.Home, "crate") == 1 && bag.Sold(d1, Uses.Home, "rug") == 0 && bag.Sold(d2, Uses.Home, "crate") == 0 && Bag.FromJson(bag.ToJson()).Sold(d1, Uses.Home, "crate") == 1, "a crate is looked into once a day");
        Check(Market.Traders.All.All(t => t.Id != Uses.Home), "no trader is called home");

        // a letter
        var book = new Friendship();
        string key = Friendship.Key(1207, "v3");
        Check(book.Write(key, 15) == default && book.Get(key) == null, "nobody writes to a stranger");
        book.Set(key, "Maple", 90);
        Check(book.Write(key, 15) == (15, 0, 1) && book.Get(key).Points == 105, "a letter may make a heart");
        book.Set(key, "Maple", Friendship.Max - 4);
        Check(book.Write(key, 15).Points == 4 && book.Get(key).Points == Friendship.Max, "no more than the best of friends");

        // what is out, what is written
        var m = new LotModel(12, 10);
        m.AddRoom(0, new Rect(1, 1, 8, 8), "kitchen");
        Prop Put(string id, int x, int z) => m.AddProp(id, 0, x, z, 0);
        var lamp = Put("lantern_stand", 3, 3); var table = Put("table_round", 5, 5);
        Check(lamp != null && table != null && lamp.Uid != table.Uid, "a lamp and a table in the kitchen");
        var s = new HomeState();
        var before = s.Out("a");
        Check(s.Set("a", lamp.Uid, true) && !s.Set("a", lamp.Uid, true) && s.IsOut("a", lamp.Uid) && !s.IsOut("b", lamp.Uid) && before.Count == 0 && !ReferenceEquals(before, s.Out("a")), "a lamp is put out once, and the old set is as it was");
        s.Set("a", table.Uid, true); s.Set("gone", 7, true);
        Check(s.Write("a", 99, "  Hello\nyou\t ") && s.Text("a", 99) == "Hello you" && !s.Write("a", 99, "Hello you"), "a line on a board is one line");
        Check(HomeState.Clean(new string('x', 200)).Length == Uses.BoardMax && HomeState.Clean(new string('x', Uses.BoardMax - 1) + "\U0001F600").Length == Uses.BoardMax - 1 && HomeState.Clean(null) == "", "no longer than a board is wide, and no letter cut in half");
        var again = new HomeState(); again.Load(JsonNode.Parse(s.ToJson().ToJsonString()));
        Check(again.IsOut("a", lamp.Uid) && again.IsOut("gone", 7) && again.Text("a", 99) == "Hello you" && again.ToJson().ToJsonString() == s.ToJson().ToJsonString(), "it is saved and read again");
        Check(s.Prune("a", m) && s.IsOut("a", lamp.Uid) && !s.IsOut("a", table.Uid) && s.Text("a", 99) == null && !s.Prune("a", m), "a table cannot be out, a board that is gone says nothing");
        Check(s.Prune("gone", null) && !s.Lots.Contains("gone"), "a plot that went takes its lamps along");
        again.Load(null);
        Check(!again.Lots.Any() && !again.Texts.Any(), "nothing saved, nothing out");
        m.Out = s.Out("a");
        Check(m.Clone().Out.Contains(lamp.Uid) && !m.ToJson().ToJsonString().Contains("\"out\""), "what is out goes with a copy and into no lot's save");

        // the sickbed: one lies in it, nobody lives in it
        Check(Seating.IsBunk("sickbed") && !HomeNav.IsBed("sickbed"), "a sickbed is for lying in");
    }
}
