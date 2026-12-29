// Chests one can keep things in, and furniture to show things off on. A chest (PropInfo.Holds) has pockets like the bag's,
// open to whoever comes by it, till somebody buys a lock for it and locks it; a showpiece (PropInfo.Shows: the trophy board, the plinth, the shelf, the glass case, the
// cabinet; Building/PropMeshes.Show.cs) has places where one thing each stands for everybody to see, under the name of
// whoever put it there, and only they take it off again. E at either opens the page (StoreScreen.cs).
// The showpieces are the furniture that costs something (PropInfo.Cost): the coins leave the purse when it is put down
// (LotsFeature.Settle) and come back when it goes, however it goes.
//
// What lies where is the living world's (SharedWorld, Model/Stores.cs): the authority keeps it and saves it with the world, a
// follower asks (store_do) and is told what came of it (store_did), and every store that changes goes to everybody as it is
// (store), a newcomer gets all of them (stores). The bags are each player's own files, so a thing must never be in both or
// in neither: what one puts in leaves the bag first and comes back if it was not taken, what one takes out comes into the
// bag once the authority says so. One request is on its way at a time, asked again with the same number when no answer
// comes, and the authority answers a number it has seen before with what it said then.
// What is owed to somebody (coins for furniture that went, things that stood on it) waits in the world till they are there
// and have room (Claim). Who somebody is goes by their bag (Bag.Key), not their name.
// What it looks like on the furniture is StorageFeature.Looks.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Bags;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Storage.Model;
using Hearthwick.UI;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Storage
{
    /// <summary>A chest or a showpiece on a lot, as something E is used on.</summary>
    public sealed class StoreSpot : IInteractable
    {
        public readonly StorageFeature Feature;
        public readonly LotNode Lot;
        public readonly Prop Prop;
        public readonly PropInfo Info;
        public readonly string Key;
        /// <summary>The furniture's place in the world.</summary>
        public readonly Transform3D At;
        readonly HashSet<int> rooms;
        readonly Vector3 middle, mark;

        public StoreSpot(StorageFeature f, LotNode lot, Prop p)
        {
            Feature = f; Lot = lot; Prop = p;
            Info = PropInfos.Get(p.Id);
            Key = Stores.Key(lot.Site.Id, p.Uid);
            var local = BuildingMesher.PropTransform(lot.Model, p);
            At = new Transform3D(new Basis(Vector3.Up, lot.GlobalRotation.Y) * local.Basis, lot.LocalToWorld(local.Origin));
            rooms = lot.Model.FootprintTiles(p).Select(t => lot.Model.RoomAt(p.Level, t.X, t.Z)).ToHashSet();
            middle = At.Origin + Vector3.Up * 0.3f;
            mark = At.Origin + Vector3.Up * (Info.Shows > 0 ? Info.Height + 0.35f : Info.Height + 0.5f);
        }

        public bool Shows => Info.Shows > 0;
        public int Places => Shows ? Info.Shows : Info.Holds;
        public string Name => Loc.T(Info.Name);
        public Vector3 InteractPoint => middle;
        public Vector3 MarkerPoint => mark;
        public float InteractRadius => Info.W > 1 ? 2.3f : 1.8f;
        IReadOnlyList<Stored> In => Feature.Stores.In(Key);
        /// <summary>The lock on it (a chest's), if somebody bought one.</summary>
        public ChestLock Lock => Feature.Stores.LockOn(Key);
        /// <summary>Locked by somebody else, with nothing of this player's in it.</summary>
        public bool ShutOut => Feature.Stores.ShutOut(Key, Feature.Me);
        public string InteractPrompt => ShutOut ? Loc.F("The {0} is locked by {1}", Name, Lock.By) : !Shows ? Loc.F("Open the {0}", Name) : In.Count == 0 ? Loc.F("Put something on the {0}", Name) : Loc.F("Look at the {0}", Name);
        public string InteractTitle => Lock is { Shut: true } l ? l.Owner == Feature.Me ? Loc.F("{0}, locked by you", Name) : Loc.F("{0}, locked by {1}", Name, l.By) : Shows && In.Count == 1 && BagItems.All.Get(In[0].Id) is BagItem i ? Loc.F("{0}, shown by {1}", Loc.T(i.Name), In[0].By) : Name;
        public string InteractVerb => !Shows ? Loc.T("Open") : In.Count == 0 ? Loc.T("Put something on show") : Loc.T("Look at it");
        public bool CanInteract(PlayerCharacter p) => !Lot.Editing && InRoom(p.GlobalPosition);
        public void Interact(PlayerCharacter p) => Feature.Open(this);

        /// <summary>Is a point in the room it stands in (or, out in the open, in no room)? Nobody reaches through a wall.</summary>
        public bool InRoom(Vector3 at)
        {
            int level = Lot.LevelAt(at);
            if (level < 0) return Prop.Level == 0 && rooms.Contains(0);
            var (x, z) = Lot.TileAt(at);
            return level == Prop.Level && rooms.Contains(Lot.Model.RoomAt(level, x, z));
        }
    }

    [GameFeature("storage", 354)]
    public sealed partial class StorageFeature : Node3D, IGameFeature, IMcpState
    {
        /// <summary>Asked again after so many seconds without an answer.</summary>
        const double Patience = 4;
        /// <summary>So many clicks may wait for the one before them.</summary>
        const int MostWaiting = 12;
        /// <summary>The others hear of what somebody shows off once in so many seconds at most.</summary>
        const double BragEvery = 60;

        GameWorld world;
        LotsFeature lots;
        StoreScreen screen;
        bool controlsWere = true, pointerWas;
        readonly HashSet<int> known = new();
        readonly Dictionary<LotNode, (int Rev, List<StoreSpot> Spots)> spots = new();
        /// <summary>The furniture somebody paid for, lot by lot, as it was last seen: what is gone is paid back.</summary>
        readonly Dictionary<string, Dictionary<long, (string Id, string Buyer)>> paid = new();

        public Stores Stores { get; } = new();
        /// <summary>Goes up whenever anything lies elsewhere than it did.</summary>
        public int Revision { get; private set; }
        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string Me => Bag?.Key;
        static double Clock => Time.GetTicksMsec() / 1000.0;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Storage";
            lots = w.Feature<LotsFeature>();
            lots.Settle = Settle;
            SharedWorld.On("store_do", Do);
            SharedWorld.OnEvent("store_did", Did);
            SharedWorld.OnEvent("store", d => { var o = JsonNode.Parse(d); Stores.Unpack((string)o["key"], o["in"]); Revision++; });
            SharedWorld.OnEvent("stores", d => { Stores.Load(JsonNode.Parse(d)); Revision++; });
            SharedWorld.OnEvent("store_shown", d =>
            {
                var o = JsonNode.Parse(d);
                if ((string)o["owner"] != Me && BagItems.All.Get((string)o["id"]) is BagItem i) world.Toast(Loc.F("{0} put something on show at {1}: {2}!", (string)o["by"], (string)o["at"], Loc.T(i.Name)));
            });
            Events.On(Events.LotChanged, o => { if (o is LotNode lot) Look(lot.Site.Id, lot.Model); });
            Events.On(Events.PlotRemoved, o => { if (o is LotSite s) { Look(s.Id, null); paid.Remove(s.Id); } });
        }

        // ---- the world's

        public JsonNode Save() => new JsonObject { ["v"] = 1, ["stores"] = Stores.ToJson() };
        public void Load(JsonNode data)
        {
            Reset();
            Stores.Load(data?["stores"]);
        }
        public void NewGame() => Reset();

        void Reset()
        {
            Close();
            GiveBack();
            Stores.Clear();
            known.Clear();
            answered.Clear();
            bragged.Clear();
            Revision++;
            paid.Clear();
            foreach (var lot in lots.Lots) paid[lot.Site.Id] = Priced(lot.Model);
        }

        static Dictionary<long, (string, string)> Priced(LotModel m) =>
            m?.Props.Where(p => p.Buyer != null).GroupBy(p => p.Uid).ToDictionary(g => g.Key, g => (g.First().Id, g.First().Buyer)) ?? new();

        /// <summary>A lot is another than it was (null: gone): what somebody paid for and is not there any more is paid back, and what
        /// stood on or lay in furniture that went goes back to whose it is. Everybody keeps count, the authority pays.</summary>
        void Look(string lot, LotModel m)
        {
            paid.TryGetValue(lot, out var had);
            var now = paid[lot] = Priced(m);
            if (SharedWorld.Follower) return;
            var changed = new HashSet<string>();
            foreach (var (uid, (id, buyer)) in had ?? new())
            {
                if (now.TryGetValue(uid, out var still) && still.Item1 == id || PropInfos.Get(id) is not { Cost: > 0 } info) continue;
                Stores.Owe(buyer, Stores.Coins, info.Cost, world.Time.Day);
                changed.Add(Stores.Owed(buyer));
            }
            foreach (var key in Stores.Lost(lot, m)) changed.UnionWith(Stores.Spill(key));
            foreach (var key in Stores.LostLocks(lot, m)) changed.UnionWith(Stores.DropLock(key, world.Time.Day));
            foreach (var key in changed) Spread(key);
        }

        /// <summary>As the authority: a store changed, everybody gets it as it is now.</summary>
        void Spread(string key)
        {
            Revision++;
            SharedWorld.Tell(null, "store", new JsonObject { ["key"] = key, ["in"] = Stores.Pack(key) }.ToJsonString());
        }

        /// <summary>As the authority: coins somebody gets back (what they gave for something that is not built after all), once they are there.</summary>
        public void Repay(string who, int coins)
        {
            if (SharedWorld.Follower || string.IsNullOrEmpty(who) || coins <= 0) return;
            Stores.Owe(who, Stores.Coins, coins, world.Time.Day);
            Spread(Stores.Owed(who));
        }

        // ---- buying furniture (LotsFeature.Settle)

        Refusal? Settle(LotNode lot, IReadOnlyList<(long Uid, string Id)> had)
        {
            var were = had.ToDictionary(h => h.Uid, h => h.Id);
            foreach (var key in Stores.Lost(lot.Site.Id, lot.Model))
                if (were.TryGetValue(Stores.Parse(key).Uid, out var id) && PropInfos.Get(id) is { Holds: > 0 })
                    return new Refusal(Stores.Barred(key, Me) ? Loc.N("Somebody keeps things in the chest, and locked it") : Loc.N("There is something in the chest: take it out first"));
            var bought = Stores.Bought(had, lot.Model);
            if (bought.Count == 0) return null;
            int cost = bought.Sum(p => PropInfos.Get(p.Id).Cost);
            if (Bag is not Bag bag || bag.Coins < cost) return new Refusal(Loc.N("That costs {0} coins, and you have {1}"), cost, Bag?.Coins ?? 0);
            bag.Earn(-cost);
            foreach (var p in bought) p.Buyer = bag.Key;
            return null;
        }

        // ---- asking

        /// <summary>Something asked of the authority. Count: how many; what is put in is out of the bag already.</summary>
        sealed class Want
        {
            public string Req = Guid.NewGuid().ToString("N")[..10], Op, Key, Item;
            public int At, Count;
            public JsonObject ToJson(string owner, int day) => new() { ["req"] = Req, ["op"] = Op, ["key"] = Key, ["at"] = At, ["item"] = Item, ["n"] = Count, ["owner"] = owner, ["day"] = day };
        }

        readonly List<Want> waiting = new();
        double asked;
        (int, bool) session;
        /// <summary>Why the last thing asked did not happen (English), for the page and the MCP; null once something did.</summary>
        public string LastWhy { get; private set; }
        public bool Busy => waiting.Count > 0;

        /// <summary>Puts things from the bag into a store (at: which pocket, -1 any). Why not (English, Loc.N), or null: on its way.</summary>
        public string Put(StoreSpot s, string item, int count, int at = -1)
        {
            if (Bag is not Bag bag || waiting.Count >= MostWaiting) return Loc.N("One moment...");
            count = Math.Min(count, s.Shows ? 1 : bag.Count(item));
            if (count <= 0 || !bag.Has(item)) return Loc.N("You have none of that");
            if (Stores.Problem(s.Key, s.Info, item, Me, ref at) is string why) return why;
            count = bag.Take(item, count);
            Ask(new Want { Op = "put", Key = s.Key, At = s.Shows ? at : -1, Item = item, Count = count });
            return null;
        }

        /// <summary>Takes things out of a store into the bag. Why not, or null: on its way.</summary>
        public string Take(StoreSpot s, int at, int count)
        {
            if (Bag is not Bag bag || waiting.Count >= MostWaiting) return Loc.N("One moment...");
            if (Stores.TakeProblem(s.Key, s.Info, at, Me) is string why) return why;
            var here = Stores.At(s.Key, at);
            // (what is on its way into the bag already takes room as well)
            int room = bag.Room(here.Id) - waiting.Where(w => w.Op == "take" && w.Item == here.Id).Sum(w => w.Count);
            int left = here.Count - waiting.Where(w => w.Op == "take" && w.Key == s.Key && w.At == at).Sum(w => w.Count);
            if (left <= 0) return Loc.N("One moment...");
            if (room <= 0) return Loc.N("There's no more room for that in your bag");
            Ask(new Want { Op = "take", Key = s.Key, At = at, Item = here.Id, Count = Math.Min(count, Math.Min(left, room)) });
            return null;
        }

        /// <summary>Buys a lock for a chest, which is locked with it at once. Why not, or null: on its way.</summary>
        public string Fit(StoreSpot s)
        {
            if (Bag is not Bag bag || waiting.Count >= MostWaiting) return Loc.N("One moment...");
            if (Stores.FitProblem(s.Key, s.Info) is string why) return why;
            if (bag.Coins < Stores.LockCost) return Loc.N("You don't have the coins for a lock");
            bag.Earn(-Stores.LockCost);
            Ask(new Want { Op = "fit", Key = s.Key, At = -1, Item = Stores.Coins, Count = Stores.LockCost });
            return null;
        }

        /// <summary>Locks a chest with one's own lock, or unlocks it. Why not, or null: on its way.</summary>
        public string Turn(StoreSpot s, bool shut)
        {
            if (waiting.Count >= MostWaiting) return Loc.N("One moment...");
            if (Stores.TurnProblem(s.Key, Me) is string why) return why;
            Ask(new Want { Op = shut ? "lock" : "unlock", Key = s.Key, At = -1, Count = 1 });
            return null;
        }

        void Ask(Want w)
        {
            waiting.Add(w);
            if (waiting.Count == 1) Send();
        }

        void Send()
        {
            if (waiting.Count == 0) return;
            asked = Clock;
            session = (SharedWorld.MyId, SharedWorld.Follower);
            var arg = waiting[0].ToJson(Me, world.Time.Day).ToJsonString();
            if (!SharedWorld.Ask("store_do", arg)) Do(world.Player, arg);
        }

        /// <summary>The authority's answer to the first in the row.</summary>
        void Did(string data)
        {
            var o = JsonNode.Parse(data);
            if (waiting.Count == 0 || (string)o["req"] != waiting[0].Req) return;
            var w = waiting[0];
            waiting.RemoveAt(0);
            int n = (int?)o["n"] ?? 0;
            LastWhy = (string)o["why"];
            bool owed = Stores.IsOwed(w.Key);
            switch (w.Op)
            {
                case "put":
                    Back(w.Item, w.Count - n);
                    if (n > 0 && Spot(w.Key) is { Shows: true }) world.Feature<Journal.JournalFeature>()?.Deed("on_show");
                    break;
                case "fit":
                    if (n < w.Count) Bag.Earn(w.Count - n);   // (somebody was quicker)
                    break;
                case "take" when w.Item == Stores.Coins:
                    if (n > 0) { Bag.Earn(n); world.Toast(Loc.F("{0} coins are back in your purse", n)); }
                    break;
                case "take":
                    Back(w.Item, n);
                    if (owed && n > 0) world.Toast(Loc.F("Back in your bag: {0}", Loc.T(BagItems.All.Get(w.Item).Name)));
                    break;
            }
            Revision++;
            Send();
        }

        /// <summary>Things into the bag; what there is no room for any more (the player found some meanwhile) the world keeps for them.</summary>
        void Back(string item, int count)
        {
            if (count <= 0) return;
            var p = world.Player.GlobalPosition;
            int left = count - Bag.Put(item, count, world.Time.Day, WorldLayout.RegionAt(new P2(p.X, p.Z)));
            if (left > 0) waiting.Add(new Want { Op = "owe", Key = Stores.Owed(Me), At = -1, Item = item, Count = left });
        }

        /// <summary>Into another game, or out of one: what was on its way in is in the bag again.</summary>
        void GiveBack()
        {
            var were = waiting.ToList();
            waiting.Clear();
            foreach (var w in were.Where(w => w.Op == "fit")) Bag?.Earn(w.Count);
            foreach (var w in were) if (w.Op is "put" or "owe") Bag?.Put(w.Item, w.Count, world.Time.Day);
        }

        /// <summary>What the world owes this player, as soon as there is room for it.</summary>
        void Claim()
        {
            if (waiting.Count > 0 || SharedWorld.LocalAbsent || Bag is not Bag bag) return;
            string key = Stores.Owed(Me);
            foreach (var s in Stores.In(key))
            {
                int n = s.Id == Stores.Coins ? s.Count : Math.Min(s.Count, bag.Room(s.Id));
                if (n <= 0) continue;
                Ask(new Want { Op = "take", Key = key, At = s.At, Item = s.Id, Count = n });
                return;
            }
        }

        // ---- answering, as the game that keeps the stores (alone: this one)

        /// <summary>The last answer each player got: asked again (the answer was late), they get the same.</summary>
        readonly Dictionary<string, (string Req, string Answer)> answered = new();
        readonly Dictionary<string, double> bragged = new();

        void Do(IAvatar who, string arg)
        {
            var o = JsonNode.Parse(arg);
            string req = (string)o["req"], op = (string)o["op"], key = (string)o["key"], item = (string)o["item"], owner = (string)o["owner"];
            int at = (int?)o["at"] ?? -1, count = (int?)o["n"] ?? 0, day = (int?)o["day"] ?? 1;
            if (string.IsNullOrEmpty(req) || string.IsNullOrEmpty(owner) || string.IsNullOrEmpty(key) || count <= 0) return;
            if (answered.TryGetValue(owner, out var last) && last.Req == req) { SharedWorld.Tell(who, "store_did", last.Answer); return; }
            int n = 0;
            string why = null;
            var (lotId, uid) = Stores.Parse(key);
            var lot = Stores.IsOwed(key) ? null : lots.Find(lotId ?? "");
            var info = PropInfos.Get(lot?.Model.PropById(uid)?.Id);
            switch (op)
            {
                case "put":
                    if (info == null) { why = Loc.N("It is not there any more"); break; }
                    n = Stores.Put(key, info, at, item, count, owner, who.DisplayName ?? "", day, out why);
                    if (n > 0 && info.Shows > 0 && (!bragged.TryGetValue(owner, out double then) || Clock - then > BragEvery))
                    {
                        bragged[owner] = Clock;
                        var brag = new JsonObject { ["owner"] = owner, ["by"] = who.DisplayName, ["at"] = lot.Site.Name, ["id"] = item }.ToJsonString();
                        SharedWorld.Tell(null, "store_shown", brag);
                        SharedWorld.HandleEvent("store_shown", brag);
                    }
                    break;
                case "take":
                    why = Stores.TakeProblem(key, info, at, owner);
                    if (why == null && Stores.At(key, at).Id != item) why = Loc.N("It is not there any more");
                    if (why == null) n = Stores.Take(key, at, count);
                    break;
                case "fit":
                    if (info == null) { why = Loc.N("It is not there any more"); break; }
                    if ((why = Stores.Fit(key, info, owner, who.DisplayName ?? "", count)) == null) n = count;
                    break;
                case "lock" or "unlock":
                    if ((why = Stores.Turn(key, owner, op == "lock")) == null) n = 1;
                    break;
                case "owe" when key == Stores.Owed(owner) && BagItems.All.Has(item):
                    Stores.Owe(owner, item, n = count, day);
                    break;
            }
            if (n > 0) Spread(op is "fit" or "lock" or "unlock" ? Stores.LockKey(key) : key);
            var answer = new JsonObject { ["req"] = req, ["n"] = n, ["why"] = why }.ToJsonString();
            answered[owner] = (req, answer);
            SharedWorld.Tell(who, "store_did", answer);
        }

        // ---- every frame

        double claimAt;

        public void Tick(double delta)
        {
            if (screen == null && UiRoot.Instance != null)
            {
                screen = new StoreScreen { Name = "Store", Feature = this };
                UiRoot.Instance.AddScreen(screen);
            }
            if (!SharedWorld.Follower)
            {
                // a newcomer hears what lies where
                string all = null;
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId)) SharedWorld.Tell(o, "stores", all ??= Stores.ToJson().ToJsonString());
                SharedWorld.KeepPresent(known);
            }
            else if (known.Count > 0) known.Clear();
            if (waiting.Count > 0 && session != (SharedWorld.MyId, SharedWorld.Follower)) GiveBack();
            if (waiting.Count > 0 && Clock - asked > Patience) Send();
            if (Clock > claimAt) { claimAt = Clock + 1; if (world.Mode is GameMode.Play or GameMode.Build) Claim(); }
            Find();
            Draw((float)delta);
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || world.Player.Fainted || !Spots.Contains(screen.With)) Close();
            else if (screen.With.ShutOut) { world.Toast(Loc.F("{0} locked the chest", screen.With.Lock.By)); Close(); }
            else world.InteractUsed = true;
        }

        // ---- the chests and showpieces there are

        public IEnumerable<StoreSpot> Spots => spots.Values.SelectMany(s => s.Spots);
        public StoreSpot Spot(string key) => Spots.FirstOrDefault(s => s.Key == key);

        /// <summary>Goes over the lots that changed. (The dwarves' own homes have chests of their own, which are theirs.)</summary>
        void Find()
        {
            LotNode gone = null;
            foreach (var l in spots.Keys) if (!IsInstanceValid(l) || !lots.Lots.Contains(l)) { gone = l; break; }
            if (gone != null) { Forget(spots[gone].Spots); spots.Remove(gone); }   // (one a frame)
            foreach (var lot in lots.Lots)
            {
                if (lot.Site.Halls && !lot.Site.Custom) continue;
                bool had = spots.TryGetValue(lot, out var s);
                if (had && s.Rev == lot.Revision) continue;
                if (had) Forget(s.Spots);
                Look(lot);
            }
        }

        /// <summary>Finds a lot's anew. (By itself: what the lambdas in it hold is made as it begins, and it was made for every lot every
        /// frame, a third of all the garbage there was while one stood still.)</summary>
        void Look(LotNode lot)
        {
            var now = lot.Model.Props.Where(p => Stores.Keeps(p.Id)).Select(p => new StoreSpot(this, lot, p)).ToList();
            spots[lot] = (lot.Revision, now);
            foreach (var n in now) world.Interactables.Add(n);
            if (screen?.With is StoreSpot open && open.Lot == lot) screen.With = now.FirstOrDefault(n => n.Key == open.Key) ?? open;
            Revision++;
        }

        void Forget(List<StoreSpot> gone) { foreach (var g in gone) world.Interactables.Remove(g); }

        // ---- the page

        public bool IsOpen => screen != null && screen.Visible;

        public void Open(StoreSpot s)
        {
            if (AgentMode.Active) { world.Toast($"The {s.Info.Name} is in front of you: store_list says what is on it or in it, store_put and store_take move things."); return; }
            if (screen == null || IsOpen) return;
            if (s.ShutOut) { world.Toast(Loc.F("It is locked. Only {0} can open it.", s.Lock.By)); return; }
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
            screen.Open(s);
        }

        public void Close()
        {
            if (!IsOpen) return;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
        }

        // ---- MCP

        public string StateKey => "storage";
        public JsonNode McpState() => new JsonObject { ["open"] = IsOpen ? screen.With.Key : null, ["near"] = Near()?.Key, ["waiting"] = waiting.Count };

        Vector3 Here => world.Player.GlobalPosition;
        bool Reached(StoreSpot s) => new Vector2(s.InteractPoint.X - Here.X, s.InteractPoint.Z - Here.Z).Length() <= s.InteractRadius && s.CanInteract(world.Player);
        StoreSpot Near() => Spots.Where(Reached).OrderBy(s => s.InteractPoint.DistanceTo(Here)).FirstOrDefault();

        JsonObject Row(StoreSpot s) => new()
        {
            ["store"] = s.Key, ["kind"] = s.Shows ? "showpiece" : "chest", ["prop"] = s.Prop.Id, ["name"] = s.Info.Name, ["lot"] = s.Lot.Site.Id, ["lot_name"] = s.Lot.Site.Name, ["level"] = s.Prop.Level,
            ["x"] = Math.Round(s.InteractPoint.X, 1), ["z"] = Math.Round(s.InteractPoint.Z, 1), ["distance"] = Math.Round(s.InteractPoint.DistanceTo(Here), 1), ["in_reach"] = Reached(s),
            ["places"] = s.Places, ["free"] = Stores.Barred(s.Key, Me) ? null : s.Places - Stores.In(s.Key).Count, ["yours"] = s.Prop.Buyer != null && s.Prop.Buyer == Me,
            ["lock"] = s.Lock is ChestLock l ? new JsonObject { ["by"] = l.By, ["yours"] = l.Owner == Me, ["locked"] = l.Shut } : null,
            // (nobody looks into a locked chest: only what is their own in it)
            ["things"] = new JsonArray(Stores.In(s.Key).Where(t => t.Owner == Me || !Stores.Barred(s.Key, Me)).Select(t => (JsonNode)new JsonObject
            {
                ["at"] = t.At, ["item"] = t.Id, ["name"] = BagItems.All.Get(t.Id)?.Name ?? t.Id, ["count"] = t.Count, ["by"] = t.By, ["yours"] = t.Owner == Me, ["day"] = t.Day,
            }).ToArray()),
        };

        /// <summary>The store a tool means, with the player at it.</summary>
        async System.Threading.Tasks.Task<StoreSpot> At(McpCtx c, McpArgs a)
        {
            string q = a.Str("store");
            var s = q != null ? Spot(q) : a.Bool("go", false) ? Spots.OrderBy(x => x.InteractPoint.DistanceTo(Here)).FirstOrDefault() : Near();
            if (s == null) throw new McpToolException(q != null ? $"no chest or showpiece '{q}' (store_list)" : "no chest or showpiece in reach: walk up to one first (store_list)");
            if (a.Bool("go", false))
            {
                Close();
                float yaw = s.At.Basis.GetEuler().Y;
                var stand = s.At * new Vector3(0, 0, -(s.Info.D * BuildingDims.Tile * 0.5f + 0.45f));
                world.Player.Teleport(stand + Vector3.Up * 0.1f, yaw + Mathf.Pi);
                c.W.Cam.Yaw = yaw + Mathf.Pi; c.W.Cam.Pitch = 0.2f; c.W.Cam.Snap();
                await c.Frames(8);
            }
            if (!Reached(s)) throw new McpToolException($"the {s.Info.Name} is {s.InteractPoint.DistanceTo(Here):0.#} m away{(s.InRoom(Here) ? "" : ", in another room")}: walk up to it first (x {s.InteractPoint.X:0.#}, z {s.InteractPoint.Z:0.#})");
            return s;
        }

        /// <summary>Waits till what was asked is done, and says how it went.</summary>
        async System.Threading.Tasks.Task<McpToolResult> Done(McpCtx c, StoreSpot s, string item, int before)
        {
            for (int i = 0; i < 900 && Busy; i++) await c.Frames(1);
            await c.Frames(2);
            if (Busy) throw new McpToolException("no answer yet: look at bag_list and store_list in a moment");
            int moved = Math.Abs(Bag.Count(item) - before);
            if (moved == 0) throw new McpToolException(LastWhy ?? "nothing was moved");
            return McpToolResult.Json(new JsonObject { ["item"] = item, ["moved"] = moved, ["in_bag"] = Bag.Count(item), ["store"] = Row(Spot(s.Key) ?? s) });
        }

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("store_list", "The chests and showpieces in the houses round the player, nearest first: where each stands (x, z), what is in it and who put it there. A chest has pockets for things out of the bag, " +
                "open to everybody unless whoever bought the lock on it (store_lock) has locked it; a showpiece (trophy board, plinth, shelf, glass case, treasure cabinet: bought with coins in build mode, build_catalog says for how much) has places to show off a thing for all to see, and only who put it there takes it off. " +
                "Move things with store_put and store_take. within: metres (default 40).", S.Object(("within", S.Num("Metres (default 40).", 1, 60)), ("lot", S.Str("Only on this lot.")), ("all", S.Bool("However far (for tests)."))), (c, a) =>
            {
                float within = a.Bool("all", false) ? float.MaxValue : (float)a.Num("within", 40);
                return McpToolResult.Json(new JsonObject
                {
                    ["coins"] = Bag?.Coins ?? 0,
                    ["stores"] = new JsonArray(Spots.Where(s => s.InteractPoint.DistanceTo(Here) <= within && (a.Str("lot") is not string l || string.Equals(l, s.Lot.Site.Id, StringComparison.OrdinalIgnoreCase)))
                        .OrderBy(s => s.InteractPoint.DistanceTo(Here)).Select(s => (JsonNode)Row(s)).ToArray()),
                });
            });

            r.Add("store_put", "Puts things from the bag (bag_list) into a chest, or one on a showpiece for all to see, at the player's side. store: which (store_list; default the nearest in reach).", S.Object(
                ("item", S.Str("The thing's id.")), ("count", S.Num("How many (default 1).", 1, 99)), ("store", S.Str("Which chest or showpiece.")), ("at", S.Int("Which place of a showpiece (from 0; default the first free one).", 0, 23)), ("go", S.Bool("Go there first (for tests)."))), async (c, a) =>
            {
                string item = a.ReqStr("item");
                var s = await At(c, a);
                int before = Bag.Count(item);
                if (Put(s, item, (int)a.Num("count", 1), a.Int("at", -1)) is string why) throw new McpToolException(why);
                return await Done(c, s, item, before);
            }, mutates: true);

            r.Add("store_take", "Takes things out of a chest or off a showpiece at the player's side, into the bag. item: which thing, or at: which pocket (store_list). In a shared world what others put in a chest is theirs: ask before you take it.", S.Object(
                ("item", S.Str("The thing's id.")), ("at", S.Int("Or the pocket it is in.", 0, 23)), ("count", S.Num("How many (default 1).", 1, 99)), ("store", S.Str("Which chest or showpiece (default the nearest in reach).")), ("go", S.Bool("Go there first (for tests)."))), async (c, a) =>
            {
                var s = await At(c, a);
                var here = Stores.In(s.Key).Where(t => a.OptInt("at") is int at ? t.At == at : t.Id == a.ReqStr("item")).OrderBy(t => t.Owner == Me ? 0 : 1).FirstOrDefault() ?? throw new McpToolException("that is not in it (store_list)");
                string item = here.Id;
                int before = Bag.Count(item);
                if (Take(s, here.At, (int)a.Num("count", 1)) is string why) throw new McpToolException(why);
                return await Done(c, s, item, before);
            }, mutates: true);

            r.Add("store_lock", $"Locks the chest at the player's side, so that nobody else can open it, or unlocks it (locked: false). Only with a lock of one's own on it: buy=true buys one for {Stores.LockCost} coins and locks the chest at once " +
                "(the coins come back when the chest is taken away). Whoever has things of their own in it can still take those out.", S.Object(
                ("locked", S.Bool("Lock it (default) or unlock it.")), ("buy", S.Bool("Buy a lock if there is none on it.")), ("store", S.Str("Which chest (store_list; default the nearest in reach).")), ("go", S.Bool("Go there first (for tests)."))), async (c, a) =>
            {
                var s = await At(c, a);
                bool shut = a.Bool("locked", true);
                if (s.Lock == null && !s.Shows && !(shut && a.Bool("buy", false))) throw new McpToolException($"there is no lock on it: buy=true buys one for {Stores.LockCost} coins (you have {Bag?.Coins ?? 0})");
                if ((s.Lock == null ? Fit(s) : Turn(s, shut)) is string why) throw new McpToolException(why);
                for (int i = 0; i < 900 && Busy; i++) await c.Frames(1);
                await c.Frames(2);
                if (Busy) throw new McpToolException("no answer yet: look at store_list in a moment");
                if (LastWhy != null) throw new McpToolException(LastWhy);
                return McpToolResult.Json(new JsonObject { ["coins"] = Bag.Coins, ["store"] = Row(Spot(s.Key) ?? s) });
            }, mutates: true);

            r.Add("store_open", "Opens a chest's or showpiece's page as the interact key does (for tests); open=false shuts it.", S.Object(
                ("store", S.Str("Which (store_list; default the nearest).")), ("go", S.Bool("Go there first.")), ("open", S.Bool("Open (default) or shut."))), async (c, a) =>
            {
                if (!a.Bool("open", true)) Close();
                else Open(await At(c, a));
                await c.Frames(3);
                return McpToolResult.Json(McpState());
            }, mutates: true);
        }
    }
}
