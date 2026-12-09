// A dedicated host: a headless game that keeps a world up for others to join, without a player of its own. It loads its
// world file (or starts a new world there), opens it to the network as the host, and simulates the living world (the
// train, the horses, the animals, the villagers) for whoever plays, so the world goes on even when they are few. Players
// find it in the title's "Join a game" (LanDiscovery) or type its address.
//
//   godot --headless --path . -- --dedicated [--world=dist/server/world.json] [--port=7777] [--bind=addr] [--name="My village"]
//   tools/server.sh start                      (the same, in the background; docs/multiplayer.md)
//   an exported game: Hearthwick.x86_64 --headless -- --dedicated --world=world.json
//
// The world file is a save (copy a user://save.json to start from that world; the console server's world files load
// too). It is written every two minutes and when the host is stopped (Ctrl+C, SIGTERM). Its own player stands frozen
// and hidden up in the mountains, out of the storm; the server tells nobody of it (GameServer's Hidden player) and the
// living world does not count it (SharedWorld.LocalAbsent).
//
// With nobody connected it idles (Idle): the frame rate drops to --idle-fps (default 5) and the physics to
// --idle-physics ticks a second (default 10), so an empty server costs a few percent of a core. Nothing that matters is
// lost: the clock is the server's, the cable car and the fires follow the clock, the train steps its larger dt in
// pieces (RailwayFeature), and the animals, dogs and horses rest far from every player anyway. The moment someone
// connects (GameServer.Quiet) it goes back to full rate, before they have joined; it drops again IdleAfter seconds
// after the last one left. --idle-fps=0 never idles.
using System;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.World;

namespace Hearthwick.Net
{
    public static class Dedicated
    {
        /// <summary>This game is a dedicated host (--dedicated).</summary>
        public static bool Active => Args.Has("dedicated");

        /// <summary>The world file (--world, by default user://server/world.json).</summary>
        public static string WorldPath => Args.Get("world") is { Length: > 0 } p
            ? System.IO.Path.GetFullPath(p)
            : ProjectSettings.GlobalizePath("user://server/world.json");

        /// <summary>The seed of the world file, if there is one (Main generates that world).</summary>
        public static int? WorldSeed()
        {
            try
            {
                if (!System.IO.File.Exists(WorldPath)) return null;
                return (int?)(JsonNode.Parse(System.IO.File.ReadAllText(WorldPath)) as JsonObject)?["world_seed"];
            }
            catch (Exception e) { GD.PrintErr($"[dedicated] could not read {WorldPath}: {e.Message}"); return null; }
        }
    }

    [GameFeature("dedicated", 905)]
    public sealed partial class DedicatedFeature : Node, IGameFeature, IMcpState
    {
        public static DedicatedFeature Instance { get; private set; }
        GameWorld world;
        PosixSignalRegistration sigTerm, sigInt;
        bool quitting;
        double report;

        /// <summary>Nobody is connected and the world runs at the idle rate.</summary>
        public bool Idle { get; private set; }
        int fullFps, fullPhysics, idleFps, idlePhysics;
        double quietFor;
        /// <summary>How long nobody must have been connected before the rate drops (seconds of real time).</summary>
        const double IdleAfter = 5;

        public void Init(GameWorld w)
        {
            world = w;
            Instance = this;
            ProcessMode = ProcessModeEnum.Always;
        }

        public override void _ExitTree()
        {
            sigTerm?.Dispose(); sigInt?.Dispose();
            if (Instance == this) Instance = null;
        }

        /// <summary>Loads (or makes) the world and opens it to the network (Main, at start). Null, or why not.</summary>
        public string Begin()
        {
            var path = Dedicated.WorldPath;
            SaveSystem.PathOverride = path;
            var save = SaveSystem.Exists ? SaveSystem.Load() : null;
            if (save != null)
            {
                world.LoadState(save);
                GD.Print($"[dedicated] world {WorldLayout.Seed} from {path}");
            }
            else
            {
                var look = Appearance.Random(new Random(WorldLayout.Seed));
                look.Name = "Server";
                world.NewGame(look);
                GD.Print($"[dedicated] a new world {WorldLayout.Seed} in {path}");
            }
            world.SetMode(GameMode.Play);
            Park();
            SaveSystem.Save(world);

            Engine.MaxFps = fullFps = (int)Args.GetFloat("server-fps", 30);
            fullPhysics = Engine.PhysicsTicksPerSecond;
            idleFps = Math.Min((int)Args.GetFloat("idle-fps", 5), fullFps);
            idlePhysics = Math.Clamp((int)Args.GetFloat("idle-physics", 10), 1, fullPhysics);
            int port = int.TryParse(Args.Get("port"), out int p) ? p : NetInfo.DefaultPort;
            string name = Args.Get("name") is { Length: > 0 } n ? n : "Hearthwick";
            var net = NetFeature.Instance;
            var err = net == null ? "no multiplayer" : net.Host(port, name, hidden: true, guests: path + ".guests.json", bind: Args.Get("bind"));
            if (err != null) { GD.PrintErr($"[dedicated] {err}"); return err; }
            net.ChatLine += (who, text) => GD.Print(who == null ? $"[chat] {text}" : $"[chat] {who}: {text}");
            GD.Print($"[dedicated] \"{name}\" is open: players join at {net.JoinAddress} (or find it in Join a game)");

            // Ctrl+C and `kill` (tools/server.sh stop) save first
            try
            {
                sigTerm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Stop);
                sigInt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Stop);
            }
            catch (Exception e) { GD.PrintErr($"[dedicated] no signal handlers: {e.Message}"); }
            return null;
        }

        void Stop(PosixSignalContext c)
        {
            c.Cancel = true;
            Callable.From(SaveAndQuit).CallDeferred();
        }

        /// <summary>Saves the world, closes it to the network and quits.</summary>
        public void SaveAndQuit()
        {
            if (quitting) return;
            quitting = true;
            SaveSystem.Save(world);
            GD.Print($"[dedicated] saved {SaveSystem.Path}");
            NetFeature.Instance?.Leave();
            GetTree().Quit();
        }

        /// <summary>The host's own player: frozen and hidden where nobody comes and the storm does not reach (up in the
        /// massif), on no collision layer, so nothing in the world meets it.</summary>
        void Park()
        {
            var pl = world.Player;
            float x = 0, z = -1300;
            for (int i = 0; i < 40 && (WorldLayout.Storm(x, z) > 0f || Caves.Caverns.Covered(x, z)); i++) { x += 37; z -= 11; }
            pl.Teleport(world.Terrain.OnGround(x, z) + Vector3.Up * 0.1f);
            pl.Visible = false;
            pl.CollisionLayer = 0;
            pl.CollisionMask = 0;
            pl.ProcessMode = ProcessModeEnum.Disabled;
        }

        public override void _Process(double delta)
        {
            if (!Dedicated.Active || NetFeature.Instance?.Server is not GameServer s) return;
            Pace(s.Quiet, delta);
            report -= delta;
            if (report > 0) return;
            report = 600;
            GD.Print($"[dedicated] day {world.Time.Day} {world.Time.Clock}: {s.Roster.Count} playing" +
                     (s.Roster.Count > 0 ? ": " + string.Join(", ", System.Linq.Enumerable.Select(s.Roster, r => r.Name)) : ""));
        }

        /// <summary>Drops to the idle rate after IdleAfter seconds with nobody connected, and goes back at once when
        /// someone connects.</summary>
        void Pace(bool quiet, double delta)
        {
            if (idleFps <= 0) return;
            quietFor = quiet ? quietFor + delta : 0;
            bool idle = quietFor >= IdleAfter;
            if (idle == Idle) return;
            Idle = idle;
            if (idle)
            {
                Engine.MaxFps = idleFps;
                Engine.PhysicsTicksPerSecond = idlePhysics;
                // (a frame must hold the physics steps of its time, or the physics would fall behind the clock)
                Engine.MaxPhysicsStepsPerFrame = Math.Max(Engine.MaxPhysicsStepsPerFrame, (Engine.PhysicsTicksPerSecond + Engine.MaxFps - 1) / Engine.MaxFps + 1);
                GD.Print($"[dedicated] nobody here: idling at {Engine.MaxFps} fps, {Engine.PhysicsTicksPerSecond} physics ticks");
            }
            else
            {
                Engine.MaxFps = fullFps;
                Engine.PhysicsTicksPerSecond = fullPhysics;
                GD.Print($"[dedicated] someone is here: {fullFps} fps, {fullPhysics} physics ticks");
            }
        }

        public string StateKey => "dedicated";

        public JsonNode McpState() => new JsonObject
        {
            ["dedicated"] = Dedicated.Active,
            ["world"] = Dedicated.Active ? Dedicated.WorldPath : null,
            ["join"] = NetFeature.Instance?.JoinAddress,
            ["playing"] = NetFeature.Instance?.Server?.Roster.Count,
            ["idle"] = Idle,
            ["fps"] = Engine.MaxFps,
            ["physics_ticks"] = Engine.PhysicsTicksPerSecond,
        };
    }
}
