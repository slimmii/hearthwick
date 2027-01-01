// The gliding contest on the highest summit (Soaring/): Falka, who has a platform there over the edge, bets that nobody flies farther than she
// does. One leaps off beside her with a racing wing she lends, and whoever comes down the farthest from the platform has won. There are no points:
// every hundred metres are worth a coin, and the winner takes a purse. This file is the feature: the book, a flight and what it pays, the way back
// up; .Place.cs has the platform, SoarRun.cs the flight, Falka.cs her, SoarScreen.cs her page, SoarPanel.cs what one sees in the air, .Mcp.cs the tools.
//
// The book is the living world's (SharedWorld): the authority keeps it (Model/SoarBook.cs) and saves it with the world; whoever has flown hands it in
// (soar_do) and is told what place it gave (soar_did), everybody gets the whole book (soar) and, of a new farthest flight, the news (soar_news).
// Coins are in the player's own bag. Falka, her flight and the rising air are each game's own: the others see the player fly, as they always do.
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Bags;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Records.Model;
using Hearthwick.SeaLife;
using Hearthwick.Soaring.Model;
using Hearthwick.Trade.Model;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Soaring
{
    [GameFeature("soaring", 356)]
    public sealed partial class SoaringFeature : Node3D, IGameFeature, IMapMarks, IMcpState, IActionSource
    {
        const double Patience = 4;
        /// <summary>So long after coming down one may have oneself brought back up (s), and so far from there.</summary>
        const double RiseFor = 150;
        const float RiseWithin = 120f;

        GameWorld world;
        readonly HashSet<int> known = new();
        public SoarBook Book { get; } = new();
        /// <summary>Goes up whenever the book changed.</summary>
        public int Revision { get; private set; }
        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string Me => Bag?.Key;
        /// <summary>The flight this player is on, or null.</summary>
        public SoarRun Run { get; private set; }
        static double Clock => Time.GetTicksMsec() / 1000.0;
        int Today => Market.Day(world.Time.Day, world.Time.Hour);
        string DayKey => Market.DayKey(WorldLayout.Seed, Today);

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Soaring";
            BuildPlace();
            SharedWorld.On("soar_do", Do);
            SharedWorld.OnEvent("soar_did", Did);
            SharedWorld.OnEvent("soar_news", News);
            SharedWorld.OnEvent("soar", d => { Book.Read(JsonNode.Parse(d)); Revision++; });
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
            down = null;
            rising = -1f;
            answered.Clear();
            known.Clear();
        }

        // ---------------------------------------------------------------- a flight

        /// <summary>What a flight came to (the panel shows it for a while).</summary>
        public sealed record Ending(SoarKind Kind, int Metres, int Hers, int Caught, bool Won, int Coins, bool Half) { public SoarResult Book; public int Before; }
        public Ending Result { get; private set; }
        public double ResultAt { get; private set; }

        /// <summary>Has one flown so many of these today that they pay half?</summary>
        public bool Halved(SoarKind k) => Bag != null && Bag.Sold(DayKey, SoarKinds.Sold, k.Id) >= SoarKinds.FullADay;

        /// <summary>Why the player cannot fly it now (English), or null.</summary>
        public string Problem(SoarKind k)
        {
            var p = world.Player;
            if (Run != null) return Loc.N("You are flying already");
            if (waiting != null) return Loc.N("Your last flight is still being written down");
            if (!Book.Open(k, Me)) return k == SoarKinds.Eagle ? Loc.N("Win the Falcon's Flight first") : Loc.N("Win the Gosling's Flight first");
            if (p.Mermaid) return Loc.N("A mermaid does not fly");
            if (p.Riding != null || p.Spirit != null || p.Fainted || p.Swimming || p.HandsFull || p.Seated != null || p.Gliding || p.Carried != null || world.Mode != GameMode.Play) return Loc.N("Not now");
            return null;
        }

        /// <summary>Begins; or why not (English).</summary>
        public string Start(SoarKind k)
        {
            if (Spot == null) return Loc.N("Not now");
            if (Problem(k) is string why) return why;
            Close();
            Result = null;
            down = null;
            Falka.Home();
            Run = new SoarRun { Name = "Run", Feature = this, World = world, Kind = k, Day = Today };
            AddChild(Run);
            Falka.Say(k == SoarKinds.Gosling ? Loc.N("Watch me, then do as I do!") : k == SoarKinds.Falcon ? Loc.N("Eyes on the air, not on me!") : Loc.N("Right. Now I mean it."));
            return null;
        }

        /// <summary>No more of it, and nothing is said (another game, a teleport).</summary>
        void Quit()
        {
            var r = Run;
            Run = null;
            if (r != null) { r.End(); r.QueueFree(); }
            Falka?.Home();
        }

        /// <summary>It does not count: they were carried off, the storm had them...</summary>
        public void Lost(SoarRun r, string say)
        {
            if (Run != r) return;
            Quit();
            Sound(ref lostSound, RecordSounds.RenderLost, 0.5f);
            if (say != null) world.Toast(Loc.T(say));
        }

        /// <summary>The player gave it up before the leap.</summary>
        public void GiveUp() { if (Run == null) return; world.Player.StowGlider(); Quit(); }

        /// <summary>Both are down.</summary>
        public void Finish(SoarRun r)
        {
            if (Run != r) return;
            var k = r.Kind;
            int mine = Math.Clamp((int)r.Metres, 0, SoarKinds.MostMetres), hers = (int)r.Hers.Metres;
            bool won = mine > hers;
            int before = Bag?.Sold(DayKey, SoarKinds.Sold, k.Id) ?? 0, coins = SoarKinds.Pays(k, mine, won, before);
            Result = new Ending(k, mine, hers, r.Caught, won, coins, before >= SoarKinds.FullADay && coins > 0) { Before = Book.Of(k.Id, Me)?.Best ?? 0 };
            ResultAt = Clock;
            down = new Landing(world.Player.GlobalPosition, Clock);
            Falka.Land(r.Hers);
            Run = null;
            r.End();
            r.QueueFree();
            Bag?.NoteSale(DayKey, SoarKinds.Sold, k.Id, 1);
            if (coins > 0) { Bag?.Earn(coins); world.Toast(Loc.F("{0} gives you {1} coins", SoarKinds.Keeper, coins)); }
            if (won) Sound(ref recordSound, RecordSounds.RenderRecord, 0.65f); else Sound(ref homeSound, RecordSounds.RenderHome, 0.5f);
            var j = world.Feature<Journal.JournalFeature>();
            j?.Deed("soar_flight");
            if (won) j?.Deed("soar_won");
            if (won && k == SoarKinds.Eagle) j?.Deed("soar_eagle");
            if (r.Caught >= 6) j?.Deed("soar_air");
            waiting = new Handed { Kind = k, Metres = mine, Won = won };
            Send();
        }

        // ---------------------------------------------------------------- back up

        sealed record Landing(Vector3 At, double When);
        Landing down;
        float rising = -1f;
        StormVeil veil;

        /// <summary>May the player be brought back up to the platform now (not an agent: it goes up as anybody else does)?</summary>
        public bool MayRise => down != null && Run == null && rising < 0f && !AgentMode.Active && Clock - down.When < RiseFor && world.Mode == GameMode.Play && waiting == null && world.Player is { Riding: null, Spirit: null, Fainted: false, Gliding: false, Carried: null, HandsFull: false } p
            && (p.IsOnFloor() || p.Swimming) && p.GlobalPosition.DistanceTo(down.At) < RiseWithin;

        /// <summary>Everything goes white as in a cloud, and they stand on the platform again.</summary>
        public void Rise()
        {
            if (!MayRise) return;
            rising = 0f;
            world.Player.ControlsEnabled = false;
        }

        void StepRise(float dt)
        {
            const float half = 0.55f;
            if (rising < 0f) return;
            bool up = rising < half;
            rising += dt;
            if (veil == null) { veil = new StormVeil { Name = "SoarVeil" }; veil.SetAnchorsPreset(Control.LayoutPreset.FullRect); UiRoot.Instance?.AddScreen(veil); }
            if (up && rising >= half)
            {
                down = null;
                Falka.Home();
                world.Player.Teleport(CustomerAt + Vector3.Up * 0.05f, KeeperYaw + Mathf.Pi);
                world.Cam.Yaw = Spot.Yaw + Spot.Hand * 0.9f; world.Cam.Pitch = 0.2f; world.Cam.Snap();
                Falka.Say(Result?.Won == true ? Loc.N("Here we are. I want to see that again!") : Loc.N("Here we are. Once more?"));
            }
            veil.White = rising < half ? rising / half : Mathf.Clamp(1f - (rising - half - 0.15f) / 0.7f, 0f, 1f);
            if (rising < half * 2f + 0.4f) return;
            veil.White = 0f;
            rising = -1f;
            if (world.Mode == GameMode.Play) world.Player.ControlsEnabled = true;
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (MayRise) yield return PlayerAction.Key(GameInput.Skip, Loc.F("Back up to the platform with {0}", SoarKinds.Keeper), ActionSlot.Context, 3) with { Short = Loc.T("Back up") };
        }

        // ---------------------------------------------------------------- handing a flight in

        sealed class Handed { public string Req = Guid.NewGuid().ToString("N")[..12]; public SoarKind Kind; public int Metres; public bool Won; }
        Handed waiting;
        double asked;
        (int, bool) session;
        public bool Busy => waiting != null;

        void Send()
        {
            asked = Clock;
            session = (SharedWorld.MyId, SharedWorld.Follower);
            var arg = new JsonObject { ["req"] = waiting.Req, ["kind"] = waiting.Kind.Id, ["key"] = Me, ["metres"] = waiting.Metres, ["won"] = waiting.Won }.ToJsonString();
            if (!SharedWorld.Ask("soar_do", arg)) Do(world.Player, arg);
        }

        void Did(string data)
        {
            var o = JsonNode.Parse(data);
            if (waiting == null || (string)o["req"] != waiting.Req) return;
            var w = waiting;
            waiting = null;
            var what = new SoarResult((int?)o["place"] ?? 0, (bool?)o["better"] ?? false, (bool?)o["record"] ?? false);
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
            if (string.IsNullOrEmpty(req) || string.IsNullOrEmpty(key) || SoarKinds.Get((string)o["kind"]) is not { } kind) return;
            if (answered.TryGetValue(key, out var last) && last.Req == req) { SharedWorld.Tell(who, "soar_did", last.Answer); return; }
            int metres = (int?)o["metres"] ?? 0;
            var what = Book.Enter(kind.Id, key, who.DisplayName, metres, (bool?)o["won"] ?? false, world.Time.Day);
            string answer = new JsonObject { ["req"] = req, ["place"] = what.Place, ["better"] = what.Better, ["record"] = what.Record }.ToJsonString();
            answered[key] = (req, answer);
            Revision++;
            SharedWorld.Tell(null, "soar", Book.ToJson().ToJsonString());
            if (what.Record)
            {
                string news = new JsonObject { ["kind"] = kind.Id, ["name"] = who.DisplayName, ["metres"] = metres, ["id"] = who.NetId }.ToJsonString();
                SharedWorld.Tell(null, "soar_news", news);
                News(news);
            }
            SharedWorld.Tell(who, "soar_did", answer);
        }

        void News(string data)
        {
            var o = JsonNode.Parse(data);
            if (SharedWorld.LocalAbsent || SoarKinds.Get((string)o["kind"]) is not { } k || ((int?)o["id"] ?? 0) == SharedWorld.MyId) return;
            world.Toast(Loc.F("{0} flew {1} m in {2}: nobody ever came farther", (string)o["name"], (int?)o["metres"] ?? 0, Loc.T(k.Name)));
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            if (!SharedWorld.Follower)
            {
                string all = null;
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId)) SharedWorld.Tell(o, "soar", all ??= Book.ToJson().ToJsonString());
                SharedWorld.KeepPresent(known);
            }
            else if (known.Count > 0) known.Clear();
            if (waiting != null && session != (SharedWorld.MyId, SharedWorld.Follower)) { if (session.Item2 || SharedWorld.Follower) waiting = null; else session = (SharedWorld.MyId, false); }
            if (waiting != null && Clock - asked > Patience) Send();
            TickPlace((float)delta);
            StepRise((float)delta);
            if (MayRise && !world.InteractUsed && GameInput.JustPressed(GameInput.Skip)) Rise();
        }

        // ---------------------------------------------------------------- sounds

        Task<AudioStreamWav> countSound, goSound, recordSound, homeSound, lostSound, cry, rise;
        AudioStreamPlayer voice, air;
        int counted;

        void Warm()
        {
            UpdraftNode.Prepare();
            _ = Paragliding.GliderMeshes.Racing(0); _ = Paragliding.GliderMeshes.Racing(1);
            _ = SeaSound.Get(ref countSound, RecordSounds.RenderCount); _ = SeaSound.Get(ref goSound, RecordSounds.RenderGo);
            _ = SeaSound.Get(ref recordSound, RecordSounds.RenderRecord); _ = SeaSound.Get(ref homeSound, RecordSounds.RenderHome); _ = SeaSound.Get(ref lostSound, RecordSounds.RenderLost);
            _ = SeaSound.Get(ref cry, SoarSounds.RenderCry); _ = SeaSound.Get(ref rise, SoarSounds.RenderRise);
        }

        void Play(ref AudioStreamPlayer on, AudioStreamWav made, float loud, float pitch)
        {
            if (made == null) return;
            if (on == null) AddChild(on = new AudioStreamPlayer());
            on.Stream = made; on.VolumeDb = Mathf.LinearToDb(loud); on.PitchScale = pitch;
            on.Play();
        }
        void Sound(ref Task<AudioStreamWav> what, Func<float[]> render, float loud) => Play(ref voice, SeaSound.Get(ref what, render), loud, 1f);
        public void Cry() => Play(ref air, SeaSound.Get(ref cry, SoarSounds.RenderCry), 0.5f, 1f);
        /// <summary>A column of rising air takes one up: a little higher every time.</summary>
        public void Whoosh() => Play(ref air, SeaSound.Get(ref rise, SoarSounds.RenderRise), 0.75f, Mathf.Pow(2f, Mathf.Min(12, Run?.Caught ?? 0) / 24f));

        void Counting()
        {
            int n = Run == null || Run.Settling ? 0 : Run.Phase == SoarPhase.Count ? Run.Count : -1;
            if (n == counted) return;
            counted = n;
            if (n > 0) Sound(ref countSound, RecordSounds.RenderCount, 0.5f); else if (n < 0) Sound(ref goSound, RecordSounds.RenderGo, 0.55f);
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Spot != null) yield return new MapMark(KeeperAt, Loc.T(SoarSpot.Name), "soaring", MapSign.Wing);
        }
    }
}
