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
//   --weather=kind       this weather the whole time (sunny, fair, cloudy, overcast, fog, drizzle, rain, thunder)
//   --rainbow[=0..1]     a rainbow whenever the sun is up
//   --host[=port]        open the game to the network once it runs (multiplayer, default UDP 7777)
//   --join=address[:port]   join someone's multiplayer game instead of playing your own
//   --dedicated [--world=file] [--port=7777] [--bind=addr] [--name=n]   a dedicated host: hosts a world without
//                        playing in it (run it with Godot's --headless; Net/DedicatedFeature.cs, docs/multiplayer.md)
//   --mcp[=port] [--mcp-token=t]                             the MCP server (docs/mcp.md)
//   --agents[=port]      let AI agents join over MCP (hosts the game if needed; docs/agents.md)
//   --crew-dir=folder, --crew=Larkspur,Teasel:opus   a dedicated host's own AI players (Agents/CrewFeature.cs); --no-crew: none in any game
//   --agent              this game is an AI agent's body (headless, started by the agent gateway; docs/agents.md)
//   --stream[=port] [--stream-bind=addr] [--stream-token=t]  the browser stream (docs/streaming.md)
//   --play-streamed[=port]   a dedicated host draws the game for who wants to play streamed (Stream/PlayStreamedFeature.cs)
//   --streamed=address[:port]   play streamed at that server: no world is built here (Stream/PlayStreamed.cs, PlayScreen.cs)
//   --streamed=... --my-world   play streamed in one's own world: it runs here without a window, that server draws it (Stream/OwnWorld.cs)
//   --draw-server[=port]   a server without a world that only draws the worlds of others (run it with --headless; Stream/DrawServer.cs)
//   --play-here          build the world here, also where every start was chosen to be streamed
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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

        public override async void _Ready()
        {
            Instance = this;
            GD.Print($"[main] {GameInfo.Title} {GameInfo.Version} (Godot {Engine.GetVersionInfo()["string"]})");
            if (Hearthwick.World.Renderer.Restart(GetTree())) { SetProcess(false); return; }
            Language.Init();
            GameInput.Setup();
            Mat.RegisterGlobals();
            Copies.Root(GetTree()).CallDeferred(Node.MethodName.AddChild, new InputTracker { Name = "InputTracker" });
            UiScale.Init(Copies.Root(GetTree()));
            // (one plays on a server's pictures: no world here, only a screen)
            if (Stream.PlayStreamed.Address is { } server) { AddChild(new Stream.PlayScreen(server) { Name = "PlayScreen" }); return; }
            // (or this is a server that only draws what others play)
            if (Stream.DrawServer.Wanted) { AddChild(new Stream.DrawServer { Name = "DrawServer" }); return; }
            if (Stream.PlayBody.Active) Stream.PlayBody.Start(GetTree());

            // the world is built behind the loading screen, a step a frame (it takes many seconds): until it is Ready
            // nothing of it runs (processing, input, physics), so nothing ticks before every feature has started
            loading = new LoadingScreen { Name = "LoadingScreen" };
            AddChild(loading);
            if (!Net.Dedicated.Active && Stream.PlayOffer.Wanted) loading.Offer(new Stream.PlayOffer());
            // (a dedicated host generates the world of its world file)
            int seed = Args.Has("world-seed") ? (int)Args.GetFloat("world-seed", Hearthwick.World.WorldLayout.DefaultSeed)
                : (Net.Dedicated.Active ? Net.Dedicated.WorldSeed() : null) ?? Hearthwick.World.WorldLayout.DefaultSeed;
            var world = new GameWorld { Name = "World", ProcessMode = ProcessModeEnum.Disabled };
            AddChild(world);
            var steps = new List<LoadStep>
            {
                new("layout", Loc.N("Laying out the valley"), () => Hearthwick.World.WorldLayout.Build(seed), Worker: true),
                new("layout_report", Loc.N("Laying out the valley"), () => GD.Print($"[main] world seed {Hearthwick.World.WorldLayout.Seed}: {Hearthwick.World.WorldLayout.BuildReport}")),
            };
            steps.AddRange(world.GenerateSteps());
            await loading.Run(steps);
            World = world;
            World.ProcessMode = ProcessModeEnum.Inherit;
            Ui = new UiRoot { Name = "UI" };
            AddChild(Ui);
            World.Started();

            Mcp.McpHost.StartOnLaunch(GetTree(), Args.All);
            Stream.StreamHost.StartOnLaunch(GetTree(), Args.All);

            CallDeferred(MethodName.Begin);
        }

        // (behind the loading screen still: a game started from the command line goes on under it)
        async void Begin()
        {
            try { await StartFlow(); }
            catch (Exception e) { GD.PrintErr($"[main] could not start: {e}"); }
            starting = false;
            if (loading == null || entering) return;
            await CleanUp();
            await loading.Settle();
            // (a game joined from the command line may have come in meanwhile: the screen is its own by now, and goes with it)
            if (!entering) Uncover();
        }

        async Task StartFlow()
        {
            if (Args.Has("hour")) World.Time.SetHour(Args.GetFloat("hour", 9));
            if (Args.Has("freeze-time")) World.Time.Frozen = true;

            if (Stream.OwnWorldFeature.Hosting)
            {
                if (Stream.OwnWorldFeature.Instance?.Begin() is string why) { GD.PrintErr($"[main] the world could not open: {why}"); GetTree().Quit(1); }
                return;
            }
            if (Net.Dedicated.Active)
            {
                if (Net.DedicatedFeature.Instance?.Begin() is string err) { GD.PrintErr($"[main] the dedicated host could not open: {err}"); GetTree().Quit(1); return; }
                if (Args.Has("agents")) Agents.AgentGatewayFeature.Instance?.OpenFromArgs();
                Agents.CrewFeature.Instance?.OpenFromArgs();
                if (Stream.PlayStreamedFeature.Instance?.OpenFromArgs() is string no) GD.PrintErr($"[play] nobody can play streamed here: {no}");
                return;
            }
            if (Args.Has("continue") && SaveSystem.Exists) await ContinueGame();
            else if (Args.Has("new"))
            {
                int seed = (int)Args.GetFloat("look-seed", System.Environment.TickCount);
                var a = Appearance.Random(new Random(seed));
                await StartNewGame(a);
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
            else _ = StartNewGame(a);
        }

        // ---- a game put into the world, behind the loading screen

        LoadingScreen loading;
        bool starting = true;
        /// <summary>A game is being put into the world (Behind), one at a time.</summary>
        bool entering;
        /// <summary>The loading screen is up, or the start is not over: the tools wait (Mcp/McpHost.cs).</summary>
        public bool Busy => starting || loading != null;

        void Uncover() { loading?.Finish(); loading = null; }

        /// <summary>Clears away what building the world left behind, some gigabytes of it, and gives the computer its memory back. It stops the
        /// game for a tenth of a second or so: now, while the loading screen hides it, and not once one plays. (Twice: what Godot
        /// has been handed is let go of only between the two.)</summary>
        static Task CleanUp() => Task.Run(() =>
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            double was = GC.GetTotalMemory(false) / 1048576.0;
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            // (the large arrays are never moved together of themselves: the gaps between them kept 3 GB of memory for 1.5 GB in use)
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(2, GCCollectionMode.Aggressive, blocking: true, compacting: true);
            GiveBack();
            GD.Print($"[main] cleaned up in {watch.ElapsedMilliseconds} ms: {was:0} MB, now {GC.GetTotalMemory(false) / 1048576.0:0}");
            _ = TidyUp();
        });

        /// <summary>Once more a while later, beside the game this time (it stops for a few milliseconds at most): the lists that were lent out for
        /// building the world (MeshBuilder.Lent, the array pool) are only let go of once they have lain idle. From then on whenever so
        /// much has gathered again: left to itself the runtime lets the large arrays pile up to gigabytes first.</summary>
        static async Task TidyUp()
        {
            bool unseen = Art.PlainMeshes.Unseen;
            // (a game nobody looks at is one of several on the computer, or in its program: it keeps less lying about)
            long much = unseen ? 250L << 20 : 750L << 20;
            int mine = ++tidying;
            await Task.Delay(25000);
            long least = unseen ? -much : 0;
            while (mine == tidying)
            {
                long now = GC.GetTotalMemory(false);
                if (now > least + much)
                {
                    GC.Collect(2, GCCollectionMode.Forced, blocking: false);
                    least = long.MaxValue - much;
                }
                await Task.Delay(8000);
                if (least > now) GiveBack();
                least = Math.Min(least, GC.GetTotalMemory(false));
                // (the others of a program leave it to the first)
                if (Copies.Name != null) return;
            }
        }

        [System.Runtime.InteropServices.DllImport("libc")] static extern int malloc_trim(nuint pad);

        /// <summary>What the engine let go of goes back to the computer (Linux keeps it with the program otherwise: 200 MB of a world just built).</summary>
        static void GiveBack()
        {
            if (Art.PlainMeshes.Unseen && OperatingSystem.IsLinux()) try { malloc_trim(0); } catch (Exception) { }
        }
        static volatile int tidying;

        /// <summary>Puts a game into the world (GameWorld.NewGameParts, LoadParts) behind the loading screen, or at once without a window. The
        /// world stands still meanwhile and is not drawn. enter: once all of it is there, in the same breath; greet: when the screen goes.</summary>
        public async Task Behind(IEnumerable<LoadPart> parts, Action enter, Action greet)
        {
            if (DisplayServer.GetName() == "headless")
            {
                foreach (var _ in parts) { }
                enter();
                greet();
                _ = CleanUp();
                return;
            }
            while (entering) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            entering = true;
            if (loading == null) AddChild(loading = new LoadingScreen { Name = "LoadingScreen" });
            var view = GetViewport();
            var ui = Ui.ProcessMode;
            Ui.ProcessMode = ProcessModeEnum.Disabled;
            GetTree().Paused = true;
            await loading.Appear(Loc.N("Waking the world"));
            view.Disable3D = true;
            await loading.Run(parts, World.FeatureIds, () =>
            {
                view.Disable3D = false;
                GetTree().Paused = false;
                Ui.ProcessMode = ui;
                enter();
            });
            await CleanUp();
            await loading.Settle();
            entering = false;
            greet();
            if (!starting) Uncover();
        }

        public Task StartNewGame(Appearance a) => Behind(World.NewGameParts(a), () =>
        {
            Ui.Title.Close();
            World.SetMode(GameMode.Play);
            SaveSystem.Save(World);
        }, () =>
        {
            Ui.Hud.ShowBanner(Loc.T("Welcome to Hearthwick"));
            World.Toast(Loc.F("Welcome, {0}! Walk up to an empty lot's sign and press {1} to build.", a.Name, PlayerAction.CapText(GameInput.Interact)));
        });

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

        /// <summary>The host's world has arrived (NetFeature): it is put in place of this one, and one plays in it. enter: once it is there.</summary>
        public Task EnterJoinedGame(System.Text.Json.Nodes.JsonObject world, string serverName, Action enter) => Behind(World.LoadParts(world), () =>
        {
            Ui.Title.Close();
            Ui.Creator.Close();
            GetTree().Paused = false;
            enter();
            World.SetMode(GameMode.Play);
        }, () =>
        {
            Ui.Hud.ShowBanner(serverName);
            World.Toast(Loc.F("Welcome, {0}! Press Enter to chat.", World.Player.Appearance.Name));
        });

        public async Task ContinueGame()
        {
            var s = SaveSystem.Load();
            if (s == null) { OpenCreator(false); return; }
            await Behind(World.LoadParts(s), () =>
            {
                Ui.Title.Close();
                World.SetMode(GameMode.Play);
            }, () => World.Toast(Loc.F("Welcome back, {0}!", World.Player.Appearance.Name)));
        }

        public override void _Process(double delta)
        {
            if (World == null || World.Loading) return;
            if (World.Mode == GameMode.Play && !GetTree().Paused && !Agents.AgentMode.Active)
            {
                autosave -= delta;
                if (autosave <= 0) { autosave = 120; SaveSystem.Save(World, later: true); }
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
