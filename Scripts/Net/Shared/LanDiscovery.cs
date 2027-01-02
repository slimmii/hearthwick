// Finding games on the local network: a game on the title's "Join a game" calls out (a UDP broadcast to the game port,
// and to each network's own broadcast address, and to this machine), and every Hearthwick server that hears it (a host's
// game, a headless --dedicated game, the console server: LiteNetListener) answers with its name, how many play, the
// world and the protocol. Nothing is sent while nobody looks. Engine-free.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using LiteNetLib;
using LiteNetLib.Utils;

namespace Hearthwick.Net
{
    /// <summary>A game that answered: where to join it (Address:Port) and what it is.</summary>
    public sealed record LanGame(string Address, int Port, string Name, int Players, int Max, int Seed, int Protocol, bool Dedicated,
        int PlayPort = 0, string Playing = "", int DrawPort = 0, int DrawProtocol = 0)
    {
        /// <summary>It draws the worlds of others, which run on their own computers (Stream/OwnWorld.cs), on this TCP port: of this version.</summary>
        public bool Draws => DrawPort > 0 && DrawProtocol == NetInfo.ProtocolVersion;
        /// <summary>It has no world to join: it only draws (Stream/DrawServer.cs).</summary>
        public bool OnlyDraws => DrawPort > 0 && Port == 0;
        /// <summary>What such a server answers. (Protocol 0: a game from before this shows it as one it cannot join.)</summary>
        public static LanGame Drawing(string name, int port, string playing) => new(null, 0, name, 0, 0, 0, 0, true, 0, playing, port, NetInfo.ProtocolVersion);

        /// <summary>It draws the game for who asks (play streamed: Stream/Shared/PlayGateway.cs), on this TCP port; it does so now for Playing ("": nobody).</summary>
        public bool Streams => PlayPort > 0;
        public string Join => $"{Address}:{Port}";
        /// <summary>This game can join it (the same protocol).</summary>
        public bool Compatible => Protocol == NetInfo.ProtocolVersion;
    }

    public sealed class LanDiscovery : IDisposable
    {
        static readonly byte[] Query = Encoding.ASCII.GetBytes("HEARTHWICK?1");
        const string AnswerTag = "HEARTHWICK!";
        /// <summary>How often it calls out while looking (seconds), and when a game that stopped answering is dropped.</summary>
        public const double Every = 1.5, Forget = 5.0;

        readonly EventBasedNetListener listener = new();
        readonly NetManager net;
        readonly int[] ports;
        readonly List<IPEndPoint> also = new();
        readonly Dictionary<string, (LanGame Game, double Seen)> found = new();
        double clock, next;

        public static bool IsQuery(byte[] data) => data.Length == Query.Length && data.AsSpan().SequenceEqual(Query);

        /// <summary>What a server answers (its address is where the answer comes from).</summary>
        public static byte[] Answer(LanGame g)
        {
            var w = new NetDataWriter();
            w.Put(AnswerTag);
            w.Put(g.Protocol); w.Put(g.Port); w.Put(g.Name ?? ""); w.Put(g.Players); w.Put(g.Max); w.Put(g.Seed); w.Put(g.Dedicated);
            // (what older games do not know comes last: they do not read on)
            w.Put(g.PlayPort); w.Put(g.Playing ?? "");
            w.Put(g.DrawPort); w.Put(g.DrawProtocol);
            return w.CopyData();
        }

        public static LanGame Read(string address, NetDataReader r)
        {
            if (r.GetString(32) != AnswerTag) return null;
            int proto = r.GetInt(), port = r.GetInt();
            string name = r.GetString(64);
            int players = r.GetInt(), max = r.GetInt(), seed = r.GetInt();
            bool dedicated = r.GetBool();
            int play = 0;
            string playing = "";
            if (r.AvailableBytes >= 4) { play = r.GetInt(); if (r.AvailableBytes >= 2) playing = r.GetString(64); }
            int draw = 0, drawProto = 0;
            if (r.AvailableBytes >= 8) { draw = r.GetInt(); drawProto = r.GetInt(); }
            return new LanGame(address, port, name, players, max, seed, proto, dedicated, play, playing, draw, drawProto);
        }

        /// <summary>Looks for games on these ports (the game port by default).</summary>
        public LanDiscovery(params int[] ports)
        {
            this.ports = ports is { Length: > 0 } ? ports : new[] { NetInfo.DefaultPort };
            // (BroadcastReceiveEnabled also lets the socket send to broadcast addresses)
            net = new NetManager(listener) { UnconnectedMessagesEnabled = true, BroadcastReceiveEnabled = true, IPv6Enabled = false, AutoRecycle = true };
            listener.NetworkReceiveUnconnectedEvent += (from, reader, type) =>
            {
                LanGame g;
                try { g = Read(from.Address.MapToIPv4().ToString(), reader); }
                catch (Exception) { return; }
                if (g == null) return;
                // (the same game heard on loopback and on the network: keep the network address, which the others can use too)
                var key = $"{g.Port}/{g.Name}/{g.Seed}/{g.DrawPort}";
                if (found.TryGetValue(key, out var had) && !IPAddress.IsLoopback(IPAddress.Parse(had.Game.Address)) && IPAddress.IsLoopback(IPAddress.Parse(g.Address)))
                    g = g with { Address = had.Game.Address };
                found[key] = (g, clock);
            };
            Started = net.Start();
        }

        /// <summary>Also asks this address directly (the last one joined: a game on another port, or where broadcasts do
        /// not reach). Only addresses written as numbers.</summary>
        public void Also(string host, int port)
        {
            if (IPAddress.TryParse(host ?? "", out var ip) && ip.AddressFamily == AddressFamily.InterNetwork) also.Add(new IPEndPoint(ip, port));
        }

        /// <summary>The socket opened (false: no network).</summary>
        public bool Started { get; }

        /// <summary>The games heard from lately, by name.</summary>
        public IReadOnlyList<LanGame> Games => found.Values.Select(v => v.Game).OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase).ThenBy(g => g.Join).ToList();

        /// <summary>Call often (the game's frame): takes in the answers, calls out again now and then.</summary>
        public void Poll(double dt)
        {
            if (!Started) return;
            clock += dt;
            net.PollEvents();
            foreach (var k in found.Where(kv => clock - kv.Value.Seen > Forget).Select(kv => kv.Key).ToList()) found.Remove(k);
            if (clock < next) return;
            next = clock + Every;
            CallOut();
        }

        /// <summary>Calls out now: every network's broadcast address, the general one, and this machine.</summary>
        public void CallOut()
        {
            if (!Started) return;
            var targets = new HashSet<IPAddress> { IPAddress.Broadcast, IPAddress.Loopback };
            foreach (var b in BroadcastAddresses()) targets.Add(b);
            var to = new List<IPEndPoint>(also);
            foreach (int port in ports)
                foreach (var t in targets) to.Add(new IPEndPoint(t, port));
            foreach (var ep in to)
            {
                try { net.SendUnconnectedMessage(Query, ep); }
                catch (Exception) { }
            }
        }

        /// <summary>The broadcast address of each network this machine is on (some systems send 255.255.255.255 out of one only).</summary>
        static IEnumerable<IPAddress> BroadcastAddresses()
        {
            var l = new List<IPAddress>();
            try
            {
                foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var u in n.GetIPProperties().UnicastAddresses)
                    {
                        if (u.Address.AddressFamily != AddressFamily.InterNetwork || u.IPv4Mask == null) continue;
                        var ip = u.Address.GetAddressBytes();
                        var mask = u.IPv4Mask.GetAddressBytes();
                        if (mask.All(b => b == 0) || mask.All(b => b == 255)) continue;
                        var b = new byte[4];
                        for (int i = 0; i < 4; i++) b[i] = (byte)(ip[i] | ~mask[i]);
                        l.Add(new IPAddress(b));
                    }
                }
            }
            catch (Exception) { }
            return l;
        }

        public void Dispose() => net.Stop();
    }

    /// <summary>Answers the games that look on the network, where there is no GameServer to do it.</summary>
    public sealed class LanAnswer : IDisposable
    {
        readonly NetManager net;

        public LanAnswer(int port, string bind, Func<LanGame> what)
        {
            var l = new EventBasedNetListener();
            net = new NetManager(l) { UnconnectedMessagesEnabled = true, BroadcastReceiveEnabled = true, IPv6Enabled = false, AutoRecycle = true };
            l.NetworkReceiveUnconnectedEvent += (from, reader, type) =>
            {
                if (!LanDiscovery.IsQuery(reader.GetRemainingBytes())) return;
                try { net.SendUnconnectedMessage(LanDiscovery.Answer(what()), from); } catch (Exception) { }
            };
            l.ConnectionRequestEvent += q => { var w = new NetDataWriter(); w.Put("There is no world here to join: it only draws"); q.Reject(w); };
            if (!(string.IsNullOrEmpty(bind) || bind == "*" ? net.Start(port) : net.Start(bind, "::", port))) throw new InvalidOperationException($"could not listen on UDP port {port}");
        }

        /// <summary>Call often.</summary>
        public void Poll() => net.PollEvents();
        public void Dispose() => net.Stop();
    }
}
