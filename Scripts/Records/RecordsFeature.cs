// Records (Records/): somebody keeps the times of what is done as fast as one can, and pays whoever comes to the end. The first is Osric in
// Hearthwick, with the races on Argent, the noble steed he lends: one to each of the other towns, and the big one, through a ring in every town and
// back to him (Model/RecordKinds.cs). Whoever came to the end of every one of them is given a horse of their own (Horses/HorsesFeature.Prize.cs).
// This file is the feature: his book, the steeds, the run being taken; .Place.cs has him and his place, RecordRun.cs what one does, RecordScreen.cs his
// page, RecordPanel.cs what one sees on the way, .Mcp.cs the tools.
//
// The book is the living world's (SharedWorld): the authority keeps it (Model/RecordBook.cs) and saves it with the world; whoever comes
// to the end hands in their time (record_do) and is told what it was worth (record_did), everybody else gets the whole book (records) and, of
// a new record, the news (record_news). The time is the racer's own game's, its physics steps added up, so nobody loses by a slow
// connection; the authority only refuses what no horse can do. The coins go into the racer's own purse once the time is written down.
//
// A steed is no horse of the world's: nobody owns one, none is saved. Every racer has their own (`steed:` and their net id), which each game
// puts there itself while that player rides one (Net/RemotePlayer.cs), and sends home afterwards.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Ambient;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Mcp;
using Hearthwick.Player;
using Hearthwick.Records.Model;
using Hearthwick.SeaLife;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Records
{
    [GameFeature("records", 354)]
    public sealed partial class RecordsFeature : Node3D, IGameFeature, IMapMarks, IMcpState
    {
        const double Patience = 4;
        const string SteedId = "steed:";
        /// <summary>The steed's look (Ambient/AnimalMeshes.Noble.cs).</summary>
        public static readonly HorseLook SteedLook = new() { Name = RecordKinds.Steed, Pattern = HorseLook.NoblePattern, Tack = true };
        public static bool IsSteed(string horse) => horse != null && horse.StartsWith(SteedId, StringComparison.Ordinal);

        GameWorld world;
        readonly HashSet<int> known = new();
        public RecordBook Book { get; } = new();
        /// <summary>Goes up whenever the book changed.</summary>
        public int Revision { get; private set; }
        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string Me => Bag?.Key;
        /// <summary>The record being taken by this player, or null.</summary>
        public RecordRun Run { get; private set; }
        static double Clock => Time.GetTicksMsec() / 1000.0;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Records";
            AnimalMeshes.HorseOf(SteedLook).Start();
            AnimalMeshes.HorseOf(HorsesFeature.PrizeLook).Start();
            _ = RingNode.Hoop;
            RecordLight.Prepare();
            BuildPlace();
            SharedWorld.On("record_do", Do);
            SharedWorld.OnEvent("record_did", Did);
            SharedWorld.OnEvent("record_news", News);
            SharedWorld.OnEvent("records", d => { Book.Read(JsonNode.Parse(d)); Revision++; });
        }

        /// <summary>The records of this world: the races and the tour.</summary>
        public IReadOnlyList<RecordKind> Kinds => RecordKinds.Of(world.HF);
        HorsesFeature Stable => world.Feature<HorsesFeature>();

        /// <summary>How many of the races this player rode.</summary>
        public int Ridden => RecordKinds.Ridden(Kinds, Book, Me);
        /// <summary>The horse they won by it, or null.</summary>
        public Horse MyPrize => Stable?.PrizeFor(Me);
        bool won;
        /// <summary>What is to be said about the prize after a race (shown), or null: they have had it for long.</summary>
        public string PrizeNews() => won ? Loc.F("Every race ridden: {0} is yours!", MyPrize?.Look.Name ?? RecordKinds.Prize)
            : MyPrize != null ? null : Loc.F("{0} of {1} races ridden. Ride them all and {2} is yours.", Ridden, Kinds.Count, RecordKinds.Prize);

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
        }

        // ---------------------------------------------------------------- the steeds

        readonly Dictionary<string, Horse> steeds = new();
        readonly List<(Horse Steed, double Until)> leaving = new();
        /// <summary>Is one out (the pavilion is empty then)?</summary>
        public bool SteedOut => steeds.Count > 0;

        Horse Put(string id, Vector3 at, float yaw)
        {
            if (steeds.TryGetValue(id, out var h) && IsInstanceValid(h)) { leaving.RemoveAll(x => x.Steed == h); return h; }
            h = new Horse { Id = id, Name = "Steed", Steed = true, Yaw = yaw };
            h.SetLook(SteedLook);
            AddChild(h);
            h.GlobalPosition = at;
            return steeds[id] = h;
        }

        /// <summary>The player's own, ready to be ridden.</summary>
        public Horse Saddle(Vector3 at, float yaw)
        {
            var h = Put(SteedId + SharedWorld.MyId, at, yaw);
            h.Puppet = false;
            h.StandAt(at, yaw, 0f);
            return h;
        }

        /// <summary>The one another player rides (Net/RemotePlayer.cs).</summary>
        public Horse SteedOf(string id, Vector3 at) => id == SteedId + SharedWorld.MyId && Run != null ? null : Put(id, at, 0f);

        /// <summary>Its rider got off: it trots home, and is gone once it is there or out of the way.</summary>
        public void LetGo(Horse h)
        {
            if (h == null || !IsInstanceValid(h) || leaving.Any(x => x.Steed == h)) return;
            h.Held = false;
            if (Spot != null) h.CallTo(HomeAt);
            leaving.Add((h, Clock + 7));
        }

        void TickSteeds()
        {
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var (h, until) = leaving[i];
                bool here = IsInstanceValid(h), home = here && Spot != null && h.GlobalPosition.DistanceTo(HomeAt) < 4.2f;
                if (here && !home && Clock < until) continue;
                leaving.RemoveAt(i);
                Gone(h, here && !home);
            }
        }

        void Gone(Horse h, bool shows)
        {
            foreach (var k in steeds.Where(x => x.Value == h).Select(x => x.Key).ToList()) steeds.Remove(k);
            if (!IsInstanceValid(h)) return;
            if (shows) { var n = new SteedGone(); AddChild(n); n.GlobalPosition = h.GlobalPosition + Vector3.Up * 1.2f; }
            h.QueueFree();
        }

        // ---------------------------------------------------------------- the run

        /// <summary>What a run came to (the panel shows it for a while), or null.</summary>
        public (RecordKind Kind, int Time, RecordResult What)? Result { get; private set; }
        public double ResultAt { get; private set; }

        static RecordRun New(RecordKind kind) => new TownsRun { Kind = kind };

        /// <summary>Why the player cannot begin now (English), or null.</summary>
        public string Problem(RecordKind kind)
        {
            if (Run != null) return Loc.N("You are taking a record already");
            if (waiting != null) return Loc.N("Your last time is still being written down");
            return kind != null ? TownsRun.Problem(world, this) : Loc.N("Nobody keeps that record");
        }

        /// <summary>Begins; or why not (English).</summary>
        public string Start(RecordKind kind)
        {
            if (Problem(kind) is string why) return why;
            Close();
            Result = null;
            won = false;
            var r = New(kind);
            r.Feature = this; r.World = world;
            Run = r;
            AddChild(r);
            r.Begin();
            _ = RingSound(); _ = SeaSound.Get(ref homeSound, RecordSounds.RenderHome); _ = SeaSound.Get(ref recordSound, RecordSounds.RenderRecord); _ = SeaSound.Get(ref lostSound, RecordSounds.RenderLost); _ = SeaSound.Get(ref goSound, RecordSounds.RenderGo);

            osric?.Say(Loc.N("Ready? On my count!"));
            world.Feature<Journal.JournalFeature>()?.Deed("record_try");
            return null;
        }

        /// <summary>No more of it, and nothing is said (another game, a new one).</summary>
        void Quit()
        {
            var r = Run;
            Run = null;
            r?.End();
            // (but for those that other players are riding right now)
            foreach (var h in steeds.Values.ToList()) if (!IsInstanceValid(h) || h.PuppetRider == null) Gone(h, false);
            leaving.Clear();
        }

        /// <summary>It came to nothing (RecordRun.Lose).</summary>
        public void Lost(RecordRun r, string why)
        {
            if (Run != r) return;
            Run = null;
            r.End();
            if (why != null) world.Toast(Loc.F(why, RecordKinds.Steed));
            Sound(ref lostSound, RecordSounds.RenderLost, 1f, 0.5f);
        }

        /// <summary>It came to its end, and everybody is off.</summary>
        public void Over(RecordRun r) { if (Run == r) { Run = null; r.End(); } }

        /// <summary>The count: 3, 2, 1, and 0 for the start.</summary>
        public void Beat(int n)
        {
            if (n > 0) { Sound(ref countSound, RecordSounds.RenderCount, 1f, 0.5f); return; }
            Sound(ref goSound, RecordSounds.RenderGo, 1f, 0.6f);
            osric?.Say(Loc.N("Ride!"));
            osric?.Wave();
        }

        /// <summary>A ring was ridden through.</summary>
        public void Through(TownsRun r, int ring, int done, int all)
        {
            // (a step of the scale up with every ring)
            int[] scale = { 0, 2, 4, 5, 7, 9, 11, 12 };
            Sound(ref ringSound, RecordSounds.RenderRing, Mathf.Pow(2f, (scale[Math.Min(done - 1, scale.Length - 1)] - 5) / 12f), 0.6f);
            string town = r.Ride.Rings[ring].Town.Name;
            // (a race ends there: its time is told instead)
            if (r.Ride.OneWay) return;
            world.Toast(done == all ? Loc.F("{0} is done, and that was the last ring. Back to {1}!", town, r.Kind.Keeper) : Loc.F("{0} is done! {1} of {2}", town, done, all));
        }

        // ---------------------------------------------------------------- handing a time in

        sealed class Handed { public string Req = Guid.NewGuid().ToString("N")[..12]; public RecordKind Kind; public int Time; }
        Handed waiting;
        double asked;
        (int, bool) session;
        public bool Busy => waiting != null;

        public void HandIn(RecordRun r)
        {
            waiting = new Handed { Kind = r.Kind, Time = r.Hundredths };
            Send();
        }

        void Send()
        {
            asked = Clock;
            session = (SharedWorld.MyId, SharedWorld.Follower);
            var arg = new JsonObject { ["req"] = waiting.Req, ["kind"] = waiting.Kind.Id, ["key"] = Me, ["time"] = waiting.Time }.ToJsonString();
            if (!SharedWorld.Ask("record_do", arg)) Do(world.Player, arg);
        }

        void Did(string data)
        {
            var o = JsonNode.Parse(data);
            if (waiting == null || (string)o["req"] != waiting.Req) return;
            var w = waiting;
            waiting = null;
            if ((string)o["why"] is string why) { world.Toast(Loc.T(why)); return; }
            var what = new RecordResult((int?)o["place"] ?? 0, (bool?)o["better"] ?? false, (bool?)o["record"] ?? false, (int?)o["before"] ?? 0, (int?)o["old"] ?? 0, (string)o["oldname"]);
            Result = (w.Kind, w.Time, what);
            ResultAt = Clock;
            int coins = w.Kind.Coins(what);
            Bag?.Earn(coins);
            won = (bool?)o["prize"] ?? false;
            string time = RecordBook.Clock(w.Time);
            if (what.Record) Sound(ref recordSound, RecordSounds.RenderRecord, 1f, 0.7f); else Sound(ref homeSound, RecordSounds.RenderHome, 1f, 0.6f);
            // (from a race to a town nobody hears him)
            if (w.Kind.To == null) osric?.Say(what.Record ? Loc.N("{0}! Nobody ever did it faster. I write your name at the top!") : what.Better && what.Before > 0 ? Loc.N("{0}! Faster than ever before, for you. Well ridden!")
                : what.Better ? Loc.N("{0}! That goes in the book, with your name to it.") : Loc.N("{0}. You did better once, but a ride is a ride. Here, you earned it."), time);
            if (w.Kind.To == null) osric?.Wave();
            world.Toast(w.Kind.To == null ? Loc.F("Your time: {0}. {1} gives you {2} coins", time, w.Kind.Keeper, coins) : Loc.F("{0} in {1}! That is worth {2} coins", w.Kind.Title, time, coins));
            var j = world.Feature<Journal.JournalFeature>();
            j?.Deed(w.Kind.To == null ? "record_tour" : "record_race");
            if (what.Record) j?.Deed("record_held");
            if (won) Given(j);
        }

        /// <summary>Every race is ridden: the prize is this player's.</summary>
        void Given(Journal.JournalFeature j)
        {
            Sound(ref recordSound, RecordSounds.RenderRecord, 1f, 0.7f);
            j?.Deed("prize_horse");
            if (MyPrize is not { } h) return;
            Stable.LastRidden = h;
            bool near = h.GlobalPosition.DistanceTo(world.Player.Here) < 60f;
            if (near) { var n = new SteedGone(); AddChild(n); n.GlobalPosition = h.GlobalPosition + Vector3.Up * 1.2f; osric?.Say(Loc.N("Every race, every road! {0} is yours, for good. Look after each other."), h.Look.Name); }
            world.Toast(near ? Loc.F("You rode every race: {0} is yours, for good!", h.Look.Name) : Loc.F("You rode every race: {0} is yours, for good! Your horse waits by {1}; whistle and it comes.", h.Look.Name, RecordKinds.Towns.Keeper));
        }

        // ---- as the game that keeps the book (alone: this one)

        readonly Dictionary<string, (string Req, string Answer)> answered = new();

        void Do(IAvatar who, string arg)
        {
            var o = JsonNode.Parse(arg);
            string req = (string)o["req"], key = (string)o["key"];
            if (string.IsNullOrEmpty(req) || string.IsNullOrEmpty(key) || RecordKinds.Get(world.HF, (string)o["kind"]) is not { } kind) return;
            if (answered.TryGetValue(key, out var last) && last.Req == req) { SharedWorld.Tell(who, "record_did", last.Answer); return; }
            int time = (int?)o["time"] ?? 0;
            var a = new JsonObject { ["req"] = req };
            RecordResult what = null;
            if (time <= 0 || time > RecordBook.Longest || !RecordKinds.Possible(kind, time)) a["why"] = Loc.N("No horse is that fast: the time does not count");
            else
            {
                what = Book.Enter(kind.Id, key, who.DisplayName, time, world.Time.Day);
                a["place"] = what.Place; a["better"] = what.Better; a["record"] = what.Record; a["before"] = what.Before; a["old"] = what.Old; a["oldname"] = what.OldName;
                // (before the answer, so that the horse is there when its rider hears of it)
                if (Spot != null && RecordKinds.Ridden(Kinds, Book, key) == Kinds.Count && Stable.Award(key, who.DisplayName, HomeAt, Spot.Yaw) != null) a["prize"] = true;
            }
            string answer = a.ToJsonString();
            answered[key] = (req, answer);
            if (what != null)
            {
                Revision++;
                SharedWorld.Tell(null, "records", Book.ToJson().ToJsonString());
                if (a["prize"] != null)
                {
                    string news = new JsonObject { ["prize"] = true, ["name"] = who.DisplayName, ["id"] = who.NetId }.ToJsonString();
                    SharedWorld.Tell(null, "record_news", news);
                    News(news);
                }
                if (what.Record)
                {
                    string news = new JsonObject { ["kind"] = kind.Id, ["name"] = who.DisplayName, ["time"] = time, ["id"] = who.NetId }.ToJsonString();
                    SharedWorld.Tell(null, "record_news", news);
                    News(news);
                }
            }
            SharedWorld.Tell(who, "record_did", answer);
        }

        void News(string data)
        {
            var o = JsonNode.Parse(data);
            if (SharedWorld.LocalAbsent || ((int?)o["id"] ?? 0) == SharedWorld.MyId) return;
            if ((bool?)o["prize"] ?? false) { world.Toast(Loc.F("{0} rode every race, and {1} is theirs!", (string)o["name"], RecordKinds.Prize)); return; }
            if (RecordKinds.Get(world.HF, (string)o["kind"]) is not { } k) return;
            world.Toast(Loc.F("A new record! {0}: {1} did it in {2}", k.Title, (string)o["name"], RecordBook.Clock((int?)o["time"] ?? 0)));
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            if (!SharedWorld.Follower)
            {
                string all = null;
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId)) SharedWorld.Tell(o, "records", all ??= Book.ToJson().ToJsonString());
                SharedWorld.KeepPresent(known);
            }
            else if (known.Count > 0) known.Clear();
            if (waiting != null && session != (SharedWorld.MyId, SharedWorld.Follower)) { if (session.Item2 || SharedWorld.Follower) waiting = null; else session = (SharedWorld.MyId, false); }
            if (waiting != null && Clock - asked > Patience) Send();
            // (a game joined or opened to others on the way: the others know the steed by its rider's id)
            if (Run is TownsRun { Steed: { } mine } && mine.Id != SteedId + SharedWorld.MyId) { steeds.Remove(mine.Id); steeds[mine.Id = SteedId + SharedWorld.MyId] = mine; }
            TickSteeds();
            TickPlace((float)delta);
        }

        // ---------------------------------------------------------------- sounds

        Task<AudioStreamWav> countSound, goSound, ringSound, homeSound, recordSound, lostSound;
        AudioStreamPlayer voice, second;
        AudioStreamWav RingSound() => SeaSound.Get(ref ringSound, RecordSounds.RenderRing);

        void Sound(ref Task<AudioStreamWav> what, Func<float[]> render, float pitch, float loud)
        {
            if (SeaSound.Get(ref what, render) is not { } made) return;
            if (voice == null) { AddChild(voice = new AudioStreamPlayer { Name = "Voice" }); AddChild(second = new AudioStreamPlayer { Name = "Second" }); }
            (voice, second) = (second, voice);
            voice.Stream = made; voice.PitchScale = pitch; voice.VolumeDb = Mathf.LinearToDb(loud);
            voice.Play();
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Spot != null) yield return new MapMark(KeeperAt, Loc.F("{0}, keeper of records", RecordKinds.Towns.Keeper), "records", MapSign.Cup);
            if (Run != null) foreach (var m in Run.Marks()) yield return m;
        }
    }
}
