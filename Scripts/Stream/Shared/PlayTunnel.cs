// Play streamed in one's own world: the world runs on the player's computer (Stream/OwnWorld.cs), the game that draws it on the server's
// machine, and that game joins the world as any guest joins a host: over UDP. Nothing on the player's computer is open to the
// network for it. The player's side makes a second connection to the gateway (beside the one with the pictures, which would hold it up), and the
// game's packets go through that, each a message:
//   the game that draws ──UDP──► GatewayEnd (a port on the server's machine alone) ══WebSocket══ PlayerEnd ──UDP──► the world's own port
// What gets lost or is late is the game's affair, as on any network (LiteNetLib). Breaks it, it is made again with the same two ports, so the
// game and the world do not notice but for the pause (NetInfo.Patience: how long they wait for each other). Engine-free: Tests/StreamTest.
using System;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace Hearthwick.Stream
{
    /// <summary>A world of the player's own that is to be drawn: its seed (the game that draws it builds the same), what proves that a player
    /// in it is its owner (OwnWorld), which games can join it (NetInfo.ProtocolVersion), and the port it is joined at where the game runs.</summary>
    public sealed record PlayWorld(int Seed, string Key, int Protocol, int Port = 0);

    static class PlayTunnel
    {
        const int Largest = 65536;

        /// <summary>A UDP socket on this computer alone.</summary>
        internal static Socket Udp(int port = 0)
        {
            var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ReceiveBufferSize = 2 << 20, SendBufferSize = 2 << 20 };
            // (Windows tells a socket that nobody was there for its last packet by breaking its next receive: SIO_UDP_CONNRESET off)
            if (OperatingSystem.IsWindows()) try { s.IOControl(unchecked((int)0x9800000C), new byte[] { 0, 0, 0, 0 }, null); } catch (Exception) { }
            s.Bind(new IPEndPoint(IPAddress.Loopback, port));
            return s;
        }

        /// <summary>Carries packets both ways till the connection ends. to: where the ones that come are handed over (null: nobody is there yet); from: who
        /// sent one.</summary>
        internal static async Task Carry(WebSocket ws, Socket udp, Func<IPEndPoint> to, Action<IPEndPoint> from, bool pings, CancellationToken ct)
        {
            using var over = CancellationTokenSource.CreateLinkedTokenSource(ct);
            using var one = new SemaphoreSlim(1, 1);
            async Task Send(ReadOnlyMemory<byte> m, bool text)
            {
                await one.WaitAsync(over.Token);
                try { await ws.SendAsync(m, text ? WebSocketMessageType.Text : WebSocketMessageType.Binary, true, over.Token); }
                finally { one.Release(); }
            }
            var ping = Encoding.ASCII.GetBytes("{\"t\":\"ping\"}");
            async Task Out()
            {
                var b = new byte[Largest];
                var any = new IPEndPoint(IPAddress.Any, 0);
                while (true)
                {
                    SocketReceiveFromResult r;
                    try { r = await udp.ReceiveFromAsync(b.AsMemory(), SocketFlags.None, any, over.Token); }
                    catch (SocketException) { await Task.Delay(5, over.Token); continue; }   // (nobody was at the other end for the last one)
                    from?.Invoke((IPEndPoint)r.RemoteEndPoint);
                    await Send(b.AsMemory(0, r.ReceivedBytes), false);
                }
            }
            async Task In()
            {
                var b = new PlayProtocol.Buffer();
                while (true)
                {
                    using var quiet = CancellationTokenSource.CreateLinkedTokenSource(over.Token);
                    quiet.CancelAfter(12000);
                    if (await PlayProtocol.Receive(ws, b, Largest, quiet.Token) is not { } m) return;
                    if (m.Text) { if (!pings) await Send(ping, true); continue; }   // (the one side asks now and then whether the other is there)
                    if (to() is { } there)
                        try { await udp.SendToAsync(m.Data.AsMemory(0, m.Length), SocketFlags.None, there, over.Token); } catch (SocketException) { }
                }
            }
            async Task Ask() { while (true) { await Send(ping, true); await Task.Delay(3000, over.Token); } }
            try { await Task.WhenAny(Run(Out), Run(In), pings ? Run(Ask) : Task.Delay(-1, over.Token)); }
            finally { over.Cancel(); }

            static async Task Run(Func<Task> f) { try { await f(); } catch (Exception e) when (e is OperationCanceledException or WebSocketException or ObjectDisposedException or System.IO.IOException or System.IO.InvalidDataException or InvalidOperationException) { } }
        }

        // ---- the server's side

        /// <summary>The end at the gateway: the port the game that draws joins, in place of the world's.</summary>
        internal sealed class GatewayEnd : IDisposable
        {
            readonly Socket udp = Udp();
            readonly CancellationTokenSource stop = new();
            volatile IPEndPoint game;
            CancellationTokenSource now;
            readonly SemaphoreSlim one = new(1, 1);
            public readonly string Token = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
            public int Port => ((IPEndPoint)udp.LocalEndPoint).Port;

            /// <summary>The player's connection for it: one at a time, the newest.</summary>
            public async Task Carry(WebSocket ws, CancellationToken ct)
            {
                CancellationTokenSource mine;
                try { mine = CancellationTokenSource.CreateLinkedTokenSource(ct, stop.Token); } catch (ObjectDisposedException) { return; }
                Interlocked.Exchange(ref now, mine)?.Cancel();
                try
                {
                    await one.WaitAsync(mine.Token);
                    try { await PlayTunnel.Carry(ws, udp, () => game, f => game = f, pings: false, mine.Token); }
                    finally { one.Release(); }
                }
                catch (OperationCanceledException) { }
            }

            public void Dispose() { stop.Cancel(); udp.Dispose(); }
        }

        // ---- the player's side

        /// <summary>The end at the player's: to the world on this computer, as long as they play (ct).</summary>
        internal static async Task PlayerEnd(string host, int port, string token, Func<int> world, CancellationToken ct)
        {
            using var udp = Udp();
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    using var ws = new ClientWebSocket();
                    await PlayProtocol.Connect(ws, host, port, ct);
                    await ws.SendAsync(Encoding.UTF8.GetBytes(new JsonObject { ["t"] = "tunnel", ["token"] = token }.ToJsonString()), WebSocketMessageType.Text, true, ct);
                    await Carry(ws, udp, () => world() is > 0 and var p ? new IPEndPoint(IPAddress.Loopback, p) : null, null, pings: true, ct);
                }
                catch (Exception) { }
                try { await Task.Delay(500, ct); } catch (OperationCanceledException) { return; }
            }
        }
    }
}
