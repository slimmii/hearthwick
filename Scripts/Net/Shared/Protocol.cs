// The multiplayer protocol: message ids, the player state sent many times a second, and a small binary writer / reader.
// Engine-free (no Godot): the game, the dedicated server (Server/) and the tests (Tests/NetTest) compile this same file.
//
// Every message is one byte array: the message id, then its fields. Two kinds of delivery:
//   reliable  (ordered, never lost): joining, building, plots, gates, chat, the look
//   latest    (unreliable, sequenced: a newer one replaces an older one, a lost one is skipped): player states, the clock,
//             the shared creatures and the train (Entities)
// Bigger documents (the world sent on joining) are JSON, Brotli-compressed.
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Hearthwick.Net
{
    public static class NetInfo
    {
        /// <summary>Bumped whenever a message changes shape, or the world two games share is another one (11: the halls of
        /// Emberhold and their lots; 12: the mine under them; 14: chests that hold things, and showpieces;
        /// 15: what the valley builds together; 16: carriages; 17: fires put out and boards written on in the houses; 18: a town's wall;
        /// 19: the record keeper, their steed and their rings; 20: the archery range and its arrows; 21: a race to every town, and the prize horse; 22: the gliding contest's book; 23: the sled run down the mountains and its races); the server refuses another version.</summary>
        public const int ProtocolVersion = 23;
        /// <summary>The connection key LiteNetLib checks before a peer is let in (only Hearthwick clients connect).</summary>
        public const string ConnectKey = "hearthwick";
        public const int DefaultPort = 7777;
        public const int MaxPlayers = 16;
        /// <summary>How long a game and its server wait for each other when the network falls silent (ms), and how often a game that joins knocks (twice a
        /// second). Both are longer in one's own world that is drawn elsewhere (Stream/OwnWorld.cs): the line there may break and be made again, and
        /// the world may still be waking up.</summary>
        public static int Patience = 8000, Attempts = 10;
        /// <summary>How often players send their state and the server sends it on (per second).</summary>
        public const float StateRate = 20f;
        /// <summary>How often the game that simulates the shared world sends it, and the server passes it on (per second).</summary>
        public const float EntityRate = 10f;
        /// <summary>A player hears about creatures within this many metres of them (the train, and what is Everywhere:
        /// wherever they are).</summary>
        public const float EntityRange = 250f;
        /// <summary>Records are packed into messages up to this size (unreliable messages must fit one UDP packet, which
        /// LiteNetLib keeps under about 1000 bytes until it has measured the path).</summary>
        public const int EntityPacket = 900;
        /// <summary>Two players open a trade (PlayerTrade/) within this many metres of each other (the game asks for
        /// less: face to face), and it closes once they are farther apart than TradeKeep.</summary>
        public const float TradeReach = 6f, TradeKeep = 12f;
        /// <summary>The longest offer a trade passes on (PlayerTrade/Model/TradeOffer.cs: coins and six kinds of things).</summary>
        public const int OfferMax = 600;

        /// <summary>Every player hears about it, however far off: the train and the cable car, and whatever the authority
        /// marks so (a tame dog: it goes wherever its person goes, and a copy left where it was last heard of would sit
        /// there for the others, or where the world they joined put it).</summary>
        public static bool Everywhere(in EntityRecord e) => e.Kind is EntityKind.Train or EntityKind.CableCar || e.Everywhere;
    }

    /// <summary>The shared things one game simulates (the authority) and every other game copies.</summary>
    public enum EntityKind : byte { Train = 1, Horse = 2, Animal = 3, Villager = 4, Resident = 5, Dog = 6, CableCar = 7, Boat = 8 }

    /// <summary>One shared thing's latest state: which (kind, id), where (x, z: for who hears about it), and the rest as
    /// bytes only the game reads (at most 255).</summary>
    public struct EntityRecord
    {
        public EntityKind Kind;
        public int Id;
        public float X, Z;
        public byte[] Data;
        /// <summary>Sent to every player, wherever they are (NetInfo.Everywhere). On the wire: the kind's top bit.</summary>
        public bool Everywhere;

        const byte EverywhereBit = 0x80;

        public long Key => ((long)Kind << 32) | (uint)Id;
        public int Size => 14 + (Data?.Length ?? 0);

        public void Write(NetWriter w)
        {
            w.Byte((byte)((byte)Kind | (Everywhere ? EverywhereBit : 0))).Int(Id).Float(X).Float(Z);
            var d = Data ?? Array.Empty<byte>();
            w.Byte((byte)d.Length).Raw(d);
        }

        public static EntityRecord Read(NetReader r)
        {
            byte k = r.Byte();
            var e = new EntityRecord { Kind = (EntityKind)(k & ~EverywhereBit), Everywhere = (k & EverywhereBit) != 0, Id = r.Int(), X = r.Float(), Z = r.Float() };
            e.Data = r.Raw(r.Byte());
            return e;
        }
    }

    public enum Msg : byte
    {
        // client -> server
        Hello = 1,        // int protocol, string name, string look json, int world seed
        State = 2,        // PlayerState
        LotSet = 3,       // string lot id, string model json (the whole lot after an edit)
        LotLock = 4,      // string lot id ("" lets go): who is building where
        GateSet = 5,      // string lot id, string edge, bool open
        PlotAdd = 6,      // string plot json {id, name, x, z, w, d, turns, pad}
        PlotRemove = 7,   // string plot id
        Chat = 8,         // string text
        ClockSet = 9,     // int day, float hour, float minutes per hour, bool frozen (admin only)
        Look = 10,        // string look json (the player changed their look)
        WorldBase = 11,   // bytes compressed world json (admin only: a fresher copy of the world for joiners)
        Bye = 12,         // leaving
        Entities = 13,    // int n, n x EntityRecord (the authority only: the shared creatures and the train)
        Request = 14,     // string verb, string arg: something only the authority may do (skip the train, put a rope on a sheep...)
        Event = 15,       // int to (0: everyone), string verb, string data (the authority only: a villager speaks, a note for one player)
        TradeOpen = 16,   // int with: opens a trade window with that player, near us (GameServer.Trades.cs)
        TradeOffer = 17,  // int trade, string offer: all we put in that trade now (TradeOffer.Pack; the server passes it on unread)
        TradeAgree = 18,  // int trade, int version, bool yes: we agree (or no longer) to the trade as it stands at that version
        TradeClose = 19,  // int trade, string why: we close the trade window without a trade (closed, busy)

        // server -> client
        Welcome = 101,    // int your id, bool is admin, bool has world, string server name, string your name, bytes world json, int n, n x (int id, string name, string look)
        Reject = 102,     // string reason
        Joined = 103,     // int id, string name, string look
        Left = 104,       // int id
        PeerLook = 105,   // int id, string look json
        States = 106,     // int n, n x (int id, PlayerState)
        PeerLotSet = 107, // int from id, string lot id, string model json
        Locks = 108,      // int n, n x (string lot id, int player id)
        LockDenied = 109, // string lot id, string holder name
        PeerGateSet = 110,// int from id, string lot id, string edge, bool open
        PeerPlotAdd = 111,// int from id, string plot json
        PeerPlotRemove = 112, // int from id, string plot id
        PeerChat = 113,   // int from id (0: the server), string text
        Clock = 114,      // int day, float hour, float minutes per hour, bool frozen
        Authority = 115,  // int id: the player whose game simulates the shared world (0: nobody)
        PeerEntities = 116, // int n, n x EntityRecord
        PeerRequest = 117,  // int from id, string verb, string arg (to the authority)
        PeerEvent = 118,    // string verb, string data
        TradeState = 119,   // int trade, int with, int version, string our offer, string theirs, bool we agree, bool they agree (a new trade's first opens the window)
        TradeDone = 120,    // int trade, int with, string our offer, string theirs: both agreed to the same version: ours goes, theirs comes
        TradeClosed = 121,  // int trade (0: it never opened), int with, string why: it ended without a trade (closed, busy, far, left, gone)
    }

    [Flags]
    public enum StateFlags : ushort
    {
        None = 0,
        Grounded = 1,
        Swimming = 2,
        OnHorse = 4,
        /// <summary>In build or plot mode: standing by the lot, not walking about.</summary>
        Building = 8,
        /// <summary>On the train: a car and a seat (the others seat them on their own copy of the train). In the cable car
        /// as well: the car is CableCarFeature.NetCar (250) plus the cabin, the seat the place on its bench. Drivers stand: car
        /// 0 is the locomotive's cab, a cabin's place CableCarFeature.DriverUp / DriverDown its controls. In a carriage: car
        /// CarriagesFeature.NetCar (100) plus its number, and the seat (whoever drives it goes as its horse's rider).</summary>
        OnTrain = 16,
        /// <summary>Turning a front flip (the second jump): the others play the flip on their copy from when it is set.</summary>
        Flipping = 32,
        /// <summary>A line out in the water: the float, how far along the catch is and the fish (the others draw the rod,
        /// the float and the fish from it, Fishing/FishingGear.cs).</summary>
        Fishing = 64,
        /// <summary>On rock (or just off it): Lean says how far they lean in against it.</summary>
        Leaning = 128,
        /// <summary>A mermaid now, a tail in place of the legs (Diving/MermaidFeature.cs; what it looks like is in their look).</summary>
        Mermaid = 256,
        /// <summary>In an animal (Hopping/): its id and where it is (the Hop fields); their body stands in a trance where
        /// X, Y, Z say.</summary>
        Hopping = 512,
    }

    /// <summary>What everyone else needs to draw a player: where they are and what their rig is doing.</summary>
    public struct PlayerState
    {
        public float X, Y, Z, Facing;
        public float Speed, VerticalSpeed, WaterLine, RideBounce, Climb;
        /// <summary>On rock (StateFlags.Leaning): how far they lean in against it, radians.</summary>
        public float Lean;
        public byte Pose;
        public StateFlags Flags;
        /// <summary>The horse ridden (its id), or "".</summary>
        public string Horse;
        public float HorseSpeed;
        /// <summary>On the train: the car (its index) and the seat (row * 2 + side).</summary>
        public byte TrainCar, TrainSeat;
        /// <summary>Fishing: where the float is, the phase (Fishing.FishPhase), and the fish at the float or on the line: its
        /// place in the water (FishKey.Code, 0 none), its kind (its index among the species) and its length in cm.</summary>
        public float FloatX, FloatZ;
        public byte FishPhase, FishKind, FishCm;
        public int FishCode;
        /// <summary>In an animal (StateFlags.Hopping): which (IHoppable.HopId), where it is and how it moves, what it does
        /// (HopAct), bits (1 on the ground, 2 swimming, 4 fluttering, 8 the spirit is in it), how many times it has called
        /// out (a new number: it calls now) and which of its calls.</summary>
        public string Hop;
        public float HopX, HopY, HopZ, HopYaw, HopSpeed, HopClimb;
        public byte HopAct, HopBits, HopCalls, HopLine;

        /// <summary>Where they are for whoever is near: their body, or the animal they are in (whichever is nearer).</summary>
        public float Dist2(float x, float z)
        {
            float dx = X - x, dz = Z - z, d = dx * dx + dz * dz;
            if ((Flags & StateFlags.Hopping) == 0) return d;
            dx = HopX - x; dz = HopZ - z;
            return Math.Min(d, dx * dx + dz * dz);
        }

        /// <summary>How near two players are (their bodies, or the animals they are in).</summary>
        public static float Dist2(in PlayerState a, in PlayerState b)
        {
            float d = a.Dist2(b.X, b.Z);
            if ((b.Flags & StateFlags.Hopping) != 0) d = Math.Min(d, a.Dist2(b.HopX, b.HopZ));
            return d;
        }

        public void Write(NetWriter w)
        {
            w.Float(X); w.Float(Y); w.Float(Z); w.Float(Facing);
            w.Half(Speed); w.Half(VerticalSpeed); w.Float(WaterLine); w.Byte(Q(RideBounce)); w.Byte(Q(Climb));
            w.Byte(Pose); w.Byte((byte)Flags); w.Byte((byte)((ushort)Flags >> 8));
            if ((Flags & StateFlags.OnHorse) != 0) { w.Str(Horse ?? ""); w.Half(HorseSpeed); }
            if ((Flags & StateFlags.OnTrain) != 0) { w.Byte(TrainCar); w.Byte(TrainSeat); }
            if ((Flags & StateFlags.Fishing) != 0) { w.Float(FloatX); w.Float(FloatZ); w.Byte(FishPhase); w.Int(FishCode); w.Byte(FishKind); w.Byte(FishCm); }
            if ((Flags & StateFlags.Leaning) != 0) w.Byte(Q(Lean / 1.6f));
            if ((Flags & StateFlags.Hopping) != 0)
            {
                w.Str(Hop ?? ""); w.Float(HopX); w.Float(HopY); w.Float(HopZ); w.Half(HopYaw); w.Half(HopSpeed); w.Half(HopClimb);
                w.Byte(HopAct); w.Byte(HopBits); w.Byte(HopCalls); w.Byte(HopLine);
            }
        }

        public static PlayerState Read(NetReader r)
        {
            var s = new PlayerState
            {
                X = r.Float(), Y = r.Float(), Z = r.Float(), Facing = r.Float(),
                Speed = r.Half(), VerticalSpeed = r.Half(), WaterLine = r.Float(), RideBounce = r.Byte() / 255f, Climb = r.Byte() / 255f,
                Pose = r.Byte(), Flags = (StateFlags)(r.Byte() | r.Byte() << 8), Horse = "", Hop = "",
            };
            if ((s.Flags & StateFlags.OnHorse) != 0) { s.Horse = r.Str(); s.HorseSpeed = r.Half(); }
            if ((s.Flags & StateFlags.OnTrain) != 0) { s.TrainCar = r.Byte(); s.TrainSeat = r.Byte(); }
            if ((s.Flags & StateFlags.Fishing) != 0) { s.FloatX = r.Float(); s.FloatZ = r.Float(); s.FishPhase = r.Byte(); s.FishCode = r.Int(); s.FishKind = r.Byte(); s.FishCm = r.Byte(); }
            if ((s.Flags & StateFlags.Leaning) != 0) s.Lean = r.Byte() / 255f * 1.6f;
            if ((s.Flags & StateFlags.Hopping) != 0)
            {
                s.Hop = r.Str(); s.HopX = r.Float(); s.HopY = r.Float(); s.HopZ = r.Float(); s.HopYaw = r.Half(); s.HopSpeed = r.Half(); s.HopClimb = r.Half();
                s.HopAct = r.Byte(); s.HopBits = r.Byte(); s.HopCalls = r.Byte(); s.HopLine = r.Byte();
            }
            return s;
        }

        static byte Q(float v) => (byte)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);
    }

    /// <summary>Builds one message. Reuse it (Begin clears it); Bytes() copies the message out.</summary>
    public sealed class NetWriter
    {
        readonly MemoryStream ms = new(256);
        readonly BinaryWriter bw;

        public NetWriter() { bw = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true); }

        public NetWriter Begin(Msg m) { ms.SetLength(0); bw.Write((byte)m); return this; }
        /// <summary>Starts a bare run of fields (no message id): an entity's own bytes.</summary>
        public NetWriter Clear() { ms.SetLength(0); return this; }
        public NetWriter Raw(byte[] v) { bw.Write(v); return this; }
        public NetWriter Byte(byte v) { bw.Write(v); return this; }
        public NetWriter Bool(bool v) { bw.Write(v); return this; }
        public NetWriter Int(int v) { bw.Write(v); return this; }
        public NetWriter Float(float v) { bw.Write(v); return this; }
        public NetWriter Half(float v) { bw.Write((System.Half)v); return this; }
        public NetWriter Str(string v) { bw.Write(v ?? ""); return this; }
        public NetWriter Blob(byte[] v) { bw.Write(v.Length); bw.Write(v); return this; }
        public int Length { get { bw.Flush(); return (int)ms.Length; } }
        public byte[] Bytes() { bw.Flush(); return ms.ToArray(); }
    }

    /// <summary>Reads one message (Type first, then the fields in the order they were written).</summary>
    public sealed class NetReader
    {
        readonly BinaryReader br;
        public readonly Msg Type;

        public NetReader(byte[] data)
        {
            br = new BinaryReader(new MemoryStream(data, writable: false), Encoding.UTF8);
            Type = (Msg)br.ReadByte();
        }

        NetReader(byte[] data, bool typed)
        {
            br = new BinaryReader(new MemoryStream(data, writable: false), Encoding.UTF8);
            if (typed) Type = (Msg)br.ReadByte();
        }

        /// <summary>Reads a bare run of fields (an entity's own bytes, NetWriter.Clear).</summary>
        public static NetReader Bare(byte[] data) => new(data, false);

        public byte[] Raw(int n)
        {
            var b = br.ReadBytes(n);
            if (b.Length != n) throw new EndOfStreamException();
            return b;
        }

        public byte Byte() => br.ReadByte();
        public bool Bool() => br.ReadBoolean();
        public int Int() => br.ReadInt32();
        public float Float() => br.ReadSingle();
        public float Half() => (float)br.ReadHalf();
        public string Str() => br.ReadString();
        public byte[] Blob()
        {
            int n = br.ReadInt32();
            if (n < 0 || n > 64 << 20) throw new InvalidDataException("blob too big");
            return br.ReadBytes(n);
        }
    }

    public static class NetJson
    {
        public static byte[] Pack(JsonNode doc)
        {
            using var ms = new MemoryStream();
            using (var br = new BrotliStream(ms, CompressionLevel.Fastest, leaveOpen: true))
            using (var jw = new Utf8JsonWriter(br))
                doc.WriteTo(jw);
            return ms.ToArray();
        }

        public static JsonObject Unpack(byte[] data)
        {
            using var br = new BrotliStream(new MemoryStream(data), CompressionMode.Decompress);
            return JsonNode.Parse(br) as JsonObject;
        }

        /// <summary>A node as compact JSON (a JsonWriter, not ToJsonString: serializer options need a type resolver in Godot's runtime).</summary>
        public static string Text(JsonNode n)
        {
            if (n == null) return "";
            using var ms = new MemoryStream();
            using (var jw = new Utf8JsonWriter(ms)) n.WriteTo(jw);
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        public static JsonObject Obj(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            try { return JsonNode.Parse(text) as JsonObject; }
            catch (JsonException) { return null; }
        }
    }
}
