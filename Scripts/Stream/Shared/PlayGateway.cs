// Play streamed, the server's side: a player's computer connects (a WebSocket, /play), says who it is and what it has (the
// player's own files: PlayProfile.cs), and gets a game that draws for it: a body, the ordinary game on this machine with a stream of its own
// (StreamHost, Stream/PlayBody.cs), that joins this server's world as any guest does. From then on the gateway passes on what the one
// says to the other: pictures and sound to the player, keys to the game. docs/streaming.md has the messages.
//   * One seat: the graphics card draws for one at a time. Who comes second hears who plays.
//   * A player whose connection breaks has their seat kept for Keep seconds and comes back into the same game.
//   * The world is this server's, or the player's own, which runs on their computer: then the game joins that, through the player's second
//     connection (PlayTunnel.cs). A server without a world of its own (DrawServer.cs) only draws those.
//   * Whatever the game writes of the player's own is sent home every other second, and once more when it has quit.
// The game to start is given as a function (StartBody: PlayStreamedFeature starts a process, the tests a make-believe one). Engine-free.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthwick.Stream
{
    public static class PlayProtocol
    {
        /// <summary>What is said between a player's game and the gateway: only this has to be the same on both sides, not the game's version.</summary>
        public const int Version = 1;
        /// <summary>The same, of who wants a world of their own drawn: a server that does not know of that refuses it, and does not put them into its own.</summary>
        public const int OwnWorld = 2;
        public const string Path = "/play";
        /// <summary>The largest picture a game draws for somebody.</summary>
        public const int MaxW = 2560, MaxH = 1440, MinW = 640, MinH = 360;

        /// <summary>One whole message; null when the other has gone.</summary>
        internal static async Task<(byte[] Data, int Length, bool Text)?> Receive(WebSocket ws, Buffer b, int longest, CancellationToken ct)
        {
            b.Length = 0;
            while (true)
            {
                if (b.Length == b.Data.Length)
                {
                    if (b.Length >= longest) throw new InvalidDataException("a message too long");
                    Array.Resize(ref b.Data, Math.Min(longest, b.Data.Length * 2));
                }
                var r = await ws.ReceiveAsync(new ArraySegment<byte>(b.Data, b.Length, b.Data.Length - b.Length), ct);
                if (r.MessageType == WebSocketMessageType.Close) return null;
                b.Length += r.Count;
                if (r.EndOfMessage) return (b.Data, b.Length, r.MessageType == WebSocketMessageType.Text);
            }
        }

        /// <summary>Connects to a gateway.</summary>
        internal static async Task Connect(ClientWebSocket w, string host, int port, CancellationToken ct)
        {
            using var soon = CancellationTokenSource.CreateLinkedTokenSource(ct);
            soon.CancelAfter(6000);
            var h = new SocketsHttpHandler
            {
                UseProxy = false,
                ConnectCallback = async (c, t) =>
                {
                    var so = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                    try { await so.ConnectAsync(c.DnsEndPoint, t); return new NetworkStream(so, true); }
                    catch { so.Dispose(); throw; }
                },
            };
            await w.ConnectAsync(new Uri($"ws://{host}:{port}{Path}"), new HttpMessageInvoker(h), soon.Token);
        }

        internal sealed class Buffer { public byte[] Data = new byte[64 * 1024]; public int Length; }
    }

    /// <summary>What a body is started with. World: the player's own, which it joins (null: this server's).</summary>
    public sealed record PlayBodySpec(int Port, string Token, string SavePath, string PlayerDir, string Lang, int Width, int Height, int Kbps, float UiScale, PlayWorld World = null);

    /// <summary>A game that draws for a player.</summary>
    public interface IPlayBody
    {
        bool Alive { get; }
        /// <summary>Ends it at once.</summary>
        void Kill();
        /// <summary>It has ended: what was only for it is cleared away.</summary>
        void Ended();
    }

    public sealed class PlayGatewayOptions
    {
        public int Port;
        public string Bind;
        /// <summary>Where the players' files are kept.</summary>
        public string Dir;
        public Func<PlayBodySpec, IPlayBody> StartBody;
        public Action<string> Log = _ => { };
        /// <summary>How long a seat is kept for a player whose connection broke, how long a game may take to open its stream, and to quit (s).</summary>
        public double Keep = 60, StartTime = 60, QuitTime = 15;
        /// <summary>How long it may go on closing once all it had to write down is written (s).</summary>
        public double CloseTime = 6;
        /// <summary>There is a world here to play in (else one brings one's own).</summary>
        public bool HasWorld = true;
        /// <summary>The worlds the games here can join (NetInfo.ProtocolVersion).</summary>
        public int WorldProtocol;
        /// <summary>How often the player's files are looked at (s).</summary>
        public double Watch = 2;
    }

    public sealed class PlayGateway : IDisposable
    {
        readonly PlayGatewayOptions o;
        readonly object gate = new();
        TcpListener listener;
        CancellationTokenSource stop;
        Seat seat;

        /// <summary>The seat: who plays, in which game, over which connection.</summary>
        sealed class Seat
        {
            public string Id, Name;
            public PlayProfile Profile;
            public PlayBodySpec Spec;
            public IPlayBody Body;
            /// <summary>Their own world, and the way to it (null: they play in this server's).</summary>
            public PlayWorld World;
            public PlayTunnel.GatewayEnd Tunnel;
            /// <summary>The player's connection (null: it broke), and since when there is none.</summary>
            public Line Client;
            public DateTime Gone;
            /// <summary>The stream of the game (null: not open yet).</summary>
            public Line Game;
            public bool Leaving, Over;
            /// <summary>The game has written all there is to write (what is left is closing it); the player has been told that it is over; the server closes.</summary>
            public bool Written, Told, Shut;
            /// <summary>The versions of the files sent home last, and those seen last (a file is sent once it has held still).</summary>
            public readonly Dictionary<string, string> Sent = new();
            public readonly TaskCompletionSource Done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        /// <summary>A WebSocket and its lock: one message at a time.</summary>
        sealed class Line
        {
            public readonly WebSocket Ws;
            readonly SemaphoreSlim one = new(1, 1);
            public Line(WebSocket ws) { Ws = ws; }
            public bool Open => Ws.State == WebSocketState.Open;

            public async Task<bool> Send(ReadOnlyMemory<byte> data, bool text, CancellationToken ct)
            {
                try
                {
                    await one.WaitAsync(ct);
                    try { await Ws.SendAsync(data, text ? WebSocketMessageType.Text : WebSocketMessageType.Binary, true, ct); }
                    finally { one.Release(); }
                    return true;
                }
                catch (Exception) { return false; }
            }

            public Task<bool> Say(JsonObject m, CancellationToken ct) => Send(Encoding.UTF8.GetBytes(m.ToJsonString()), true, ct);
            public void Cut() { try { Ws.Abort(); } catch (Exception) { } }
        }

        public PlayGateway(PlayGatewayOptions options) { o = options; }

        public int Port { get; private set; }
        /// <summary>Who plays streamed now (null: nobody, the seat is free).</summary>
        public string Playing { get { lock (gate) return seat?.Name; } }

        /// <summary>Null, or why it cannot listen.</summary>
        public string Start()
        {
            try
            {
                var bind = string.IsNullOrEmpty(o.Bind) || o.Bind == "*" ? IPAddress.Any : IPAddress.Parse(o.Bind);
                listener = new TcpListener(bind, o.Port);
                listener.Start();
            }
            catch (Exception e) { return $"cannot listen on TCP {o.Port}: {e.Message}"; }
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            Directory.CreateDirectory(o.Dir);
            stop = new CancellationTokenSource();
            _ = Accept(stop.Token);
            return null;
        }

        /// <summary>Closes it: the game of whoever plays is told to quit, and gets a moment for it.</summary>
        public void Dispose()
        {
            if (stop == null) return;
            try { listener.Stop(); } catch (Exception) { }
            Seat s;
            lock (gate) s = seat;
            if (s != null)
            {
                s.Shut = s.Leaving = true;
                if (!s.Done.Task.Wait(TimeSpan.FromSeconds(Math.Min(8, o.QuitTime)))) s.Body?.Kill();
            }
            stop.Cancel();
            stop = null;
        }

        async Task Accept(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient tcp;
                try { tcp = await listener.AcceptTcpClientAsync(ct); }
                catch (Exception) { return; }
                _ = Task.Run(() => Meet(tcp, ct), CancellationToken.None);
            }
        }

        async Task Meet(TcpClient tcp, CancellationToken ct)
        {
            string from = (tcp.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "?";
            try
            {
                tcp.NoDelay = true;
                // (what lies in the connection is late already: little of it, and the game's stream sees how far behind the player is)
                tcp.SendBufferSize = 256 * 1024;
                var s = tcp.GetStream();
                using var early = CancellationTokenSource.CreateLinkedTokenSource(ct);
                early.CancelAfter(10000);
                var (method, target, headers) = await StreamServer.ReadRequest(s, early.Token);
                if (method == null) return;
                if (target.Split('?')[0] != PlayProtocol.Path || !headers.TryGetValue("upgrade", out var up) || !up.Equals("websocket", StringComparison.OrdinalIgnoreCase))
                {
                    await StreamServer.Respond(s, 404, "text/plain", "Hearthwick: play streamed from the game's Join a game");
                    return;
                }
                var line = new Line(await StreamServer.Upgrade(s, headers));
                var buffer = new PlayProtocol.Buffer();
                var first = await PlayProtocol.Receive(line.Ws, buffer, 4 * PlayFiles.Longest, early.Token);
                if (first is not { Text: true } m || StreamServer.TryParse(Encoding.UTF8.GetString(m.Data, 0, m.Length)) is not JsonObject ask) return;
                if ((string)ask["t"] == "tunnel")
                {
                    PlayTunnel.GatewayEnd way;
                    lock (gate) way = seat?.Tunnel;
                    if (way != null && Same(way.Token, Words(ask["token"], 64))) await way.Carry(line.Ws, ct);
                    return;
                }
                if ((string)ask["t"] != "play") return;
                await Welcome(line, ask, buffer, from, ct);
            }
            catch (Exception e) when (e is IOException or SocketException or WebSocketException or OperationCanceledException or InvalidDataException) { }
            catch (Exception e) { o.Log($"[play] {from}: {e.Message}"); }
            finally { try { tcp.Close(); } catch (Exception) { } }
        }

        static bool Same(string a, string b) => System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));

        static int Number(JsonNode n, int min, int max, int def)
        {
            try { return n == null ? def : (int)Math.Clamp((double)n, min, max); } catch (Exception) { return def; }
        }

        static string Words(JsonNode n, int longest)
        {
            try { return new string(((string)n ?? "").Where(c => !char.IsControl(c)).Take(longest).ToArray()).Trim(); } catch (Exception) { return ""; }
        }

        async Task Welcome(Line line, JsonObject ask, PlayProtocol.Buffer buffer, string from, CancellationToken ct)
        {
            int proto = Number(ask["proto"], 0, 1 << 20, 0);
            PlayWorld world = null;
            if (proto == PlayProtocol.OwnWorld && ask["world"] is JsonObject own)
                world = new PlayWorld(Number(own["seed"], int.MinValue, int.MaxValue, 0), Words(own["key"], 64), Number(own["protocol"], 0, 1 << 20, 0));
            string not = proto != PlayProtocol.Version && world == null ? "version" : world == null && !o.HasWorld ? "noworld" : world != null && world.Protocol != o.WorldProtocol ? "worldversion" : null;
            if (not != null) { await line.Say(new JsonObject { ["type"] = "no", ["why"] = not }, ct); return; }
            string id = Words(ask["id"], 64), name = Words(ask["name"], 40);
            if (id.Length < 16) return;
            var files = new Dictionary<string, string>();
            if (ask["files"] is JsonObject f) foreach (var (k, v) in f) if (PlayFiles.Names.Contains(k) && v is JsonValue) files[k] = (string)v;
            Seat s, other = null;
            bool again = false;
            lock (gate)
            {
                s = seat;
                if (s == null) seat = s = new Seat { Id = id, Name = name.Length > 0 ? name : "?", Client = line, World = world };
                // (back, but into another world, or their own started anew: that game is no use to them any more)
                else if (s.Id == id && !s.Over && !s.Leaving && s.World?.Key != world?.Key) { s.Leaving = true; other = s; }
                else if (s.Id == id && !s.Over && !s.Leaving)
                {
                    again = true;
                    s.Client?.Cut();   // (the same player from a new connection: the old one is dead, or they moved)
                    s.Client = line;
                }
                else other = s;
            }
            if (other != null) { await line.Say(new JsonObject { ["type"] = "no", ["why"] = other.Id == id ? "closing" : "taken", ["by"] = other.Name }, ct); return; }
            if (!again)
            {
                o.Log($"[play] {s.Name} plays streamed{(world != null ? " in a world of their own" : "")}, from {from}");
                try
                {
                    s.Profile = new PlayProfile(Path.Combine(o.Dir, "players"), id);
                    if (s.Profile.Begin(files))
                    {
                        // (what did not get home last time: first of all)
                        foreach (var (n, t) in s.Profile.Pending()) await SendHome(s, line, n, t, ct);
                    }
                    s.Profile.WriteSave();
                    if (world != null) { var way = new PlayTunnel.GatewayEnd(); lock (gate) s.Tunnel = way; s.World = world with { Port = way.Port }; }
                    s.Spec = new PlayBodySpec(FreePort(), Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)), s.Profile.SavePath, s.Profile.Dir,
                        Words(ask["lang"], 5) is { Length: > 0 } l && l.All(char.IsAsciiLetter) ? l.ToLowerInvariant() : "en",
                        Number(ask["width"], PlayProtocol.MinW, PlayProtocol.MaxW, 1600) & ~1, Number(ask["height"], PlayProtocol.MinH, PlayProtocol.MaxH, 900) & ~1,
                        Number(ask["kbps"], 1000, 60000, 20000), Number(ask["ui"], 0, 300, 0) / 100f, s.World);
                    s.Body = o.StartBody(s.Spec) ?? throw new InvalidOperationException("no game");
                }
                catch (Exception e)
                {
                    o.Log($"[play] no game for {s.Name}: {e.Message}");
                    await line.Say(new JsonObject { ["type"] = "no", ["why"] = "failed" }, ct);
                    lock (gate) { s.Over = true; if (seat == s) seat = null; }
                    s.Tunnel?.Dispose();
                    s.Done.TrySetResult();
                    return;
                }
                _ = Task.Run(() => Run(s, ct), CancellationToken.None);
            }
            else
            {
                while (s.Body == null && !s.Over) await Task.Delay(50, ct);   // (the first connection is still getting it a game)
                if (s.Over) { await line.Say(new JsonObject { ["type"] = "no", ["why"] = "failed" }, ct); return; }
                o.Log($"[play] {s.Name} is back, from {from}");
                foreach (var (n, t) in s.Profile.Pending()) await SendHome(s, line, n, t, ct);
                // (a picture to begin with, and the size they have now)
                if (s.Game is { } g)
                {
                    await g.Say(new JsonObject { ["t"] = "again" }, ct);
                    await g.Say(new JsonObject { ["t"] = "size", ["w"] = Number(ask["width"], PlayProtocol.MinW, PlayProtocol.MaxW, 1600) & ~1, ["h"] = Number(ask["height"], PlayProtocol.MinH, PlayProtocol.MaxH, 900) & ~1 }, ct);
                }
            }
            await line.Say(new JsonObject { ["type"] = "seat", ["again"] = again && s.Game != null, ["tunnel"] = s.Tunnel?.Token }, ct);
            await FromPlayer(s, line, buffer, ct);
            lock (gate) if (s.Client == line) { s.Client = null; s.Gone = DateTime.UtcNow; }
        }

        /// <summary>What the player's computer says, for as long as it is there: all of it goes on to the game, but what is meant for the gateway.</summary>
        async Task FromPlayer(Seat s, Line line, PlayProtocol.Buffer buffer, CancellationToken ct)
        {
            try
            {
                while (!s.Over)
                {
                    // (it says something every second)
                    using var quiet = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    quiet.CancelAfter(12000);
                    if (await PlayProtocol.Receive(line.Ws, buffer, 1 << 20, quiet.Token) is not { } m) break;
                    if (!m.Text) continue;
                    if (Mentions(m, "\"got\"") || Mentions(m, "\"leave\""))
                    {
                        var j = StreamServer.TryParse(Encoding.UTF8.GetString(m.Data, 0, m.Length));
                        if ((string)j?["t"] == "got") { lock (s.Profile) s.Profile.Got((string)j["name"], (string)j["version"]); continue; }
                        if ((string)j?["t"] == "leave") { s.Leaving = true; continue; }
                    }
                    // (a game that is not there yet, or is closing, answers nothing: the gateway does, or the player takes the line for broken)
                    if (!s.Leaving && s.Game is { Open: true } g) await g.Send(new ReadOnlyMemory<byte>(m.Data, 0, m.Length), true, ct);
                    else if (Mentions(m, "\"ping\"")) await line.Say(new JsonObject { ["type"] = "wait" }, ct);
                }
            }
            catch (Exception) { }
            if (s.Over || s.Client != line) return;
            // (the keys held when the line broke are let go)
            if (s.Game is { } game) await game.Say(new JsonObject { ["t"] = "release" }, ct);
            if (!s.Leaving) o.Log($"[play] {s.Name}'s connection is gone; their game waits {o.Keep:0} s");
        }

        static bool Mentions((byte[] Data, int Length, bool Text) m, string what) => m.Data.AsSpan(0, m.Length).IndexOf(Encoding.ASCII.GetBytes(what)) >= 0;

        /// <summary>A seat from the start of its game to its end.</summary>
        async Task Run(Seat s, CancellationToken ct)
        {
            string why = "ended";
            try
            {
                var started = DateTime.UtcNow;
                bool asked = false;
                DateTime askedAt = default, looked = default;
                Task pictures = null;
                while (s.Body.Alive)
                {
                    await Task.Delay(200, CancellationToken.None);
                    var now = DateTime.UtcNow;
                    if (s.Game == null && !asked)
                    {
                        if (await Connect(s, ct) is { } g) { s.Game = g; pictures = Task.Run(() => FromGame(s, g, ct), CancellationToken.None); }
                        else if ((now - started).TotalSeconds > o.StartTime) { why = "failed"; s.Body.Kill(); break; }
                    }
                    lock (gate) if (s.Client == null && !s.Leaving && (now - s.Gone).TotalSeconds > o.Keep) { s.Leaving = true; o.Log($"[play] {s.Name} did not come back"); }
                    // (the stream closed without a word: the game is broken)
                    if (pictures is { IsCompleted: true } && !s.Leaving && !asked) { asked = true; askedAt = now; }
                    if (s.Leaving && !asked)
                    {
                        asked = true; askedAt = now;
                        if (s.Game is { } g) await g.Say(new JsonObject { ["t"] = "quit" }, ct); else s.Body.Kill();
                    }
                    // (nobody has to wait for a game that is only closing)
                    if (s.Written && !s.Told) { await Farewell(s, Reason(s, why), ct); asked = true; askedAt = DateTime.UtcNow; }
                    if (s.Told && (now - askedAt).TotalSeconds > o.CloseTime) { s.Body.Kill(); break; }
                    if (asked && (now - askedAt).TotalSeconds > o.QuitTime) { o.Log($"[play] {s.Name}'s game does not quit: ended"); s.Body.Kill(); }
                    if ((now - looked).TotalSeconds >= o.Watch) { looked = now; await Look(s, ct); }
                }
            }
            catch (Exception e) { o.Log($"[play] {s.Name}'s game: {e.Message}"); s.Body.Kill(); }
            // it is over: what it wrote last, and the news of it
            try
            {
                s.Game?.Cut();
                s.Tunnel?.Dispose();
                try { s.Body.Ended(); } catch (Exception e) { o.Log($"[play] {e.Message}"); }
                if (!s.Told) await Farewell(s, Reason(s, why), ct);
            }
            catch (Exception e) { o.Log($"[play] {s.Name}: {e.Message}"); }
            lock (gate) { s.Over = true; if (seat == s) seat = null; }
            s.Done.TrySetResult();
            if (s.Client is { } last) { await Task.Delay(1000, CancellationToken.None); last.Cut(); }
        }

        static string Reason(Seat s, string why) => why == "ended" && s.Shut ? "shut" : why == "ended" && s.Leaving ? "left" : why;

        /// <summary>It is over for the player: what is theirs goes home, and then they are told.</summary>
        async Task Farewell(Seat s, string why, CancellationToken ct)
        {
            s.Told = true;
            await Look(s, ct, last: true);
            for (int i = 0; i < 100 && s.Client is { Open: true } && Waiting(s); i++) await Task.Delay(50, CancellationToken.None);
            bool home = !Waiting(s);
            if (s.Client is { } c) await c.Say(new JsonObject { ["type"] = "over", ["why"] = why, ["home"] = home }, ct);
            o.Log($"[play] {s.Name} stopped ({why}); {(home ? "everything of theirs is home" : "some of their files wait here for them")}");
        }

        static bool Waiting(Seat s) { lock (s.Profile) return s.Profile.Pending().Count > 0; }

        /// <summary>Sends home what the game has written since.</summary>
        async Task Look(Seat s, CancellationToken ct, bool last = false)
        {
            if (s.Client is not { } line) return;
            List<(string Name, string Text)> waiting;
            lock (s.Profile) waiting = s.Profile.Pending();
            foreach (var (n, t) in waiting)
                if (last || !s.Sent.TryGetValue(n, out var v) || v != PlayFiles.Version(t)) await SendHome(s, line, n, t, ct);
        }

        static async Task SendHome(Seat s, Line line, string name, string text, CancellationToken ct)
        {
            string version = PlayFiles.Version(text);
            if (await line.Say(new JsonObject { ["type"] = "file", ["name"] = name, ["text"] = text, ["version"] = version }, ct)) lock (s.Sent) s.Sent[name] = version;
        }

        static async Task<Line> Connect(Seat s, CancellationToken ct)
        {
            var ws = new ClientWebSocket();
            try
            {
                using var soon = CancellationTokenSource.CreateLinkedTokenSource(ct);
                soon.CancelAfter(1500);
                var h = new SocketsHttpHandler
                {
                    ConnectCallback = async (c, t) =>
                    {
                        var so = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true, ReceiveBufferSize = 256 * 1024 };
                        try { await so.ConnectAsync(c.DnsEndPoint, t); return new NetworkStream(so, true); }
                        catch { so.Dispose(); throw; }
                    },
                };
                await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{s.Spec.Port}/ws?token={s.Spec.Token}"), new HttpMessageInvoker(h), soon.Token);
                return new Line(ws);
            }
            catch (Exception) { ws.Dispose(); return null; }
        }

        /// <summary>What the game says: pictures, sound, words. All of it goes on, as fast as the player takes it.</summary>
        async Task FromGame(Seat s, Line game, CancellationToken ct)
        {
            var buffer = new PlayProtocol.Buffer();
            var ping = Encoding.UTF8.GetBytes("{\"t\":\"ping\",\"c\":-1}");
            var pinged = DateTime.UtcNow;
            try
            {
                while (await PlayProtocol.Receive(game.Ws, buffer, 32 << 20, ct) is { } m)
                {
                    if (m.Text && Mentions(m, "\"type\":\"bye\"")) s.Leaving = true;   // (it quits by itself: the player chose so in its menu)
                    if (m.Text && Mentions(m, "\"type\":\"written\"")) { s.Leaving = s.Written = true; continue; }
                    if (s.Client is { } c) await c.Send(new ReadOnlyMemory<byte>(m.Data, 0, m.Length), m.Text, ct);
                    // (a stream gives up on a viewer that says nothing: while the player is away the gateway speaks for them)
                    else if ((DateTime.UtcNow - pinged).TotalSeconds > 2) { pinged = DateTime.UtcNow; await game.Send(ping, true, ct); }
                }
            }
            catch (Exception) { }
        }

        static int FreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int p = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return p;
        }
    }
}
