// Carriages: bought from Axel, the cartwright, whose yard lies by the King's Road (Model/CarriageYard.cs, CarriageScreen.cs), and
// hitched to a horse (T by one). E on the box drives (the horse's own keys: Horses/Horse.cs), E lets others in; whoever sits in it, the
// driver too, may bring out the guitar (G, Campfire/GuitarFeature.cs). What each carriage does: Carriage.cs.
//
// They are the living world's (SharedWorld): the authority keeps the book (Model/CarriageBook.cs) and saves it with the world, a follower
// asks (carriage_do) and is told what came of it (carriage_did); every change, and a newcomer, gets the whole book (carriages). Coins
// leave the purse as one asks and come back if they were not taken, as with what is built together (Projects/ProjectsFeature.cs).
// Who sits where goes with the players themselves: the driver is sent as a rider of the horse, whoever sits behind them as on the train
// (StateFlags.OnTrain, car NetCar + the carriage's number, the seat), and every game puts them in its own copy (_Process, once all have moved).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Agents;
using Hearthwick.Art;
using Hearthwick.Bags;
using Hearthwick.Campfire;
using Hearthwick.Carriages.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.Player;
using Hearthwick.UI;
using Hearthwick.World;

namespace Hearthwick.Carriages
{
    [GameFeature("carriages", 352)]
    public sealed partial class CarriagesFeature : Node3D, IGameFeature, IActionSource, IMapMarks, IMcpState
    {
        /// <summary>Whoever sits in a carriage is sent as sitting in this car of the train, plus its number (1 to 100; the cable car's cabins are 250 and up).</summary>
        public const int NetCar = 100;
        public static bool IsNetCar(int car) => car is > NetCar and <= NetCar + CarriageBook.Most;
        /// <summary>From so far a horse comes to be hitched, by itself; so long it may take.</summary>
        const float FetchFrom = 60f, FetchTime = 20f;
        const double Patience = 4;
        /// <summary>How far the camera stands off a carriage.</summary>
        public const float CamDistance = 10.5f;

        GameWorld world;
        readonly Dictionary<int, Carriage> nodes = new();
        readonly HashSet<int> known = new();
        public CarriageBook Book { get; } = new();
        /// <summary>Goes up whenever the book changed.</summary>
        public int Revision { get; private set; }
        public CarriageYard Yard { get; private set; }
        public Bag Bag => world.Feature<BagFeature>()?.Bag;
        public string Me => Bag?.Key;
        public IReadOnlyList<Horse> Horses => world.Feature<HorsesFeature>().Horses;
        public IEnumerable<Carriage> All => nodes.Values;
        public Carriage NodeOf(int number) => nodes.TryGetValue(number, out var c) ? c : null;
        static double Clock => Time.GetTicksMsec() / 1000.0;

        public void Init(GameWorld w)
        {
            world = w;
            Name = "Carriages";
            ProcessPriority = 15;   // (once the horses and the other players have moved: Net/RemotePlayer.cs)
            Yard = CarriageYard.Get(w.HF);
            BuildYard();
            SharedWorld.On("carriage_do", Do);
            SharedWorld.OnEvent("carriage_did", Did);
            SharedWorld.OnEvent("carriages", d => Take(CarriageBook.Read(JsonNode.Parse(d)), false));
            Events.On(Events.GroundChanged, o => { if (o is GroundChange ch) foreach (var c in nodes.Values) if (ch.Contains(c.GlobalPosition.X, c.GlobalPosition.Z)) c.Wake(); });
        }

        // ---------------------------------------------------------------- the world's

        public JsonNode Save()
        {
            foreach (var c in nodes.Values) c.Note();
            return Book.ToJson();
        }

        public void Load(JsonNode data)
        {
            Reset();
            Take(CarriageBook.Read(data), true);
        }

        public void NewGame() => Reset();

        void Reset()
        {
            Close();
            GetOut();
            GiveBack();
            coming.Clear();
            answered.Clear();
            known.Clear();
            Take(new List<CarriageEntry>(), true);
        }

        /// <summary>The book is this now (now: a game is put into the world, everything stands where it says).</summary>
        void Take(List<CarriageEntry> all, bool now)
        {
            foreach (var n in nodes.Keys.ToList())
                if (all.All(e => e.Number != n || e.Shed || e.Kind != nodes[n].Kind || e.Paint != nodes[n].Entry.Paint)) Gone(n);
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (nodes.TryGetValue(e.Number, out var c))
                {
                    var o = c.Entry;
                    // (where one with a horse is, every game works out for itself)
                    (o.Owner, o.OwnerName, o.Horse, o.X, o.Y, o.Z, o.Yaw) = (e.Owner, e.OwnerName, e.Horse, e.X, e.Y, e.Z, e.Yaw);
                    all[i] = o;
                    c.Changed(now);
                }
                else if (!e.Shed) Put(e);
            }
            Book.All.Clear();
            Book.All.AddRange(all);
            Revision++;
        }

        Carriage Put(CarriageEntry e)
        {
            var c = nodes[e.Number] = new Carriage(this, e);
            AddChild(c);
            world.Interactables.Add(c);
            c.Changed(true);
            return c;
        }

        void Gone(int number)
        {
            if (!nodes.Remove(number, out var c)) return;
            if (world.Player.Riding == c) GetOut();
            if (c.Horse is { } h && h.Rider == world.Player) OffBox(h);
            world.Interactables.Remove(c);
            c.QueueFree();
        }

        // ---------------------------------------------------------------- who sits where

        /// <summary>The carriage another player sits in, and their seat (0: they drive), or null.</summary>
        public (Carriage In, int Seat)? SeatOf(RemotePlayer r)
        {
            if (r.InCarriage) return NodeOf(r.Latest.TrainCar - NetCar) is { } c ? (c, r.Latest.TrainSeat) : null;
            return r.Rides is { } h && h.Harness is { Backing: false } mine ? (mine, 0) : null;
        }

        /// <summary>The seat the player has (0 on the box; -1: they sit in none), and the carriage.</summary>
        public int Seat => world.Player.Riding is Carriage ? seat : Driven != null ? 0 : -1;
        int seat = 1;
        /// <summary>The carriage the player drives.</summary>
        public Carriage Driven => world.Player.Riding is Horse { Harness: { } c } ? c : null;
        /// <summary>The carriage the player is in, on the box or behind it.</summary>
        public Carriage Aboard => world.Player.Riding as Carriage ?? Driven;

        bool Taken(Carriage c, int i)
        {
            if (world.Player.Riding == c && seat == i) return true;
            foreach (var o in SharedWorld.Others) if (o is RemotePlayer r && SeatOf(r) is { } s && s.In == c && s.Seat == i) return true;
            return false;
        }

        /// <summary>Does anybody drive it?</summary>
        public static bool HasDriver(Carriage c) => c.Horse != null && (c.Horse.Rider != null || c.Horse.Puppet);

        public bool Anyone(Carriage c)
        {
            if (HasDriver(c)) return true;
            for (int i = 0; i < c.SeatCount; i++) if (Taken(c, i)) return true;
            return false;
        }

        /// <summary>The next free seat behind the driver's (-1: none): first those in the back, then the one beside them.</summary>
        public int FreeSeat(Carriage c)
        {
            for (int k = 1; k < c.SeatCount; k++)
            {
                int i = c.SeatCount == 2 ? 1 : k < c.SeatCount - 1 ? k + 1 : 1;
                if (!Taken(c, i)) return i;
            }
            return -1;
        }

        /// <summary>May the player take the reins? It is theirs, or its owner is in it; and nobody has them.</summary>
        public bool MayDrive(Carriage c)
        {
            if (c.Horse == null || c.Backing || HasDriver(c)) return false;
            if (c.Entry.Owner == Me) return true;
            foreach (var o in SharedWorld.Others) if (o is RemotePlayer r && r.PlayerName == c.Entry.OwnerName && SeatOf(r) is { } s && s.In == c) return true;
            return false;
        }

        public void Drive(Carriage c)
        {
            if (!MayDrive(c)) return;
            if (world.Player.Riding is Carriage) GetOut();
            world.Feature<HorsesFeature>().Mount(c.Horse);
        }

        /// <summary>The player has the reins of it (they got on its horse, or the horse they ride was hitched to it).</summary>
        public void OnBox(PlayerCharacter p, Carriage c)
        {
            p.Strumming = false;
            p.Rig.RideBounce = 0f;
            Look(c, 2f, CamDistance);
            world.Toast(Loc.T("You have the reins! W to go, Shift faster, G plays the guitar. The horse knows the way."));
            world.Feature<Journal.JournalFeature>()?.Deed("carriage");
        }

        /// <summary>The horse is out of the shafts: the player sits on its back.</summary>
        void OffBox(Horse h)
        {
            var p = world.Player;
            Unhand(p);
            p.Rig.Pose = RigPose.Ride;
            Look(h, 2f, 8.5f);
        }

        static void Unhand(PlayerCharacter p) { p.Strumming = false; p.Rig.RowGripL = p.Rig.RowGripR = null; p.Rig.RowLean = 0f; }

        void Look(Node3D at, float height, float distance)
        {
            world.Cam.Target = at;
            world.Cam.TargetHeight = height;
            world.Cam.Distance = distance;
        }

        /// <summary>Into a carriage, behind the driver (null: the next free seat).</summary>
        public bool GetIn(Carriage c, int? at = null)
        {
            var p = world.Player;
            int i = at ?? FreeSeat(c);
            if (p.Riding != null || i < 1 || Taken(c, i)) return false;
            if (p.Seated != null) p.StandUp(now: true);
            seat = i;
            p.Riding = c;
            p.CollisionLayer = 0;
            p.CollisionMask = 0;
            p.Velocity = Vector3.Zero;
            p.Strumming = false;
            c.Sit(p, p.Rig, i, false);
            world.SetMode(GameMode.Play);
            Look(c, 2f, CamDistance);
            world.Toast(Loc.F("In {0}. G plays the guitar, E gets out.", Loc.T(c.Kind.The)));
            return true;
        }

        /// <summary>Out of the carriage one sits in (not from the box: HorsesFeature.Dismount).</summary>
        public void GetOut()
        {
            var p = world.Player;
            if (p.Riding is not Carriage c) return;
            p.Riding = null;
            Unhand(p);
            p.Rig.Pose = RigPose.Normal;
            p.CollisionLayer = Terrain.LayerPlayer;
            p.CollisionMask = Terrain.LayerWorld | Terrain.LayerBuilding | Terrain.LayerCreature | Terrain.LayerProp | Terrain.LayerHidden;
            if (IsInstanceValid(c) && c.IsInsideTree()) p.Teleport(c.Beside(seat), c.Yaw);
            Look(p, 1.25f, 6.5f);
        }

        /// <summary>Everybody has moved: the carriages after their horses, and whoever sits in one along with it.</summary>
        public override void _Process(double delta)
        {
            if (world?.Player == null || nodes.Count == 0) return;
            float dt = (float)Math.Min(delta, 0.1);
            foreach (var c in nodes.Values) c.Step(dt);
            bool music = false;
            var p = world.Player;
            if (Aboard is { } mine && IsInstanceValid(mine))
            {
                mine.Sit(p, p.Rig, Seat, p.Strumming);
                p.Facing = p.Riding is Horse h ? h.Yaw : p.Rig.Rotation.Y;
                music = p.Strumming;
            }
            foreach (var o in SharedWorld.Others)
            {
                if (o is not RemotePlayer r || SeatOf(r) is not { } s) continue;
                bool plays = r.Rig.Pose == RigPose.Guitar;
                s.In.Sit(r, r.Rig, s.Seat, plays);
                music |= plays;
            }
            foreach (var c in nodes.Values) c.LayReins();
            // (the guitars were put on their laps before they moved)
            if (music) world.Feature<GuitarFeature>()?.Settle();
        }

        /// <summary>Another carriage stands where this one, or the horse before it, would come.</summary>
        public bool InTheWay(Carriage c, Horse h)
        {
            var at = c.Middle;
            var horse = new P2(h.GlobalPosition.X, h.GlobalPosition.Z);
            foreach (var o in nodes.Values)
                if (o != c && (o.Holds(at, c.Yaw, c.Kind.Half - 0.08f, (c.Kind.Back - c.Kind.Front) * 0.5f - 0.1f) || o.Holds(horse, h.Yaw, 0.3f, 1.1f))) return true;
            return false;
        }

        // ---------------------------------------------------------------- asking

        sealed class Want
        {
            public string Req = Guid.NewGuid().ToString("N")[..10], Op, Kind, Horse;
            public int Coins, Paint, Number;
            public JsonObject ToJson(string owner) => new() { ["req"] = Req, ["op"] = Op, ["kind"] = Kind, ["paint"] = Paint, ["n"] = Coins, ["number"] = Number, ["horse"] = Horse, ["owner"] = owner };
        }

        Want waiting;
        double asked;
        (int, bool) session;
        public bool Busy => waiting != null;
        /// <summary>Why the last thing asked did not happen (English; null: it did), and the carriage it was about.</summary>
        public string LastWhy { get; private set; }
        public int LastNumber { get; private set; }

        /// <summary>Why the player cannot buy one (English, Loc.N), or null.</summary>
        public string BuyProblem(CarriageKind k) => Bag == null || Yard == null ? Loc.N("Not now") : Book.BuyProblem(Me) ?? (Bag.Coins < k.Price ? Loc.N("Not enough coins") : null);

        /// <summary>Buys one. Why not (English, Loc.N), or null: on its way.</summary>
        public string Buy(CarriageKind k, int paint)
        {
            if (Busy) return Loc.N("One moment...");
            if (BuyProblem(k) is string why) return why;
            Bag.Earn(-k.Price);
            Ask(new Want { Op = "buy", Kind = k.Id, Paint = paint, Coins = k.Price });
            return null;
        }

        string About(string op, int number)
        {
            if (Busy) return Loc.N("One moment...");
            if (Book.Get(number) is not { } e || e.Owner != Me) return Loc.N("That is somebody else's carriage");
            if (NodeOf(number) is { } c && Anyone(c)) return Loc.N("Somebody sits in it");
            Ask(new Want { Op = op, Number = number });
            return null;
        }

        /// <summary>Has one's own brought to the yard; sells it again, for half. Why not, or null: on its way.</summary>
        public string Bring(int number) => About("bring", number);
        public string Sell(int number) => About("sell", number);

        /// <summary>Why a horse cannot be hitched to a carriage now (English, Loc.N), or null.</summary>
        public string HitchProblem(Carriage c, Horse h)
        {
            if (h is { Steed: true }) return Loc.N("A steed like that draws no carriage");
            if (h != null && !world.Feature<HorsesFeature>().Carries(h)) return Loc.N("That horse is somebody else's prize");
            if (Book.HitchProblem(c.Entry, h?.Id, Me) is string why) return why;
            if (h == null) return Loc.N("You have no horse near here. Whistle for it first");
            if (h.Puppet || h.Rider != null && h.Rider != world.Player) return Loc.N("Somebody rides that horse");
            return null;
        }

        /// <summary>The horse one would hitch to it: the one ridden last if it is about, else the nearest of one's own.</summary>
        public Horse HorseFor(Carriage c)
        {
            Horse best = null;
            float near = FetchFrom;
            var horses = world.Feature<HorsesFeature>();
            var last = horses.LastRidden;
            foreach (var h in Horses)
            {
                if (!horses.Mine(h) || h.Harness != null || h.Rider != null || h.Puppet) continue;
                float d = h.GlobalPosition.DistanceTo(c.GlobalPosition) * (h == last ? 0.25f : 1f);
                if (d < near) { near = d; best = h; }
            }
            return best;
        }

        public string Hitch(Carriage c, Horse h)
        {
            string why = Busy ? Loc.N("One moment...") : HitchProblem(c, h);
            if (why != null) { world.Toast(Loc.T(why)); return why; }
            if (h.GlobalPosition.DistanceTo(c.Stand) > 6f) world.Toast(Loc.F("{0} is on the way to the shafts", h.Look.Name));
            Ask(new Want { Op = "hitch", Number = c.Entry.Number, Horse = h.Id });
            return null;
        }

        /// <summary>Why the player may not unhitch it: its owner may, and anybody when nobody else is in it.</summary>
        public string UnhitchProblem(Carriage c) =>
            c.Entry.Horse == null ? Loc.N("There is no horse before it") : c.Entry.Owner != Me && Anyone(c) && Driven != c ? Loc.N("Somebody sits in it") : null;

        public string Unhitch(Carriage c)
        {
            string why = Busy ? Loc.N("One moment...") : UnhitchProblem(c);
            if (why != null) { world.Toast(Loc.T(why)); return why; }
            Ask(new Want { Op = "unhitch", Number = c.Entry.Number });
            return null;
        }

        void Ask(Want w) { waiting = w; Send(); }

        void Send()
        {
            asked = Clock;
            session = (SharedWorld.MyId, SharedWorld.Follower);
            var arg = waiting.ToJson(Me).ToJsonString();
            if (!SharedWorld.Ask("carriage_do", arg)) Do(world.Player, arg);
        }

        void Did(string data)
        {
            var o = JsonNode.Parse(data);
            if (waiting == null || (string)o["req"] != waiting.Req) return;
            var w = waiting;
            waiting = null;
            int n = (int?)o["n"] ?? 0, back = (int?)o["back"] ?? 0;
            LastWhy = (string)o["why"];
            LastNumber = (int?)o["number"] ?? w.Number;
            if (w.Coins > n) Bag?.Earn(w.Coins - n);
            if (back > 0) Bag?.Earn(back);
            Revision++;
            if (LastWhy != null) { world.Toast(Loc.T(LastWhy)); return; }
            if (w.Op == "buy") { axel?.Say(Loc.N("She's yours! Call your horse and hitch it up. Mind the corners.")); world.Feature<Journal.JournalFeature>()?.Deed("cartwright"); }
            else if (w.Op == "bring") axel?.Say(Loc.N("There she stands, wheels greased and all."));
            else if (w.Op == "sell") axel?.Say(Loc.N("I'll find her a good home."));
        }

        /// <summary>Into another game, or out of one: what was on its way is in the purse again.</summary>
        void GiveBack()
        {
            if (waiting == null) return;
            if (waiting.Coins > 0) Bag?.Earn(waiting.Coins);
            waiting = null;
        }

        // ---------------------------------------------------------------- answering, as the game that keeps them (alone: this one)

        readonly Dictionary<string, (string Req, string Answer)> answered = new();
        /// <summary>Horses on their way to be hitched.</summary>
        readonly List<(int Number, Horse Horse, double Until)> coming = new();

        void Do(IAvatar who, string arg)
        {
            var o = JsonNode.Parse(arg);
            string req = (string)o["req"], op = (string)o["op"], owner = (string)o["owner"];
            int coins = (int?)o["n"] ?? 0, n = 0, back = 0, number = (int?)o["number"] ?? 0;
            if (string.IsNullOrEmpty(req) || string.IsNullOrEmpty(owner)) return;
            if (answered.TryGetValue(owner, out var last) && last.Req == req) { SharedWorld.Tell(who, "carriage_did", last.Answer); return; }
            string why = null;
            var e = Book.Get(number);
            var c = NodeOf(number);
            switch (op)
            {
                case "buy":
                    if (CarriageKinds.Get((string)o["kind"]) is not { } k || coins != k.Price || Yard == null) { why = Loc.N("That is not for sale here"); break; }
                    if ((why = Book.BuyProblem(owner)) != null) break;
                    if (FreeBay(null) is not { } bay) { why = Loc.N("The yard is full: come back in a moment"); break; }
                    n = coins;
                    e = Book.Buy(k, (int?)o["paint"] ?? 0, owner, who.DisplayName);
                    number = e.Number;
                    Park(e, bay);
                    Put(e);
                    break;
                case var _ when e == null:
                    why = Loc.N("It is not there any more");
                    break;
                case "bring" or "sell" when e.Owner != owner:
                    why = Loc.N("That is somebody else's carriage");
                    break;
                case "bring" or "sell" when c != null && Anyone(c):
                    why = Loc.N("Somebody sits in it");
                    break;
                case "bring":
                    if (Yard == null || FreeBay(c) is not { } free) { why = Loc.N("The yard is full: come back in a moment"); break; }
                    e.Horse = null; e.Shed = false;
                    Park(e, free);
                    if (c == null) Put(e); else c.Changed(true);
                    break;
                case "sell":
                    back = CarriageBook.Back(e.Kind);
                    Book.All.Remove(e);
                    Gone(number);
                    break;
                case "hitch":
                    var h = Horses.FirstOrDefault(x => x.Id == (string)o["horse"]);
                    if (h == null || c == null) { why = Loc.N("It is not there any more"); break; }
                    if ((why = Book.HitchProblem(e, h.Id, owner)) != null) break;
                    bool ridden = h.Rider != null || h.Puppet;
                    if (ridden && who.Ground.DistanceTo(h.GlobalPosition) > 4f) { why = Loc.N("Somebody rides that horse"); break; }
                    float far = h.GlobalPosition.DistanceTo(c.Stand);
                    if (far > FetchFrom * 1.5f) { why = Loc.N("You have no horse near here. Whistle for it first"); break; }
                    if (ridden || far < 6f) { c.Note(); e.Horse = h.Id; c.Changed(false); break; }
                    coming.RemoveAll(x => x.Horse == h || x.Number == number);
                    coming.Add((number, h, Clock + FetchTime));
                    h.CallTo(c.Stand);
                    break;
                case "unhitch":
                    if (e.Horse == null || c == null) { why = Loc.N("There is no horse before it"); break; }
                    Loose(c);
                    break;
                default: return;
            }
            var answer = new JsonObject { ["req"] = req, ["n"] = n, ["back"] = back, ["why"] = why, ["number"] = number }.ToJsonString();
            answered[owner] = (req, answer);
            if (why == null) Spread();
            SharedWorld.Tell(who, "carriage_did", answer);
        }

        void Loose(Carriage c)
        {
            var h = c.Horse;
            c.Note();
            c.Entry.Horse = null;
            if (h?.Rider == world.Player) OffBox(h);
            c.Changed(false);
            if (h != null && h.Rider == null && !h.Puppet) h.Settle();
        }

        /// <summary>A place in the yard where nothing (else) stands: where it stands already, if it does. Is there none, one that stands there unused goes into the shed.</summary>
        P2? FreeBay(Carriage it)
        {
            Carriage At(P2 b) { foreach (var c in nodes.Values) if (c != it && (new P2(c.GlobalPosition.X, c.GlobalPosition.Z) - b).Length < 2.6f) return c; return null; }
            var here = it == null ? default : new P2(it.GlobalPosition.X, it.GlobalPosition.Z);
            if (it != null) foreach (var b in CarriageYard.Bays) { var p = Yard.ToWorld(b); if ((p - here).Length < 2.6f && At(p) == null) return p; }
            foreach (var b in CarriageYard.Bays) { var p = Yard.ToWorld(b); if (At(p) == null) return p; }
            foreach (var b in CarriageYard.Bays)
            {
                var p = Yard.ToWorld(b);
                if (At(p) is not { } c || c.Entry.Horse != null || Anyone(c)) continue;
                c.Entry.Shed = true;
                Gone(c.Entry.Number);
                return p;
            }
            return null;
        }

        void Park(CarriageEntry e, P2 at) { e.X = at.X; e.Z = at.Z; e.Y = world.HF.Height(at.X, at.Z); e.Yaw = Yard.Yaw; }

        void Spread()
        {
            Revision++;
            foreach (var c in nodes.Values) c.Note();
            SharedWorld.Tell(null, "carriages", Book.ToJson().ToJsonString());
        }

        /// <summary>The horses that were called to a carriage: once one is there it is hitched.</summary>
        void Fetch()
        {
            for (int i = coming.Count - 1; i >= 0; i--)
            {
                var (n, h, until) = coming[i];
                var c = NodeOf(n);
                if (c == null || c.Entry.Horse != null || !IsInstanceValid(h) || h.Rider != null || h.Puppet || h.Harness != null) { coming.RemoveAt(i); continue; }
                float d = h.GlobalPosition.DistanceTo(c.Stand);
                if (d > 5f && h.State == HorseState.Follow && Clock < until) continue;
                coming.RemoveAt(i);
                // (no way there, or too slow: it is there all the same, as one that was whistled for from afar)
                if (d > 5f) h.StandAt(c.Stand, c.Yaw, 0f);
                c.Note();
                c.Entry.Horse = h.Id;
                c.Changed(false);
                Spread();
            }
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(double delta)
        {
            if (!SharedWorld.Follower)
            {
                string all = null;
                foreach (var o in SharedWorld.Others)
                    if (known.Add(o.NetId))
                    {
                        if (all == null) { foreach (var c in nodes.Values) c.Note(); all = Book.ToJson().ToJsonString(); }
                        SharedWorld.Tell(o, "carriages", all);
                    }
                SharedWorld.KeepPresent(known);
                if (coming.Count > 0) Fetch();
            }
            else if (known.Count > 0) known.Clear();
            if (waiting != null && session != (SharedWorld.MyId, SharedWorld.Follower)) GiveBack();
            if (waiting != null && Clock - asked > Patience) Send();
            TickYard((float)delta);
            Keys();
            Deeds((float)delta);
        }

        void Keys()
        {
            var p = world.Player;
            if (world.Mode != GameMode.Play || p.Fainted || GameInput.Typing || IsOpen) return;
            if (p.Riding is Carriage)
            {
                if (GameInput.JustPressed(GameInput.Interact) && world.Focus == null) { GetOut(); world.InteractUsed = true; }
                return;
            }
            if (Driven is { } mine) { if (GameInput.JustPressed(GameInput.Skip)) Unhitch(mine); return; }
            if (world.Focus is not Carriage c || p.Riding != null) return;
            if (GameInput.JustPressed(GameInput.Rotate) && MayDrive(c)) GetIn(c);
            else if (GameInput.JustPressed(GameInput.Skip)) { if (c.Entry.Horse != null) Unhitch(c); else Hitch(c, HorseFor(c)); }
        }

        float along, sang;
        Vector3 wasAt;

        /// <summary>A ride in somebody else's carriage, and a song in one, are deeds.</summary>
        void Deeds(float dt)
        {
            if (Aboard is not { } c || SharedWorld.LocalAbsent) { along = sang = 0f; return; }
            var at = c.GlobalPosition;
            float step = at.DistanceTo(wasAt);
            wasAt = at;
            if (step > 3f) return;
            if (world.Player.Riding is Carriage && HasDriver(c) && (along += step) > 60f) world.Feature<Journal.JournalFeature>()?.Deed("carriage_ride");
            if (world.Player.Strumming && (sang += dt) > 20f) world.Feature<Journal.JournalFeature>()?.Deed("carriage_song");
        }

        // ---------------------------------------------------------------- the keys, for the HUD

        /// <summary>What one can do with a carriage: the one in focus, or the one one sits in.</summary>
        public IEnumerable<PlayerAction> ActionsBy(Carriage c)
        {
            var p = world.Player;
            if (p.Fainted) yield break;
            if (p.Riding == c)
            {
                yield return PlayerAction.Key(GameInput.Emote, p.Strumming ? Loc.T("Put the guitar away") : Loc.T("Play the guitar"), ActionSlot.Context, 31);
                if (world.Focus == null) yield return PlayerAction.Key(GameInput.Interact, Loc.T("Get out"), ActionSlot.Context, 40);
                yield break;
            }
            if (p.Riding != null) yield break;
            string called = c.Called;
            if (MayDrive(c) && FreeSeat(c) > 0) yield return PlayerAction.Key(GameInput.Rotate, Loc.T("Sit in the back"), ActionSlot.Context, 1) with { About = called };
            if (c.Entry.Horse != null) { if (UnhitchProblem(c) == null) yield return PlayerAction.Key(GameInput.Skip, Loc.T("Unhitch the horse"), ActionSlot.Context, 2) with { Short = Loc.T("Unhitch"), About = called }; }
            else if (c.Entry.Owner == Me)
            {
                var h = HorseFor(c);
                yield return PlayerAction.Key(GameInput.Skip, h != null ? Loc.F("Hitch up {0}", h.Look.Name) : Loc.T("Hitch up a horse"), ActionSlot.Context, 2, h == null ? Loc.T("You have no horse near here. Whistle for it first") : null) with { About = called };
            }
        }

        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (Driven is not { } c || w.Player.Fainted) yield break;
            yield return PlayerAction.Key(GameInput.Emote, w.Player.Strumming ? Loc.T("Put the guitar away") : Loc.T("Play the guitar"), ActionSlot.Context, 31);
            if (UnhitchProblem(c) == null) yield return PlayerAction.Key(GameInput.Skip, Loc.T("Unhitch the horse"), ActionSlot.Context, 35);
        }

        // ---------------------------------------------------------------- the map

        public IEnumerable<MapMark> MapMarks(GameWorld w)
        {
            if (Yard != null) yield return new MapMark(new Vector3(Yard.At.X, Yard.Ground, Yard.At.Z), Loc.F("{0}, cartwright", CarriageYard.Cartwright), "cartwright", MapSign.Wheel);
            foreach (var c in nodes.Values)
                if (c.Entry.Owner == Me && Aboard != c) yield return new MapMark(c.GlobalPosition, c.Called, "carriage:" + c.Entry.Number, MapSign.Wheel);
        }
    }
}
