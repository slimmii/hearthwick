// What lies in chests and on showpieces (Scripts/Storage/Model/Stores.cs): things in and out, whose they are, what goes back to
// whom when the furniture goes; the furniture one pays for, and that nothing builds it by itself.
using System;
using System.Collections.Generic;
using System.Linq;
using Hearthwick.Bags;
using Hearthwick.Building.Model;
using Hearthwick.Storage.Model;

static partial class Program
{
    static void StoreChecks()
    {
        PropInfo chest = PropInfos.Get("chest"), shelf = PropInfos.Get("show_shelf"), plinth = PropInfos.Get("show_plinth"), table = PropInfos.Get("table");
        string k = Stores.Key("plot_1", 7), d = Stores.Key("plot_1", 8);
        Check(Stores.Parse(k) == ("plot_1", 7) && Stores.Parse("nonsense").Lot == null && !Stores.IsOwed(k) && Stores.IsOwed(Stores.Owed("a")), "a store's key says which lot and prop");
        Check(PropInfos.All.All.Count(p => p.Holds > 0) == 3 && PropInfos.All.All.Where(p => p.Holds > 0).All(p => p.Cost == 0), "the three chests are free");

        // a chest
        var s = new Stores();
        Check(s.Put(k, chest, -1, BagItems.Apple, 10, "a", "Anna", 3, out var why) == 10 && why == null && s.In(k).Count == 1, "apples go in a chest");
        Check(s.Put(k, chest, -1, BagItems.Apple, 95, "a", "Anna", 4, out _) == 95 && s.In(k).Sum(x => x.Count) == 105 && s.In(k).Count == 2 && s.In(k)[0].Count == Stores.PocketMax, "more than a pocket holds goes on in the next");
        Check(s.Put(k, chest, -1, BagItems.Apple, 2, "b", "Bram", 4, out _) == 2 && s.In(k).Count == 3 && s.In(k)[2].Owner == "b", "somebody else's have a pocket of their own");
        Check(s.Put(k, chest, -1, BagItems.EmberOpal, 1, "a", "Anna", 4, out _) == 1 && s.Put(k, chest, -1, BagItems.EmberOpal, 1, "a", "Anna", 4, out _) == 1 && s.In(k).First(x => x.Id == BagItems.EmberOpal).Count == 2,
            "a chest holds more ember opals than a bag");
        Check(s.Put(k, chest, -1, BagItems.SeaCrystal, 1, "a", "Anna", 4, out why) == 0 && why != null && s.Put(k, chest, -1, BagItems.Pickaxe, 1, "a", "Anna", 4, out _) == 0, "what stays with its finder does not go in");
        Check(s.Put(k, chest, -1, "thing_from_the_future", 1, "a", "Anna", 4, out why) == 0 && why != null && s.Put(k, table, -1, BagItems.Apple, 1, "a", "Anna", 4, out why) == 0 && why != null, "nor what nobody knows, nor anything on a table");
        Check(s.TakeProblem(k, chest, 0, "b") == null && s.Take(k, 0, 200) == 99 && s.At(k, 0) == null && s.TakeProblem(k, chest, 0, "b") != null, "anybody takes things out of a chest, once");
        Check(s.Put(k, chest, -1, BagItems.Pearl, 1, "a", "Anna", 5, out _) == 1 && s.At(k, 0)?.Id == BagItems.Pearl, "a free pocket is filled again");
        var full = new Stores();
        foreach (var i in BagItems.All.All.Where(Stores.Storable).Take(chest.Holds)) full.Put(k, chest, -1, i.Id, 1, "a", "Anna", 1, out _);
        var one = BagItems.All.All.Where(Stores.Storable).ElementAt(chest.Holds);
        Check(full.In(k).Count == chest.Holds && full.Put(k, chest, -1, one.Id, 1, "a", "Anna", 1, out why) == 0 && why != null && full.Put(k, chest, -1, full.In(k)[3].Id, 5, "a", "Anna", 1, out _) == 5, "a full chest takes only more of what is in it");

        // a showpiece
        Check(s.Put(d, shelf, 2, BagItems.Diamond, 2, "a", "Anna", 5, out _) == 1 && s.At(d, 2)?.Id == BagItems.Diamond && s.At(d, 2).Count == 1, "one thing to a place, on the place asked for");
        Check(s.Put(d, shelf, 2, BagItems.Ruby, 1, "b", "Bram", 5, out why) == 0 && why != null && s.Put(d, shelf, -1, BagItems.Ruby, 1, "b", "Bram", 5, out _) == 1 && s.At(d, 0)?.Id == BagItems.Ruby, "a taken place is taken, else the first free one");
        Check(s.Put(d, shelf, 3, BagItems.Ruby, 1, "b", "Bram", 5, out _) == 0 && s.Put(d, shelf, -1, BagItems.Apple, 1, "b", "Bram", 5, out _) == 1 && s.Put(d, shelf, -1, BagItems.Apple, 1, "b", "Bram", 5, out why) == 0 && why != null, "no more places than it has");
        Check(s.TakeProblem(d, shelf, 2, "b") != null && s.TakeProblem(d, shelf, 2, "a") == null, "only who put it there takes it off");

        // a lock on a chest
        var c = new Stores();
        c.Put(k, chest, -1, BagItems.Apple, 5, "a", "Anna", 1, out _); c.Put(k, chest, -1, BagItems.Pearl, 2, "b", "Bram", 1, out _);
        Check(c.Turn(k, "a", true) != null && !c.Barred(k, "b"), "without a lock nobody locks a chest");
        Check(c.Fit(d, shelf, "a", "Anna", Stores.LockCost) != null && c.Fit(k, chest, "a", "Anna", Stores.LockCost - 1) != null && c.LockOn(k) == null, "a lock goes on a chest only, and is paid for");
        Check(c.Fit(k, chest, "a", "Anna", Stores.LockCost) == null && c.LockOn(k).Shut && c.Fit(k, chest, "b", "Bram", Stores.LockCost) != null && c.LockOn(k).Owner == "a", "one lock to a chest, locked as it goes on");
        Check(c.Barred(k, "b") && !c.Barred(k, "a") && !c.ShutOut(k, "b") && c.ShutOut(k, "c"), "it keeps everybody else out, but for what is theirs");
        Check(c.TakeProblem(k, chest, 0, "b") != null && c.TakeProblem(k, chest, 1, "b") == null && c.TakeProblem(k, chest, 1, "a") == null, "from a locked chest others take only their own");
        Check(c.Put(k, chest, -1, BagItems.Pearl, 1, "b", "Bram", 1, out why) == 0 && why != null && c.Put(k, chest, -1, BagItems.Pearl, 1, "a", "Anna", 1, out _) == 1, "nor do they put anything in");
        Check(c.Turn(k, "b", false) != null && c.LockOn(k).Shut && c.Turn(k, "a", false) == null && !c.Barred(k, "b") && c.TakeProblem(k, chest, 0, "b") == null, "only whose lock it is unlocks it, and then it is everybody's again");
        c.Turn(k, "a", true);
        var c2 = new Stores(); c2.Load(System.Text.Json.Nodes.JsonNode.Parse(c.ToJson().ToJsonString()));
        Check(c2.Barred(k, "b") && c2.LockOn(k).By == "Anna" && c2.LockOn(k).Paid == Stores.LockCost && c2.ToJson().ToJsonString() == c.ToJson().ToJsonString() && c2.Keys.Count() == c.Keys.Count(), "a lock is saved with the stores");
        c2.Unpack(Stores.LockKey(k), c.Pack(Stores.LockKey("plot_9|1")));
        Check(c2.LockOn(k) == null && c2.In(k).Count == 3, "a lock that is gone is told as well, and leaves the things alone");
        Check(c.LostLocks("plot_1", null).Single() == k && c.LostLocks("plot_2", null).Count == 0 && c.DropLock(k).Count == 2 && c.LockOn(k) == null && c.In(Stores.Owed("a")).Single().Count == Stores.LockCost && c.DropLock(k).Count == 0, "the chest gone, the lock is paid back, once");
        c.Fit(k, chest, "a", "Anna", Stores.LockCost); c.Clear();
        Check(c.LockOn(k) == null, "a new world has no locks");

        // text and back
        var back = new Stores(); back.Load(System.Text.Json.Nodes.JsonNode.Parse(s.ToJson().ToJsonString()));
        Check(back.ToJson().ToJsonString() == s.ToJson().ToJsonString() && back.At(d, 2).By == "Anna" && back.At(d, 2).Day == 5, "the stores read as they were written");
        back.Unpack(k, System.Text.Json.Nodes.JsonNode.Parse("[{\"at\":1,\"id\":\"apple\",\"n\":3},{\"at\":1,\"id\":\"pearl\"},{\"at\":-2,\"id\":\"pearl\"},{\"id\":\"\"},7,{\"at\":4,\"id\":\"pearl\",\"n\":0}]"));
        Check(back.In(k).Count == 1 && back.At(k, 1).Count == 3, "what does not read is left out");
        back.Unpack(k, null);
        Check(back.Empty(k) && !back.Keys.Contains(k), "an empty store is none");

        // the furniture goes: everybody gets their own back
        int things = s.In(k).Concat(s.In(d)).Sum(x => x.Count);
        var m = new LotModel(8, 8);
        m.AddRoom(0, new Rect(1, 1, 6, 5), "living");
        Check(s.Lost("plot_1", m).Count == 2 && s.Lost("plot_2", m).Count == 0, "stores without their furniture are lost");
        var touched = s.Spill(k).Concat(s.Spill(d)).ToHashSet();
        Check(touched.SetEquals(new[] { k, d, Stores.Owed("a"), Stores.Owed("b") }) && s.Empty(k) && s.Empty(d) && s.In(Stores.Owed("a")).Concat(s.In(Stores.Owed("b"))).Sum(x => x.Count) == things, "nothing is lost when a store goes");
        s.Owe("a", Stores.Coins, 250); s.Owe("a", Stores.Coins, 120); s.Owe(null, Stores.Coins, 5);
        var coins = s.In(Stores.Owed("a")).Single(x => x.Id == Stores.Coins);
        Check(coins.Count == 370 && s.TakeProblem(Stores.Owed("a"), null, coins.At, "b") != null && s.TakeProblem(Stores.Owed("a"), null, coins.At, "a") == null && s.Take(Stores.Owed("a"), coins.At, 370) == 370, "coins are owed too, to one only");

        // buying
        var before = m.Props.Select(p => (p.Uid, p.Id)).ToList();
        var bought = m.AddProp("show_plinth", 0, 3, 3, 0); m.AddProp("table", 0, 4, 2, 0);
        Check(bought != null && Stores.Bought(before, m).Single() == bought && Stores.Bought(m.Props.Select(p => (p.Uid, p.Id)), m).Count == 0, "what is new and has a price is bought");
        bought.Buyer = "a";
        var again = LotModel.FromJson(m.ToJson());
        Check(again.PropById(bought.Uid).Buyer == "a" && again.Props.Count(p => p.Buyer != null) == 1 && !new LotModel(3, 3).ToJson().ToJsonString().Contains("buyer"), "who paid is saved with it");
        Check(m.MoveProp(bought.Uid, 0, 2, 3, 0) && Stores.Bought(again.Props.Select(p => (p.Uid, p.Id)), m).Count == 0 && s.Lost("plot_1", m).Count == 0, "moving it costs nothing");
        var bag = new Bag(); var key = bag.Key;
        Check(key.Length > 6 && bag.Key == key && Bag.FromJson(bag.ToJson()).Key == key && new Bag().Key != key, "a bag knows whose it is, always");

        // the pieces: the plinth is the first one can afford, and nobody gets one for nothing
        var shows = PropInfos.All.All.Where(p => p.Shows > 0).ToList();
        Check(shows.Count == 5 && shows.All(p => p.Cost > 0 && p.Holds == 0) && shows.Select(p => p.Cost).Distinct().Count() == 5 && PropInfos.All.All.All(p => p.Cost == 0 || p.Shows > 0), "every showpiece has its price, and nothing else has one");
        var free = new List<string>();
        for (int seed = 0; seed < 60; seed++)
        {
            var r = new LotModel(16, 14) { Sea = seed % 5 == 4 };
            Templates.Apply(r, RandomBuilding.Id, seed);
            free.AddRange(r.Props.Where(p => PropInfos.Get(p.Id).Cost > 0).Select(p => p.Id));
        }
        foreach (var t in Templates.All.All)
        {
            var r = new LotModel(16, 14); Templates.Apply(r, t.Id, 5); Furnisher.FurnishAll(r, 9);
            free.AddRange(r.Props.Where(p => PropInfos.Get(p.Id).Cost > 0).Select(p => p.Id));
        }
        Check(free.Count == 0, $"no ready-made or rolled building comes with something one pays for ({string.Join(", ", free.Distinct())})");
    }
}
