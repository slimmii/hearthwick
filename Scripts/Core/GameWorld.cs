// The running world: terrain, time of day, camera, player, the features (found by reflection, Features.cs) and the
// things the player can interact with. Modes: Title (the camera turns over the village), Creator (the character
// creator), Play (walking / riding), Build (a lot's build mode) and Plot (marking out a new plot from above).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;
using Hearthwick.Characters;
using Hearthwick.Player;
using Hearthwick.World;

namespace Hearthwick.Core
{
    public enum GameMode { Title, Creator, Play, Build, Plot }

    /// <summary>Something the player can use with the interact key when close: a lot sign, a horse, a villager...</summary>
    public interface IInteractable
    {
        Vector3 InteractPoint { get; }
        float InteractRadius => 2.2f;
        string InteractPrompt { get; }
        /// <summary>What it is ("Biscuit", "The mill"): the name over the HUD's action bar. Null: the bar has no name, and the
        /// prompt says it all.</summary>
        string InteractTitle => null;
        /// <summary>What the interact key does with it, short, for under its name ("Pet", "Build"). Null: the whole prompt.</summary>
        string InteractVerb => null;
        bool CanInteract(PlayerCharacter p) => true;
        void Interact(PlayerCharacter p);
        /// <summary>Usable while riding (e.g. dismount spots); most things are not.</summary>
        bool WhileRiding => false;
        /// <summary>Where the HUD's marker floats over it (UI/Hud.cs): a little over the interact point unless told.</summary>
        Vector3 MarkerPoint => InteractPoint + Vector3.Up * 0.9f;
        /// <summary>Usable with something in the hands (PlayerCharacter.HandsFull: a snowball); most things are not.</summary>
        bool WhileHandsFull => false;
    }

    public sealed partial class GameWorld : Node3D
    {
        public static GameWorld Current { get; private set; }

        public Heightfield HF { get; private set; }
        public Terrain Terrain { get; private set; }
        public DayNight Time { get; private set; }
        public PlayerCharacter Player { get; private set; }
        public CameraDirector Cam { get; private set; }
        public readonly List<IGameFeature> Features = new();
        public readonly List<IInteractable> Interactables = new();
        public IInteractable Focus { get; private set; }
        /// <summary>Everything the interact key could use now, the best first (Focus is one of them: the best, or the one
        /// picked with the cycle key, Tab).</summary>
        public IReadOnlyList<IInteractable> InReach => inReach;
        readonly List<IInteractable> inReach = new();
        readonly List<(float Score, IInteractable It)> scored = new();
        IInteractable picked;
        /// <summary>A feature's Tick already acted on this frame's interact key press (getting off a horse): it must not also
        /// use whatever comes into focus as a result (the horse, to get straight back on).</summary>
        public bool InteractUsed;
        public GameMode Mode { get; private set; } = GameMode.Title;
        public bool Ready { get; private set; }
        /// <summary>A game is being put into the world (NewGameParts, LoadParts), half of it there: nothing is to be saved or sent.</summary>
        public bool Loading { get; private set; }

        /// <summary>The feature of this type (or that is one of these), or null.</summary>
        public T Feature<T>() where T : class
        {
            if (found.TryGetValue(typeof(T), out var known)) return (T)known;
            foreach (var f in Features) if (f is T it) { found[typeof(T)] = it; return it; }
            return null;
        }
        // (what was looked up before: it is asked dozens of times a frame, and a feature once there stays; not one that is
        // missing, which may be yet to come while the world is built)
        readonly System.Collections.Concurrent.ConcurrentDictionary<Type, object> found = new();
        /// <summary>How long each feature's Tick took in the last frame, in microseconds, in the order of Features
        /// (World/Hitches.cs reads it to say what a long frame was spent on).</summary>
        public long[] TickUs = Array.Empty<long>();
        /// <summary>What each feature's Tick has allocated since the start, in bytes (the garbage collector's pauses come of it).</summary>
        public long[] TickBytes = Array.Empty<long>();

        public override void _EnterTree() { Current = this; }

        public override void _ExitTree()
        {
            if (Current == this) Current = null;
            Events.Clear();
        }

        /// <summary>Builds everything (terrain, sky, player, features) at once.</summary>
        public void Generate()
        {
            foreach (var step in GenerateSteps()) step.Run();
        }

        /// <summary>Building everything in steps, for the loading screen (UI/LoadingScreen.cs) to run a frame each, the
        /// engine-free ones off the main thread, in this order. Until the last has run the world is not Ready.</summary>
        public List<LoadStep> GenerateSteps()
        {
            var steps = new List<LoadStep>();
            var sw = new System.Diagnostics.Stopwatch();
            long tGen = 0, tTerrain = 0;
            Terrain = new Terrain { Name = "Terrain" };
            steps.Add(new LoadStep("heights", Loc.N("Raising the hills"), () => { sw.Start(); HF = WorldGen.Generate(); tGen = sw.ElapsedMilliseconds; }, Worker: true));
            steps.Add(new LoadStep("terrain_prepare", Loc.N("Digging the caves"), () => Terrain.Prepare(HF), Worker: true));
            // (the meshes a few rows of chunks at a time: Terrain.ChunkRows is only known once prepared, so a step for each
            // of a fixed number of slices of it)
            const int Slices = 8;
            for (int k = 0; k < Slices; k++)
            {
                int slice = k;
                steps.Add(new LoadStep("terrain_rows", Loc.N("Shaping the ground"), () =>
                {
                    if (slice == 0) AddChild(Terrain);
                    int rows = Terrain.ChunkRows;
                    Terrain.AddRows(rows * slice / Slices, rows * (slice + 1) / Slices - 1);
                }));
            }
            steps.Add(new LoadStep("terrain_finish", Loc.N("Filling the sea"), () =>
            {
                Terrain.Finish();
                tTerrain = sw.ElapsedMilliseconds;
                Time = new DayNight { Name = "DayNight" };
                AddChild(Time);
                Cam = new CameraDirector { Name = "CameraDirector" };
                AddChild(Cam);
                Player = new PlayerCharacter { Name = "Player" };
                AddChild(Player);
                Player.Teleport(SpawnPoint(), 0f);
                Cam.Target = Player;
            }));

            var disabled = FeatureCatalog.Disabled;
            var entries = FeatureCatalog.All.Where(e => !disabled.Contains(e.Id)).ToList();
            steps.Add(new LoadStep("features", Loc.N("Waking the world"), () =>
            {
                foreach (var e in FeatureCatalog.All.Where(e => disabled.Contains(e.Id))) GD.Print($"[world] feature {e.Id} disabled");
                foreach (var e in entries)
                {
                    var f = (IGameFeature)Activator.CreateInstance(e.Type);
                    if (f is Node n) { n.Name = e.Type.Name; AddChild(n); }
                    Features.Add(f);
                }
            }));
            for (int i = 0; i < entries.Count; i++)
            {
                int k = i;
                steps.Add(new LoadStep("feature:" + entries[i].Id, LoadStep.FeatureText(entries[i].Id), () =>
                {
                    var f = Features[k];
                    var t0 = sw.ElapsedMilliseconds;
                    try { f.Init(this); }
                    catch (Exception ex) { GD.PrintErr($"[world] feature {f.GetType().Name} failed to init: {ex}"); }
                    long ms = sw.ElapsedMilliseconds - t0;
                    if (ms > 50) GD.Print($"[world] {f.GetType().Name} init {ms} ms");
                }));
            }
            steps.Add(new LoadStep("ready", Loc.N("Lighting the hearths"), () =>
            {
                Ready = true;
                GD.Print($"[world] generated in {sw.ElapsedMilliseconds} ms (heights {tGen} ms, terrain {tTerrain - tGen} ms), {Features.Count} features: {string.Join(", ", entries.Select(x => x.Id))}");
            }));
            return steps;
        }

        List<Action> afterStart = new();

        /// <summary>Runs something once every feature has started and the UI is there (deferred, in the order asked): what a
        /// feature's Init leaves for then. The world is built a step a frame, so a plain CallDeferred in an Init would run
        /// while later features have not started yet.</summary>
        public void AfterStart(Action a)
        {
            if (afterStart == null) Callable.From(a).CallDeferred();
            else afterStart.Add(a);
        }

        /// <summary>The world has been built and the UI made (Main): what was left for then runs.</summary>
        public void Started()
        {
            var due = afterStart;
            afterStart = null;
            foreach (var a in due ?? new()) Callable.From(a).CallDeferred();
        }

        public Vector3 SpawnPoint() => Terrain.OnGround(WorldLayout.Spawn.X, WorldLayout.Spawn.Z) + Vector3.Up * 0.1f;

        public void SetMode(GameMode m)
        {
            var old = Mode;
            Mode = m;
            Player.ControlsEnabled = m == GameMode.Play;
            switch (m)
            {
                case GameMode.Title:
                    Cam.Mode = CamMode.Orbit;
                    Cam.OrbitCenter = Terrain.OnGround(0, 0) + Vector3.Up * 2f;
                    Cam.OrbitPan = Vector2.Zero;
                    Cam.OrbitPanLimit = new Vector2(1e6f, 1e6f);
                    Cam.Distance = 70f; Cam.Pitch = 0.42f; Cam.OrbitSpin = 0.04f;
                    Cam.Snap();
                    GameInput.SetPointerLock(false);
                    break;
                case GameMode.Creator:
                    Cam.Mode = CamMode.Creator;
                    Cam.Target = Player;
                    Cam.OrbitSpin = 0;
                    Cam.Snap();
                    GameInput.SetPointerLock(false);
                    break;
                case GameMode.Play:
                    Cam.Mode = CamMode.Follow;
                    Cam.OrbitSpin = 0;
                    Cam.Target = Player.Riding ?? Player;
                    // (from the box of a carriage one looks at that: Carriages/CarriagesFeature.cs)
                    if (Player.Riding is Horses.Horse { Harness: { } behind }) Cam.Target = behind;
                    Cam.TargetHeight = Player.Riding != null ? 2.0f : 1.25f;
                    if (old != GameMode.Play) { Cam.Yaw = Player.Facing; Cam.Distance = Cam.Target is Carriages.Carriage ? Carriages.CarriagesFeature.CamDistance : Player.Riding != null ? 8.5f : 6.5f; Cam.Pitch = 0.3f; Cam.Snap(); }
                    GameInput.SetPointerLock(Cam.MouseLook);
                    break;
                case GameMode.Build:
                case GameMode.Plot:
                    Cam.Mode = CamMode.Orbit;
                    Cam.OrbitSpin = 0;
                    GameInput.SetPointerLock(false);
                    break;
            }
            if (old != m) Events.Emit(Events.ModeChanged, m);
        }

        public override void _Process(double delta)
        {
            if (!Ready) return;
            float dt = (float)delta;
            InteractUsed = false;
            Sight.NewFrame();
            if (TickUs.Length != Features.Count) { TickUs = new long[Features.Count]; TickBytes = new long[Features.Count]; }
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp(), b0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < Features.Count; i++)
            {
                var f = Features[i];
                try { f.Tick(dt); }
                catch (Exception ex) { GD.PrintErr($"[world] {f.GetType().Name}.Tick: {ex.Message}"); }
                long t1 = System.Diagnostics.Stopwatch.GetTimestamp(), b1 = GC.GetAllocatedBytesForCurrentThread();
                TickUs[i] = (t1 - t0) * 1_000_000 / System.Diagnostics.Stopwatch.Frequency;
                TickBytes[i] += b1 - b0;
                t0 = t1; b0 = b1;
            }
            UpdateFocus();
            if (Mode == GameMode.Play && Focus != null && !InteractUsed && GameInput.JustPressed(GameInput.Interact)) Interact(Focus);
        }

        void UpdateFocus()
        {
            Focus = null;
            inReach.Clear();
            scored.Clear();
            // (in an animal, Hopping/: nothing to use; the keys are the animal's)
            if (Mode != GameMode.Play || Player.Fainted || Player.Spirit != null) { picked = null; return; }
            var p = Player.GlobalPosition;
            bool riding = Player.Riding != null;
            if (riding) p = Player.Riding.GlobalPosition;
            foreach (var it in Interactables)
            {
                if (riding && !it.WhileRiding) continue;
                if (Player.HandsFull && !it.WhileHandsFull) continue;
                var ip = it.InteractPoint;
                float d = new Vector2(ip.X - p.X, ip.Z - p.Z).Length();
                if (d > it.InteractRadius + (riding ? 1.5f : 0f) || Mathf.Abs(ip.Y - p.Y) > 3f) continue;
                // prefer things in front of the player
                var to = new Vector3(ip.X - p.X, 0, ip.Z - p.Z).Normalized();
                float score = d - to.Dot(Player.FacingDir) * 0.8f;
                if (it.CanInteract(Player)) scored.Add((score, it));
            }
            scored.Sort((a, b) => a.Score.CompareTo(b.Score));
            foreach (var s in scored) inReach.Add(s.It);
            if (inReach.Count == 0) { picked = null; return; }
            // the one picked with the cycle key stays picked while it is in reach
            if (picked != null && !inReach.Contains(picked)) picked = null;
            Focus = picked ?? inReach[0];
            // (a tap: held, the same key opens the wheel, UI/ActionWheel.cs)
            if (inReach.Count > 1 && GameInput.CycleTapped)
                Focus = picked = inReach[(inReach.IndexOf(Focus) + 1) % inReach.Count];
        }

        public void Interact(IInteractable it)
        {
            try { it.Interact(Player); }
            catch (Exception ex) { GD.PrintErr($"[world] interact: {ex}"); }
        }

        public void Toast(string msg) => Events.Emit(Events.Toast, msg);

        // ---- new game / save / load

        /// <summary>A new game, at once (a game without a window). With one it goes in parts, behind the loading screen (Main.Behind).</summary>
        public void NewGame(Appearance a) { foreach (var _ in NewGameParts(a)) { } }

        /// <summary>Puts a saved (or a host's) game into the world, at once; see NewGame.</summary>
        public void LoadState(JsonObject s) { foreach (var _ in LoadParts(s)) { } }

        public IEnumerable<LoadPart> NewGameParts(Appearance a)
        {
            Loading = true;
            try
            {
                Player.SetAppearance(a);
                Player.Teleport(SpawnPoint(), 0f);
                Time.SetHour(9f);
                Time.Day = 1;
                foreach (var p in FeatureParts(null)) yield return p;
            }
            finally { Loaded(); }
        }

        /// <summary>Every feature's part of a game (null: a new one), in order.</summary>
        IEnumerable<LoadPart> FeatureParts(JsonObject feats)
        {
            foreach (var f in Features)
            {
                var id = IdOf(f);
                var text = LoadStep.FeatureText(id);
                yield return new LoadPart(id, text, 0f);
                IEnumerator<float> parts = null;
                while (true)
                {
                    float done;
                    try
                    {
                        parts ??= f.Loading(feats?[id]).GetEnumerator();
                        if (!parts.MoveNext()) break;
                        done = parts.Current;
                    }
                    catch (Exception ex) { GD.PrintErr($"[world] {id}: {(feats?[id] != null ? "Load" : "NewGame")}: {ex}"); break; }
                    yield return new LoadPart(id, text, done);
                }
                parts?.Dispose();
            }
        }

        static string IdOf(IGameFeature f) => FeatureCatalog.All.FirstOrDefault(e => e.Type == f.GetType())?.Id ?? f.GetType().Name;
        public IEnumerable<string> FeatureIds => Features.Select(IdOf);

        readonly List<Action> afterLoad = new();

        /// <summary>Runs something once the whole game is in the world and the player is in it (deferred): what a feature's Load leaves for
        /// then, getting on the horse one rode. Frames pass between one feature's Load and the next, so a plain CallDeferred would run too
        /// soon.</summary>
        public void AfterLoad(Action a)
        {
            if (Loading) afterLoad.Add(a); else Callable.From(a).CallDeferred();
        }

        void Loaded()
        {
            Loading = false;
            foreach (var a in afterLoad) Callable.From(a).CallDeferred();
            afterLoad.Clear();
        }

        public JsonObject SaveState()
        {
            var feats = new JsonObject();
            foreach (var f in Features)
            {
                var id = IdOf(f);
                try { var n = f.Save(); if (n != null) feats[id] = n; }
                catch (Exception ex) { GD.PrintErr($"[world] {id}.Save: {ex}"); }
            }
            var pp = Player.GlobalPosition;
            return new JsonObject
            {
                ["version"] = 1,
                ["game"] = GameInfo.Title,
                ["world_seed"] = WorldLayout.Seed,
                ["saved_at"] = DateTime.Now.ToString("s"),
                // (one's own world, played in from elsewhere: its owner, not who stands in for them here)
                ["player"] = Stream.OwnWorldFeature.OwnerNow() ?? new JsonObject
                {
                    ["appearance"] = Player.Appearance.ToJson(),
                    ["position"] = new JsonArray(pp.X, pp.Y, pp.Z),
                    ["facing"] = Player.Facing,
                },
                ["time"] = new JsonObject { ["hour"] = Time.Hour, ["day"] = Time.Day },
                ["features"] = feats,
            };
        }

        public IEnumerable<LoadPart> LoadParts(JsonObject s)
        {
            Loading = true;
            try
            {
                LoadPlayer(s);
                foreach (var p in FeatureParts(s["features"] as JsonObject)) yield return p;
            }
            finally { Loaded(); }
        }

        void LoadPlayer(JsonObject s)
        {
            if ((int?)s["world_seed"] is int ws && ws != WorldLayout.Seed)
                GD.PrintErr($"[world] this save was made in world {ws}, this is world {WorldLayout.Seed} (start with --world-seed={ws}); unknown lots are left out");
            var p = s["player"] as JsonObject;
            if (p != null)
            {
                Player.SetAppearance(Appearance.FromJson(p["appearance"]));
                if (p["position"] is JsonArray a && a.Count == 3)
                {
                    var pos = new Vector3((float)a[0], (float)a[1], (float)a[2]);
                    float g = Terrain.HeightAt(pos);
                    if (pos.Y < g && Caves.Caverns.At(pos.X, pos.Y + 0.9f, pos.Z) == null) pos.Y = g + 0.1f;   // (unless in a cave)
                    Player.Teleport(pos, (float?)p["facing"] ?? 0f);
                }
            }
            if (s["time"] is JsonObject t) { Time.SetHour((float?)t["hour"] ?? 9f); Time.Day = (int?)t["day"] ?? 1; }
        }
    }
}
