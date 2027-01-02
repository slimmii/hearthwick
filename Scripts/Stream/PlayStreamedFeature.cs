// Play streamed, on the server's machine: --play-streamed[=port] on a dedicated host (Net/DedicatedFeature.cs) opens the gateway
// (Shared/PlayGateway.cs) on TCP, by default on the game's own port number, and says so to the games that look on the network.
// For whoever takes the seat it starts a game with a picture on this machine's graphics card (BodyStarter.cs), in this server's world or in the
// player's own, which runs on their computer (OwnWorld.cs). A server with no world at all, which only draws: DrawServer.cs.
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;

namespace Hearthwick.Stream
{
    [GameFeature("play_streamed", 912)]
    public sealed partial class PlayStreamedFeature : Node, IGameFeature, IMcpState
    {
        public static PlayStreamedFeature Instance { get; private set; }
        PlayGateway gateway;

        public void Init(GameWorld w) { Instance = this; }

        public override void _ExitTree()
        {
            Close();
            if (Instance == this) Instance = null;
        }

        /// <summary>A dedicated host opens it once its world is up. Null, or why not (or not asked for).</summary>
        public string OpenFromArgs()
        {
            if (!Args.Has("play-streamed") || gateway != null) return null;
            if (Net.NetFeature.Instance?.Server is not { } server) return "no server";
            if (OS.GetName() != "Linux") return "playing streamed needs a server on Linux";
            int port = int.TryParse(Args.Get("play-streamed"), out int p) ? p : server.Port;
            var start = new BodyStarter(ProjectSettings.GlobalizePath("user://play_streamed"), $"127.0.0.1:{server.Port}", World.WorldLayout.Seed);
            var g = new PlayGateway(new PlayGatewayOptions
            {
                Port = port, Bind = Args.Get("bind"), Dir = start.Dir, StartBody = start.Start, Log = m => GD.Print(m), WorldProtocol = Net.NetInfo.ProtocolVersion,
            });
            if (g.Start() is string err) return err;
            gateway = g;
            server.PlayStreamed = () => (g.Port, g.Playing ?? "");
            GD.Print($"[play] one can play streamed here: TCP {g.Port}, {(BodyStarter.Xvfb() is string x ? "on a screen of its own (" + x + ")" : "in a window on this screen (no Xvfb: tools/get_xvfb.sh)")}");
            return null;
        }

        public void Close()
        {
            gateway?.Dispose();
            gateway = null;
        }

        public string StateKey => "play_streamed";
        public JsonNode McpState() => new JsonObject { ["open"] = gateway != null, ["port"] = gateway?.Port, ["playing"] = gateway?.Playing };
    }
}
