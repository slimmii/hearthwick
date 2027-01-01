// Letting AI agents into this game (docs/agents.md): the host opens the agent gateway (the pause menu's "Let AI agents
// join", --agents[=port], MCP agents_open). It needs the game open to the network (it opens it if it is not), and starts
// the agents' games from this very program: headless copies of it that join this game on the loopback address.
//   --agents[=port] [--agents-bind=addr --agents-token=t] [--agents-max=n] [--agents-spares=n] [--agents-cheats]
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Net;
using S = Hearthwick.Mcp.McpSchema;

namespace Hearthwick.Agents
{
    [GameFeature("agent_gateway", 960)]
    public sealed partial class AgentGatewayFeature : Node, IGameFeature, IMcpState
    {
        public static AgentGatewayFeature Instance { get; private set; }
        public const int DefaultPort = 8780;
        AgentGateway gateway;
        GameWorld world;

        public bool Open => gateway?.Running == true;
        public string Url => gateway?.Url;
        public IReadOnlyList<(string Name, TimeSpan Idle, bool Alive)> Players => gateway?.Players ?? new List<(string, TimeSpan, bool)>();

        public void Init(GameWorld w) { world = w; Instance = this; }

        public override void _ExitTree()
        {
            Close();
            if (Instance == this) Instance = null;
        }

        /// <summary>The command that adds the gateway to Claude Code.</summary>
        public string ClaudeCommand(string token = null) =>
            Url == null ? null : $"claude mcp add --transport http hearthwick-agents {Url}" + (string.IsNullOrEmpty(token) ? "" : $" --header \"Authorization: Bearer {token}\"");

        /// <summary>Opens the gateway (and the game to the network, if it is not). Null, or why not.</summary>
        public string OpenGateway(int port = DefaultPort, string bind = null, string token = null, int max = 4, int spares = 1, bool cheats = false)
        {
            if (Open) return null;
            if (AgentMode.Active) return "an agent's own game does not let agents in";
            var net = NetFeature.Instance ?? throw new InvalidOperationException("no multiplayer");
            if (world.Mode is GameMode.Title or GameMode.Creator) return "start or load a game first";
            if (net.Role == NetRole.Guest) return "only the host lets agents in";
            if (net.Role == NetRole.None)
            {
                var err = net.Host();
                if (err != null) return err;
            }
            var opt = ThisGame(net);
            (opt.Port, opt.Bind, opt.Token, opt.MaxAgents, opt.Spares) = (port, bind, token, max, spares);
            if (cheats) opt.GameFlags.Add("--agent-cheats");
            gateway = new AgentGateway(opt);
            var e = gateway.Start();
            if (e != null) { gateway = null; return e; }
            GD.Print($"[agents] connect an agent with: {ClaudeCommand(token)}");
            return null;
        }

        /// <summary>A gateway whose bodies are headless copies of this program and join this game, on this computer. (The main thread.)</summary>
        internal static GatewayOptions ThisGame(NetFeature net)
        {
            var args = new List<string>();
            // run from the editor's binary: the project; an exported game carries its own
            if (!OS.HasFeature("template")) { args.Add("--path"); args.Add(ProjectSettings.GlobalizePath("res://")); }
            args.Add("--headless");
            int port = net.Server?.LocalPort() ?? 0;
            if (port == 0) port = net.Server?.Port ?? NetInfo.DefaultPort;
            return new GatewayOptions
            {
                JoinAddress = $"127.0.0.1:{port}", WorldSeed = World.WorldLayout.Seed,
                GameExe = OS.GetExecutablePath(), GameArgs = args,
                Dir = ProjectSettings.GlobalizePath("user://agents"), Log = m => GD.Print(m),
            };
        }

        public void Close()
        {
            gateway?.Stop();
            gateway = null;
        }

        /// <summary>--agents at start (Main, once the game is open to the network).</summary>
        public void OpenFromArgs()
        {
            if (!Args.Has("agents")) return;
            int port = int.TryParse(Args.Get("agents"), out int p) ? p : DefaultPort;
            var err = OpenGateway(port, Args.Get("agents-bind"), Args.Get("agents-token"), (int)Args.GetFloat("agents-max", 4),
                (int)Args.GetFloat("agents-spares", 1), Args.Has("agents-cheats"));
            world.Toast(err ?? $"AI agents join at {Url}");
            if (err != null) GD.PrintErr($"[agents] {err}");
        }

        public string StateKey => "agent_gateway";

        public JsonNode McpState() => new JsonObject
        {
            ["open"] = Open, ["url"] = Url,
            ["players"] = new JsonArray(Players.Select(x => (JsonNode)new JsonObject { ["name"] = x.Name, ["idle_s"] = Math.Round(x.Idle.TotalSeconds), ["alive"] = x.Alive }).ToArray()),
        };

        public void RegisterMcp(McpRegistry r)
        {
            r.AddSync("agents_open", "Lets AI agents join this game (the pause menu's 'Let AI agents join'): opens the agent gateway, an MCP " +
                "server where each agent calls join and gets a player of its own (a headless copy of the game that joins this one). Opens " +
                "the game to the network first if it is not. bind/token put it on the network (a token is needed then); cheats lets the " +
                "agents use the tester's tools.", S.Object(
                    ("port", S.Int("MCP port (default 8780).", 1024, 65535)), ("bind", S.Str("Address to listen on (default loopback; '*' all).")),
                    ("token", S.Str("Bearer token the agents must send.")), ("max", S.Int("How many agents at once (default 4).", 1, 32)),
                    ("spares", S.Int("Bodies started ahead (default 1).", 0, 8)), ("cheats", S.Bool("Agents may use the tester's tools."))), (c, a) =>
                {
                    var err = OpenGateway(a.Int("port", DefaultPort), a.Str("bind"), a.Str("token"), a.Int("max", 4), a.Int("spares", 1), a.Bool("cheats", false));
                    if (err != null) throw new McpToolException(err);
                    return McpToolResult.Json(new JsonObject { ["url"] = Url, ["claude"] = ClaudeCommand(a.Str("token")), ["game"] = NetFeature.Instance?.JoinAddress });
                }, mutates: true);
            r.AddSync("agents_close", "Closes the agent gateway: every agent's player leaves.", S.Object(), (c, a) =>
            {
                Close();
                return McpToolResult.Json(new JsonObject { ["open"] = false });
            }, mutates: true);
            r.AddSync("agents_state", "The agent gateway: open or not, where agents connect, who plays through it.", S.Object(), (c, a) => McpToolResult.Json(McpState() as JsonObject));
        }
    }
}
