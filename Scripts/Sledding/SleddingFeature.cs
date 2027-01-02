// The sled run (Sledding/): Signe, who keeps it at the foot of the northern mountains, lends whoever comes by a sled, brings them up to the start and has them race
// each other down, and Ansgar and Liv with them. Whoever stands by her can join, so friends go down together and see each other ride. There are no points: every pair
// of flags one goes between is a coin (and a push), and who is down first takes a purse. This file is the feature: the races under way, this player's part in
// them, the book, what it pays; .Place.cs has what stands there, .Ride.cs the run while somebody races (the flags, Ansgar and Liv, everybody's sleds, the sounds),
// SledRace.cs the player's own ride, SledScreen.cs Signe's page, SledPanel.cs what one sees of a race, .Mcp.cs the tools.
//
// The races and the book are the living world's (SharedWorld): the authority has them (Model/SledMeets.cs; the book is saved with the world). What a player does
// about a race is asked of it (sled_do: call, join, leave, go, ready, done), it answers whoever asked (sled_did), and tells everybody each race as it changes
// (sled_race), the book (sled) and a new best time (sled_news). Everyone's own game rides their own sled and takes their own time; Ansgar's and Liv's rides follow
// from the seed, the day and the race, so they are the same in every game. Coins are in the player's own bag.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Records.Model;
using Hearthwick.Sledding.Model;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Sledding
{
    /// <summary>A race as this game sees it: who is in it, how far it is, the day's flags and the two rides that go along.</summary>
    public sealed class SledView
    {
        public SledMeet Meet;
        public SledKind Kind;
        /// <summary>Seconds since the start (before it: minus), once they are counted down; and when its wait ends (this game's clock).</summary>
        public float T = float.NaN;
        public double Until;
        public List<SledFlags> Flags;
        public Task<SledRide[]> Rides;
        public bool Off => !float.IsNaN(T);
    }

    [GameFeature("sledding", 357)]
    public sealed partial class SleddingFeature : Node3D, IGameFeature, IMapMarks, IMcpState, IActionSource
    {
        const double Patience = 4;
        /// <summary>So long after coming down one may go up again with a key (s), and so far from the finish.</summary>
        const double AgainFor = 150;
        const float AgainWithin = 170f;
        /// <summary>Whoever is so near Signe is waited for, and asked along (m).</summary>
        public const float Within = 80f;

        GameWorld world;
        readonly HashSet<int> known = new();
        public RecordBook Book { get; } = new();
        readonly SledMeets meets = new();
        /// <summary>Goes up whenever the book or a race changed.</summary>
        public int Revision { get; private set; }
        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string Me => Bag?.Key;
        public int MyNet => SharedWorld.MyId;
        /// <summary>The race that waits for who comes along; the one that is on the run (or was last); this player's ride in it.</summary>
        public SledView Waiting { get; private set; }
        public SledView Racing { get; private set; }
        public SledRace Ride { get; private set; }
        public bool InWaiting => Waiting?.Meet.Of(MyNet) != null;
        static double Clock => Time.GetTicksMsec() / 1000.0;
        int Today => Market.Day(world.Time.Day, world.Time.Hour);
        string DayKey => Market.DayKey(WorldLayout.Seed, Today);

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Sledding";
            BuildPlace();
            meets.Changed = m =>
            {
                string s = m.ToJson(Clock).ToJsonString();
                SharedWorld.Tell(null, "sled_race", s);
                Took(s);
            };
            SharedWorld.On("sled_do", Do);
            SharedWorld.OnEvent("sled_did", Did);
            SharedWorld.OnEvent("sled_race", Took);
            SharedWorld.OnEvent("sled_news", News);
            SharedWorld.OnEvent("sled", d => { Book.Read(JsonNode.Parse(d)); Revision++; });
        }

        // ---------------------------------------------------------------- the world's

        public JsonNode Save() => Book.ToJson();
        public void Load(JsonNode data) { Reset(); Book.Read(data); Revision++; }
        public void NewGame() { Reset(); Book.Read(null); Revision++; }

        void Reset()
        {
            Close();
            Quit();
            meets.Clear();
            Waiting = Racing = null;
            handed = null;
            Result = null;
            lift = -1f; liftTo = null;
            answered.Clear();
            known.Clear();
            ClearRun();
        }

        // ---------------------------------------------------------------- asking for a race

        /// <summary>What a race came to (the panel shows it for a while).</summary>
        public sealed record Ending(SledKind Kind, int Time, int Flags, int All, SledView Race)
        {
            public int Place, Coins;
            public bool Half;
            /// <summary>What the book says of it (null: still being written).</summary>
            public RecordResult Book;
        }
        public Ending Result { get; private set; }
        public double ResultAt { get; private set; }
        /// <summary>Goes up when more is known of the last result.</summary>
        public int ResultRevision { get; private set; }

        /// <summary>Has one raced so many of these today that they pay half?</summary>
        public bool Halved(SledKind k) => Bag != null && Bag.Sold(DayKey, SledKinds.Sold, k.Id) >= SledKinds.FullADay;

        /// <summary>Why the player cannot race now (English), or null.</summary>
        public string Problem()
        {
            var p = world.Player;
            if (Run == null) return Loc.N("Not now");
            if (Ride != null || Racing is { Meet.Phase: SledPhase.Up or SledPhase.Run } r && r.Meet.Of(MyNet) is { Time: 0 }) return Loc.N("You are in a race already");
            if (handed != null) return Loc.N("Your last race is still being written down");
            if (p.Mermaid) return Loc.N("A tail does not fit on a sled");
            if (p.Riding != null || p.Spirit != null || p.Fainted || p.Swimming || p.HandsFull || p.Seated != null || p.Gliding || p.Carried != null || p.OnCliff || world.Mode != GameMode.Play) return Loc.N("Not now");
            return null;
        }

        /// <summary>Calls a race, or joins the one of that kind that waits; or why not (English). Whether it may is the authority's to say: Said.</summary>
        public string Start(SledKind k)
        {
            if (Problem() is string why) return why;
            if (InWaiting) return Loc.N("You are in a race already");
            if (Waiting != null && Waiting.Kind != k) return Loc.N("A race is about to start: join that one");
            Close();
            Result = null;
            Ask(Waiting != null ? "join" : "call", new JsonObject { ["kind"] = k.Id, ["id"] = Waiting?.Meet.Id ?? 0 });
            return null;
        }

        /// <summary>Whoever called it does not wait for anybody else.</summary>
        public void GoNow() { if (Waiting?.Meet.By == MyNet) Ask("go"); }
        public bool MayGo => Waiting != null && Waiting.Meet.By == MyNet && Waiting.Until > Clock + 0.5;

        /// <summary>Out of the race that waits, or off the sled: it pays nothing.</summary>
        public void GiveUp()
        {
            if (Ride is { Down: false } r) { Lost(r, null); return; }
            if (Ride != null) { Ended(Ride); return; }
            if (InWaiting) Ask("leave");
        }

        /// <summary>What the authority said no to (English), for the tools; taken when read.</summary>
        string refused;

        void Ask(string what, JsonObject o = null)
        {
            o ??= new JsonObject();
            o["do"] = what; o["key"] = Me;
            string arg = o.ToJsonString();
            if (!SharedWorld.Ask("sled_do", arg)) Do(world.Player, arg);
        }

        // ---------------------------------------------------------------- the player's own part

        /// <summary>Nothing of it any more, and nothing is said (another game, a teleport).</summary>
        void Quit() { var r = Ride; Ride = null; r?.End(); }

        /// <summary>It does not count: they gave up, were carried off, fainted...</summary>
        public void Lost(SledRace r, string say)
        {
            if (Ride != r) return;
            if (r.Down) { Ended(r); return; }
            Quit();
            Ask("leave");
            Sound(ref lostSound, RecordSounds.RenderLost, 0.5f);
            if (say != null) world.Toast(Loc.T(say));
        }

        /// <summary>Over the line: the time is handed in, the sled runs on for a while.</summary>
        public void Finish(SledRace r)
        {
            if (Ride != r) return;
            Result = new Ending(r.Kind, r.Time, r.Flags, r.Race.Flags.Count, r.Race);
            ResultAt = Clock; ResultRevision++;
            handed = new Handed { Race = r.Race, Kind = r.Kind, Time = r.Time, Flags = r.Flags, Flew = r.Flew, People = r.Race.Meet.Riders.Count(x => !x.Gone) };
            Send();
        }

        /// <summary>The sled stands still: off it.</summary>
        public void Ended(SledRace r)
        {
            if (Ride != r) return;
            Quit();
            downAt = world.Player.GlobalPosition;
        }
        Vector3 downAt;

        // ---- up to the start

        float lift = -1f;
        SledView liftTo;
        StormVeil veil;
        public bool Lifting => lift >= 0f;

        /// <summary>Everything goes white as in a flurry, and they sit on their sled at the top.</summary>
        void StepLift(float dt)
        {
            const float half = 0.5f;
            var p = world.Player;
            if (Racing is { Meet.Phase: SledPhase.Up or SledPhase.Run } up && Ride?.Race != up && liftTo != up && up.Meet.Of(MyNet) is { Time: 0 } && !(up.T > 20f))
            {
                liftTo = up;
                Ride?.End(); Ride = null;
                Close();
                handed = null;
                if (Problem() is { } why && why != "You are in a race already" || p.Riding != null || p.Spirit != null || p.Fainted || p.Carried != null || p.Seated != null || world.Mode != GameMode.Play) { Ask("leave"); world.Toast(Loc.T("The sleds left without you")); return; }
                lift = 0f;
                p.ControlsEnabled = false;
            }
            if (lift < 0f) return;
            bool before = lift < half;
            lift += dt;
            if (veil == null && UiRoot.Instance != null) { veil = new StormVeil { Name = "SledVeil" }; veil.SetAnchorsPreset(Control.LayoutPreset.FullRect); UiRoot.Instance.AddScreen(veil); }
            if (before && lift >= half)
            {
                int lane = liftTo.Meet.IndexOf(MyNet);
                if (lane < 0 || liftTo != Racing || p.Fainted || p.Riding != null || p.Spirit != null) { p.ControlsEnabled = true; if (lane >= 0) Ask("leave"); }
                else Ride = new SledRace(this, world, Run, liftTo, SledRival.LaneOfPlayer(lane)) { Auto = AgentMode.Active ? Style : 0f };
            }
            if (veil != null) veil.White = lift < half ? lift / half : Mathf.Clamp(1f - (lift - half - 0.1f) / 0.6f, 0f, 1f);
            // (ready once one sees it, and once it is known how the two others go)
            if (lift < half + 0.5f || Ride != null && !(liftTo.Rides?.IsCompleted ?? true)) return;
            if (veil != null) veil.White = 0f;
            lift = -1f;
            if (Ride != null) Ask("ready");
        }

        /// <summary>How an agent's sled is ridden (SledRival.Drive's skill): sled_start and sled_ride set it.</summary>
        float Style = 0.66f;

        // ---- once more

        public bool MayAgain => Result is { Coins: >= 0 } r && r.Place > 0 && Ride == null && Waiting == null && !Lifting && !AgentMode.Active && Clock - ResultAt < AgainFor && world.Mode == GameMode.Play && Problem() == null && world.Player.GlobalPosition.DistanceTo(downAt) < AgainWithin;
        /// <summary>A race waits, the player is not in it and is near enough to be asked.</summary>
        public bool MayJoin => Waiting != null && !InWaiting && Ride == null && !Lifting && !AgentMode.Active && Problem() == null && world.Player.GlobalPosition.DistanceTo(KeeperAt) < Within * 1.5f;

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (Ride != null)
            {
                yield return PlayerAction.Keys(Loc.T("Steer"), ActionSlot.Move, 0, GameInput.Left, GameInput.Right);
                yield return PlayerAction.Key(GameInput.Forward, Loc.T("Push off, lie flat"), ActionSlot.Move, 1);
                yield return PlayerAction.Key(GameInput.Back, Loc.T("Brake"), ActionSlot.Move, 2);
                yield return PlayerAction.Key(GameInput.Interact, Ride.Down ? Loc.T("Get off the sled") : Loc.T("Get off: the race goes on without you"), ActionSlot.Context, 5) with { Short = Loc.T("Get off") };
            }
            else if (MayJoin) yield return PlayerAction.Key(GameInput.Skip, Loc.F("Sled along: {0}", Loc.T(Waiting.Kind.Name)), ActionSlot.Context, 2) with { Short = Loc.T("Sled along") };
            else if (MayGo) yield return PlayerAction.Key(GameInput.Skip, Loc.T("Go now, without waiting for anybody else"), ActionSlot.Context, 2) with { Short = Loc.T("Go now") };
            else if (MayAgain) yield return PlayerAction.Key(GameInput.Skip, Loc.F("Once more: {0}", Loc.T(Result.Kind.Name)), ActionSlot.Context, 3) with { Short = Loc.T("Once more") };
        }

        double offAsked = -10;

        void Keys()
        {
            if (Ride != null)
            {
                if (GameInput.JustPressedAnyway(GameInput.Interact) && Ride is { } r && (r.Down || r.Race.T > 1f)) {
                    // (E lies beside the keys one steers with: on the way down it asks twice)
                    if (r.Down) Ended(r); else if (Clock - offAsked < 2.5) Lost(r, null); else { offAsked = Clock; world.Toast(Loc.T("Again to get off: the race goes on without you")); }
                }
                world.InteractUsed = true;
                return;
            }
            if (world.InteractUsed || IsOpen || !GameInput.JustPressed(GameInput.Skip)) return;
            if (MayJoin) Start(Waiting.Kind);
            else if (MayGo) GoNow();
            else if (MayAgain) { if (Start(Result.Kind) is string why) world.Toast(Loc.T(why)); }
        }

        // ---------------------------------------------------------------- handing a time in

        sealed class Handed { public string Req = Guid.NewGuid().ToString("N")[..12]; public SledView Race; public SledKind Kind; public int Time, Flags, People; public float Flew; }
        Handed handed;
        double asked;
        public bool Busy => handed != null;

        void Send()
        {
            asked = Clock;
            var h = handed;
            var theirs = h.Race.Rides is { IsCompletedSuccessfully: true } r ? r.Result.Select(x => (JsonNode)Hundredths(x.Time)).ToArray() : Array.Empty<JsonNode>();
            Ask("done", new JsonObject { ["req"] = h.Req, ["kind"] = h.Kind.Id, ["time"] = h.Time, ["flags"] = h.Flags, ["theirs"] = new JsonArray(theirs) });
        }
        public static int Hundredths(float s) => s > 0f ? (int)MathF.Round(s * 100f) : 0;

        void Did(string data)
        {
            var o = JsonNode.Parse(data);
            if ((string)o["no"] is { } no) { refused = no; world.Toast(Loc.T(no)); return; }
            if (handed == null || (string)o["req"] != handed.Req) return;
            var h = handed;
            handed = null;
            int place = (int?)o["place"] ?? 0;
            if (Result is not { } r || r.Race != h.Race) return;
            if (place == 0) { ResultRevision++; return; }
            r.Place = place;
            r.Book = new RecordResult((int?)o["at"] ?? 0, (bool?)o["better"] ?? false, (bool?)o["record"] ?? false, (int?)o["before"] ?? 0, 0, null);
            int before = Bag?.Sold(DayKey, SledKinds.Sold, h.Kind.Id) ?? 0;
            r.Coins = SledKinds.Pays(h.Kind, h.Flags, place, before);
            r.Half = before >= SledKinds.FullADay && r.Coins > 0;
            ResultRevision++;
            Bag?.NoteSale(DayKey, SledKinds.Sold, h.Kind.Id, 1);
            if (r.Coins > 0) { Bag?.Earn(r.Coins); world.Toast(Loc.F("{0} gives you {1} coins", SledKinds.Keeper, r.Coins)); }
            if (place == 1) Sound(ref recordSound, RecordSounds.RenderRecord, 0.65f); else Sound(ref homeSound, RecordSounds.RenderHome, 0.5f);
            Signe?.Say(place == 1 ? Loc.N("First! Did you see that?") : place == 2 ? Loc.N("Second! That was close.") : Loc.N("Down in one piece. That counts for something."));
            var j = world.Feature<Journal.JournalFeature>();
            j?.Deed("sled_ride");
            if (place == 1) j?.Deed("sled_won");
            if (place == 1 && h.Kind == SledKinds.Icicle) j?.Deed("sled_icicle");
            if (h.Flags == r.All && r.All > 0) j?.Deed("sled_flags");
            if (h.People > 1) j?.Deed("sled_together");
        }

        // ---------------------------------------------------------------- the races as they change

        void Took(string data)
        {
            if (Run == null) return;
            var m = SledMeet.Read(JsonNode.Parse(data));
            if (SledKinds.Get(m.Kind) is not { } kind) return;
            Revision++; ResultRevision++;
            var v = Waiting?.Meet.Id == m.Id ? Waiting : Racing?.Meet.Id == m.Id ? Racing : null;
            bool fresh = v == null;
            v ??= new SledView { Kind = kind };
            v.Meet = m; v.Until = Clock + m.Left;
            if (m.Phase == SledPhase.Gather)
            {
                Waiting = v;
                if (fresh) Called(m, kind);
                return;
            }
            if (Waiting == v) Waiting = null;
            if (m.Phase == SledPhase.Over) { if (Racing == v && !v.Off) Racing = null; return; }
            if (Racing != v) { Racing = v; Prepare(v); }
            if (m.Phase == SledPhase.Run && !v.Off) v.T = (float)(SledMeets.Longest - m.Left) - SledRace.CountIn;
        }

        /// <summary>Somebody waits for others by Signe: whoever is near hears of it.</summary>
        void Called(SledMeet m, SledKind k)
        {
            if (SharedWorld.LocalAbsent) return;
            bool mine = m.By == MyNet;
            bool near = world.Player.GlobalPosition.DistanceTo(KeeperAt) < Within * 1.5f;
            if (mine && near) Signe?.Say(Loc.N("Hop on, everybody! Who else is coming?"));
            if (!mine && near) world.Toast(Loc.F("{0} is about to sled down {1}: come along!", m.Riders.Count > 0 ? m.Riders[0].Name : "?", Loc.T(k.Name)));
        }

        /// <summary>The day's flags for it, and how Ansgar and Liv go down.</summary>
        void Prepare(SledView v)
        {
            var (run, hf, kind, day, seed) = (Run, world.HF, v.Kind, v.Meet.Day, WorldLayout.Seed);
            v.Flags = SledKinds.Flags(kind, run, seed, day);
            var flags = v.Flags;
            v.Rides = Task.Run(() => SledRival.Make(run, hf, kind, flags, seed + day * 13 + v.Meet.Id));
        }

        // ---------------------------------------------------------------- as the game that keeps the world (alone: this one)

        readonly Dictionary<string, (string Req, string Answer)> answered = new();

        void Do(IAvatar who, string arg)
        {
            var o = JsonNode.Parse(arg);
            string key = (string)o["key"];
            if (string.IsNullOrEmpty(key) || Run == null) return;
            int net = who.NetId;
            double now = Clock;
            string no = null;
            switch ((string)o["do"])
            {
                case "call": no = meets.Call((string)o["kind"], net, key, who.DisplayName, OthersBy(who), Today, now); break;
                case "join": no = meets.Join((int?)o["id"] ?? 0, net, key, who.DisplayName, now); break;
                case "leave": meets.Leave(net, now); break;
                case "go": meets.Go(net, now); break;
                case "ready": meets.Ready(net, now); break;
                case "done": Done(who, key, o, now); break;
            }
            if (no != null) SharedWorld.Tell(who, "sled_did", new JsonObject { ["no"] = no }.ToJsonString());
        }

        /// <summary>Is anybody else about who may want to come along?</summary>
        bool OthersBy(IAvatar who)
        {
            foreach (var a in SharedWorld.Everyone(world.Player)) if (a.NetId != who.NetId && a.Present && a.Ground.DistanceTo(KeeperAt) < Within) return true;
            return false;
        }

        void Done(IAvatar who, string key, JsonNode o, double now)
        {
            string req = (string)o["req"];
            if (string.IsNullOrEmpty(req)) return;
            if (answered.TryGetValue(key, out var last) && last.Req == req) { SharedWorld.Tell(who, "sled_did", last.Answer); return; }
            int time = (int?)o["time"] ?? 0;
            var theirs = (o["theirs"] as JsonArray)?.Select(x => (int)x).ToArray();
            int place = meets.Done(who.NetId, time, (int?)o["flags"] ?? 0, theirs, now, out var m);
            var a = new JsonObject { ["req"] = req, ["place"] = place };
            RecordResult what = null;
            if (place > 0)
            {
                what = Book.Enter(m.Kind, key, who.DisplayName, time, world.Time.Day);
                a["at"] = what.Place; a["better"] = what.Better; a["record"] = what.Record; a["before"] = what.Before;
                Revision++;
                SharedWorld.Tell(null, "sled", Book.ToJson().ToJsonString());
            }
            string answer = a.ToJsonString();
            answered[key] = (req, answer);
            if (what is { Record: true })
            {
                string news = new JsonObject { ["kind"] = m.Kind, ["name"] = who.DisplayName, ["time"] = time, ["id"] = who.NetId }.ToJsonString();
                SharedWorld.Tell(null, "sled_news", news);
                News(news);
            }
            SharedWorld.Tell(who, "sled_did", answer);
        }

        void News(string data)
        {
            var o = JsonNode.Parse(data);
            if (SharedWorld.LocalAbsent || SledKinds.Get((string)o["kind"]) is not { } k || ((int?)o["id"] ?? 0) == MyNet) return;
            world.Toast(Loc.F("{0} sledded down {1} in {2}: nobody was ever faster", (string)o["name"], Loc.T(k.Name), RecordBook.Clock((int?)o["time"] ?? 0)));
        }

        // ---------------------------------------------------------------- every frame

        (int Net, bool Follower) session;

        public void Tick(double delta)
        {
            if (Run == null) return;
            float dt = (float)delta;
            // (into another game, or out of it: no race goes on)
            if (session != (SharedWorld.MyId, SharedWorld.Follower))
            {
                session = (SharedWorld.MyId, SharedWorld.Follower);
                Quit(); meets.Clear(); Waiting = Racing = null; handed = null; answered.Clear(); known.Clear();
                if (Lifting) { lift = -1f; if (veil != null) veil.White = 0f; world.Player.ControlsEnabled = true; }
            }
            if (!SharedWorld.Follower)
            {
                string all = null;
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId))
                    {
                        SharedWorld.Tell(o, "sled", all ??= Book.ToJson().ToJsonString());
                        foreach (var m in meets.All) if (m.Phase != SledPhase.Over) SharedWorld.Tell(o, "sled_race", m.ToJson(Clock).ToJsonString());
                    }
                SharedWorld.KeepPresent(known);
                meets.Step(Clock, here ??= net => net == SharedWorld.MyId ? !SharedWorld.LocalAbsent : SharedWorld.IsHere(net));
            }
            else if (known.Count > 0) known.Clear();
            if (handed != null && Clock - asked > Patience) Send();
            if (Racing is { Off: true } v) v.T += dt;
            StepLift(dt);
            Ride?.Step(dt);
            TickPlace(dt);
            TickRun(dt);
            Keys();
            // (somebody tried to walk up the run)
            if (world.Player.Slipped) { world.Player.Slipped = false; if (Clock - slipT > 8) { slipT = Clock; world.Toast(Loc.T("Too slippery to walk up. Signe brings you to the top with a sled")); } }
        }
        Func<int, bool> here;
        double slipT = -100;

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Run != null) yield return new MapMark(KeeperAt, Loc.T(SledRun.Name), "sledding", MapSign.Sled);
        }
    }
}
