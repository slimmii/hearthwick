// Engine-free checks of the stream and of playing streamed. `dotnet run -c Release` in this folder; tools/ci.sh runs it.
// Exit code 1 on any failure.
//   --sample   makes sample.bin anew (a few frames of the graphics card's encoder: what the decoder is tried on where there is none)
//   --connect=host:port [--seconds=40]   plays streamed at a real server, without a screen: what comes in, how late, how loud
//   --speed    1080p through the encoder and the decoder: how long each takes
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Hearthwick.Stream;

static class Program
{
    static int failed, passed;

    static void Check(bool ok, string what)
    {
        // (the gateway's tests run beside each other)
        lock (temp) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + what); } }
    }

    static string Root([System.Runtime.CompilerServices.CallerFilePath] string me = null) => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(me), "../.."));
    static string temp = "";

    static int Main(string[] args)
    {
        VideoLib.Folders.Add(Path.Combine(Root(), "Native/video/lib"));
        temp = Path.Combine(Path.GetTempPath(), "hearthwick-streamtest-" + Environment.ProcessId);
        Directory.CreateDirectory(temp);
        try
        {
            if (args.Contains("--sample")) { MakeSample(); return 0; }
            if (args.Contains("--speed")) { Speed(); return 0; }
            if (args.FirstOrDefault(a => a.StartsWith("--connect=")) is string to) { Connect(to[10..].Split(':'), args.FirstOrDefault(a => a.StartsWith("--seconds=")) is string n ? int.Parse(n[10..]) : 40); return 0; }
            Video();
            Files();
            Pace();
            Task.WhenAll(Gateway(), OwnWorld(), Link()).GetAwaiter().GetResult();
        }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + e); }
        finally { try { Directory.Delete(temp, true); } catch (Exception) { } }
        Console.WriteLine(failed == 0 ? $"ALL {passed} CHECKS PASSED" : $"{failed} FAILED, {passed} passed");
        return failed == 0 ? 0 : 1;
    }

    static async Task<bool> Until(Func<bool> f, double s = 8)
    {
        var w = Stopwatch.StartNew();
        while (w.Elapsed.TotalSeconds < s) { if (f()) return true; await Task.Delay(20); }
        return f();
    }

    // ---- pictures

    /// <summary>A picture with an edge that moves and flat colours to go by.</summary>
    static byte[] Draw(int w, int h, int n)
    {
        var b = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4;
                bool left = x < (w / 2 + n * 4) % w, top = y < h / 2;
                (b[i], b[i + 1], b[i + 2], b[i + 3]) = left ? top ? ((byte)200, (byte)40, (byte)40, (byte)255) : ((byte)40, (byte)180, (byte)60, (byte)255)
                    : top ? ((byte)50, (byte)70, (byte)210, (byte)255) : ((byte)235, (byte)225, (byte)200, (byte)255);
            }
        return b;
    }

    /// <summary>A pixel of a picture in RGB, as the player's screen makes it of the planes (Shaders/play_stream.gdshader).</summary>
    static (int R, int G, int B) Pixel(Picture p, int x, int y)
    {
        int cw = (p.Width + 1) / 2;
        double Y = p.Y[y * p.Width + x], U = p.U[y / 2 * cw + x / 2] - 128, V = p.V[y / 2 * cw + x / 2] - 128;
        if (!p.Full) { Y = (Y - 16) * 255 / 219; U *= 255.0 / 224; V *= 255.0 / 224; }
        double kr = p.Bt601 ? 0.299 : 0.2126, kb = p.Bt601 ? 0.114 : 0.0722, kg = 1 - kr - kb;
        double r = Y + 2 * (1 - kr) * V, b = Y + 2 * (1 - kb) * U, g = (Y - kr * r - kb * b) / kg;
        return ((int)Math.Round(r), (int)Math.Round(g), (int)Math.Round(b));
    }

    static bool Near((int R, int G, int B) a, int r, int g, int b, int off = 8) => Math.Abs(a.R - r) <= off && Math.Abs(a.G - g) <= off && Math.Abs(a.B - b) <= off;

    static List<byte[]> Encoded(int w, int h, int count, Func<int, bool> key, List<bool> keys = null)
    {
        var all = new List<byte[]>();
        using var e = new CardEncoder(w, h, 60, 8000, 600);
        e.ConfigReady += c => { lock (all) all.Insert(0, c); };
        e.Frame += (f, k, ms) => { lock (all) { all.Add(f); keys?.Add(k); } };
        for (int i = 0; i < count; i++)
        {
            if (key(i)) e.AskKey();
            while (!e.Write(Draw(w, h, i), i)) { if (!e.Running) return all; Thread.Sleep(1); }
            int want = i + 2;
            for (int t = 0; t < 2000; t++) { lock (all) if (all.Count >= want) break; Thread.Sleep(1); }
        }
        return all;
    }

    static string SamplePath => Path.Combine(Root(), "Tests/StreamTest/sample.bin");

    static void MakeSample()
    {
        var all = Encoded(320, 180, 4, i => false);
        using var f = new BinaryWriter(File.Create(SamplePath));
        foreach (var x in all) { f.Write(x.Length); f.Write(x); }
        Console.WriteLine($"{all.Count} parts, {all.Sum(x => x.Length)} bytes");
    }

    static List<byte[]> Sample()
    {
        var l = new List<byte[]>();
        using var f = new BinaryReader(File.OpenRead(SamplePath));
        while (f.BaseStream.Position < f.BaseStream.Length) l.Add(f.ReadBytes(f.ReadInt32()));
        return l;
    }

    static void Video()
    {
        // start codes of either length, parameter sets apart
        byte[] ab = { 0, 0, 0, 1, 0x67, 100, 0, 31, 9, 0, 0, 1, 0x68, 5, 6, 7, 0, 0, 0, 1, 0x65, 1, 2, 3, 0, 0, 1, 0x61, 9 };
        Check(Avc.Frame(ab).SequenceEqual(new byte[] { 0, 0, 0, 4, 0x65, 1, 2, 3, 0, 0, 0, 2, 0x61, 9 }), "a frame with lengths in place of start codes");
        var c = Avc.Config(ab);
        Check(c != null && c[1] == 100 && c[3] == 31 && c[7] == 5 && c.Length == 8 + 5 + 3 + 4 + 4, "the avcC record of the parameter sets");
        Check(Avc.Config(new byte[] { 0, 0, 1, 0x65, 1 }) == null, "no record without parameter sets");

        Check(VideoLib.Here, "the video library is here: " + VideoLib.Problem);
        if (!VideoLib.Here) return;
        var s = Sample();
        using (var d = new VideoDecoder(s[0]))
        {
            Check(d.Works, "the decoder opens");
            var p = new Picture();
            // (every frame a picture at once: none is held back)
            for (int i = 1; i < s.Count; i++)
            {
                int r = d.Send(s[i]);
                Check(r == 1 && d.Take(p) && p.Width == 320 && p.Height == 180, $"frame {i} is a picture at once ({r})");
                Check(Near(Pixel(p, 20, 20), 200, 40, 40) && Near(Pixel(p, 20, 160), 40, 180, 60) && Near(Pixel(p, 300, 20), 50, 70, 210) && Near(Pixel(p, 300, 160), 235, 225, 200),
                    $"frame {i} has the colours that went in ({Pixel(p, 20, 20)} {Pixel(p, 300, 160)})");
            }
            var junk = new byte[500];
            new Random(1).NextBytes(junk);
            Check(d.Send(junk) <= 0, "junk is no picture");
            Check(d.Send(s[1]) == 1, "and a keyframe after it is one");
        }
        using (var d = new VideoDecoder(new byte[] { 1, 2, 3 })) Check(!d.Works || d.Send(s[2]) <= 0, "a wrong configuration does no harm");

        if (!CardEncoder.Works()) { Console.WriteLine("(no graphics card that encodes here: the encoder is not tried)"); return; }
        var keys = new List<bool>();
        var made = Encoded(320, 180, 8, i => i == 5, keys);
        Check(made.Count == 9 && keys.Select((k, i) => (k, i)).Where(x => x.k).Select(x => x.i).SequenceEqual(new[] { 0, 5 }), "a keyframe at the start and when asked for: " + string.Join(",", keys));
        using (var d = new VideoDecoder(made[0]))
        {
            var p = new Picture();
            Check(d.Send(made[6]) == 1 && d.Take(p) && Near(Pixel(p, 20, 20), 200, 40, 40), "one can begin at any keyframe");
        }
    }

    static void Speed()
    {
        const int w = 1920, h = 1080, n = 240;
        var rnd = new Random(1);
        var noise = new byte[w * h * 4 + 4096 * 4];
        for (int y = 0; y < h; y++) for (int x = 0; x < w + 0; x++) { int i = (y * w + x) * 4; byte v = (byte)(128 + 60 * Math.Sin(x * 0.05) * Math.Cos(y * 0.07) + rnd.Next(24)); noise[i] = v; noise[i + 1] = (byte)(v / 2 + 60); noise[i + 2] = (byte)(255 - v); noise[i + 3] = 255; }
        var made = new List<(byte[] F, double Ms)>();
        byte[] config = null;
        var sw = Stopwatch.StartNew();
        using (var e = new CardEncoder(w, h, 60, 25000, 600))
        {
            e.ConfigReady += c => config = c;
            e.Frame += (f, k, ms) => { lock (made) made.Add((f, sw.Elapsed.TotalMilliseconds - ms)); };
            for (int i = 0; i < n; i++)
            {
                var px = new byte[w * h * 4];
                Array.Copy(noise, i % 512 * 4, px, 0, px.Length);
                e.Write(px, sw.Elapsed.TotalMilliseconds);
                Thread.Sleep(12);
            }
            Thread.Sleep(200);
        }
        var enc = made.Skip(10).Select(m => m.Ms).OrderBy(x => x).ToList();
        Console.WriteLine($"encoded {made.Count} of {n}: median {enc[enc.Count / 2]:0.0} ms, 99% {enc[enc.Count * 99 / 100]:0.0} ms, {made.Sum(m => m.F.Length) * 8.0 * 60 / made.Count / 1e6:0.0} Mbit/s");
        foreach (int threads in new[] { 1, 2, 4 })
        {
            using var d = new VideoDecoder(config, threads);
            var p = new Picture();
            var t = new List<double>();
            var cpu = Process.GetCurrentProcess().TotalProcessorTime;
            foreach (var (f, _) in made)
            {
                double a = sw.Elapsed.TotalMilliseconds;
                if (d.Send(f) == 1) d.Take(p);
                t.Add(sw.Elapsed.TotalMilliseconds - a);
            }
            cpu = Process.GetCurrentProcess().TotalProcessorTime - cpu;
            t.Sort();
            Console.WriteLine($"decoded on {threads} thread(s): median {t[t.Count / 2]:0.0} ms, 99% {t[t.Count * 99 / 100]:0.0} ms, {cpu.TotalMilliseconds / made.Count:0.0} ms of processor a frame");
        }
    }

    // ---- the player's own files

    static OwnFiles Player(string name, out string save)
    {
        string dir = Path.Combine(temp, name);
        Directory.CreateDirectory(dir);
        save = Path.Combine(dir, "save.json");
        return new OwnFiles(save, Path.Combine(dir, "streamed"), () => "{\"name\":\"New\"}");
    }

    static string Bag(int coins) => $"{{\"key\":\"abc\",\"coins\":{coins}}}";

    static void Files()
    {
        var own = Player("files", out string save);
        File.WriteAllText(save, "{\"player\":{\"appearance\":{\"name\":\"Fern\"}},\"day\":3}");
        File.WriteAllText(own.PathOf("bag"), Bag(10));
        string id = own.Id();
        Check(id.Length == 32 && own.Id() == id, "a computer calls itself the same every time");
        var all = own.All();
        Check(all.Count == 2 && all["bag"] == Bag(10) && all["look"].Contains("Fern"), "the bag and the look go along");

        string players = Path.Combine(temp, "players");
        var there = new PlayProfile(players, id);
        Check(!there.Begin(all) && there.Pending().Count == 0, "the first time theirs are taken");
        there.WriteSave();
        Check(JsonNode.Parse(File.ReadAllText(there.SavePath))["player"]["appearance"]["name"].ToString() == "Fern", "the game's save has their look");

        // played: a fuller bag and a friend, both told of, only the bag got home
        File.WriteAllText(there.PathOf("bag"), Bag(50));
        File.WriteAllText(there.PathOf("friends"), "{\"friends\":1}");
        Check(there.Pending().Select(p => p.Name).SequenceEqual(new[] { "bag", "friends" }), "what changed is to go home");
        there.Got("bag", own.Take("bag", Bag(50)));
        Check(there.Pending().Select(p => p.Name).SequenceEqual(new[] { "friends" }), "what got there is not sent again");
        Check(File.ReadAllText(own.PathOf("bag") + ".before-stream") == Bag(10), "the bag from before is kept beside it");

        // the line broke: the next time, the friends that waited come first
        there = new PlayProfile(players, id);
        Check(there.Begin(own.All()) && there.Pending().Single().Name == "friends" && PlayFiles.Read(there.PathOf("friends")).Contains("1"), "what waited stands when theirs did not change");
        there.Got("friends", own.Take("friends", there.Pending()[0].Text));
        Check(there.Pending().Count == 0 && File.Exists(own.PathOf("friends")), "and comes home");

        // written down, but the line broke before it could say so
        File.WriteAllText(there.PathOf("bag"), Bag(70));
        own.Take("bag", Bag(70));
        there = new PlayProfile(players, id);
        Check(there.Begin(own.All()) && there.Pending().Count == 0 && PlayFiles.Read(there.PathOf("bag")) == Bag(70), "what they have already is not taken for a change of theirs");

        // it waits, and they played without the stream meanwhile
        File.WriteAllText(there.PathOf("bag"), Bag(90));
        File.WriteAllText(own.PathOf("bag"), Bag(75));
        there = new PlayProfile(players, id);
        Check(!there.Begin(own.All()) && PlayFiles.Read(there.PathOf("bag")) == Bag(75), "their own newer bag wins");
        var aside = Directory.GetFiles(Path.Combine(there.Dir, "aside"), "bag.json", SearchOption.AllDirectories);
        Check(aside.Length == 1 && File.ReadAllText(aside[0]) == Bag(90), "and the one that waited is put aside, not thrown away");

        // half a file
        File.WriteAllText(there.PathOf("journal"), "{\"notes\":[1,2");
        Check(there.Pending().Count == 0, "a file that is still being written is let be");
        Check(own.Take("bag", "{\"coins\":") == null && File.ReadAllText(own.PathOf("bag")) == Bag(75), "half a bag is not taken home");
        Check(own.Take("../evil", "{}") == null, "no other files than those that travel");
        File.WriteAllText(own.PathOf("journal"), "{\"broken");
        bool threw = false;
        try { own.All(); } catch (IOException) { threw = true; }
        Check(threw, "with a journal that cannot be read one does not play: an empty one would come back");
        File.Delete(own.PathOf("journal"));

        // the look: changed while streamed it stays so, till the save's is another
        string blue = "{\"name\":\"Fern\",\"hat\":\"blue\"}";
        Check(own.Take("look", blue) == PlayFiles.Version(blue) && own.Look() == blue, "a new look stays");
        Check(there.Begin(own.All()) == false && there.Pending().Count == 0, "and is theirs");
        File.WriteAllText(save, "{\"player\":{\"appearance\":{\"name\":\"Moss\"}}}");
        Check(own.Look().Contains("Moss"), "until the save has another");

        var fresh = Player("fresh", out _);
        Check(fresh.All().Count == 1 && fresh.Look() == "{\"name\":\"New\"}", "who has no save is made a look, and keeps it");
        Check(new PlayProfile(players, fresh.Id()).Dir != there.Dir, "everybody has a folder of their own");
    }

    // ---- the gateway, with a make-believe game

    sealed class FakeGame : IPlayBody
    {
        public readonly PlayBodySpec Spec;
        public readonly StreamServer Stream = new();
        public readonly List<string> Heard = new();
        public volatile bool Dead, Cleared, Stubborn;
        readonly List<byte[]> sample = Sample();

        public FakeGame(PlayBodySpec s, int openIn = 300)
        {
            Spec = s;
            _ = Task.Run(async () =>
            {
                await Task.Delay(openIn);
                Stream.Start(IPAddress.Loopback, s.Port, false, s.Token, () => "");
                Stream.SetHello(320, 180, "avc1", sample[0]);
                int n = 0;
                while (!Dead)
                {
                    while (Stream.Inbox.TryDequeue(out var m))
                    {
                        lock (Heard) Heard.Add(m.Message);
                        if (m.Message.Contains("\"quit\"") && !Stubborn) { Write("bag", Bag(999)); Die(); return; }
                        if (m.Message.Contains("\"again\"")) { Stream.SetHello(320, 180, "avc1", sample[0]); n = 0; }
                        if (m.Message.Contains("\"echo\"")) Stream.BroadcastText("{\"type\":\"echo\"}");
                    }
                    Stream.Broadcast(sample[1 + n % 4], n % 4 == 0, Stream.NowMs);
                    n++;
                    await Task.Delay(16);
                }
            });
        }

        public void Write(string name, string text) => File.WriteAllText(Path.Combine(Spec.PlayerDir, $"save.{name}.json"), text);
        /// <summary>The player stops in the game's own menu: it says so, writes the last of it down, and takes a while to close.</summary>
        public void LeaveByMenu(string bag, int closing)
        {
            Stream.BroadcastText("{\"type\":\"bye\",\"why\":null}");
            Write("bag", bag);
            Stream.BroadcastText("{\"type\":\"written\"}");
            _ = Task.Run(async () => { await Task.Delay(20); Stream.Dispose(); await Task.Delay(closing); Dead = true; });
        }
        public void Die() { Dead = true; Stream.Dispose(); }
        public bool Alive => !Dead;
        public void Kill() => Die();
        public void Ended() => Cleared = true;
    }

    // a line that carries so much: what does not fit lies waiting
    static void Pace()
    {
        var p = new PlayPace();
        double room = 40000, waiting = 0, t = 0;
        double Run(double seconds)
        {
            double worst = 0;
            for (double end = t + seconds; t < end; t += 0.25)
            {
                double coming = Math.Min(room, p.Kbps + waiting * 4);
                // (what does not fit in the buffers is left out by the server)
                waiting = Math.Clamp(waiting + (p.Kbps - room) * 0.25, 0, 5000);
                double age = 40 + waiting / room * 1000;
                p.Step(t, age, 20000, coming);
                worst = Math.Max(worst, age);
            }
            return worst;
        }
        Run(60);
        Check(p.Kbps == 20000, "a line with room: what was chosen");
        room = 6000;
        Run(12);
        Check(p.Kbps <= 6000 && waiting < 1, $"a slow line: less is asked for ({p.Kbps} kbit/s)");
        double worst = Run(600);
        Check(worst < 700 && p.Kbps >= PlayPace.Least, $"it stays bearable ({worst:0} ms at worst)");
        room = 40000;
        Run(500);
        Check(p.Kbps == 20000, $"and with room again it is what was chosen ({p.Kbps})");
    }

    static void Connect(string[] to, int seconds)
    {
        using var c = new PlayConnection(to[0], int.Parse(to[1]), Player("listener", out _), () => new JsonObject { ["name"] = "Listener", ["lang"] = "en", ["width"] = 1920, ["height"] = 1080, ["kbps"] = 20000 });
        c.Start();
        long bytes = 0, samples = 0;
        int pictures = 0, rate = 0;
        double sum = 0, loudest = 0;
        for (int t = 1; t <= seconds * 10 && c.State != PlayState.Over; t++)
        {
            Thread.Sleep(100);
            while (c.Sound.TryDequeue(out var s))
            {
                rate = s.Rate; samples += s.Samples.Length / 2;
                foreach (var v in s.Samples) { sum += (double)v * v; loudest = Math.Max(loudest, Math.Abs((double)v)); }
            }
            while (c.Words.TryDequeue(out _)) { }
            if (t % 50 != 0) continue;
            Console.WriteLine($"{t / 10,3} s {c.State}: {(c.Pictures - pictures) / 5.0:0} pictures/s, {(c.Bytes - bytes) * 8 / 5e6:0.0} Mbit/s, {c.PictureAge:0} ms behind, sound {samples / 5.0 / Math.Max(1, rate):0.00} s a second at {rate} Hz, level {Math.Sqrt(sum / Math.Max(1, samples * 2)):0}, peak {loudest:0}");
            (pictures, bytes, samples, sum, loudest) = (c.Pictures, c.Bytes, 0, 0, 0);
        }
        c.Leave();
        for (int i = 0; i < 200 && c.State != PlayState.Over; i++) Thread.Sleep(50);
        Console.WriteLine($"over: {c.Why}, all home: {c.Home}");
    }

    // ---- one's own world: what the game there and the world here say to each other

    static async Task OwnWorld()
    {
        FakeGame game = null;
        using var gate = new PlayGateway(new PlayGatewayOptions
        {
            Port = 0, Bind = "127.0.0.1", Dir = Path.Combine(temp, "draws"), Keep = 2.5, QuitTime = 2, CloseTime = 4, StartTime = 4, Watch = 0.2,
            HasWorld = false, WorldProtocol = 23, StartBody = s => game = new FakeGame(s),
        });
        Check(gate.Start() == null, "a gateway without a world listens");
        var own = Player("owner", out string save);
        File.WriteAllText(save, "{\"player\":{\"appearance\":{\"name\":\"Fern\"}}}");

        // the world on the player's computer: it says everything back, with its own mark on it, once it is up
        using var world = PlayTunnelTest.Socket();
        int up = 0, heard = 0;
        var from = new HashSet<string>();
        _ = Task.Run(() =>
        {
            var b = new byte[65536];
            while (true)
                try
                {
                    EndPoint e = new IPEndPoint(IPAddress.Any, 0);
                    int n = world.ReceiveFrom(b, ref e);
                    Interlocked.Increment(ref heard);
                    lock (from) from.Add(e.ToString());
                    b[0]++;
                    world.SendTo(b, n, System.Net.Sockets.SocketFlags.None, e);
                }
                catch (ObjectDisposedException) { return; }
                catch (Exception) { if (!world.IsBound) return; }
        });
        PlayConnection Play(PlayWorld w) { var c = new PlayConnection("127.0.0.1", gate.Port, own, () => new JsonObject { ["name"] = "Fern" }, w, () => up) { Again = 6 }; c.Start(); return c; }

        var a = Play(null);
        Check(await Until(() => a.State == PlayState.Over) && a.Why == "noworld" && game == null, $"there is no world here to play in ({a.Why})");
        a = Play(new PlayWorld(7, "k1", 22));
        Check(await Until(() => a.State == PlayState.Over) && a.Why == "worldversion" && game == null, $"a world of another version is not drawn ({a.Why})");
        a = Play(new PlayWorld(7, "k1", 23));
        Check(await Until(() => a.State == PlayState.Playing && a.Seated) && game.Spec.World is { Seed: 7, Key: "k1", Port: > 0 }, $"their own world is drawn ({a.State} {a.Why})");

        using var body = PlayTunnelTest.Socket();
        body.ReceiveTimeout = 300;
        var way = new IPEndPoint(IPAddress.Loopback, game.Spec.World.Port);
        bool Echo(int size, byte mark)
        {
            var m = new byte[size];
            new Random(size).NextBytes(m);
            m[0] = mark;
            var b = new byte[65536];
            try { while (body.Available > 0) body.Receive(b); body.SendTo(m, way); int n = body.Receive(b); return n == size && b[0] == mark + 1 && b.AsSpan(1, n - 1).SequenceEqual(m.AsSpan(1)); }
            catch (System.Net.Sockets.SocketException) { return false; }
        }
        Check(!Echo(20, 1), "nobody answers while the world is not up");
        up = ((IPEndPoint)world.LocalEndPoint).Port;
        Check(await Until(() => Echo(20, 1)), "then it does");
        Check(Echo(1, 9) && Echo(1400, 5) && Echo(60000, 5), "packets of any size come over whole");
        var w = Stopwatch.StartNew();
        int ok = 0;
        for (int i = 0; i < 500; i++) if (Echo(300, (byte)(i % 200))) ok++;
        Check(ok == 500 && w.Elapsed.TotalMilliseconds / 500 < 5, $"quickly ({ok} of 500, {w.Elapsed.TotalMilliseconds / 500:0.00} ms there and back)");
        // (a stranger on the network does not get into it)
        using (var ws = new System.Net.WebSockets.ClientWebSocket())
        {
            await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{gate.Port}/play"), default);
            await ws.SendAsync(System.Text.Encoding.UTF8.GetBytes("{\"t\":\"tunnel\",\"token\":\"guess\"}"), System.Net.WebSockets.WebSocketMessageType.Text, true, default);
            int had = heard;
            try { await ws.SendAsync(new byte[] { 1, 2, 3 }, System.Net.WebSockets.WebSocketMessageType.Binary, true, default); } catch (Exception) { }
            await Task.Delay(200);
            Check(heard == had && Echo(50, 3), "a stranger does not get into the world, nor in the way");
        }

        // the line with the pictures breaks: the same game, the same way in, and the world has seen one guest all along
        var was = game;
        int seen = a.Pictures;
        a.Break();
        Check(await Until(() => a.State == PlayState.Playing && a.Pictures > seen + 3) && was == game && Echo(40, 7), "after a break it is the same game in the same world");
        lock (from) Check(from.Count == 1, $"the world saw one guest all along ({from.Count})");

        // the same player with a world started anew: the game that drew the old one is no use
        a.Dispose();
        a = Play(new PlayWorld(7, "k2", 23));
        Check(await Until(() => a.State == PlayState.Playing) && game != was && was.Dead && game.Spec.World.Key == "k2", $"a world started anew gets a new game ({a.State} {a.Why})");
        a.Leave();
        Check(await Until(() => a.State == PlayState.Over) && a.Why == "left" && a.Home && await Until(() => gate.Playing == null), "and one stops as always");
        world.Dispose();

        // a server of before this: it refuses, and puts nobody into its own world. (It looks at the number alone.)
        Check(PlayProtocol.OwnWorld != PlayProtocol.Version, "who wants their own world says so by the number");
    }

    /// <summary>The line between the screen and the world on one computer.</summary>
    static async Task Link()
    {
        using var k = new WorldKeeper();
        bool threw = false;
        try { _ = new WorldLeash(null); } catch (InvalidDataException) { threw = true; }
        Check(threw, "a world nobody started says so");
        // (somebody else on the computer at the door)
        using (var t = new System.Net.Sockets.TcpClient()) { t.Connect(IPAddress.Loopback, int.Parse(k.Env.Split(':')[0])); t.GetStream().Write("hello\n{\"port\":1}\n"u8); await Task.Delay(150); }
        Check(k.GamePort == 0 && !k.Gone, "a stranger is not taken for the world");
        var w = new WorldLeash(k.Env);
        Check(w.Key == k.Key, "the world knows its key");
        w.Ready(1234);
        Check(await Until(() => k.GamePort == 1234) && !w.Over && !k.Gone, "the world is ready");
        k.Quit();
        Check(await Until(() => w.Over), "the world is told to stop");
        var k2 = new WorldKeeper();
        var w2 = new WorldLeash(k2.Env);
        w2.Trouble("no room");
        Check(await Until(() => k2.Trouble == "no room"), "what is wrong is heard");
        k2.Dispose();
        Check(await Until(() => w2.Over), "the screen is gone: the world stops");
    }

    static class PlayTunnelTest
    {
        public static System.Net.Sockets.Socket Socket()
        {
            var s = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Dgram, System.Net.Sockets.ProtocolType.Udp);
            s.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            return s;
        }
    }

    static async Task Gateway()
    {
        FakeGame game = null;
        bool refuse = false;
        var log = new List<string>();
        using var gate = new PlayGateway(new PlayGatewayOptions
        {
            Port = 0, Bind = "127.0.0.1", Dir = Path.Combine(temp, "gate"), Keep = 2.5, QuitTime = 2, CloseTime = 4, StartTime = 4, Watch = 0.2, Log = m => { lock (log) log.Add(m); },
            StartBody = s => refuse ? throw new InvalidOperationException("no") : game = new FakeGame(s),
        });
        Check(gate.Start() == null && gate.Port > 0, "the gateway listens");

        PlayConnection Play(OwnFiles own, string name, double again = 6)
        {
            var c = new PlayConnection("127.0.0.1", gate.Port, own, () => new JsonObject { ["name"] = name, ["lang"] = "nl", ["width"] = 1281, ["height"] = 99999, ["kbps"] = 12000 }) { Again = again };
            c.Start();
            return c;
        }

        var fern = Player("fern", out string save);
        File.WriteAllText(save, "{\"player\":{\"appearance\":{\"name\":\"Fern\"}}}");
        File.WriteAllText(fern.PathOf("bag"), Bag(1));
        var a = Play(fern, "Fern");
        Check(await Until(() => a.State == PlayState.Playing && a.Pictures > 5), $"pictures come ({a.State} {a.Why})");
        Check(gate.Playing == "Fern" && game.Spec.Lang == "nl" && game.Spec.Width == 1280 && game.Spec.Height == PlayProtocol.MaxH, "the game is as they wished, within bounds");
        Check(File.ReadAllText(Path.Combine(game.Spec.PlayerDir, "save.bag.json")) == Bag(1), "it has their bag");
        var pic = a.Newest(null);
        Check(pic != null && pic.Width == 320 && Near(Pixel(pic, 20, 20), 200, 40, 40), "a picture is there to be shown");
        a.Say(new JsonObject { ["t"] = "echo" });
        Check(await Until(() => a.Words.TryDequeue(out var w) && (string)w["type"] == "echo"), "words go to the game and back");
        Check(await Until(() => a.RoundTrip < 200 && !double.IsNaN(a.PictureAge)), "the delay is known");

        // somebody else: taken
        var moss = Player("moss", out _);
        var b = Play(moss, "Moss");
        Check(await Until(() => b.State == PlayState.Over) && b.Why == "taken" && b.By == "Fern", $"the second hears who plays ({b.Why})");

        // files come home while one plays
        game.Write("bag", Bag(20));
        Check(await Until(() => File.ReadAllText(fern.PathOf("bag")) == Bag(20)), "the bag comes home while one plays");

        // the line breaks, and is made again: the same game
        var was = game;
        int seen = a.Pictures;
        a.Break();
        game.Write("bag", Bag(30));
        Check(await Until(() => a.State == PlayState.Playing && a.Pictures > seen + 5) && was == game && !game.Dead, "after a break one is back in the same game");
        Check(await Until(() => File.ReadAllText(fern.PathOf("bag")) == Bag(30)), "with what was written meanwhile");
        lock (game.Heard) Check(game.Heard.Any(h => h.Contains("\"release\"")) && game.Heard.Any(h => h.Contains("\"size\"")), "the keys were let go, the size is told again");

        // leaving: the last thing the game writes comes home as well
        a.Leave();
        Check(await Until(() => a.State == PlayState.Over) && a.Why == "left" && a.Home && File.ReadAllText(fern.PathOf("bag")) == Bag(999), $"leaving brings the last of it home ({a.Why}, {a.Home})");
        Check(game.Cleared && await Until(() => gate.Playing == null), "the seat is free again");

        // gone for good: the game is told to quit after a while, and what it wrote waits
        a = Play(fern, "Fern");
        Check(await Until(() => a.State == PlayState.Playing), "again");
        a.Dispose();
        Check(await Until(() => gate.Playing == null, 10) && game.Dead, "a player who does not come back frees the seat");
        File.WriteAllText(Path.Combine(game.Spec.PlayerDir, "save.journal.json"), "{\"late\":true}");
        a = Play(fern, "Fern");
        Check(await Until(() => File.Exists(fern.PathOf("journal")) && File.ReadAllText(fern.PathOf("journal")).Contains("late")), "what waited comes home first thing the next time");

        // the game breaks
        Check(await Until(() => a.State == PlayState.Playing), "it plays");
        game.Write("bag", Bag(40));
        game.Die();
        Check(await Until(() => a.State == PlayState.Over) && a.Why == "ended" && File.ReadAllText(fern.PathOf("bag")) == Bag(40), $"a game that breaks loses nothing ({a.Why})");

        // stopping in the game's own menu: nobody waits for a game that is only closing, and the next one starts when it is gone
        a = Play(fern, "Fern");
        Check(await Until(() => a.State == PlayState.Playing && game.Stream != null && !game.Dead), "it plays for the menu");
        was = game;
        var asked = System.Diagnostics.Stopwatch.StartNew();
        game.LeaveByMenu(Bag(55), 2000);
        Check(await Until(() => a.State == PlayState.Over) && a.Why == "left" && a.Home && asked.ElapsedMilliseconds < 1500 && File.ReadAllText(fern.PathOf("bag")) == Bag(55), $"stopping in the menu is over at once ({a.Why}, {a.Home}, {asked.ElapsedMilliseconds} ms)");
        Check(!was.Dead && gate.Playing == "Fern", "while the game still closes");
        a = Play(fern, "Fern");
        bool broke = false;
        Check(await Until(() => { broke |= a.State == PlayState.Broken; return a.State == PlayState.Playing; }) && game != was && was.Dead && !broke, "who plays again at once waits for that, and gets a new game");
        // ... and a line that breaks after the goodbye does not begin a new one
        was = game;
        game.Stream.BroadcastText("{\"type\":\"bye\",\"why\":null}");
        Check(await Until(() => a.Words.TryDequeue(out var w) && (string)w["type"] == "bye"), "the goodbye is heard");
        a.Break();
        Check(await Until(() => a.State == PlayState.Over), "it is over");
        was.Die();
        Check(await Until(() => gate.Playing == null) && game == was, "and no new game was started");

        // a game that will not quit
        a = Play(fern, "Fern");
        Check(await Until(() => a.State == PlayState.Playing), "it plays once more");
        game.Stubborn = true;
        a.Leave();
        Check(await Until(() => a.State == PlayState.Over, 8) && a.Why == "left" && game.Dead, "a game that does not quit is ended");

        // no game to be had
        await Until(() => gate.Playing == null);
        refuse = true;
        a = Play(fern, "Fern");
        Check(await Until(() => a.State == PlayState.Over) && a.Why == "failed" && gate.Playing == null, "no game: it says so, and the seat is free");
        refuse = false;

        // nobody there
        a = new PlayConnection("127.0.0.1", 1, fern, () => new JsonObject());
        a.Start();
        Check(await Until(() => a.State == PlayState.Over) && a.Why == "unreachable", "nobody at that address");

        // strangers at the door
        using (var http = new System.Net.Http.HttpClient())
            Check((int)(await http.GetAsync($"http://127.0.0.1:{gate.Port}/../../etc/passwd")).StatusCode == 404, "a browser is turned away");
        using (var ws = new System.Net.WebSockets.ClientWebSocket())
        {
            await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{gate.Port}/play"), default);
            await ws.SendAsync(new byte[] { 1, 2, 3 }, System.Net.WebSockets.WebSocketMessageType.Binary, true, default);
            bool closed = false;
            try { closed = (await ws.ReceiveAsync(new byte[100], new CancellationTokenSource(3000).Token)).MessageType == System.Net.WebSockets.WebSocketMessageType.Close; } catch (System.Net.WebSockets.WebSocketException) { closed = true; }
            Check(closed && gate.Playing == null, "who says nothing sensible is let go");
        }

        // the server stops while somebody plays
        a = Play(fern, "Fern", again: 1);
        Check(await Until(() => a.State == PlayState.Playing), "it plays a last time");
        await Task.Run(gate.Dispose);
        Check(game.Dead && await Until(() => a.State == PlayState.Over) && File.ReadAllText(fern.PathOf("bag")) == Bag(999), $"a server that stops sends everything home first ({a.Why})");
        if (failed > 0) Console.WriteLine(string.Join("\n", log));
    }
}
