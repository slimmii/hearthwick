// Playing streamed in one's own world (docs/streaming.md): the world goes on on the player's own computer, in a game without a window, and only
// what it looks like is made elsewhere, by a game on a server's machine that is in it as a guest. Here is
//   * OwnWorldProcess: the world's game, as the screen one plays on (PlayScreen) starts and stops it;
//   * OwnWorldFeature in that game (--dedicated --own-world-host): a dedicated host (Net/DedicatedFeature.cs) of the player's own save. What
//     is different from a server's: the save stays theirs (who stands in it is the player, where they are in the game elsewhere, never the host's
//     stand-in: OwnerNow), nobody gets in but that game and the world's AI players, and it stops with the screen;
//   * the same feature in the game that draws: it shows the key it was given ("own_hello"), and from then on its player is the owner: they can save, open
//     the world to their network, and have the page of the AI players (Agents/CrewFeature.Far.cs), who think with the Claude Code of the player's computer.
// Between the two: requests own_hello (the key), own_open (1, 0), own_save; event own_state to the owner ({ open, address, said }).
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Core;
using Hearthwick.Mcp;
using Hearthwick.Net;
using Hearthwick.World;

namespace Hearthwick.Stream
{
    /// <summary>The world's game on this computer, seen from the screen. When the screen goes, however it goes, the world saves and stops by itself.</summary>
    public sealed class OwnWorldProcess : IDisposable
    {
        readonly WorldKeeper keeper = new();
        Process p;
        StreamWriter log;

        /// <summary>The seed of the player's world: the save's, else the one every game begins with.</summary>
        public static int Seed
        {
            get
            {
                if (Args.Has("world-seed")) return (int)Args.GetFloat("world-seed", WorldLayout.DefaultSeed);
                try { return File.Exists(SaveSystem.Path) ? (int?)JsonNode.Parse(File.ReadAllText(SaveSystem.Path))?["world_seed"] ?? WorldLayout.DefaultSeed : WorldLayout.DefaultSeed; }
                catch (Exception) { return WorldLayout.DefaultSeed; }   // (it says itself what is wrong with the save)
            }
        }

        public string Key => keeper.Key;
        public int Port => keeper.GamePort;
        public bool Ready => Port > 0;
        public bool Started => p != null;
        /// <summary>It does not run (it was not started, or it is gone).</summary>
        public bool Ended { get { try { return p == null || p.HasExited; } catch (Exception) { return true; } } }
        /// <summary>Why it did not begin, or null.</summary>
        public string Trouble => keeper.Trouble;

        /// <summary>Starts it (once the server has a seat for us: whoever is turned away has not waited for it). What keeps it from starting is thrown.</summary>
        public void Start()
        {
            if (p != null) return;
            var psi = new ProcessStartInfo(OS.GetExecutablePath()) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            void Add(params string[] a) { foreach (var x in a) psi.ArgumentList.Add(x); }
            if (!OS.HasFeature("template")) Add("--path", ProjectSettings.GlobalizePath("res://"));
            Add("--headless", "--", "--dedicated", "--own-world-host", $"--world={Path.GetFullPath(SaveSystem.Path)}", $"--world-seed={Seed}", $"--lang={Loc.Lang}");
            // (tests: --world-flags="--mcp=8878 ...")
            Add((Args.Get("world-flags") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
            psi.Environment[WorldKeeper.Variable] = keeper.Env;
            string file = ProjectSettings.GlobalizePath("user://streamed/world.log");
            try { Directory.CreateDirectory(Path.GetDirectoryName(file)); log = new StreamWriter(file, false) { AutoFlush = true }; } catch (Exception) { }
            void Line(object _, DataReceivedEventArgs e) { if (e.Data != null) lock (keeper) try { log?.WriteLine(e.Data); } catch (Exception) { } }
            p = Process.Start(psi) ?? throw new InvalidOperationException("the world did not start");
            p.OutputDataReceived += Line;
            p.ErrorDataReceived += Line;
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            GD.Print($"[play] one's own world wakes up here (pid {p.Id}; {file})");
        }

        /// <summary>It is to save and stop (Ended says when it has).</summary>
        public void Stop() => keeper.Quit();

        public void Dispose()
        {
            keeper.Quit();
            keeper.Dispose();
            lock (keeper) { log?.Dispose(); log = null; }
        }
    }

    [GameFeature("own_world", 906)]
    public sealed partial class OwnWorldFeature : Node, IGameFeature, IMcpState
    {
        public static OwnWorldFeature Instance { get; private set; }
        /// <summary>This game is somebody's own world that is drawn and played in elsewhere.</summary>
        public static bool Hosting => Args.Has("own-world-host");

        GameWorld world;

        public void Init(GameWorld w)
        {
            world = w;
            Instance = this;
            ProcessMode = ProcessModeEnum.Always;
            if (Hosting)
            {
                SharedWorld.On("own_hello", Hello);
                SharedWorld.On("own_open", (who, a) => { if (IsOwner(who)) Open(a == "1"); });
                SharedWorld.On("own_save", (who, _) => { if (IsOwner(who)) { SaveSystem.Save(world, later: true); Tell(Loc.N("Game saved")); } });
            }
            else if (PlayBody.InOwnWorld) SharedWorld.OnEvent("own_state", Heard);
        }

        public override void _ExitTree() { alone?.Dispose(); alone = null; if (Instance == this) Instance = null; }

        // ---- the world's side

        WorldLeash leash;
        int ownerId;
        /// <summary>How the owner looks and where they are, as the save has it.</summary>
        JsonObject owner;
        double lookIn;

        /// <summary>The world's owner is in it (by the game elsewhere), and this is them.</summary>
        public bool IsOwner(IAvatar who) => who != null && ownerId != 0 && who.NetId == ownerId;
        /// <summary>The owner's body here, or null while they are not in.</summary>
        public RemotePlayer Owner => ownerId == 0 ? null : NetFeature.Instance?.Remote(ownerId);

        /// <summary>The save's "player" in a world whose owner plays elsewhere; null in any other game.</summary>
        public static JsonObject OwnerNow()
        {
            if (!Hosting || Instance?.owner == null) return null;
            Instance.Follow();
            return (JsonObject)Instance.owner.DeepClone();
        }

        void Follow()
        {
            if (Owner is not { HasState: true } o) return;
            owner["appearance"] = o.Look.ToJson();
            owner["position"] = new JsonArray(o.Latest.X, o.Latest.Y, o.Latest.Z);
            owner["facing"] = o.Latest.Facing;
        }

        // (held as long as this game runs: a world that was just left is still writing the save when the next begins)
        FileStream alone;

        bool Alone(string path)
        {
            for (var until = DateTime.UtcNow.AddSeconds(25); ; System.Threading.Thread.Sleep(200))
                try { alone = new FileStream(path + ".lock", FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose); return true; }
                catch (IOException) when (DateTime.UtcNow < until) { }
                catch (IOException) { return false; }
        }

        /// <summary>Loads the player's save (or begins their first world) and has the game elsewhere let in (Main, at start). Null, or why not.</summary>
        public string Begin()
        {
            try { leash = new WorldLeash(System.Environment.GetEnvironmentVariable(WorldKeeper.Variable)); }
            catch (Exception e) { return e.Message; }
            // (the AI players' games are started from here, and are none of their business)
            System.Environment.SetEnvironmentVariable(WorldKeeper.Variable, null);
            string err;
            try { err = Load(); } catch (Exception e) { GD.PrintErr($"[own] {e}"); err = e.Message; }
            if (err != null) leash.Trouble(err);
            return err;
        }

        string Load()
        {
            string path = Dedicated.WorldPath;
            SaveSystem.PathOverride = path;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (!Alone(path)) return Loc.N("Your world is still open in another game on this computer");
            var look = Appearance.FromJson(JsonNode.Parse(new OwnFiles(path, ProjectSettings.GlobalizePath("user://streamed"), () => Appearance.Random(new Random()).ToJson().ToJsonString()).Look()));
            if (SaveSystem.Exists)
            {
                // (a save that cannot be read is not written over)
                if (SaveSystem.Load() is not { } save) return Loc.N("Your saved game cannot be read");
                owner = save["player"]?.DeepClone() as JsonObject ?? new JsonObject();
                // (what the player rides is theirs: they get on again themselves)
                var doc = WorldDoc.ForServer(save);
                if (WorldDoc.Features(doc)["cablecar"] is JsonObject c) { c.Remove("riding"); c.Remove("driving"); }
                world.LoadState(doc);
            }
            else
            {
                world.NewGame(look);
                owner = world.SaveState()["player"]!.DeepClone() as JsonObject;
            }
            owner!["appearance"] = look.ToJson();
            world.SetMode(GameMode.Play);
            DedicatedFeature.Instance.Park();
            Engine.MaxFps = (int)Args.GetFloat("server-fps", 30);
            NetInfo.Patience = 75000;
            string name = (look.Name ?? "").Trim();
            if (name.Length > 24) name = name[..24];
            var net = NetFeature.Instance;
            string err = net.Host(name: $"{name}'s Hearthwick", hidden: true, open: false, owner: (name, owner));
            if (err != null) return err;
            int port = net.Server.LocalPort();
            if (port == 0) return "no port for it on this computer";
            SaveSystem.Save(world);
            GD.Print($"[own] {name}'s world {WorldLayout.Seed} from {path} is up (UDP {port}, this computer alone)");
            leash.Ready(port);
            return null;
        }

        public override void _Process(double delta)
        {
            if (Hosting)
            {
                if (leash is { Over: true }) { leash = null; GD.Print("[own] the screen is done with it"); DedicatedFeature.Instance.SaveAndQuit(); return; }
                if ((lookIn -= delta) > 0) return;
                lookIn = 0.5;
                Follow();
                return;
            }
            if (!PlayBody.InOwnWorld) return;
            if (NetFeature.Instance is not { Online: true }) { Mine = false; return; }
            if (Mine || (lookIn -= delta) > 0) return;
            lookIn = 2;
            SharedWorld.Ask("own_hello", PlayBody.Key ?? "");
        }

        void Hello(IAvatar who, string key)
        {
            if (leash == null || !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(key ?? ""), Encoding.UTF8.GetBytes(leash.Key))) return;
            if (ownerId != who.NetId) GD.Print($"[own] {who.DisplayName} is in their own world");
            ownerId = who.NetId;
            Follow();
            Tell(null);
        }

        void Open(bool open)
        {
            var net = NetFeature.Instance;
            string said = null;
            if (open) said = net.Host(port: int.TryParse(Args.Get("port"), out int p) ? p : NetInfo.DefaultPort);
            else net.CloseToOthers(keep: true);
            Tell(said);
        }

        void Tell(string said)
        {
            if (Owner is { } o) SharedWorld.Tell(o, "own_state", new JsonObject { ["open"] = NetFeature.Instance.OpenToOthers, ["address"] = NetFeature.Instance.JoinAddress, ["said"] = said }.ToJsonString());
        }

        // ---- the side of the game that draws it

        /// <summary>This game's player is the owner of the world they are in, which runs on their own computer.</summary>
        public bool Mine { get; private set; }
        /// <summary>Others on the owner's network can join it, and where.</summary>
        public bool IsOpen { get; private set; }
        public string Address { get; private set; }

        void Heard(string data)
        {
            if (JsonNode.Parse(data) is not JsonObject o) return;
            bool was = IsOpen;
            Mine = true;
            IsOpen = (bool?)o["open"] ?? false;
            Address = (string)o["address"];
            if ((string)o["said"] is { } said) world.Toast(NetText.Shown(said));
            else if (IsOpen && !was) world.Toast(Loc.F("Others can join at {0}", Address));
            // (the menu is what it was asked on)
            if (UI.UiRoot.Instance?.Pause is { Visible: true } menu) menu.Open();
        }

        public void AskOpen(bool open) => SharedWorld.Ask("own_open", open ? "1" : "0");
        public void AskSave() => SharedWorld.Ask("own_save");

        public string StateKey => "own_world";
        public JsonNode McpState() => Hosting ? new JsonObject { ["hosting"] = true, ["owner_in"] = Owner != null, ["owner"] = owner?.DeepClone(), ["port"] = NetFeature.Instance?.Server?.LocalPort() }
            : PlayBody.InOwnWorld ? new JsonObject { ["mine"] = Mine, ["open"] = IsOpen, ["address"] = Address } : null;
    }
}
