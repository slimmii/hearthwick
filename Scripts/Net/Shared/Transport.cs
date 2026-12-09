// How messages travel. The game and the server only see byte arrays and two kinds of delivery (reliable / latest), so
// the transport can change (Steam, WebSockets) without touching either:
//   - Loopback: the host's own game talking to the server inside the same process (two queues, no socket)
//   - LiteNetLib (UDP): everyone else, LiteNetClientLink on the client and the listener inside GameServer
// Engine-free.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using LiteNetLib;

namespace Hearthwick.Net
{
    public enum LinkState { Connecting, Connected, Closed }

    /// <summary>A client's connection to the server.</summary>
    public interface IClientLink
    {
        LinkState State { get; }
        /// <summary>Why the link closed (or failed to open), for the player.</summary>
        string Error { get; }
        /// <summary>Round trip in milliseconds (0 on the loopback).</summary>
        int Ping { get; }
        void Send(byte[] data, bool reliable);
        /// <summary>Moves everything received since the last call into `into` (call it from the game's thread).</summary>
        void Poll(List<byte[]> into);
        void Close();
    }

    /// <summary>One connected player as the server sees it: something to send to.</summary>
    public abstract class ServerConn
    {
        public int Id;
        public abstract void Send(byte[] data, bool reliable);
        public abstract void Kick(string reason);
        public virtual int Ping => 0;
        public virtual string Address => "local";
        /// <summary>Over the network (not the host's own loopback).</summary>
        public virtual bool Remote => false;
    }

    /// <summary>The host's own game and the server in the same process: two queues.</summary>
    public sealed class LoopbackLink : IClientLink
    {
        readonly ConcurrentQueue<byte[]> toClient = new();
        readonly GameServer server;
        readonly Conn conn;

        public LinkState State { get; private set; } = LinkState.Connected;
        public string Error { get; private set; }
        public int Ping => 0;

        sealed class Conn : ServerConn
        {
            public LoopbackLink Link;
            public override void Send(byte[] data, bool reliable) { if (Link.State != LinkState.Closed) Link.toClient.Enqueue(data); }
            public override void Kick(string reason) { Link.Error = reason; Link.State = LinkState.Closed; }
        }

        /// <summary>Connects to a server in this process. The host's link is the admin (it may set the clock, refresh the world);
        /// a hidden one (the dedicated host's game) plays no player that the others see.</summary>
        public LoopbackLink(GameServer server, bool admin, bool hidden = false)
        {
            this.server = server;
            conn = new Conn { Link = this };
            server.ConnectLocal(conn, admin, hidden);
        }

        public void Send(byte[] data, bool reliable) { if (State == LinkState.Connected) server.ReceiveLocal(conn, data); }

        public void Poll(List<byte[]> into)
        {
            while (toClient.TryDequeue(out var m)) into.Add(m);
        }

        public void Close()
        {
            if (State == LinkState.Closed) return;
            server.DisconnectLocal(conn);
            State = LinkState.Closed;
        }
    }

    /// <summary>A guest's UDP connection (LiteNetLib), polled from the game's thread.</summary>
    public sealed class LiteNetClientLink : IClientLink
    {
        readonly EventBasedNetListener listener = new();
        readonly NetManager net;
        readonly List<byte[]> inbox = new();
        NetPeer peer;

        public LinkState State { get; private set; } = LinkState.Connecting;
        public string Error { get; private set; }
        public int Ping => peer?.RoundTripTime ?? 0;

        public LiteNetClientLink(string host, int port)
        {
            net = new NetManager(listener) { DisconnectTimeout = 8000, AutoRecycle = true, IPv6Enabled = false };
            listener.PeerConnectedEvent += p => { peer = p; State = LinkState.Connected; };
            listener.PeerDisconnectedEvent += (p, info) =>
            {
                State = LinkState.Closed;
                string why = null;
                try { if (info.AdditionalData != null && info.AdditionalData.AvailableBytes > 0) why = info.AdditionalData.GetString(); }
                catch (Exception) { }
                Error ??= why ?? info.Reason switch
                {
                    DisconnectReason.ConnectionFailed or DisconnectReason.Timeout when peer == null => $"No game answered at {host}:{port}",
                    DisconnectReason.Timeout => "Lost the connection to the host",
                    DisconnectReason.RemoteConnectionClose => "The host closed the game",
                    DisconnectReason.ConnectionRejected => "The host refused the connection",
                    DisconnectReason.HostUnreachable or DisconnectReason.NetworkUnreachable => $"Can't reach {host}",
                    DisconnectReason.UnknownHost => $"Unknown address {host}",
                    _ => info.Reason.ToString(),
                };
            };
            listener.NetworkReceiveEvent += (p, reader, channel, method) =>
            {
                inbox.Add(reader.GetRemainingBytes());
            };
            if (!net.Start()) { State = LinkState.Closed; Error = "Could not open a network socket"; return; }
            try
            {
                if (net.Connect(host, port, NetInfo.ConnectKey) == null) { State = LinkState.Closed; Error = $"Can't connect to {host}:{port}"; }
            }
            catch (Exception e) { State = LinkState.Closed; Error = $"Can't connect to {host}:{port} ({e.Message})"; }
        }

        public void Send(byte[] data, bool reliable)
        {
            if (State == LinkState.Connected && peer != null) LiteNetListener.SendTo(peer, data, reliable);
        }

        public void Poll(List<byte[]> into)
        {
            net.PollEvents();
            into.AddRange(inbox);
            inbox.Clear();
        }

        public void Close()
        {
            if (State != LinkState.Closed) peer?.Disconnect();
            State = LinkState.Closed;
            net.Stop();
        }
    }

    /// <summary>The server's UDP side: accepts LiteNetLib peers and hands their messages to the server (on its thread).</summary>
    sealed class LiteNetListener
    {
        /// <summary>Sends one message: "latest" ones unreliable-sequenced, unless it is too big for one packet (the
        /// path's packet size is found out after connecting and starts small): then reliably, which splits it up.</summary>
        internal static void SendTo(NetPeer peer, byte[] data, bool reliable)
        {
            if (!reliable && data.Length > peer.GetMaxSinglePacketSize(DeliveryMethod.Sequenced)) reliable = true;
            peer.Send(data, reliable ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Sequenced);
        }

        readonly EventBasedNetListener listener = new();
        readonly NetManager net;
        readonly Dictionary<int, PeerConn> conns = new();
        public int Port => net.LocalPort;

        sealed class PeerConn : ServerConn
        {
            public NetPeer Peer;
            public override void Send(byte[] data, bool reliable) => SendTo(Peer, data, reliable);
            public override void Kick(string reason)
            {
                var w = new LiteNetLib.Utils.NetDataWriter();
                w.Put(reason ?? "");
                Peer.Disconnect(w);
            }
            public override int Ping => Peer.RoundTripTime;
            public override string Address => Peer.ToString();
            public override bool Remote => true;
        }

        public LiteNetListener(GameServer server, int port, string bind)
        {
            // (it answers the games looking for games on the network: LanDiscovery)
            net = new NetManager(listener) { DisconnectTimeout = 8000, AutoRecycle = true, IPv6Enabled = false, UnconnectedMessagesEnabled = true, BroadcastReceiveEnabled = true };
            listener.NetworkReceiveUnconnectedEvent += (from, reader, type) =>
            {
                if (!LanDiscovery.IsQuery(reader.GetRemainingBytes())) return;
                try { net.SendUnconnectedMessage(LanDiscovery.Answer(server.Advert()), from); }
                catch (Exception) { }
            };
            listener.ConnectionRequestEvent += req =>
            {
                if (server.Full) { var w = new LiteNetLib.Utils.NetDataWriter(); w.Put("The game is full"); req.Reject(w); return; }
                req.AcceptIfKey(NetInfo.ConnectKey);
            };
            listener.PeerConnectedEvent += p =>
            {
                var c = new PeerConn { Peer = p };
                conns[p.Id] = c;
                server.Connected(c, admin: false);
            };
            listener.PeerDisconnectedEvent += (p, info) =>
            {
                if (conns.Remove(p.Id, out var c)) server.Disconnected(c, info.Reason.ToString());
            };
            listener.NetworkReceiveEvent += (p, reader, channel, method) =>
            {
                if (conns.TryGetValue(p.Id, out var c)) server.Receive(c, reader.GetRemainingBytes());
            };
            bool ok = string.IsNullOrEmpty(bind) ? net.Start(port) : net.Start(bind, "::", port);
            if (!ok) throw new InvalidOperationException($"could not listen on UDP port {port} (is another game using it?)");
        }

        public void Poll() => net.PollEvents();

        /// <summary>Nobody is connected: LiteNetLib's own thread (resends, pings) wakes less often. A connection request
        /// and a LAN query are answered from the receive thread and the server's poll, so they do not wait for it.</summary>
        public void Quiet(bool q)
        {
            net.UpdateTime = q ? 100 : 15;
            if (!q) net.TriggerUpdate();
        }

        public void Stop(string reason)
        {
            var w = new LiteNetLib.Utils.NetDataWriter();
            w.Put(reason ?? "");
            net.DisconnectAll(w.Data, 0, w.Length);
            net.Stop();
        }
    }
}
