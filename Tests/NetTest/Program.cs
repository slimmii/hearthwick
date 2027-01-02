// Engine-free checks of the multiplayer server (Scripts/Net/Shared): a host on a loopback link and guests joining (on
// loopback links and over real UDP on localhost), the world a guest gets on joining (without the host's player, horse
// or train seat), building and the build locks, gates, plots, chat, the clock (only the host sets it), looks, leaving
// and being remembered on coming back; the living world: who simulates it (the host, else whoever has been there
// longest, passed on when they leave), its entities passed on to the players near them, requests to it and its events;
// a dedicated host (a headless game hosting without a player: nobody hears of it), trades between two players (the
// window, offers, agreeing to a version, the swap told to both, walking apart, leaving), and finding games on the network.
// `dotnet run -c Release` in this folder; tools/ci.sh runs it. Exit code 1 on any failure.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using Hearthwick.Building.Model;
using Hearthwick.Net;

static class Program
{
    static int failed, passed;

    static void Check(bool ok, string what)
    {
        if (ok) passed++;
        else { failed++; Console.WriteLine("FAIL: " + what); }
    }

    /// <summary>What is longer than a line of chat goes out as several, with nothing lost.</summary>
    static void ChatLines(string words)
    {
        var l = ChatText.Lines(words);
        Check(l.Count > 1 && l.All(x => x.Length <= ChatText.Max) && string.Join(" ", l) == words, "a long text becomes lines with every word in them");
        Check(ChatText.Lines("  hello  ") is ["hello"] && ChatText.Lines(" \n ").Count == 0 && ChatText.Lines(null).Count == 0, "a short one stays one line, nothing is none");
        Check(ChatText.Lines("One two three. Four five", 20) is ["One two three.", "Four five"], "it is broken after a sentence");
        Check(ChatText.Lines("aaaa bbbb cccc", 9) is ["aaaa bbbb", "cccc"], "a line may be full to the last character");
        Check(ChatText.Lines(new string('a', 25), 10).Select(x => x.Length).SequenceEqual(new[] { 10, 10, 5 }), "a word longer than a line is broken");
        var smile = ChatText.Lines("a" + string.Concat(Enumerable.Repeat("😀", 10)), 10);
        Check(smile.All(x => x.Length <= 10 && !char.IsHighSurrogate(x[^1]) && !char.IsLowSurrogate(x[0])), "but never an emoji");
    }

    /// <summary>A test player: sends what a game would and keeps what it receives.</summary>
    sealed class Bot
    {
        public readonly string Name;
        public IClientLink Link;
        public readonly List<byte[]> Inbox = new();
        public int Id;
        public JsonObject World;
        public string GivenName;
        readonly NetWriter w = new();

        public Bot(string name, IClientLink link) { Name = name; Link = link; }

        public void Hello(int seed = Seed) =>
            Link.Send(w.Begin(Msg.Hello).Int(NetInfo.ProtocolVersion).Str(Name).Str($"{{\"name\":\"{Name}\"}}").Int(seed).Bytes(), true);

        public void Send(Func<NetWriter, NetWriter> build, bool reliable = true) => Link.Send(build(w).Bytes(), reliable);

        public void Poll() => Link.Poll(Inbox);

        /// <summary>Takes the first received message of a type (null: none yet).</summary>
        public NetReader Take(Msg type)
        {
            for (int i = 0; i < Inbox.Count; i++)
            {
                var r = new NetReader(Inbox[i]);
                if (r.Type != type) continue;
                Inbox.RemoveAt(i);
                return r;
            }
            return null;
        }

        public int Count(Msg type) => Inbox.Count(b => (Msg)b[0] == type);

        public bool ReadWelcome()
        {
            var r = Take(Msg.Welcome);
            if (r == null) return false;
            Id = r.Int(); r.Bool(); bool hasWorld = r.Bool(); r.Str(); GivenName = r.Str();
            var blob = r.Blob();
            World = hasWorld ? NetJson.Unpack(blob) : null;
            return true;
        }
    }

    const int Seed = 1207;

    static JsonObject SampleSave()
    {
        var lot = new LotModel(8, 8);
        lot.AddRoom(0, new Rect(1, 1, 4, 4), "living");
        lot.SetFence(new Edge(0, 6, 2, false), gate: true);
        return new JsonObject
        {
            ["version"] = 1, ["world_seed"] = Seed, ["saved_at"] = "now",
            ["player"] = new JsonObject { ["appearance"] = new JsonObject { ["name"] = "Host" }, ["position"] = new JsonArray(1, 2, 3) },
            ["time"] = new JsonObject { ["hour"] = 10.5, ["day"] = 3 },
            ["features"] = new JsonObject
            {
                ["lots"] = new JsonObject { ["meadow"] = lot.ToJson(), ["empty"] = new LotModel(6, 6).ToJson() },
                ["plots"] = new JsonObject { ["next"] = 2, ["plots"] = new JsonArray() },
                ["horses"] = new JsonObject { ["horses"] = new JsonArray(), ["riding"] = "clover" },
                ["railway"] = new JsonObject { ["s"] = 12.0, ["riding"] = 1 },
            },
        };
    }

    static void Pump(GameServer s, params Bot[] bots)
    {
        for (int i = 0; i < 3; i++)
        {
            s.Pump(0.02);
            foreach (var b in bots) b.Poll();
        }
    }

    static int Main()
    {
        var sw = Stopwatch.StartNew();
        Loopback();
        Living();
        DedicatedHost();
        Trades();
        Udp();
        Doors();
        Discovery();
        Console.WriteLine($"{passed} passed, {failed} failed ({sw.ElapsedMilliseconds} ms)");
        return failed == 0 ? 0 : 1;
    }

    static void Loopback()
    {
        var guestsPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"hw_nettest_{Environment.ProcessId}.json");
        var server = new GameServer(new ServerOptions { Listen = false, Name = "Test", GuestsPath = guestsPath, Log = null }, WorldDoc.ForServer(SampleSave()));
        Check(server.Seed == Seed, "server takes the world seed from the save");

        var host = new Bot("Host", new LoopbackLink(server, admin: true));
        var guest = new Bot("Wren", new LoopbackLink(server, admin: false));
        host.Hello(); Pump(server, host, guest);
        guest.Hello(); Pump(server, host, guest);
        Check(host.ReadWelcome() && host.World == null, "the host is welcomed without a copy of its own world");
        Check(guest.ReadWelcome() && guest.World != null, "a guest is welcomed with the world");
        Check(guest.Id != host.Id && guest.Id > 0, "players get their own ids");
        var gw = guest.World;
        Check((int?)gw?["world_seed"] == Seed, "the guest's world has the seed");
        Check(gw?["features"]?["lots"]?["meadow"] is JsonObject, "the guest's world has the lots");
        Check((string)gw?["player"]?["appearance"]?["name"] == "Wren", "the guest's world puts the guest (not the host) in it");
        Check(gw?["player"]?["position"] == null, "a first-time guest has no remembered position");
        Check(gw?["features"]?["horses"]?["riding"] == null && gw?["features"]?["railway"]?["riding"] == null, "the guest does not sit on the host's horse or train seat");
        Check((double?)gw?["time"]?["hour"] is double h0 && Math.Abs(h0 - 10.5) < 0.1 && (int?)gw?["time"]?["day"] == 3, "the guest gets the clock");
        Check(host.Take(Msg.Joined) is NetReader j && j.Int() == guest.Id && j.Str() == "Wren", "the host hears that the guest joined");
        Check(server.Roster.Count == 2, "the roster lists both players");

        // a second guest with the same name is told apart
        var twin = new Bot("Wren", new LoopbackLink(server, admin: false));
        twin.Hello(); Pump(server, host, guest, twin);
        Check(twin.ReadWelcome() && twin.GivenName == "Wren 2", "a second Wren becomes Wren 2");
        twin.Link.Close(); Pump(server, host, guest);
        Check(host.Take(Msg.Left) is NetReader lf && lf.Int() == twin.Id, "everyone hears that a player left");

        // a guest in another world is refused
        var stranger = new Bot("Elsewhere", new LoopbackLink(server, admin: false));
        stranger.Hello(seed: 42); Pump(server, stranger);
        Check(stranger.Take(Msg.Reject) is NetReader rj && rj.Str().Contains("--world-seed=1207"), "a guest in another world is told which world to start");

        // states are passed on
        host.Inbox.Clear(); guest.Inbox.Clear();
        guest.Send(x => { x.Begin(Msg.State); new PlayerState { X = 10, Y = 1, Z = -4, Facing = 0.5f, Speed = 3, Pose = 2, Flags = StateFlags.Grounded | StateFlags.OnHorse, Horse = "clover", HorseSpeed = 6 }.Write(x); return x; }, false);
        server.Pump(0.06); host.Poll();
        var st = host.Take(Msg.States);
        Check(st != null, "the host gets the guest's state");
        if (st != null)
        {
            int n = st.Int(), id = st.Int();
            var s = PlayerState.Read(st);
            Check(n == 1 && id == guest.Id && s.X == 10 && s.Z == -4 && Math.Abs(s.Speed - 3) < 0.01f && s.Horse == "clover" && Math.Abs(s.HorseSpeed - 6) < 0.01f, "the state comes through whole");
        }
        guest.Poll();
        Check(guest.Count(Msg.States) == 0, "nobody gets their own state back");

        // riding along in a carriage: the last one there can be (car 100 plus its number), a seat, the guitar in their hands
        host.Inbox.Clear();
        guest.Send(x => { x.Begin(Msg.State); new PlayerState { X = 3, Z = 4, Pose = 9, Flags = StateFlags.Grounded | StateFlags.OnTrain, TrainCar = 200, TrainSeat = 5 }.Write(x); return x; }, false);
        server.Pump(0.06); host.Poll();
        if (host.Take(Msg.States) is NetReader cs)
        {
            cs.Int(); cs.Int();
            var s = PlayerState.Read(cs);
            Check((s.Flags & StateFlags.OnTrain) != 0 && s.TrainCar == 200 && s.TrainSeat == 5 && s.Pose == 9, "a seat in a carriage comes through with the state");
        }
        else Check(false, "the host gets the state of a guest in a carriage");

        // a line in the water travels with the state: the float, the phase and the fish on it
        host.Inbox.Clear();
        guest.Send(x => { x.Begin(Msg.State); new PlayerState { X = 3, Z = 4, Flags = StateFlags.Grounded | StateFlags.Fishing, FloatX = -21.25f, FloatZ = 53.5f, FishPhase = 5, FishCode = -70123, FishKind = 3, FishCm = 27 }.Write(x); return x; }, false);
        server.Pump(0.06); host.Poll();
        if (host.Take(Msg.States) is NetReader fs)
        {
            fs.Int(); fs.Int();
            var s = PlayerState.Read(fs);
            Check((s.Flags & StateFlags.Fishing) != 0 && s.FloatX == -21.25f && s.FloatZ == 53.5f && s.FishPhase == 5 && s.FishCode == -70123 && s.FishKind == 3 && s.FishCm == 27,
                "a fishing line comes through with the state (float, phase, fish)");
        }
        else Check(false, "the host gets the guest's fishing state");
        host.Inbox.Clear();
        guest.Send(x => { x.Begin(Msg.State); new PlayerState { X = 10, Y = 1, Z = -4, Flags = StateFlags.Grounded }.Write(x); return x; }, false);
        server.Pump(0.06); host.Poll();
        bool woundIn = false;
        if (host.Take(Msg.States) is NetReader ws)
        {
            ws.Int(); ws.Int();
            var s = PlayerState.Read(ws);
            woundIn = s.X == 10 && s.FishPhase == 0 && s.FishCode == 0 && (s.Flags & StateFlags.Fishing) == 0;
        }
        Check(woundIn, "and is gone from it when the line is wound in");

        // building: a lot edit reaches the others; the lock keeps a second builder off
        var edited = new LotModel(6, 6); edited.AddRoom(0, new Rect(0, 0, 3, 3), "kitchen");
        string editedJson = NetJson.Text(edited.ToJson());
        host.Send(x => x.Begin(Msg.LotLock).Str("empty"));
        host.Send(x => x.Begin(Msg.LotSet).Str("empty").Str(editedJson));
        Pump(server, host, guest);
        Check(guest.Take(Msg.PeerLotSet) is NetReader ls && ls.Int() == host.Id && ls.Str() == "empty" && ls.Str() == editedJson, "a lot edit reaches the guest");
        Check(guest.Take(Msg.Locks) is NetReader lk && lk.Int() == 1 && lk.Str() == "empty" && lk.Int() == host.Id, "everyone knows who builds where");
        guest.Send(x => x.Begin(Msg.LotLock).Str("empty"));
        Pump(server, host, guest);
        Check(guest.Take(Msg.LockDenied) is NetReader ld && ld.Str() == "empty" && ld.Str() == "Host", "a second builder on the same lot is turned away");
        guest.Inbox.Clear();
        guest.Send(x => x.Begin(Msg.LotSet).Str("empty").Str(NetJson.Text(new LotModel(6, 6).ToJson())));
        Pump(server, host, guest);
        Check(guest.Take(Msg.PeerLotSet) is NetReader rv && rv.Int() == 0 && LotModel.FromJson(NetJson.Obj((rv.Str(), rv.Str()).Item2)).Rooms.Count == 1, "an edit to someone else's lot is undone (the guest gets the lot back)");
        Check(host.Count(Msg.PeerLotSet) == 0, "and it never reaches the builder");
        host.Send(x => x.Begin(Msg.LotLock).Str(""));
        Pump(server, host, guest);
        Check(guest.Take(Msg.Locks) is NetReader lk2 && lk2.Int() == 0, "leaving build mode frees the lot");

        // gates
        host.Inbox.Clear();
        guest.Send(x => x.Begin(Msg.GateSet).Str("meadow").Str(new Edge(0, 6, 2, false).ToString()).Bool(true));
        Pump(server, host, guest);
        Check(host.Take(Msg.PeerGateSet) is NetReader g && g.Int() == guest.Id && g.Str() == "meadow" && g.Str() == "H0:6,2" && g.Bool(), "opening a gate reaches the others");
        var after = server.Compose(null);
        Check(LotModel.FromJson((JsonObject)after["features"]["lots"]["meadow"]).Fences[new Edge(0, 6, 2, false)].Open, "the server's world has the gate open");

        // plots
        var plot = new JsonObject { ["id"] = "plot_ab12", ["name"] = "Wren's Patch", ["x"] = 40.0, ["z"] = 60.0, ["w"] = 8, ["d"] = 10, ["turns"] = 2, ["pad"] = 3.5 };
        guest.Send(x => x.Begin(Msg.PlotAdd).Str(NetJson.Text(plot)));
        Pump(server, host, guest);
        Check(host.Take(Msg.PeerPlotAdd) is NetReader pa && pa.Int() == guest.Id && (string)NetJson.Obj(pa.Str())["id"] == "plot_ab12", "a new plot reaches the others");
        var withPlot = server.Compose(null);
        Check(withPlot["features"]["plots"]["plots"].AsArray().Count == 1 && withPlot["features"]["lots"]["plot_ab12"] is JsonObject, "the server keeps the plot and an empty lot on it");
        guest.Send(x => x.Begin(Msg.PlotAdd).Str(NetJson.Text(plot)));
        Pump(server, host, guest);
        Check(host.Count(Msg.PeerPlotAdd) == 0 && server.Compose(null)["features"]["plots"]["plots"].AsArray().Count == 1, "the same plot id twice is refused");
        guest.Send(x => x.Begin(Msg.PlotRemove).Str("plot_ab12"));
        Pump(server, host, guest);
        Check(host.Take(Msg.PeerPlotRemove) is NetReader pr && pr.Int() == guest.Id && pr.Str() == "plot_ab12", "removing a plot reaches the others");
        Check(server.Compose(null)["features"]["lots"]["plot_ab12"] == null, "and the server forgets its lot");

        // chat
        guest.Send(x => x.Begin(Msg.Chat).Str("  hello there  "));
        Pump(server, host, guest);
        Check(host.Take(Msg.PeerChat) is NetReader ch && ch.Int() == guest.Id && ch.Str() == "hello there", "chat reaches the others, trimmed");
        Check(guest.Count(Msg.PeerChat) == 0, "and not the one who said it");
        string Hears(string said)
        {
            guest.Send(x => x.Begin(Msg.Chat).Str(said));
            Pump(server, host, guest);
            return host.Take(Msg.PeerChat) is NetReader c && c.Int() == guest.Id ? c.Str() : null;
        }
        string words = string.Join(" ", Enumerable.Range(0, 400).Select(i => "word" + i));
        string full = words[..ChatText.Max].TrimEnd();
        Check(Hears(full) == full, "a full line of chat arrives whole");
        string cut = Hears(words);
        Check(cut != null && cut.Length <= ChatText.Max && cut.EndsWith('…') && words.StartsWith(cut[..^1] + " "), "one too long ends after a word, and says so: " + cut);
        ChatLines(words);

        // the clock: the host sets it, a guest cannot
        guest.Inbox.Clear(); host.Inbox.Clear();
        host.Send(x => x.Begin(Msg.ClockSet).Int(4).Float(18f).Float(1f).Bool(false));
        Pump(server, host, guest);
        Check(guest.Take(Msg.Clock) is NetReader ck && ck.Int() == 4 && Math.Abs(ck.Float() - 18f) < 0.01f, "the host moves the clock for everyone");
        guest.Send(x => x.Begin(Msg.ClockSet).Int(9).Float(2f).Float(1f).Bool(false));
        Pump(server, host, guest);
        Check(server.Day == 4 && server.Hour > 17.9, "a guest cannot move the clock");
        Check(guest.Take(Msg.Clock) is NetReader back && back.Int() == 4, "and is told the real time");
        server.Pump(1.0);
        Check(Math.Abs(server.Hour - (18 + 1.0 / 60.0)) < 0.01, "the clock runs a game hour per real minute");

        // looks
        guest.Send(x => x.Begin(Msg.Look).Str("{\"name\":\"Wren\",\"hat\":\"straw\"}"));
        Pump(server, host, guest);
        Check(host.Take(Msg.PeerLook) is NetReader lo && lo.Int() == guest.Id && lo.Str().Contains("straw"), "a new look reaches the others");

        // the host refreshes the world (creatures, the train) for later joiners; the server's own parts stay
        var fresh = WorldDoc.ForServer(SampleSave());
        fresh["features"]["railway"]["s"] = 99.0;
        fresh["features"]["lots"] = new JsonObject();
        host.Send(x => x.Begin(Msg.WorldBase).Blob(NetJson.Pack(fresh)));
        guest.Send(x => x.Begin(Msg.WorldBase).Blob(NetJson.Pack(new JsonObject())));
        Pump(server, host, guest);
        var comp = server.Compose(null);
        Check((double?)comp["features"]["railway"]["s"] == 99.0, "the host's refresh reaches the world joiners get");
        Check(comp["features"]["lots"]["meadow"] is JsonObject, "a refresh never takes the server's lots away (and a guest's is ignored)");

        // leaving and coming back: the guest is remembered where they left
        guest.Send(x => { x.Begin(Msg.State); new PlayerState { X = 33, Y = 2, Z = 44, Facing = 1f, Flags = StateFlags.Grounded }.Write(x); return x; }, false);
        Pump(server, host, guest);
        guest.Link.Close(); Pump(server, host);
        var back2 = new Bot("Wren", new LoopbackLink(server, admin: false));
        back2.Hello(); Pump(server, host, back2);
        Check(back2.ReadWelcome() && back2.World?["player"]?["position"] is JsonArray pos && (float)pos[0] == 33 && (float)pos[2] == 44, "a guest who comes back starts where they left");
        Check(back2.GivenName == "Wren", "and keeps their name");
        server.Stop();
        Check(host.Link.State == LinkState.Closed && back2.Link.State == LinkState.Closed, "stopping the server closes every link");
        try { System.IO.File.Delete(guestsPath); } catch (Exception) { }
    }

    static void SendState(Bot b, float x, float z) =>
        b.Send(w => { w.Begin(Msg.State); new PlayerState { X = x, Z = z, Flags = StateFlags.Grounded }.Write(w); return w; }, false);

    static List<EntityRecord> Entities(Bot b)
    {
        var all = new List<EntityRecord>();
        while (b.Take(Msg.PeerEntities) is NetReader r)
        {
            int n = r.Int();
            for (int i = 0; i < n; i++) all.Add(EntityRecord.Read(r));
        }
        return all;
    }

    static int AuthorityOf(Bot b)
    {
        int id = -1;
        while (b.Take(Msg.Authority) is NetReader r) id = r.Int();
        return id;
    }

    /// <summary>The living world on a dedicated server (nobody is the host): one player's game simulates it.</summary>
    static void Living()
    {
        var server = new GameServer(new ServerOptions { Listen = false, Name = "Living", Log = null }, WorldDoc.ForServer(SampleSave()));
        var a = new Bot("Ash", new LoopbackLink(server, admin: false));
        var b = new Bot("Birch", new LoopbackLink(server, admin: false));
        var c = new Bot("Cedar", new LoopbackLink(server, admin: false));
        a.Hello(); Pump(server, a);
        a.ReadWelcome();
        Check(AuthorityOf(a) == a.Id && server.Authority == a.Id, "on a dedicated server the first player's game simulates the world");
        b.Hello(); c.Hello(); Pump(server, a, b, c);
        b.ReadWelcome(); c.ReadWelcome();
        Check(AuthorityOf(b) == a.Id && AuthorityOf(c) == a.Id, "later players hear who simulates it");
        Check(AuthorityOf(a) == -1, "and it does not change when they join");

        SendState(a, 0, 0); SendState(b, 10, 10); SendState(c, 1000, 1000);
        Pump(server, a, b, c);
        byte[] Data(params byte[] d) => d;
        a.Send(w => w.Begin(Msg.Entities).Int(3)
            .Raw(Rec(EntityKind.Train, 0, 500, 500, Data(1, 2, 3)))
            .Raw(Rec(EntityKind.Animal, 5, 20, 20, Data(7)))
            .Raw(Rec(EntityKind.Villager, 2, 900, 900, Data(9, 9))), false);
        server.Pump(0.11); a.Poll(); b.Poll(); c.Poll();
        var eb = Entities(b); var ec = Entities(c);
        Check(eb.Any(e => e.Kind == EntityKind.Train) && ec.Any(e => e.Kind == EntityKind.Train), "the train reaches everyone, wherever they are");
        Check(eb.Any(e => e.Kind == EntityKind.Animal && e.Id == 5 && e.Data.Length == 1 && e.Data[0] == 7) && !eb.Any(e => e.Kind == EntityKind.Villager), "a player hears about the animal near them, not the villager far off");
        Check(ec.Any(e => e.Kind == EntityKind.Villager && e.Id == 2) && !ec.Any(e => e.Kind == EntityKind.Animal), "and the other way round for a player over there");
        Check(Entities(a).Count == 0, "the game that sent them gets nothing back");

        a.Send(w => w.Begin(Msg.Entities).Int(1).Raw(Rec(EntityKind.Animal, 5, 20, 20, Data(7))), false);
        server.Pump(0.11); b.Poll();
        Check(Entities(b).Count == 0, "an unchanged state is not sent again");
        a.Send(w => w.Begin(Msg.Entities).Int(1).Raw(Rec(EntityKind.Animal, 5, 21, 20, Data(8))), false);
        server.Pump(0.11); b.Poll();
        Check(Entities(b) is var ch && ch.Count == 1 && ch[0].X == 21 && ch[0].Data[0] == 8, "a changed one is");
        server.Pump(2.0); b.Poll();
        Check(Entities(b).Count == 2, "and now and then everything near is sent again (lost packets)");
        int before = server.EntityCount;
        b.Send(w => w.Begin(Msg.Entities).Int(1).Raw(Rec(EntityKind.Horse, 1, 0, 0, Data(1))), false);
        Pump(server, a, b, c);
        Check(server.EntityCount == before, "only the game that simulates may send the world");

        // a tame dog goes wherever its person goes: everyone hears of it, however far off
        Entities(b); Entities(c);
        a.Send(w => w.Begin(Msg.Entities).Int(2)
            .Raw(Rec(EntityKind.Dog, 7, 22, 20, Data(4), everywhere: true))
            .Raw(Rec(EntityKind.Dog, 8, 24, 20, Data(5))), false);
        server.Pump(0.11); b.Poll(); c.Poll();
        Check(Entities(c) is var far && far.Count == 1 && far[0].Kind == EntityKind.Dog && far[0].Id == 7 && far[0].Everywhere && far[0].Data[0] == 4,
            "a tame dog reaches everyone, wherever they are, and a wild one only those near it");
        Check(Entities(b).Count(e => e.Kind == EntityKind.Dog) == 2, "both reach a player near them");
        a.Send(w => w.Begin(Msg.Entities).Int(1).Raw(Rec(EntityKind.Dog, 7, 22, 20, Data(4))), false);
        server.Pump(0.11); b.Poll(); c.Poll();
        Check(Entities(b) is var let && let.Count == 1 && !let[0].Everywhere && Entities(c).Count == 0, "let go, it is heard of only near it again");

        // requests go to it; what it tells comes back
        b.Send(w => w.Begin(Msg.Request).Str("lead").Str("5"));
        Pump(server, a, b, c);
        Check(a.Take(Msg.PeerRequest) is NetReader rq && rq.Int() == b.Id && rq.Str() == "lead" && rq.Str() == "5", "a request reaches the game that simulates, with who asked");
        Check(b.Count(Msg.PeerRequest) == 0 && c.Count(Msg.PeerRequest) == 0, "and nobody else");
        a.Send(w => w.Begin(Msg.Event).Int(0).Str("villager_say").Str("2\n4\nhello"));
        a.Send(w => w.Begin(Msg.Event).Int(b.Id).Str("toast").Str("The sheep comes along."));
        c.Send(w => w.Begin(Msg.Event).Int(0).Str("toast").Str("not allowed"));
        Pump(server, a, b, c);
        Check(b.Take(Msg.PeerEvent) is NetReader ev && ev.Str() == "villager_say" && ev.Str().EndsWith("hello") && c.Take(Msg.PeerEvent) is NetReader ev2 && ev2.Str() == "villager_say", "what a villager says reaches everyone");
        Check(b.Take(Msg.PeerEvent) is NetReader t && t.Str() == "toast" && c.Count(Msg.PeerEvent) == 0, "a note for one player reaches only them");
        Check(!b.Inbox.Concat(a.Inbox).Any(m => (Msg)m[0] == Msg.PeerEvent), "a follower cannot send events");

        // the clock: the game that simulates moves it (train trips), the others cannot
        a.Send(w => w.Begin(Msg.ClockSet).Int(5).Float(7f).Float(1f).Bool(false));
        Pump(server, a, b, c);
        Check(server.Day == 5 && Math.Abs(server.Hour - 7) < 0.1, "the game that simulates moves the clock");
        b.Send(w => w.Begin(Msg.ClockSet).Int(9).Float(1f).Float(1f).Bool(false));
        Pump(server, a, b, c);
        Check(server.Day == 5, "a follower cannot");

        // it leaves: the next one who has been here longest takes over
        a.Link.Close(); Pump(server, b, c);
        Check(AuthorityOf(b) == b.Id && AuthorityOf(c) == b.Id && server.Authority == b.Id, "when it leaves, the next player's game takes over");
        b.Send(w => w.Begin(Msg.Entities).Int(1).Raw(Rec(EntityKind.Animal, 5, 900, 901, Data(3))), false);
        server.Pump(0.11); c.Poll();
        Check(Entities(c).Any(e => e.Kind == EntityKind.Animal && e.Data[0] == 3), "and its world reaches the others");
        b.Link.Close(); c.Link.Close(); Pump(server);
        Check(server.Authority == 0, "with nobody left nobody simulates");
        server.Stop();

        // with a host, the host's game simulates even when a guest was there first
        var hs = new GameServer(new ServerOptions { Listen = false, Name = "Hosted", Log = null }, WorldDoc.ForServer(SampleSave()));
        var g = new Bot("Guest", new LoopbackLink(hs, admin: false));
        g.Hello(); Pump(hs, g);
        var h = new Bot("Host", new LoopbackLink(hs, admin: true));
        h.Hello(); Pump(hs, g, h);
        h.ReadWelcome();
        Check(AuthorityOf(g) == h.Id && AuthorityOf(h) == h.Id, "the host's game simulates the world");
        hs.Stop();
    }

    static byte[] Rec(EntityKind kind, int id, float x, float z, byte[] data, bool everywhere = false)
    {
        var w = new NetWriter();
        w.Clear();
        new EntityRecord { Kind = kind, Id = id, X = x, Z = z, Data = data, Everywhere = everywhere }.Write(w);
        return w.Bytes();
    }

    static void Udp()
    {
        GameServer server;
        try
        {
            server = new GameServer(new ServerOptions { Port = 0, Bind = "127.0.0.1", Name = "UDP test", Log = null }, WorldDoc.ForServer(SampleSave()));
            server.Start();
        }
        catch (Exception e) { Check(false, $"the server opens a UDP port ({e.Message})"); return; }
        var host = new Bot("Host", new LoopbackLink(server, admin: true));
        host.Hello();
        var guest = new Bot("Remote", new LiteNetClientLink("127.0.0.1", server.Port));
        bool Wait(Func<bool> done, int ms = 4000)
        {
            var t = Stopwatch.StartNew();
            while (t.ElapsedMilliseconds < ms) { host.Poll(); guest.Poll(); if (done()) return true; Thread.Sleep(5); }
            return false;
        }
        Check(Wait(() => guest.Link.State == LinkState.Connected), "a guest connects over UDP");
        guest.Hello();
        Check(Wait(() => guest.Count(Msg.Welcome) > 0) && guest.ReadWelcome() && guest.World?["features"]?["lots"]?["meadow"] is JsonObject, "and gets the world over UDP");
        guest.Send(x => { x.Begin(Msg.State); new PlayerState { X = 5, Z = 6, Flags = StateFlags.Grounded }.Write(x); return x; }, false);
        Check(Wait(() => host.Count(Msg.States) > 0), "its state reaches the host");
        Check(host.ReadWelcome(), "the host is welcomed too");
        host.Send(x => x.Begin(Msg.Chat).Str("welcome!"));
        bool gotChat = Wait(() => guest.Inbox.Any(b => (Msg)b[0] == Msg.PeerChat && new NetReader(b).Int() == host.Id));
        Check(gotChat, "the host's chat reaches the guest over UDP");
        if (!gotChat) Console.WriteLine("  guest got: " + string.Join(", ", guest.Inbox.Select(b => (Msg)b[0])) + $"; host {host.Id}, roster {string.Join(", ", server.Roster.Select(r => r.Id + " " + r.Name))}");
        var wrong = new Bot("Wrong", new LiteNetClientLink("127.0.0.1", server.Port));
        var t0 = Stopwatch.StartNew();
        bool hello = false;
        while (wrong.Link.State != LinkState.Closed && t0.ElapsedMilliseconds < 4000)
        {
            wrong.Poll();
            if (!hello && wrong.Link.State == LinkState.Connected) { wrong.Hello(seed: 5); hello = true; }
            Thread.Sleep(5);
        }
        Check(wrong.Link.State == LinkState.Closed && (wrong.Link.Error ?? "").Contains("world"), $"a refused guest is told why ({wrong.Link.Error}; got {string.Join(", ", wrong.Inbox.Select(b => (Msg)b[0]))})");
        server.Stop();
        Check(Wait(() => guest.Link.State == LinkState.Closed) && (guest.Link.Error ?? "").Contains("closed"), $"a guest hears that the host closed the game ({guest.Link.Error})");
        guest.Link.Close();
        wrong.Link.Close();
    }

    /// <summary>A game its host plays alone with AI players: they come in by a port on this computer alone, and the door for others opens and
    /// shuts again without anybody of this computer noticing.</summary>
    static void Doors()
    {
        var server = new GameServer(new ServerOptions { Listen = false, Name = "Own game", Log = null }, WorldDoc.ForServer(SampleSave()));
        server.Start();
        var host = new Bot("Host", new LoopbackLink(server, admin: true));
        host.Hello();
        Check(server.Port == 0, "a game nobody was let into has no door");
        int own = server.LocalPort();
        Check(own > 0 && server.LocalPort() == own && server.Port == 0, "its AI players have one of their own");
        var ai = new Bot("Teasel", new LiteNetClientLink("127.0.0.1", own));
        Bot guest = null;
        bool Wait(Func<bool> done, int ms = 4000)
        {
            var t = Stopwatch.StartNew();
            while (t.ElapsedMilliseconds < ms) { host.Poll(); ai.Poll(); guest?.Poll(); if (done()) return true; Thread.Sleep(5); }
            return false;
        }
        Check(Wait(() => ai.Link.State == LinkState.Connected), "one of them connects");
        ai.Hello();
        Check(Wait(() => ai.Count(Msg.Welcome) > 0) && ai.ReadWelcome(), "and is in");
        for (int round = 1; round <= 2; round++)
        {
            string wrong = server.OpenPort(0, "127.0.0.1");
            Check(wrong == null && server.Port > 0 && server.Port != own, $"the door opens ({wrong}; {round})");
            guest = new Bot("Remote", new LiteNetClientLink("127.0.0.1", server.Port));
            Check(Wait(() => guest.Link.State == LinkState.Connected), "somebody comes");
            guest.Hello();
            Check(Wait(() => guest.Count(Msg.Welcome) > 0) && guest.ReadWelcome() && server.Roster.Count() == 3, "and is in too");
            server.ClosePort("The host closed the game to others");
            Check(Wait(() => guest.Link.State == LinkState.Closed) && (guest.Link.Error ?? "").Contains("closed"), $"the door shuts: they have to go, and hear why ({guest.Link.Error})");
            Check(Wait(() => server.Roster.Count() == 2) && server.Port == 0 && ai.Link.State == LinkState.Connected, "the AI player stays");
            guest.Link.Close();
            guest = null;
        }
        host.Inbox.Clear();
        ai.Send(x => x.Begin(Msg.Chat).Str("still here"));
        Check(Wait(() => host.Count(Msg.PeerChat) > 0), "and goes on talking");
        server.Stop();
        Check(Wait(() => ai.Link.State == LinkState.Closed), "till the game closes");
        ai.Link.Close();
    }

    /// <summary>A headless game hosting with --dedicated: its link is hidden. It simulates the living world and may set
    /// the clock, but nobody hears of it, it is on no roster, takes no name and no place.</summary>
    static void DedicatedHost()
    {
        string guestsPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"hw-nettest-dedicated-{Environment.ProcessId}.json");
        var server = new GameServer(new ServerOptions { Listen = false, Name = "Valley server", GuestsPath = guestsPath, Log = null }, WorldDoc.ForServer(SampleSave()));
        var host = new Bot("Server", new LoopbackLink(server, admin: true, hidden: true));
        host.Hello();
        Pump(server, host);
        Check(host.ReadWelcome() && host.World == null, "the dedicated host is welcomed (it has the world)");
        Check(server.Roster.Count == 0, "the dedicated host is on no roster");
        var guest = new Bot("Server", new LoopbackLink(server, admin: false));
        guest.Hello();
        Pump(server, host, guest);
        Check(guest.ReadWelcome() && guest.GivenName == "Server", "its name is free for a player");
        Check(host.Take(Msg.Joined) is NetReader j && j.Int() == guest.Id, "the dedicated host hears of the guest");
        Check(guest.Count(Msg.Joined) == 0 && guest.Count(Msg.PeerChat) == 0, "the guest hears of nobody else joining");
        Check(server.Authority == host.Id, "the dedicated host simulates the living world");
        Check(server.Roster.Count == 1 && server.Roster[0].Name == "Server" && server.Roster[0].Id == guest.Id, "the roster lists only the guest");
        guest.Send(x => { x.Begin(Msg.State); new PlayerState { X = 3, Z = 4, Flags = StateFlags.Grounded }.Write(x); return x; }, false);
        host.Send(x => { x.Begin(Msg.State); new PlayerState { X = 0, Z = -1300 }.Write(x); return x; }, false);
        Pump(server, host, guest);
        Check(host.Take(Msg.States) is NetReader st && st.Int() == 1 && st.Int() == guest.Id, "it gets the guest's state");
        Check(guest.Count(Msg.States) == 0, "the guest never gets a state of the dedicated host");
        host.Send(x => x.Begin(Msg.ClockSet).Int(7).Float(6f).Float(1f).Bool(false));
        Pump(server, host, guest);
        Check(server.Day == 7, "the dedicated host sets the clock");
        var adv = server.Advert();
        Check(adv.Name == "Valley server" && adv.Players == 1 && adv.Dedicated && adv.Seed == Seed && adv.Protocol == NetInfo.ProtocolVersion, $"the network hears of it as a server with one player ({adv})");
        host.Link.Close();
        Pump(server, guest);
        Check(guest.Count(Msg.Left) == 0 && guest.Count(Msg.PeerChat) == 0, "nobody hears the dedicated host leave");
        server.Stop();
        var kept = System.IO.File.Exists(guestsPath) ? JsonNode.Parse(System.IO.File.ReadAllText(guestsPath)) : null;
        Check(kept?["Server"]?["position"] is JsonArray kp && (float)kp[0] == 3 && (float)kp[2] == 4, "a guest still there when the server stops comes back where they were");
        try { System.IO.File.Delete(guestsPath); } catch { }
    }

    /// <summary>A trade between two players: the server keeps it, passes the offers on, takes the agreements back on any
    /// change, tells both sides of the swap only when both agreed to the same version, and ends it when they close it,
    /// walk apart or leave.</summary>
    static void Trades()
    {
        var server = new GameServer(new ServerOptions { Listen = false, Name = "Market", Log = null }, WorldDoc.ForServer(SampleSave()));
        var host = new Bot("Server", new LoopbackLink(server, admin: true, hidden: true));
        var a = new Bot("Ash", new LoopbackLink(server, admin: false));
        var b = new Bot("Bea", new LoopbackLink(server, admin: false));
        var c = new Bot("Cy", new LoopbackLink(server, admin: false));
        foreach (var x in new[] { host, a, b, c }) { x.Hello(); Pump(server, host, a, b, c); x.ReadWelcome(); }
        SendState(a, 0, 0); SendState(b, 2, 0); SendState(c, 40, 0);
        Pump(server, host, a, b, c);
        foreach (var x in new[] { host, a, b, c }) x.Inbox.Clear();

        (int Trade, int With, int Version, string Ours, string Theirs, bool We, bool They)? State(Bot x)
        {
            (int, int, int, string, string, bool, bool)? last = null;
            while (x.Take(Msg.TradeState) is NetReader r) last = (r.Int(), r.Int(), r.Int(), r.Str(), r.Str(), r.Bool(), r.Bool());
            return last;
        }
        // (the trade's number, then with whom and why)
        string Closed(Bot x) => x.Take(Msg.TradeClosed) is NetReader r ? $"{r.Int() > 0}:{r.Int()}:{r.Str()}" : null;

        // too far off, nobody, the hidden host: no trade
        a.Send(x => x.Begin(Msg.TradeOpen).Int(c.Id)); Pump(server, host, a, b, c);
        Check(Closed(a) == $"False:{c.Id}:far" && c.Count(Msg.TradeState) == 0 && server.TradeCount == 0, "a trade with somebody 40 m off does not open");
        a.Send(x => x.Begin(Msg.TradeOpen).Int(999)); Pump(server, host, a, b, c);
        Check(Closed(a) == "False:999:gone", "nor with nobody");
        a.Send(x => x.Begin(Msg.TradeOpen).Int(host.Id)); Pump(server, host, a, b, c);
        Check(Closed(a) == $"False:{host.Id}:gone" && host.Count(Msg.TradeState) == 0, "nor with the dedicated host");

        // it opens for both
        a.Send(x => x.Begin(Msg.TradeOpen).Int(b.Id)); Pump(server, host, a, b, c);
        var sa = State(a); var sb = State(b);
        int id = sa?.Trade ?? 0;
        Check(id > 0 && sb?.Trade == id, "the trade has a number, the same on both sides");
        Check(server.TradeCount == 1 && sa?.With == b.Id && sb?.With == a.Id && sa?.Version == sb?.Version && sa?.Ours == "" && sb?.Theirs == "", "a trade with somebody by you opens for both");
        Check(c.Count(Msg.TradeState) == 0 && host.Count(Msg.TradeState) == 0, "nobody else hears of it");
        c.Send(x => x.Begin(Msg.TradeOpen).Int(b.Id)); SendState(c, 1, 1); Pump(server, host, a, b, c);
        c.Send(x => x.Begin(Msg.TradeOpen).Int(b.Id)); Pump(server, host, a, b, c);
        Check(Closed(c) == $"False:{b.Id}:busy" && server.TradeCount == 1, "somebody already trading is busy");
        Closed(c);

        // offers pass on, each side sees its own first
        a.Send(x => x.Begin(Msg.TradeOffer).Int(id).Str("12;apple=3")); Pump(server, host, a, b, c);
        sa = State(a); sb = State(b);
        Check(sa?.Ours == "12;apple=3" && sb?.Theirs == "12;apple=3" && sb?.Ours == "", "an offer reaches the other side");
        b.Send(x => x.Begin(Msg.TradeOffer).Int(id).Str("0;pearl=1")); Pump(server, host, a, b, c);
        sa = State(a); sb = State(b);
        int v = sb?.Version ?? 0;
        Check(sa?.Theirs == "0;pearl=1" && sb?.Ours == "0;pearl=1" && sa?.Version == v, "and back");
        b.Send(x => x.Begin(Msg.TradeOffer).Int(id).Str(new string('x', NetInfo.OfferMax + 1))); Pump(server, host, a, b, c);
        sb = State(b);
        Check(sb?.Ours == "0;pearl=1" && sb?.Version == v && a.Count(Msg.TradeState) == 0, "an offer too long is not passed on");

        // agreeing: a stale version counts for nothing, a change takes both agreements back
        a.Send(x => x.Begin(Msg.TradeAgree).Int(id).Int(v - 1).Bool(true)); Pump(server, host, a, b, c);
        sa = State(a);
        Check(sa?.We == false && sa?.Version == v && b.Count(Msg.TradeState) == 0, "agreeing to an older version does nothing");
        a.Send(x => x.Begin(Msg.TradeAgree).Int(id).Int(v).Bool(true)); Pump(server, host, a, b, c);
        sa = State(a); sb = State(b);
        Check(sa?.We == true && sb?.They == true && sb?.We == false, "the other side sees one agreed");
        b.Send(x => x.Begin(Msg.TradeOffer).Int(id).Str("0;pearl=2")); Pump(server, host, a, b, c);
        sa = State(a); sb = State(b);
        Check(sa?.We == false && sa?.They == false && sb?.Version == v + 1 && sa?.Theirs == "0;pearl=2", "a change takes the agreement back");
        v = sb?.Version ?? 0;
        // (both at once, one of them on the old version: no swap)
        a.Send(x => x.Begin(Msg.TradeAgree).Int(id).Int(v).Bool(true));
        b.Send(x => x.Begin(Msg.TradeOffer).Int(id).Str("0;pearl=1"));
        b.Send(x => x.Begin(Msg.TradeAgree).Int(id).Int(v).Bool(true));
        Pump(server, host, a, b, c);
        Check(a.Count(Msg.TradeDone) == 0 && b.Count(Msg.TradeDone) == 0 && server.TradeCount == 1, "agreeing while the other changes their side swaps nothing");
        sa = State(a); State(b);
        v = sa?.Version ?? 0;
        a.Send(x => x.Begin(Msg.TradeAgree).Int(id).Int(v).Bool(true));
        b.Send(x => x.Begin(Msg.TradeAgree).Int(id).Int(v).Bool(true));
        Pump(server, host, a, b, c);
        var da = a.Take(Msg.TradeDone); var db = b.Take(Msg.TradeDone);
        Check(da != null && da.Int() == id && da.Int() == b.Id && da.Str() == "12;apple=3" && da.Str() == "0;pearl=1", "both agreed: the one side is told what goes and what comes");
        Check(db != null && db.Int() == id && db.Int() == a.Id && db.Str() == "0;pearl=1" && db.Str() == "12;apple=3", "and the other side the other way round");
        Check(server.TradeCount == 0 && c.Count(Msg.TradeDone) == 0, "the trade is over, and nobody else heard of it");

        // a new trade has a new number: a word about the old one counts for nothing
        a.Send(x => x.Begin(Msg.TradeOpen).Int(b.Id)); Pump(server, host, a, b, c);
        int old = id;
        id = State(a)?.Trade ?? 0; State(b);
        Check(id != old && id > 0, "a new trade, a new number");
        b.Send(x => x.Begin(Msg.TradeOffer).Int(old).Str("5"));
        b.Send(x => x.Begin(Msg.TradeAgree).Int(old).Int(1).Bool(true));
        b.Send(x => x.Begin(Msg.TradeClose).Int(old).Str("closed"));
        Pump(server, host, a, b, c);
        Check(a.Count(Msg.TradeState) == 0 && a.Count(Msg.TradeClosed) == 0 && server.TradeCount == 1, "what is said of an old trade does nothing to the new one");
        // closing it: the other is told
        b.Send(x => x.Begin(Msg.TradeClose).Int(id).Str("closed")); Pump(server, host, a, b, c);
        Check(Closed(a) == $"True:{b.Id}:closed" && b.Count(Msg.TradeClosed) == 0 && server.TradeCount == 0, "closing the window tells the other");
        // walking apart
        a.Send(x => x.Begin(Msg.TradeOpen).Int(b.Id)); Pump(server, host, a, b, c);
        State(a); State(b);
        SendState(b, 30, 0);
        for (int i = 0; i < 40; i++) { server.Pump(0.02); a.Poll(); b.Poll(); }
        Check(Closed(a) == $"True:{b.Id}:far" && Closed(b) == $"True:{a.Id}:far" && server.TradeCount == 0, "walking apart ends it for both");
        // leaving
        SendState(b, 2, 0); Pump(server, host, a, b, c);
        b.Send(x => x.Begin(Msg.TradeOpen).Int(a.Id)); Pump(server, host, a, b, c);
        Check(State(a)?.With == b.Id, "the other one may open it too");
        b.Link.Close(); Pump(server, host, a, c);
        Check(Closed(a) == $"True:{b.Id}:left" && server.TradeCount == 0, "leaving the game ends it");
        server.Stop();
    }

    /// <summary>Finding games on the network (LanDiscovery): a server on a UDP port answers the call.</summary>
    static void Discovery()
    {
        GameServer server;
        try
        {
            server = new GameServer(new ServerOptions { Port = 0, Name = "Found me", Log = null }, WorldDoc.ForServer(SampleSave()));
            server.Start();
        }
        catch (Exception e) { Check(false, $"the server opens a UDP port ({e.Message})"); return; }
        var host = new Bot("Host", new LoopbackLink(server, admin: true));
        host.Hello();
        using var lan = new LanDiscovery(server.Port);
        Check(lan.Started, "the search opens a socket");
        var t = Stopwatch.StartNew();
        LanGame g = null;
        while (t.ElapsedMilliseconds < 4000 && g == null)
        {
            host.Poll();
            lan.Poll(0.01);
            g = lan.Games.FirstOrDefault(x => x.Name == "Found me");
            Thread.Sleep(10);
        }
        Check(g != null, "a game on the network is found");
        if (g != null)
        {
            Check(g.Port == server.Port && g.Seed == Seed && g.Compatible && !g.Dedicated && g.Players == 1, $"with its port, world, version and players ({g})");
            var guest = new Bot("Found", new LiteNetClientLink(g.Address, g.Port));
            var t2 = Stopwatch.StartNew();
            while (t2.ElapsedMilliseconds < 4000 && guest.Link.State != LinkState.Connected) { guest.Poll(); Thread.Sleep(5); }
            Check(guest.Link.State == LinkState.Connected, $"and joined at the address it answered from ({g.Join})");
            guest.Link.Close();
        }
        Check(LanDiscovery.IsQuery(System.Text.Encoding.ASCII.GetBytes("HEARTHWICK?1")) && !LanDiscovery.IsQuery(new byte[] { 1, 2, 3 }), "only the call is answered");
        // what a server that draws for others adds comes last: a game without it reads the rest, and such a game's answer is read as before
        var draws = new LanGame("", 7777, "Draws", 2, 16, 5, 9, true, 7778, "Fern", 7779, 23);
        var whole = LanDiscovery.Answer(draws);
        Check(LanDiscovery.Read("10.0.0.2", new LiteNetLib.Utils.NetDataReader(whole)) == draws with { Address = "10.0.0.2" }, "a server says one can play streamed there, and who does");
        int ofOwn = 4 + 4, tail = ofOwn + 4 + 2 + "Fern".Length;
        Check(LanDiscovery.Read("10.0.0.2", new LiteNetLib.Utils.NetDataReader(whole[..^ofOwn])) == draws with { Address = "10.0.0.2", DrawPort = 0, DrawProtocol = 0 }, "the answer of a server that draws only its own world is read as well");
        Check(LanDiscovery.Read("10.0.0.2", new LiteNetLib.Utils.NetDataReader(whole[..^tail])) == draws with { Address = "10.0.0.2", PlayPort = 0, Playing = "", DrawPort = 0, DrawProtocol = 0 }, "and that of an older server");
        // a server without a world, that only draws those of others
        int at = 0;
        LanAnswer attic = null;
        for (at = 17790; at < 17800; at++) try { attic = new LanAnswer(at, null, () => LanGame.Drawing("Attic", at, "Wren")); break; } catch (InvalidOperationException) { }
        Check(attic != null, "a server that only draws answers on the network");
        if (attic != null)
            using (attic)
            using (var look = new LanDiscovery(at))
            {
                LanGame a = null;
                for (var t3 = Stopwatch.StartNew(); t3.ElapsedMilliseconds < 4000 && a == null; Thread.Sleep(10)) { attic.Poll(); look.Poll(0.01); a = look.Games.FirstOrDefault(x => x.Name == "Attic"); }
                Check(a is { Draws: true, OnlyDraws: true, Streams: false, Compatible: false, Playing: "Wren" } && a.DrawPort == at, $"and is found as one with no world to join ({a})");
            }
        server.Stop();
        Thread.Sleep(50);
        lan.Poll(LanDiscovery.Forget + 1);
        lan.Poll(LanDiscovery.Forget + 1);
        Check(lan.Games.Count == 0, "a game that stops answering is forgotten");
    }
}
