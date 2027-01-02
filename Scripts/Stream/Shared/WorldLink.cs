// Between the screen one plays streamed on (PlayScreen) and one's own world that runs beside it without a window (OwnWorld.cs), on the same
// computer: a line of JSON each way at a time, over a connection on this computer alone. The world says "ready" and where it is joined, the screen
// says "quit"; and when the one is gone, however it went, the other knows by the line that ended: the world saves and stops. (No signals
// and no standard input: on Windows a game has neither.) Engine-free: Tests/StreamTest.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthwick.Stream
{
    /// <summary>The screen's end: made before the world is started, which is told Env in its environment.</summary>
    public sealed class WorldKeeper : IDisposable
    {
        public const string Variable = "HW_OWN_WORLD";
        readonly TcpListener listener = new(IPAddress.Loopback, 0);
        readonly CancellationTokenSource stop = new();
        StreamWriter to;
        bool quit;

        /// <summary>What proves to the world that somebody in it is its owner. Nobody is told but it and the server that draws.</summary>
        public readonly string Key = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
        public string Env { get; }
        /// <summary>Where the world is joined, on this computer (0: it is not up yet).</summary>
        public int GamePort => gamePort;
        volatile int gamePort;
        /// <summary>It was there and is gone.</summary>
        public bool Gone => gone;
        volatile bool gone;
        /// <summary>Why it could not begin, in its own words, or null.</summary>
        public string Trouble { get; private set; }

        public WorldKeeper()
        {
            listener.Start();
            Env = $"{((IPEndPoint)listener.LocalEndpoint).Port}:{Key}";
            _ = Task.Run(Listen);
        }

        async Task Listen()
        {
            try
            {
                while (true)
                {
                    using var tcp = await listener.AcceptTcpClientAsync(stop.Token);
                    using var r = new StreamReader(tcp.GetStream(), Encoding.UTF8);
                    using var soon = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                    soon.CancelAfter(5000);
                    string first;
                    try { first = await r.ReadLineAsync(soon.Token); } catch (Exception) when (!stop.IsCancellationRequested) { continue; }
                    if (first != Key) continue;
                    lock (listener) { to = new StreamWriter(tcp.GetStream(), new UTF8Encoding(false)) { AutoFlush = true }; if (quit) to.WriteLine("quit"); }
                    try
                    {
                        while (await r.ReadLineAsync(stop.Token) is { } line)
                        {
                            var o = StreamServer.TryParse(line) as JsonObject;
                            if ((string)o?["trouble"] is { } why) Trouble = why;
                            if ((int?)o?["port"] is { } p) gamePort = p;
                        }
                    }
                    catch (IOException) { }
                    gone = true;
                    return;
                }
            }
            catch (Exception) { }
        }

        /// <summary>The world is to save and stop.</summary>
        public void Quit()
        {
            lock (listener) { quit = true; try { to?.WriteLine("quit"); } catch (Exception) { } }
        }

        public void Dispose() { stop.Cancel(); try { listener.Stop(); } catch (Exception) { } }
    }

    /// <summary>The world's end.</summary>
    public sealed class WorldLeash
    {
        readonly StreamWriter to;
        /// <summary>The screen asks the world to stop, or is gone.</summary>
        public bool Over => over;
        volatile bool over;
        public string Key { get; }

        /// <summary>env: what the environment says (WorldKeeper.Env).</summary>
        public WorldLeash(string env)
        {
            string[] p = (env ?? "").Split(':');
            if (p.Length != 2 || !int.TryParse(p[0], out int port)) throw new InvalidDataException("nobody started this world");
            Key = p[1];
            var tcp = new TcpClient();
            tcp.Connect(IPAddress.Loopback, port);
            to = new StreamWriter(tcp.GetStream(), new UTF8Encoding(false)) { AutoFlush = true };
            to.WriteLine(Key);
            new Thread(() =>
            {
                try { using var r = new StreamReader(tcp.GetStream(), Encoding.UTF8); while (r.ReadLine() is { } line) if (line == "quit") break; }
                catch (Exception) { }
                over = true;
            }) { IsBackground = true, Name = "world-leash" }.Start();
        }

        public void Ready(int port) => Say(new JsonObject { ["port"] = port });
        public void Trouble(string why) => Say(new JsonObject { ["trouble"] = why });
        void Say(JsonObject o) { try { to.WriteLine(o.ToJsonString()); } catch (Exception) { } }
    }
}
