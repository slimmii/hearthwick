// The multiplayer server. It owns the shared world: who is playing, the lots (what is built on them, and who is building
// where), the plots, the gates and the clock. Players move themselves and tell the server where they are; the server
// passes that on. The living world (the train, the horses, the farm animals, the villagers) is simulated by one of the
// games, the authority: the host's, or on a dedicated server the player who has been here longest. It sends their states
// (Msg.Entities); the server keeps the latest of each and passes them on to the players near them. What the others do
// to them (skip the train, put a rope on a sheep) goes to the authority as a request. It also keeps the trades between
// two players (GameServer.Trades.cs). Engine-free: it runs inside the host's game (on its own thread, the host connected through a
// LoopbackLink) and, unchanged, as the dedicated server (Server/), and in the tests (Tests/NetTest, Pump by hand).
//
// Everything below runs on the server's thread: messages from UDP peers arrive in Poll, the host's through the work queue.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using Hearthwick.Building.Model;

namespace Hearthwick.Net
{
    public sealed class ServerOptions
    {
        public int Port = NetInfo.DefaultPort;
        /// <summary>The address to listen on (null: every address of this machine).</summary>
        public string Bind;
        /// <summary>False: no UDP socket, only loopback links (tests).</summary>
        public bool Listen = true;
        public string Name = "Hearthwick";
        /// <summary>Where the server remembers its guests (their look, where they left), or null.</summary>
        public string GuestsPath;
        /// <summary>Nobody hosts it as a player (the console server, a headless game with --dedicated): what the network's
        /// games list says (LanDiscovery).</summary>
        public bool Dedicated;
        /// <summary>Whose world it is, where they come in as a guest (Stream/OwnWorld.cs): their name, and where they left it ({ position, facing }).</summary>
        public (string Name, JsonObject Place)? Owner;
        public Action<string> Log = Console.WriteLine;
    }

    public readonly record struct PeerInfo(int Id, string Name, bool Admin, string Address, int Ping, float X, float Z, bool Authority);

    public sealed partial class GameServer
    {
        readonly ServerOptions opt;
        readonly ConcurrentQueue<Action> work = new();
        /// <summary>The port others join at (none: nobody from outside comes in), and one of its own on this computer alone for the
        /// games of the AI players (Agents/Crew), which so need no open door.</summary>
        LiteNetListener udp, local;
        Thread thread;
        volatile bool running;

        sealed class Player
        {
            public ServerConn Conn;
            public bool Admin, Joined;
            /// <summary>The dedicated host's own game: it plays no player (nobody hears of it, it is on no roster) but
            /// gets everything, simulates the living world and may set the clock.</summary>
            public bool Hidden;
            public string Name = "?", Look = "";
            public PlayerState State;
            public bool HasState, Dirty;
            /// <summary>Which version (Entity.Stamp) of each shared thing this player has been sent.</summary>
            public readonly Dictionary<long, int> Seen = new();
        }

        sealed class Entity
        {
            public EntityRecord R;
            public int Stamp;
        }

        readonly Dictionary<int, Player> players = new();
        int nextId = 1;

        // the shared world
        JsonObject world;
        readonly Dictionary<string, LotModel> lots = new();
        readonly Dictionary<string, string> lotJson = new();
        readonly List<JsonObject> plots = new();
        int plotNext = 1;
        readonly Dictionary<string, int> locks = new();
        int day = 1;
        double hour = 9;
        float minutesPerHour = 1f;
        bool frozen;
        readonly Dictionary<string, JsonObject> guests = new(StringComparer.OrdinalIgnoreCase);
        // the living world, as the authority last sent it
        int authority;
        readonly Dictionary<long, Entity> entities = new();
        int stampNext;

        double stateAcc, clockAcc, refreshAcc, entityAcc, entityRefreshAcc;
        readonly NetWriter w = new();

        public int Seed { get; private set; }
        public int Port => (udp ?? opening)?.Port ?? 0;
        public bool Full => players.Values.Count(p => !p.Hidden) >= NetInfo.MaxPlayers;
        public string Name => opt.Name;
        /// <summary>Who is playing (a copy, safe to read from any thread).</summary>
        public IReadOnlyList<PeerInfo> Roster { get; private set; } = Array.Empty<PeerInfo>();
        public double Hour => hour;
        public int Day => day;
        /// <summary>The player whose game simulates the living world (0: nobody).</summary>
        public int Authority => authority;
        public int EntityCount => entities.Count;

        /// <summary>A server for this world (a save document, WorldDoc.ForServer).</summary>
        public GameServer(ServerOptions o, JsonObject worldDoc)
        {
            opt = o;
            LoadWorld(worldDoc);
            LoadGuests();
            if (opt.Owner is { Place: { } place } own) guests[own.Name] = (JsonObject)place.DeepClone();
        }

        void Log(string s) => opt.Log?.Invoke("[server] " + s);

        // ---- starting and stopping

        /// <summary>Opens the UDP port and runs the server on its own thread.</summary>
        public void Start()
        {
            if (opt.Listen) udp = new LiteNetListener(this, opt.Port, opt.Bind);
            running = true;
            thread = new Thread(Run) { IsBackground = true, Name = "HearthwickServer" };
            thread.Start();
            Log($"{opt.Name}: world {Seed}, {lots.Count} lots, {plots.Count} plots" + (udp != null ? $", listening on UDP {udp.Port}" : ""));
        }

        /// <summary>Opens the game to others at this port and address (while it runs). Null, or why not.</summary>
        public string OpenPort(int port, string bind = null)
        {
            if (udp != null) return null;
            try
            {
                var l = new LiteNetListener(this, port, bind);
                work.Enqueue(() => { if (running) udp = l; else l.Stop(null); });
                opening = l;
                Log($"{opt.Name}: listening on UDP {l.Port}");
                return null;
            }
            catch (Exception e) { return e.Message; }
        }

        /// <summary>Shuts that port again: who came in by it has to go, the host and the AI players of this computer stay.</summary>
        public void ClosePort(string reason)
        {
            opening = null;
            work.Enqueue(() =>
            {
                var l = udp;
                udp = null;
                if (l == null) return;
                foreach (var c in l.Conns) Disconnected(c, reason);
                l.Stop(reason);
                SaveGuests();
                Log("closed to the network");
            });
        }

        LiteNetListener opening;

        /// <summary>The port the games on this computer join at (opened when first asked for), or 0.</summary>
        public int LocalPort()
        {
            if (local != null) return local.Port;
            try
            {
                var l = new LiteNetListener(this, 0, "127.0.0.1");
                local = l;
                return l.Port;
            }
            catch (Exception e) { Log($"no port for this computer's own games: {e.Message}"); return 0; }
        }

        /// <summary>Runs on the calling thread until stopped (the dedicated server).</summary>
        public void RunHere(CancellationToken stop)
        {
            if (opt.Listen) udp = new LiteNetListener(this, opt.Port, opt.Bind);
            running = true;
            Log($"{opt.Name}: world {Seed}, {lots.Count} lots, {plots.Count} plots" + (udp != null ? $", listening on UDP {udp.Port}" : ""));
            stop.Register(() => running = false);
            Run();
        }

        public void Stop(string reason = "The host closed the game")
        {
            running = false;
            if (thread != null && thread != Thread.CurrentThread) thread.Join(2000);
            thread = null;
            // (the guests still here come back where they are now, after a restart too)
            foreach (var p in players.Values.ToList()) Remember(p);
            foreach (var p in players.Values.ToList()) if (!p.Conn.Remote) p.Conn.Kick(reason);
            udp?.Stop(reason);
            local?.Stop(reason);
            udp = local = opening = null;
            SaveGuests();
            Log("stopped");
        }

        void Run()
        {
            var sw = Stopwatch.StartNew();
            double last = 0;
            while (running)
            {
                double now = sw.Elapsed.TotalSeconds;
                Pump(now - last);
                last = now;
                Thread.Sleep(4);
            }
        }

        /// <summary>One step: take in what arrived, move the clock on, send states and the clock. (Tests call this.)</summary>
        public void Pump(double dt)
        {
            try { udp?.Poll(); local?.Poll(); }
            catch (Exception e) { Log($"poll: {e.Message}"); }
            while (work.TryDequeue(out var a))
            {
                try { a(); }
                catch (Exception e) { Log($"error: {e}"); }
            }
            try { Step(dt); }
            catch (Exception e) { Log($"error: {e}"); }
            OnTick?.Invoke(dt);
        }

        void Step(double dt)
        {
            if (!frozen)
            {
                hour += dt / (60.0 * Math.Max(0.01f, minutesPerHour));
                while (hour >= 24) { hour -= 24; day++; }
            }
            stateAcc += dt; clockAcc += dt; refreshAcc += dt; entityAcc += dt; entityRefreshAcc += dt;
            if (stateAcc >= 1.0 / NetInfo.StateRate)
            {
                stateAcc = 0;
                bool all = refreshAcc >= 1.0;
                if (all) refreshAcc = 0;
                SendStates(all);
            }
            if (clockAcc >= 1.0) { clockAcc = 0; SendClock(reliable: false); }
            StepTrades(dt);
            if (entityAcc >= 1.0 / NetInfo.EntityRate)
            {
                entityAcc = 0;
                bool all = entityRefreshAcc >= 2.0;
                if (all) entityRefreshAcc = 0;
                SendEntities(all);
            }
        }

        /// <summary>Called on the server's thread after every step (the dedicated server saves from here).</summary>
        public Action<double> OnTick;

        // ---- connections (the LiteNetLib listener calls these on the server thread; loopback links through the queue)

        internal void ConnectLocal(ServerConn c, bool admin, bool hidden = false) => work.Enqueue(() => Connected(c, admin, hidden));
        internal void ReceiveLocal(ServerConn c, byte[] data) => work.Enqueue(() => Receive(c, data));
        internal void DisconnectLocal(ServerConn c) => work.Enqueue(() => Disconnected(c, "left"));

        internal void Connected(ServerConn c, bool admin, bool hidden = false)
        {
            c.Id = nextId++;
            players[c.Id] = new Player { Conn = c, Admin = admin, Hidden = hidden };
        }

        /// <summary>What a game looking for games on the network is told (LanDiscovery; on the server's thread).</summary>
        internal LanGame Advert() => new(null, Port, opt.Name, players.Values.Count(p => p.Joined && !p.Hidden), NetInfo.MaxPlayers, Seed,
            NetInfo.ProtocolVersion, opt.Dedicated || players.Values.Any(p => p.Hidden), PlayStreamed?.Invoke().Port ?? 0, PlayStreamed?.Invoke().Playing,
            PlayStreamed?.Invoke().Port ?? 0, NetInfo.ProtocolVersion);

        /// <summary>Where one plays streamed on this server, and who does now (null: one cannot); asked on the server's thread.</summary>
        public Func<(int Port, string Playing)> PlayStreamed;

        internal void Disconnected(ServerConn c, string why)
        {
            if (!players.Remove(c.Id, out var p)) return;
            if (!p.Joined) return;
            Log($"{p.Name} left ({why})");
            if (p.Hidden) { PickAuthority(); UpdateRoster(); return; }
            if (Remember(p)) SaveGuests();
            if (trades.TryGetValue(p.Conn.Id, out var trade)) EndTrade(trade, p, "left");
            bool lockChanged = ReleaseLocks(p.Conn.Id, keep: null);
            Broadcast(w.Begin(Msg.Left).Int(c.Id).Bytes(), true);
            Broadcast(w.Begin(Msg.PeerChat).Int(0).Str($"{p.Name} left").Bytes(), true);
            if (lockChanged) SendLocks();
            PickAuthority();
            UpdateRoster();
        }

        /// <summary>Remembers where a guest left and their look (they come back there). False: nothing to remember.</summary>
        bool Remember(Player p)
        {
            if (p.Admin || !p.Joined || !p.HasState) return false;
            guests[p.Name] = new JsonObject
            {
                ["appearance"] = NetJson.Obj(p.Look),
                ["position"] = new JsonArray(p.State.X, p.State.Y, p.State.Z),
                ["facing"] = p.State.Facing,
            };
            return true;
        }

        internal void Receive(ServerConn c, byte[] data)
        {
            if (!players.TryGetValue(c.Id, out var p) || data.Length == 0) return;
            NetReader r;
            try { r = new NetReader(data); }
            catch (Exception) { return; }
            if (!p.Joined && r.Type != Msg.Hello) return;
            try { Handle(p, r, data); }
            catch (Exception e) when (e is EndOfStreamException or InvalidDataException or FormatException) { Log($"bad {r.Type} from {p.Name}: {e.Message}"); }
        }

        // ---- messages

        void Handle(Player p, NetReader r, byte[] raw)
        {
            switch (r.Type)
            {
                case Msg.Hello: Hello(p, r); break;
                case Msg.State:
                    p.State = PlayerState.Read(r);
                    p.HasState = p.Dirty = true;
                    break;
                case Msg.LotSet:
                {
                    string id = r.Str(), json = r.Str();
                    if (locks.TryGetValue(id, out int holder) && holder != p.Conn.Id) { SendLot(p, id); break; }
                    var o = NetJson.Obj(json);
                    if (o == null) break;
                    LotModel m;
                    try { m = LotModel.FromJson(o); }
                    catch (Exception e) { Log($"{p.Name}: bad lot {id}: {e.Message}"); SendLot(p, id); break; }
                    lots[id] = m;
                    lotJson[id] = json;
                    BroadcastExcept(p, w.Begin(Msg.PeerLotSet).Int(p.Conn.Id).Str(id).Str(json).Bytes(), true);
                    break;
                }
                case Msg.LotLock:
                {
                    string id = r.Str();
                    bool changed = ReleaseLocks(p.Conn.Id, keep: id);
                    if (id.Length > 0)
                    {
                        if (locks.TryGetValue(id, out int holder) && holder != p.Conn.Id)
                        {
                            string who = players.TryGetValue(holder, out var hp) ? hp.Name : "Someone";
                            p.Conn.Send(w.Begin(Msg.LockDenied).Str(id).Str(who).Bytes(), true);
                            SendLot(p, id);
                        }
                        else if (!locks.ContainsKey(id)) { locks[id] = p.Conn.Id; changed = true; }
                    }
                    if (changed) SendLocks();
                    break;
                }
                case Msg.GateSet:
                {
                    string id = r.Str(), edge = r.Str();
                    bool open = r.Bool();
                    if (lots.TryGetValue(id, out var m) && m.Fences.TryGetValue(Edge.Parse(edge), out var f) && f.Gate)
                    {
                        f.Open = open;
                        lotJson.Remove(id);
                    }
                    BroadcastExcept(p, w.Begin(Msg.PeerGateSet).Int(p.Conn.Id).Str(id).Str(edge).Bool(open).Bytes(), true);
                    break;
                }
                case Msg.PlotAdd:
                {
                    string json = r.Str();
                    var o = NetJson.Obj(json);
                    string id = (string)o?["id"];
                    if (string.IsNullOrEmpty(id) || plots.Any(x => (string)x["id"] == id)) { Log($"{p.Name}: plot {id} refused"); break; }
                    plots.Add(o);
                    if (!lots.ContainsKey(id)) { lots[id] = new LotModel((int?)o["w"] ?? 8, (int?)o["d"] ?? 8); lotJson.Remove(id); }
                    Log($"{p.Name} marked out a plot: {o["name"]}");
                    BroadcastExcept(p, w.Begin(Msg.PeerPlotAdd).Int(p.Conn.Id).Str(json).Bytes(), true);
                    break;
                }
                case Msg.PlotRemove:
                {
                    string id = r.Str();
                    if (plots.RemoveAll(x => (string)x["id"] == id) == 0) break;
                    lots.Remove(id); lotJson.Remove(id);
                    if (locks.Remove(id)) SendLocks();
                    BroadcastExcept(p, w.Begin(Msg.PeerPlotRemove).Int(p.Conn.Id).Str(id).Bytes(), true);
                    break;
                }
                case Msg.Chat:
                {
                    // (a game sends what is longer as several lines: ChatText.Lines)
                    string text = ChatText.Fit(r.Str());
                    if (text.Length == 0) break;
                    Log($"<{p.Name}> {text}");
                    BroadcastExcept(p, w.Begin(Msg.PeerChat).Int(p.Conn.Id).Str(text).Bytes(), true);
                    break;
                }
                case Msg.ClockSet:
                {
                    int d = r.Int(); float h = r.Float(), mph = r.Float(); bool fr = r.Bool();
                    if (!MaySetWorld(p)) { SendClockTo(p, true); break; }
                    day = Math.Max(1, d); hour = Math.Clamp(h, 0f, 23.999f); minutesPerHour = Math.Max(0.01f, mph); frozen = fr;
                    SendClock(reliable: true, except: p);
                    break;
                }
                case Msg.Look:
                    p.Look = r.Str();
                    BroadcastExcept(p, w.Begin(Msg.PeerLook).Int(p.Conn.Id).Str(p.Look).Bytes(), true);
                    break;
                case Msg.WorldBase:
                    if (!MaySetWorld(p)) break;
                    try { SetBase(NetJson.Unpack(r.Blob())); }
                    catch (Exception e) { Log($"world refresh failed: {e.Message}"); }
                    break;
                case Msg.Bye:
                    Disconnected(p.Conn, "left");
                    break;
                case Msg.Entities:
                {
                    if (p.Conn.Id != authority) break;
                    int n = r.Int();
                    for (int i = 0; i < n; i++)
                    {
                        var e = EntityRecord.Read(r);
                        if (entities.TryGetValue(e.Key, out var old))
                        {
                            if (old.R.Data.AsSpan().SequenceEqual(e.Data) && old.R.X == e.X && old.R.Z == e.Z && old.R.Everywhere == e.Everywhere) continue;
                            old.R = e; old.Stamp = ++stampNext;
                        }
                        else entities[e.Key] = new Entity { R = e, Stamp = ++stampNext };
                    }
                    break;
                }
                case Msg.Request:
                {
                    string verb = r.Str(), arg = r.Str();
                    if (authority == 0 || authority == p.Conn.Id || !players.TryGetValue(authority, out var a)) break;
                    a.Conn.Send(w.Begin(Msg.PeerRequest).Int(p.Conn.Id).Str(verb).Str(arg).Bytes(), true);
                    break;
                }
                case Msg.Event:
                {
                    int to = r.Int(); string verb = r.Str(), data = r.Str();
                    if (p.Conn.Id != authority) break;
                    var m = w.Begin(Msg.PeerEvent).Str(verb).Str(data).Bytes();
                    if (to == 0) BroadcastExcept(p, m, true);
                    else if (players.TryGetValue(to, out var t) && t.Joined) t.Conn.Send(m, true);
                    break;
                }
                case Msg.TradeOpen: TradeOpen(p, r.Int()); break;
                case Msg.TradeOffer: { int trade = r.Int(); TradeOffer(p, trade, r.Str()); break; }
                case Msg.TradeAgree: { int trade = r.Int(), version = r.Int(); TradeAgree(p, trade, version, r.Bool()); break; }
                case Msg.TradeClose: { int trade = r.Int(); TradeClose(p, trade, r.Str()); break; }
            }
        }

        /// <summary>May this player move the clock on and refresh the world copy? The host, and the authority (a train ride
        /// it simulates moves the clock).</summary>
        bool MaySetWorld(Player p) => p.Admin || p.Conn.Id == authority;

        /// <summary>Who simulates the living world: the host when it plays, else whoever has been here longest. Everyone
        /// hears when that changes.</summary>
        void PickAuthority()
        {
            var joined = players.Values.Where(p => p.Joined).ToList();
            int pick = joined.FirstOrDefault(p => p.Admin)?.Conn.Id ?? (joined.Count > 0 ? joined.Min(p => p.Conn.Id) : 0);
            if (pick == authority && (pick == 0 || players.ContainsKey(pick))) return;
            authority = pick;
            Log(pick == 0 ? "nobody simulates the world now" : $"{players[pick].Name}'s game simulates the world");
            Broadcast(w.Begin(Msg.Authority).Int(authority).Bytes(), true);
        }

        void Hello(Player p, NetReader r)
        {
            if (p.Joined) return;
            int proto = r.Int();
            string name = r.Str().Trim(), look = r.Str();
            int seed = r.Int();
            if (proto != NetInfo.ProtocolVersion) { Refuse(p, $"The host runs another version of Hearthwick (protocol {NetInfo.ProtocolVersion}, yours {proto})"); return; }
            if (seed != Seed) { Refuse(p, $"The host plays world {Seed}: start Hearthwick with --world-seed={Seed} to join"); return; }
            if (name.Length == 0) name = "Villager";
            if (name.Length > 24) name = name[..24];
            string unique = name;
            for (int n = 2; players.Values.Any(o => o.Joined && !o.Hidden && string.Equals(o.Name, unique, StringComparison.OrdinalIgnoreCase)); n++) unique = $"{name} {n}";
            p.Name = unique; p.Look = look; p.Joined = true;

            JsonObject me = null;
            if (!p.Admin)
            {
                me = guests.TryGetValue(unique, out var g) ? (JsonObject)g.DeepClone() : new JsonObject();
                me["appearance"] = NetJson.Obj(look);
            }
            w.Begin(Msg.Welcome).Int(p.Conn.Id).Bool(p.Admin).Bool(!p.Admin).Str(opt.Name).Str(unique);
            w.Blob(p.Admin ? Array.Empty<byte>() : NetJson.Pack(Compose(me)));
            var others = players.Values.Where(o => o.Joined && o != p && !o.Hidden).ToList();
            w.Int(others.Count);
            foreach (var o in others) w.Int(o.Conn.Id).Str(o.Name).Str(o.Look);
            p.Conn.Send(w.Bytes(), true);
            SendLocksTo(p);
            SendClockTo(p, true);

            if (!p.Hidden)
            {
                BroadcastExcept(p, w.Begin(Msg.Joined).Int(p.Conn.Id).Str(unique).Str(look).Bytes(), true);
                BroadcastExcept(p, w.Begin(Msg.PeerChat).Int(0).Str($"{unique} joined").Bytes(), true);
            }
            Log($"{unique} joined from {p.Conn.Address}" + (p.Hidden ? " (the dedicated host's game)" : p.Admin ? " (host)" : ""));
            int was = authority;
            PickAuthority();
            if (authority == was) p.Conn.Send(w.Begin(Msg.Authority).Int(authority).Bytes(), true);
            UpdateRoster();
        }

        void Refuse(Player p, string why)
        {
            Log($"refused {p.Conn.Address}: {why}");
            p.Conn.Send(w.Begin(Msg.Reject).Str(why).Bytes(), true);
            players.Remove(p.Conn.Id);
            p.Conn.Kick(why);
        }

        bool ReleaseLocks(int playerId, string keep)
        {
            var mine = locks.Where(kv => kv.Value == playerId && kv.Key != keep).Select(kv => kv.Key).ToList();
            foreach (var id in mine) locks.Remove(id);
            return mine.Count > 0;
        }

        // ---- sending

        void Broadcast(byte[] data, bool reliable)
        {
            foreach (var p in players.Values) if (p.Joined) p.Conn.Send(data, reliable);
        }

        void BroadcastExcept(Player except, byte[] data, bool reliable)
        {
            foreach (var p in players.Values) if (p.Joined && p != except) p.Conn.Send(data, reliable);
        }

        void SendLot(Player p, string id)
        {
            if (!lots.ContainsKey(id)) return;
            p.Conn.Send(w.Begin(Msg.PeerLotSet).Int(0).Str(id).Str(LotText(id)).Bytes(), true);
        }

        string LotText(string id)
        {
            if (!lotJson.TryGetValue(id, out var s)) lotJson[id] = s = NetJson.Text(lots[id].ToJson());
            return s;
        }

        void SendLocks() { foreach (var p in players.Values) if (p.Joined) SendLocksTo(p); }

        void SendLocksTo(Player p)
        {
            w.Begin(Msg.Locks).Int(locks.Count);
            foreach (var kv in locks) w.Str(kv.Key).Int(kv.Value);
            p.Conn.Send(w.Bytes(), true);
        }

        byte[] ClockMsg() => w.Begin(Msg.Clock).Int(day).Float((float)hour).Float(minutesPerHour).Bool(frozen).Bytes();

        void SendClock(bool reliable, Player except = null)
        {
            var m = ClockMsg();
            foreach (var p in players.Values) if (p.Joined && p != except) p.Conn.Send(m, reliable);
        }

        void SendClockTo(Player p, bool reliable) => p.Conn.Send(ClockMsg(), reliable);

        const float FarAway = 500f;
        const int StatesPerPacket = 16;

        /// <summary>Everyone's state to everyone else: the ones that changed, or (all) every state now and then. Far-off
        /// players only come with the refresh.</summary>
        void SendStates(bool all)
        {
            var movers = players.Values.Where(p => p.Joined && !p.Hidden && p.HasState && (all || p.Dirty)).ToList();
            if (movers.Count == 0) return;
            foreach (var to in players.Values)
            {
                if (!to.Joined) continue;
                var batch = new List<Player>();
                foreach (var p in movers)
                {
                    if (p == to) continue;
                    // (the dedicated host's game simulates for everyone: it hears of all of them)
                    if (!all && to.HasState && !to.Hidden)
                    {
                        // (their bodies, or the animals they are in: Hopping/)
                        if (PlayerState.Dist2(p.State, to.State) > FarAway * FarAway) continue;
                    }
                    batch.Add(p);
                }
                for (int i = 0; i < batch.Count; i += StatesPerPacket)
                {
                    int n = Math.Min(StatesPerPacket, batch.Count - i);
                    w.Begin(Msg.States).Int(n);
                    for (int k = i; k < i + n; k++) { w.Int(batch[k].Conn.Id); batch[k].State.Write(w); }
                    to.Conn.Send(w.Bytes(), false);
                }
            }
            foreach (var p in movers) p.Dirty = false;
            if (all) UpdateRoster();
        }

        void UpdateRoster() => Roster = players.Values.Where(p => p.Joined && !p.Hidden)
            .Select(p => new PeerInfo(p.Conn.Id, p.Name, p.Admin, p.Conn.Address, p.Conn.Ping, p.State.X, p.State.Z, p.Conn.Id == authority)).ToList();

        /// <summary>The living world to everyone but the authority: what changed since they last heard (or, with all, what
        /// is near them), only what is near them (the train and tame dogs everywhere), in messages that fit a packet.</summary>
        void SendEntities(bool all)
        {
            if (entities.Count == 0) return;
            const float R2 = NetInfo.EntityRange * NetInfo.EntityRange;
            var batch = new List<Entity>();
            foreach (var to in players.Values)
            {
                if (!to.Joined || to.Conn.Id == authority || !to.HasState) continue;
                batch.Clear();
                foreach (var e in entities.Values)
                {
                    if (!NetInfo.Everywhere(e.R))
                    {
                        if (to.State.Dist2(e.R.X, e.R.Z) > R2) continue;
                    }
                    if (!all && to.Seen.TryGetValue(e.R.Key, out int seen) && seen == e.Stamp) continue;
                    batch.Add(e);
                }
                int i = 0;
                while (i < batch.Count)
                {
                    int start = i, size = 5;
                    while (i < batch.Count && (i == start || size + batch[i].R.Size <= NetInfo.EntityPacket)) size += batch[i++].R.Size;
                    w.Begin(Msg.PeerEntities).Int(i - start);
                    for (int k = start; k < i; k++) { batch[k].R.Write(w); to.Seen[batch[k].R.Key] = batch[k].Stamp; }
                    to.Conn.Send(w.Bytes(), false);
                }
            }
        }

        // ---- the world

        void LoadWorld(JsonObject doc)
        {
            doc ??= new JsonObject();
            Seed = WorldDoc.Seed(doc);
            var f = WorldDoc.Features(doc);
            lots.Clear(); lotJson.Clear(); plots.Clear();
            if (f["lots"] is JsonObject lo)
                foreach (var kv in lo)
                {
                    if (kv.Value is not JsonObject m) continue;
                    try { lots[kv.Key] = LotModel.FromJson(m); }
                    catch (Exception e) { Log($"lot {kv.Key}: {e.Message}"); }
                }
            if (f["plots"] is JsonObject po)
            {
                plotNext = (int?)po["next"] ?? 1;
                foreach (var n in po["plots"] as JsonArray ?? new JsonArray())
                    if (n is JsonObject o) plots.Add((JsonObject)o.DeepClone());
            }
            if (doc["time"] is JsonObject t) { hour = (double?)t["hour"] ?? 9; day = (int?)t["day"] ?? 1; }
            SetBase(doc);
        }

        /// <summary>The rest of the world (creatures, the train...) as the host last saw it; the server's own parts are left
        /// out of it.</summary>
        void SetBase(JsonObject doc)
        {
            var d = (JsonObject)doc.DeepClone();
            var f = WorldDoc.Features(d);
            f.Remove("lots");
            f.Remove("plots");
            d.Remove("time");
            d.Remove("player");
            world = d;
        }

        /// <summary>The whole world as a save document (player: who it is for, or null).</summary>
        public JsonObject Compose(JsonObject player)
        {
            var d = (JsonObject)world.DeepClone();
            d["world_seed"] = Seed;
            var f = WorldDoc.Features(d);
            var lo = new JsonObject();
            foreach (var id in lots.Keys) lo[id] = lots[id].ToJson();
            f["lots"] = lo;
            f["plots"] = new JsonObject { ["next"] = plotNext, ["plots"] = new JsonArray(plots.Select(p => (JsonNode)p.DeepClone()).ToArray()) };
            d["time"] = new JsonObject { ["hour"] = hour, ["day"] = day };
            if (player != null) d["player"] = player;
            return d;
        }

        // ---- guests

        void LoadGuests()
        {
            if (string.IsNullOrEmpty(opt.GuestsPath) || !File.Exists(opt.GuestsPath)) return;
            try
            {
                if (JsonNode.Parse(File.ReadAllText(opt.GuestsPath)) is JsonObject o)
                    foreach (var kv in o) if (kv.Value is JsonObject g) guests[kv.Key] = (JsonObject)g.DeepClone();
            }
            catch (Exception e) { Log($"could not read {opt.GuestsPath}: {e.Message}"); }
        }

        void SaveGuests()
        {
            if (string.IsNullOrEmpty(opt.GuestsPath)) return;
            try
            {
                var o = new JsonObject();
                foreach (var kv in guests) o[kv.Key] = kv.Value.DeepClone();
                var dir = Path.GetDirectoryName(Path.GetFullPath(opt.GuestsPath));
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(opt.GuestsPath + ".tmp", NetJson.Text(o));
                File.Move(opt.GuestsPath + ".tmp", opt.GuestsPath, true);
            }
            catch (Exception e) { Log($"could not save guests: {e.Message}"); }
        }
    }
}
