// Using the things in a house (what each is good for: Model/Uses.cs; the list in words: docs/furniture.md). Walk up to one and press E:
// fires and lamps are put out and lit, books read, letters written, anvils hammered on, barrels drunk from, rugs looked under.
//
// Every lot near the player has its UseSpots (UseSpot.cs), made anew when it changes. What takes a moment is a pose of the rig
// (RigPose.Read, Work, Drink, Water, Reach, Hammer, Eat), so the other players see it done, and what is held in it is drawn for
// everybody (HouseholdFeature.Look.cs); walking off ends it and nothing is lost. What one gets (a thing, coins, a one-star boost) is
// one's own: a group of furniture gives once a trade day, noted in the bag's file as a sale to "home" is (Bag.NoteSale).
// Which fires and lamps are out and what is on the chalkboards is the world's (Model/HomeState.cs): the authority keeps it and saves
// it with the world (request home_do; events home, homes: docs/multiplayer.md), LotNode.SetOut shows it.
// HomeScreen.cs is the page of those that need one. MCP: use_list, use_object, game_state.household.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Bags;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Caves;
using Hearthwick.Characters;
using Hearthwick.Cooking;
using Hearthwick.Cooking.Model;
using Hearthwick.Core;
using Hearthwick.Friends;
using Hearthwick.Friends.Model;
using Hearthwick.Household.Model;
using Hearthwick.Journal;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Runestones;
using Hearthwick.Runestones.Model;
using Hearthwick.Trade;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Household
{
    [GameFeature("household", 355)]
    public sealed partial class HouseholdFeature : Node3D, IGameFeature, IActionSource, IMapMarks, IMcpState
    {
        /// <summary>The furniture of a lot this near (metres from its edge) can be used, and of one that far no longer.</summary>
        const float Within = 26f, Beyond = 40f;
        /// <summary>The journal's places for caves a globe told of (then the cave's name).</summary>
        public const string ToldCave = "told:cave:";

        GameWorld world;
        LotsFeature lots;
        HomeScreen screen;
        bool controlsWere = true, pointerWas, crowded;
        float lookT;
        readonly HashSet<int> known = new();
        readonly Dictionary<LotNode, (int Rev, List<UseSpot> Spots)> spots = new();

        public HomeState State { get; } = new();
        /// <summary>Goes up with every fire, lamp and board that changes.</summary>
        public int Revision { get; private set; }

        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        JournalFeature Journal => world.Feature<JournalFeature>();
        FriendsFeature Friends => world.Feature<FriendsFeature>();
        int TradeDay => Market.Day(world.Time.Day, world.Time.Hour);
        string DayKey => Market.DayKey(WorldLayout.Seed, TradeDay);
        /// <summary>Has the player had what this group of furniture gives today?</summary>
        public bool Spent(string group) => group != null && Bag != null && Bag.Sold(DayKey, Uses.Home, group) > 0;
        void Spend(string group) { if (group != null) Bag.NoteSale(DayKey, Uses.Home, group, 1); }

        public IEnumerable<UseSpot> Spots => spots.Values.SelectMany(s => s.Spots);
        public bool IsOpen => screen != null && screen.Visible;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Household";
            lots = w.Feature<LotsFeature>();
            SharedWorld.On("home_do", Do);
            SharedWorld.OnEvent("home", d => { var o = JsonNode.Parse(d); Apply((string)o["lot"], (long?)o["uid"] ?? 0, (bool?)o["out"], (string)o["text"]); });
            SharedWorld.OnEvent("homes", d => { State.Load(JsonNode.Parse(d)); Revision++; });
            Events.On(Events.LotChanged, o => { if (o is LotNode lot) Prune(lot.Site.Id, lot.Model); });
            Events.On(Events.PlotRemoved, o => { if (o is LotSite s) Prune(s.Id, null); });
            BuildLook();
        }

        // ---------------------------------------------------------------- the world's: what is out, what is written

        public JsonNode Save() => State.ToJson();
        public void Load(JsonNode data) { NewGame(); State.Load(data); Revision++; }
        public void NewGame()
        {
            Close(); Stop();
            State.Clear(); known.Clear();
            Revision++;
            if (world.Player != null) world.Player.Fodder = 0;
        }

        void Prune(string lot, LotModel m)
        {
            // (everybody drops what is gone, each by themselves: they all hear of the lot)
            if (State.Prune(lot, m)) Revision++;
        }

        /// <summary>Asks for a fire or a lamp to be out (or lit), or for a line on a board.</summary>
        void Ask(UseSpot s, bool? isOut, string text)
        {
            var o = new JsonObject { ["lot"] = s.LotId, ["uid"] = s.Prop.Uid };
            if (isOut is bool q) o["out"] = q; else o["text"] = text ?? "";
            string arg = o.ToJsonString();
            if (!SharedWorld.Ask("home_do", arg)) Do(world.Player, arg);
        }

        void Do(IAvatar who, string arg)
        {
            var o = JsonNode.Parse(arg);
            string lot = (string)o["lot"]; long uid = (long?)o["uid"] ?? 0;
            var kind = Uses.Of(lots.Find(lot ?? "")?.Model.PropById(uid)?.Id)?.Kind;
            bool? isOut = (bool?)o["out"];
            if (isOut != null ? kind is not (UseKind.Fire or UseKind.Lamp) : kind != UseKind.Board) return;
            string text = isOut == null ? HomeState.Clean((string)o["text"]) : null;
            SharedWorld.Tell(null, "home", new JsonObject { ["lot"] = lot, ["uid"] = uid, ["out"] = isOut, ["text"] = text }.ToJsonString());
            Apply(lot, uid, isOut, text);
        }

        void Apply(string lot, long uid, bool? isOut, string text)
        {
            bool any = isOut is bool q ? State.Set(lot, uid, q) : State.Write(lot, uid, text);
            if (!any) return;
            Revision++;
            if (Spots.FirstOrDefault(s => s.LotId == lot && s.Prop.Uid == uid) is not UseSpot spot) return;
            if (isOut == true) Hiss(spot);
            else if (isOut == false) Play(Noise.Light, spot.At.Origin + Vector3.Up * 0.6f, spot.Use.Kind == UseKind.Fire ? 1f : 1.7f, spot.Use.Kind == UseKind.Fire ? 0.6f : 0.2f);
            else Play(Noise.Chalk, spot.At.Origin + Vector3.Up * 1.4f, 1f, 0.5f);
        }

        // ---------------------------------------------------------------- the furniture near the player

        /// <summary>Makes the spots of the lots that are near, and drops those of the ones that are not. The dwarves' own homes count.</summary>
        void Find()
        {
            var me = world.Player.Here;
            var at = new P2(me.X, me.Z);
            List<LotNode> gone = null;
            foreach (var l in spots.Keys) if (!IsInstanceValid(l) || l.Asleep || WorldLayout.LotDist(at, l.Site) > Beyond) (gone ??= new()).Add(l);
            if (gone != null) foreach (var l in gone) Forget(l);
            foreach (var lot in lots.Lots)
            {
                if (lot.Quenched != State.Out(lot.Site.Id) && !lot.Quenched.SetEquals(State.Out(lot.Site.Id))) lot.SetOut(State.Out(lot.Site.Id));
                if (lot.Asleep) continue;
                bool had = spots.TryGetValue(lot, out var s);
                if (had ? s.Rev == lot.Revision : WorldLayout.LotDist(at, lot.Site) > Within) continue;
                if (had) Forget(lot);
                var now = lot.Model.Props.Select(p => (p, u: Uses.Of(p.Id))).Where(x => x.u != null).Select(x => new UseSpot(this, lot, x.p, x.u)).ToList();
                spots[lot] = (lot.Revision, now);
                world.Interactables.AddRange(now);
            }
        }

        void Forget(LotNode lot)
        {
            foreach (var s in spots[lot].Spots) world.Interactables.Remove(s);
            spots.Remove(lot);
        }

        /// <summary>Is the player at a table to eat at?</summary>
        public bool AtTable
        {
            get
            {
                var p = world.Player.GlobalPosition;
                foreach (var (_, l) in spots.Values) foreach (var s in l) if (s.Use.Kind == UseKind.Table && Reaches(s, p, 0.4f)) return true;
                return false;
            }
        }

        static bool Reaches(UseSpot s, Vector3 p, float more = 0f)
        {
            var d = s.At.Origin - p;
            return new Vector2(d.X, d.Z).Length() <= s.InteractRadius + more && Mathf.Abs(d.Y) < 2f && s.InRoom(p);
        }

        public List<BagEntry> Dishes => Bag?.Known.Where(e => Recipes.IsMeal(e.Id)).ToList() ?? new();
        public List<BagEntry> Goods => Bag?.Known.Where(e => BagItems.All.Get(e.Id) is { Price: > 0, Bound: false }).ToList() ?? new();
        /// <summary>Whom one could write to: everybody in this world one has given something, the best friends first.</summary>
        public List<Friend> Pals
        {
            get
            {
                string of = Friendship.Key(WorldLayout.Seed, "");
                return Friends?.Book.All.Where(f => f.Id.StartsWith(of, StringComparison.Ordinal) && f.Points > 0 && f.Points < Friendship.Max).OrderByDescending(f => f.Points).ToList() ?? new();
            }
        }

        /// <summary>Is this offered to the player now? (What gave its share for today is not, or every crate would call for them.)</summary>
        public bool Offers(UseSpot s, PlayerCharacter p)
        {
            if (s.Lot.Editing || s.Lot.Asleep || Busy || IsOpen || p.Seated != null || p.OnLadder != null || p.Climbing || p.OnCliff || p.Gliding) return false;
            if (p.Swimming && !s.Lot.Sea || !s.InRoom(p.Riding is Node3D ride ? ride.GlobalPosition : p.GlobalPosition)) return false;
            return s.Use.Kind switch
            {
                UseKind.Lamp => s.Out || s.Lot.LampsOn,
                UseKind.Table => Dishes.Count > 0,
                UseKind.Counter => Goods.Count > 0,
                UseKind.Fodder => p.Fodder < 60,
                UseKind.Give => (s.Use.Pose == UsePose.Water || !Spent(s.Use.Group)) && !(s.Low && crowded),
                _ => true,
            };
        }

        // ---------------------------------------------------------------- using one

        UseSpot with;
        float t;
        bool reading;
        string pal;
        public bool Busy => with != null;

        /// <summary>Why nobody can use anything like this (English, Loc.N), or null.</summary>
        string Hindered()
        {
            var p = world.Player;
            if (world.Mode != GameMode.Play || p.Fainted || p.Spirit != null || p.InBed) return Loc.N("Not now");
            if (p.HandsFull) return Loc.N("Your hands are full");
            if (Fishing.FishingFeature.Current?.NetState is { Phase: not Fishing.FishPhase.None }) return Loc.N("Wind in your line first");
            return null;
        }

        /// <summary>The player uses it. Why not (English, Loc.N), or null. (to, text: what a page would have asked, for the tools.)</summary>
        public string Begin(UseSpot s, string to = null, string text = null)
        {
            if (Busy || IsOpen) return Loc.N("Not now");
            if (Hindered() is string why) return why;
            var p = world.Player;
            switch (s.Use.Kind)
            {
                case UseKind.Fire or UseKind.Lamp:
                    Ask(s, !s.Out, null);
                    Used(s);
                    return null;
                case UseKind.Look: return Look(s);
                case UseKind.Table or UseKind.Counter: return Open(s);
                case UseKind.Letter:
                    if (Spent(s.Use.Group)) return Loc.N("The ink is still wet on the last one. You can write another letter tomorrow.");
                    if (Pals.Count == 0) return Loc.N("Whom would you write to? Give somebody a present first, and get to know them.");
                    if (to == null) return Open(s);
                    if (Pals.All(f => f.Id != to)) return Loc.N("You don't know them well enough to write to");
                    pal = to;
                    break;
                case UseKind.Board:
                    if (text == null) return Open(s);
                    Ask(s, null, text);
                    break;
                case UseKind.Give when !Spent(s.Use.Group):
                    var (id, _) = Gift(s);
                    if (id != null && Bag.Room(id) == 0) return Loc.N("There's no more room for that in your bag");
                    break;
                case UseKind.Good when !Spent(s.Use.Group) && !Bag.Meals.CanEat(s.Use.Boost, 1): return Loc.N("You're full of that. Let it wear off a little first");
            }
            with = s; t = 0f; reading = false;
            var pose = PoseOf(s.Use.Pose);
            if (pose != RigPose.Normal && p.Riding == null && !p.Swimming && p.IsOnFloor()) p.Rig.Pose = pose;
            Play(NoiseOf(s), p.GlobalPosition + Vector3.Up, 1f, 0.5f);
            return null;
        }

        (string Id, int Count) Gift(UseSpot s) => Uses.Gift(s.Use, WorldLayout.Seed, TradeDay, Bag?.Key);

        static RigPose PoseOf(UsePose p) => p switch
        {
            UsePose.Reach => RigPose.Reach, UsePose.Read => RigPose.Read, UsePose.Work => RigPose.Work, UsePose.Hammer => RigPose.Hammer, UsePose.Drink => RigPose.Drink,
            UsePose.Eat => RigPose.Eat, UsePose.Water => RigPose.Water, UsePose.Cheer => RigPose.Cheer, _ => RigPose.Normal,
        };

        void Stop()
        {
            if (with == null) return;
            var rig = world.Player?.Rig;
            if (rig != null && rig.Pose == PoseOf(with.Use.Pose)) rig.Pose = RigPose.Normal;
            with = null; pal = null; reading = false; t = 0f;
        }

        void Step(PlayerCharacter p, float dt)
        {
            if (with == null) return;
            var pose = PoseOf(with.Use.Pose);
            bool posed = pose != RigPose.Normal && p.Rig.Pose == pose;
            // (walked off, swept away, the house rebuilt under one: it is put down)
            if (Hindered() != null || !Reaches(with, p.Riding is Node3D ride ? ride.GlobalPosition : p.GlobalPosition, 1f) && p.Riding == null
                || posed && (!p.IsOnFloor() && t > 0.3f || new Vector2(p.Velocity.X, p.Velocity.Z).Length() > 0.8f)) { Close(); Stop(); return; }
            t += dt;
            if (posed)
            {
                var to = with.At.Origin - p.GlobalPosition; to.Y = 0f;
                if (to.Length() > 0.25f) p.Facing = Mathf.LerpAngle(p.Facing, Mathf.Atan2(-to.X, -to.Z), 1f - Mathf.Exp(-dt * 10f));
            }
            if (reading) { if (!IsOpen) Stop(); return; }
            if (t < with.Use.Time) return;
            var s = with;
            if (s.Use.Kind == UseKind.Read)
            {
                // (the book stays in the hands as long as its page is open)
                string says = Read(s);
                Used(s);
                if (screen != null && !AgentMode.Active) { reading = true; Show(); screen.Read(s, says); }
                else { world.Toast(says); Stop(); }
                return;
            }
            Done(s);
            Stop();
        }

        /// <summary>It is done: what comes of it.</summary>
        void Done(UseSpot s)
        {
            var p = world.Player;
            var u = s.Use;
            switch (u.Kind)
            {
                case UseKind.Give when Spent(u.Group): break;
                case UseKind.Give:
                {
                    var (id, n) = Gift(s);
                    if (id != null && Bag.Room(id) == 0) { world.Toast(Loc.T("There's no more room for that in your bag")); return; }
                    Spend(u.Group);
                    if (id == null) Bag.Earn(n);
                    else n = world.Feature<BagFeature>().Put(id, Math.Min(n, Bag.Room(id)), quiet: true);
                    string got = id == null ? Loc.F("{0} coins", n) : n > 1 ? $"{n} x {Loc.T(BagItems.All.Get(id).Name)}" : Loc.T(BagItems.All.Get(id).Name);
                    world.Toast(Loc.F(u.Says, got));
                    Play(Noise.Found, p.GlobalPosition + Vector3.Up, 1f, 0.5f);
                    break;
                }
                case UseKind.Good when Spent(u.Group): world.Toast(Loc.T("That was good. But it only does something for you once a day.")); break;
                case UseKind.Good:
                {
                    if (!Bag.Meals.Eat(u.Boost, 1, false)) return;
                    Spend(u.Group);
                    p.Meals = Bag.Meals;
                    var r = Bag.Meals.Get(u.Boost);
                    world.Toast(Loc.F("{0}: {1} ({2})", Loc.T(Meals.Called(u.Boost)), Meals.Does(u.Boost, r.Stars), CookingFeature.Clock(r.Left)));
                    Play(Noise.Found, p.GlobalPosition + Vector3.Up, 0.8f, 0.4f);
                    break;
                }
                case UseKind.Globe: world.Toast(Spin()); break;
                case UseKind.Letter: Send(pal, s); break;
                case UseKind.Fodder:
                    p.Fodder = Uses.FodderLasts;
                    world.Toast(Loc.F("Whatever horse you ride goes a little faster for {0} minutes.", Uses.FodderLasts / 60));
                    break;
            }
            Used(s);
        }

        int uses;   // (how often something was used to the end: the tools go by it)

        /// <summary>Notes that the player used this kind of furniture, and what deeds that makes.</summary>
        void Used(UseSpot s)
        {
            uses++;
            var j = Journal;
            if (j == null) return;
            j.Deed("at_home");
            if (!j.Note(JournalFeature.Place, Uses.UsedPrefix + s.Prop.Id, s.Info.Name).New) return;
            if (KindsUsed >= Uses.Handy) j.Deed("handy");
        }
        public int KindsUsed => Journal?.Book.Of(JournalFeature.Place).Count(e => e.Id.StartsWith(Uses.UsedPrefix, StringComparison.Ordinal)) ?? 0;

        // ---- books, letters, the globe, the mirror

        /// <summary>What the player reads: once a day a rune stone they had not heard of, else where to find something, else a tale.</summary>
        string Read(UseSpot s)
        {
            var here = world.Player.GlobalPosition;
            if (!Spent("read") && world.Feature<RuneStonesFeature>()?.ToTell(new P2(here.X, here.Z)) is RuneStone stone)
            {
                Spend("read");
                Journal?.Note(JournalFeature.Place, stone.ToldId, stone.Rune.Name);
                Play(Noise.Found, here + Vector3.Up, 1f, 0.4f);
                return Loc.F("Between two pages lies a drawing of a standing stone with a rune on it, {0}, and a note: \"It stands {1}.\" You copy it onto your map.", stone.Rune.Name, Loc.T(stone.Rune.Where));
            }
            var unknown = JournalBook.Finds.Where(i => i.Where != null && Journal?.Book.Has(JournalBook.Goods, i.Id) != true).ToList();
            uint h = (uint)HashCode.Combine(s.Prop.Uid, TradeDay) + (uint)turned++;
            if (unknown.Count > 0 && h % 2 == 0)
            {
                var i = unknown[(int)(h / 2 % (uint)unknown.Count)];
                return Loc.F("Somebody wrote in the margin: \"{0}? You find that {1}. Go and look!\"", Loc.T(i.Name), Loc.T(i.Where));
            }
            return Loc.T(Uses.Tales[h / 2 % (uint)Uses.Tales.Length]);
        }
        int turned;

        IEnumerable<Cave> Caves => world.Feature<CavesFeature>()?.Layout?.Caves ?? Enumerable.Empty<Cave>();
        bool Told(Cave c) => Journal?.Book.Has(JournalFeature.Place, ToldCave + c.Name) == true;
        bool Been(Cave c) => Journal?.Book.Has(JournalFeature.Place, JournalBook.CaveId(c.Name)) == true;

        string Spin()
        {
            if (Spent("globe")) return Loc.T("Round and round it goes. You have seen what there is to see on it today.");
            var here = world.Player.GlobalPosition;
            var next = Caves.Where(c => !Told(c) && !Been(c)).OrderBy(c => (c.Outside - new P2(here.X, here.Z)).Length).FirstOrDefault();
            if (next == null) return Loc.T("Round and round it goes. There is nothing on it you don't know already.");
            Spend("globe");
            Journal?.Note(JournalFeature.Place, ToldCave + next.Name, next.Name);
            Play(Noise.Found, here + Vector3.Up, 1f, 0.4f);
            return Loc.T("A tiny dot in the mountains, where no road goes: a cave! You mark it on your map.");
        }

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            foreach (var c in Caves)
                if (Told(c)) yield return new MapMark(new Vector3(c.Outside.X, c.MouthFloor, c.Outside.Z), Been(c) ? c.Name : "", "cave:" + c.Name, MapSign.RuneHint, Been(c) ? 0f : Uses.GlobeRadius);
        }

        void Send(string to, UseSpot s)
        {
            if (Friends is not FriendsFeature ff || ff.Book.Get(to) is not Friend f) return;
            var (n, before, after) = ff.Book.Write(to, Uses.LetterPoints);
            Spend(s.Use.Group);
            world.Toast(Loc.F("Your letter is on its way to {0}. (+{1})", f.Name, n));
            if (after > before) world.Toast(Loc.F("You and {0}: {1} of {2} hearts!", f.Name, after, Friendship.MaxHearts));
            Journal?.Deed("letter");
        }

        string Look(UseSpot s)
        {
            var p = world.Player;
            if (p.Mermaid && s.Prop.Id != "shell_mirror" || p.Riding != null) return Loc.N("Not now");
            if (AgentMode.Active || UiRoot.Instance?.Creator is not CreatorPanel creator)
            {
                // (the creator is for the eye)
                world.Toast("You are in front of it: player_appearance changes what you wear.");
                Used(s);
                return null;
            }
            Used(s);
            world.SetMode(GameMode.Creator);
            void Dressed(Appearance look)
            {
                if (look.Differences(p.Appearance) > 0) p.SetAppearance(look);
                world.SetMode(GameMode.Play);
                SaveSystem.Save(world);
            }
            void Never() => world.SetMode(GameMode.Play);
            if (p.Mermaid) creator.OpenTail(p.Appearance, Dressed, Never);
            else creator.OpenFor(p.Appearance, Loc.T("Change your look"), Dressed, Never);
            return null;
        }

        /// <summary>Sells things out of the bag over a counter, at half price. How many went.</summary>
        public int Sell(string id, int count)
        {
            if (BagItems.All.Get(id) is not { Price: > 0, Bound: false } item) return 0;
            int n = Bag.Take(id, count);
            if (n > 0) Bag.Earn(n * Market.Price(item, PriceKind.Half));
            return n;
        }

        /// <summary>Eats a dish at the table.</summary>
        public string Eat(string id) => world.Feature<CookingFeature>()?.Eat(id);

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            float dt = Mathf.Min((float)delta, 0.25f);
            var p = world.Player;
            if (p == null) return;
            if (screen == null && UiRoot.Instance != null) UiRoot.Instance.AddScreen(screen = new HomeScreen { Name = "Home", Feature = this });
            if (!SharedWorld.Follower)
            {
                // a newcomer hears what is out, and what is written
                string all = null;
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId)) SharedWorld.Tell(o, "homes", all ??= State.ToJson().ToJsonString());
                known.RemoveWhere(id => !SharedWorld.Others.Any(o => o.NetId == id));
            }
            else if (known.Count > 0) known.Clear();
            if (p.Fodder > 0 && world.Mode == GameMode.Play) p.Fodder = Math.Max(0, p.Fodder - delta);
            lookT -= dt;
            if (lookT <= 0f) { lookT = 0.3f; Find(); }
            // (a rug is only offered with nothing else in reach)
            crowded = false;
            foreach (var i in world.InReach) if (i is not UseSpot { Low: true }) { crowded = true; break; }
            Step(p, dt);
            Draw(p, dt);
            if (!IsOpen) return;
            if (world.Mode != GameMode.Play || p.Fainted || !reading && !Reaches(screen.With, p.GlobalPosition, 0.6f)) Close();
            else world.InteractUsed = true;
        }

        // ---- the page

        string Open(UseSpot s)
        {
            if (AgentMode.Active || screen == null) { world.Toast($"The {s.Info.Name} is in front of you: use_object with to, item or text does it."); return null; }
            if (UiRoot.Instance?.Hud?.PageOpen() == true) return Loc.N("Not now");
            Show();
            screen.Open(s);
            return null;
        }

        void Show()
        {
            controlsWere = world.Player.ControlsEnabled;
            world.Player.ControlsEnabled = false;
            pointerWas = GameInput.WantsPointerLock;
            GameInput.SetPointerLock(false);
        }

        public void Close()
        {
            if (!IsOpen) return;
            screen.Close();
            world.Player.ControlsEnabled = controlsWere;
            if (pointerWas && world.Mode == GameMode.Play) GameInput.SetPointerLock(true);
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (with != null && !reading) yield return PlayerAction.Note($"{with.Name}: {Loc.T(with.Use.Verb)}");
        }
    }
}
