// Multiplayer: open your game to the network (the pause menu, --host) and others join it (the title screen's "Join a
// game", --join=address). The world is shared through a server (Net/Shared/GameServer.cs): the host's game runs it on
// a thread and talks to it like everyone else, over a loopback link, so the same server also runs on its own (Server/).
//
// What is shared: the players (where they are, their look, waving, riding, swimming, chat), the lots (every edit, and
// who is building where: one builder per lot), the plots, the gates and the clock (the host's: a guest's time skips go
// back), and the living world: the train, the horses, the farm animals (and who leads which on a rope, and the pens
// they were put in), the villagers. One game simulates that (the authority: the host's, on a dedicated server whoever
// has been there longest; Core/SharedWorld.cs) and sends it (EntitySync.cs); the others follow it and ask it for what
// their players do. Only the birds, butterflies and the like are each game's own. A guest never saves their own game
// while they are in someone else's.
//
// This feature only translates: the world's events (Events.LotChanged, GateChanged, PlotAdded, PlotRemoved,
// AppearanceChanged) go out as messages, and messages from the others are applied to the world with `applying` set so
// they do not echo back.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Hearthwick.Building;
using Hearthwick.Building.Model;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Horses;
using Hearthwick.Mcp;
using Hearthwick.World;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Net
{
    public enum NetRole { None, Host, Guest }

    [GameFeature("net", 900)]
    public sealed partial class NetFeature : Node, IGameFeature, IMcpState, IActionSource
    {
        public IEnumerable<PlayerAction> Actions(GameWorld w)
        {
            if (Online) yield return PlayerAction.Page(GameInput.Accept, Loc.T("Chat"), "chat", 16);
        }

        public static NetFeature Instance { get; private set; }

        public NetRole Role { get; private set; }
        /// <summary>In a multiplayer game (hosting it or joined to one).</summary>
        public bool Online => Role != NetRole.None && joined;
        /// <summary>Joining: what is happening (for the join panel), or why it failed.</summary>
        public string Status { get; private set; }
        public bool Connecting => link != null && !joined;
        public string MyName { get; private set; }
        public string ServerName { get; private set; }
        /// <summary>Where others can join this game (hosting).</summary>
        public string JoinAddress { get; private set; }
        public int Ping => link?.Ping ?? 0;
        public IEnumerable<RemotePlayer> Others => remotes.Values;
        public GameServer Server => server;
        /// <summary>A chat line (name, or null for the server; text) for the chat box.</summary>
        public event Action<string, string> ChatLine;

        GameWorld world;
        GameServer server;
        EntitySync sync;
        int authorityId;
        double entityAcc, entityAllAcc;
        /// <summary>This game simulates the living world for everyone.</summary>
        public bool IsAuthority => Online && authorityId == myId;
        IClientLink link;
        bool joined, admin, applying;
        int myId;
        readonly Dictionary<int, RemotePlayer> remotes = new();
        readonly Dictionary<string, int> locks = new();
        readonly List<byte[]> inbox = new();
        /// <summary>What came in and is not handled yet: while the host's world is put in place (entering) the rest waits.</summary>
        readonly Queue<byte[]> waiting = new();
        bool entering;
        readonly NetWriter w = new();
        readonly Random rnd = new();
        Appearance joinLook;
        JsonObject joinAt;
        bool helloSent;
        string heldLot;
        double sendAcc, sinceSent, baseAcc;
        PlayerState lastSent;
        bool sentAny;
        double clockLast;
        bool clockSeen;
        float clockRateSeen;
        bool frozenSeen;

        LotsFeature Lots => world.Feature<LotsFeature>();
        PlotsFeature Plots => world.Feature<PlotsFeature>();

        public void Init(GameWorld gw)
        {
            world = gw;
            Instance = this;
            ProcessMode = ProcessModeEnum.Always;
            Events.On(Events.LotChanged, o => { if (o is LotNode lot) OnLotChanged(lot); });
            Events.On(Events.GateChanged, o => { if (o is GateChange g) OnGate(g); });
            Events.On(Events.PlotAdded, o => { if (o is LotSite s) OnPlotAdded(s); });
            Events.On(Events.PlotRemoved, o => { if (o is LotSite s) OnPlotRemoved(s); });
            Events.On(Events.AppearanceChanged, o => { if (o is Appearance a && Online && !applying) Send(w.Begin(Msg.Look).Str(LookText(a)), true); });
            if (Lots != null) Lots.BusyWith = BusyWith;
            sync = new EntitySync(gw);
            if (gw.Feature<Trains.RailwayFeature>() is Trains.RailwayFeature rail)
                rail.SeatTaken = (car, seat) => Online && remotes.Values.Any(r => r.OnTrain && r.Latest.TrainCar == car && r.Latest.TrainSeat == seat);
            if (gw.Feature<CableCar.CableCarFeature>() is CableCar.CableCarFeature cable)
                cable.SeatTaken = (cab, seat) => Online && remotes.Values.Any(r => r.OnTrain && r.Latest.TrainCar == CableCar.CableCarFeature.NetCar + cab && r.Latest.TrainSeat == seat);
            // (the UI comes after the world)
            gw.AfterStart(AddUi);
        }

        public JoinPanel JoinScreen { get; private set; }
        public ChatBox Chat { get; private set; }

        void AddUi()
        {
            var ui = UI.UiRoot.Instance;
            if (ui == null) return;
            JoinScreen = new JoinPanel { Name = "JoinPanel" };
            ui.AddScreen(JoinScreen);
            JoinScreen.MouseFilter = Control.MouseFilterEnum.Stop;
            Chat = new ChatBox { Name = "Chat" };
            ui.AddScreen(Chat);
            ChatLine += (name, text) => Chat.Add(name, text);
            // (what a villager, a trader, a voice behind a gate says to this player; nobody else gets it)
            Events.On(Events.Spoke, o => { if (o is Speech { ToYou: true } s) Chat.Add(s.Called ?? s.Name, s.Shown ?? s.Text, folk: true); });
        }

        public override void _ExitTree()
        {
            if (Instance == this) Instance = null;
            Shutdown(null);
        }

        // ---- hosting, joining, leaving

        /// <summary>This game hosts without playing (a headless --dedicated game, DedicatedFeature): its player is nobody
        /// the others see, it sends no state, and the living world does not count it as someone near.</summary>
        public bool Hidden { get; private set; }

        /// <summary>Opens this game to the network: starts the server with this world and joins it. Null, or why not.
        /// name: what the network's games list shows; hidden: a dedicated host (no player of its own); guests: where the
        /// server remembers its guests. open: false hosts it for the AI players alone (Agents/CrewFeature.cs: their games are on
        /// this computer, GameServer.LocalPort): nobody else can come in, till it is opened. owner: whose world it is, where they come in as a guest.</summary>
        public string Host(int port = NetInfo.DefaultPort, string name = null, bool hidden = false, string guests = null, string bind = null, bool open = true, (string, JsonObject)? owner = null)
        {
            if (Role == NetRole.Host && open && !OpenToOthers)
            {
                if (server.OpenPort(port, bind) is string no) { GD.PrintErr($"[net] could not open: {no}"); return $"Could not open the game: {no}"; }
                JoinAddress = $"{(string.IsNullOrEmpty(bind) ? LanAddress() : bind)}:{server.Port}";
                GD.Print($"[net] hosting on UDP {server.Port}: others join at {JoinAddress}");
                ChatLine?.Invoke(null, $"Others can join at {JoinAddress}");
                return null;
            }
            if (link != null) return Loc.N("Already in a multiplayer game");
            var doc = WorldDoc.ForServer(world.SaveState());
            try
            {
                server = new GameServer(new ServerOptions
                {
                    Port = port, Bind = bind, Listen = open,
                    Name = name ?? $"{world.Player.Appearance.Name}'s Hearthwick",
                    Dedicated = hidden, Owner = owner,
                    GuestsPath = guests ?? ProjectSettings.GlobalizePath("user://net_guests.json"),
                    Log = s => GD.Print(s),
                }, doc);
                server.Start();
            }
            catch (Exception e)
            {
                server = null;
                GD.PrintErr($"[net] could not host: {e.Message}");
                return $"Could not open the game: {e.Message}";
            }
            Role = NetRole.Host;
            Hidden = hidden;
            SharedWorld.LocalAbsent = hidden;
            JoinAddress = open ? $"{(string.IsNullOrEmpty(bind) ? LanAddress() : bind)}:{server.Port}" : null;
            link = new LoopbackLink(server, admin: true, hidden: hidden);
            joinLook = world.Player.Appearance;
            SendHello();
            GD.Print(open ? $"[net] hosting on UDP {server.Port}: others join at {JoinAddress}" : "[net] hosting for this computer's AI players alone");
            return null;
        }

        /// <summary>Who builds on this lot now (their net id), or null.</summary>
        public int? BuilderOf(string lot) => locks.TryGetValue(lot, out int id) ? id : null;

        /// <summary>Others can join this game (hosting for the AI players alone does not let anybody in).</summary>
        public bool OpenToOthers => JoinAddress != null;

        /// <summary>Closes the game to the network: the guests go. keep: AI players are in it and stay, so it goes on hosting for them.</summary>
        public void CloseToOthers(bool keep)
        {
            if (Role != NetRole.Host || !OpenToOthers) return;
            if (!keep) { Leave(); return; }
            server.ClosePort("The host closed the game");
            JoinAddress = null;
            world.Toast(Loc.T("Your game is closed to the network again"));
        }

        /// <summary>Joins someone's game at "address[:port]" (the result comes later: Status, then the world).</summary>
        /// <param name="arrive">Where one comes into the world ({ position, facing }); null: where one left it, or the plaza.</param>
        public void Join(string address, Appearance look, JsonObject arrive = null)
        {
            if (link != null) Shutdown(null);
            joinAt = arrive?["position"] is JsonArray { Count: 3 } ? arrive : null;
            var (host, port) = ParseAddress(address);
            if (string.IsNullOrEmpty(host)) { Status = Loc.N("Type the host's address, like 192.168.1.20"); return; }
            Role = NetRole.Guest;
            joinLook = look;
            Status = $"Connecting to {host}:{port}...";
            GD.Print($"[net] joining {host}:{port}");
            link = new LiteNetClientLink(host, port);
            helloSent = false;
        }

        /// <summary>Leaves the multiplayer game (a host closes it for everyone). A guest goes back to the title.</summary>
        public void Leave(string why = null)
        {
            var role = Role;
            bool was = joined, toOthers = OpenToOthers;
            if (role == NetRole.Guest && was)
            {
                // (out of build or plot mode first: the world is about to go)
                if (world.Mode == GameMode.Build) Lots?.Build.Exit(save: false);
                if (world.Mode == GameMode.Plot) { Plots?.Mode.Exit(); world.Feature<Projects.ProjectsFeature>()?.Sites.Exit(); }
            }
            if (link != null && joined) link.Send(w.Begin(Msg.Bye).Bytes(), true);
            Shutdown(why);
            if (role == NetRole.Guest && was) Main.Instance.ShowTitle(leaveNet: false);
            if (why != null) world.Toast(NetText.Shown(why));
            else if (role == NetRole.Host && was && toOthers) world.Toast(Loc.T("Your game is closed to the network again"));
        }

        void Shutdown(string why)
        {
            link?.Close();
            link = null;
            server?.Stop("The host closed the game");
            server = null;
            foreach (var r in remotes.Values) { r.ReleaseHorse(); r.QueueFree(); }
            remotes.Clear();
            locks.Clear();
            if (Role == NetRole.Guest) SaveSystem.Suspended = false;
            if (Plots != null) Plots.NewId = null;
            joined = admin = false;
            Role = NetRole.None;
            Hidden = false;
            SharedWorld.LocalAbsent = false;
            Chat?.Clear();
            SharedWorld.Reset();
            authorityId = 0;
            sync?.Reset();
            waiting.Clear();
            heldLot = null;
            sentAny = false;
            clockSeen = false;
            JoinAddress = null;
            if (why != null) Status = why;
        }

        internal static (string host, int port) ParseAddress(string a)
        {
            a = (a ?? "").Trim();
            int port = NetInfo.DefaultPort;
            int colon = a.LastIndexOf(':');
            if (colon > 0 && a.IndexOf(':') == colon && int.TryParse(a[(colon + 1)..], out int p)) { port = p; a = a[..colon]; }
            return (a, port);
        }

        /// <summary>This machine's address on the local network (what others type to join).</summary>
        public static string LanAddress()
        {
            try
            {
                var best = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up
                                && n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback)
                    .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                    .Select(u => u.Address)
                    .Where(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                    .Select(ip => ip.ToString())
                    .OrderBy(s => s.StartsWith("192.168.") ? 0 : s.StartsWith("10.") ? 1 : s.StartsWith("172.") ? 3 : 2)
                    .FirstOrDefault();
                return best ?? "127.0.0.1";
            }
            catch (Exception) { return "127.0.0.1"; }
        }

        void SendHello()
        {
            helloSent = true;
            MyName = joinLook.Name;
            link.Send(w.Begin(Msg.Hello).Int(NetInfo.ProtocolVersion).Str(joinLook.Name).Str(LookText(joinLook)).Int(WorldLayout.Seed).Bytes(), true);
        }

        static string LookText(Appearance a) => NetJson.Text(a.ToJson());

        void Send(NetWriter m, bool reliable)
        {
            if (link != null && joined) link.Send(m.Bytes(), reliable);
        }

        // ---- every frame

        public override void _Process(double delta)
        {
            if (Chat != null)
            {
                Chat.Visible = world.Mode is not (GameMode.Title or GameMode.Creator);
                if (Online && world.Mode == GameMode.Play && !GameInput.Typing && !GetTree().Paused && GameInput.JustPressed(GameInput.Accept)) Chat.Open();
                if (Chat.IsOpen && (!Online || world.Mode != GameMode.Play)) Chat.Close();
            }
            if (link == null || entering) return;
            inbox.Clear();
            link.Poll(inbox);
            foreach (var m in inbox) waiting.Enqueue(m);
            while (link != null && !entering && waiting.TryDequeue(out var m))
            {
                try { Handle(new NetReader(m)); }
                catch (Exception e) { GD.PrintErr($"[net] {(m.Length > 0 ? ((Msg)m[0]).ToString() : "?")}: {e}"); }
            }
            if (link == null || entering) return;
            if (!helloSent && link.State == LinkState.Connected) SendHello();
            if (link.State == LinkState.Closed)
            {
                string why = link.Error ?? Loc.N("The connection closed");
                GD.Print($"[net] closed: {why}");
                if (joined) Leave(why);
                else Shutdown(why);
                return;
            }
            if (!joined) return;
            SharedWorld.Others.Clear();
            foreach (var rp in remotes.Values) if (rp.HasState) SharedWorld.Others.Add(rp);
            if (!Hidden) SendState(delta);
            TrackBuildLot();
            TrackClock(delta);
            SendEntities(delta);
            if (IsAuthority && (Role == NetRole.Guest || remotes.Count > 0))
            {
                // later joiners (and a dedicated server's save) get the creatures and the train as they are now
                baseAcc += delta;
                if (baseAcc > 60) { baseAcc = 0; Send(w.Begin(Msg.WorldBase).Blob(NetJson.Pack(WorldDoc.ForServer(world.SaveState()))), true); }
            }
        }

        /// <summary>The game that simulates the living world sends it, ten times a second, what is near the others.</summary>
        void SendEntities(double delta)
        {
            if (!IsAuthority || SharedWorld.Others.Count == 0) return;
            entityAcc += delta; entityAllAcc += delta;
            if (entityAcc < 1.0 / NetInfo.EntityRate) return;
            entityAcc = 0;
            bool all = entityAllAcc >= 1.0;
            if (all) entityAllAcc = 0;
            // (near their bodies, and the animals they are in: Hopping/)
            var recs = sync.Collect(SharedWorld.Others.SelectMany(o => o is RemotePlayer r ? r.Places : new[] { o.Ground }), all);
            foreach (var m in EntitySync.Pack(w, recs)) link.Send(m, false);
        }

        void SendState(double delta)
        {
            sendAcc += delta; sinceSent += delta;
            if (sendAcc < 1.0 / NetInfo.StateRate) return;
            sendAcc = 0;
            var p = world.Player;
            var pos = p.GlobalPosition;
            var s = new PlayerState
            {
                X = pos.X, Y = pos.Y, Z = pos.Z, Facing = p.Facing,
                Speed = p.Rig.Speed, VerticalSpeed = p.Velocity.Y, WaterLine = p.Rig.WaterLine, RideBounce = p.Rig.RideBounce, Climb = p.Rig.Climb,
                Pose = (byte)p.Rig.Pose, Horse = "", Hop = "",
            };
            if (p.Rig.Grounded) s.Flags |= StateFlags.Grounded;
            if (p.Rig.Swimming) s.Flags |= StateFlags.Swimming;
            if (p.Rig.Flip > 0f) s.Flags |= StateFlags.Flipping;
            if (p.Mermaid) s.Flags |= StateFlags.Mermaid;
            if (p.CliffLean > 0.01f) { s.Flags |= StateFlags.Leaning; s.Lean = p.CliffLean; }
            // (thrown down by the storm: how far down they are goes the same way, with the lying pose)
            else if (p.Down > 0.01f) { s.Flags |= StateFlags.Leaning; s.Lean = Player.PlayerCharacter.Lying(p.Down, 1f).Tilt; }
            // (lying in a bed: the same, Player/PlayerCharacter.Sit.cs)
            else if (p.Lie > 0.01f) { s.Flags |= StateFlags.Leaning; s.Lean = Player.PlayerCharacter.Lying(p.Lie, 1f).Tilt; }
            if (p.Riding is Horse h) { s.Flags |= StateFlags.OnHorse; s.Horse = h.Id; s.HorseSpeed = h.Speed; }
            // (a rowboat goes as a horse does: its id, "boatN", its speed, the stroke's effort as the ride's bounce)
            if (p.Riding is Boats.Boat boat) { s.Flags |= StateFlags.OnHorse; s.Horse = boat.Id; s.HorseSpeed = boat.Speed; }
            if (p.Riding is Trains.TrainCar car && world.Feature<Trains.RailwayFeature>() is Trains.RailwayFeature rail)
            {
                s.Flags |= StateFlags.OnTrain;
                s.TrainCar = (byte)car.Index;
                s.TrainSeat = (byte)rail.SeatIndex;
            }
            // (in the cable car: as on the train, the car being CableCarFeature.NetCar + the cabin, the seat the bench place)
            if (p.Riding is CableCar.CableCabin cab && world.Feature<CableCar.CableCarFeature>() is CableCar.CableCarFeature cable)
            {
                s.Flags |= StateFlags.OnTrain;
                s.TrainCar = (byte)(CableCar.CableCarFeature.NetCar + cab.Index);
                s.TrainSeat = (byte)cable.Place;
            }
            // (in a carriage: the same, the car being CarriagesFeature.NetCar + its number; on its box they go as the horse's rider, and
            // from there every game puts them on its own copy of it: Carriages/CarriagesFeature.cs)
            if (p.Riding is Carriages.Carriage coach && world.Feature<Carriages.CarriagesFeature>() is { } coaches)
            {
                s.Flags |= StateFlags.OnTrain;
                s.TrainCar = (byte)(Carriages.CarriagesFeature.NetCar + coach.Entry.Number);
                s.TrainSeat = (byte)coaches.Seat;
            }
            if (p.Riding is Horses.Horse { Harness: not null } before)
            {
                var saddle = before.GlobalPosition + Vector3.Up * (Horses.Horse.SeatHeight - p.Rig.SeatHeight) + new Vector3(-Mathf.Sin(before.Yaw), 0, -Mathf.Cos(before.Yaw)) * 0.08f;
                (s.X, s.Y, s.Z, s.Facing) = (saddle.X, saddle.Y, saddle.Z, before.Yaw);
            }
            if (world.Mode is GameMode.Build or GameMode.Plot) s.Flags |= StateFlags.Building;
            // a line out: the float, the phase and the fish, so the others see the rod, the float and the catch
            if (Fishing.FishingFeature.Current?.NetState is { Phase: not Fishing.FishPhase.None } line)
            {
                s.Flags |= StateFlags.Fishing;
                s.FloatX = line.FloatX; s.FloatZ = line.FloatZ; s.FishPhase = (byte)line.Phase; s.FishCode = line.FishCode;
                s.FishKind = (byte)Math.Max(0, Fishing.FishKinds.IndexOf(line.Species)); s.FishCm = (byte)Math.Clamp((int)line.Cm, 0, 255);
            }
            // in an animal: the animal goes with it (Hopping/HopFeature.cs)
            world.Feature<Hopping.HopFeature>()?.Write(ref s);
            bool changed = !sentAny || s.Pose != lastSent.Pose || s.Flags != lastSent.Flags || s.Horse != lastSent.Horse
                || s.Hop != lastSent.Hop || s.HopAct != lastSent.HopAct || s.HopBits != lastSent.HopBits || s.HopCalls != lastSent.HopCalls
                || new Vector3(s.HopX - lastSent.HopX, s.HopY - lastSent.HopY, s.HopZ - lastSent.HopZ).LengthSquared() > 1e-4f
                || Mathf.Abs(Mathf.AngleDifference(s.HopYaw, lastSent.HopYaw)) > 0.01f || Mathf.Abs(s.HopSpeed - lastSent.HopSpeed) > 0.05f
                || s.FishPhase != lastSent.FishPhase || s.FishCode != lastSent.FishCode
                || s.TrainCar != lastSent.TrainCar || s.TrainSeat != lastSent.TrainSeat
                || new Vector3(s.X - lastSent.X, s.Y - lastSent.Y, s.Z - lastSent.Z).LengthSquared() > 1e-4f
                || Mathf.Abs(Mathf.AngleDifference(s.Facing, lastSent.Facing)) > 0.01f || Mathf.Abs(s.Speed - lastSent.Speed) > 0.05f
                || Mathf.Abs(s.Climb - lastSent.Climb) > 0.01f || Mathf.Abs(s.Lean - lastSent.Lean) > 0.01f;
            // standing still: twice a second is enough
            if (!changed && sinceSent < 0.5) return;
            w.Begin(Msg.State); s.Write(w);
            link.Send(w.Bytes(), false);
            lastSent = s; sentAny = true; sinceSent = 0;
        }

        /// <summary>Tells the server which lot we build on (one builder per lot).</summary>
        void TrackBuildLot()
        {
            var lots = Lots;
            string cur = world.Mode == GameMode.Build ? lots?.Build.Lot?.Site.Id : null;
            if (cur == heldLot) return;
            heldLot = cur;
            Send(w.Begin(Msg.LotLock).Str(cur ?? ""), true);
        }

        /// <summary>The clock jumps of the game that simulates the world (a train skip, the MCP clock) go to everyone; the
        /// others' are put back by the next clock from the server.</summary>
        void TrackClock(double delta)
        {
            var t = world.Time;
            double now = t.Day * 24.0 + t.Hour;
            if (!clockSeen) { clockSeen = true; clockLast = now; clockRateSeen = t.MinutesPerHour; frozenSeen = t.Frozen; return; }
            double expected = clockLast + (t.Frozen || GetTree().Paused ? 0 : delta / (60.0 * Math.Max(0.01f, t.MinutesPerHour)));
            bool jumped = Math.Abs(now - expected) > 0.02 || t.Frozen != frozenSeen || Math.Abs(t.MinutesPerHour - clockRateSeen) > 1e-4f;
            clockLast = now; frozenSeen = t.Frozen; clockRateSeen = t.MinutesPerHour;
            if (jumped && (admin || IsAuthority)) SendClock();
        }

        void SendClock()
        {
            var t = world.Time;
            Send(w.Begin(Msg.ClockSet).Int(t.Day).Float(t.Hour).Float(t.MinutesPerHour).Bool(t.Frozen), true);
        }

        void ApplyClock(int day, float hour, float mph, bool frozen)
        {
            var t = world.Time;
            double mine = t.Day * 24.0 + t.Hour, theirs = day * 24.0 + hour;
            t.MinutesPerHour = mph;
            t.Frozen = frozen;
            if (Math.Abs(mine - theirs) > 0.02) { t.Day = day; t.SetHour(hour); }
            else t.Hour = (float)(t.Hour + (theirs - mine) * 0.2);
            clockLast = t.Day * 24.0 + t.Hour; frozenSeen = frozen; clockRateSeen = mph;
        }

        // ---- messages from the server

        void Handle(NetReader r)
        {
            switch (r.Type)
            {
                case Msg.Welcome: Welcome(r); break;
                case Msg.Reject:
                {
                    string why = r.Str();
                    GD.Print($"[net] refused: {why}");
                    Shutdown(why);
                    break;
                }
                case Msg.Joined:
                {
                    int id = r.Int(); string name = r.Str(), look = r.Str();
                    AddRemote(id, name, look);
                    break;
                }
                case Msg.Left:
                {
                    int id = r.Int();
                    if (remotes.Remove(id, out var rp)) { rp.ReleaseHorse(); rp.QueueFree(); }
                    break;
                }
                case Msg.PeerLook:
                {
                    int id = r.Int(); string look = r.Str();
                    if (remotes.TryGetValue(id, out var rp)) rp.SetLook(Appearance.FromJson(NetJson.Obj(look)));
                    break;
                }
                case Msg.States:
                {
                    int n = r.Int();
                    for (int i = 0; i < n; i++)
                    {
                        int id = r.Int();
                        var s = PlayerState.Read(r);
                        if (remotes.TryGetValue(id, out var rp)) rp.Push(s);
                    }
                    break;
                }
                case Msg.PeerLotSet:
                {
                    int from = r.Int(); string id = r.Str(), json = r.Str();
                    ApplyLot(id, json, from);
                    break;
                }
                case Msg.Locks:
                {
                    locks.Clear();
                    int n = r.Int();
                    for (int i = 0; i < n; i++) { string id = r.Str(); locks[id] = r.Int(); }
                    break;
                }
                case Msg.LockDenied:
                {
                    string id = r.Str(), who = r.Str();
                    var lots = Lots;
                    if (lots?.Build.Lot?.Site.Id == id)
                    {
                        lots.Build.Exit(save: false);
                        world.Toast(Loc.F("{0} is building on {1} right now", who == "Someone" ? Loc.T("Someone") : who, lots.Find(id)?.Site.Name ?? id));
                    }
                    heldLot = null;
                    break;
                }
                case Msg.PeerGateSet:
                {
                    int from = r.Int(); string id = r.Str(), edge = r.Str(); bool open = r.Bool();
                    var lot = Lots?.Find(id);
                    if (lot == null) break;
                    Vector3? at = remotes.TryGetValue(from, out var rp) ? rp.GlobalPosition : null;
                    applying = true;
                    try { lot.SetGate(Edge.Parse(edge), open, at); }
                    finally { applying = false; }
                    break;
                }
                case Msg.PeerPlotAdd:
                {
                    int from = r.Int();
                    var o = NetJson.Obj(r.Str());
                    if (o == null || Plots == null) break;
                    applying = true;
                    try { Plots.Place(o); }
                    finally { applying = false; }
                    if (remotes.TryGetValue(from, out var rp)) world.Toast(Loc.F("{0} marked out a plot: {1}", rp.PlayerName, (string)o["name"]));
                    break;
                }
                case Msg.PeerPlotRemove:
                {
                    r.Int(); string id = r.Str();
                    var s = Plots?.Sites.FirstOrDefault(x => x.Id == id);
                    if (s == null) break;
                    applying = true;
                    try { Plots.Remove(s); }
                    finally { applying = false; }
                    break;
                }
                case Msg.PeerChat:
                {
                    int from = r.Int(); string text = r.Str();
                    if (from == 0) { ChatLine?.Invoke(null, text); break; }
                    if (remotes.TryGetValue(from, out var rp)) { rp.Say(text); ChatLine?.Invoke(rp.PlayerName, text); }
                    break;
                }
                case Msg.Clock:
                {
                    int day = r.Int(); float hour = r.Float(), mph = r.Float(); bool frozen = r.Bool();
                    ApplyClock(day, hour, mph, frozen);
                    break;
                }
                case Msg.Authority:
                {
                    int id = r.Int();
                    bool was = IsAuthority;
                    authorityId = id;
                    SharedWorld.Follower = !IsAuthority;
                    sync.Reset();
                    if (IsAuthority && !was && Role == NetRole.Guest)
                    {
                        GD.Print("[net] this game simulates the world now");
                        ChatLine?.Invoke(null, Loc.N("Your game runs the village now (the train, the animals, the villagers)"));
                    }
                    break;
                }
                case Msg.PeerEntities:
                {
                    int n = r.Int();
                    for (int i = 0; i < n; i++)
                    {
                        var e = EntityRecord.Read(r);
                        if (SharedWorld.Follower) sync.Apply(e);
                    }
                    break;
                }
                case Msg.PeerRequest:
                {
                    int from = r.Int(); string verb = r.Str(), arg = r.Str();
                    if (IsAuthority && remotes.TryGetValue(from, out var rp)) SharedWorld.Handle(rp, verb, arg);
                    break;
                }
                case Msg.PeerEvent:
                {
                    string verb = r.Str(), data = r.Str();
                    SharedWorld.HandleEvent(verb, data);
                    break;
                }
                // a trade with another player (PlayerTrade/): the server keeps it
                case Msg.TradeState:
                {
                    int trade = r.Int(), with = r.Int(), version = r.Int(); string ours = r.Str(), theirs = r.Str(); bool we = r.Bool(), they = r.Bool();
                    world.Feature<PlayerTrade.PlayerTradeFeature>()?.Heard(trade, with, version, ours, theirs, we, they);
                    break;
                }
                case Msg.TradeDone:
                {
                    int trade = r.Int(), with = r.Int(); string ours = r.Str(), theirs = r.Str();
                    world.Feature<PlayerTrade.PlayerTradeFeature>()?.Done(trade, with, ours, theirs);
                    break;
                }
                case Msg.TradeClosed:
                {
                    int trade = r.Int(), with = r.Int(); string why = r.Str();
                    world.Feature<PlayerTrade.PlayerTradeFeature>()?.Ended(trade, with, why);
                    break;
                }
            }
        }

        void Welcome(NetReader r)
        {
            myId = r.Int(); admin = r.Bool();
            bool hasWorld = r.Bool();
            ServerName = r.Str();
            MyName = r.Str();
            var blob = r.Blob();
            int n = r.Int();
            var others = new List<(int, string, string)>();
            for (int i = 0; i < n; i++) others.Add((r.Int(), r.Str(), r.Str()));
            joined = true;
            Status = null;
            // (until the server says who simulates the living world: the host's game does, a guest's follows)
            SharedWorld.MyId = myId;
            SharedWorld.Follower = !admin;
            SharedWorld.SendRequest = (verb, arg) => Send(w.Begin(Msg.Request).Str(verb).Str(arg), true);
            SharedWorld.SendEvent = (to, verb, data) => Send(w.Begin(Msg.Event).Int(to).Str(verb).Str(data), true);
            if (Plots != null) Plots.NewId = () => $"plot_{rnd.Next(0x100000, 0xffffff):x6}";
            if (hasWorld) _ = Enter(NetJson.Unpack(blob), others); else Entered(others);
        }

        /// <summary>A guest: this game becomes the host's world (never saved over our own save), behind the loading screen.</summary>
        async Task Enter(JsonObject doc, List<(int, string, string)> others)
        {
            SaveSystem.Suspended = true;
            if (joinAt != null && doc != null)
            {
                if (doc["player"] is not JsonObject me) doc["player"] = me = new JsonObject { ["appearance"] = joinLook.ToJson() };
                me["position"] = joinAt["position"].DeepClone();
                me["facing"] = (float?)joinAt["facing"] ?? 0f;
            }
            bool placed = doc?["player"]?["position"] is JsonArray;
            applying = entering = true;
            try
            {
                await Main.Instance.EnterJoinedGame(doc, ServerName, () =>
                {
                    applying = entering = false;
                    if (!placed)
                    {
                        float a = (float)(rnd.NextDouble() * Math.Tau);
                        var sp = WorldLayout.Spawn;
                        world.Player.Teleport(world.Terrain.OnGround(sp.X + Mathf.Cos(a) * 2.5f, sp.Z + Mathf.Sin(a) * 2.5f) + Vector3.Up * 0.1f, 0f);
                    }
                    Entered(others);
                });
            }
            catch (Exception e) { GD.PrintErr($"[net] entering {ServerName}: {e}"); }
            finally { applying = entering = false; }
        }

        void Entered(List<(int, string, string)> others)
        {
            foreach (var (id, name, look) in others) AddRemote(id, name, look);
            clockSeen = false;
            if (admin) SendClock();
            GD.Print($"[net] joined {ServerName} as {MyName} (id {myId}{(admin ? ", host" : "")}), {others.Count} others");
            if (Role != NetRole.Host || OpenToOthers) ChatLine?.Invoke(null, Role == NetRole.Host ? $"Others can join at {JoinAddress}" : $"Joined {ServerName}");
        }

        void AddRemote(int id, string name, string look)
        {
            if (remotes.ContainsKey(id) || id == myId) return;
            var rp = new RemotePlayer();
            AddChild(rp);
            rp.Setup(id, name, Appearance.FromJson(NetJson.Obj(look)));
            remotes[id] = rp;
        }

        /// <summary>A lot as text, without who lives there.</summary>
        static string House(LotModel m)
        {
            var o = m.ToJson();
            o.Remove("residents");
            o.Remove("next_resident");
            return o.ToJsonString();
        }

        void ApplyLot(string id, string json, int from)
        {
            var lots = Lots;
            var lot = lots?.Find(id);
            var o = NetJson.Obj(json);
            if (lot == null || o == null) return;
            applying = true;
            try
            {
                // (somebody moved in, was dressed or renamed: the house is what it was)
                string was = House(lot.Model);
                lot.Model = LotModel.FromJson(o);
                if (House(lot.Model) != was) lot.RebuildSoon();
                // our undo steps no longer fit what is there
                if (lots.Build.Lot != lot) lots.Build.Forget(id);
                Events.Emit(Events.LotChanged, lot);
            }
            catch (Exception e) { GD.PrintErr($"[net] lot {id}: {e.Message}"); }
            finally { applying = false; }
        }

        // ---- the world's events, out

        void OnLotChanged(LotNode lot)
        {
            if (applying || !Online) return;
            Send(w.Begin(Msg.LotSet).Str(lot.Site.Id).Str(NetJson.Text(lot.Model.ToJson())), true);
        }

        void OnGate(GateChange g)
        {
            if (applying || !Online) return;
            Send(w.Begin(Msg.GateSet).Str(g.Lot.Site.Id).Str(g.Edge.ToString()).Bool(g.Open), true);
        }

        void OnPlotAdded(LotSite s)
        {
            if (applying || !Online || Plots == null) return;
            Send(w.Begin(Msg.PlotAdd).Str(NetJson.Text(Plots.Describe(s))), true);
        }

        void OnPlotRemoved(LotSite s)
        {
            if (applying || !Online) return;
            Send(w.Begin(Msg.PlotRemove).Str(s.Id), true);
        }

        string BusyWith(LotNode lot)
        {
            if (!Online || !locks.TryGetValue(lot.Site.Id, out int holder) || holder == myId) return null;
            return remotes.TryGetValue(holder, out var rp) ? rp.PlayerName : "Someone";
        }

        // ---- trades with another player (PlayerTrade/PlayerTradeFeature.cs; the server keeps them: GameServer.Trades.cs)

        /// <summary>Opens a trade window with another player (the server answers with the trade, or why not).</summary>
        public void TradeOpen(int with) => Send(w.Begin(Msg.TradeOpen).Int(with), true);
        /// <summary>All we put in that trade now.</summary>
        public void TradeOffer(int trade, string offer) => Send(w.Begin(Msg.TradeOffer).Int(trade).Str(offer ?? ""), true);
        /// <summary>We agree (or no longer) to that trade as it stood at that version.</summary>
        public void TradeAgree(int trade, int version, bool yes) => Send(w.Begin(Msg.TradeAgree).Int(trade).Int(version).Bool(yes), true);
        /// <summary>We close that trade's window without a trade (why: closed, busy).</summary>
        public void TradeClose(int trade, string why) => Send(w.Begin(Msg.TradeClose).Int(trade).Str(why ?? "closed"), true);
        /// <summary>Another player by their id (null: not in the game).</summary>
        public RemotePlayer Remote(int id) => remotes.TryGetValue(id, out var rp) && rp.Present ? rp : null;

        /// <summary>Says something to everyone (more than a line holds: in several).</summary>
        public void Say(string text)
        {
            if (!Online) return;
            foreach (var line in ChatText.Lines(text))
            {
                Send(w.Begin(Msg.Chat).Str(line), true);
                ChatLine?.Invoke(MyName, line);
            }
        }

        /// <summary>Say for the MCP: what is too long to say at once is refused, not cut.</summary>
        internal void SayTool(string text)
        {
            text = text.Trim();
            if (text.Length > ChatText.MaxSaid) throw new McpToolException($"that is {text.Length} characters: say at most {ChatText.MaxSaid} at once (nothing was said)");
            Say(text);
        }

        // ---- MCP

        public string StateKey => "net";

        public JsonNode McpState() => new JsonObject
        {
            ["role"] = Role.ToString(),
            ["open_to_others"] = OpenToOthers,
            ["online"] = Online,
            ["simulates_world"] = Online ? IsAuthority : null,
            ["status"] = Status,
            ["name"] = MyName,
            ["join_address"] = JoinAddress,
            ["players"] = new JsonArray(remotes.Values.Select(r => (JsonNode)new JsonObject
            {
                ["id"] = r.Id, ["name"] = r.PlayerName, ["position"] = r.HasState ? McpCtx.V3(r.GlobalPosition) : null, ["on_train"] = r.OnTrain, ["in_carriage"] = r.InCarriage ? r.Latest.TrainCar - Carriages.CarriagesFeature.NetCar : null,
                ["pose"] = r.Rig.Pose.ToString(), ["horse"] = string.IsNullOrEmpty(r.Latest.Horse) ? null : r.Latest.Horse, ["building"] = r.Building,
            }).ToArray()),
            ["locks"] = new JsonObject(locks.Select(kv => KeyValuePair.Create(kv.Key, (JsonNode)(kv.Value == myId ? "me" : remotes.TryGetValue(kv.Value, out var rp) ? rp.PlayerName : kv.Value.ToString())))),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("net_host", "Opens this game to the network (as the pause menu's 'Open to network'): starts the multiplayer server " +
                "with this world on a UDP port; others join with net_join at the address it returns.",
                S.Object(("port", S.Int("UDP port (default 7777; 0 picks a free one)."))), (c, a) =>
                {
                    if (world.Mode == GameMode.Title || world.Mode == GameMode.Creator) throw new McpToolException("start or load a game first");
                    var err = Host(a.OptInt("port") ?? NetInfo.DefaultPort);
                    if (err != null) throw new McpToolException(err);
                    return McpToolResult.Json(new JsonObject { ["join_address"] = JoinAddress, ["port"] = server.Port });
                }, mutates: true);

            r.Add("net_join", "Joins someone's multiplayer game (as the title screen's 'Join a game'); waits until the world has arrived.",
                S.Object(("address", S.Str("host[:port], e.g. 127.0.0.1:7777."))), async (c, a) =>
                {
                    var look = world.Player.Appearance;
                    Join(a.ReqStr("address"), look);
                    await c.WaitUntil(() => Online && !Main.Instance.Busy || link == null, 60, "the host's world");
                    if (!Online) throw new McpToolException(Status ?? "could not join");
                    await c.Frames(5);
                    return McpToolResult.Json(McpState() as JsonObject);
                }, mutates: true, timeout: 90);

            r.AddSync("net_leave", "Leaves the multiplayer game (a host closes it for everyone; a guest goes back to the title screen).",
                S.Object(), (c, a) =>
                {
                    Leave();
                    return McpToolResult.Json(new JsonObject { ["role"] = Role.ToString() });
                }, mutates: true);

            r.AddSync("net_state", "The multiplayer game: role (None, Host, Guest), the other players (where they are, their pose, the horse " +
                "they ride, whether they build), who builds on which lot, and on the host the server's roster.",
                S.Object(), (c, a) =>
                {
                    var o = McpState() as JsonObject;
                    if (server != null)
                        o["roster"] = new JsonArray(server.Roster.Select(p => (JsonNode)new JsonObject { ["id"] = p.Id, ["name"] = p.Name, ["host"] = p.Admin, ["simulates"] = p.Authority, ["address"] = p.Address, ["ping"] = p.Ping }).ToArray());
                    o["ping"] = Ping;
                    return McpToolResult.Json(o);
                });

            r.AddSync("net_chat", "Says something to everyone in the multiplayer game.", S.Object(("text", S.Str("What to say."))), (c, a) =>
            {
                if (!Online) throw new McpToolException("not in a multiplayer game");
                SayTool(a.ReqStr("text"));
                return McpToolResult.Json(new JsonObject { ["said"] = a.ReqStr("text") });
            }, mutates: true);
        }
    }
}
