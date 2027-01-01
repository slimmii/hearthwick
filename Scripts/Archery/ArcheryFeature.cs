// The archery range in the woods outside Hearthwick (Archery/): Robyn sells a bow and arrows in the booth there, and whoever has them may shoot a
// round of nine arrows at targets ever farther off, alone or against the two who shoot there every day. There are no points: every ring of a
// target is worth coins, and the winner takes a purse on top. This file is the feature: the book, buying, what a round pays, the bows in
// everybody's hands; .Place.cs has the range itself and who is there, ArcheryRound.cs the player's round, ArcheryArrows.cs the arrows,
// ArcheryScreen.cs Robyn's page, ArcheryPanel.cs what one sees while shooting, .Mcp.cs the tools.
//
// The book is the living world's (SharedWorld): the authority keeps it (Model/ArcheryBook.cs) and saves it with the world; whoever ends a round
// hands it in (archery_do) and is told what place it gave (archery_did), everybody gets the whole book (archery) and, of a new best, the news
// (archery_news). Bow, arrows and coins are in the player's own bag. Every arrow is told (archery_shot), so the others see it fly and stick;
// that somebody has a bow in their hands they see by the pose. The two regulars, and who wins against them, are each game's own.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Archery.Model;
using Hearthwick.Bags;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.SeaLife;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Archery
{
    [GameFeature("archery", 355)]
    public sealed partial class ArcheryFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        const double Patience = 4;

        GameWorld world;
        readonly HashSet<int> known = new();
        public ArcheryBook Book { get; } = new();
        /// <summary>Goes up whenever the book changed.</summary>
        public int Revision { get; private set; }
        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string Me => Bag?.Key;
        /// <summary>The round this player shoots, or null.</summary>
        public ArcheryRound Round { get; private set; }
        public ArcheryArrows Arrows { get; private set; }
        static double Clock => Time.GetTicksMsec() / 1000.0;
        string DayKey => Market.DayKey(WorldLayout.Seed, Market.Day(world.Time.Day, world.Time.Hour));

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Archery";
            AddChild(Arrows = new ArcheryArrows { Name = "Arrows", Feature = this });
            BuildPlace();
            SharedWorld.On("archery_do", Do);
            SharedWorld.On("archery_shot", Told);
            SharedWorld.OnEvent("archery_did", Did);
            SharedWorld.OnEvent("archery_news", News);
            SharedWorld.OnEvent("archery_shot", Seen);
            SharedWorld.OnEvent("archery", d => { Book.Read(JsonNode.Parse(d)); Revision++; });
        }

        // ---------------------------------------------------------------- the world's

        public JsonNode Save() => Book.ToJson();
        public void Load(JsonNode data) { Reset(); Book.Read(data); Revision++; }
        public void NewGame() { Reset(); Book.Read(null); Revision++; }

        void Reset()
        {
            Close();
            Quit();
            waiting = null;
            Result = null;
            answered.Clear();
            known.Clear();
            Arrows.Gather(null);
        }

        // ---------------------------------------------------------------- the wind

        /// <summary>The shared clock, in seconds: the wind goes by it, so it is the same in every game.</summary>
        public double Seconds => (world.Time.Day * 24.0 + world.Time.Hour) * 60.0 * world.Time.MinutesPerHour;
        /// <summary>The wind over the range now (m/s, + to the archers' right): as strong as the round being shot has it.</summary>
        public float Wind => ArrowFlight.Wind(Seconds, (Round?.Kind ?? ArcheryKinds.Forest).Wind);

        // ---------------------------------------------------------------- buying

        /// <summary>What is sold: the bow (with its first arrows), or a sheaf of arrows.</summary>
        public static int CostOf(string id) => id == BagItems.Bow ? ArcheryKinds.SetCost : ArcheryKinds.SheafCost;
        public bool HasBow => Bag?.Count(BagItems.Bow) > 0;
        public int ArrowsLeft => Bag?.Count(BagItems.Arrow) ?? 0;

        /// <summary>Why it cannot be bought now (English), or null.</summary>
        public string NoSale(string id)
        {
            if (Bag == null) return Loc.N("Not now");
            if (id == BagItems.Bow && HasBow) return Loc.N("You have a bow already");
            if (id == BagItems.Arrow && !HasBow) return Loc.N("Buy the bow first: nine arrows come with it");
            if (id == BagItems.Arrow && Bag.Room(BagItems.Arrow) < ArcheryKinds.Sheaf) return Loc.N("You cannot carry more arrows");
            return Bag.Coins < CostOf(id) ? Loc.N("You have not enough coins") : null;
        }

        public string Buy(string id)
        {
            if (NoSale(id) is string why) return why;
            Bag.Earn(-CostOf(id));
            var f = world.Feature<BagFeature>();
            if (id == BagItems.Bow)
            {
                f.Put(BagItems.Bow, 1, true);
                world.Toast(Loc.T("A bow of your own, and nine arrows with it"));
                robyn?.Say(Loc.N("It suits you! Draw it all the way, breathe, and let go."));
                world.Feature<Journal.JournalFeature>()?.Deed("archery_bow");
            }
            else robyn?.Say(Loc.N("Nine new ones, straight as a rule. Mind where they go!"));
            f.Put(BagItems.Arrow, Math.Min(ArcheryKinds.Sheaf, Bag.Room(BagItems.Arrow)), true);
            return null;
        }

        // ---------------------------------------------------------------- the round

        /// <summary>What a round came to (the panel shows it for a while).</summary>
        public sealed record Ending(ArcheryKind Kind, ArcheryMatch Match, int Hit, int Place, bool Won, int Coins, bool Half) { public ArcheryResult Book; }
        public Ending Result { get; private set; }
        public double ResultAt { get; private set; }

        /// <summary>Has one shot so many of these today that they pay half?</summary>
        public bool Halved(ArcheryKind k) => k.Purse > 0 && Bag != null && Bag.Sold(DayKey, ArcheryKinds.Sold, k.Id) >= ArcheryKinds.FullADay;

        /// <summary>Why the player cannot shoot it now (English), or null.</summary>
        public string Problem(ArcheryKind k)
        {
            var p = world.Player;
            if (Round != null) return Loc.N("You are shooting a round already");
            if (waiting != null) return Loc.N("Your last round is still being written down");
            if (!HasBow) return Loc.N("You need a bow of your own first: Robyn sells them");
            if (ArrowsLeft < ArcheryKinds.Sheaf) return Loc.N("You need nine arrows for a round");
            if (!Book.Open(k, Me)) return k == ArcheryKinds.Master ? Loc.N("Win the Forest Round first") : Loc.N("Win the Hazel Round first");
            if (p.Riding != null || p.Spirit != null || p.Fainted || p.Swimming || p.HandsFull || p.Seated != null || world.Mode != GameMode.Play) return Loc.N("Not now");
            return FreeLane() < 0 ? Loc.N("Both lanes are taken: wait till somebody is done") : null;
        }

        /// <summary>A lane nobody stands on with a bow, or -1.</summary>
        int FreeLane()
        {
            for (int i = ArcherySpot.PlayerLanes.Length - 1; i >= 0; i--)
            {
                int l = ArcherySpot.PlayerLanes[i];
                var at = LineAt(l);
                bool taken = false;
                foreach (var o in SharedWorld.Others) if (o.Rig != null && o.Rig.Pose is RigPose.Bow or RigPose.BowDraw && o.Ground.DistanceTo(at) < 1.6f) taken = true;
                if (!taken) return l;
            }
            return -1;
        }

        /// <summary>Begins; or why not (English).</summary>
        public string Start(ArcheryKind k)
        {
            if (Problem(k) is string why) return why;
            int lane = FreeLane();
            Close();
            Result = null;
            Arrows.Gather(Mine);
            foreach (var a in archers) a.Gather();
            Round = new ArcheryRound { Name = "Round", Feature = this, World = world, Kind = k, Lane = lane, Match = new ArcheryMatch(k, world.Player.Appearance.Name, new Random()) };
            AddChild(Round);
            robyn?.Say(k == ArcheryKinds.Practice ? Loc.N("Take your time. Nobody is counting.") : Loc.N("Nine arrows each. To the line, and good luck!"));
            return null;
        }
        public const string Mine = "me";

        /// <summary>No more of it, and nothing is said (another game, a teleport).</summary>
        void Quit() { var r = Round; Round = null; r?.End(); }

        /// <summary>The player gave it up.</summary>
        public void GiveUp()
        {
            if (Round == null) return;
            bool say = Round.Kind != ArcheryKinds.Practice;
            Quit();
            if (say) robyn?.Say(Loc.N("Enough for now? The targets will be here tomorrow as well."));
        }

        /// <summary>Everybody has shot their arrows.</summary>
        public void Finish(ArcheryRound r)
        {
            if (Round != r) return;
            var m = r.Match;
            var k = r.Kind;
            int before = Bag?.Sold(DayKey, ArcheryKinds.Sold, k.Id) ?? 0, coins = ArcheryKinds.Pays(k, m.Me.Coins, m.Won, before);
            Result = new Ending(k, m, m.Me.Coins, m.Place(m.Me), m.Won, coins, before >= ArcheryKinds.FullADay && coins > 0);
            ResultAt = Clock;
            Quit();
            if (k.Purse <= 0) { robyn?.Say(m.Me.Coins >= 27 ? Loc.N("You are ready for more than practice, if you ask me.") : Loc.N("It comes with the arrows. Have another go!")); return; }
            Bag?.NoteSale(DayKey, ArcheryKinds.Sold, k.Id, 1);
            if (coins > 0) Bag?.Earn(coins);
            robyn?.Wave();
            robyn?.Say(m.Won ? Loc.N("The round is yours, and the purse with it!") : Result.Place == 2 ? Loc.N("So close! They will not sleep well tonight.") : Loc.N("They have shot here for years. Come back and surprise them."));
            if (m.Won || m.Me.Coins >= 30) Sound(ref clap, ArcherySounds.RenderClap, 0.5f);
            if (coins > 0) world.Toast(Loc.F("{0} gives you {1} coins", ArcheryKinds.Keeper, coins));
            var j = world.Feature<Journal.JournalFeature>();
            j?.Deed("archery_round");
            if (m.Won) j?.Deed("archery_won");
            if (m.Won && k == ArcheryKinds.Master) j?.Deed("archery_master");
            waiting = new Handed { Kind = k, Coins = m.Me.Coins, Won = m.Won };
            Send();
        }

        /// <summary>An arrow of the player's is there: what it was worth. One that missed is gone.</summary>
        public void Landed(int worth)
        {
            if (worth == 0) Bag?.Take(BagItems.Arrow);
            else if (worth == Target.Rings) { Sound(ref gold, ArcherySounds.RenderGold, 0.6f); world.Feature<Journal.JournalFeature>()?.Deed("archery_gold"); }
        }

        // ---------------------------------------------------------------- handing a round in

        sealed class Handed { public string Req = Guid.NewGuid().ToString("N")[..12]; public ArcheryKind Kind; public int Coins; public bool Won; }
        Handed waiting;
        double asked;
        (int, bool) session;
        public bool Busy => waiting != null;

        void Send()
        {
            asked = Clock;
            session = (SharedWorld.MyId, SharedWorld.Follower);
            var arg = new JsonObject { ["req"] = waiting.Req, ["kind"] = waiting.Kind.Id, ["key"] = Me, ["coins"] = waiting.Coins, ["won"] = waiting.Won }.ToJsonString();
            if (!SharedWorld.Ask("archery_do", arg)) Do(world.Player, arg);
        }

        void Did(string data)
        {
            var o = JsonNode.Parse(data);
            if (waiting == null || (string)o["req"] != waiting.Req) return;
            var w = waiting;
            waiting = null;
            var what = new ArcheryResult((int?)o["place"] ?? 0, (bool?)o["better"] ?? false, (bool?)o["record"] ?? false);
            if (Result != null && Result.Kind == w.Kind) { Result.Book = what; ResultRevision++; }
        }
        /// <summary>Goes up when more is known of the last result.</summary>
        public int ResultRevision { get; private set; }

        // ---- as the game that keeps the book (alone: this one)

        readonly Dictionary<string, (string Req, string Answer)> answered = new();

        void Do(IAvatar who, string arg)
        {
            var o = JsonNode.Parse(arg);
            string req = (string)o["req"], key = (string)o["key"];
            if (string.IsNullOrEmpty(req) || string.IsNullOrEmpty(key) || ArcheryKinds.Get((string)o["kind"]) is not { Purse: > 0 } kind) return;
            if (answered.TryGetValue(key, out var last) && last.Req == req) { SharedWorld.Tell(who, "archery_did", last.Answer); return; }
            int coins = (int?)o["coins"] ?? 0;
            var what = Book.Enter(kind.Id, key, who.DisplayName, coins, (bool?)o["won"] ?? false, world.Time.Day);
            string answer = new JsonObject { ["req"] = req, ["place"] = what.Place, ["better"] = what.Better, ["record"] = what.Record }.ToJsonString();
            answered[key] = (req, answer);
            Revision++;
            SharedWorld.Tell(null, "archery", Book.ToJson().ToJsonString());
            if (what.Record)
            {
                string news = new JsonObject { ["kind"] = kind.Id, ["name"] = who.DisplayName, ["coins"] = coins, ["id"] = who.NetId }.ToJsonString();
                SharedWorld.Tell(null, "archery_news", news);
                News(news);
            }
            SharedWorld.Tell(who, "archery_did", answer);
        }

        void News(string data)
        {
            var o = JsonNode.Parse(data);
            if (SharedWorld.LocalAbsent || ArcheryKinds.Get((string)o["kind"]) is not { } k || ((int?)o["id"] ?? 0) == SharedWorld.MyId) return;
            world.Toast(Loc.F("{0} shot {1} coins in {2}: nobody ever hit more", (string)o["name"], (int?)o["coins"] ?? 0, Loc.T(k.Name)));
        }

        // ---------------------------------------------------------------- an arrow away

        /// <summary>The player let go: everybody near sees it.</summary>
        public void Loosed(Vector3 from, Vector3 v, float wind, Action<ArrowEnd> done)
        {
            Twang(from);
            Arrows.Fly(Mine, 0, from, v, wind, done);
            if (SharedWorld.PlayerCount < 2 && !SharedWorld.Follower) return;
            string F(float x) => x.ToString("0.###", CultureInfo.InvariantCulture);
            string arg = string.Join(" ", F(from.X), F(from.Y), F(from.Z), F(v.X), F(v.Y), F(v.Z), F(wind));
            if (!SharedWorld.Ask("archery_shot", arg)) SharedWorld.Tell(null, "archery_shot", SharedWorld.MyId + " " + arg);
        }

        /// <summary>... told by the authority to all, and seen here too.</summary>
        void Told(IAvatar who, string arg)
        {
            string d = who.NetId + " " + arg;
            SharedWorld.Tell(null, "archery_shot", d);
            Seen(d);
        }

        void Seen(string data)
        {
            var p = data.Split(' ');
            if (Spot == null || p.Length < 8 || !int.TryParse(p[0], out int id) || id == SharedWorld.MyId && id != 0) return;
            Span<float> f = stackalloc float[7];
            for (int i = 0; i < 7; i++) if (!float.TryParse(p[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]) || !float.IsFinite(f[i])) return;
            var from = new Vector3(f[0], f[1], f[2]);
            var v = new Vector3(f[3], f[4], f[5]);
            if (from.DistanceTo(Middle) > 60f || v.Length() is < 1f or > 90f) return;
            if (SharedWorld.ById(world.Player, id)?.Rig is { } rig) rig.BowEmpty = 0.7f;
            Twang(from);
            Arrows.Fly("p" + id, 3, from, v, Mathf.Clamp(f[6], -9f, 9f));
        }

        // ---------------------------------------------------------------- the bows in everybody's hands

        readonly Dictionary<CharacterRig, ArcherGear> gear = new();
        readonly List<CharacterRig> loose = new();

        public ArcherGear GearOf(CharacterRig rig, int feathers)
        {
            if (gear.TryGetValue(rig, out var g) && IsInstanceValid(g)) return g;
            AddChild(g = new ArcherGear { Rig = rig, Feathers = feathers });
            return gear[rig] = g;
        }

        void TickGear()
        {
            foreach (var who in SharedWorld.Everyone(world.Player))
                if (who.Rig is { Pose: RigPose.Bow or RigPose.BowDraw } rig) GearOf(rig, who == (IAvatar)world.Player ? 0 : 3);
            if (gear.Count == 0) return;
            loose.Clear();
            foreach (var (rig, _) in gear) if (!IsInstanceValid(rig) || rig.Pose is not (RigPose.Bow or RigPose.BowDraw) && !KeepsBow(rig)) loose.Add(rig);
            foreach (var rig in loose) { if (IsInstanceValid(gear[rig])) gear[rig].QueueFree(); gear.Remove(rig); }
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            if (!SharedWorld.Follower)
            {
                string all = null;
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId)) SharedWorld.Tell(o, "archery", all ??= Book.ToJson().ToJsonString());
                SharedWorld.KeepPresent(known);
            }
            else if (known.Count > 0) known.Clear();
            if (waiting != null && session != (SharedWorld.MyId, SharedWorld.Follower)) { if (session.Item2 || SharedWorld.Follower) waiting = null; else session = (SharedWorld.MyId, false); }
            if (waiting != null && Clock - asked > Patience) Send();
            TickPlace((float)delta);
            TickGear();
        }

        // ---------------------------------------------------------------- sounds

        Task<AudioStreamWav> clap, gold;
        static Task<AudioStreamWav> twang, creak;
        AudioStreamPlayer voice;
        readonly AudioStreamPlayer3D[] strings = new AudioStreamPlayer3D[3];
        int nextString;

        void Warm()
        {
            ArcheryArrows.Warm();
            _ = SeaSound.Get(ref clap, ArcherySounds.RenderClap); _ = SeaSound.Get(ref gold, ArcherySounds.RenderGold);
            _ = SeaSound.Get(ref twang, ArcherySounds.RenderLoose); _ = SeaSound.Get(ref creak, ArcherySounds.RenderDraw);
        }

        void Sound(ref Task<AudioStreamWav> what, Func<float[]> render, float loud)
        {
            if (SeaSound.Get(ref what, render) is not { } made) return;
            if (voice == null) AddChild(voice = new AudioStreamPlayer { Name = "Voice" });
            voice.Stream = made; voice.VolumeDb = Mathf.LinearToDb(loud);
            voice.Play();
        }

        AudioStreamPlayer3D At(Vector3 at, AudioStreamWav made, float loud)
        {
            if (made == null) return null;
            var v = strings[nextString];
            if (v == null) AddChild(v = strings[nextString] = new AudioStreamPlayer3D { UnitSize = 7f, MaxDistance = 70f });
            nextString = (nextString + 1) % strings.Length;
            v.GlobalPosition = at; v.Stream = made; v.VolumeDb = Mathf.LinearToDb(loud); v.PitchScale = 0.96f + 0.08f * (float)Random.Shared.NextDouble();
            v.Play();
            return v;
        }
        public void Twang(Vector3 at) => At(at, SeaSound.Get(ref twang, ArcherySounds.RenderLoose), 0.9f);
        public AudioStreamPlayer3D Creak(Vector3 at) => At(at, SeaSound.Get(ref creak, ArcherySounds.RenderDraw), 0.55f);

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Spot != null) yield return new MapMark(KeeperAt, Loc.T("Archery range"), "archery", MapSign.Target);
        }
    }
}
