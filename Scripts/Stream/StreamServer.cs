// (docs/streaming.md): the stream's web server. One TCP listener, plain HTTP or HTTPS with a self-signed
// certificate made at start (browsers only give WebCodecs to secure pages: https, or http on localhost):
//   * GET /            the viewer page (Hearthwick.Stream viewer.html);
//   * GET /ws          a WebSocket: the server sends "hello" (size, codec, avcC) and the encoded frames as binary messages
//                      ([flags: 1 = keyframe][capture time, ms, float64 LE][AVCC frame]), answers "ping" with "pong" (the
//                      viewer's clock offset and round trip), and queues every other text message (input, stats) in Inbox;
//   * a token (optional): ?token=... on both, else 403.
// Each client has its own send queue (one sender task, so text and binary never interleave). A client more than 8 frames
// behind drops frames until the next keyframe (every 2 s), so a slow link catches up instead of lagging further, without
// disturbing the others; only a new client asks for a keyframe at once (KeyframeWanted: the encoder restarts). A client
// that sent nothing for 20 s (the page pings every second) is dropped. Engine-free (System.Net), so it is tested without
// Godot.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Hearthwick.Stream
{
    public sealed class StreamServer : IDisposable
    {
        public sealed class Client
        {
            public readonly int Id;
            public readonly WebSocket Socket;
            public readonly string Address;
            internal readonly Channel<(byte[] Data, bool Binary, bool Key)> Queue = Channel.CreateUnbounded<(byte[], bool, bool)>();
            internal int Pending;
            internal bool WaitingForKey = true, Behind;
            internal double LastSeenMs;
            public int Sent, Skipped;

            internal Client(int id, WebSocket socket, string address) { Id = id; Socket = socket; Address = address; }
        }

        public readonly ConcurrentQueue<(int Client, string Message)> Inbox = new();
        /// <summary>A client joined (it needs the configuration and a keyframe).</summary>
        public event Action KeyframeWanted;
        /// <summary>A client that had fallen behind has caught up and waits for a keyframe (the graphics card's encoder makes one at once; the
        /// other has one every 2 s).</summary>
        public event Action CaughtUp;
        public event Action<Client> Joined, Left;
        /// <summary>How much may lie in the connection itself, unseen by the count of frames behind (bytes; 0: as the system has it).</summary>
        public int SendBuffer;
        public int ClientCount { get { lock (clients) return clients.Count; } }
        public bool Tls => certificate != null;
        public int Port { get; private set; }

        readonly List<Client> clients = new();
        readonly Stopwatch clock = Stopwatch.StartNew();
        TcpListener listener;
        X509Certificate2 certificate;
        string token;
        Func<string> page;
        CancellationTokenSource stop;
        int nextId;
        byte[] hello;

        /// <summary>The server's clock (ms), the capture times' clock.</summary>
        public double NowMs => clock.Elapsed.TotalMilliseconds;

        /// <summary>page: the viewer page, read for every request (an edited page needs only a reload).</summary>
        public void Start(IPAddress bind, int port, bool tls, string token, Func<string> page)
        {
            this.token = string.IsNullOrEmpty(token) ? null : token;
            this.page = page;
            if (tls) certificate = SelfSigned();
            listener = new TcpListener(bind, port);
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            stop = new CancellationTokenSource();
            _ = AcceptLoop(stop.Token);
        }

        public void Dispose()
        {
            stop?.Cancel();
            try { listener?.Stop(); } catch (Exception) { }
            lock (clients)
            {
                foreach (var c in clients) { c.Queue.Writer.TryComplete(); try { c.Socket.Abort(); } catch (Exception) { } }
                clients.Clear();
            }
        }

        /// <summary>The stream's format, sent to every client now and to every new one first.</summary>
        public void SetHello(int width, int height, string codec, byte[] avcc)
        {
            var o = new JsonObject
            {
                ["type"] = "hello", ["width"] = width, ["height"] = height, ["codec"] = codec,
                ["description"] = Convert.ToBase64String(avcc), ["server"] = NowMs,
            };
            hello = Encoding.UTF8.GetBytes(o.ToJsonString());
            lock (clients)
                foreach (var c in clients) { c.WaitingForKey = true; c.Queue.Writer.TryWrite((hello, false, false)); }
        }

        /// <summary>An encoded frame to every client (keyframe: a client waiting for one starts with it).</summary>
        public void Broadcast(byte[] avccFrame, bool key, double captureMs)
        {
            var msg = new byte[avccFrame.Length + 9];
            msg[0] = (byte)(key ? 1 : 0);
            BitConverter.TryWriteBytes(msg.AsSpan(1, 8), double.IsNaN(captureMs) ? -1.0 : captureMs);
            avccFrame.CopyTo(msg, 9);
            bool caughtUp = false;
            lock (clients)
            {
                double now = NowMs;
                foreach (var c in clients)
                {
                    // a viewer silent for 20 s (it pings every second): a closed or sleeping tab whose connection a proxy kept
                    // open; dropped, so it neither fills its queue nor counts as a viewer
                    if (now - Volatile.Read(ref c.LastSeenMs) > 20000) { try { c.Socket.Abort(); } catch (Exception) { } continue; }
                    if (c.WaitingForKey && !key)
                    {
                        c.Skipped++;
                        if (c.Behind && Volatile.Read(ref c.Pending) <= 1) { c.Behind = false; caughtUp = true; }
                        continue;
                    }
                    // more than 8 frames behind: this viewer skips to the next keyframe (the others are not disturbed)
                    if (Volatile.Read(ref c.Pending) > 8 && !key) { c.WaitingForKey = c.Behind = true; c.Skipped++; continue; }
                    c.WaitingForKey = c.Behind = false;
                    Interlocked.Increment(ref c.Pending);
                    c.Queue.Writer.TryWrite((msg, true, key));
                }
            }
            if (caughtUp) CaughtUp?.Invoke();
        }

        /// <summary>a chunk of the app's sound, [0x80][rate, uint32 LE]
        /// [mono int16 LE samples], to every client that keeps up (one more than 8 video frames behind gets none).</summary>
        public void BroadcastAudio(byte[] msg)
        {
            lock (clients)
                foreach (var c in clients)
                    if (!c.WaitingForKey && Volatile.Read(ref c.Pending) <= 8) c.Queue.Writer.TryWrite((msg, true, false));
        }

        /// <summary>A text message to every client (the pointer-lock state).</summary>
        public void BroadcastText(string json)
        {
            var data = Encoding.UTF8.GetBytes(json);
            lock (clients)
                foreach (var c in clients) c.Queue.Writer.TryWrite((data, false, false));
        }

        public void SendText(int clientId, string json)
        {
            lock (clients)
                foreach (var c in clients)
                    if (c.Id == clientId) c.Queue.Writer.TryWrite((Encoding.UTF8.GetBytes(json), false, false));
        }

        // ---- connections ----

        async Task AcceptLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                TcpClient tcp;
                try { tcp = await listener.AcceptTcpClientAsync(ct); }
                catch (Exception) { return; }
                _ = Task.Run(() => Handle(tcp, ct));
            }
        }

        async Task Handle(TcpClient tcp, CancellationToken ct)
        {
            tcp.NoDelay = true;
            if (SendBuffer > 0) tcp.SendBufferSize = SendBuffer;
            string address = (tcp.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "?";
            System.IO.Stream s = tcp.GetStream();
            try
            {
                if (certificate != null)
                {
                    var ssl = new SslStream(s, false);
                    await ssl.AuthenticateAsServerAsync(certificate, false, false);
                    s = ssl;
                }
                var (method, target, headers) = await ReadRequest(s, ct);
                if (method == null) { tcp.Close(); return; }
                string path = target.Split('?')[0];
                string query = target.Contains('?') ? target[(target.IndexOf('?') + 1)..] : "";
                bool authorized = token == null || QueryValue(query, "token") == token;
                if (path == "/ws" && headers.TryGetValue("upgrade", out var up) && up.Equals("websocket", StringComparison.OrdinalIgnoreCase))
                {
                    if (!authorized) { await Respond(s, 403, "text/plain", "forbidden"); tcp.Close(); return; }
                    var ws = await Upgrade(s, headers);
                    await Serve(new Client(Interlocked.Increment(ref nextId), ws, address), ct);
                }
                else if (path == "/" || path == "/index.html")
                {
                    if (!authorized) await Respond(s, 403, "text/plain", "forbidden: add ?token=...");
                    else await Respond(s, 200, "text/html; charset=utf-8", page?.Invoke() ?? "no viewer page");
                }
                else await Respond(s, 404, "text/plain", "not found");
            }
            catch (Exception e) when (e is IOException or System.Security.Authentication.AuthenticationException or SocketException or WebSocketException or OperationCanceledException) { }
            catch (Exception e) { Console.Error.WriteLine("[stream] connection: " + e.Message); }
            finally { try { tcp.Close(); } catch (Exception) { } }
        }

        async Task Serve(Client c, CancellationToken ct)
        {
            c.LastSeenMs = NowMs;
            lock (clients) clients.Add(c);
            if (hello != null) c.Queue.Writer.TryWrite((hello, false, false));
            Joined?.Invoke(c);
            KeyframeWanted?.Invoke();
            var sender = Task.Run(async () =>
            {
                try
                {
                    await foreach (var (data, binary, _) in c.Queue.Reader.ReadAllAsync(ct))
                    {
                        await c.Socket.SendAsync(data, binary ? WebSocketMessageType.Binary : WebSocketMessageType.Text, true, ct);
                        if (binary && (data[0] & 0x80) == 0) { Interlocked.Decrement(ref c.Pending); c.Sent++; }
                    }
                }
                catch (Exception) { }
            });
            var buffer = new byte[64 * 1024];
            var text = new MemoryStream();
            try
            {
                while (c.Socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    var r = await c.Socket.ReceiveAsync(buffer, ct);
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    Volatile.Write(ref c.LastSeenMs, NowMs);
                    text.Write(buffer, 0, r.Count);
                    if (!r.EndOfMessage) continue;
                    string msg = Encoding.UTF8.GetString(text.GetBuffer(), 0, (int)text.Length);
                    text.SetLength(0);
                    if (r.MessageType != WebSocketMessageType.Text) continue;
                    if (msg.Contains("\"ping\"", StringComparison.Ordinal) && TryParse(msg) is { } ping && (string)ping["t"] == "ping")
                    {
                        // the viewer's clock: {"t":"ping","c":<client ms>} -> {"type":"pong","c":..,"s":<server ms>}
                        double clientMs = (double?)ping["c"] ?? 0;
                        c.Queue.Writer.TryWrite((Encoding.UTF8.GetBytes($"{{\"type\":\"pong\",\"c\":{clientMs.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"s\":{NowMs.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}"), false, false));
                        continue;
                    }
                    Inbox.Enqueue((c.Id, msg));
                }
            }
            catch (Exception) { }
            finally
            {
                lock (clients) clients.Remove(c);
                c.Queue.Writer.TryComplete();
                try { c.Socket.Abort(); } catch (Exception) { }
                Left?.Invoke(c);
            }
            await sender;
        }

        /// <summary>Answers a browser's or a game's wish for a WebSocket.</summary>
        internal static async Task<WebSocket> Upgrade(System.IO.Stream s, Dictionary<string, string> headers)
        {
            string accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(headers.GetValueOrDefault("sec-websocket-key") + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
            await WriteAscii(s, "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n");
            return WebSocket.CreateFromStream(s, new WebSocketCreationOptions { IsServer = true, KeepAliveInterval = TimeSpan.FromSeconds(20) });
        }

        internal static JsonNode TryParse(string json)
        {
            try { return JsonNode.Parse(json); } catch (Exception) { return null; }
        }

        internal static async Task<(string Method, string Target, Dictionary<string, string> Headers)> ReadRequest(System.IO.Stream s, CancellationToken ct)
        {
            var buf = new List<byte>(1024);
            var one = new byte[1];
            while (buf.Count < 16384)
            {
                int n = await s.ReadAsync(one, ct);
                if (n <= 0) return (null, null, null);
                buf.Add(one[0]);
                int k = buf.Count;
                if (k >= 4 && buf[k - 4] == '\r' && buf[k - 3] == '\n' && buf[k - 2] == '\r' && buf[k - 1] == '\n') break;
            }
            var lines = Encoding.ASCII.GetString(buf.ToArray()).Split("\r\n");
            var first = lines[0].Split(' ');
            if (first.Length < 2) return (null, null, null);
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in lines.Skip(1))
            {
                int colon = line.IndexOf(':');
                if (colon > 0) headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
            }
            return (first[0], first[1], headers);
        }

        internal static async Task Respond(System.IO.Stream s, int status, string type, string body)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            string reason = status switch { 200 => "OK", 403 => "Forbidden", _ => "Not Found" };
            await WriteAscii(s, $"HTTP/1.1 {status} {reason}\r\nContent-Type: {type}\r\nContent-Length: {bytes.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
            await s.WriteAsync(bytes);
            await s.FlushAsync();
        }

        static async Task WriteAscii(System.IO.Stream s, string text)
        {
            await s.WriteAsync(Encoding.ASCII.GetBytes(text));
            await s.FlushAsync();
        }

        static string QueryValue(string query, string key)
        {
            foreach (var part in query.Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0 && part[..eq] == key) return Uri.UnescapeDataString(part[(eq + 1)..]);
            }
            return null;
        }

        // A self-signed certificate for this machine's name (the browser asks once to accept it).
        static X509Certificate2 SelfSigned()
        {
            using var rsa = RSA.Create(2048);
            var req = new CertificateRequest("CN=Hearthwick stream", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var san = new SubjectAlternativeNameBuilder();
            san.AddDnsName("localhost");
            san.AddDnsName(Dns.GetHostName());
            san.AddIpAddress(IPAddress.Loopback);
            req.CertificateExtensions.Add(san.Build());
            using var cert = req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(1));
            return new X509Certificate2(cert.Export(X509ContentType.Pfx));
        }
    }
}
