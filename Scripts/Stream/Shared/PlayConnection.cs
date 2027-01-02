// Play streamed, the player's side of the line (the screen is Stream/PlayScreen.cs): connects to a server's gateway (PlayGateway), sends along
// who one is and one's own files, and takes in what comes: the pictures (decoded on a thread of their own: Newest is the last
// one), the sound (Sound), the files that come home (written down by OwnFiles, and said so), and the words for the screen (Words).
// Where one's own world is to be drawn (world), what the game there and the world here say to each other goes over a connection beside this one (PlayTunnel).
// A connection that breaks is made again by itself, for as long as the server keeps the seat. Engine-free: Tests/StreamTest.
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthwick.Stream
{
    public enum PlayState { Connecting, Waiting, Playing, Broken, Over }

    public sealed class PlayConnection : IDisposable
    {
        /// <summary>How long a broken connection is tried again (s): the server keeps the seat for 60.</summary>
        public double Again = 55;

        readonly string host;
        readonly int port;
        readonly OwnFiles own;
        readonly Func<JsonObject> wishes;
        readonly PlayWorld world;
        readonly Func<int> worldPort;
        readonly CancellationTokenSource stop = new();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Channel<(string Text, bool Last)> toSend = new();
        volatile ClientWebSocket ws;

        public PlayState State { get; private set; } = PlayState.Connecting;
        /// <summary>Why it is over: taken (By plays), version, noworld, worldversion, failed, closing, unreachable, lost, files, video, left, ended.</summary>
        public string Why { get; private set; }
        public string By { get; private set; }
        /// <summary>At the end: all that is one's own is home. (False: some of it waits at the server, and comes home first thing next time.)</summary>
        public bool Home { get; private set; } = true;
        /// <summary>What the game says that the screen should know (JSON with a "type").</summary>
        public readonly ConcurrentQueue<JsonObject> Words = new();
        /// <summary>Sound: rate, samples (left and right in turn).</summary>
        public readonly ConcurrentQueue<(int Rate, short[] Samples)> Sound = new();

        /// <summary>There and back (ms), and from drawn there to decoded here.</summary>
        public double RoundTrip { get; private set; } = double.NaN;
        public double PictureAge { get; private set; } = double.NaN;
        /// <summary>How long things lie waiting on the line (ms). A slow line holds up the pictures and the answers alike; a game over there that is
        /// busy (it is still building its world) only the pictures, and that is not for want of room.</summary>
        public double Waiting => Math.Min(PictureAge, lastTrip);
        double lastTrip = double.NaN;
        public int Pictures => pictures;
        public long Bytes => bytes;
        int pictures;
        long bytes;
        double clockOffset = double.NaN, bestTrip = double.MaxValue;

        /// <summary>The server has given us its seat (and starts a game).</summary>
        public bool Seated => seated;
        volatile bool seated;

        /// <summary>wishes: what goes into the first message besides (name, size, language...), asked for at every new connection. world: one's own, to
        /// be drawn in place of the server's, and where it is joined on this computer (0: not up yet).</summary>
        public PlayConnection(string host, int port, OwnFiles own, Func<JsonObject> wishes, PlayWorld world = null, Func<int> worldPort = null)
        {
            this.host = host; this.port = port; this.own = own; this.wishes = wishes; this.world = world; this.worldPort = worldPort;
        }

        public void Start()
        {
            new Thread(Decode) { IsBackground = true, Name = "play-decode", Priority = ThreadPriority.AboveNormal }.Start();
            _ = Task.Run(Live);
        }

        double NowMs => clock.Elapsed.TotalMilliseconds;

        // ---- the line

        /// <summary>Says something to the game.</summary>
        public void Say(JsonObject m) => toSend.Put((m.ToJsonString(), false));

        /// <summary>Stops playing: the game there quits, what is one's own comes home, and then it is Over.</summary>
        public void Leave()
        {
            leaving = true;
            if (State is PlayState.Over) return;
            if (ws == null) { End("left", home: State == PlayState.Connecting); return; }
            Say(new JsonObject { ["t"] = "leave" });
            _ = Task.Delay(22000, stop.Token).ContinueWith(t => { if (!t.IsCanceled) End("lost", home: false); }, TaskScheduler.Default);
        }
        volatile bool leaving, closing;
        bool tunnelled;

        void End(string why, bool home = true)
        {
            lock (toSend)
            {
                if (State == PlayState.Over) return;
                Why = why; Home = home;
                State = PlayState.Over;
            }
            stop.Cancel();
            frames.CompleteAdding();
        }

        public void Dispose() { End("left", home: false); try { ws?.Abort(); } catch (Exception) { } }

        /// <summary>Breaks the line, as a network does (tests).</summary>
        public void Break() { try { ws?.Abort(); } catch (Exception) { } }

        async Task Live()
        {
            double brokenAt = double.NaN;
            bool seated = false;
            while (!stop.IsCancellationRequested)
            {
                JsonObject first;
                try
                {
                    first = wishes();
                    first["t"] = "play"; first["proto"] = world == null ? PlayProtocol.Version : PlayProtocol.OwnWorld; first["id"] = own.Id();
                    if (world != null) first["world"] = new JsonObject { ["seed"] = world.Seed, ["key"] = world.Key, ["protocol"] = world.Protocol };
                    var files = new JsonObject();
                    // (read anew each time: what came home since is part of it)
                    foreach (var (n, t) in own.All()) files[n] = t;
                    first["files"] = files;
                }
                catch (Exception e) { Console.Error.WriteLine("[play] " + e.Message); End("files", home: !seated); return; }
                bool met = await Once(first);
                seated |= met;
                if (stop.IsCancellationRequested) return;
                if (!seated) { End("unreachable"); return; }
                if (leaving) { End("lost", home: false); return; }
                if (met || double.IsNaN(brokenAt)) brokenAt = NowMs;
                if (!closing) State = PlayState.Broken;
                if (NowMs - brokenAt > Again * 1000) { End("lost", home: false); return; }
                try { await Task.Delay(700, stop.Token); } catch (Exception) { return; }
            }
        }

        /// <summary>One connection from its beginning to its end. True: the server gave one a seat.</summary>
        async Task<bool> Once(JsonObject first)
        {
            bool seat = false;
            using var w = new ClientWebSocket();
            using var over = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
            try
            {
                await PlayProtocol.Connect(w, host, port, stop.Token);
                await w.SendAsync(Encoding.UTF8.GetBytes(first.ToJsonString()), WebSocketMessageType.Text, true, over.Token);
                toSend.Clear();
                ws = w;
                var sending = Task.Run(() => SendAll(w, over.Token));
                var b = new PlayProtocol.Buffer();
                while (true)
                {
                    using var quiet = CancellationTokenSource.CreateLinkedTokenSource(over.Token);
                    quiet.CancelAfter(15000);
                    if (await PlayProtocol.Receive(w, b, 32 << 20, quiet.Token) is not { } m) break;
                    Interlocked.Add(ref bytes, m.Length);
                    if (!m.Text) Binary(m.Data.AsSpan(0, m.Length));
                    else if (StreamServer.TryParse(Encoding.UTF8.GetString(m.Data, 0, m.Length)) is JsonObject o) seat |= Word(o);
                }
            }
            catch (Exception) { }
            finally { ws = null; over.Cancel(); }
            return seat;
        }

        async Task SendAll(ClientWebSocket w, CancellationToken ct)
        {
            try
            {
                double pinged = -1e9;
                while (!ct.IsCancellationRequested)
                {
                    if (NowMs - pinged > 1000)
                    {
                        pinged = NowMs;
                        toSend.Put((new JsonObject { ["t"] = "ping", ["c"] = NowMs }.ToJsonString(), false));
                    }
                    if (!await toSend.Wait(200, ct)) continue;
                    while (toSend.Take(out var m)) await w.SendAsync(Encoding.UTF8.GetBytes(m.Text), WebSocketMessageType.Text, true, ct);
                }
            }
            catch (Exception) { }
        }

        bool Word(JsonObject o)
        {
            switch ((string)o["type"])
            {
                case "no":
                    // (a game of one's own that is still closing: in a moment there is room)
                    By = (string)o["by"];
                    if ((string)o["why"] == "closing") { closing = true; State = PlayState.Waiting; return true; }
                    End((string)o["why"] ?? "failed");
                    return false;
                case "seat":
                    closing = false; State = PlayState.Waiting; seated = true;
                    if ((string)o["tunnel"] is { } way && worldPort != null && !tunnelled) { tunnelled = true; _ = Task.Run(() => PlayTunnel.PlayerEnd(host, port, way, worldPort, stop.Token)); }
                    return true;
                case "wait": return true;
                case "pong":
                {
                    double c = (double?)o["c"] ?? -1, s = (double?)o["s"] ?? 0;
                    if (c < 0) return true;
                    double trip = NowMs - c;
                    lastTrip = trip;
                    RoundTrip = double.IsNaN(RoundTrip) ? trip : RoundTrip * 0.8 + trip * 0.2;
                    // (the quickest round says best how the two clocks lie; it is forgotten slowly, clocks drift)
                    bestTrip *= 1.02;
                    if (trip <= bestTrip) { bestTrip = trip; clockOffset = s + trip / 2 - NowMs; }
                    return true;
                }
                case "hello":
                    frames.TryAddSafe((Convert.FromBase64String((string)o["description"]), true));
                    return true;
                case "file":
                {
                    string name = (string)o["name"], text = (string)o["text"];
                    if (own.Take(name, text) is string v) Say(new JsonObject { ["t"] = "got", ["name"] = name, ["version"] = v });
                    else Console.Error.WriteLine($"[play] could not write down {name}");
                    return true;
                }
                case "over":
                    End((string)o["why"] ?? "left", (bool?)o["home"] ?? false);
                    return true;
                case "bye": leaving = true; Words.Enqueue(o); return true;   // (it was closed there: a line that breaks now is not to begin a new one)
                default: Words.Enqueue(o); return true;
            }
        }

        void Binary(ReadOnlySpan<byte> m)
        {
            if (m.Length < 5) return;
            if (m[0] == 0x81)
            {
                // sound, left and right in turn
                if (Sound.Count > 100) return;
                var s = new short[(m.Length - 5) / 2];
                System.Runtime.InteropServices.MemoryMarshal.Cast<byte, short>(m.Slice(5, s.Length * 2)).CopyTo(s);
                Sound.Enqueue(((int)BitConverter.ToUInt32(m.Slice(1, 4)), s));
            }
            else if (m[0] <= 1 && m.Length > 9) frames.TryAddSafe((m.ToArray(), false));
        }

        // ---- the pictures

        readonly BlockingCollection<(byte[] Data, bool Config)> frames = new();
        readonly object swap = new();
        Picture fresh = new(), spare = new();
        bool isFresh;

        /// <summary>The newest picture that was not shown yet, or null; the one shown before comes back in its place.</summary>
        public Picture Newest(Picture shown)
        {
            lock (swap)
            {
                if (!isFresh) return null;
                isFresh = false;
                var p = fresh;
                fresh = shown ?? new Picture();
                return p;
            }
        }

        void Decode()
        {
            VideoDecoder d = null;
            bool key = false;
            try
            {
                foreach (var (data, config) in frames.GetConsumingEnumerable())
                {
                    if (config)
                    {
                        d?.Dispose();
                        d = new VideoDecoder(data, Math.Clamp(Environment.ProcessorCount / 2, 1, 4));
                        key = false;
                        if (!d.Works) { Console.Error.WriteLine("[play] " + (VideoLib.Problem ?? "the stream's video cannot be decoded")); End("video", home: false); return; }
                        continue;
                    }
                    if (d == null || (!key && data[0] != 1)) continue;
                    key = true;
                    int r = d.Send(data.AsSpan(9));
                    if (r <= 0) { if (r < 0) { key = false; Say(new JsonObject { ["t"] = "again" }); } continue; }
                    // (behind: only the newest of them is copied)
                    if (frames.Count > 2) continue;
                    if (!d.Take(spare)) continue;
                    spare.DrawnMs = BitConverter.ToDouble(data, 1);
                    lock (swap) { (fresh, spare) = (spare, fresh); isFresh = true; }
                    pictures++;
                    if (!double.IsNaN(clockOffset) && spare != null)
                    {
                        double age = NowMs + clockOffset - BitConverter.ToDouble(data, 1);
                        PictureAge = double.IsNaN(PictureAge) ? age : PictureAge * 0.95 + age * 0.05;
                    }
                    if (State is PlayState.Waiting or PlayState.Broken or PlayState.Connecting) State = PlayState.Playing;
                }
            }
            catch (Exception e) { Console.Error.WriteLine("[play] pictures: " + e.Message); }
            finally { d?.Dispose(); }
        }

        /// <summary>What waits to be said.</summary>
        sealed class Channel<T>
        {
            readonly ConcurrentQueue<T> q = new();
            readonly SemaphoreSlim any = new(0);
            public void Put(T t) { q.Enqueue(t); any.Release(); }
            public bool Take(out T t) => q.TryDequeue(out t);
            public Task<bool> Wait(int ms, CancellationToken ct) => any.WaitAsync(ms, ct);
            public void Clear() { while (q.TryDequeue(out _)) { } }
        }
    }

    static class Adding
    {
        public static void TryAddSafe<T>(this BlockingCollection<T> c, T t) { try { c.Add(t); } catch (InvalidOperationException) { } }
    }
}
