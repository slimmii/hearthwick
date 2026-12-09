// The entry scene: sets up input and shader globals, builds the world, the UI, the optional MCP server (--mcp) and the
// optional browser stream (--stream), then shows the title screen.
// Flags (after "--"):
//   --new                skip the title and the creator: a new game with a random look (--look-seed=N)
//   --continue           load the save and play
//   --creator            open the character creator for a new game
//   --save=<file|memory> another save file / never write one
//   --hour=H             time of day       --freeze-time     stop the clock
//   --pos=x,z            start position    --yaw=deg         camera / facing
//   --screenshot=<png> [--screenshot-delay=s] [--quit]   save one screenshot then (with --quit) exit
//   --disable=a,b        turn features off (FeatureCatalog ids)
//   --world-seed=N       another generated world (towns, rivers, railway; default 1207)
//   --aurora[=0..1]      the northern lights play every night, wherever you stand
//   --snowfall[=0..1]    it snows wherever you stand (0: never)
//   --host[=port]        open the game to the network once it runs (multiplayer, default UDP 7777)
//   --join=address[:port]   join someone's multiplayer game instead of playing your own
//   --dedicated [--world=file] [--port=7777] [--bind=addr] [--name=n]   a dedicated host: hosts a world without
//                        playing in it (run it with Godot's --headless; Net/DedicatedFeature.cs, docs/multiplayer.md)
//   --mcp[=port] [--mcp-token=t]                             the MCP server (docs/mcp.md)
//   --agents[=port]      let AI agents join over MCP (hosts the game if needed; docs/agents.md)
//   --agent              this game is an AI agent's body (headless, started by the agent gateway; docs/agents.md)
//   --stream[=port] [--stream-bind=addr] [--stream-token=t]  the browser stream (docs/streaming.md)
using System;
using Godot;
using Hearthwick.Art;
using Hearthwick.Characters;
using Hearthwick.UI;

namespace Hearthwick.Core
{
    public sealed partial class Main : Node
    {
        public static Main Instance { get; private set; }
        public GameWorld World { get; private set; }
        public UiRoot Ui { get; private set; }
        double autosave = 120;
        Appearance creatorBackup;

        public override void _Ready()
        {
            Instance = this;
            long tReady = (long)Time.GetTicksMsec();
            ProcTex.Prepare();
            if (Args.Has("proctex-check")) ProcTex.Check();
            GD.Print($"[main] {GameInfo.Title} {GameInfo.Version} (Godot {Engine.GetVersionInfo()["string"]})");
            Language.Init();
            GameInput.Setup();
            Mat.RegisterGlobals();
            GetTree().Root.CallDeferred(Node.MethodName.AddChild, new InputTracker { Name = "InputTracker" });

            // (a dedicated host generates the world of its world file)
            int seed = Args.Has("world-seed") ? (int)Args.GetFloat("world-seed", Hearthwick.World.WorldLayout.DefaultSeed)
                : (Net.Dedicated.Active ? Net.Dedicated.WorldSeed() : null) ?? Hearthwick.World.WorldLayout.DefaultSeed;
            long tPre = (long)Time.GetTicksMsec();
            Hearthwick.World.WorldLayout.Build(seed);
            long tLayout = (long)Time.GetTicksMsec();
            GD.Print($"[main] world seed {Hearthwick.World.WorldLayout.Seed}: {Hearthwick.World.WorldLayout.BuildReport}");
            World = new GameWorld { Name = "World" };
            AddChild(World);
            World.Generate();
            long tWorld = (long)Time.GetTicksMsec();
            Ui = new UiRoot { Name = "UI" };
            AddChild(Ui);
            long tUi = (long)Time.GetTicksMsec();

            Mcp.McpHost.StartOnLaunch(GetTree(), Args.All);
            Stream.StreamHost.StartOnLaunch(GetTree(), Args.All);
            GD.Print($"[main] start: engine {tReady} ms, setup {tPre - tReady} ms, layout {tLayout - tPre} ms, world {tWorld - tLayout} ms, ui {tUi - tWorld} ms, servers {(long)Time.GetTicksMsec() - tUi} ms");

            CallDeferred(MethodName.StartFlow);
        }

        void StartFlow()
        {
            GD.Print($"[main] start flow {Time.GetTicksMsec()} ms after launch");
            if (Args.Has("hour")) World.Time.SetHour(Args.GetFloat("hour", 9));
            if (Args.Has("freeze-time")) World.Time.Frozen = true;

            if (Net.Dedicated.Active)
            {
                if (Net.DedicatedFeature.Instance?.Begin() is string err) { GD.PrintErr($"[main] the dedicated host could not open: {err}"); GetTree().Quit(1); return; }
                if (Args.Has("agents")) Agents.AgentGatewayFeature.Instance?.OpenFromArgs();
                return;
            }
            if (Args.Has("continue") && SaveSystem.Exists) ContinueGame();
            else if (Args.Has("new"))
            {
                int seed = (int)Args.GetFloat("look-seed", System.Environment.TickCount);
                var a = Appearance.Random(new Random(seed));
                StartNewGame(a);
            }
            else if (Args.Has("creator")) OpenCreator(editing: false);
            else ShowTitle();

            if (Args.Has("hour")) World.Time.SetHour(Args.GetFloat("hour", 9));
            if (Args.Get("pos") is { } pos)
            {
                var parts = pos.Split(',');
                if (parts.Length == 2 && float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x)
                    && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float z))
                    World.Player.Teleport(World.Terrain.OnGround(x, z) + Vector3.Up * 0.2f);
            }
            if (Args.Has("yaw")) { float y = Mathf.DegToRad(Args.GetFloat("yaw", 0)); World.Player.Facing = y; World.Cam.Yaw = y; World.Cam.Snap(); }

            if (Args.Get("join") is { Length: > 0 } joinAt)
            {
                var look = SavedLook() ?? Appearance.Random(new Random((int)Args.GetFloat("look-seed", System.Environment.TickCount)));
                Join(joinAt, look);
            }
            else if (Args.Has("host") && World.Mode == GameMode.Play)
            {
                int port = int.TryParse(Args.Get("host"), out int p) ? p : Net.NetInfo.DefaultPort;
                var err = Net.NetFeature.Instance?.Host(port);
                World.Toast(err != null ? Net.NetText.Shown(err) : Loc.F("Open to the network: others join at {0}", Net.NetFeature.Instance?.JoinAddress));
            }
            if (Args.Has("agents") && World.Mode == GameMode.Play) Agents.AgentGatewayFeature.Instance?.OpenFromArgs();
            GD.Print($"[main] {World.Mode} {Time.GetTicksMsec()} ms after launch (GCs {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}, paused {GC.GetTotalPauseDuration().TotalMilliseconds:0} ms, {GC.GetTotalAllocatedBytes() >> 20} MB allocated)");

            if (Args.Get("screenshot") is { Length: > 0 } shot)
            {
                float delay = Args.GetFloat("screenshot-delay", 3f);
                GetTree().CreateTimer(delay).Timeout += () =>
                {
                    Screenshot(shot);
                    if (Args.Has("quit")) GetTree().Quit();
                };
            }
        }

        // ---- flow

        public void ShowTitle(bool leaveNet = true)
        {
            if (leaveNet && Net.NetFeature.Instance is { Role: not Net.NetRole.None } net) net.Leave();
            GetTree().Paused = false;
            Ui.Creator.Close();
            World.SetMode(GameMode.Title);
            Ui.Title.Open();
        }

        public void OpenCreator(bool editing)
        {
            Ui.Title.Close();
            creatorBackup = World.Player.Appearance.Clone();
            var start = editing ? World.Player.Appearance : Appearance.Random(new Random());
            if (!editing)
            {
                World.Player.Teleport(World.SpawnPoint(), 0f);
                World.Player.SetAppearance(start);
            }
            World.Player.Facing = 0f;
            World.SetMode(GameMode.Creator);
            Ui.Creator.Open(start, editing);
        }

        public void CloseCreator(Appearance a, bool editing)
        {
            Ui.Creator.Close();
            if (editing)
            {
                World.Player.SetAppearance(a);
                World.SetMode(GameMode.Play);
                SaveSystem.Save(World);
            }
            else StartNewGame(a);
        }

        public void StartNewGame(Appearance a)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Ui.Title.Close();
            World.NewGame(a);
            long tNew = sw.ElapsedMilliseconds;
            World.SetMode(GameMode.Play);
            Ui.Hud.ShowBanner(Loc.T("Welcome to Hearthwick"));
            World.Toast(Loc.F("Welcome, {0}! Walk up to an empty lot's sign and press {1} to build.", a.Name, PlayerAction.CapText(GameInput.Interact)));
            long tMode = sw.ElapsedMilliseconds;
            SaveSystem.Save(World);
            GD.Print($"[main] new game: features {tNew} ms, play mode {tMode - tNew} ms, save {sw.ElapsedMilliseconds - tMode} ms");
        }

        // ---- multiplayer

        /// <summary>The look in this game's save (what a guest joins as), or null.</summary>
        public static Appearance SavedLook()
        {
            var s = SaveSystem.Exists ? SaveSystem.Load() : null;
            return s?["player"]?["appearance"] is { } a ? Appearance.FromJson(a) : null;
        }

        /// <summary>Joins someone's game (the result arrives later: EnterJoinedGame, or the join panel shows why not).</summary>
        public void Join(string address, Appearance look)
        {
            Net.NetFeature.Instance?.Join(address, look);
        }

        /// <summary>The host's world has arrived (NetFeature loaded it): play in it.</summary>
        public void EnterJoinedGame(string serverName)
        {
            Ui.Title.Close();
            Ui.Creator.Close();
            GetTree().Paused = false;
            World.SetMode(GameMode.Play);
            Ui.Hud.ShowBanner(serverName);
            World.Toast(Loc.F("Welcome, {0}! Press Enter to chat.", World.Player.Appearance.Name));
        }

        public void ContinueGame()
        {
            var s = SaveSystem.Load();
            if (s == null) { OpenCreator(false); return; }
            Ui.Title.Close();
            World.LoadState(s);
            World.SetMode(GameMode.Play);
            World.Toast(Loc.F("Welcome back, {0}!", World.Player.Appearance.Name));
        }

        public override void _Process(double delta)
        {
            if (World.Mode == GameMode.Play && !GetTree().Paused && !Agents.AgentMode.Active)
            {
                autosave -= delta;
                if (autosave <= 0) { autosave = 120; SaveSystem.Save(World); }
            }
            if (GameInput.JustPressed(GameInput.Screenshot))
            {
                var dir = ProjectSettings.GlobalizePath("user://screenshots");
                System.IO.Directory.CreateDirectory(dir);
                var p = System.IO.Path.Combine(dir, DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                Screenshot(p);
                World.Toast(Loc.T("Screenshot saved"));
            }
        }

        public override void _Notification(int what)
        {
            if (what == NotificationWMCloseRequest && World?.Mode is GameMode.Play or GameMode.Build or GameMode.Plot) SaveSystem.Save(World);
        }

        public Image Screenshot(string path = null)
        {
            var img = GetViewport().GetTexture().GetImage();
            if (img.IsCompressed()) img.Decompress();
            img.Convert(Image.Format.Rgb8);
            if (!string.IsNullOrEmpty(path))
            {
                var dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path));
                if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
                img.SavePng(path);
                GD.Print($"[main] screenshot {path}");
            }
            return img;
        }
    }
}
